using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Poses a horse from how fast it goes and turns (<see cref="HorseMotor"/>): when a hoof is down says <see cref="HorseGait"/>, where it is <see cref="HorseLeg"/>, how trunk, neck
    /// and head go with it <see cref="HorseCarriage"/>. Out of sight it is left as it is.
    /// </summary>
    [DefaultExecutionOrder(90)] // before whoever sits on it
    public sealed class HorseBody : MonoBehaviour
    {
        [SerializeField] private HorseMotor motor;

        /// <summary>The ground is looked at a moment ahead, for the trunk follows it softly.</summary>
        private const float Follows = .11f, Tail = 5f;
        private static readonly string[] Names = { "HL", "FL", "HR", "FR" };

        private readonly HorseLeg[] _legs = new HorseLeg[HorseGait.Legs];
        private readonly float[] _tailDown = new float[(int)Tail], _tailAside = new float[(int)Tail];
        private HorseGait _gait;
        private HorseIdle _idle;
        private HorseCourseAhead _way;
        private Part _trunk, _chest, _loin, _croup, _head, _jaw, _earL, _earR;
        private Part[] _neck, _tail;
        private Transform _breath;
        private Vector3 _trunkAt;
        private Camera _eye;
        private float _foreGround, _hindGround, _lean, _bend, _effort, _breathes, _push, _foreAt, _hindAt, _deep;
        private bool _asleep;

        /// <summary>A bone and how it is turned when the horse stands.</summary>
        private readonly struct Part
        {
            public readonly Transform Bone;
            private readonly Quaternion _rest;
            public Part(Transform root, Transform bone) => (Bone, _rest) = (bone, Quaternion.Inverse(root.rotation) * bone.rotation);
            public void Turn(Quaternion to) => Bone.rotation = to * _rest;
        }

        internal HorseLeg[] Legs => _legs;
        internal HorseGait Gait => _gait;
        /// <summary>It is moved now: somebody may see it.</summary>
        public bool IsAwake => !_asleep;
        /// <summary>A hoof comes down: which leg, and how hard, 0..1.</summary>
        public event System.Action<int, float> HoofDown;
        public Transform BitLeft { get; private set; }
        public Transform BitRight { get; private set; }

        private bool _lame, _attentive;
        /// <summary>The leg that hurts is a hind one: 1 the right one, -1 the left one.</summary>
        public const float HurtSide = 1f;
        /// <summary>It rests the leg that hurts, always.</summary>
        public bool Lame { get => _lame; set { _lame = value; if (_idle != null) _idle.Hurts = value ? HurtSide : 0f; } }
        /// <summary>Somebody sits on it.</summary>
        public bool Attentive { get => _attentive; set { _attentive = value; if (_idle != null) _idle.Attentive = value; } }

        /// <summary>0 on its legs, 1 fallen on its right side.</summary>
        public float Over { get; set; }
        /// <summary>Half as thick as its ribs: so high the middle of it lies. And how each joint of a leg gives, top to bottom.</summary>
        private const float LiesHigh = .34f;
        private static readonly float[] ForeGives = { -6f, -14f, 20f, 42f, 30f, 12f }, HindGives = { -20f, 26f, -24f, 26f, 12f };
        private Transform[][] _limbs;
        private Quaternion[][] _limbRest;

        /// <summary>On its side the legs carry nothing: they lie as they are built, a little bent.</summary>
        private void LieLegs(Quaternion chest, Quaternion croup, float over)
        {
            for (int i = 0; i < _limbs.Length; i++)
            {
                bool fore = Names[i][0] == 'F', lower = Names[i][1] == 'R';
                Quaternion way = fore ? chest : croup;
                float[] gives = fore ? ForeGives : HindGives;
                float bent = 0f;
                for (int b = 0; b < _limbs[i].Length; b++)
                {
                    bent += gives[b] * (lower ? 1.25f : .7f);
                    _limbs[i][b].rotation = Quaternion.Slerp(_limbs[i][b].rotation, way * Down(bent) * _limbRest[i][b], over);
                }
            }
        }

        private Quaternion _saddleRest;
        private Vector3 _saddleAt;
        private readonly Transform[] _stirrups = new Transform[2];
        private readonly Quaternion[] _stirrupRest = new Quaternion[2];
        private float _swing, _swingSpeed, _aside, _asideSpeed;
        private Vector3 _wasMoving, _wasAt;

        /// <summary>0..1: a rider has drawn his legs up and to the ribs, and the stirrups go with his feet.</summary>
        public float Gathered { get; set; }
        /// <summary>How far up, back and in they go then, metres.</summary>
        private const float GathersUp = .07f, GathersBack = .055f, GathersIn = .060f, StirrupHangs = .62f;
        private static readonly Vector3 SoleOfStirrup = new Vector3(.335f, .714f, .045f);
        private readonly Vector3[] _stirrupAt = new Vector3[2], _soleAt = new Vector3[2];

        /// <summary>The middle of the sole of a stirrup, moved from there on the saddle. <paramref name="side"/>: -1 left, 1 right.</summary>
        public Vector3 StirrupSole(int side, Vector3 off) { int i = side < 0 ? 0 : 1; return _stirrups[i].TransformPoint(_soleAt[i]) + SaddleWay * off; }

        /// <summary>How the saddle is turned; the horse standing level is no turn from its own.</summary>
        public Quaternion SaddleWay => Saddle.rotation * _saddleRest;
        /// <summary>Where a place on the saddle is now, that is there on the standing horse: right, up, ahead.</summary>
        public Vector3 OnSaddle(Vector3 place) => Saddle.position + SaddleWay * (place - _saddleAt);
        public HorseMotor Motor => motor;
        /// <summary>Where a saddle lies: it goes with the ribs and with nothing else.</summary>
        public Transform Saddle { get; private set; }
        /// <summary>Carries a bridle.</summary>
        public Transform Head => _head.Bone;
        /// <summary>Whoever it may look at when it stands.</summary>
        public Transform Stranger { get; set; }

        /// <summary>Standing, it eats from the ground for so many seconds.</summary>
        public void Graze(float seconds) => _idle.Graze(seconds);

        private void Awake() => Ready();

        /// <summary>Learns how it is built while it still stands as it was modelled.</summary>
        public void Ready()
        {
            if (_gait != null) return;
            _gait = new HorseGait(motor.Definition.paces);
            _idle = new HorseIdle(name.Length * 7 + 3);
            var bones = GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Part Of(string bone) => new Part(transform, bones[bone]);
            (_trunk, _chest, _loin, _croup, _head, _jaw, _earL, _earR) = (Of("Trunk"), Of("Chest"), Of("Loin"), Of("Croup"), Of("Head"), Of("Jaw"), Of("EarL"), Of("EarR"));
            _neck = new[] { Of("Neck0"), Of("Neck1"), Of("Neck2") };
            _tail = Enumerable.Range(0, (int)Tail).Select(i => Of("Tail" + i)).ToArray();
            (_breath, Saddle) = (bones["Breath"], bones["Saddle"]);
            (BitLeft, BitRight, _stirrups[0], _stirrups[1]) = (bones["BitL"], bones["BitR"], bones["StirrupL"], bones["StirrupR"]);
            (_saddleRest, _saddleAt) = (Quaternion.Inverse(Saddle.rotation) * transform.rotation, transform.InverseTransformPoint(Saddle.position));
            for (int i = 0; i < 2; i++) (_stirrupRest[i], _stirrupAt[i], _soleAt[i]) = (_stirrups[i].localRotation, _stirrups[i].localPosition, _stirrups[i].InverseTransformPoint(transform.TransformPoint(new Vector3(SoleOfStirrup.x * (i == 0 ? -1f : 1f), SoleOfStirrup.y, SoleOfStirrup.z))));
            (Lame, Attentive) = (_lame, _attentive);
            _trunkAt = transform.InverseTransformPoint(_trunk.Bone.position);
            (_limbs, _limbRest) = (new Transform[_legs.Length][], new Quaternion[_legs.Length][]);
            for (int i = 0; i < _legs.Length; i++)
            {
                bool fore = Names[i][0] == 'F';
                _legs[i] = new HorseLeg(i, fore, transform, (fore ? new[] { "Blade", "Arm", "Forearm", "Cannon", "Pastern", "Hoof" } : new[] { "Thigh", "Gaskin", "Cannon", "Pastern", "Hoof" }).Select(b => bones[b + Names[i]]).ToArray());
                Transform[] limb = (fore ? new[] { "Blade", "Arm", "Forearm", "Cannon", "Pastern", "Hoof" } : new[] { "Thigh", "Gaskin", "Cannon", "Pastern", "Hoof" }).Select(b => bones[b + Names[i]]).ToArray();
                (_limbs[i], _limbRest[i]) = (limb, limb.Select(t => Quaternion.Inverse(transform.rotation) * t.rotation).ToArray());
            }
            _foreAt = transform.InverseTransformPoint(_legs[HorseGait.ForeLeft].Hoof.position).z;
            _hindAt = transform.InverseTransformPoint(_legs[HorseGait.HindLeft].Hoof.position).z;
            Wake();
        }

        /// <summary>Puts all four feet under the body, as the gait has them.</summary>
        public void Wake()
        {
            Look();
            (_foreGround, _hindGround) = (Height(_foreAt, 0f), Height(_hindAt, 0f));
            foreach (HorseLeg leg in _legs) leg.Set(_way, _gait);
        }

        private void Look()
        {
            _way = new HorseCourseAhead { At = transform.position, Yaw = transform.eulerAngles.y, Speed = motor.Speed, Gain = motor.Gain, Turn = motor.Turn };
        }

        private float Height(float ahead, float seconds)
        {
            Vector3 at = _way.After(seconds, out Quaternion facing) + facing * Vector3.forward * ahead;
            HorseGround.At(at, out Vector3 ground, out _);
            return ground.y;
        }

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            if (!MayBeSeen())
            {
                // The gait goes on, so that it is found in the right step; the body costs nothing.
                _gait.Tick(motor.Speed, motor.Turn, false, Time.deltaTime);
                _asleep = true;
                return;
            }
            if (_asleep) { _asleep = false; Wake(); }
            Step(Time.deltaTime);
        }

        /// <summary>Asked of the camera and not of the renderers: those tell only about the last frame.</summary>
        private bool MayBeSeen()
        {
            if (_eye == null) _eye = Camera.main;
            if (_eye == null) return true;
            Transform eye = _eye.transform;
            Vector3 to = transform.position + Vector3.up - eye.position;
            float far = to.magnitude;
            if (far < 6f) return true;
            float up = Mathf.Tan(_eye.fieldOfView * .5f * Mathf.Deg2Rad), corner = Mathf.Atan(up * Mathf.Sqrt(1f + _eye.aspect * _eye.aspect));
            float around = corner + Mathf.Asin(4f / far) + .2f; // with the shadow, and what a quick turn of the head brings in
            return far < 260f && (around > Mathf.PI || Vector3.Dot(eye.forward, to) > Mathf.Cos(around) * far);
        }

        /// <summary>One moment of its life. The motor has moved it already.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            Look();
            _way.Moment = dt;
            float untidy = 0f;
            foreach (HorseLeg leg in _legs) untidy = Mathf.Max(untidy, leg.Untidy(_way, _gait));
            _gait.Tick(_way.Speed, _way.Turn, untidy > .07f, dt);
            for (int i = 0; i < _legs.Length; i++)
            {
                bool flew = _legs[i].InAir;
                _legs[i].Step(_way, _gait);
                if (flew && !_legs[i].InAir) HoofDown?.Invoke(i, Mathf.Lerp(.16f, .75f, Mathf.InverseLerp(.6f, 9f, _way.Speed)));
            }

            float calm = 1f - _gait.Moving, stranger = float.NaN;
            if (Stranger != null)
            {
                Vector3 to = Quaternion.Inverse(transform.rotation) * (Stranger.position - transform.position);
                if (to.magnitude < 7f) stranger = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            _idle.Tick(calm, stranger, dt);
            _legs[HorseGait.HindLeft].Rests = Mathf.SmoothStep(0f, 1f, -_idle.Rest);
            _legs[HorseGait.HindRight].Rests = Mathf.SmoothStep(0f, 1f, _idle.Rest);

            HorseCarriage c = HorseCarriage.Of(_gait, _way.Speed);
            float soft = 1f - Mathf.Exp(-dt / Follows), rest = Mathf.SmoothStep(0f, 1f, Mathf.Abs(_idle.Rest)) * Mathf.Sign(_idle.Rest);
            _foreGround = Mathf.Lerp(_foreGround, Height(_foreAt, Follows), soft);
            _hindGround = Mathf.Lerp(_hindGround, Height(_hindAt, Follows), soft);
            _lean = Mathf.Lerp(_lean, Mathf.Atan(_way.Speed * _way.Turn / 9.81f) * Mathf.Rad2Deg * .62f, 1f - Mathf.Exp(-dt * 4f));
            _bend = Mathf.Lerp(_bend, Mathf.Clamp(_way.Turn * Mathf.Rad2Deg * .30f, -14f, 14f), 1f - Mathf.Exp(-dt * 3f));
            _push = Mathf.Lerp(_push, _way.Gain, 1f - Mathf.Exp(-dt * 5f));
            float brakes = Mathf.Max(0f, -_push), gathers = Mathf.Max(0f, _push);

            float slope = Mathf.Atan2(_hindGround - _foreGround, _foreAt - _hindAt) * Mathf.Rad2Deg;
            Quaternion facing = Quaternion.Euler(0f, _way.Yaw, 0f) * Down(slope * .92f), leaning = facing * RightDown(_lean);
            Vector3 stands = new Vector3(_way.At.x, Mathf.Lerp(_hindGround, _foreGround, Mathf.InverseLerp(_hindAt, _foreAt, 0f)), _way.At.z);
            // A leg that is too short for the ground takes the trunk down with it.
            float tooShort = 0f;
            foreach (HorseLeg leg in _legs) if (!leg.InAir) tooShort = Mathf.Max(tooShort, leg.Short);
            _deep = Mathf.Clamp(tooShort > 0f ? _deep + tooShort * .8f : _deep - _deep * dt * 3f, 0f, .16f);
            Vector3 at = _trunkAt + new Vector3(c.Sway - rest * .022f, c.Heave - _deep - brakes * .008f - Mathf.Abs(rest) * .008f, 0f);
            Quaternion trunk = leaning * Down(c.Pitch - gathers * .5f - brakes * .55f) * RightDown(c.Roll + rest * .8f);
            Vector3 middle = stands + leaning * at;
            if (Over > 0f)
            {
                // It lies as steep as the ground does to its left, where its legs are.
                Vector3 left = middle + facing * Vector3.left * 1.1f;
                left.y = _way.At.y;
                float side = HorseGround.At(left, out Vector3 there, out _) ? Mathf.Atan2(there.y - stands.y, 1.1f) * Mathf.Rad2Deg : 0f;
                trunk = trunk * RightDown(Over * (87f + Mathf.Clamp(side, -18f, 18f)));
                middle = new Vector3(middle.x, Mathf.Lerp(middle.y, stands.y + LiesHigh, Over), middle.z);
            }
            _trunk.Turn(trunk);
            _trunk.Bone.position = middle;
            Quaternion chest = trunk * Right(_bend * .25f);
            _chest.Turn(chest);
            float tuck = c.Tuck + brakes * 1.7f, croupYaw = c.CroupYaw - _bend * .45f, croupRoll = c.CroupRoll + rest * 3.6f;
            _loin.Turn(trunk * Down(-tuck * .45f) * Right(croupYaw * .5f) * RightDown(croupRoll * .4f));
            Quaternion croup = trunk * Down(-tuck) * Right(croupYaw) * RightDown(croupRoll);
            _croup.Turn(croup);

            foreach (HorseLeg leg in _legs) leg.Pose(leg.Fore ? chest : croup, _gait);
            if (Over > 0f) LieLegs(chest, croup, Mathf.Clamp01(Over * 1.6f));

            PoseNeck(trunk, c, brakes, gathers, slope);
            PoseTail(croup, c, dt);
            Breathe(dt);
            SwingStirrups(dt);
        }

        /// <summary>Empty stirrups hang from the saddle and swing with it; a foot in them holds them still.</summary>
        private void SwingStirrups(float dt)
        {
            Vector3 moving = (Saddle.position - _wasAt) / dt, jolt = Quaternion.Inverse(SaddleWay) * (moving - _wasMoving) / dt;
            (_wasAt, _wasMoving) = (Saddle.position, moving);
            for (float left = Mathf.Min(dt, .05f); left > 0f; left -= .01f)
            {
                float step = Mathf.Min(.01f, left);
                _swingSpeed += (-38f * _swing - 5f * _swingSpeed - 60f * Mathf.Clamp(jolt.z, -9f, 9f)) * step;
                _asideSpeed += (-38f * _aside - 5f * _asideSpeed - 40f * Mathf.Clamp(jolt.x + jolt.y * .3f, -9f, 9f)) * step;
                (_swing, _aside) = (Mathf.Clamp(_swing + _swingSpeed * step, -28f, 28f), Mathf.Clamp(_aside + _asideSpeed * step, -14f, 14f));
            }
            float free = Attentive ? 0f : 1f;
            Quaternion way = SaddleWay, back = Quaternion.Inverse(way);
            for (int i = 0; i < 2; i++)
            {
                (_stirrups[i].localRotation, _stirrups[i].localPosition) = (_stirrupRest[i], _stirrupAt[i]);
                _stirrups[i].position += way * new Vector3(0f, GathersUp * Gathered, 0f);
                float inwards = Mathf.Asin(GathersIn / StirrupHangs) * Mathf.Rad2Deg * Gathered * (i == 0 ? 1f : -1f), backwards = Mathf.Asin(GathersBack / StirrupHangs) * Mathf.Rad2Deg * Gathered;
                float outwards = i == 0 ? Mathf.Min(_aside, 0f) : Mathf.Max(_aside, 0f); // the ribs are in the way on the other side
                _stirrups[i].rotation = way * Quaternion.Euler(backwards - _swing * free, 0f, inwards + outwards * free) * back * _stirrups[i].rotation;
            }
        }

        private void PoseNeck(Quaternion trunk, in HorseCarriage c, float brakes, float gathers, float slope)
        {
            // The neck takes back most of the rocking of the trunk, for a horse keeps its eyes level.
            float down = c.Neck - c.Pitch * .7f - slope * .35f - brakes * 3f + gathers * 1.6f + 14f * Over, grazes = _idle.Down * (1f - Over), aside = Mathf.Lerp(_bend * 1.7f + _idle.Look, 15f, Over), share = 0f;
            float[] parts = Shares;
            for (int i = 0; i < 3; i++)
            {
                share += parts[i];
                _neck[i].Turn(trunk * Right(aside * share * .85f) * Down((down + grazes) * share * (grazes > 20f ? Mathf.Lerp(1f, GrazeShares[i], (grazes - 20f) / 70f) : 1f)));
            }
            float face = down * .45f + Mathf.Max(0f, grazes) * .30f + Mathf.Min(0f, grazes) * .5f - c.Nose - brakes * 1.2f;
            Quaternion head = trunk * Right(aside) * Down(face) * RightDown(_idle.Look * .10f);
            _head.Turn(head);
            _jaw.Turn(head * Down(1.4f + 1.6f * _idle.Chews * Mathf.Clamp01(_idle.Down / 60f)));
            // Ears: forward at a walk, laid back a little when it runs.
            float back = 24f * _gait.Galloping + 6f * _gait.Trotting - 4f * _gait.Moving;
            _earL.Turn(head * Right(-_idle.Ears[0] - back * .5f) * Down(-back));
            _earR.Turn(head * Right(_idle.Ears[1] + back * .5f) * Down(-back));
        }

        private static readonly float[] Shares = { .50f, .30f, .20f }, GrazeShares = { 1.35f, 1.12f, 1f };

        /// <summary>Every piece of the tail follows the one above a little later; carried when it runs, hanging when it stands.</summary>
        private void PoseTail(Quaternion croup, in HorseCarriage c, float dt)
        {
            float lifts = 6f * _gait.Moving + 12f * _gait.Trotting + 34f * _gait.Galloping, swings = 5f * _gait.Moving * Mathf.Sin((_gait.Phase - .1f) * Mathf.PI * 2f) * (1f - _gait.Galloping);
            float up = lifts + c.Heave * -90f, aside = swings + _bend * -.8f + _idle.Strike * 26f;
            for (int i = 0; i < _tail.Length; i++)
            {
                float quick = 1f - Mathf.Exp(-dt * Mathf.Lerp(16f, 7f, i / (Tail - 1f)));
                _tailDown[i] = Mathf.Lerp(_tailDown[i], i == 0 ? up * .7f : _tailDown[i - 1] * (i == 1 ? 1.55f : 1.04f), quick);
                _tailAside[i] = Mathf.Lerp(_tailAside[i], i == 0 ? aside * .35f : _tailAside[i - 1] * (i == 1 ? 1.8f : 1.15f), quick);
                _tail[i].Turn(croup * Quaternion.AngleAxis(_tailAside[i], Vector3.forward) * Down(_tailDown[i]));
            }
        }

        /// <summary>A horse that ran goes on breathing hard for a while.</summary>
        private void Breathe(float dt)
        {
            float effort = .15f * _gait.Moving + .3f * _gait.Trotting + .85f * _gait.Galloping;
            _effort = Mathf.Lerp(_effort, effort, 1f - Mathf.Exp(-dt * (effort > _effort ? .25f : .07f)));
            _breathes = Mathf.Repeat(_breathes + dt * Mathf.Lerp(.22f, 1.5f, _effort), 1f);
            _breath.localScale = Vector3.one * (1f + Mathf.Lerp(.011f, .024f, _effort) * Mathf.Sin(_breathes * Mathf.PI * 2f));
        }

        private static Quaternion Down(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);
        private static Quaternion Right(float degrees) => Quaternion.AngleAxis(degrees, Vector3.up);
        private static Quaternion RightDown(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.forward);
    }
}
