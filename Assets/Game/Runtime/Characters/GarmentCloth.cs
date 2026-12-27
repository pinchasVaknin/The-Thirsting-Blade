using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Makes the sleeves of a person behave as cloth; what hangs, like a skirt, is moved by <see cref="HangingCloth"/>. The model brings nets of bones, one per loose piece (Tools/AssetPipeline/cloth.py);
    /// their names say which piece, row and column they are, and which are sewn to the body. ClothStep moves them.
    /// </summary>
    [DefaultExecutionOrder(110)] // after the body has taken its final pose
    public sealed class GarmentCloth : MonoBehaviour, ICloth
    {
        public const string Prefix = "Cloth_";
        private const string Sleeve = "Sleeve";
        private const float StepsPerSecond = 480f;
        private const int MostSteps = 14, StepsToSettle = 480, StepsToPutOn = 48, StepsToWake = 24;

        [SerializeField] private Animator animator;

        private struct Bones { public Transform From, To; public Vector3 Aside; public float Part; }

        private Transform[] _knots;
        private Transform[] _carriers;
        private Transform[] _ends;              // the forearm
        private Transform[] _wrists;
        private Quaternion[] _straight;         // the forearm in the T-pose, seen from the upper arm
        private Quaternion[] _hang;             // the upper arm in the T-pose, seen from the shoulder
        private Vector3[] _reachOut;            // where it points then
        private Bones[] _limbs;
        private Renderer[] _skins;
        private ClothStep _cloth;
        private NativeArray<ClothStep.Piece> _pieces;
        private NativeArray<ClothStep.Limb> _body;
        private Transform _hips;
        private float _hipsUp;
        private bool _asleep;
        private Vector3 _hipsWere;
        private (float4x4 upper, float4x4 fore)[] _were;

        /// <summary>Keeps moving when no camera looks: for filming.</summary>
        public bool NeverRests { get; set; }

        public int Pieces => _carriers.Length;
        public string PieceName(int piece) => _knots[_pieces[piece].First].name.Split('_')[1];
        public int Rows(int piece) => _pieces[piece].Rows;
        public int Columns(int piece) => _pieces[piece].Columns;
        public Vector3 Point(int piece, int row, int column) => _cloth.At[_pieces[piece].First + row * _pieces[piece].Columns + column % _pieces[piece].Columns];

        /// <summary>The most any thread is longer than it was woven; 0 is cloth that does not stretch at all.</summary>
        public float Stretched() => Stretched(out _);

        public float Stretched(out string where)
        {
            float most = 0f;
            int a = 0, b = 0;
            foreach (ClothStep.Thread t in _cloth.Threads)
            {
                float now = t.Pull < 1f ? 0f : math.distance(_cloth.At[t.A], _cloth.At[t.B]) / t.Longest - 1f;
                if (now > most) { most = now; a = t.A; b = t.B; }
            }
            where = $"{_knots[a].name}-{_knots[b].name}";
            return most;
        }

        /// <summary>How many rings of a sleeve are not around the arm at this moment.</summary>
        public int Slipped(int piece)
        {
            int rings = 0;
            for (int left = _cloth.Slipped[piece]; left != 0; left &= left - 1) rings++;
            return rings;
        }

        public bool Slipped(int piece, int row) => (_cloth.Slipped[piece] >> row & 1) != 0;

        public static bool IsWornBy(Animator animator)
        {
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true)) if (bone.name.StartsWith(Prefix + Sleeve)) return true;
            return false;
        }

        private void Awake()
        {
            Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
            _skins = animator.GetComponentsInChildren<Renderer>();
            var nets = new SortedDictionary<string, List<Transform>>(System.StringComparer.Ordinal);
            foreach (Transform bone in animator.GetComponentsInChildren<Transform>(true))
            {
                if (!bone.name.StartsWith(Prefix + Sleeve)) continue;
                string piece = bone.name.Split('_')[1];
                if (!nets.TryGetValue(piece, out List<Transform> net)) nets.Add(piece, net = new List<Transform>());
                net.Add(bone);
            }

            var knots = new List<Transform>();
            _carriers = new Transform[nets.Count];
            _ends = new Transform[nets.Count];
            _wrists = new Transform[nets.Count];
            _straight = new Quaternion[nets.Count];
            _hang = new Quaternion[nets.Count];
            _reachOut = new Vector3[nets.Count];
            _pieces = new NativeArray<ClothStep.Piece>(nets.Count, Allocator.Persistent);
            int at = 0, sleeves = 0;
            foreach (KeyValuePair<string, List<Transform>> net in nets)
            {
                net.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                string[] last = net.Value[net.Value.Count - 1].name.Split('_');
                bool left = net.Key.EndsWith("Left");
                _carriers[at] = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                _pieces[at] = new ClothStep.Piece { First = knots.Count, Rows = int.Parse(last[2]) + 1, Columns = int.Parse(last[3]) + 1, Arm = left ? 0 : 2 };
                sleeves |= 1 << at;
                _ends[at] = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                _wrists[at] = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                _straight[at] = _ends[at].localRotation;
                _hang[at] = _carriers[at].localRotation;
                _reachOut[at] = _carriers[at].parent.InverseTransformDirection(_ends[at].position - _carriers[at].position).normalized;
                knots.AddRange(net.Value);
                at++;
            }
            _knots = knots.ToArray();
            int leftSleeve = 0, rightSleeve = 0;
            for (int p = 0; p < _pieces.Length; p++) { if (_pieces[p].Arm == 0) leftSleeve = 1 << p; if (_pieces[p].Arm == 2) rightSleeve = 1 << p; }

            var limbs = new List<Bones>();
            var body = new List<ClothStep.Limb>();
            float size = animator.transform.lossyScale.y; // the measures below are those of the shared body; around the arm of a child they would pull the sleeve long
            void Limb(HumanBodyBones from, HumanBodyBones to, float a, float b, int touches, float aside = 0f, float part = 1f)
            {
                limbs.Add(new Bones { From = Bone(from), To = Bone(to), Aside = Vector3.right * (aside * size), Part = part });
                body.Add(new ClothStep.Limb { RadiusA = a * size, RadiusB = b * size, Touches = touches });
            }
            const float palm = 1.3f; // a sleeve reaches past the wrist: the arm goes on into the hand, or the cuff would count as fallen off
            Limb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, .066f, .066f, leftSleeve);
            Limb(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, .066f, .044f, leftSleeve, part: palm);
            Limb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, .066f, .066f, rightSleeve);
            Limb(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, .066f, .044f, rightSleeve, part: palm);
            Limb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, .115f, .092f, sleeves);
            Limb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, .115f, .092f, sleeves);
            Limb(HumanBodyBones.Hips, HumanBodyBones.UpperChest, .10f, .10f, sleeves, .04f);
            Limb(HumanBodyBones.Hips, HumanBodyBones.UpperChest, .10f, .10f, sleeves, -.04f);
            _limbs = limbs.ToArray();
            _hips = Bone(HumanBodyBones.Hips);
            _hipsUp = _hips.up.y; // standing
            _body = new NativeArray<ClothStep.Limb>(body.ToArray(), Allocator.Persistent);
            _were = new (float4x4, float4x4)[_pieces.Length];
            Weave();
            PutOn(StepsToPutOn);
        }

        private void OnDestroy()
        {
            if (!_pieces.IsCreated) return;
            _pieces.Dispose(); _body.Dispose();
            _cloth.Threads.Dispose(); _cloth.Cut.Dispose(); _cloth.CutEnd.Dispose(); _cloth.Bend.Dispose(); _cloth.Hold.Dispose(); _cloth.Shape.Dispose(); _cloth.Anchor.Dispose(); _cloth.Reach.Dispose();
            _cloth.Wander.Dispose(); _cloth.Slide.Dispose(); _cloth.Axis.Dispose(); _cloth.AxisEnd.Dispose(); _cloth.FromLook.Dispose(); _cloth.CutTurn.Dispose(); _cloth.Fitted.Dispose(); _cloth.At.Dispose(); _cloth.Speed.Dispose(); _cloth.Before.Dispose(); _cloth.Turn.Dispose(); _cloth.Slipped.Dispose();
        }

        /// <summary>Measures the garment as it was sewn: the body stands in its T-pose now.</summary>
        private void Weave()
        {
            int count = _knots.Length;
            NativeArray<T> New<T>() where T : unmanaged => new NativeArray<T>(count, Allocator.Persistent);
            _cloth = new ClothStep
            {
                Pieces = _pieces, Limbs = _body, Cut = New<float3>(), CutEnd = New<float3>(), Bend = New<float>(), Hold = New<float>(), Shape = New<float>(), Anchor = New<int>(), Reach = New<float>(), Wander = New<float>(), Slide = New<float>(), Axis = New<float3>(), AxisEnd = New<float3>(),
                FromLook = New<quaternion>(), CutTurn = New<quaternion>(), Fitted = New<float>(), At = New<float3>(), Speed = New<float3>(), Before = New<float3>(), Turn = New<quaternion>(), Slipped = new NativeArray<int>(_pieces.Length, Allocator.Persistent),
            };
            for (int i = 0; i < count; i++) { _cloth.At[i] = _knots[i].position; _cloth.Turn[i] = _knots[i].rotation; }

            var threads = new List<ClothStep.Thread>();
            for (int p = 0; p < _pieces.Length; p++)
            {
                ClothStep.Piece piece = _pieces[p];
                int n = piece.Columns, first = threads.Count;
                void Thread(int r, int c, int down, int round, float longest, float shortest, float pull, float push)
                {
                    if (r + down >= piece.Rows) return;
                    int a = piece.First + r * n + c, b = piece.First + (r + down) * n + (c + round + n) % n;
                    float woven = math.distance(_cloth.At[a], _cloth.At[b]);
                    threads.Add(new ClothStep.Thread { A = a, B = b, Longest = woven * longest, Shortest = woven * shortest, Pull = pull, Push = push });
                }
                for (int r = 0; r < piece.Rows; r++)
                {
                    float low = r / (piece.Rows - 1f), bend = 0f;
                    Vector3 axis = Vector3.zero;
                    // Where the arm passes through this ring.
                    float3 centre = float3.zero;
                    for (int c = 0; c < n; c++) centre += _cloth.At[piece.First + r * n + c] / n;
                    Vector3 upper = _carriers[p].position, fore = _ends[p].position, tip = _wrists[p].position;
                    bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.06f, .06f, Vector3.Dot((Vector3)centre - fore, (fore - upper).normalized)));
                    Vector3 way = Vector3.Lerp((fore - upper).normalized, (tip - fore).normalized, bend).normalized;
                    axis = bend > 0f ? fore + way * Vector3.Dot((Vector3)centre - fore, way) : upper + (fore - upper) * (Vector3.Dot((Vector3)centre - upper, fore - upper) / (fore - upper).sqrMagnitude);
                    for (int c = 0; c < n; c++)
                    {
                        int i = piece.First + r * n + c;
                        _cloth.Cut[i] = _carriers[p].InverseTransformPoint(_knots[i].position);
                        _cloth.CutTurn[i] = Quaternion.Inverse(_carriers[p].rotation) * _knots[i].rotation;
                        _cloth.Bend[i] = bend;
                        _cloth.Axis[i] = _carriers[p].InverseTransformPoint(axis);
                        _cloth.AxisEnd[i] = _ends[p].InverseTransformPoint(axis);
                        _cloth.Slide[i] = r == 1 ? .012f : r == 2 ? .05f : Mathf.Lerp(.15f, .055f, (r - 3f) / (piece.Rows - 4f)); // a bent elbow gathers the cloth inside and needs more of it outside; the cuff stays at the wrist; next to the shoulder the sleeve may not creep under it
                        _cloth.Wander[i] = Mathf.Cos(60f * Mathf.Deg2Rad); // with the angle between two knots this stays under half a turn, so the ring cannot open
                        _cloth.CutEnd[i] = _ends[p].InverseTransformPoint(_knots[i].position);
                        _cloth.Hold[i] = _knots[i].name.EndsWith("_held") ? 1f : 0f;
                        _cloth.Shape[i] = r == 1 ? 1800f : r == 2 ? 300f : r >= piece.Rows - 2 ? 200f : 12f; // the cuff is kept at the wrist, along the arm; round the elbow the cloth finds its own folds
                        _cloth.Fitted[i] = r <= 1 ? 1f : r == 2 ? .6f : 0f;
                        if (ClothStep.Look(_cloth.At, piece, r, c, out quaternion look)) _cloth.FromLook[i] = math.mul(math.inverse(look), _knots[i].rotation);
                        else _cloth.FromLook[i] = quaternion.identity;

                        Thread(r, c, 1, 0, r < 2 ? 1f : 1.1f, .85f, 1f, .16f); // along
                        Thread(r, c, 0, 1, r < 2 ? 1f : 1.06f, .3f, 1f, .06f); // round
                        Thread(r, c, 1, 1, 1.12f, .7f, .5f, .04f); // across: cloth gives a little on the bias
                        Thread(r, c, 1, -1, 1.12f, .7f, .5f, .04f);
                        Thread(r, c, 2, 0, r < 1 ? 1f : 1.1f, r >= piece.Rows - 4 ? .97f : .88f, 1f, r >= piece.Rows - 4 ? .5f : .12f); // the hem of a cuff is sewn double: it does not turn over
                        Thread(r, c, 0, 2, 1.1f, .5f, .5f, .03f);
                    }
                }
                MeasureReach(piece, threads, first);
            }
            _cloth.Threads = new NativeArray<ClothStep.Thread>(threads.ToArray(), Allocator.Persistent);
        }

        /// <summary>For every knot the nearest sewn one, going along the threads. No pull can ever take it farther away than the cloth between them.</summary>
        private void MeasureReach(ClothStep.Piece piece, List<ClothStep.Thread> threads, int first)
        {
            for (int i = piece.First; i < piece.First + piece.Knots; i++) { _cloth.Reach[i] = _cloth.Hold[i] > 0f ? 0f : float.MaxValue; _cloth.Anchor[i] = i; }
            for (bool better = true; better;)
            {
                better = false;
                for (int k = first; k < threads.Count; k++)
                {
                    ClothStep.Thread t = threads[k];
                    if (t.Pull < 1f) continue;
                    better |= Nearer(t.A, t.B, t.Longest) | Nearer(t.B, t.A, t.Longest);
                }
            }
        }

        private bool Nearer(int from, int to, float length)
        {
            if (_cloth.Reach[from] + length >= _cloth.Reach[to] - 1e-5f) return false;
            _cloth.Reach[to] = _cloth.Reach[from] + length;
            _cloth.Anchor[to] = _cloth.Anchor[from];
            return true;
        }

        /// <summary>Lets the cloth come to rest on the body as it stands now.</summary>
        public void Settle() => PutOn(StepsToSettle);

        private void PutOn(int steps)
        {
            ReadBody();
            ReadBody(); // twice: nothing has moved
            for (int p = 0; p < _pieces.Length; p++)
                for (int i = _pieces[p].First; i < _pieces[p].First + _pieces[p].Knots; i++) { _cloth.At[i] = math.lerp(math.transform(_pieces[p].Now, _cloth.Cut[i]), math.transform(_pieces[p].EndNow, _cloth.CutEnd[i]), _cloth.Bend[i]); _cloth.Speed[i] = float3.zero; }
            Run(steps / StepsPerSecond, steps);
        }

        /// <summary>Somebody looks again: the sleeves go along with the arms from where they were left, and only a few steps are needed. Putting them on anew takes hundreds, and the game would stand still for them.</summary>
        private void Wake()
        {
            for (int p = 0; p < _pieces.Length; p++) _were[p] = (_pieces[p].Now, _pieces[p].EndNow);
            ReadBody();
            ReadBody(); // twice: nothing has moved
            for (int p = 0; p < _pieces.Length; p++)
            {
                float4x4 upper = math.mul(_pieces[p].Now, math.inverse(_were[p].upper)), fore = math.mul(_pieces[p].EndNow, math.inverse(_were[p].fore));
                for (int i = _pieces[p].First; i < _pieces[p].First + _pieces[p].Knots; i++)
                {
                    _cloth.At[i] = math.lerp(math.transform(upper, _cloth.At[i]), math.transform(fore, _cloth.At[i]), _cloth.Bend[i]);
                    _cloth.Speed[i] = float3.zero;
                }
            }
            Run(StepsToWake / StepsPerSecond, StepsToWake);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool seen = NeverRests;
            foreach (Renderer skin in _skins) seen |= skin.isVisible;
            if (!seen) { _asleep = true; return; } // nobody looks: no work
            bool elsewhere = (_hips.position - _hipsWere).sqrMagnitude > 1f;
            if (_asleep) { _asleep = false; Wake(); return; }
            if (elsewhere) { PutOn(StepsToPutOn); return; }
            ReadBody();
            Run(Mathf.Min(dt, .05f), Mathf.Clamp(Mathf.CeilToInt(dt * StepsPerSecond), 2, MostSteps));
        }

        private void ReadBody()
        {
            _hipsWere = _hips.position;
            for (int p = 0; p < _pieces.Length; p++)
            {
                ClothStep.Piece piece = _pieces[p];
                piece.Was = piece.Now;
                piece.Now = _carriers[p].localToWorldMatrix;
                if (_ends[p] != null)
                {
                    piece.EndWas = piece.EndNow;
                    // The shoulder of a sleeve swings with the arm but does not turn about it when the hand turns over.
                    Transform arm = _carriers[p], shoulder = arm.parent;
                    Quaternion swing = Quaternion.FromToRotation(_reachOut[p], shoulder.InverseTransformDirection(_ends[p].position - arm.position));
                    Quaternion upper = shoulder.rotation * swing * _hang[p];
                    piece.Now = Matrix4x4.TRS(arm.position, upper, arm.lossyScale);
                    Quaternion bend = Quaternion.FromToRotation(_ends[p].position - arm.position, _wrists[p].position - _ends[p].position);
                    piece.EndNow = Matrix4x4.TRS(_ends[p].position, bend * upper * _straight[p], _ends[p].lossyScale);
                }
                _pieces[p] = piece;
            }
            Quaternion facing = animator.transform.rotation;
            for (int k = 0; k < _limbs.Length; k++)
            {
                ClothStep.Limb limb = _body[k];
                limb.A0 = limb.A1; limb.B0 = limb.B1;
                Vector3 aside = facing * _limbs[k].Aside;
                limb.A1 = _limbs[k].From.position + aside;
                limb.B1 = Vector3.LerpUnclamped(_limbs[k].From.position, _limbs[k].To.position, _limbs[k].Part) + aside;
                _body[k] = limb;
            }
        }

        private void Run(float seconds, int steps)
        {
            _cloth.Time = seconds;
            _cloth.Steps = steps;
            _cloth.Clock = Time.time;
            _cloth.Floor = transform.position.y + .012f;
            _cloth.Lying = _hips.up.y < .6f * _hipsUp;
            _cloth.Run();
            for (int i = 0; i < _knots.Length; i++) _knots[i].SetPositionAndRotation(_cloth.At[i], _cloth.Turn[i]);
        }
    }
}
