using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What the two at the gate are about.</summary>
    public enum Guarding { Keep, Ask, Take, GiveBack, LetIn, Warn, Chase, Demand, Fight }

    /// <summary>
    /// The toll gate on the high road (<see cref="Toll"/>). Two guards: the older one at the table takes the money and lifts the bar, the younger one walks up and down with his naginata.
    /// It can be passed in three ways: paid; over the broken place in the wall, on foot and unseen (<see cref="Watchfulness"/>); or by fighting, which is that of <see cref="Ambush"/>.
    /// They never begin a fight for nothing: only when Ren strikes at them, or goes on where he must not be. The wall and the frame of the gate belong to the land; what moves is put there by this.
    /// Places are given as metres to the right of the road and ahead of the gate; the Vale is at minus.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class TollGate : MonoBehaviour
    {
        public static readonly Vector2 Table = new Vector2(3.4f, -2.75f), Fire = new Vector2(7.3f, -5.8f);
        private static readonly Vector2 AtTable = new Vector2(3.4f, -2.20f), AtBar = new Vector2(0f, -.70f), BarLeans = new Vector2(-2.75f, -.42f), Pays = new Vector2(3.4f, -3.36f), Gap = new Vector2(-.75f, .25f);
        private static readonly Vector2[] Round = { new Vector2(-4.6f, -3.3f), new Vector2(1.0f, -4.7f), new Vector2(14f, -3.4f), new Vector2(1.0f, -4.7f) };
        private static readonly Vector2[] LooksTo = { new Vector2(-.5f, -1f), new Vector2(-.2f, -1f), new Vector2(1f, -.15f), new Vector2(0f, -1f) };
        private static readonly float[] Stays = { 6f, 2.5f, 5f, 3.5f };

        /// <summary>Metres from the gate: they are put there, or awake again; they sleep.</summary>
        private const float Wakes = 120f, Sleeps = 150f;
        private const float Walk = 1.15f, Hurry = 3.9f, Hears = 5.6f, PayReach = 1.25f, HoldsFor = .8f, Often = 14f;
        /// <summary>Seconds he has to turn back; metres beyond the gate at which nobody follows him any more, and from which on he is past.</summary>
        private const float Patience = 6f, Lost = 32f, Past = 14f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private Ambush guards;
        [SerializeField] private GameObject leaf, bar, coins;
        [SerializeField] private AudioClip opens, knocks, clinks;

        private Toll _toll;
        private Action<string> _keeps;
        private SwordThirst _thirst;
        private Combatant _self;
        private Horsemanship _horsemanship;
        private Transform _all, _money, _hand;
        private GateLeaves _gate;
        private Vector3 _middle, _spot, _fall;
        private Quaternion _way;
        private Guarding _doing;
        private Bandit _old, _young;
        private readonly Walker _oldWalks = new Walker(), _youngWalks = new Walker();
        private readonly Watchfulness[] _aware = { new Watchfulness(), new Watchfulness() };
        private readonly Paying _pays = new Paying();
        private readonly Unbarring _unbars = new Unbarring();
        private bool _setsUp, _ajar, _hasPaid, _falls, _taken, _thrown, _saidShort, _renUnbars, _stooped;
        private float _time, _held, _stay, _look, _patience, _best, _unseen, _murmured = -99f, _asked = -99f, _lift, _size, _oldSize;
        private int _at, _step, _missing;
        private Vector3 _seenAt;

        public Toll Toll => _toll;
        public Guarding Doing => _doing;
        public Ambush Men => guards;
        public GateLeaves Leaves => _gate;
        public Transform Money => _money;
        public Bandit Old => _old;
        public Bandit Young => _young;
        public bool Ready => _gate != null && guards.Ready && _all.gameObject.activeSelf;
        /// <summary>For the tools: how much the two have noticed.</summary>
        public float Aware(int man) => _aware[man].Aware;

        /// <summary>Tools that begin here, where no story opens it.</summary>
        public static bool ByItself => Asked("-tollcheck") || Asked("-forest") && !Asked("-costs") && !Asked("-pictures") && !ForestWatch.Measures;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        public static Vector3 At(Vector2 place) { (float x, float z) = CedarRoad.AtGate(place.x, place.y); return Earth(new Vector3(x, 0f, z)); }

        /// <summary>The bare ground there: roofs, tables and walls stand on it. Where no land is loaded, what was given.</summary>
        public static Vector3 Earth(Vector3 at)
        {
            int count = Physics.RaycastNonAlloc(new Vector3(at.x, 95f, at.z), Vector3.down, Met, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Met[i].collider is TerrainCollider) return Met[i].point;
            return at;
        }
        private static readonly RaycastHit[] Met = new RaycastHit[16];

        private static Vector3 Along(Vector2 way) { (float x, float z) = CedarRoad.AtGate(way.x, way.y); return new Vector3(x - CedarRoad.TollGate.X, 0f, z - CedarRoad.TollGate.Z).normalized; }
        /// <summary>Metres to the right of the road, and beyond the gate.</summary>
        public static Vector2 Seen(Vector3 at) { (float right, float ahead) = CedarRoad.FromGate(at.x, at.z); return new Vector2(right, ahead); }
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _horsemanship = FindFirstObjectByType<Horsemanship>();
            var bones = player.GetComponentInChildren<Animator>();
            (_hand, _size) = (bones.GetBoneTransform(HumanBodyBones.RightHand), bones.transform.lossyScale.y);
            _pays.Shows += () => { _money = Instantiate(coins, _all).transform; Savings.InHand(_money, _hand, player.transform); };
            _pays.Lays += Lay;
            _unbars.Lifted += () => { _gate.Unbar(); _gate.Knock(); };
        }

        private void Start() { if (ByItself) Open(null, Asked("-left") ? "f11:Tl" : "", null); }

        /// <summary>From now on they are there.</summary>
        /// <param name="kept">What <see cref="Core.Toll.Kept"/> said on another day.</param>
        public void Open(SwordThirst thirst, string kept, Action<string> keeps)
        {
            if (_toll != null) return;
            (_thirst, _toll, _keeps) = (thirst, Toll.From(kept), keeps);
            _middle = new Vector3(CedarRoad.TollGate.X, 0f, CedarRoad.TollGate.Z);
            _way = Quaternion.Euler(0f, CedarRoad.GateYaw, 0f);
            session.WokeUp += BrokenOff;
        }

        private void Remember() => _keeps?.Invoke(_toll.Kept);

        // ------------------------------------------------ setting it up
        private IEnumerator SetUp()
        {
            _setsUp = true;
            _middle = At(Vector2.zero);
            _all = new GameObject("The toll gate").transform;
            if (_thirst == null) _thirst = player.TryGetComponent(out SwordThirst awake) ? awake : guards.WakesSword();
            _gate = new GateLeaves(leaf, bar, _middle, _way, _all, opens, knocks);
            if (_toll.IsOpen) _gate.StandsOpen(LeansAt, LeansSo);
            yield return null;
            guards.Lurks = true;
            Vector3 toRoad = Along(new Vector2(0f, -1f));
            Vector3[] stands = { At(AtTable), At(Round[0]) }, lie = { At(new Vector2(2.2f, -5.2f)), At(new Vector2(-2.4f, -4.2f)) };
            Quaternion south = Quaternion.LookRotation(toRoad);
            yield return guards.Set(new Ambush.Site
            {
                Cart = _all, Stands = stands, Ways = new[] { south, south }, Seats = new[] { At(new Vector2(-4.1f, -.62f)), At(new Vector2(-5.5f, -.62f)) }, SeatWays = new[] { south, south },
                Was = _toll.IsOver ? _toll : null, Lie = lie, LieWays = new[] { Along(new Vector2(.6f, -1f)), Along(new Vector2(-1f, -.3f)) },
                Placed = i =>
                {
                    Bandit one = guards.Men[i];
                    if (i == 0) (_old, _oldSize) = (one, one.GetComponentInChildren<Animator>().transform.lossyScale.y); else _young = one;
                    one.Self.Fighter.StrikeReceived += (outcome, contact) => { if (outcome != StrikeOutcome.Ignored) Struck(); };
                    one.Self.Fighter.StateChanged += state => { if (state == CombatState.Stagger) Struck(); };
                    if (!_toll.IsOver) one.Plays = true;
                }
            }, _thirst, _all);
            Keep();
        }

        private Vector3 LeansAt => At(BarLeans) + Vector3.up * .80f;
        private Quaternion LeansSo => _way * Quaternion.Euler(-9f, 0f, 78f);

        // ------------------------------------------------ every moment
        private void Update()
        {
            if (_toll == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float far = Flat(here - _middle), dt = Time.deltaTime;
            if (!_setsUp) { if (far < Wakes && At(Vector2.zero).y != 0f) StartCoroutine(SetUp()); return; }
            if (!guards.Ready) return;
            bool sleeps = far > (_all.gameObject.activeSelf ? Sleeps : Wakes);
            if (_all.gameObject.activeSelf == sleeps) { if (sleeps) Rest(); _all.gameObject.SetActive(!sleeps); }
            if (sleeps || GameTime.Paused || dt <= 0f || _self.Fighter.IsDead) return;

            _gate.Tick(dt);
            Vector2 at = Seen(here);
            if (guards.IsOver) { Over(at); return; }
            if (_doing == Guarding.Fight) { if (guards.Begun) return; Keep(); } // he is gone, and they go back
            else Watch(dt, at, here);
            _time += dt;
            switch (_doing)
            {
                case Guarding.Keep: Keeps(dt, at, here); break;
                case Guarding.Ask: Stand(_old, _oldWalks, AtTable, here); Stand(_young, _youngWalks, _ajar ? Gap : new Vector2(1.0f, -3.4f), here); break;
                case Guarding.Take: Takes(); break;
                case Guarding.GiveBack: GivesBack(dt); break;
                case Guarding.LetIn: LetsIn(dt); break;
                case Guarding.Warn: Warns(dt, at, here); break;
                case Guarding.Chase: Chases(dt, at, here); break;
                case Guarding.Demand: Demands(dt, at, here); break;
            }
            Offer(at);
            if (at.y > Past && _doing != Guarding.Chase && _doing != Guarding.Demand && !_toll.IsOpen && _toll.SneaksPast()) Remember();
        }

        /// <summary>They are where they belong, and nothing has happened yet that is not remembered.</summary>
        private void Rest()
        {
            if (guards.IsOver || _doing == Guarding.Fight) return;
            Free();
            if (!_toll.IsOpen) { _gate.Shut(); _ajar = false; }
            if (_money != null && !_hasPaid) Destroy(_money.gameObject);
            _old.Self.Motor.Teleport(At(AtTable), Quaternion.LookRotation(Along(Vector2.down)));
            _young.Self.Motor.Teleport(At(Round[0]), Quaternion.LookRotation(Along(Vector2.down)));
            Keep();
        }

        private void Keep()
        {
            (_doing, _time, _step, _stay) = (Guarding.Keep, 0f, 0, 0f);
            foreach (Watchfulness one in _aware) one.Forgets();
            if (guards.IsOver) return;
            _old.Plays = _young.Plays = true;
        }

        private void Begin(Guarding what) => (_doing, _time, _step) = (what, 0f, 0);

        private void Says(string words, string who, bool now = true)
        {
            if (!now && (talk.Busy || Time.time - _murmured < Often)) return;
            _murmured = Time.time;
            talk.Murmur(words, who);
        }

        // ------------------------------------------------ keeping watch
        private static bool Beyond(Vector2 at) => at.y > .4f && Mathf.Abs(at.x) < CedarRoad.WallEnds + 12f;
        private static bool AtTheWall(Vector2 at) => at.y > -6f && at.y <= .4f && at.x > 17f && at.x < CedarRoad.WallEnds;

        /// <summary>What each of them sees and hears of him, where he has no business to be.</summary>
        private void Watch(float dt, Vector2 at, Vector3 here)
        {
            bool climbs = player.Vaults != null;
            _stooped = player.Stoops && !climbs;
            bool wrong = !_toll.IsOpen && (Beyond(at) || AtTheWall(at));
            float pace = climbs ? 2f : _self.Motor.Velocity.magnitude;
            _unseen += dt;
            for (int i = 0; i < 2; i++)
            {
                Bandit one = guards.Men[i];
                Vector3 to = here - one.transform.position;
                float distance = Flat(to), angle = Vector3.Angle(one.transform.forward, Vector3.ProjectOnPlane(to, Vector3.up));
                bool sees = distance < Watchfulness.Sees && Watchfulness.MaySee(distance, angle, _stooped) && !Physics.Linecast(one.transform.position + Vector3.up * 1.6f, here + Vector3.up * (_stooped ? 1.1f : 1.45f), Layers.Scenery, QueryTriggerInteraction.Ignore);
                bool hears = Watchfulness.Hears(distance, pace, _stooped);
                if (sees || hears) (_unseen, _seenAt) = (0f, here);
                if (!_aware[i].Tick(dt, distance, wrong && sees, wrong && hears) || !wrong) continue;
                if (Beyond(at)) { if (_doing == Guarding.Keep || _doing == Guarding.Warn) Alarm(); }
                else if (_doing == Guarding.Keep) { Says(TollWords.AwayFromWall, TollWords.Young); Begin(Guarding.Warn); }
                _aware[i].Forgets();
            }
        }

        private void Keeps(float dt, Vector2 at, Vector3 here)
        {
            float near = Flat(here - _old.transform.position);
            bool before = at.y < 0f;
            if (before && near < 8f) Stand(_old, _oldWalks, AtTable, here);
            else Stand(_old, _oldWalks, AtTable, At(AtTable) + Along(Vector2.down));

            if (_ajar && !_toll.IsOpen)
            {
                Stand(_young, _youngWalks, Gap, before ? here : At(Gap) + Along(Vector2.down));
                if (at.y > .5f && at.y < 4f && Mathf.Abs(at.x) < 2.6f && _time > 3f && _wasBefore) { Fight(TollWords.AsYouLike, TollWords.Young); return; } // past him, through the gate
            }
            else Patrols(dt, before && near < 6f && !_toll.IsOpen ? here : (Vector3?)null);
            _wasBefore = at.y < 0f;

            if (_toll.IsOpen || !before) return;
            if (player.Rides && at.y > -17f && Mathf.Abs(at.x) < 12f) { Says(TollWords.OffTheHorse, TollWords.Old, false); return; }
            if (near > 9f) return;
            if (_self.SwordDrawn && _self.Target == null) { if (Time.time - _asked > Often && !talk.Busy) { _asked = Time.time; Says(TollWords.PutItAway, TollWords.Old); } }
            else if (!_toll.Told)
            {
                if (near > Hears || player.Rides || player.Labours || player.Works || player.PicksUp || talk.Busy) return;
                session.WakeAt(Back.At, Back.Way);
                Begin(Guarding.Ask);
                talk.Play(TollWords.Asks(), _old.transform, () => { _toll.Tells(); Remember(); Keep(); _murmured = Time.time; }, line => line == TollWords.YoungSpeaks ? _young.transform : null);
            }
            else if (near < 7f && !player.Works) Says(TollWords.Slowly, TollWords.Old, false);
        }
        private bool _wasBefore;

        /// <summary>Where he wakes up again: on the road, some way before the gate.</summary>
        public static (Vector3 At, Quaternion Way) Back
        {
            get
            {
                (float x, float z) = CedarRoad.At(CedarRoad.TollGate.Along - 30f);
                (float bx, float bz) = CedarRoad.At(CedarRoad.TollGate.Along - 27f);
                return (Earth(new Vector3(x, 0f, z)), Quaternion.LookRotation(new Vector3(bx - x, 0f, bz - z)));
            }
        }

        private void Patrols(float dt, Vector3? watches)
        {
            Vector3 goal = At(Round[_at]);
            if (watches.HasValue) { _young.Self.Motor.Move(Vector3.zero); _young.Self.Motor.Face(Vector3.ProjectOnPlane(watches.Value - _young.transform.position, Vector3.up)); return; }
            if (_stay <= 0f && !_youngWalks.Go(_young.Self, goal, Walk, .35f)) return;
            _young.Self.Motor.Move(Vector3.zero);
            _young.Self.Motor.Face(Along(LooksTo[_at]));
            if ((_stay += dt) < Stays[_at]) return;
            (_stay, _at) = (0f, (_at + 1) % Round.Length);
        }

        /// <returns>True when he is there.</returns>
        private bool Stand(Bandit one, Walker walks, Vector2 place, Vector3 looksAt, float pace = Walk)
        {
            if (!walks.Go(one.Self, At(place), pace, .3f)) return false;
            one.Self.Motor.Face(Vector3.ProjectOnPlane(looksAt - one.transform.position, Vector3.up));
            return true;
        }

        // ------------------------------------------------ paying
        private void Offer(Vector2 at)
        {
            bool may = _doing == Guarding.Keep && _toll.Told && !_toll.IsOpen && !talk.Busy && !player.Rides && !player.Labours && !player.Works && !player.PicksUp && !_self.SwordDrawn && _self.Target == null && (at - Pays).magnitude < PayReach;
            int has = player.Pack.Coins;
            string what = !may ? "" : has > 0 ? has == _hasSaid ? _offer : $"Hold E  Pay {Toll.Price} mon   You have {has}" : $"Hold E  Pay {Toll.Price} mon   You have none";
            if (may) (_offer, _hasSaid) = (what, has);
            talk.OfferAside(this, what);
            float held = may && talk.IsAsideOf(this) && player.HoldsTalk ? _held + Time.deltaTime : 0f;
            if (held > 0f || _held > 0f) hud.Skips = held / HoldsFor;
            _held = held;
            if (_held < HoldsFor) return;
            (_held, hud.Skips) = (0f, 0f);
            if (has <= 0) { Begin(Guarding.GiveBack); (_step, _missing) = (3, Toll.Price); Says(TollWords.Nothing, TollWords.Old); return; }
            Vector3 stand = At(Pays);
            _spot = At(Table) + Vector3.up * .795f + Along(Vector2.down) * .08f;
            if (!player.Work(_pays, stand, Along(Vector2.up), () => Posture.Reaching(HandAt(), _pays.Progress < Paying.Laid ? .85f : .25f), () => Paying.Weight(_pays.Progress))) return;
            talk.OfferAside(this, "");
            _hasPaid = false;
            Begin(Guarding.Take);
        }
        private string _offer = "";
        private int _hasSaid = -1;

        /// <summary>From the fold of the kimono to the table, seen from him.</summary>
        private Vector3 HandAt() => Vector3.Lerp(new Vector3(-.01f, 1.17f, .185f), Wrist(player.transform, _spot, _size), Paying.Reaches(_pays.Progress));
        private static Vector3 Wrist(Transform who, Vector3 spot, float size) => Quaternion.Inverse(who.rotation) * (spot - who.position) / size + new Vector3(.02f, .075f, -.10f);

        private void Lay()
        {
            if (_money == null) return;
            _money.SetParent(_all, true);
            _money.SetPositionAndRotation(_spot, _way * Quaternion.Euler(0f, 30f, 0f));
            AudioSource.PlayClipAtPoint(clinks, _spot, .45f);
        }

        private void Takes()
        {
            Stand(_old, _oldWalks, AtTable, player.transform.position);
            Patrols(0f, player.transform.position);
            if (player.Works) return;
            if (_money == null || _money.parent != _all) { if (_money != null) Destroy(_money.gameObject); Keep(); return; } // something has come between
            _missing = _toll.Pays(player.Pack);
            if (_missing == 0)
            {
                _hasPaid = true;
                Remember();
                Says(TollWords.Enough, TollWords.Old);
                Begin(Guarding.LetIn);
                return;
            }
            Begin(Guarding.GiveBack);
            player.Partner = _old.transform; // he stays, and looks at him
            Says(TollWords.Short(_missing), TollWords.Old);
        }

        /// <summary>It is not enough: the older one pushes the coins off the table, and Ren picks them up.</summary>
        private void GivesBack(float dt)
        {
            const float reaches = 1.5f, sweeps = 2.1f, falls = 2.45f, back = 3.1f;
            Patrols(0f, player.transform.position);
            if (_step == 0)
            {
                float out_ = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reaches - .7f, reaches, _time)), over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sweeps, falls, _time)), home = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(falls + .1f, back, _time));
                Vector3 edge = _spot + Along(Vector2.down) * .26f, hand = Vector3.Lerp(_spot, edge, over) + Along(Vector2.up) * .05f;
                Transform he = _old.transform;
                _old.Lays(Posture.Reaching(Vector3.Lerp(new Vector3(.16f, 1.02f, .24f), Wrist(he, hand, _oldSize), out_ * (1f - home)), .2f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.2f, .8f, _time)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(falls + .3f, back, _time))), he.position, Quaternion.LookRotation(Along(Vector2.down)));
                if (!_falls) _money.position = Vector3.Lerp(_spot, edge, over);
                if (over >= 1f && !_falls) (_falls, _fall) = (true, Along(Vector2.down) * .55f);
                if (_time >= back) _step = 1;
            }
            if (_falls) Drops(dt);
            if (_step == 1 && !_falls && _time > back + .5f && player.PickUp(_money.position, () => Savings.InHand(_money, _hand, player.transform), () => { Destroy(_money.gameObject); _money = null; })) { _step = 2; player.Partner = null; }
            else if (_step == 1 && _time > back + 4f) { player.Partner = null; Destroy(_money.gameObject); _money = null; _step = 3; }
            if (_step == 2 && !player.PicksUp) { if (_money != null) Destroy(_money.gameObject); _money = null; _step = 3; }
            if (_step < 3 || _time < 3.2f || talk.Busy) return;
            Says(TollWords.Pray, TollWords.Young);
            Keep();
        }

        private void Drops(float dt)
        {
            _fall += Physics.gravity * dt;
            Vector3 next = _money.position + _fall * dt;
            float ground = Savings.Ground(new Vector3(next.x, _middle.y + .4f, next.z)).y + .004f;
            _money.Rotate(Vector3.up, 140f * dt, Space.World);
            if (next.y > ground) { _money.position = next; return; }
            _money.position = new Vector3(next.x, ground, next.z);
            _falls = false;
            AudioSource.PlayClipAtPoint(clinks, next, .6f);
        }

        // ------------------------------------------------ opening
        private void LetsIn(float dt)
        {
            Patrols(dt, null);
            if (_ajar || Unbars(dt, 1f)) { if (_toll.IsOpen) { if (_ajar || Stand(_old, _oldWalks, AtTable, player.transform.position)) Keep(); return; } _toll.Opens(); Remember(); Says(TollWords.GoOn, TollWords.Old); }
        }

        /// <summary>The older one goes to the gate, lifts the bar, leans it against the wall, and pushes the leaves open.</summary>
        /// <returns>True once they are on their way.</returns>
        private bool Unbars(float dt, float quick)
        {
            Transform he = _old.transform;
            Quaternion ahead = _way;
            switch (_step)
            {
                case 0:
                    if (!Comes(AtBar, quick > 1f ? 2.6f : Walk)) return false;
                    _old.Self.Motor.Face(ahead * Vector3.forward);
                    if (Vector3.Angle(he.forward, ahead * Vector3.forward) > 4f) return false;
                    (_step, _lift, _taken) = (1, 0f, false);
                    return false;
                case 1:
                {
                    _lift = Mathf.Min(1f, _lift + dt * quick / Unbarring.Length);
                    float up = Unbarring.Up(_lift);
                    if (!_taken && _lift > Unbarring.Off) { _taken = true; _gate.Unbar(); _gate.Knock(); }
                    // The hands stay under it: at the end only the legs are his own again.
                    float given = Unbarring.Weight(_lift);
                    _old.Lays(Posture.LiftsABar(up), given, At(AtBar), ahead);
                    (_old.Body.Arms, _old.Body.LeftGiven, _old.Body.RightGiven) = (Posture.LiftsABar(1f), _lift > .5f ? 1f : 0f, _lift > .5f ? 1f : 0f);
                    if (_lift > Unbarring.Grips) Carries(Mathf.InverseLerp(Unbarring.Grips, Unbarring.Grips + .08f, _lift), up);
                    if (_lift >= 1f) _step = 2;
                    return false;
                }
                case 2:
                {
                    bool there = Comes(BarLeans + new Vector2(.35f, -.75f), quick > 1f ? 2.2f : 1f);
                    Carries(1f, 1f);
                    if (!there) return false;
                    (_step, _lift, _barFrom, _barWas) = (3, 0f, _gate.Bar.position, _gate.Bar.rotation);
                    return false;
                }
                case 3:
                {
                    _old.Self.Motor.Move(Vector3.zero);
                    _old.Self.Motor.Face(Along(new Vector2(-.3f, 1f)));
                    _lift = Mathf.Min(1f, _lift + dt * quick / .9f);
                    float t = Mathf.SmoothStep(0f, 1f, _lift);
                    _gate.Bar.SetPositionAndRotation(Vector3.Lerp(_barFrom, LeansAt, t), Quaternion.Slerp(_barWas, LeansSo, t));
                    _old.Body.LeftGiven = _old.Body.RightGiven = 1f - Mathf.InverseLerp(.7f, 1f, _lift);
                    if (_lift < 1f) return false;
                    _gate.Knock();
                    _step = 4;
                    return false;
                }
                case 4:
                    if (!Comes(new Vector2(0f, -.62f), quick > 1f ? 2.4f : Walk)) return false;
                    _old.Self.Motor.Face(ahead * Vector3.forward);
                    if (Vector3.Angle(he.forward, ahead * Vector3.forward) > 8f) return false;
                    (_step, _lift) = (5, 0f);
                    return false;
                case 5:
                {
                    // Against them with both hands, and after them for a step or two; the rest they do by their own weight.
                    _lift += dt * quick;
                    float hands = Mathf.SmoothStep(0f, 1f, _lift / .45f) * (1f - Mathf.SmoothStep(0f, 1f, (_lift - 1.7f) / .4f));
                    (_old.Body.Arms, _old.Body.LeftGiven, _old.Body.RightGiven) = (Posture.Pushing, hands, hands);
                    if (_lift > .5f) _gate.Push();
                    _old.Self.Motor.Move(_lift > .6f && _lift < 1.8f ? ahead * Vector3.forward * .75f : Vector3.zero);
                    if (_lift < 2.2f) return false;
                    _old.Self.Motor.Move(Vector3.zero);
                    _step = 6;
                    return true;
                }
                default: return true;
            }
        }
        /// <summary>The last steps to the gate he goes straight: so near to it no way is known.</summary>
        private bool Comes(Vector2 place, float pace)
        {
            Vector3 goal = At(place), to = Vector3.ProjectOnPlane(goal - _old.transform.position, Vector3.up);
            if (Seen(_old.transform.position).y > -1.2f || to.magnitude < 1.5f)
            {
                bool there = to.magnitude < .1f;
                _old.Self.Motor.Move(there ? Vector3.zero : Vector3.ClampMagnitude(to * 4f, pace));
                if (to.magnitude > .3f) _old.Self.Motor.Face(to);
                return there;
            }
            return _oldWalks.Go(_old.Self, goal, pace, .1f);
        }

        private Vector3 _barFrom;
        private Quaternion _barWas;

        /// <summary>The bar lies on the hands of the older one.</summary>
        private void Carries(float given, float up)
        {
            Transform he = _old.transform;
            Vector3 hands = he.position + he.rotation * new Vector3(0f, Mathf.Lerp(1.37f, 1.62f, up) + .06f, Mathf.Lerp(.40f, .34f, up) + .10f) * _oldSize;
            _gate.Bar.SetPositionAndRotation(Vector3.Lerp(_gate.Bar.position, hands, given), Quaternion.Slerp(_gate.Bar.rotation, he.rotation, given));
        }

        // ------------------------------------------------ where he must not be
        private void Warns(float dt, Vector2 at, Vector3 here)
        {
            Stand(_old, _oldWalks, AtTable, here);
            Vector2 goal = new Vector2(Mathf.Min(at.x - 2.2f, CedarRoad.Breach - 1.5f), -3f);
            if (AtTheWall(at) || _unseen < 2f) _patience = 5f;
            _patience -= dt;
            if ((at - goal).magnitude > 1.6f) Stand(_young, _youngWalks, goal, here, 2.4f);
            else { _young.Self.Motor.Move(Vector3.zero); _young.Self.Motor.Face(Vector3.ProjectOnPlane(here - _young.transform.position, Vector3.up)); }
            if (_patience < 0f || at.x < 13f || at.y < -13f) Keep();
        }

        private void Alarm()
        {
            Says(TollWords.Stop, TollWords.Young);
            Begin(Guarding.Chase);
            session.WakeAt(Back.At, Back.Way);
        }

        /// <summary>The older one opens, and they run to where they last knew him.</summary>
        private void Chases(float dt, Vector2 at, Vector3 here)
        {
            bool open = _ajar || Unbars(dt, 1.7f);
            if (open) _ajar = true;
            if (Returns(at)) return;
            if (_gate.Open < .95f) _unseen = 0f; // they know that he is there, and where
            if (!open) { Stand(_young, _youngWalks, new Vector2(1.1f, -1.4f), At(new Vector2(0f, 4f)), Hurry); return; }
            bool knows = _unseen < 5f;
            Vector3 goal = knows ? here : _seenAt;
            Stand(_old, _oldWalks, new Vector2(.7f, 1.6f), goal, 2f);
            float gap = Flat(here - _young.transform.position);
            _youngWalks.Go(_young.Self, goal, Hurry, 2.6f);
            if (gap < 4.5f && knows) { Says(TollWords.BackWithYou, TollWords.Young); Begin(Guarding.Demand); (_patience, _best) = (Patience, Flat(here - _middle)); return; }
            if (gap > Lost || _unseen > 14f) GivesUp();
        }

        private void GivesUp()
        {
            if (_toll.SneaksPast()) Remember();
            Keep();
        }

        /// <summary>He has gone back to where he came from.</summary>
        private bool Returns(Vector2 at)
        {
            if (at.y > -.5f) return false;
            Says(TollWords.GoBack, TollWords.Young);
            if (_ajar) Keep(); else Begin(Guarding.Warn);
            _wasBefore = true;
            if (!_ajar) Free();
            return true;
        }

        private void Demands(float dt, Vector2 at, Vector3 here)
        {
            if (Returns(at)) return;
            Stand(_old, _oldWalks, AtTable, here, 1.6f); // out of the way back, and there the money is taken
            float gap = Flat(here - _young.transform.position), home = Flat(here - _middle);
            if (gap > 3.4f) _youngWalks.Go(_young.Self, here, Hurry, 2.6f);
            else { _young.Self.Motor.Move(Vector3.zero); _young.Self.Motor.Face(Vector3.ProjectOnPlane(here - _young.transform.position, Vector3.up)); }
            if (home < _best - .8f) (_best, _patience) = (home, Mathf.Max(_patience, 3.5f)); // he is on his way
            _patience -= dt;
            if (gap > Lost) { GivesUp(); return; }
            if (_patience < 0f || home > _best + 6f) Fight(TollWords.AsYouLike, TollWords.Young);
        }

        // ------------------------------------------------ the fight
        private void Struck()
        {
            if (_doing != Guarding.Fight && !_self.Fighter.IsDead) Fight(TollWords.AfterBlow, TollWords.Young);
        }

        private void Fight(string words, string who)
        {
            if (_doing == Guarding.Fight) return;
            Begin(Guarding.Fight);
            talk.OfferAside(this, "");
            talk.Interrupt();
            talk.Murmur(words, who);
            Free();
            session.WakeAt(Back.At, Back.Way);
            Ride ride = _horsemanship.Riding;
            if (ride != null && !ride.IsOver) ride.Halts = true;
            _toll.ForcesHisWay();
            Remember();
            guards.Begin();
        }

        /// <summary>Nobody is in the middle of anything any more.</summary>
        private void Free()
        {
            player.Partner = null;
            (_held, hud.Skips) = (0f, 0f);
            if (_falls || _money != null && !_hasPaid && _money.parent != _all) { Destroy(_money.gameObject); _money = null; _falls = false; }
            if (_old.Body.Seated > 0f && !_old.Self.Fighter.IsOut) _old.Lays(default, 0f, _old.transform.position, _old.transform.rotation);
            _old.Body.LeftGiven = _old.Body.RightGiven = 0f;
            if (!_gate.Barred && _gate.Open <= 0f && _gate.Bar.position.y > _middle.y + 1f) _gate.Bar.SetPositionAndRotation(LeansAt, LeansSo);
        }

        /// <summary>He was beaten and wakes up before the gate: it is as it was.</summary>
        private void BrokenOff()
        {
            if (_gate == null || guards.IsOver) return;
            Free();
            _toll.BrokenOff();
            if (!_toll.IsOpen) { _gate.Shut(); _ajar = false; }
            Remember();
            if (guards.Ready) Keep();
        }

        // ------------------------------------------------ afterwards
        private void Over(Vector2 at)
        {
            if (!_toll.IsOver) { _toll.Falls(); Free(); Remember(); }
            if ((_look += Time.deltaTime) > .4f)
            {
                _look = 0f;
                bool news = false;
                for (int i = 0; i < Toll.Men; i++)
                {
                    Bandit one = guards.Men[i];
                    news |= _toll.Knows(i, one.Self.Fighter.IsDead ? Fate.Dead : one.Tied ? Fate.Tied : Fate.Lies, one.Searched);
                }
                if (news) Remember();
            }
            if (_renUnbars) { Unbarred(); return; }
            bool may = _gate.Open <= 0f && !player.Rides && !player.Labours && !player.Works && !player.PicksUp && _self.Target == null && (at - AtBar).magnitude < 1.2f && (talk.Aside.Length == 0 || talk.IsAsideOf(this));
            talk.OfferAside(this, may ? _gate.Barred ? "E  Lift the bar" : "E  Open the gate" : "");
            if (!may || !player.Intent.Talk) return;
            if (player.Work(_unbars, At(AtBar), _way * Vector3.forward, () => Posture.LiftsABar(Unbarring.Up(_unbars.Progress)), () => Unbarring.Weight(_unbars.Progress))) (_renUnbars, _lift) = (true, 0f);
        }

        /// <summary>Ren lifts it himself, throws it aside, and the leaves go open.</summary>
        private void Unbarred()
        {
            if (player.Works)
            {
                float t = _unbars.Progress;
                if (t <= Unbarring.Grips || _gate.Barred && t > Unbarring.Off) return;
                Transform he = player.transform;
                float up = Unbarring.Up(t);
                if (t < .74f) _gate.Bar.position = Vector3.Lerp(_gate.Bar.position, he.position + he.rotation * new Vector3(0f, Mathf.Lerp(1.37f, 1.62f, up) + .06f, Mathf.Lerp(.40f, .34f, up) + .10f) * _size, Mathf.InverseLerp(Unbarring.Grips, Unbarring.Grips + .08f, t));
                else
                {
                    if (_lift <= 0f) (_barFrom, _barWas) = (_gate.Bar.position, _gate.Bar.rotation);
                    _lift = Mathf.InverseLerp(.74f, .98f, t);
                    _gate.Bar.SetPositionAndRotation(Vector3.Lerp(_barFrom, LeansAt, _lift) + Vector3.down * (.25f * Mathf.Sin(_lift * Mathf.PI)), Quaternion.Slerp(_barWas, LeansSo, _lift));
                }
                return;
            }
            _renUnbars = false;
            if (_gate.Barred) return;
            _gate.Bar.SetPositionAndRotation(LeansAt, LeansSo);
            _gate.Knock();
            _gate.Push();
            _toll.Opens();
            Remember();
        }
    }
}
