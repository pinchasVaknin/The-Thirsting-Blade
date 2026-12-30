using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// A garment that hangs from the body and moves by physics alone: the hakama, and later a cloak. One component for each. What it is made of is data
    /// (<see cref="FabricDefinition"/>); the net of bones comes with the model (Tools/AssetPipeline/cloth.py); <see cref="DrapeStep"/> moves it.
    /// </summary>
    [DefaultExecutionOrder(110)] // after the body has taken its final pose
    public sealed class HangingCloth : MonoBehaviour, ICloth
    {
        private const float StepsPerSecond = 480f;
        private const int MostSteps = 16, StepsToSettle = 480, StepsToPutOn = 48, StepsToWake = 24;
        private const float Leap = 12f; // metres per second: nobody moves so fast, the body was put somewhere else
        private const float LooksEvery = .25f;
        private const float ComesToRest = 1f; // seconds from putting on until it hangs still
        private const float ScabbardRadius = .03f;
        private const float HemCloth = 2.75f; // metres of cloth round the hem of a hakama: folded away in its pleats when standing, needed for a long stride

        [SerializeField] private Animator animator;
        [SerializeField] private FabricDefinition fabric;
        [SerializeField, Tooltip("The name of its net in the model.")] private string piece = "Hakama";
        [SerializeField, Tooltip("The bone it is sewn to.")] private HumanBodyBones carrier = HumanBodyBones.Hips;

        private struct Bones { public Transform From, To; public float Start, End; public Vector3 Aside, StoodA, StoodB; } // Aside: how far the upper end is moved, seen from the hips

        /// <summary>Where a knot is, seen from the bones of the legs, when the garment is worn standing.</summary>
        private struct OnLegs { public Vector3 LeftThigh, LeftShin, RightThigh, RightShin, Stood; public float Right, Low; }

        private Transform[] _knots;
        private Transform _carrier, _hips;
        private Bones[] _limbs;
        private Vector3 _hipsRight;
        private Renderer[] _skins;
        private Transform _leftThigh, _leftShin, _rightThigh, _rightShin;
        private OnLegs[] _onLegs;
        private NativeArray<DrapeStep.Limb> _body;
        private DrapeStep _cloth;
        private SwordAnimator _sword;
        private float _hipsUp;
        private bool _asleep, _escaped;
        private float _unrested; // seconds it still has to move, seen or not, to hang as it should
        private float _sinceLook;

        public bool NeverRests { get; set; }
        /// <summary>Its wearer keeps still and it is looked at from near: it follows its physics slowly, so that nothing in it trembles.</summary>
        public bool Calm { get; set; }
        public System.Collections.Generic.IReadOnlyList<Transform> Knots => _knots;
        /// <summary>1 when its wearer sits: the skirt is spread over the folded legs, as <see cref="Lap"/> says, and needs no physics.</summary>
        public float Seated { get; set; }
        public Lap Lap { get; set; }
        /// <summary>Its wearer sits on a horse: the skirt lies along each leg instead of over a lap.</summary>
        public bool Astride { get; set; }
        /// <summary>How far that rider stands on the ground again, 0..1.</summary>
        public float Hangs { get; set; }
        /// <summary>Metres from the ground to what its wearer sits on.</summary>
        public float Raised { get; set; }
        /// <summary>Lies under a blanket and does not move.</summary>
        public bool Resting { get; set; }
        /// <summary>What lies over it and holds it down, or null.</summary>
        public QuiltCover Quilt { get; set; }
        /// <summary>Its wearer is far away: half the steps are enough.</summary>
        public bool Coarse { get; set; }

        private static readonly Unity.Profiling.ProfilerMarker Cost = new Unity.Profiling.ProfilerMarker("Game.HangingCloth");
        private void OnDisable() // carried along when it is needed again
        {
            Finish();
            _asleep = true;
        }
        public int Rows => _cloth.Net.Rows;
        public int Columns => _cloth.Net.Columns;
        public FabricDefinition Fabric { get => fabric; set => fabric = value; }
        public Vector3 Point(int row, int column) => _cloth.At[row * Columns + column % Columns];

        public static bool IsWornBy(Animator animator, string piece)
        {
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true)) if (bone.name.StartsWith($"{GarmentCloth.Prefix}{piece}_")) return true;
            return false;
        }

        private void Awake()
        {
            Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
            _sword = GetComponent<SwordAnimator>();
            _skins = animator.GetComponentsInChildren<Renderer>();
            _carrier = Bone(carrier);
            _hips = Bone(HumanBodyBones.Hips);
            _hipsUp = _hips.up.y; // standing
            _hipsRight = _hips.InverseTransformDirection(transform.right);
            var knots = new List<Transform>();
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true)) if (bone.name.StartsWith($"{GarmentCloth.Prefix}{piece}_")) knots.Add(bone);
            knots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            _knots = knots.ToArray();

            var limbs = new List<Bones>();
            var body = new List<DrapeStep.Limb>();
            float size = animator.transform.lossyScale.y; // the measures below are those of the shared body; on a child they would hold the skirt out like a shelf
            void Limb(HumanBodyBones from, HumanBodyBones to, float a, float b, float start = 0f, float end = 1f, float inwards = 0f)
            {
                Vector3 aside = Vector3.ProjectOnPlane(_hips.position - Bone(from).position, _hips.up).normalized * (inwards * size);
                Vector3 At(float part) => Vector3.LerpUnclamped(Bone(from).position, Bone(to).position, part);
                limbs.Add(new Bones { From = Bone(from), To = Bone(to), Start = start, End = end, Aside = _hips.InverseTransformVector(aside), StoodA = _carrier.InverseTransformPoint(At(start) + aside), StoodB = _carrier.InverseTransformPoint(At(end)) });
                body.Add(new DrapeStep.Limb { RadiusA = a * size, RadiusB = b * size });
            }
            // At the hips the cloth hangs from the belt past the thigh: a thigh as wide as the joint sits would hold it out like a hoop.
            Limb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, .083f, .075f, .08f, inwards: .025f);
            Limb(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, .077f, .060f);
            Limb(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, .056f, .050f, -.4f, .4f); // the heel, which sticks out behind the ankle; the toes come out under the hem
            Limb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, .083f, .075f, .08f, inwards: .025f);
            Limb(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, .077f, .060f);
            Limb(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, .056f, .050f, -.4f, .4f);
            Limb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, .10f, .10f, .1f, .9f); // the hips themselves, with the end of the kimono on them
            _limbs = limbs.ToArray();
            _body = new NativeArray<DrapeStep.Limb>(body.ToArray(), Allocator.Persistent);
            _leftThigh = Bone(HumanBodyBones.LeftUpperLeg); _leftShin = Bone(HumanBodyBones.LeftLowerLeg); _rightThigh = Bone(HumanBodyBones.RightUpperLeg); _rightShin = Bone(HumanBodyBones.RightLowerLeg);
            Weave();
            PutOn(StepsToPutOn);
        }

        private void OnDestroy()
        {
            if (!_body.IsCreated) return;
            _job.Complete();
            _pending = false;
            _body.Dispose();
            _cloth.Along.Dispose(); _cloth.Round.Dispose(); _cloth.Askew.Dispose(); _cloth.Cut.Dispose(); _cloth.CutTurn.Dispose(); _cloth.FromLook.Dispose(); _cloth.Free.Dispose(); _cloth.Stitched.Dispose(); _cloth.Depth.Dispose(); _cloth.Reach.Dispose(); _cloth.Worn.Dispose(); _cloth.WornAlong.Dispose();
            _cloth.At.Dispose(); _cloth.Speed.Dispose(); _cloth.Before.Dispose(); _cloth.Out.Dispose(); _cloth.Contact.Dispose(); _cloth.ContactSpeed.Dispose(); _cloth.Pressed.Dispose(); _cloth.Turn.Dispose();
        }

        /// <summary>Measures the garment as it was sewn: the body stands in its T-pose now.</summary>
        private void Weave()
        {
            int count = _knots.Length;
            string[] last = _knots[count - 1].name.Split('_');
            int rows = int.Parse(last[2]) + 1, n = int.Parse(last[3]) + 1;
            NativeArray<T> New<T>() where T : unmanaged => new NativeArray<T>(count, Allocator.Persistent);
            _cloth = new DrapeStep
            {
                Net = new DrapeStep.Piece { Rows = rows, Columns = n, Side = 1f }, Limbs = _body,
                Cut = New<float3>(), CutTurn = New<quaternion>(), FromLook = New<quaternion>(), Free = New<float>(), Stitched = New<float>(), Depth = New<float>(), Reach = New<float>(), Worn = New<float3>(), WornAlong = New<float3>(),
                At = New<float3>(), Speed = New<float3>(), Before = New<float3>(), Out = New<float3>(), Contact = New<float3>(), ContactSpeed = New<float3>(), Pressed = New<float>(), Turn = New<quaternion>(),
            };
            for (int i = 0; i < count; i++) { _cloth.At[i] = _knots[i].position; _cloth.Turn[i] = _knots[i].rotation; }
            _onLegs = new OnLegs[count];
            float between = Vector3.Distance(_leftThigh.position, _rightThigh.position);
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _knots[i].position;
                float aside = Vector3.Dot(p - _hips.position, (_rightThigh.position - _leftThigh.position) / between) / between;
                _onLegs[i] = new OnLegs
                {
                    Stood = Quaternion.Inverse(transform.rotation) * (p - _hips.position),
                    LeftThigh = _leftThigh.InverseTransformPoint(p), LeftShin = _leftShin.InverseTransformPoint(p), RightThigh = _rightThigh.InverseTransformPoint(p), RightShin = _rightShin.InverseTransformPoint(p),
                    Right = Mathf.SmoothStep(0f, 1f, aside + .5f), Low = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_leftShin.position.y + .08f, _leftShin.position.y - .08f, p.y))
                };
            }
            float Apart(int a, int b) => math.distance(_cloth.At[a], _cloth.At[b]);

            // A skirt closes round the body; a cloak has two edges far apart.
            float usual = 0f, hem = 0f;
            for (int c = 1; c < n; c++) usual += Apart(c - 1, c) / (n - 1);
            _cloth.Net.Ring = Apart(n - 1, 0) < usual * 3f;
            for (int c = 0; c < n; c++) if (c < n - 1 || _cloth.Net.Ring) hem += Apart((rows - 1) * n + c, (rows - 1) * n + (c + 1) % n);
            float spare = Mathf.Max(1.1f, HemCloth * animator.transform.lossyScale.y / hem);

            // Which side of the net is its outside?
            float outside = 0f;
            float3 middle = float3.zero;
            for (int c = 0; c < n; c++) middle += _cloth.At[c] / n;
            for (int c = 0; c < n; c++) if (DrapeStep.Look(_cloth.At, _cloth.Net, 1, c, out _, out float3 face)) outside += math.dot(face, _cloth.At[n + c] - middle);
            _cloth.Net.Side = outside < 0f ? -1f : 1f;

            var along = new List<DrapeStep.Thread>();
            var round = new List<DrapeStep.Thread>();
            var askew = new List<DrapeStep.Thread>();
            for (int r = 0; r < rows; r++)
            {
                float low = r / (rows - 1f), slack = Mathf.Lerp(1f, spare, Mathf.SmoothStep(0f, 1f, low * 2f)); // stitched below the belt, free from the thigh down
                for (int c = 0; c < n; c++)
                {
                    int i = r * n + c, beside = r * n + (c + 1) % n;
                    _cloth.Cut[i] = _carrier.InverseTransformPoint(_knots[i].position);
                    _cloth.CutTurn[i] = Quaternion.Inverse(_carrier.rotation) * _knots[i].rotation;
                    _cloth.Free[i] = _knots[i].name.EndsWith("_held") ? 0f : 1f;
                    _cloth.Stitched[i] = r == 1 ? 350f : r == 2 ? 90f : 0f;
                    _cloth.Reach[i] = r == 0 ? 0f : _cloth.Reach[i - n] + Apart(i, i - n) * 1.01f;
                    _cloth.FromLook[i] = quaternion.identity;
                    if (DrapeStep.Look(_cloth.At, _cloth.Net, r, c, out float3 down, out float3 face))
                    {
                        _cloth.FromLook[i] = math.mul(math.inverse(quaternion.LookRotation(down, face)), _knots[i].rotation);
                        _cloth.Depth[i] = math.dot(_cloth.At[i] - (_cloth.At[r * n + (c + n - 1) % n] + _cloth.At[beside]) * .5f, face);
                    }
                    if (r > 0) along.Add(new DrapeStep.Thread { A = i - n, B = i, Rest = Apart(i - n, i), Longest = Apart(i - n, i), Shortest = Apart(i - n, i) * .8f });
                    if (c == n - 1 && !_cloth.Net.Ring) continue;
                    float width = Apart(i, beside);
                    if (r > 0) round.Add(new DrapeStep.Thread { A = i, B = beside, Rest = width, Longest = width * slack, Shortest = width * .8f });
                    if (r == 0) continue;
                    foreach ((int a, int b) in new[] { (i - n, beside), (beside - n, i) })
                    {
                        float woven = Apart(a, b);
                        askew.Add(new DrapeStep.Thread { A = a, B = b, Rest = Mathf.Sqrt(woven * woven + width * width * (slack * slack - 1f)) * 1.03f, Longest = woven * 9f, Shortest = woven * .7f });
                    }
                }
            }
            _cloth.Along = new NativeArray<DrapeStep.Thread>(along.ToArray(), Allocator.Persistent);
            _cloth.Round = new NativeArray<DrapeStep.Thread>(round.ToArray(), Allocator.Persistent);
            _cloth.Askew = new NativeArray<DrapeStep.Thread>(askew.ToArray(), Allocator.Persistent);
        }

        public void Settle()
        {
            Finish();
            PutOn(StepsToSettle);
        }

        private void PutOn(int steps)
        {
            ReadBody();
            ReadBody(); // twice: nothing has moved
            // The garment is put on a body that stands straight, and then the legs go where they are now: they must take the cloth along, not end up beside it.
            for (int k = 0; k < _limbs.Length; k++)
            {
                DrapeStep.Limb limb = _body[k];
                limb.A0 = _carrier.TransformPoint(_limbs[k].StoodA);
                limb.B0 = _carrier.TransformPoint(_limbs[k].StoodB);
                _body[k] = limb;
            }
            for (int i = 0; i < _knots.Length; i++) { _cloth.At[i] = math.transform(_cloth.Net.Now, _cloth.Cut[i]); _cloth.Speed[i] = float3.zero; }
            Run(steps / StepsPerSecond, steps);
            _unrested = ComesToRest - steps / StepsPerSecond;
        }

        /// <summary>
        /// Somebody looks again. The cloth went along with the hips meanwhile; now the legs go from where they were to where they are and take it with them,
        /// in a few steps. Putting it on anew needs hundreds, and the game would stand still for them.
        /// </summary>
        private void Wake()
        {
            if (_cloth.Lying != IsLying) { PutOn(StepsToPutOn); return; } // has got up or lain down
            float4x4 along = math.mul(_carrier.localToWorldMatrix, math.inverse(_cloth.Net.Now));
            for (int i = 0; i < _knots.Length; i++) { _cloth.At[i] = math.transform(along, _cloth.At[i]); _cloth.Speed[i] = float3.zero; }
            for (int k = 0; k < _limbs.Length; k++) _body[k] = Carried(_body[k], along);
            _cloth.Scabbard = Carried(_cloth.Scabbard, along);
            _cloth.Net.Now = _carrier.localToWorldMatrix;
            ReadBody();
            Run(StepsToWake / StepsPerSecond, StepsToWake);
        }

        private static DrapeStep.Limb Carried(DrapeStep.Limb limb, float4x4 along)
        {
            limb.A1 = math.transform(along, limb.A1);
            limb.B1 = math.transform(along, limb.B1);
            return limb;
        }

        private bool IsLying => _hips.up.y < .6f * _hipsUp;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            using var cost = Cost.Auto();
            bool seen = NeverRests || _unrested > 0f;
            _unrested -= dt;
            foreach (Renderer skin in _skins) seen |= skin.isVisible;
            if (!seen) { _asleep = true; return; } // nobody looks: no work
            Vector3 was = _cloth.Net.Now.c3.xyz, faced = _cloth.Net.Now.c0.xyz;
            if (_asleep) { _asleep = false; Wake(); return; }
            if (Resting) { if (Calm) Follow(0f); return; }
            if (Seated >= 1f) { Sit(); return; }
            if (Vector3.Distance(_carrier.position, was) > Leap * Mathf.Max(dt, .016f) || Vector3.Angle(_carrier.right, faced) > 70f) { PutOn(StepsToPutOn); return; } // moved to another place
            ReadBody();
            Prepare(Mathf.Min(dt, .05f), StepsFor(dt));
            _job = _cloth.Schedule();
            JobHandle.ScheduleBatchedJobs();
            _pending = true;
            ClothEnd.Await(this);
        }

        private JobHandle _job;
        private bool _pending;

        /// <summary>Waits for what was begun in this frame and puts it on.</summary>
        internal void Finish()
        {
            if (!_pending) return;
            using var cost = Cost.Auto();
            _pending = false;
            _job.Complete();
            Wear(_cloth.Time);
            // Should a leg ever come out beside the cloth, it would stay there: put the skirt on anew.
            if ((_sinceLook += _cloth.Time) < LooksEvery) return;
            _sinceLook = 0f;
            bool escaped = !Calm && !_cloth.Lying && Seated <= 0f && Escaped() > 1;
            if (escaped && _escaped) PutOn(StepsToPutOn);
            _escaped = escaped;
        }

        /// <summary>The body has moved for so long.</summary>
        public void Advance(float dt)
        {
            Finish();
            ReadBody();
            Run(Mathf.Min(dt, .05f), StepsFor(dt));
        }

        private int StepsFor(float dt) => Mathf.Clamp(Mathf.CeilToInt(dt * (Coarse ? StepsPerSecond * .5f : StepsPerSecond)), 2, MostSteps);

        private void ReadBody()
        {
            _cloth.Net.Was = _cloth.Net.Now;
            _cloth.Net.Now = _carrier.localToWorldMatrix;
            for (int k = 0; k < _limbs.Length; k++)
            {
                Vector3 from = _limbs[k].From.position, to = _limbs[k].To.position;
                _body[k] = Moved(_body[k], Vector3.LerpUnclamped(from, to, _limbs[k].Start) + _hips.TransformVector(_limbs[k].Aside), Vector3.LerpUnclamped(from, to, _limbs[k].End));
            }
            if (_sword == null || _sword.Scabbard == null) return;
            _cloth.Scabbard = Moved(_cloth.Scabbard, _sword.ScabbardPoint(0f), _sword.ScabbardPoint(_sword.ScabbardLength * .5f)); // it is curved; only this half comes near the cloth
            _cloth.Scabbard.RadiusA = _cloth.Scabbard.RadiusB = ScabbardRadius;
        }

        private static DrapeStep.Limb Moved(DrapeStep.Limb limb, Vector3 a, Vector3 b)
        {
            limb.A0 = limb.A1; limb.B0 = limb.B1;
            limb.A1 = a; limb.B1 = b;
            return limb;
        }

        private void Run(float seconds, int steps)
        {
            Prepare(seconds, steps);
            _cloth.Run();
            Wear(seconds);
        }

        private void Prepare(float seconds, int steps)
        {
            _cloth.Time = seconds;
            _cloth.Steps = steps;
            _cloth.Clock = Time.time;
            _cloth.Floor = transform.position.y + .012f;
            _cloth.Lying = IsLying;
            _cloth.Fallen = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, .6f, _hips.up.y / _hipsUp));
            if (_cloth.Fallen > 0f) FollowLegs();
            _cloth.Weight = fabric.weight; _cloth.Stiffness = fabric.stiffness; _cloth.Pleats = fabric.pleats; _cloth.Rub = fabric.rub; _cloth.Calm = fabric.calm; _cloth.Friction = fabric.friction; _cloth.Swallowed = fabric.swallows; _cloth.Fall = fabric.fall;
        }

        private void Wear(float seconds)
        {
            if (Seated > 0f) Spread(Seated >= 1f ? 1f : 1f - Mathf.Exp(-60f * Seated * Seated * Seated * Seated * seconds));
            if (Quilt != null) PressDown();
            if (Calm) { Follow(1f - Mathf.Exp(-4f * seconds)); return; }
            _follows = false;
            for (int i = 0; i < _knots.Length; i++) _knots[i].SetPositionAndRotation(_cloth.At[i], _cloth.Turn[i]);
        }

        private bool _follows;
        private Vector3[] _keptAt;
        private Quaternion[] _keptTurn;

        /// <summary>From where the knots were, seen from the hips, a part of the way to where they should be. The Animator puts them back in every frame, so it is kept here.</summary>
        private void Follow(float share)
        {
            _keptAt ??= new Vector3[_knots.Length];
            _keptTurn ??= new Quaternion[_knots.Length];
            if (!_follows) share = 1f;
            _follows = true;
            Quaternion hips = _hips.rotation, back = Quaternion.Inverse(hips);
            for (int i = 0; i < _knots.Length; i++)
            {
                if (share > 0f)
                {
                    _keptAt[i] = Vector3.Lerp(_keptAt[i], _hips.InverseTransformPoint(_cloth.At[i]), share);
                    _keptTurn[i] = Quaternion.Slerp(_keptTurn[i], back * (Quaternion)_cloth.Turn[i], share);
                }
                _knots[i].SetPositionAndRotation(_hips.TransformPoint(_keptAt[i]), hips * _keptTurn[i]);
            }
        }

        private void PressDown()
        {
            for (int i = 2 * Columns; i < _knots.Length; i++)
            {
                float3 at = _cloth.At[i];
                float most = Quilt.Ceiling(at) - .045f; // between its knots a crumpled skirt stands out so far
                if (at.y <= most) continue;
                _cloth.At[i] = new float3(at.x, most, at.z);
                float3 speed = _cloth.Speed[i];
                _cloth.Speed[i] = new float3(speed.x, math.min(speed.y, 0f), speed.z);
            }
        }

        private void Sit()
        {
            // Whoever sits hardly moves: the skirt goes along with the hips, and is spread anew only when they really shifted.
            if (Vector3.Distance(_carrier.position, _cloth.Net.Now.c3.xyz) < .002f && Vector3.Angle(_carrier.forward, _cloth.Net.Now.c2.xyz) < .4f) return;
            ReadBody();
            Spread(1f);
            for (int i = 0; i < _knots.Length; i++) _knots[i].SetPositionAndRotation(_cloth.At[i], _cloth.Turn[i]);
        }

        /// <summary>Lays the skirt over the lap, or a part of the way there.</summary>
        private void Spread(float share)
        {
            const int sewn = 1; // down to this row it is stitched to the body
            float size = animator.transform.lossyScale.y;
            Quaternion facing = transform.rotation, inverse = Quaternion.Inverse(facing);
            Vector3 root = transform.position;
            int n = Columns;
            for (int c = 0; c < n; c++)
            {
                Vector3 belt = inverse * (_carrier.TransformPoint(_cloth.Cut[sewn * n + c]) - root) / size;
                Vector3 stood = _onLegs[(Rows - 1) * n + c].Stood;
                Vector2 way = new Vector2(stood.x, stood.z).normalized;
                for (int r = 0; r < Rows; r++)
                {
                    int i = r * n + c;
                    bool lies = false;
                    Vector3 place = r <= sewn ? _carrier.TransformPoint(_cloth.Cut[i])
                        : root + facing * Lap.Point(belt, way, (_cloth.Reach[i] - _cloth.Reach[sewn * n + c]) / size, Raised, out lies) * size;
                    if (Astride && r > sewn) (place, lies) = (AlongLeg(root + facing * belt * size, way, (_cloth.Reach[i] - _cloth.Reach[sewn * n + c])), false);
                    if (Astride && r > sewn && Hangs > 0f) place = Vector3.Lerp(place, _hips.position + facing * _onLegs[i].Stood, Hangs);
                    if (lies) place.y = Mathf.Max(place.y, OverLegs(place, .032f * size));
                    _cloth.At[i] = Vector3.Lerp(_cloth.At[i], place, share);
                    _cloth.Speed[i] = (Vector3)_cloth.Speed[i] * (1f - share);
                }
            }
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < n; c++)
            {
                int i = r * n + c;
                if (DrapeStep.Look(_cloth.At, _cloth.Net, r, c, out float3 along, out float3 face)) _cloth.Turn[i] = Quaternion.Slerp(_cloth.Turn[i], math.mul(quaternion.LookRotation(along, face), _cloth.FromLook[i]), share);
            }
            // The pleats stay pressed in: every other fold stands out a little.
            for (int r = sewn + 1; r < Rows; r++)
            for (int c = 0; c < n; c++)
            {
                int i = r * n + c;
                if (DrapeStep.Look(_cloth.At, _cloth.Net, r, c, out _, out float3 face)) _cloth.Out[i] = face * (_cloth.Depth[i] * .3f * share);
                else _cloth.Out[i] = float3.zero;
            }
            for (int i = (sewn + 1) * n; i < _knots.Length; i++) _cloth.At[i] += _cloth.Out[i];
        }

        /// <summary>A place on the skirt of a rider. It parts over the saddle: every thread goes from the belt to the thigh of its side, along it over the knee and down the shin,
        /// those from the front over the leg, those from behind under it.</summary>
        /// <param name="along">Metres of cloth from the belt.</param>
        private Vector3 AlongLeg(Vector3 belt, Vector2 way, float along)
        {
            int leg = way.x < 0f ? 0 : 3;
            Transform thigh = _limbs[leg].From, knee = _limbs[leg].To, foot = _limbs[leg + 1].To;
            Vector3 a = thigh.position, b = knee.position, c = foot.position, right = _hips.TransformDirection(_hipsRight), side = way.x < 0f ? -right : right;
            float upper = Vector3.Distance(a, b), size = animator.transform.lossyScale.y, waist = .13f * size, on = along - waist;
            Vector3 On(float s) => s < upper ? Vector3.LerpUnclamped(a, b, s / upper) : b + (c - b).normalized * (s - upper);
            const float bends = .09f; // the cloth goes round the knee, not into the angle of it
            Vector3 middle = (On(on - bends) + On(on) * 2f + On(on + bends)) * .25f, down = (On(on + bends) - On(on - bends)).normalized;
            Vector3 outwards = Vector3.ProjectOnPlane(side, down).normalized, front = Vector3.Cross(down, outwards) * (way.x < 0f ? 1f : -1f);
            float angle = Mathf.Atan2(way.y, Mathf.Abs(way.x)) * 1.12f, far = Mathf.Lerp(.100f, .170f, Mathf.InverseLerp(0f, .75f, on)) * size, aside = Mathf.Lerp(.095f, .108f, Mathf.InverseLerp(0f, .75f, on)) * size; // full before and behind the leg, close beside it
            Vector3 place = middle + outwards * (Mathf.Cos(angle) * aside) + front * (Mathf.Sin(angle) * far);
            return Vector3.Lerp(belt, place, Mathf.SmoothStep(0f, 1f, along / (waist + .10f * size)));
        }

        /// <summary>How high cloth must lie at this place to be over thighs and shins, with so much to spare.</summary>
        private float OverLegs(Vector3 place, float spare)
        {
            float top = float.MinValue;
            for (int k = 0; k < 5; k++)
            {
                if (k == 2) continue; // a foot
                Vector3 a = _body[k].A1, along = (Vector3)_body[k].B1 - a;
                var flat = new Vector2(along.x, along.z);
                float t = Mathf.Clamp01(Vector2.Dot(new Vector2(place.x - a.x, place.z - a.z), flat) / Mathf.Max(1e-5f, flat.sqrMagnitude));
                Vector3 leg = a + along * t;
                float thick = Mathf.Lerp(_body[k].RadiusA, _body[k].RadiusB, t) + spare, beside = new Vector2(place.x - leg.x, place.z - leg.z).magnitude;
                if (beside < thick) top = Mathf.Max(top, leg.y + Mathf.Sqrt(thick * thick - beside * beside));
            }
            return top;
        }

        private void FollowLegs()
        {
            Vector3 leftThigh = (_body[0].B1 - _body[0].A1), leftShin = (_body[1].B1 - _body[1].A1), rightThigh = (_body[3].B1 - _body[3].A1), rightShin = (_body[4].B1 - _body[4].A1);
            for (int i = 0; i < _knots.Length; i++)
            {
                OnLegs p = _onLegs[i];
                Vector3 left = Vector3.Lerp(_leftThigh.TransformPoint(p.LeftThigh), _leftShin.TransformPoint(p.LeftShin), p.Low), right = Vector3.Lerp(_rightThigh.TransformPoint(p.RightThigh), _rightShin.TransformPoint(p.RightShin), p.Low);
                _cloth.Worn[i] = Vector3.Lerp(left, right, p.Right);
                _cloth.WornAlong[i] = Vector3.Lerp(Vector3.Lerp(leftThigh, leftShin, p.Low), Vector3.Lerp(rightThigh, rightShin, p.Low), p.Right).normalized;
            }
        }

        /// <summary>The most any thread from belt to hem is longer than it was woven; 0 is cloth that does not stretch at all.</summary>
        public float Stretched() => Stretched(out _);

        public float Stretched(out string where)
        {
            float most = 0f;
            int at = 0;
            foreach (DrapeStep.Thread t in _cloth.Along)
            {
                float now = math.distance(_cloth.At[t.A], _cloth.At[t.B]) / t.Longest - 1f;
                if (now > most) { most = now; at = t.B; }
            }
            where = $"{at / Columns}_{at % Columns}{(_cloth.Lying ? " lying" : "")}";
            return most;
        }

        /// <summary>How many places of the legs, from the thigh to above the ankle, are not inside the skirt. Where the hem is higher there is nothing to be inside of.</summary>
        public int Escaped()
        {
            int places = 0;
            for (int k = 0; k < 5; k++)
            {
                if (k == 2) continue; // feet
                for (float s = .3f; s < .95f; s += .2f) if (!Inside(Vector3.Lerp(_body[k].A1, _body[k].B1, s))) places++;
            }
            return places;
        }

        private bool Inside(Vector3 p)
        {
            bool inside = false;
            for (int c = 0; c < Columns; c++)
            {
                if (!Level(c, p.y, out Vector3 a) || !Level(c + 1, p.y, out Vector3 b)) return true;
                if (a.z > p.z != b.z > p.z && p.x < (b.x - a.x) * (p.z - a.z) / (b.z - a.z) + a.x) inside = !inside;
            }
            return inside;
        }

        private bool Level(int column, float y, out Vector3 at)
        {
            at = default;
            if (Point(0, column).y < y) return false;
            for (int r = 1; r < Rows; r++)
            {
                Vector3 a = Point(r - 1, column), b = Point(r, column);
                if (b.y > y) continue;
                at = Vector3.Lerp(a, b, Mathf.InverseLerp(a.y, b.y, y));
                return true;
            }
            return false;
        }
    }
}
