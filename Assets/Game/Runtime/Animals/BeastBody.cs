using System;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Poses a bear or a wolf. How fast it goes and turns says <see cref="HorseMotor"/>, when a foot is down <see cref="HorseGait"/>, where it is <see cref="BeastLeg"/>, how the body goes
    /// with it <see cref="BeastCarriage"/>. What it does besides (<see cref="Do"/>) is laid over that from <see cref="BeastActs"/>; creeping and threatening are ways of being that last.
    /// Whoever leads it, player's keys or later a mind, only calls the motor and these few things. Out of sight it is left as it is.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class BeastBody : MonoBehaviour
    {
        [SerializeField] private HorseMotor motor;
        [SerializeField] private BeastDefinition definition;
        [SerializeField] private SkinnedMeshRenderer face;

        private const float Follows = .10f, Joins = .22f;
        private static readonly string[] Names = { "HL", "FL", "HR", "FR" };
        private static readonly float[] Shares = { .40f, .33f, .27f };

        private readonly BeastLeg[] _legs = new BeastLeg[HorseGait.Legs];
        private readonly float[] _pose = new float[(int)BeastPart.Count], _was = new float[(int)BeastPart.Count], _left = new float[(int)BeastPart.Count], _fallen = new float[(int)BeastPart.Count];
        private BeastNature _nature;
        private HorseGait _gait;
        private BeastIdle _idle;
        private HorseCourseAhead _way;
        private Part _trunk, _chest, _loin, _croup, _head, _jaw, _tongue, _earL, _earR;
        private Part[] _neck, _tail;
        private float[] _tailDown, _tailAside;
        private Transform _breath;
        private Vector3 _trunkAt, _hipsAt, _breathAt;
        private Camera _eye;
        private float _foreGround, _hindGround, _foreAt, _hindAt, _lean, _bend, _push, _deep, _low, _threat, _effort, _breathes, _time, _snarl, _fat, _fatSpeed, _wasHeave, _wasRising;

        private BeastAct _act, _next;
        private float _life = 1f, _looks = 1f, _since, _join, _startSpeed, _waited;
        private bool _mirrored, _nextMirrored, _struck, _running, _asleep;

        /// <summary>A bone and how it is turned when the animal stands.</summary>
        private readonly struct Part
        {
            public readonly Transform Bone;
            private readonly Quaternion _rest;
            public Part(Transform root, Transform bone) => (Bone, _rest) = (bone, Quaternion.Inverse(root.rotation) * bone.rotation);
            public void Turn(Quaternion to) => Bone.rotation = to * _rest;
        }

        internal BeastLeg[] Legs => _legs;
        internal HorseGait Gait => _gait;
        public HorseMotor Motor => motor;
        public BeastDefinition Definition => definition;
        public BeastNature Nature => _nature;
        public Transform Head => _head.Bone;
        public Transform Jaw => _jaw.Bone;
        /// <summary>What it is doing, null if it only stands or goes.</summary>
        public BeastAct Act => _act;
        /// <summary>Seconds since it began; one that begins out of a run begins in its middle.</summary>
        public float Since => _since;
        public BeastKind Kind => definition.kind;
        public float ActTime => _since;
        public bool IsDead => _act != null && _act.Stays;
        /// <summary>The jaws close, the paw lands, the body meets the ground: the moment of what it does.</summary>
        public event Action<BeastAct> Strikes;
        /// <summary>A foot comes down: which leg, and how hard, 0..1.</summary>
        public event Action<int, float> FootDown;
        /// <summary>Somebody it keeps its eyes on.</summary>
        public Transform Stranger { get; set; }
        /// <summary>It creeps up on somebody: low, the head level with the back.</summary>
        public bool Stalks { get; set; }
        /// <summary>It shows its teeth.</summary>
        public bool Threatens { get; set; }

        private void Awake() => Ready();

        /// <summary>Learns how it is built while it still stands as it was modelled.</summary>
        public void Ready()
        {
            if (_gait != null) return;
            _nature = BeastNature.Of(definition.kind);
            _gait = new HorseGait(definition.paces, _nature.Gait);
            _idle = new BeastIdle(definition.kind, name.Length * 7 + 5);
            var bones = GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Part Of(string bone) => new Part(transform, bones[bone]);
            (_trunk, _chest, _loin, _croup, _head, _jaw, _tongue, _earL, _earR) = (Of("Trunk"), Of("Chest"), Of("Loin"), Of("Croup"), Of("Head"), Of("Jaw"), Of("Tongue"), Of("EarL"), Of("EarR"));
            _neck = new[] { Of("Neck0"), Of("Neck1"), Of("Neck2") };
            _tail = Enumerable.Range(0, 9).Where(i => bones.ContainsKey("Tail" + i)).Select(i => Of("Tail" + i)).ToArray();
            (_tailDown, _tailAside) = (new float[_tail.Length], new float[_tail.Length]);
            _breath = bones["Breath"];
            _breathAt = _breath.localPosition;
            (_trunkAt, _hipsAt) = (transform.InverseTransformPoint(_trunk.Bone.position), transform.InverseTransformPoint(bones["ThighHL"].position));
            _hipsAt.x = 0f;
            for (int i = 0; i < _legs.Length; i++)
            {
                bool fore = Names[i][0] == 'F';
                Transform[] leg = (fore ? new[] { "Blade", "Arm", "Forearm", "Foot", "Toes" } : new[] { "Thigh", "Shin", "Foot", "Toes" }).Select(b => bones[b + Names[i]]).ToArray();
                _legs[i] = new BeastLeg(i, fore, fore ? _nature.Fore : _nature.Hind, fore ? _nature.ForeToes : _nature.HindToes, transform, leg);
            }
            _foreAt = transform.InverseTransformPoint(_legs[HorseGait.ForeLeft].Ball).z;
            _hindAt = transform.InverseTransformPoint(_legs[HorseGait.HindLeft].Ball).z;
            Wake();
        }

        /// <summary>Puts all four feet under the body, as the gait has them.</summary>
        public void Wake()
        {
            Look();
            (_foreGround, _hindGround) = (Height(_foreAt, 0f), Height(_hindAt, 0f));
            foreach (BeastLeg leg in _legs) leg.Set(_way, _gait);
        }

        /// <summary>Lets it do something. What needs its feet waits until it stands; a leap, a blow and death do not wait. False if this animal cannot, or lies dead.</summary>
        /// <param name="left">With the left paw; hit from the left; falling on the left side.</param>
        public bool Do(BeastDeed deed, bool left = false)
        {
            BeastAct act = BeastActs.Of(definition.kind, deed);
            if (act == null || IsDead) return false;
            (_next, _nextMirrored) = (act, left);
            if (act.Stands && !act.Stays && deed != BeastDeed.Leap && !Ready(0f)) return true;
            Begin();
            return true;
        }

        /// <summary>It stands again as if nothing had been, also after it died.</summary>
        public void Forget() { (_act, _next, _since, _join) = (null, null, 0f, 1f); Array.Clear(_pose, 0, _pose.Length); motor.Most = float.MaxValue; Wake(); }

        /// <summary>It stands, and its feet stand where they belong; after a while it takes them as they are.</summary>
        private bool Ready(float waited)
        {
            if (motor.Speed > .15f) return false;
            foreach (BeastLeg leg in _legs) if (waited < .8f && (leg.InAir || leg.Untidy(_way, _gait) > .06f)) return false;
            return true;
        }

        private void Begin()
        {
            Array.Copy(_pose, _was, _pose.Length);
            (_act, _mirrored, _next, _since, _join, _struck, _startSpeed) = (_next, _nextMirrored, null, 0f, 0f, false, motor.Speed);
            _running = _act.Stands && _startSpeed > .6f;
            // Running it need not gather first, and its legs give way at once.
            if (_running) _since = _act.Stays ? _act.Strikes * .36f : _act.Thrown.To > 0f ? _act.Thrown.From + .02f : 0f;
            Evaluate();
            for (int i = 0; i < _pose.Length; i++) _left[i] = _was[i] - _pose[i];
        }

        private void Evaluate()
        {
            _act.At(_since, _pose);
            if (_act.Stays && _running && _since < _act.Strikes) // out of a run the legs fold under it at once: none stands any more
            {
                _act.At(_act.Strikes, _fallen);
                for (int i = (int)BeastPart.HindLeft; i < _pose.Length; i++) _pose[i] = _fallen[i];
            }
            if (_mirrored) BeastAct.Mirror(_pose);
        }

        /// <summary>What it does goes on; coming from something else, it goes over into it softly.</summary>
        private void Acts(float dt)
        {
            _waited = _next != null && motor.Speed <= .15f ? _waited + dt : 0f;
            if (_next != null && (Ready(_waited) || _next.Stays)) Begin();
            motor.Most = _next != null || _act != null && _act.Stands && !_running && _act.Thrown.To <= 0f ? 0f : float.MaxValue;
            if (_act == null) { _join = 1f; return; }
            _since += dt;
            if (!_act.Stays && _since >= _act.Seconds) { _act = null; Array.Clear(_pose, 0, _pose.Length); return; }
            Evaluate();
            _join = Mathf.MoveTowards(_join, 1f, dt / Joins);
            if (_join < 1f) { float rest = 1f - _join * _join * (3f - 2f * _join); for (int i = 0; i < _pose.Length; i++) _pose[i] += _left[i] * rest; }
            if (_act.Stays && _startSpeed > .05f) motor.Launch(_startSpeed * Mathf.Pow(Mathf.Clamp01(1f - (_since - _act.Strikes * .36f) / (_act.Strikes * .95f)), 1.4f));
            else if (_since > _act.Thrown.From && _since < _act.Thrown.To) motor.Launch(Mathf.Max(P(BeastPart.Goes), _startSpeed));
            if (!_struck && _act.Strikes >= 0f && _since >= _act.Strikes) { _struck = true; Strikes?.Invoke(_act); }
        }

        private float P(BeastPart part) => _pose[(int)part];
        private float P(int leg, BeastLimb what) => _pose[BeastAct.Limb(leg, what)];

        private void Look() => _way = new HorseCourseAhead { At = transform.position, Yaw = transform.eulerAngles.y, Speed = motor.Speed, Gain = motor.Gain, Turn = motor.Turn };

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
                // Gait and acts go on, so that it is found in the right step; the body costs nothing.
                Acts(Time.deltaTime);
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
            Vector3 to = transform.position + Vector3.up * .7f - eye.position;
            float far = to.magnitude;
            if (far < 5f) return true;
            float up = Mathf.Tan(_eye.fieldOfView * .5f * Mathf.Deg2Rad), corner = Mathf.Atan(up * Mathf.Sqrt(1f + _eye.aspect * _eye.aspect)), around = corner + Mathf.Asin(3f / far) + .2f;
            return far < 220f && (around > Mathf.PI || Vector3.Dot(eye.forward, to) > Mathf.Cos(around) * far);
        }

        /// <summary>One moment of its life. The motor has moved it already.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            _time += dt;
            Acts(dt);
            Look();
            _way.Moment = dt;
            bool busy = _act != null && _act.Stands, planted = busy && !_running && !(_act.Thrown.To > 0f && _since > _act.Thrown.From + .12f) || IsDead && !_running;
            float untidy = 0f;
            foreach (BeastLeg leg in _legs) untidy = Mathf.Max(untidy, leg.Held ? 0f : leg.Untidy(_way, _gait));
            _gait.Tick(planted ? 0f : _way.Speed, _way.Turn, !planted && untidy > (_next != null ? .03f : .05f) && !IsDead, dt);

            _low = Mathf.MoveTowards(_low, Stalks && !busy ? 1f : 0f, dt * 1.4f);
            _threat = Mathf.MoveTowards(_threat, Threatens && !IsDead ? 1f : 0f, dt * 2.6f);
            float low = Mathf.SmoothStep(0f, 1f, _low), threat = Mathf.SmoothStep(0f, 1f, _threat) * (busy ? .4f : 1f), size = _trunkAt.y, crouch = low * .25f * size;
            bool steps = _act != null && !_act.Stands && _gait.Moving > .3f; // it goes on walking: the legs of the act are left out
            for (int i = 0; i < _legs.Length; i++)
            {
                bool flew = _legs[i].InAir;
                _legs[i].Step(_way, _gait, steps ? 0f : Mathf.Clamp01(P(i, BeastLimb.Free)), P(i, BeastLimb.Heel), planted, crouch - Mathf.Min(0f, P(BeastPart.Up)) * (1f - Mathf.Clamp01(Mathf.Abs(P(BeastPart.Roll)) / 25f)));
                if (flew && !_legs[i].InAir) FootDown?.Invoke(i, Mathf.Lerp(.12f, .8f, Mathf.InverseLerp(.5f, 8f, _way.Speed)));
            }

            float stranger = float.NaN;
            if (Stranger != null && !busy)
            {
                Vector3 to = Quaternion.Inverse(transform.rotation) * (Stranger.position - transform.position);
                if (to.magnitude < 25f) stranger = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            _idle.Tick(_act != null ? 0f : (1f - _gait.Moving) * (1f - low) * (1f - threat), stranger, dt);

            _looks = Mathf.MoveTowards(_looks, _act != null && _act.Stands ? 0f : 1f, dt / .4f);
            _life = IsDead ? Mathf.MoveTowards(_life, 0f, dt / .3f) : 1f;
            BeastCarriage c = BeastCarriage.Of(_nature, _gait, _way.Speed).Fading(Mathf.SmoothStep(0f, 1f, _life));
            float soft = 1f - Mathf.Exp(-dt / Follows), calmer = 1f - .55f * low;
            _foreGround = Mathf.Lerp(_foreGround, Height(_foreAt, Follows), soft);
            _hindGround = Mathf.Lerp(_hindGround, Height(_hindAt, Follows), soft);
            _lean = Mathf.Lerp(_lean, Mathf.Atan(_way.Speed * _way.Turn / 9.81f) * Mathf.Rad2Deg * .7f, 1f - Mathf.Exp(-dt * 5f));
            _bend = Mathf.Lerp(_bend, Mathf.Clamp(_way.Turn * Mathf.Rad2Deg * .30f * _nature.Bends, -26f, 26f), 1f - Mathf.Exp(-dt * 4f));
            _push = Mathf.Lerp(_push, IsDead ? 0f : _way.Gain, 1f - Mathf.Exp(-dt * 6f));
            float brakes = Mathf.Max(0f, -_push), gathers = Mathf.Max(0f, _push);

            float slope = Mathf.Atan2(_hindGround - _foreGround, _foreAt - _hindAt) * Mathf.Rad2Deg;
            Quaternion facing = Quaternion.Euler(0f, _way.Yaw, 0f) * Down(slope * .92f), leaning = facing * RightDown(_lean);
            var stands = new Vector3(_way.At.x, Mathf.Lerp(_hindGround, _foreGround, Mathf.InverseLerp(_hindAt, _foreAt, 0f)), _way.At.z);
            // A leg that is too short for the ground takes the trunk down with it.
            float tooShort = 0f;
            foreach (BeastLeg leg in _legs) if (!leg.InAir) tooShort = Mathf.Max(tooShort, leg.Short);
            _deep = Mathf.Clamp(tooShort > 0f ? _deep + tooShort * .8f : _deep - _deep * dt * 3f, 0f, .16f * size);
            float shift = _idle.Shift, tremble = P(BeastPart.Shakes) * Mathf.Sin(_time * 74f) + .25f * threat * Mathf.Sin(_time * 61f), growl = threat * Mathf.Sin(_time * 5.3f);

            // Trunk: pitched about its middle or about the hips, whatever the act wants.
            float pitch = c.Pitch * calmer - gathers * .7f - brakes * .7f + P(BeastPart.Pitch) + threat * 1.5f, trunkRoll = (c.ChestRoll + c.CroupRoll) * .5f * calmer + shift * 1.2f;
            Quaternion turned = Right(P(BeastPart.Yaw)) * RightDown(P(BeastPart.Roll)) * Down(pitch);
            Vector3 pivot = Vector3.Lerp(_trunkAt, _hipsAt, Mathf.Clamp01(P(BeastPart.Hips)));
            Vector3 at = pivot + turned * (_trunkAt - pivot) + new Vector3(c.Sway * calmer + shift * .022f * size + P(BeastPart.Aside), c.Heave * calmer - _deep - crouch - brakes * .006f + P(BeastPart.Up), P(BeastPart.Ahead));
            Quaternion trunk = leaning * turned * RightDown(trunkRoll);
            _trunk.Turn(trunk);
            _trunk.Bone.position = stands + leaning * at;

            Quaternion chest = trunk * Right(_bend * .30f + P(BeastPart.ChestYaw)) * Down(P(BeastPart.ChestDown)) * RightDown((c.ChestRoll - c.CroupRoll) * .5f * calmer);
            _chest.Turn(chest);
            float tuck = c.Tuck + brakes * 1.6f + P(BeastPart.Tuck) + low * 4f, croupYaw = c.CroupYaw * calmer - _bend * .60f + P(BeastPart.CroupYaw), croupRoll = (c.CroupRoll - c.ChestRoll) * .5f * calmer + shift * 2.6f + P(BeastPart.CroupRoll);
            _loin.Turn(trunk * Right(croupYaw * .5f) * Down(-tuck * .5f) * RightDown(croupRoll * .45f));
            Quaternion croup = trunk * Right(croupYaw) * Down(-tuck) * RightDown(croupRoll);
            _croup.Turn(croup);

            for (int i = 0; i < _legs.Length; i++)
            {
                float side = i < 2 ? -1f : 1f;
                _legs[i].Pose(_legs[i].Fore ? chest : croup, _gait, new Vector3(side * P(i, BeastLimb.Out), P(i, BeastLimb.Up), P(i, BeastLimb.Ahead)));
            }
            PoseHead(chest, c, brakes, gathers, slope, low, threat, tremble, growl, calmer);
            PoseTail(croup, c, low, threat, dt);
            Breathe(at.y, dt);
        }

        private void PoseHead(Quaternion chest, in BeastCarriage c, float brakes, float gathers, float slope, float low, float threat, float tremble, float growl, float calmer)
        {
            bool bear = _nature.Kind == BeastKind.Bear;
            float acts = Mathf.SmoothStep(0f, 1f, _looks); // an act says itself where the head is
            float down = c.Neck * calmer - c.Pitch * .75f * calmer - slope * .3f - brakes * 2.5f + gathers * 1.2f + _idle.Down + low * (bear ? 14f : 38f) + threat * (bear ? 13f : 12f) + P(BeastPart.Neck);
            float aside = (_bend * 1.5f + _idle.Look * .75f) * acts + c.NeckYaw * calmer + P(BeastPart.NeckYaw), rolls = P(BeastPart.NeckRoll), share = 0f;
            for (int i = 0; i < 3; i++)
            {
                share += Shares[i];
                _neck[i].Turn(chest * Right(aside * share * .85f) * Down(down * share) * RightDown(rolls * share));
            }
            float sniffs = P(BeastPart.Sniffs) * (Mathf.Sin(_time * 21f) * .8f + Mathf.Sin(_time * 3.1f) * 2f);
            float nose = c.Nose * calmer + low * (bear ? 9f : 30f) + threat * (bear ? 7f : 5f) + _idle.Down * .25f + P(BeastPart.Nose) + sniffs;
            Quaternion head = chest * Right(aside + _idle.Look * .25f * acts + P(BeastPart.HeadYaw) + growl * 1.4f) * Down(down * .72f - nose) * RightDown(rolls + P(BeastPart.Tilt) + _idle.Look * .10f + tremble * 1.3f);
            _head.Turn(head);
            // The jaw: shut, or panting after a run, the tongue going with it.
            float pants = bear ? .5f * _effort : Mathf.Clamp01((_effort - .35f) * 2f), open = pants * (9f + 3.5f * Mathf.Sin(_breathes * Mathf.PI * 2f)) * (1f - threat);
            open = Mathf.Max(open, P(BeastPart.Jaw) + tremble * 1.2f) + threat * (bear ? 9f : 8f) + growl * 1.6f;
            Quaternion jaw = head * Down(Mathf.Max(0f, open));
            _jaw.Turn(jaw);
            _tongue.Turn(jaw * Down(Mathf.Clamp(-open * .18f + pants * 6f, -9f, 6f)));
            _snarl = Mathf.Clamp01(Mathf.Max(P(BeastPart.Snarl), threat * (.88f + .12f * growl)));
            if (face != null) face.SetBlendShapeWeight(0, _snarl * 100f);
            float back = P(BeastPart.Ears) + threat * 42f + low * 8f + 26f * _gait.Galloping + 5f * _gait.Trotting, flat = Mathf.Clamp01(back / 50f);
            float most = bear ? .6f : 1f;
            _earL.Turn(head * Right(-_idle.Ears[0] * (1f - flat) - back * .35f * most) * Down(-back * most) * RightDown(-flat * 16f * most));
            _earR.Turn(head * Right(_idle.Ears[1] * (1f - flat) + back * .35f * most) * Down(-back * most) * RightDown(flat * 16f * most));
        }

        /// <summary>Every piece of the tail follows the one above a little later: hanging when it stands, carried in a trot, streaming behind in a gallop.</summary>
        private void PoseTail(Quaternion croup, in BeastCarriage c, float low, float threat, float dt)
        {
            bool bear = _nature.Kind == BeastKind.Bear;
            float lifts = bear ? 4f * _gait.Galloping : 7f * _gait.Moving + 10f * _gait.Trotting + 46f * _gait.Galloping, swings = 5f * _gait.Moving * Mathf.Sin((_gait.Phase - .1f) * Mathf.PI * 2f) * (1f - _gait.Galloping);
            float up = lifts + c.Heave * -110f + c.Tuck * .5f + low * 6f + threat * (bear ? 0f : 24f) + P(BeastPart.Tail), aside = swings - _bend * .8f + _idle.Swish * 20f + P(BeastPart.TailYaw);
            float limp = Mathf.Clamp01(Mathf.Abs(P(BeastPart.Roll)) / 60f);
            for (int i = 0; i < _tail.Length; i++)
            {
                float along = i / Mathf.Max(1f, _tail.Length - 1f), quick = 1f - Mathf.Exp(-dt * Mathf.Lerp(17f, 7f, along));
                _tailDown[i] = Mathf.Lerp(_tailDown[i], i == 0 ? up * .6f : _tailDown[i - 1] * (i == 1 ? 1.45f : 1.05f), quick);
                _tailAside[i] = Mathf.Lerp(_tailAside[i], i == 0 ? aside * .4f : _tailAside[i - 1] * (i == 1 ? 1.7f : 1.15f), quick);
                _tail[i].Turn(croup * Quaternion.AngleAxis(_tailAside[i] * (1f - limp * .5f), Vector3.forward) * Down(_tailDown[i]));
            }
        }

        /// <summary>It breathes hard for a while after it ran. What is soft on the body swings after it: much on a bear, hardly on a wolf.</summary>
        private void Breathe(float height, float dt)
        {
            float effort = .12f * _gait.Moving + .28f * _gait.Trotting + .85f * _gait.Galloping;
            _effort = Mathf.Lerp(_effort, effort, 1f - Mathf.Exp(-dt * (effort > _effort ? .3f : .08f)));
            _breathes = Mathf.Repeat(_breathes + dt * Mathf.Lerp(_nature.Kind == BeastKind.Bear ? .20f : .30f, 2.2f, _effort), 1f);
            _breath.localScale = Vector3.one * (1f + Mathf.Lerp(.017f, .030f, _effort) * Mathf.Sin(_breathes * Mathf.PI * 2f) * (1f - P(BeastPart.Breathless)));
            float rising = (height - _wasHeave) / dt, gains = Mathf.Clamp((rising - _wasRising) / dt, -14f, 14f), much = _nature.Kind == BeastKind.Bear ? 1f : .3f;
            (_wasHeave, _wasRising) = (height, rising);
            for (float left = Mathf.Min(dt, .05f); left > 0f; left -= .01f)
            {
                float step = Mathf.Min(.01f, left);
                _fatSpeed += (-420f * _fat - 13f * _fatSpeed - gains * much) * step;
                _fat = Mathf.Clamp(_fat + _fatSpeed * step, -.022f, .022f);
            }
            _breath.localPosition = _breathAt;
            _breath.position += transform.up * _fat;
        }

        private static Quaternion Down(float degrees) => Quaternion.AngleAxis(degrees, Vector3.right);
        private static Quaternion Right(float degrees) => Quaternion.AngleAxis(degrees, Vector3.up);
        private static Quaternion RightDown(float degrees) => Quaternion.AngleAxis(-degrees, Vector3.forward);
    }
}
