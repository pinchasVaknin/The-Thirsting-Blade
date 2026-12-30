using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The body of somebody without a sword: walks with the <see cref="Gait"/> everyone shares, both arms swinging, stands at ease, and goes down
    /// into a <see cref="Posture"/> to sit, work or sleep. It is told what to do; it never decides.
    /// </summary>
    [RequireComponent(typeof(CharacterMotor))]
    [DefaultExecutionOrder(100)]
    public sealed class VillagerBody : MonoBehaviour
    {
        /// <summary>How much of the way from hips to shoulders is done at each of the three joints of the back.</summary>
        private static readonly float[] BendShare = { .40f, .72f, 1f }, TurnShare = { .22f, .60f, 1f };
        private const float Palm = .085f; // from the wrist to the middle of the hand

        [SerializeField] private Animator animator;
        [SerializeField, Tooltip("Degrees the back is bent forward: age and hard work.")] private float stoop;
        [SerializeField, Tooltip("What the eye looks like when the lid is over it.")] private Texture2D lid;

        private CharacterMotor _motor;
        private HumanJoints _joints;
        private ArmRig _right, _left;
        private RestingArm _rightRests, _leftRests;
        private LegRig _legs;
        private TwistBones _twist;
        private HangingCloth _skirt;
        private GarmentCloth _sleeves;
        private static Camera _eyeOfPlayer;
        private float _sinceLook, _sleevesOff;
        private float _far;
        private bool _hidden, _seen = true;
        private static readonly Unity.Profiling.ProfilerMarker Cost = new Unity.Profiling.ProfilerMarker("Game.VillagerBody");
        private Renderer[] _skins;
        private readonly Footwork _noStance = new Footwork();
        private Transform[] _trunk;
        private Quaternion[] _trunkRest;
        private Transform _neck, _head;
        private Quaternion _neckFromFacing, _headFromFacing;
        private readonly Transform[] _lower = new Transform[2], _hand = new Transform[2];
        private Eyelids _lids;
        public Eyelids Lids => _lids;
        /// <summary>That of the bed they sleep in.</summary>
        public QuiltCover Quilt { get; set; }
        private Vector2 _gaze; // yaw and pitch of the head away from where the body faces
        private float _talks, _attends, _bow, _time;

        /// <summary>The stops of the body. Their record says whether a pose asked for more than a human can do.</summary>
        public HumanJoints Joints => _joints;
        public Activity Activity { get; set; }
        /// <summary>0 on the feet, 1 all the way down at the activity.</summary>
        public float Down { get; set; }
        /// <summary>The story lets him do something with his body, instead of an activity, as far as <see cref="Given"/> says.</summary>
        public Posture? Does { get; set; }
        /// <summary>How much of standing at ease is gone for it, 0..1.</summary>
        public float Given { get; set; }
        /// <summary>The legs go on walking while the rest of the body does it.</summary>
        public bool Walks { get; set; }
        /// <summary>A sword he takes from the ground and holds to his chest; null when there is none.</summary>
        public Embrace Embraces { get; set; }
        /// <summary>How thick a cushion or mattress lies there, metres.</summary>
        public float Softness { get; set; }
        /// <summary>Somebody the head follows; null looks ahead.</summary>
        public Transform LooksAt { get; set; }
        public bool Talks { get; set; }
        /// <summary>Listens to somebody: the hands rest.</summary>
        public bool Attends { get; set; }
        /// <summary>What the right or left hand holds at the activity; it is only shown while it is in use.</summary>
        public Transform Bowl { get; set; }
        public Transform Hammer { get; set; }

        /// <summary>A short bow of the shoulders.</summary>
        public void Bow() => _bow = 1f;

        private void Awake()
        {
            _motor = GetComponent<CharacterMotor>();
            _skirt = GetComponent<HangingCloth>();
            _sleeves = GetComponent<GarmentCloth>();
            _sinceLook = (GetInstanceID() & 3) * .05f; // not everybody in the same frame
            _skins = animator.GetComponentsInChildren<Renderer>();
            _joints = new HumanJoints(animator);
            _right = new ArmRig(animator, true, _joints);
            _left = new ArmRig(animator, false, _joints);
            _rightRests = new RestingArm(animator, true, _right, _joints);
            _leftRests = new RestingArm(animator, false, _left, _joints);
            _legs = new LegRig(animator);
            _twist = new TwistBones(animator);
            _trunk = new[] { animator.GetBoneTransform(HumanBodyBones.Spine), animator.GetBoneTransform(HumanBodyBones.Chest), animator.GetBoneTransform(HumanBodyBones.UpperChest) };
            _trunkRest = System.Array.ConvertAll(_trunk, bone => Quaternion.Inverse(bone.rotation) * transform.rotation);
            _neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _neckFromFacing = Quaternion.Inverse(transform.rotation) * _neck.rotation;
            _headFromFacing = Quaternion.Inverse(transform.rotation) * _head.rotation;
            for (int i = 0; i < 2; i++)
            {
                _lower[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                _hand[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            }
            _lids = new Eyelids(_skins, lid, name.GetHashCode());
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
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = Vector3.Dot(_motor.Velocity, transform.forward);
            _legs.Gait.Tick(speed, dt);
            _time += dt;
            _talks = Mathf.MoveTowards(_talks, Talks ? 1f : 0f, dt * 1.6f);
            _attends = Mathf.MoveTowards(_attends, Attends ? 1f : 0f, dt * 1.6f);
            _bow = Mathf.MoveTowards(_bow, 0f, dt * .62f);
            if (!SaveWork(dt)) return;
            using var cost = Cost.Auto();
            Look(dt);
            Pose(speed, dt);
        }

        /// <summary>
        /// Who may be seen in the next frame. Asked of the camera and not of the renderers: those tell only about the last frame, and whoever is not posed for one
        /// falls back into the standing pose of the Animator. That moved them into the picture again, and out, and in: they flickered between sitting and standing.
        /// </summary>
        private bool MayBeSeen()
        {
            if (_eyeOfPlayer == null) _eyeOfPlayer = Camera.main;
            if (_eyeOfPlayer == null || Embraces != null) return true; // the sword goes with his hands and must not stay behind when he leaves the picture
            Transform eye = _eyeOfPlayer.transform;
            Vector3 to = transform.position + Vector3.up - eye.position;
            _far = to.magnitude;
            if (_far < 5f) return true;
            float up = Mathf.Tan(_eyeOfPlayer.fieldOfView * .5f * Mathf.Deg2Rad), corner = Mathf.Atan(up * Mathf.Sqrt(1f + _eyeOfPlayer.aspect * _eyeOfPlayer.aspect));
            float around = corner + Mathf.Asin(3f / _far) + .2f; // with the shadow, and what a quick turn of the head brings in
            return around > Mathf.PI || Vector3.Dot(eye.forward, to) > Mathf.Cos(around) * _far;
        }

        /// <summary>
        /// Out of sight the whole body stands still as it is, Animator and clothes too. Behind a wall and far away it moves, but the clothes do little or nothing:
        /// a village full of people must not cost more than the one who stands before the player.
        /// </summary>
        /// <returns>Whether the body is to be posed now.</returns>
        private bool SaveWork(float dt)
        {
            bool seen = MayBeSeen(), posed = animator.enabled; // the Animator has only written its pose if it was on before this frame
            if (animator.enabled != seen) animator.enabled = seen;
            _sleevesOff += dt;
            if (seen != _seen || (_sinceLook += dt) >= .2f)
            {
                _seen = seen;
                _sinceLook = 0f;
                Vector3 eye = _eyeOfPlayer == null ? transform.position : _eyeOfPlayer.transform.position;
                _hidden = !seen || _far > 3f && Behind(eye, _head.position) && Behind(eye, _trunk[0].position) && Behind(eye, transform.position + Vector3.up * .3f);
            }
            if (_sleeves != null)
            {
                bool wanted = !_hidden && _far < (_sleeves.enabled ? 11f : 9f);
                // Let go they stay as they are on the arm. They notice only a move of more than a metre, so whoever walks waits for that.
                if (_sleeves.enabled && !wanted) { _sleeves.enabled = false; _sleevesOff = 0f; }
                else if (!_sleeves.enabled && wanted && (_sleevesOff > 1.5f || _motor.Velocity.sqrMagnitude < .01f)) _sleeves.enabled = true;
                _sleeves.NeverRests = true; // whether they are needed is decided here
            }
            if (_skirt != null)
            {
                _skirt.NeverRests = true;
                _skirt.enabled = !_hidden;
                _skirt.Coarse = _far > 9f;
            }
            return posed; // whoever goes out of sight is posed once more, or the standing pose of the Animator would be what is kept
        }

        private static bool Behind(Vector3 eye, Vector3 place) => Physics.Linecast(eye, place, Layers.Scenery, QueryTriggerInteraction.Ignore);

        /// <summary>The body as it is after walking at this speed for so long, for photographs and tests. The Animator must just have posed it.</summary>
        public void Show(float speed, float seconds)
        {
            for (float t = 0f; t < seconds; t += .02f) _legs.Gait.Tick(speed, .02f);
            Pose(speed);
        }

        /// <summary>The body so many seconds into an activity, for photographs and tests.</summary>
        public void Show(Activity activity, float down, float seconds)
        {
            (Activity, Down, _time) = (activity, down, seconds);
            _talks = Talks ? 1f : 0f;
            Look(9f);
            Pose(0f);
        }

        private void Look(float dt)
        {
            Vector2 wanted = Vector2.zero;
            if (LooksAt != null)
            {
                Vector3 to = Quaternion.Inverse(transform.rotation) * (LooksAt.position + Vector3.up * 1.5f - _head.position);
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                // Nobody's head follows what is behind them.
                if (Mathf.Abs(yaw) < 105f) wanted = new Vector2(Mathf.Clamp(yaw, -68f, 68f), Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -38f, 30f));
            }
            _gaze = Vector2.Lerp(_gaze, wanted, 1f - Mathf.Exp(-4.5f * dt));
        }

        private void Pose(float speed, float dt = 0f)
        {
            Quaternion facing = transform.rotation;
            Posture seat = Posture.At(Activity, Down, _time, _talks, out float seated, _attends).Raised(Softness);
            if (Does.HasValue) (seat, seated) = (Does.Value, Given);
            _legs.Seat = seat;
            _legs.Seated = Walks ? 0f : seated;
            if (_skirt != null)
            {
                bool sleeps = Activity == Activity.Sleep;
                _skirt.Lap = sleeps || Activity == Activity.Rest || Activity == Activity.Captive ? Lap.CrossLegged : Activity == Activity.Bench ? Lap.OnABench : Lap.Kneeling;
                _skirt.Seated = Does.HasValue || Activity == Activity.Field || Activity == Activity.Forge ? 0f : sleeps ? seated * Mathf.InverseLerp(.62f, .46f, Down) : seated;
                _skirt.Quilt = sleeps ? Quilt : null;
                _skirt.Resting = sleeps && Down >= 1f;
                _skirt.Raised = Softness / animator.transform.lossyScale.y;
            }
            // Recordings that ran sideways also carry sideways hips and toes; both are turned to where the body is going.
            float crooked = Vector3.SignedAngle(Vector3.ProjectOnPlane(_legs.HipsFrame * Vector3.forward, Vector3.up), transform.forward, Vector3.up);
            _legs.Pose(_noStance, 0f, 0f, 0f, crooked * .85f, crooked * .8f * Mathf.InverseLerp(.2f, 1.4f, Mathf.Abs(speed)), 0f, transform.forward);
            _joints.LimitLegs();

            float walk = _legs.Gait.Weight, swing = _legs.Gait.Swing * walk, run = _legs.Gait.Running, breath = Mathf.Sin(_time * 1.6f) * .7f;
            float bow = 26f * Mathf.Sin(_bow * Mathf.PI) * (1f - (Activity == Activity.Sleep ? seated : 0f));
            float chest = Mathf.Lerp(stoop + 2f * walk + run * 7f, seat.ChestPitch + stoop * .4f, seated) + breath + bow;
            float turned = _gaze.x * .22f * (1f - Mathf.Clamp01(Mathf.Abs(chest) / 90f)); // the shoulders go a little way with the eyes
            Quaternion hips = _legs.HipsFrame, trunk = facing * Quaternion.Euler(0f, turned - 6f * swing, 0f) * Quaternion.Euler(chest, 0f, 0f);
            Quaternion whole = Quaternion.Inverse(hips) * trunk;
            // The small of the back bends more than it turns; between the ribs it is the other way round.
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(whole.y, whole.w));
            Quaternion lean = whole * Quaternion.AngleAxis(-twist, Vector3.up);
            for (int i = 0; i < _trunk.Length; i++)
                _trunk[i].rotation = hips * Quaternion.Slerp(Quaternion.identity, lean, BendShare[i]) * Quaternion.AngleAxis(twist * TurnShare[i], Vector3.up) * Quaternion.Inverse(_trunkRest[i]);

            // Whoever stoops still looks ahead; whoever looks at somebody turns neck and head, each its share.
            float ahead = Mathf.Lerp(stoop * .2f, seat.HeadPitch, seated) + bow * .8f, neck = Mathf.Lerp(stoop * .8f, Mathf.Lerp(chest, ahead, .4f), seated);
            float looks = Mathf.Clamp01(Mathf.Abs(_gaze.x) / 25f + Mathf.Abs(_gaze.y) / 18f);
            ahead = Mathf.Lerp(ahead, Mathf.Clamp(_gaze.y, chest - 58f, chest + 40f), looks);
            _neck.rotation = facing * Quaternion.Euler(0f, Mathf.Lerp(turned, _gaze.x, .45f), 0f) * Quaternion.Euler(Mathf.Lerp(neck, Mathf.Lerp(chest, ahead, .5f), looks), 0f, 0f) * _neckFromFacing;
            _head.rotation = facing * Quaternion.Euler(0f, _gaze.x, 0f) * Quaternion.Euler(ahead, 0f, 0f) * _headFromFacing;
            _joints.LimitTrunk();

            _right.RelaxShoulder(transform.forward, 6f);
            _left.RelaxShoulder(transform.forward, 6f);
            if (seated < 1f)
            {
                SwordAnimator.Swinging(_right, facing, 1f, swing, run);
                SwordAnimator.Swinging(_left, facing, -1f, -swing, run);
            }
            if (seated > 0f)
            {
                _leftRests.Reach(transform, animator.transform.lossyScale.y, seat.LeftHand, seat.LeftCurl, seated);
                _rightRests.Reach(transform, animator.transform.lossyScale.y, seat.RightHand, seat.RightCurl, seated);
            }
            if (Embraces != null) Hold(Embraces, dt);
            _twist.Apply();
            Carry(seated);
            _lids.Tick(dt, Activity == Activity.Sleep && Down > .8f);
        }

        /// <summary>The palm of a hand; 0 is the left one.</summary>
        public Vector3 PalmOf(int side) => _hand[side].position + (_hand[side].position - _lower[side].position).normalized * (Palm * animator.transform.lossyScale.y);

        /// <summary>
        /// The hands close round the handle where it lies, and from then on the sword is where the right fist is: it cannot leave the hand, whatever the body does. It ends upright before
        /// the chest, both fists at the breastbone, the blade past the left shoulder with its edge away from him, and goes with the chest when he runs.
        /// </summary>
        private void Hold(Embrace sword, float dt)
        {
            float size = animator.transform.lossyScale.y;
            Quaternion chest = _trunk[2].rotation * _trunkRest[2];
            Vector3 toChest = new Vector3(.055f, -.10f, .215f) * size;
            Quaternion way = Quaternion.Slerp(sword.Way, chest * Quaternion.LookRotation(new Vector3(-.40f, .90f, .10f), Vector3.back), sword.Lifted);
            Vector3 handle = way * Vector3.forward, grip = Vector3.Lerp(sword.Grip, _trunk[2].position + chest * toChest, sword.Lifted);
            _right.Together = _left.Together = sword.Left;
            var thing = new ArmRig.Thing { Half = new Vector2(.013f, .017f), Roll = float.NaN };
            _right.Hold(grip, handle, way * Vector3.down, transform.TransformDirection(new Vector3(.55f, -.9f, -.3f)), sword.Right, dt, sword.Right, thing);
            if (sword.Right >= 1f)
            {
                Quaternion slip = Quaternion.Slerp(Quaternion.identity, _right.Slip, sword.Lifted);
                (grip, way, handle) = (Vector3.Lerp(grip, _right.Fist, Mathf.Clamp01(sword.Lifted * 12f)), slip * way, slip * handle);
            }
            _left.Hold(grip - handle * (Embrace.Apart * size), handle, way * Vector3.down, transform.TransformDirection(new Vector3(-.55f, -.9f, -.2f)), sword.Left, dt, sword.Left, thing);
            sword.Thing.SetPositionAndRotation(grip + handle * Embrace.ToGuard, way);
        }

        /// <summary>How far he has got with taking up a sword.</summary>
        public sealed class Embrace
        {
            /// <summary>From the right fist to the guard, and to the left fist, metres.</summary>
            public const float ToGuard = .075f, Apart = .105f;

            public readonly Transform Thing;
            /// <summary>Where its handle lies on the ground, and how.</summary>
            public readonly Vector3 Grip;
            public readonly Quaternion Way;
            /// <summary>How firmly each hand has it, and how far it has come from the ground to the chest, 0..1.</summary>
            public float Right, Left, Lifted;

            public Embrace(Transform thing) => (Thing, Grip, Way) = (thing, thing.position - thing.forward * ToGuard, thing.rotation);
        }

        private void Carry(float seated)
        {
            if (Bowl != null)
            {
                bool used = Activity == Activity.Tea && seated > .9f;
                if (Bowl.gameObject.activeSelf != used) Bowl.gameObject.SetActive(used);
                if (used)
                {
                    Vector3 left = PalmOf(0), both = (left + PalmOf(1)) * .5f;
                    float near = Mathf.InverseLerp(.22f, .12f, Vector3.Distance(left, both) * 2f); // the other hand joins it
                    float tips = Mathf.InverseLerp(.62f, .74f, (_hand[0].position.y - transform.position.y) / animator.transform.lossyScale.y - Softness);
                    Bowl.SetPositionAndRotation(Vector3.Lerp(left + Vector3.up * .02f, both, near), transform.rotation * Quaternion.Euler(-28f * tips, 0f, 0f));
                }
            }
            if (Hammer == null) return;
            bool forges = Activity == Activity.Forge && seated > .5f;
            if (Hammer.gameObject.activeSelf != forges) Hammer.gameObject.SetActive(forges);
            if (!forges) return;
            // It stands up over the fist when it is lifted, and comes down ahead of it.
            float lifted = Mathf.InverseLerp(.95f, 1.36f, (_hand[1].position.y - transform.position.y) / animator.transform.lossyScale.y);
            Vector3 handle = transform.rotation * Vector3.Slerp(new Vector3(-.22f, -.22f, 1f).normalized, new Vector3(-.05f, 1f, .05f).normalized, lifted);
            Hammer.SetPositionAndRotation(PalmOf(1), Quaternion.LookRotation(handle, Vector3.ProjectOnPlane(transform.up - transform.forward * lifted, handle)));
        }
    }
}
