using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>Somebody who lives in the village: goes from place to place through the day, round fences and houses, stops for a stranger and has something to say.</summary>
    [RequireComponent(typeof(VillagerBody), typeof(CharacterMotor))]
    [DefaultExecutionOrder(-5)]
    public sealed class VillagerMind : MonoBehaviour
    {
        private const float Near = .5f, There = .05f;

        [SerializeField] private string personName = "Villager";
        [SerializeField] private string greeting = "";
        [SerializeField, TextArea] private string[] lines = new string[0];
        [SerializeField] private string farewell = "";
        [SerializeField] private float walkSpeed = 1.1f;
        [SerializeField, Tooltip("How a child gets from one game to the next.")] private float playSpeed = 3.1f;
        [SerializeField] private VillageSpot[] day = new VillageSpot[0];
        [SerializeField] private GameObject bowl, hammer;

        public static readonly List<VillagerMind> All = new List<VillagerMind>();
        private static readonly Vector3[] Corners = new Vector3[48];

        private VillagerBody _body;
        private CharacterMotor _motor;
        private VillagerDay _day;
        private readonly Curiosity _curiosity = new Curiosity();
        private NavMeshPath _path;
        private readonly Vector3[] _way = new Vector3[48];
        private int _corners, _corner, _tries;
        private float _stuck;
        private DayState _was;

        public string Name => personName;
        public string Offer { get; private set; }
        public Conversation Talk { get; private set; }
        public VillagerDay Day => _day;
        public VillageSpot Spot => day[_day.Index];
        /// <summary>The director of conversations keeps them here while there is something to say.</summary>
        public bool Held { get; set; }
        public bool Speaks { set => _body.Talks = value; }
        public bool JustMet => _curiosity.JustMet;
        public bool CanTalk => isActiveAndEnabled && !(_day.Activity == Activity.Sleep && _day.State != DayState.Walking);
        public Vector3 Head => transform.position + Vector3.up * (_day.Settled > .5f && _day.Activity != Activity.Field && _day.Activity != Activity.Forge ? 1.05f : 1.65f);

        /// <summary>For the tests: ways that were barred, times somebody had to be lifted onto a place, places reached.</summary>
        public int GaveUp { get; private set; }
        public string Barred { get; private set; } = "";
        public int WasPut { get; private set; }
        public int Visits { get; private set; }

        /// <summary>Whom everybody here looks at: the player.</summary>
        public static Transform Stranger { get; set; }

        private void Awake()
        {
            _body = GetComponent<VillagerBody>();
            _motor = GetComponent<CharacterMotor>();
            _path = new NavMeshPath();
            Offer = $"E  Talk to {personName}";
            Talk = new Conversation(greeting, lines, farewell);
            _day = new VillagerDay(System.Array.ConvertAll(day, spot => spot.Place), personName.Length * 7 + day.Length + (int)(walkSpeed * 100f));
            _was = _day.State;
            if (bowl != null) (_body.Bowl = Instantiate(bowl, transform).transform).gameObject.SetActive(false);
            if (hammer != null) (_body.Hammer = Instantiate(hammer, transform).transform).gameObject.SetActive(false);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Start() => _motor.Teleport(Spot.transform.position + Vector3.up * .03f, Spot.transform.rotation);

        public void Bow() => _body.Bow();

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float distance = Stranger == null ? 1000f : Vector3.Distance(Stranger.position, transform.position);
            _curiosity.Tick(dt, distance);
            bool walking = _day.State == DayState.Walking, held = Held || walking && _curiosity.Stops;
            if (walking && !held) Walk(dt);
            else _motor.Move(Vector3.zero);
            if (walking && held && Stranger != null) _motor.Face(Stranger.position - transform.position);

            _day.Tick(dt, walking && HasArrived(), held);
            if (_day.State != _was)
            {
                if (_day.State == DayState.Walking) SetOut();
                if (_day.State == DayState.Settling) Visits++;
                _was = _day.State;
            }
            _body.Activity = _day.Activity;
            _body.Down = _day.Settled;
            _body.Softness = Spot.Softness * _day.Settled;
            _body.LooksAt = _curiosity.Looks && CanTalk ? Stranger : null;
            if (_day.Activity == Activity.Sleep && _day.State != DayState.Walking) { Spot.Cover(_day.Settled); _body.Quilt = Spot.Quilt; }
        }

        /// <summary>From here on the quilt follows whoever lies down; before that it is folded.</summary>
        public const float QuiltMoves = .44f;

        /// <summary>Which shape of the quilt belongs to somebody who has got so far into bed (QuiltMesh drapes one over the body for every moment).</summary>
        public static float Covered(float down) => Mathf.InverseLerp(QuiltMoves, 1f, down);

        private void GiveUp()
        {
            GaveUp++;
            Barred = $"{Time.time:0} s: on the way to place {_day.Index}, at {transform.position:F1}, path {_path.status}";
            _day.GiveUp();
        }

        private void SetOut()
        {
            _tries = 0;
            FindWay();
        }

        private void FindWay()
        {
            _corners = 0;
            _corner = 1;
            _stuck = 0f;
            Vector3 from = transform.position, to = Spot.transform.position;
            if (NavMesh.SamplePosition(from, out NavMeshHit a, 1.2f, NavMesh.AllAreas)) from = a.position;
            if (NavMesh.SamplePosition(to, out NavMeshHit b, 1.2f, NavMesh.AllAreas)) to = b.position;
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete) { GiveUp(); return; }
            _corners = _path.GetCornersNonAlloc(Corners);
            System.Array.Copy(Corners, _way, _corners);
        }

        private Vector3 Flat(Vector3 to) { to -= transform.position; to.y = 0f; return to; }

        private void Walk(float dt)
        {
            float pace = _day.Activity == Activity.Play ? playSpeed : walkSpeed;
            Vector3 home = Flat(Spot.transform.position);
            if (_corner >= _corners - 1 && home.magnitude < Near)
            {
                // The last half metre goes straight to the cushion, slowly, and then the body turns the way the place looks.
                _motor.Move(home.magnitude < There ? Vector3.zero : Vector3.ClampMagnitude(home * 3f, pace * .7f));
                if (home.magnitude < .25f) _motor.Face(Spot.transform.forward);
                else _motor.Face(home);
                _stuck = home.magnitude < There ? 0f : _stuck + dt;
                if (_stuck <= 3f) return;
                _motor.Teleport(Spot.transform.position + Vector3.up * .03f, transform.rotation);
                _stuck = 0f;
                WasPut++;
                return;
            }
            if (_corners == 0) { FindWay(); _motor.Move(Vector3.zero); return; }
            Vector3 to = Flat(_way[Mathf.Min(_corner, _corners - 1)]);
            if (to.magnitude < .3f && _corner < _corners - 1) { _corner++; to = Flat(_way[_corner]); }
            if (_corner >= _corners - 1 && to.magnitude < .2f) to = home;
            Vector3 way = GiveWay(to.normalized);
            // Slower round a corner than straight on.
            float straight = Mathf.InverseLerp(100f, 20f, Vector3.Angle(transform.forward, way));
            _motor.Move(transform.forward * (pace * Mathf.Lerp(.25f, 1f, straight)));
            _motor.Face(way);
            _stuck = _motor.Velocity.magnitude > .2f && Moved() ? 0f : _stuck + dt;
            if (_stuck < 2f) return;
            if (++_tries > 3) { _tries = 0; GiveUp(); }
            FindWay();
        }

        private Vector3 _wasAt;
        private float _sinceMark;

        /// <summary>Has got on in the last second, whatever the legs do.</summary>
        private bool Moved()
        {
            _sinceMark += Time.deltaTime;
            if (_sinceMark < 1f) return _stuck <= 0f;
            _sinceMark = 0f;
            bool moved = (transform.position - _wasAt).sqrMagnitude > .04f;
            _wasAt = transform.position;
            return moved;
        }

        /// <summary>Two people who meet on a path pass each other on the same side.</summary>
        private Vector3 GiveWay(Vector3 way)
        {
            Vector3 aside = Vector3.zero;
            foreach (VillagerMind other in All) if (other != this) aside += Avoid(other.transform.position, way, 1.3f);
            if (Stranger != null) aside += Avoid(Stranger.position, way, 1.5f);
            return (way + aside).normalized;
        }

        private Vector3 Avoid(Vector3 other, Vector3 way, float room)
        {
            Vector3 to = Flat(other);
            float far = to.magnitude;
            if (far > room || Mathf.Abs(other.y - transform.position.y) > 1f || Vector3.Dot(to, way) < 0f) return Vector3.zero;
            return Vector3.Cross(way, Vector3.up) * (-.9f * (1f - far / room) - .15f);
        }

        private bool HasArrived() => Flat(Spot.transform.position).magnitude < There * 1.6f && Vector3.Angle(transform.forward, Spot.transform.forward) < 4f && _motor.Velocity.magnitude < .1f;
    }
}
