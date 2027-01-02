using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// The horse of Jubei, later the horse of Ren: lame it stands and rests a leg, sound it follows him, goes out of the way of a fight, comes when he whistles and carries him.
    /// What it wants says <see cref="HorseWill"/>; here it finds its way and looks where it goes.
    /// </summary>
    [DefaultExecutionOrder(-12)] // before the motor
    public sealed class Steed : MonoBehaviour
    {
        private const float Repath = .5f, LooksEvery = .06f, Lost = 65f, HelpsFrom = 2.4f;

        [SerializeField] private HorseMotor motor;
        [SerializeField] private HorseBody body;
        [SerializeField] private CapsuleCollider trunk;
        [SerializeField] private SphereCollider head;
        [SerializeField] private HorseBandage bandage;
        [SerializeField] private AudioClip[] hooves;
        [SerializeField] private AudioClip blows;

        private readonly Vector3[] _corners = new Vector3[24];
        private NavMeshPath _path;
        private HorseSense _sense;
        private HorseWill _will = new HorseWill(true);
        private AudioSource _voice;
        private Vector3 _goal, _open, _flees;
        private int _count;
        private float _repath, _look, _free = 99f, _helps, _rideSpeed, _rideTurn;
        private bool _hasWay = true;

        public static Steed Here { get; private set; }
        public HorseBody Body => body;
        public HorseMotor Motor => motor;
        /// <summary>The wound on its leg, and the white cloth round it, which stays there until the story takes it off.</summary>
        public HorseBandage Bandage => bandage;
        public HorseMood Mood => _will.Mood;
        /// <summary>Whom it belongs to.</summary>
        public Combatant Master { get; private set; }
        /// <summary>For tests: how much way was free when it last looked, metres; and what is in the way.</summary>
        public float Free => _free;
        internal HorseSense Sense => _sense;

        private void OnEnable() => Here = this;
        private void OnDisable() { if (Here == this) Here = null; }

        private void Awake()
        {
            _sense = new HorseSense(transform, trunk, head);
            _path = new NavMeshPath();
            body.Ready();
            body.Lame = true;
            _voice = gameObject.AddComponent<AudioSource>();
            (_voice.spatialBlend, _voice.minDistance, _voice.maxDistance, _voice.rolloffMode) = (1f, 2.5f, 45f, AudioRolloffMode.Linear);
            body.HoofDown += (leg, hard) => { if (hooves.Length > 0) _voice.PlayOneShot(hooves[(leg + Time.frameCount) % hooves.Length], hard); };
        }

        /// <summary>Its leg is bandaged: from now on it goes with him, through every region.</summary>
        public void BelongsTo(Combatant master)
        {
            transform.SetParent(null, true); // awake from now on, wherever it was hidden
            Master = master;
            _will.Heals();
            body.Lame = false;
            bandage.IsOn = true;
            _open = master.transform.position;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, master.gameObject.scene);
        }

        /// <summary>It stands somewhere else, while nobody sees it.</summary>
        public void Place(Vector3 at, float yaw)
        {
            motor.Place(at, yaw);
            body.Wake();
            _count = 0;
            _repath = 0f;
        }

        public void Blow() => _voice.PlayOneShot(blows, .55f);

        // ------------------------------------------------ bitten
        public HorseHurt Hurt { get; } = new HorseHurt();
        public bool IsDown => Hurt.IsDown;
        /// <summary>Somebody is after its master, near it.</summary>
        public bool InDanger => Danger(out _) < 40f;

        /// <summary>Teeth in its flank. It starts forward; the last bite brings it down.</summary>
        public void IsBitten(Vector3 at)
        {
            if (Hurt.Down > 0f) return;
            bool falls = Hurt.IsBitten();
            Blow();
            ContactEffects.Drops(at, Vector3.up, 14);
            if (!falls) motor.Launch(motor.Speed * .72f);
        }

        public void IsHelped() { Hurt.IsHelped(); Blow(); }
        public void StandsAgain() { Hurt.Again(); body.Over = 0f; }

        // ------------------------------------------------ under a rider
        public void Mount(Transform rider)
        {
            _will.Mounted();
            _sense.Rider = rider;
            body.Attentive = true;
            Ride(0f, 0f);
        }

        public void Dismount()
        {
            _will.Dismounted();
            _sense.Rider = null;
            body.Attentive = false;
        }

        public void Ride(float speed, float turn) => (_rideSpeed, _rideTurn) = (speed, turn);

        // ------------------------------------------------ by itself
        /// <summary>He whistles. If it is too far away or finds no way, it comes from somewhere near where nobody looks.</summary>
        public bool Whistled()
        {
            if (Master == null || Hurt.Down > 0f || !_will.Whistled()) return false;
            Vector3 him = Open();
            FindWay(him);
            if (!_hasWay || Vector3.Distance(him, transform.position) > Lost) ComeFromNear(him);
            Blow();
            return true;
        }

        /// <summary>Where he is, or where he last was under the open sky: it goes into no house.</summary>
        private Vector3 Open()
        {
            Vector3 him = Master.transform.position;
            if (!Physics.Raycast(him + Vector3.up * .5f, Vector3.up, 7f, Layers.Scenery, QueryTriggerInteraction.Ignore)) _open = him;
            return _open;
        }

        private void ComeFromNear(Vector3 him)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector3 at = him + Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * (21f + i % 5 * 3f);
                if (!NavMesh.SamplePosition(at, out NavMeshHit hit, 3f, NavMesh.AllAreas) || !Unseen(hit.position + Vector3.up * 1.2f)) continue;
                if (Physics.CheckCapsule(hit.position + Vector3.up * 1.2f, hit.position + Vector3.up * 2f, 1f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                Vector3 to = him - hit.position;
                Place(hit.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                FindWay(him);
                if (_hasWay) return;
            }
        }

        private static bool Unseen(Vector3 point)
        {
            Transform eye = Camera.main.transform;
            Vector3 to = point - eye.position;
            return Vector3.Angle(eye.forward, to) > 70f || Physics.Linecast(eye.position, point, Layers.Scenery, QueryTriggerInteraction.Ignore);
        }

        private void FindWay(Vector3 goal)
        {
            _repath = Repath;
            _goal = goal;
            Vector3 from = NavMesh.SamplePosition(transform.position, out NavMeshHit a, 2f, NavMesh.AllAreas) ? a.position : transform.position, to = NavMesh.SamplePosition(goal, out NavMeshHit b, 3f, NavMesh.AllAreas) ? b.position : goal;
            _count = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) ? _path.GetCornersNonAlloc(_corners) : 0;
            _hasWay = _count > 1 && _path.status == NavMeshPathStatus.PathComplete;
        }

        /// <summary>Whoever fights him, the nearest to the horse.</summary>
        private float Danger(out Vector3 where)
        {
            float nearest = float.MaxValue;
            where = default;
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Target != Master || all[i].Fighter.IsOut) continue;
                float far = Vector3.Distance(all[i].transform.position, transform.position);
                if (far < nearest) (nearest, where) = (far, all[i].transform.position);
            }
            return nearest;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Master == null || Mood == HorseMood.Lame) { motor.Want(0f, 0f); return; }
            Hurt.Tick(dt);
            body.Over = HorseHurt.Over(Hurt.Down, Hurt.IsDown);
            if (Hurt.Down > 0f) { motor.Most = float.MaxValue; motor.Firm = false; motor.Launch(Mathf.MoveTowards(motor.Speed, 0f, 9f * dt)); motor.Want(0f, 0f); return; }
            if (Mood == HorseMood.Ridden) Go(_rideSpeed, _rideTurn, true, dt);
            else ByItself(dt);
            if (motor.Speed <= 0f && Mathf.Abs(motor.Turn) < .01f) return;
            Vector3 off = _sense.Out();
            if (off.sqrMagnitude > .000001f) transform.position += Vector3.ClampMagnitude(off, 6f * dt);
        }

        /// <summary>The story wants it to stay where it is: it does not follow him.</summary>
        public bool Waits { get; set; }

        private void ByItself(float dt)
        {
            if (Waits) { Go(0f, 0f, false, dt); return; }
            float danger = Danger(out Vector3 foe);
            Vector3 goal = Mood == HorseMood.Goes ? _flees : Open(), here = transform.position;
            float toHim = Vector3.Distance(here, Mood == HorseMood.Goes ? Master.transform.position : goal);
            HorseMood was = Mood;
            float speed = _will.Tick(toHim, danger, _hasWay, motor.Definition.paces, dt);
            if (Mood == HorseMood.Goes && (was != HorseMood.Goes || (here - _flees).magnitude < 3f || !_hasWay)) goal = _flees = Away(foe);
            if (speed <= 0f) { Go(0f, 0f, false, dt); _repath = 0f; return; }
            if ((_repath -= dt) <= 0f || (goal - _goal).magnitude > 4f) FindWay(goal);
            Vector3 next = goal;
            for (int i = 1; i < _count; i++)
            {
                next = _corners[i];
                if (Flat(next - here).magnitude > 1.3f) break;
            }
            Vector3 way = Flat(next - here);
            float aside = way.sqrMagnitude < .01f ? 0f : Vector3.SignedAngle(transform.forward, way, Vector3.up), off = Mathf.Abs(aside);
            // Round a corner it goes slowly, and it turns on the spot when he is behind it.
            speed = Mathf.Min(speed, off > 95f ? 0f : off > 40f ? 1.1f : off > 18f ? 2.6f : 99f);
            Go(speed, Mathf.Clamp(aside * 2.4f, -62f, 62f), false, dt);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private Vector3 Away(Vector3 foe)
        {
            Vector3 from = Flat(transform.position - foe).normalized, best = transform.position;
            float farthest = 0f;
            for (int i = 0; i < 7; i++)
            {
                Vector3 at = transform.position + Quaternion.Euler(0f, (i + 1) / 2 * (i % 2 == 0 ? 28f : -28f), 0f) * from * 16f;
                if (!NavMesh.SamplePosition(at, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
                float far = Vector3.Distance(hit.position, foe) - i;
                if (far <= farthest) continue;
                FindWay(hit.position);
                if (_hasWay) (farthest, best) = (far, hit.position);
            }
            FindWay(best);
            return best;
        }

        /// <summary>Goes, but never faster than it can stop before what it sees; under a rider it also goes round a single tree by itself.</summary>
        private void Go(float speed, float turn, bool ridden, float dt)
        {
            if (speed <= 0f && motor.Speed <= 0f) { (_look, _helps, _free) = (0f, 0f, 99f); motor.Most = float.MaxValue; motor.Want(0f, turn); return; }
            float brakes = motor.Definition.brakes;
            _free -= motor.Speed * dt;
            if ((_look -= dt) <= 0f)
            {
                _look = LooksEvery;
                Vector3 at = transform.position;
                float yaw = transform.eulerAngles.y, now = Mathf.Max(motor.Speed, .8f), far = Caution.Looks(now, brakes), bends = Mathf.Clamp(motor.Turn * Mathf.Rad2Deg / now, -40f, 40f);
                _free = _sense.Free(at, yaw, bends, far);
                _helps = 0f;
                if (ridden && now > HelpsFrom && turn == 0f && _free < far * .85f)
                {
                    float left = _sense.Free(at, yaw, -7f, far), right = _sense.Free(at, yaw, 7f, far);
                    if (Mathf.Max(left, right) > _free + 1.5f) { _helps = left > right ? -30f : 30f; _free = Mathf.Lerp(_free, Mathf.Max(left, right), .5f); }
                }
            }
            motor.Most = Caution.Speed(_free, brakes);
            motor.Want(speed, turn + _helps);
        }
    }
}
