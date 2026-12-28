using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Moves the sword through real space and makes the body follow it: torso twist, both arms, closed hands.
    /// Because the blade truly travels, what you see is exactly what can hit.
    /// </summary>
    [RequireComponent(typeof(Combatant), typeof(BodyAnimator))]
    [DefaultExecutionOrder(100)]
    public sealed class SwordAnimator : MonoBehaviour
    {
        private static readonly Vector2 HandleHalf = new Vector2(.012f, .016f), ScabbardHalf = new Vector2(.0125f, .024f);
        private const float ScabbardRoll = 20f; // the fingers come from outside and close from below
        private const float RightGrip = .066f, LeftGrip = .208f, ScabbardGrip = .056f; // distances of the fists from the guard: right under it, and at the end of the handle
        private const float StanceDepth = .075f;
        private const float StanceYaw = -14f; // the right foot is in front, so the right hip is too
        private const float HipShare = .3f;
        private const float RunLean = 11f;
        private const float CounterTurn = 14f;
        private const float SweepThrow = .5f;
        /// <summary>How much of the way from hips to shoulders is done at each of the three joints of the back.</summary>
        private static readonly float[] BendShare = { .40f, .72f, 1f }, TurnShare = { .22f, .60f, 1f };

        [SerializeField] private Animator animator;
        [SerializeField, Tooltip("What the eye looks like when the lid is over it.")] private Texture2D lid;

        private Combatant _combatant;
        private BodyAnimator _body;
        private ArmRig _right, _left;
        private RestingArm _rightRests, _leftRests;
        private LegRig _legs;
        private readonly Footwork _feet = new Footwork();
        private float _sink, _bob, _hipTwist;
        private HumanJoints _joints;
        private HangingCloth _skirt;
        private Eyelids _lids;
        public Eyelids Lids => _lids;
        private float[] _faded;
        private TwistBones _twist;
        private BodyEdit _edit;
        private readonly MovementTracker _movements = new MovementTracker();
        private WeaponSpec _weapon;
        private Transform _hips, _neck, _head;
        private Transform[] _trunk;
        private Quaternion[] _trunkRest;
        private Quaternion _headFromFacing, _neckFromFacing;
        private float _watching;
        private Transform _sword, _scabbard;

        /// <summary>From its mouth, along its forward; null for whoever carries none.</summary>
        public Transform Scabbard => _scabbard;
        public float ScabbardLength { get; private set; }
        /// <summary>The middle of the scabbard, so far from its mouth: it is curved like the blade (katana() in build_models.py).</summary>
        public Vector3 ScabbardPoint(float along)
        {
            float t = along / ScabbardLength, bow = 2f * t - 1f;
            return _scabbard.position + _scabbard.forward * along + _scabbard.up * (-.012f - .018f * (1f - bow * bow) + .012f * t);
        }
        private readonly PoseMotion _motion = new PoseMotion();
        private SwordDraw _draw;
        private SwordPose _pose, _from;
        private bool _entered, _wantsBothHands;
        private float _drawn, _bothHands, _bothHandsSpeed, _sinkSpeed;
        private Vector2 _shove;
        private Quaternion _slip = Quaternion.identity;
        private Vector3 _slide;
        private Vector2 _sway, _swaySpeed;
        private Quaternion _tilt = Quaternion.identity;
        private float _strikeReached;
        /// <summary>Seconds since the guard went low, and since it stopped a cut there.</summary>
        private float _low, _met = 9f;
        private bool _bounced;

        public Transform Sword => _sword;
        /// <summary>0 on the feet, 1 seated: only with the sword away.</summary>
        public float Seated { get; set; }
        public SeatKind Seat { get; set; }
        /// <summary>What he does with his body instead of sitting on a seat, as far as <see cref="Seated"/> says: he bends down for something.</summary>
        public Posture? Bends { get; set; }
        /// <summary>He holds the sword up and looks at it, while nobody is there to fight.</summary>
        public bool Beholds { get; set; }
        public float Softness { get; set; }
        /// <summary>The sword is in the scabbard and both hands are free of it.</summary>
        public bool Sheathed => _drawn <= 0f;
        private float Down => Mathf.SmoothStep(0f, 1f, Seated);
        /// <summary>What the body is doing, for the corrections made by hand in the motion editor.</summary>
        public MovementTracker Movements => _movements;
        public BodyEdit Edit => _edit;
        /// <summary>How much the right hand carries the sword, and how much the left has joined it.</summary>
        public Vector2 Holding => _combatant.Fighter.IsDead ? new Vector2(0f, -1f) : new Vector2(SwordDraw.Ease(SwordDraw.Free, SwordDraw.Free + .1f, _drawn), _legs.Gait.Running > .5f && _bothHands < .5f || LeftFree > .3f || Seated > 0f ? -1f : Mathf.SmoothStep(0f, 1f, _bothHands));
        /// <summary>How far the left hand has let go of the handle for a cut with one hand.</summary>
        private float LeftFree => Mathf.Clamp01(_pose.Free) * Mathf.SmoothStep(0f, 1f, _bothHands);
        public Vector3 BladeBase => _sword.position;
        public Vector3 BladeTip => _sword.position + _sword.forward * _combatant.Definition.weapon.bladeLength;
        /// <summary>Sword movement happened this frame; blade tracing listens here so it always sees the final pose.</summary>
        public event System.Action Posed;
        /// <summary>The stops of the body. Their record says whether a pose asked for more than a human can do.</summary>
        public HumanJoints Joints => _joints;

        private void Awake()
        {
            _combatant = GetComponent<Combatant>();
            _body = GetComponent<BodyAnimator>();
            _joints = new HumanJoints(animator);
            _skirt = GetComponent<HangingCloth>();
            _lids = new Eyelids(GetComponentsInChildren<SkinnedMeshRenderer>(), lid, name.GetHashCode());
            _right = new ArmRig(animator, true, _joints);
            _left = new ArmRig(animator, false, _joints);
            _rightRests = new RestingArm(animator, true, _right, _joints);
            _leftRests = new RestingArm(animator, false, _left, _joints);
            _legs = new LegRig(animator);
            _twist = new TwistBones(animator);
            _edit = new BodyEdit(animator, _joints);
            _weapon = _combatant.Definition.weapon.ToSpec();
            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _trunk = System.Array.FindAll(new[] { animator.GetBoneTransform(HumanBodyBones.Spine), animator.GetBoneTransform(HumanBodyBones.Chest), animator.GetBoneTransform(HumanBodyBones.UpperChest) }, bone => bone != null);
            _trunkRest = System.Array.ConvertAll(_trunk, bone => Quaternion.Inverse(bone.rotation) * transform.rotation);
            _neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _neckFromFacing = Quaternion.Inverse(transform.rotation) * _neck.rotation;
            _headFromFacing = Quaternion.Inverse(transform.rotation) * _head.rotation;

            WeaponDefinition weapon = _combatant.Definition.weapon;
            _sword = Instantiate(weapon.bladePrefab, transform).transform;
            _scabbard = Instantiate(weapon.scabbardPrefab, _hips).transform;
            Vector3 mouth = transform.TransformPoint(new Vector3(-.143f, _hips.position.y - transform.position.y + .03f, .19f));
            _scabbard.SetPositionAndRotation(mouth, transform.rotation * Quaternion.LookRotation(new Vector3(-.40f, -.38f, -.88f), new Vector3(0f, -.9f, .38f)));

            ScabbardLength = weapon.bladeLength;
            _draw = new SwordDraw(transform, _scabbard, weapon.bladeLength, animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg));
            _pose = _from = SwordPoses.Lowered;
            _motion.Reset(_pose);
            _combatant.Fighter.StateChanged += OnStateChanged;
            _combatant.Jolted += OnJolted;
            _combatant.Met += () => _met = 0f;
        }

        /// <summary>Puts the body into one exact sword pose, for photographs and tests.</summary>
        /// <param name="dt">Time since the pose shown before, when this one follows from it; negative when it stands alone.</param>
        public void Show(SwordPose pose, float dt = -1f)
        {
            _drawn = _bothHands = 1f;
            _pose = pose;
            _motion.Reset(pose);
            _draw.MoveScabbard(1f);
            _sink = StanceDepth;
            TurnTorso(-1f);
            RestArms();
            PlaceSword();
            HoldSword(dt);
            _twist.Apply();
        }

        private Stillness _pause;

        private void LateUpdate()
        {
            if (_pause.Holds(animator)) return;
            Live();
            _pause.Posed(animator);
        }

        private void Live()
        {
            Fighter fighter = _combatant.Fighter;
            float dt = Time.deltaTime;
            if (fighter.IsDead) { DropFromHand(); Correct(dt); return; }
            _lids.Tick(dt, false);

            bool wasInside = _drawn < SwordDraw.Free;
            _drawn = Mathf.MoveTowards(_drawn, _combatant.SwordDrawn ? 1f : 0f, dt * _movements.DrawPace / (_combatant.SwordDrawn ? SwordDraw.DrawTime : SwordDraw.SheatheTime));
            _combatant.BladeReady = _drawn >= .93f;
            Sway(dt);
            float depth = _combatant.Target == null ? 0f : fighter.State == CombatState.Strike || fighter.State == CombatState.Stagger ? StanceDepth * 1.7f : StanceDepth;
            _sink = Mathf.SmoothDamp(_sink, depth, ref _sinkSpeed, .11f);
            bool both = _drawn > SwordDraw.LeftFree && (_combatant.Target != null || fighter.State != CombatState.Idle);
            _wantsBothHands = both;
            _bothHands = Mathf.SmoothDamp(_bothHands, both ? 1f : 0f, ref _bothHandsSpeed, .09f);

            _draw.Seated = Bends.HasValue ? 0f : Down;
            _draw.MoveScabbard(_drawn); // where the hips were a moment ago; good enough to steer the body by
            MoveSword(fighter, wasInside, fighter.State == CombatState.Guard ? dt * _movements.GuardPace : dt);
            TurnTorso(dt);
            RestArms();
            if (_drawn < SwordDraw.Free)
            {
                _draw.MoveScabbard(_drawn);
                _pose = _draw.Inside(_drawn);
            }
            PlaceSword();
            HoldSword(dt);
            Correct(dt);
            if (_drawn > SwordDraw.Free) Posed?.Invoke();
        }

        /// <summary>The body bent down for something, for photographs and tests.</summary>
        public void Show(in Posture bends, float weight)
        {
            Bends = bends;
            Show(default(SeatKind), weight);
            Bends = null;
        }

        /// <summary>The body seated, for photographs and tests.</summary>
        public void Show(SeatKind seat, float seated, float softness = 0f)
        {
            (Seat, Seated, Softness, _drawn, _bothHands, _sink) = (seat, seated, softness, 0f, 0f, 0f);
            _draw.Seated = Bends.HasValue ? 0f : Down;
            _draw.MoveScabbard(0f);
            TurnTorso(0f);
            RestArms();
            _pose = _draw.Inside(0f);
            PlaceSword();
            HoldSword(-1f);
            _twist.Apply();
        }

        /// <summary>The last word on the pose: what was changed by hand for this movement and frame.</summary>
        private void Correct(float dt)
        {
            _movements.Track(new MovementTracker.Situation
            {
                Fighter = _combatant.Fighter, Weapon = _weapon, HasTarget = _combatant.Target != null, SwordOut = _combatant.SwordDrawn, BothHands = _wantsBothHands,
                Drawn = _drawn, Footing = _body.Footing, Gait = _legs.Gait.Phase, StepCycle = _feet.Cycle, Velocity = transform.InverseTransformDirection(_combatant.Motor.Velocity)
            }, dt);
            _combatant.Pace = _movements.FightPace;
            _body.Pace = _movements.GaitPace;
            if (_movements.Any && Seated > 0f)
            {
                // They were made for somebody who stands.
                _faded ??= new float[_movements.Values.Length];
                for (int i = 0; i < _faded.Length; i++) _faded[i] = _movements.Values[i] * (1f - Down);
                Lay(_faded, Holding);
            }
            else if (_movements.Any) Lay(_movements.Values, Holding);
            else _twist.Apply();
        }

        /// <summary>Lays corrections over the pose the body has now.</summary>
        public void Lay(float[] corrections, Vector2 holding)
        {
            _edit.Apply(corrections, _sword, _scabbard, holding.x, holding.y, Vector3.Lerp(_scabbard.position + _scabbard.forward * ScabbardGrip, _sword.position - _sword.forward * LeftGrip, holding.y));
            _twist.Apply();
        }

        /// <summary>Decides where the sword goes this frame, and gets it there without a jump.</summary>
        private void MoveSword(Fighter fighter, bool wasInside, float dt)
        {
            bool entered = _entered;
            _entered = false;
            if (_drawn < SwordDraw.Free) { _motion.Track(_draw.Inside(_drawn), dt); _pose = _motion.Value; return; }

            // Guards and rest follow a hand that may be anywhere next; cuts and blows are paths of their own.
            bool follows = fighter.State == CombatState.Guard || fighter.State == CombatState.Idle || fighter.State == CombatState.Dodge;
            float stiffness = fighter.State == CombatState.Guard ? Mathf.Lerp(13f, 30f, fighter.StateTime / .3f) : Beholds ? 3.2f : follows ? 10f : 24f;
            _low = fighter.State == CombatState.Guard && SwordPoses.Sweeps(fighter.Line) > 0f ? _low + dt : 0f;
            _met += dt;
            SwordPose goal = Evaluate(fighter);
            if (_drawn < 1f) { goal = _draw.Sweep(_drawn, goal); stiffness = 26f; follows = false; }
            _motion.Move(goal, entered || follows || wasInside, stiffness, dt);
            _pose = _motion.Value;
        }

        private SwordPose Evaluate(Fighter fighter)
        {
            float p = fighter.Progress;
            switch (fighter.State)
            {
                case CombatState.Windup:
                    _strikeReached = 0f;
                    // The last moment coils a little further back: the tell the opponent reads, and the weight behind the cut.
                    return SwordPoses.Windup(_from, fighter.Line, Mathf.SmoothStep(0f, 1f, p * 1.1f) + .06f * Mathf.SmoothStep(0f, 1f, p * 2.5f - 1.5f));
                case CombatState.Strike:
                    _strikeReached = p;
                    return SwordPoses.Cut(fighter.Line, p);
                case CombatState.Recovery:
                    // Steel stopped by steel is thrown back; a free cut runs out by its own weight before the blade comes home.
                    SwordPose after = _bounced ? SwordPose.Blend(_from, SwordPoses.Raised(fighter.Line), .4f * Mathf.SmoothStep(0f, 1f, p * 2.2f)) : _from;
                    return SwordPose.Blend(after, SwordPoses.Ready, SwordDraw.Ease(.22f, 1f, p));
                case CombatState.Stagger:
                    SwordPose hurt = fighter.IsOpen ? SwordPoses.Opened : SwordPoses.Staggered;
                    if (fighter.IsOpen) hurt.Twist += Mathf.Sin(fighter.StateTime * 5f) * 7f;
                    return SwordPose.Blend(_from, hurt, Mathf.SmoothStep(0f, 1f, p * 2.4f));
                case CombatState.Guard:
                    return Weary(Sweeping(SwordPoses.Guard(fighter.Line, _combatant.GuardExtent), fighter.Line), fighter);
                default:
                    SwordPose rest = _combatant.Target != null ? SwordPoses.Ready : Beholds ? SwordPoses.Beheld : SwordPoses.Lowered;
                    rest.Guard.y += Mathf.Sin(Time.time * 1.7f + GetInstanceID()) * .006f;
                    // One arm carries the sword, so it swings with the step like any arm.
                    if (_combatant.Target == null) { float swing = _legs.Gait.Swing * _legs.Gait.Weight; rest.Guard += new Vector3(0f, .02f * swing * swing, .10f * swing); }
                    return rest;
            }
        }

        /// <summary>A low guard comes in from the left, and what it meets it throws off to the right.</summary>
        private SwordPose Sweeping(in SwordPose guard, BladeLine line)
        {
            float low = SwordPoses.Sweeps(line) * _combatant.GuardExtent;
            if (low <= 0f) return guard;
            float thrown = _met < SweepThrow ? Mathf.Sin(Mathf.PI * Mathf.Sqrt(_met / SweepThrow)) : 0f;
            return SwordPoses.Sweep(guard, 1f - low * (1f - Mathf.SmoothStep(0f, 1f, (_low - .11f) / .16f)), low * Mathf.Max(0f, thrown));
        }

        /// <summary>A fighter losing balance cannot keep the blade up: it sinks and wavers. This is the health bar of a duel.</summary>
        private static SwordPose Weary(SwordPose pose, Fighter fighter)
        {
            float loss = 1f - fighter.Balance.Fraction;
            loss *= loss;
            pose.Guard.y -= .12f * loss + Mathf.Sin(Time.time * 6.5f) * .018f * loss;
            pose.Lean += 13f * loss;
            pose.Twist += Mathf.Sin(Time.time * 3.1f) * 5f * loss;
            return pose;
        }

        /// <summary>Blows throw the whole body, which then catches itself, as on a spring.</summary>
        private void Sway(float dt)
        {
            for (float left = Mathf.Min(dt, .1f); left > 0f; left -= .01f)
            {
                float step = Mathf.Min(left, .01f);
                // A push takes a moment to reach the whole body; nothing with weight changes speed at once.
                Vector2 given = _shove * (1f - Mathf.Exp(-26f * step));
                _shove -= given;
                _swaySpeed += given + (-95f * _sway - 11f * _swaySpeed) * step;
                _sway += _swaySpeed * step;
            }
            Vector3 lean = transform.right * _sway.x + transform.forward * _sway.y;
            float degrees = Mathf.Min(lean.magnitude, 26f);
            _tilt = degrees < .05f ? Quaternion.identity : Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, lean));
            animator.transform.rotation = Quaternion.Slerp(Quaternion.identity, _tilt, .4f) * animator.transform.rotation;
        }

        /// <param name="dt">Negative puts the legs straight into the stance.</param>
        private void PlaceLegs(float dt, float held)
        {
            float stance = dt < 0f ? 1f : Mathf.SmoothStep(0f, 1f, _body.Footing), facing = transform.eulerAngles.y;
            if (dt < 0f) _feet.Stand(transform.position, facing);
            else if (stance <= 0f) _feet.Standing = false;
            else
            {
                if (!_feet.Standing) _feet.Begin(transform.position, _legs.LeftFoot, _legs.RightFoot, facing);
                _feet.Reach = Mathf.MoveTowards(_feet.Reach, _combatant.Fighter.State == CombatState.Strike ? .20f + .9f * Mathf.Max(0f, _pose.Step) : 0f, dt * 2.2f);
                _feet.Tick(dt, transform.position, facing);
            }

            if (dt > 0f) _legs.Gait.Tick(_body.Forward * _body.Pace, dt);

            // A cut starts in the hips: they take part of every turn, with weight, while the feet stay planted.
            _hipTwist = _pose.Twist * HipShare;
            _bob = Mathf.Lerp(_hips.position.y - transform.position.y - .95f, 0f, stance);

            // Recordings that ran sideways also carry sideways hips and toes; both are turned to where the legs are going.
            Vector3 ahead = Vector3.ProjectOnPlane(_legs.HipsFrame * Vector3.forward, Vector3.up);
            float crooked = Vector3.SignedAngle(ahead, animator.transform.forward, Vector3.up);
            float moving = Mathf.InverseLerp(.2f, 1.4f, new Vector2(_combatant.Motor.Velocity.x, _combatant.Motor.Velocity.z).magnitude);
            _legs.Shift = _pose.Step;
            TakeSeat();
            _legs.Pose(_feet, stance, _sink * held, facing + StanceYaw + _hipTwist, _hipTwist + crooked * .85f, crooked * .8f * moving, _hipTwist, transform.forward);
        }

        private void TakeSeat()
        {
            _legs.Seated = Down;
            if (_skirt != null)
            {
                _skirt.Lap = Lap.Of(Seat);
                _skirt.Seated = Bends.HasValue ? 0f : Down; // bent over it hangs by itself
                _skirt.Raised = Softness / animator.transform.lossyScale.y;
            }
            if (Seated > 0f) _legs.Seat = Bends ?? Posture.Of(Seat).Raised(Softness);
        }

        private void TurnTorso(float dt)
        {
            float held = Mathf.SmoothStep(0f, 1f, _drawn);
            PlaceLegs(dt, held);
            _joints.LimitLegs();

            // The recordings were made bent over a rifle, so the trunk is posed here: upright, facing the opponent,
            // turned and leaning with the sword. Each vertebra takes its share between the hips and the shoulders.
            Quaternion recoil = _tilt;
            // Runners lean into the run, and the shoulders turn against the legs.
            float free = 1f - held;
            float run = _legs.Gait.Running * (1f - _body.Footing), walk = _legs.Gait.Weight * (1f - _body.Footing);
            float forward = Mathf.Lerp(2f * walk, RunLean, run), counter = -_legs.Gait.Swing * walk * Mathf.Lerp(6f, CounterTurn, run) * Mathf.Lerp(.6f, 1f, free);
            forward = Mathf.Lerp(forward, _legs.Seat.ChestPitch, Down);
            Quaternion shoulders = recoil * Quaternion.AngleAxis(_pose.Twist + counter, Vector3.up) * transform.rotation * Quaternion.AngleAxis(forward + _pose.Lean + Mathf.Sin(Time.time * 1.6f) * .7f, Vector3.right);
            // The small of the back bends more than it turns; between the ribs it is the other way round.
            Quaternion hips = _legs.HipsFrame, whole = Quaternion.Inverse(hips) * shoulders;
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(whole.y, whole.w));
            Quaternion lean = whole * Quaternion.AngleAxis(-twist, Vector3.up);
            for (int i = 0; i < _trunk.Length; i++)
            {
                Quaternion bend = Quaternion.Slerp(Quaternion.identity, lean, BendShare[i]), turn = Quaternion.AngleAxis(twist * TurnShare[i], Vector3.up);
                _trunk[i].rotation = hips * bend * turn * Quaternion.Inverse(_trunkRest[i]);
            }
            StandTall();
            _head.rotation = recoil * _head.rotation;
            if (Bends.HasValue)
            {
                Quaternion looksDown = Quaternion.AngleAxis(_legs.Seat.HeadPitch * Down, transform.right);
                _neck.rotation = Quaternion.Slerp(Quaternion.identity, looksDown, .5f) * _neck.rotation;
                _head.rotation = Quaternion.Slerp(Quaternion.identity, looksDown, .5f) * _head.rotation;
            }
            WatchOpponent(dt, recoil);
            _joints.LimitTrunk();
        }

        /// <summary>The leg animations were recorded bent over a rifle; this lifts the neck and levels the eyes.</summary>
        private void StandTall()
        {
            Quaternion body = transform.rotation;
            _neck.rotation = Quaternion.Slerp(_neck.rotation, body * _neckFromFacing, .8f);
            _head.rotation = Quaternion.Slerp(_head.rotation, body * _headFromFacing, .85f);
        }

        /// <summary>In a duel the eyes never leave the opponent. The neck takes part of the turn so the head does not swivel alone.</summary>
        private void WatchOpponent(float dt, Quaternion recoil)
        {
            Combatant target = _combatant.Target;
            _watching = Mathf.MoveTowards(_watching, target != null ? 1f : 0f, Mathf.Max(0f, dt) * 3f);
            if (_watching <= 0f) return;
            Vector3 line = target != null ? target.transform.position + Vector3.up * 1.5f - _head.position : transform.forward;
            if (line.sqrMagnitude < .01f) return;
            Vector3 gaze = Vector3.RotateTowards(transform.forward, line.normalized, 60f * Mathf.Deg2Rad, 0f);
            Quaternion wanted = recoil * Quaternion.LookRotation(gaze) * _headFromFacing;
            Quaternion turn = wanted * Quaternion.Inverse(_head.rotation);
            float weight = Mathf.SmoothStep(0f, 1f, _watching) * .9f;
            _neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight * .4f) * _neck.rotation;
            _head.rotation = Quaternion.Slerp(_head.rotation, wanted, weight);
        }

        /// <summary>
        /// Arms at ease: the left hand steadies the scabbard, the right swings against the legs.
        /// Holding the sword blends in on top of this.
        /// </summary>
        private void RestArms()
        {
            float drop = Mathf.Lerp(6f, 3f, _drawn);
            _right.RelaxShoulder(drop);
            _left.RelaxShoulder(drop);
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(_trunk[_trunk.Length - 1].rotation * _trunkRest[_trunk.Length - 1] * Vector3.forward, Vector3.up), Vector3.up);
            float swing = _legs.Gait.Swing * _legs.Gait.Weight, run = _legs.Gait.Running;
            Swinging(_right, facing, 1f, swing, run);
            if (LeftFree > 0f) Balancing(_left, Quaternion.Slerp(facing, transform.rotation, .6f), _pose.Arm);
            else Swinging(_left, facing, -1f, -swing, run);
            _draw.MoveScabbard(_drawn);
        }

        /// <summary>An arm that goes with the steps: nearly straight and loose when walking, bent and pumping from the shoulder when running.</summary>
        /// <param name="ahead">1 when this arm is furthest in front, -1 when it is behind.</param>
        internal static void Swinging(ArmRig arm, Quaternion facing, float side, float ahead, float run)
        {
            float shoulder = Mathf.Lerp(1f + 17f * ahead, -14f + 34f * ahead, run), elbow = Mathf.Lerp(16f + 7f * ahead, 92f + 13f * ahead, run);
            float outwards = Mathf.Lerp(7f, 11f, run), inwards = Mathf.Lerp(4f, 20f, run);
            Quaternion upper = Quaternion.Euler(0f, 0f, side * outwards) * Quaternion.Euler(-shoulder, 0f, 0f);
            Quaternion lower = upper * Quaternion.Euler(0f, -side * inwards, 0f) * Quaternion.Euler(-elbow, 0f, 0f);
            arm.Hang(facing, upper * Vector3.down, lower * Vector3.down, Mathf.Lerp(.4f, .75f, run));
        }

        /// <summary>The left arm while the right one cuts alone: raised in front of the chest, the forearm level across it, then the elbow
        /// is pulled back past the ribs and the shoulders follow it. The elbow stays at about a right angle all the way.</summary>
        private static void Balancing(ArmRig arm, Quaternion facing, float ahead)
        {
            float share = Mathf.Clamp01(ahead * .5f + .5f);
            Vector3 upper = Vector3.Slerp(new Vector3(-.42f, -.58f, -.70f).normalized, new Vector3(-.74f, -.16f, .64f).normalized, share);
            Vector3 lower = Vector3.Slerp(new Vector3(-.05f, -.42f, .90f).normalized, new Vector3(.82f, .06f, .56f).normalized, share);
            arm.Hang(facing, upper, lower, .5f);
        }

        private void PlaceSword()
        {
            Quaternion facing = transform.rotation;
            // The hips bob with every step; the sword rides along so that it does not look nailed to the air.
            // Inside the scabbard it is already where the hips carry it.
            float free = SwordDraw.Ease(SwordDraw.Free, 1f, _drawn), bob = _bob * .6f * free;
            Quaternion body = Quaternion.Slerp(Quaternion.identity, _tilt, .8f * free);
            Vector3 position = transform.position + body * facing * _pose.Guard + Vector3.up * bob;
            Quaternion rotation = body * facing * _pose.Rotation;

            _sword.SetPositionAndRotation(position, rotation);
        }

        private void HoldSword(float dt)
        {
            float reach = SwordDraw.RightHand(_drawn);
            Vector3 handle = _sword.forward;
            _right.Together = _left.Together = Mathf.SmoothStep(0f, 1f, _bothHands) - LeftFree;
            _right.Hold(_sword.position - handle * RightGrip, handle, -_sword.up, transform.TransformDirection(new Vector3(.45f, -.9f, -.3f)), reach, dt, 1f,
                new ArmRig.Thing { Half = HandleHalf, Firm = 1f - SwordDraw.Ease(SwordDraw.Free, SwordDraw.Free + .1f, _drawn), Roll = float.NaN });
            // The sword goes where the hand really is, so it never slides in the fist when a joint comes to its stop.
            if (reach >= 1f && _drawn > SwordDraw.Free)
            {
                float loose = SwordDraw.Ease(SwordDraw.Free, SwordDraw.Free + .1f, _drawn);
                // The correction itself has weight: it grows and fades, it never snaps.
                float follow = dt < 0f ? 1f : 1f - Mathf.Exp(-20f * dt);
                Quaternion inverse = Quaternion.Inverse(transform.rotation);
                _slip = Quaternion.Slerp(_slip, inverse * _right.Slip * transform.rotation, follow);
                _slide = Vector3.Lerp(_slide, inverse * (_right.Fist - (_sword.position - handle * RightGrip)), follow);
                Quaternion turned = Quaternion.Slerp(Quaternion.identity, transform.rotation * _slip * inverse, loose);
                Vector3 fist = _sword.position - handle * RightGrip + transform.rotation * _slide * loose;
                handle = turned * handle;
                _sword.SetPositionAndRotation(fist + handle * RightGrip, turned * _sword.rotation);
            }

            // The left hand rests just behind the mouth of the scabbard, where the thumb reaches the guard. On its way to the handle
            // it opens and goes round in front of the belly.
            float across = Mathf.SmoothStep(0f, 1f, _bothHands), away = 4f * across * (1f - across);
            Vector3 grip = Vector3.Lerp(_scabbard.position + _scabbard.forward * ScabbardGrip, _sword.position - handle * LeftGrip, across) + transform.forward * (.13f * away);
            Vector3 along = Vector3.Slerp(-_scabbard.forward, handle, across);
            Vector3 elbow = transform.TransformDirection(Vector3.Lerp(new Vector3(-.3f, -.3f, -1f), new Vector3(-.5f, -.9f, -.1f), across));
            // Runners need both arms; whoever only walks keeps a hand on the scabbard.
            float hold = (1f - Down) * (1f - _legs.Gait.Running * (1f - across)) * (1f - Mathf.SmoothStep(0f, 1f, LeftFree));
            _left.Hold(grip, along, Vector3.ProjectOnPlane(Vector3.Slerp(_scabbard.up, -_sword.up, across), along).normalized, elbow, hold, dt, 1f - .6f * away,
                new ArmRig.Thing { Half = Vector2.Lerp(ScabbardHalf, HandleHalf, across), Firm = 1f - across, Roll = ScabbardRoll });
            if (Seated <= 0f) return;
            float size = animator.transform.lossyScale.y;
            _leftRests.Reach(transform, size, _legs.Seat.LeftHand, _legs.Seat.LeftCurl, Down);
            _rightRests.Reach(transform, size, _legs.Seat.RightHand, _legs.Seat.RightCurl, Down);
        }

        private void DropFromHand()
        {
            if (_sword.parent == null) return;
            _sword.SetParent(null, true);
            var body = _sword.gameObject.AddComponent<Rigidbody>();
            var shape = _sword.gameObject.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, 0f, .23f);
            shape.size = new Vector3(.03f, .05f, .98f);
            body.mass = 1.2f;
            body.AddForce(transform.forward * -.6f + Vector3.up * .8f, ForceMode.VelocityChange);
            body.AddTorque(Random.insideUnitSphere * 3f, ForceMode.VelocityChange);
        }

        /// <summary>Takes the sword back after a respawn.</summary>
        public void Recover()
        {
            if (_sword.parent == transform) return;
            Destroy(_sword.GetComponent<BoxCollider>());
            Destroy(_sword.GetComponent<Rigidbody>());
            _sword.SetParent(transform, true);
            _drawn = 0f;
            _pose = _from = SwordPoses.Lowered;
            _motion.Reset(_pose);
        }

        private void OnDestroy()
        {
            if (_sword != null) Destroy(_sword.gameObject);
        }

        private void OnStateChanged(CombatState state)
        {
            _from = _pose;
            _entered = true;
            if (state == CombatState.Recovery) { _bounced = _strikeReached < .8f; if (_bounced) _motion.Stop(-.15f); }
            if (state != CombatState.Strike) return;
            // The body goes with its own cut.
            BladeLine line = _combatant.Fighter.Line;
            float across = line.IsThrust ? 0f : -Mathf.Sin(line.Angle * Mathf.Deg2Rad);
            _shove += new Vector2(across * 45f, 75f);
        }

        private void OnJolted(Vector3 push)
        {
            Vector3 local = transform.InverseTransformDirection(push);
            _shove += new Vector2(local.x, local.z) * 95f;
        }
    }
}
