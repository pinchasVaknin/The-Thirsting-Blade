using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The camp of the bandits beside the high road (<see cref="Encampment"/>): one sits at the fire, one goes his round, an archer stands on the watch post and looks to the road. Each sees and hears for himself (<see cref="Watchfulness"/>).
    /// Whom nobody has noticed goes about in it as he likes; whoever is struck before he knows of anything is out at once, and only who is near hears it. The fight is that of <see cref="Ambush"/>.
    /// Places are given as metres to the right of the middle and ahead of it; ahead is the road.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class BanditCamp : MonoBehaviour
    {
        /// <summary>How high the floor of the watch post lies, and where its steps begin behind its middle; as in make_village.py.</summary>
        public const float High = 1.40f, Foot = 3.95f;
        public static readonly Vector2 Fire = Vector2.zero, Post = new Vector2(8.5f, 5f), Rice = new Vector2(-8.2f, 1.2f), Chest = new Vector2(6.90f, 5.0f);
        private static readonly Vector2 AtFire = new Vector2(1.55f, -.60f);
        private static readonly Vector2[] Round = { new Vector2(-5.6f, 4.6f), new Vector2(-1.2f, 10.2f), new Vector2(-5.6f, 4.6f), new Vector2(-6.6f, -2.6f) }, LooksTo = { new Vector2(-.5f, 1f), new Vector2(.15f, 1f), new Vector2(-1f, .5f), new Vector2(-1f, -.7f) };
        private static readonly float[] Stays = { 4f, 9f, 3f, 7f };

        /// <summary>Metres from the camp: they are put there, or awake again; they sleep.</summary>
        private const float Wakes = 120f, Sleeps = 150f;
        private const float Walk = 1.05f, HearsHimFall = 8f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Ambush men;
        [SerializeField] private AudioClip knocks;

        private Encampment _camp;
        private Action<string> _keeps;
        private SwordThirst _thirst;
        private Combatant _self;
        private Horsemanship _horsemanship;
        private Transform _all;
        private Vector3 _middle;
        private Bandit _cook, _guard, _archer;
        private readonly Walker _walks = new Walker();
        private readonly Watchfulness[] _aware = { new Watchfulness(), new Watchfulness(), new Watchfulness() };
        private readonly bool[] _struck = new bool[Encampment.Men], _out = new bool[Encampment.Men];
        private bool _setsUp, _fights;
        private float _stay, _time, _look, _since = 99f;
        private int _at;

        public Encampment Camp => _camp;
        public Ambush Men => men;
        public bool Fights => _fights;
        public bool Ready => men.Ready && _all != null && _all.gameObject.activeSelf;
        public Bandit Cook => _cook;
        public Bandit Guard => _guard;
        public Bandit Archer => _archer;
        /// <summary>For the tools: how much one of them has noticed.</summary>
        public float Aware(int man) => _aware[man].Aware;

        /// <summary>Tools that begin here, where no story opens it.</summary>
        public static bool ByItself => Asked("-campcheck") || Asked("-forest") && !Asked("-costs") && !Asked("-pictures") && !ForestWatch.Measures;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        public static Vector3 At(Vector2 place) { (float x, float z) = CedarRoad.AtCamp(place.x, place.y); return TollGate.Earth(new Vector3(x, 0f, z)); }
        public static Vector3 Along(Vector2 way) { (float x, float z) = CedarRoad.AtCamp(way.x, way.y); return new Vector3(x - CedarRoad.Camp.X, 0f, z - CedarRoad.Camp.Z).normalized; }
        /// <summary>Metres to the right of the middle, and ahead of it.</summary>
        public static Vector2 Seen(Vector3 at) { (float right, float ahead) = CedarRoad.FromCamp(at.x, at.z); return new Vector2(right, ahead); }
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static Vector3 OnThePost => At(Post) + Vector3.up * High;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _horsemanship = FindFirstObjectByType<Horsemanship>();
        }

        private void Start() { if (ByItself) Open(null, Asked("-left") ? "TlD:0" : "", null); }

        /// <summary>From now on they are there.</summary>
        /// <param name="kept">What <see cref="Encampment.Kept"/> said on another day.</param>
        public void Open(SwordThirst thirst, string kept, Action<string> keeps)
        {
            if (_camp != null) return;
            (_thirst, _camp, _keeps) = (thirst, Encampment.From(kept), keeps);
            _middle = new Vector3(CedarRoad.Camp.X, 0f, CedarRoad.Camp.Z);
            session.WokeUp += BrokenOff;
        }

        // ------------------------------------------------ setting it up
        private IEnumerator SetUp()
        {
            _setsUp = true;
            _middle = At(Vector2.zero);
            _all = new GameObject("The bandits in the camp").transform;
            if (_thirst == null) _thirst = player.TryGetComponent(out SwordThirst awake) ? awake : men.WakesSword();
            men.Lurks = true;
            Quaternion ahead = Quaternion.LookRotation(Along(Vector2.up)), right = Quaternion.LookRotation(Along(Vector2.right));
            Vector3[] stands = { At(AtFire), At(Round[0]), OnThePost };
            bool over = _camp.IsOver;
            yield return men.Set(new Ambush.Site
            {
                Cart = _all, Stands = stands, Ways = new[] { ToTheFire, Quaternion.LookRotation(Along(LooksTo[0])), ahead },
                // Against the trunks the watch post stands on.
                Seats = new[] { At(Post + new Vector2(-1.13f, 1.40f)), At(Post + new Vector2(1.13f, 1.40f)), At(Post + new Vector2(1.46f, -.98f)) }, SeatWays = new[] { ahead, ahead, right },
                Was = over ? _camp : null, BowTaken = _camp.BowTaken, Lie = new[] { At(new Vector2(2.6f, 2.4f)), At(new Vector2(-3.4f, 5.6f)), At(new Vector2(5.4f, .2f)) }, LieWays = new[] { Along(new Vector2(.6f, 1f)), Along(new Vector2(-1f, .4f)), Along(new Vector2(-.3f, -1f)) },
                Placed = i =>
                {
                    Bandit one = men.Men[i];
                    if (i == 0) _cook = one; else if (i == 1) _guard = one; else { _archer = one; one.Perches(OnThePost, At(Post + new Vector2(0f, -Foot))); }
                    one.Self.Fighter.StrikeReceived += (outcome, contact) => { if (outcome != StrikeOutcome.Ignored) _struck[i] = true; };
                    if (over) return;
                    one.Plays = true;
                    if (i == 0) SitsDown();
                }
            }, _thirst, _all);
            Keep();
        }

        private static Quaternion ToTheFire => Quaternion.LookRotation(Along(Fire - AtFire));

        private void SitsDown()
        {
            if (_cook.Self.Fighter.IsOut) return;
            _cook.Self.Motor.Teleport(At(AtFire), ToTheFire);
            (_cook.Body.Seat, _cook.Body.Seated) = (SeatKind.CrossLegged, 1f);
        }

        // ------------------------------------------------ every moment
        private void Update()
        {
            if (_camp == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float far = Flat(here - _middle), dt = Time.deltaTime;
            if (!_setsUp) { if (far < Wakes && At(Vector2.zero).y != 0f) StartCoroutine(SetUp()); return; }
            if (!men.Ready) return;
            bool sleeps = far > (_all.gameObject.activeSelf ? Sleeps : Wakes);
            if (_all.gameObject.activeSelf == sleeps) { if (sleeps) Rest(); _all.gameObject.SetActive(!sleeps); }
            if (sleeps || GameTime.Paused || dt <= 0f || _self.Fighter.IsDead) return;

            if (men.IsOver) { Over(); return; }
            if (_fights) { if (men.Begun) return; Rest(); } // he is gone, and they go back
            _time += dt;
            _since += dt;
            if (Watch(dt, here)) return;
            Sits();
            Patrols(dt);
            Looks();
        }

        /// <summary>What each of them sees and hears of him.</summary>
        /// <returns>True when they come at him.</returns>
        private bool Watch(float dt, Vector3 here)
        {
            bool climbs = player.Vaults != null, stooped = player.Stoops && !climbs, noticed = false;
            float pace = climbs ? 2f : _self.Motor.Velocity.magnitude;
            Vector3 body = here + Vector3.up * (player.Rides ? 1.9f : stooped ? 1.1f : 1.45f);
            for (int i = 0; i < Encampment.Men; i++)
            {
                Bandit one = men.Men[i];
                Fighter fighter = one.Self.Fighter;
                if (_struck[i])
                {
                    _struck[i] = false;
                    if (_aware[i].Aware >= 1f || _camp.Warned) return Attack(CampWords.YouWereTold);
                    fighter.EndsAs(false); // he never knew what it was
                }
                if (fighter.IsOut)
                {
                    if (_out[i]) continue;
                    _out[i] = true;
                    if (HeardFalling(one)) return Attack(CampWords.HeIsDown);
                    continue;
                }
                Vector3 eye = one.transform.position + Vector3.up * (one.Body.Seated > .5f ? 1.1f : 1.6f), to = here - one.transform.position;
                float distance = Flat(to), angle = Vector3.Angle(one.transform.forward, Vector3.ProjectOnPlane(to, Vector3.up));
                bool sees = Watchfulness.MaySee(distance, angle, stooped, one == _archer) && !Physics.Linecast(eye, body, Layers.Scenery, QueryTriggerInteraction.Ignore);
                _aware[i].Tick(dt, distance, sees, Watchfulness.Hears(distance, pace, stooped));
                noticed |= _aware[i].Aware >= 1f;
            }
            switch (_camp.Tick(dt, Flat(here - _middle), noticed, _self.SwordDrawn))
            {
                case CampCall.Warns: Says(CampWords.FarEnough); session.WakeAt(Back.At, Back.Way); return false;
                case CampCall.LetsGo: Says(CampWords.GoesAway); foreach (Watchfulness one in _aware) one.Forgets(); return false;
                case CampCall.Attacks: return Attack(_since < Encampment.Patience + 4f ? CampWords.YouWereTold : CampWords.Inside);
                default: return false;
            }
        }

        private bool HeardFalling(Bandit fallen)
        {
            foreach (Bandit one in men.Men) if (one != fallen && !one.Self.Fighter.IsOut && Flat(one.transform.position - fallen.transform.position) < HearsHimFall) return true;
            return false;
        }

        /// <summary>The archer calls it, as long as he can.</summary>
        private void Says(string words)
        {
            _since = 0f;
            bool he = !_archer.Self.Fighter.IsOut;
            talk.Murmur(words, he ? CampWords.Archer : CampWords.Guard);
        }

        private bool Attack(string words)
        {
            _fights = true;
            talk.Interrupt();
            Says(words);
            AudioSource.PlayClipAtPoint(knocks, At(Post) + Vector3.up * 2.5f, .8f);
            session.WakeAt(Back.At, Back.Way);
            Ride ride = _horsemanship.Riding;
            if (ride != null && !ride.IsOver) ride.Halts = true;
            _camp.Forgets();
            men.Begin();
            return true;
        }

        /// <summary>Where he wakes up again: on the road, some way before the camp.</summary>
        public static (Vector3 At, Quaternion Way) Back => OnTheRoad(CedarRoad.Camp.Along - 42f);

        public static (Vector3 At, Quaternion Way) OnTheRoad(float along)
        {
            (float x, float z) = CedarRoad.At(along);
            (float bx, float bz) = CedarRoad.At(along + 3f);
            return (TollGate.Earth(new Vector3(x, 0f, z)), Quaternion.LookRotation(new Vector3(bx - x, 0f, bz - z)));
        }

        // ------------------------------------------------ what they do all day
        private void Sits()
        {
            if (_cook.Self.Fighter.IsOut) return;
            _cook.Self.Motor.Move(Vector3.zero);
            if (_camp.Warned || _cook.Body.Seated >= 1f) return;
            _cook.Body.Seated = 1f;
        }

        private void Patrols(float dt)
        {
            if (_guard.Self.Fighter.IsOut) return;
            if (_camp.Warned) { Faces(_guard); return; }
            if (_stay <= 0f && !_walks.Go(_guard.Self, At(Round[_at]), Walk, .35f)) return;
            _guard.Self.Motor.Move(Vector3.zero);
            _guard.Self.Motor.Face(Along(LooksTo[_at]));
            if ((_stay += dt) < Stays[_at]) return;
            (_stay, _at) = (0f, (_at + 1) % Round.Length);
        }

        private void Faces(Bandit one)
        {
            one.Self.Motor.Move(Vector3.zero);
            one.Self.Motor.Face(Vector3.ProjectOnPlane(player.transform.position - one.transform.position, Vector3.up));
        }

        /// <summary>Slowly from one side to the other. The path up from the road he always has in his eye; who comes from the far right or from behind may be missed.</summary>
        private void Looks()
        {
            if (_archer.Self.Fighter.IsOut) return;
            if (_camp.Warned) { Faces(_archer); return; }
            _archer.Self.Motor.Move(Vector3.zero);
            _archer.Self.Motor.Face(Quaternion.Euler(0f, 38f * Mathf.Clamp(1.6f * Mathf.Sin(_time * .32f), -1f, 1f) - 22f, 0f) * Along(Vector2.up));
        }

        /// <summary>They are where they belong, and know of nothing. Who was struck down lies there.</summary>
        private void Rest()
        {
            _fights = false;
            _camp.Forgets();
            if (men.IsOver) return;
            foreach (Watchfulness one in _aware) one.Forgets();
            foreach (Bandit one in men.Men) if (!one.Self.Fighter.IsOut) one.Plays = true;
            Home(_guard, At(Round[0]), Along(LooksTo[0]));
            Home(_archer, OnThePost, Along(Vector2.up));
            (_at, _stay) = (0, 0f);
            SitsDown();
        }

        private static void Home(Bandit one, Vector3 at, Vector3 way) { if (!one.Self.Fighter.IsOut) one.Self.Motor.Teleport(at + Vector3.up * .02f, Quaternion.LookRotation(way)); }

        private void Keep()
        {
            Array.Clear(_struck, 0, _struck.Length);
            Array.Clear(_out, 0, _out.Length);
            Rest();
        }

        /// <summary>He was beaten and wakes up on the road: it is as it was.</summary>
        private void BrokenOff() { if (_setsUp && men.Ready && !men.IsOver) StartCoroutine(Again()); }

        private IEnumerator Again() { yield return null; Keep(); } // after they have been set on their feet

        // ------------------------------------------------ afterwards
        private void Over()
        {
            bool news = false;
            if (!_camp.IsOver) { _fights = false; _camp.Falls(); news = true; }
            else if ((_look += Time.deltaTime) < .4f) return;
            _look = 0f;
            for (int i = 0; i < Encampment.Men; i++)
            {
                Bandit one = men.Men[i];
                news |= _camp.Knows(i, one.Self.Fighter.IsDead ? Fate.Dead : one.Tied ? Fate.Tied : Fate.Lies, one.Searched);
            }
            news |= _camp.Knows(men.BowTaken);
            if (news) _keeps?.Invoke(_camp.Kept);
        }
    }
}
