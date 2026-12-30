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
        [SerializeField] private float walkSpeed = 1.1f;
        [SerializeField, Tooltip("How a child gets from one game to the next.")] private float playSpeed = 3.1f;
        [SerializeField] private VillageSpot[] day = new VillageSpot[0];
        [SerializeField, Tooltip("Places where only the story sends them.")] private VillageSpot[] story = new VillageSpot[0];
        [SerializeField] private GameObject bowl, hammer;
        [SerializeField, Tooltip("Never looks at anybody.")] private bool blind;

        public static readonly List<VillagerMind> All = new List<VillagerMind>();
        /// <summary>Whoever lives in land that is unloaded and loaded again does not begin from the beginning.</summary>
        private static readonly HashSet<string> SaidAll = new HashSet<string>();
        private static readonly Vector3[] Corners = new Vector3[48];

        private VillageSpot[] _places;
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
        /// <summary>Said to whoever comes near; may be empty.</summary>
        public string Remark { get; set; } = "";
        /// <summary>What there is to talk about in this scene; null for nothing.</summary>
        public Dialogue Talk { get; set; }
        public bool HasMuchToSay => Talk != null && !Talk.Over;
        /// <summary>They begin to speak themselves as soon as the player is near.</summary>
        public bool Calls { get; set; }
        /// <summary>In a hurry: they run.</summary>
        public bool Runs { get; set; }
        public bool Wary { get => _curiosity.Wary; set { _curiosity.Wary = value; _curiosity.Forget(); } }
        /// <summary>How near the player must be to be spoken to.</summary>
        public float Hears => Wary ? Curiosity.StepsBack + .3f : Dialogue.Hears;
        public VillagerDay Day => _day;
        public VillageSpot Spot => _places[_day.Index];
        /// <summary>The director of conversations keeps them here while there is something to say.</summary>
        public bool Held { get; set; }
        public bool Speaks { set => _body.Talks = value; }
        /// <summary>In conversation with the player: they leave their work and turn to him.</summary>
        public bool Attends
        {
            set
            {
                _day.Attends = _body.Attends = value;
                if (value) _talks = this;
                else if (_talks == this) _talks = null;
            }
        }

        /// <summary>Who talks with the player now.</summary>
        private static VillagerMind _talks;

        /// <summary>Nobody walks through between two who talk, before the camera: they wait until it is over. Who is there already goes on, out of the picture.</summary>
        private bool WouldDisturb()
        {
            if (_talks == null || _talks == this || Stranger == null) return false;
            Vector3 one = Flat(_talks.transform.position), other = Flat(Stranger.position), along = other - one;
            Vector3 nearest = one + along * Mathf.Clamp01(-Vector3.Dot(one, along) / Mathf.Max(.01f, along.sqrMagnitude));
            return nearest.magnitude < 2.2f && nearest.magnitude > 1.2f && Vector3.Dot(nearest, transform.forward) > 0f;
        }

        /// <summary>How far somebody turns who stays seated, degrees; the head does the rest.</summary>
        private const float TurnsSeated = 75f;

        /// <summary>The way they face, or are about to, on the ground.</summary>
        public Vector3 Ahead
        {
            get
            {
                Vector3 home = Spot.transform.forward;
                if (!_day.Attends || Stranger == null || _day.Activity == Activity.Captive) return home;
                float yaw = Vector3.SignedAngle(home, Flat(Stranger.position), Vector3.up);
                return Quaternion.Euler(0f, OnTheirFeet ? yaw : _day.Activity == Activity.Bench ? 0f : Mathf.Clamp(yaw, -TurnsSeated, TurnsSeated), 0f) * home;
            }
        }

        private bool OnTheirFeet => _day.Activity == Activity.Stand || _day.Activity == Activity.Play || VillagerDay.IsLeft(_day.Activity);

        /// <summary>To the player while they talk, and back to the work.</summary>
        private void TurnAtTheirPlace(float dt)
        {
            if (InTheAir || _day.Activity == Activity.Sleep) return;
            bool bent = VillagerDay.IsLeft(_day.Activity) && _day.Settled > 0f;
            Vector3 goal = bent ? Faces ?? Spot.transform.forward : _day.Attends ? Ahead : Faces ?? Ahead;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, Quaternion.LookRotation(goal).eulerAngles.y, (OnTheirFeet ? 260f : 80f) * dt);
            _motor.Face(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
        }
        public bool WantsToRemark => _curiosity.WantsToRemark;
        public void HasRemarked() => _curiosity.HasRemarked();
        /// <summary>They have nothing to do with him any more: no word, not even a look.</summary>
        public bool Shuns { get; set; }
        /// <summary>Where they turn while they stand at their place, instead of the way it looks; null for that.</summary>
        public Vector3? Faces { get; set; }
        /// <summary>They stand where they were going.</summary>
        public bool IsThere => _day.State != DayState.Walking;
        public bool CanTalk => isActiveAndEnabled && !Shuns && !(_day.Activity == Activity.Sleep && _day.State != DayState.Walking);
        public Vector3 Head => transform.position + Vector3.up * (_day.Settled > .5f && _day.Activity != Activity.Field && _day.Activity != Activity.Forge && _day.Activity != Activity.Stand && _day.Activity != Activity.Play ? _day.Activity == Activity.Bench ? 1.25f : 1.05f : 1.65f);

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
            _places = new VillageSpot[day.Length + story.Length];
            day.CopyTo(_places, 0);
            story.CopyTo(_places, day.Length);
            _day = new VillagerDay(System.Array.ConvertAll(_places, spot => spot.Place), personName.Length * 7 + day.Length + (int)(walkSpeed * 100f), 0, day.Length);
            Speak(Scene.Village);
            _was = _day.State;
            if (bowl != null) (_body.Bowl = Instantiate(bowl, transform).transform).gameObject.SetActive(false);
            if (hammer != null) (_body.Hammer = Instantiate(hammer, transform).transform).gameObject.SetActive(false);
        }

        /// <summary>From now on they say what belongs to this scene.</summary>
        public void Speak(Scene scene)
        {
            if (CedarWords.Knows(personName))
            {
                Remark = CedarWords.Remark(personName);
                if (Talk == null && !SaidAll.Contains(personName)) Talk = CedarWords.Talk(personName);
                return;
            }
            Remark = BlackClothWords.Remark(scene, personName);
            Talk = BlackClothWords.Talk(scene, personName);
            _curiosity.Forget();
        }

        /// <summary>The story sends them to a place, where they stay.</summary>
        /// <param name="there">They are there at once: only while nobody looks.</param>
        public void Send(string place, bool there = false)
        {
            int at = System.Array.FindIndex(_places, spot => spot.Called == place);
            if (at < 0) throw new System.ArgumentException($"{personName} knows no place '{place}'");
            if (!there) { _day.Send(at); return; }
            if (_day.Activity == Activity.Sleep) Spot.Cover(0f);
            _day.PutAt(at);
            _was = _day.State;
            Stand();
        }

        public void LetGo() => _day.LetGo();

        private bool InTheAir => _day.Activity == Activity.Captive && _day.State != DayState.Walking;

        private void Stand()
        {
            _motor.Teleport(Spot.transform.position + Vector3.up * (InTheAir ? 0f : .03f), Spot.transform.rotation);
            _motor.SetSolid(!InTheAir);
        }

        /// <summary>From a high seat down to the ground before it, in one hop.</summary>
        private void SlideOff(float left)
        {
            Transform seat = Spot.transform;
            Vector3 from = seat.position, ahead = from + seat.forward * 1.5f;
            if (NavMesh.SamplePosition(ahead, out NavMeshHit ground, 2.5f, NavMesh.AllAreas)) ahead = ground.position;
            float gone = Mathf.SmoothStep(0f, 1f, 1f - left);
            _motor.Teleport(Vector3.Lerp(from, ahead, gone) + Vector3.up * (.5f * gone * (1f - gone) + .03f * gone), seat.rotation);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable()
        {
            All.Remove(this);
            if (Talk != null && Talk.Over && CedarWords.Knows(personName)) SaidAll.Add(personName);
            if (_talks == this) _talks = null;
        }

        private void Start() => Stand();

        public void Bow() => _body.Bow();

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float distance = Stranger == null ? 1000f : Vector3.Distance(Stranger.position, transform.position);
            _curiosity.Tick(dt, distance);
            bool walking = _day.State == DayState.Walking, held = Held || walking && (_curiosity.Stops || WouldDisturb());
            if (walking && !held) Walk(dt);
            else _motor.Move(Vector3.zero);
            if (walking && held && Stranger != null) _motor.Face(Stranger.position - transform.position);

            if (!walking) TurnAtTheirPlace(dt);
            _day.Tick(dt, (walking || _day.Settled <= 0f) && HasArrived(), held);
            if (InTheAir && _day.State == DayState.Rising) SlideOff(_day.Settled);
            if (_day.State != _was)
            {
                if (_day.State == DayState.Walking) { Faces = null; _motor.SetSolid(true); SetOut(); }
                if (_day.State == DayState.Settling) Visits++;
                _was = _day.State;
            }
            else if (walking && _day.Index != _goes) SetOut(); // sent somewhere else on the way
            _body.Activity = _day.Activity;
            _body.Down = _day.Settled;
            _body.Softness = Spot.Softness * _day.Settled;
            _body.LooksAt = _curiosity.Looks && CanTalk && !blind ? Stranger : null;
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

        /// <summary>The place the way they walk leads to.</summary>
        private int _goes;

        private void SetOut()
        {
            _tries = 0;
            _goes = _day.Index;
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
            float pace = Runs || _day.Activity == Activity.Play ? playSpeed : walkSpeed;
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
