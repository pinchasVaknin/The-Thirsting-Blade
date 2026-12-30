using System;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// The overturned cart on the high road (<see cref="CartTrap"/>): puts it and the three men there while Ren is far away, lets the man under it call, begins the film (<see cref="CartSnare"/>, or <see cref="RoadBlock"/> when he goes on without helping),
    /// the talk and the fight, which is that of <see cref="Ambush"/>, and remembers what has become of everybody.
    /// Until a film begins nobody can be found: the leader is not in the world at all, and no blade or foot reaches the two under the cart.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class RoadTrap : MonoBehaviour
    {
        /// <summary>Metres from the cart: it is set up, or awake again; it sleeps. The land under it is there from much further on.</summary>
        private const float Wakes = 150f, Sleeps = 185f;
        private const float Reach = 1.15f, Yaw = 25f;
        /// <summary>So near the cart the sword stays in its scabbard: he comes to help.</summary>
        private const float Calm = 7f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Ambush ambush;
        [SerializeField] private GameObject cart, load, half;
        [SerializeField] private Texture2D cutCheek, grazedCheek;
        [SerializeField] private AudioClip creaks, knocks, thuds, rings, grazes;

        private CartTrap _trap;
        private TollGate _gate;
        /// <summary>The leader has heard from the toll gate.</summary>
        private Passage HowHePassed => _gate.Toll?.Passed ?? Passage.None;
        private CartSnare.Cast _cast;
        private IRoadFilm _film;
        private Horsemanship _horsemanship;
        private SwordThirst _thirst;
        private Action<string> _keeps;
        private Combatant _self;
        private SwordAnimator _body;
        private Transform _all;
        private Vector3 _middle, _place;
        private Quaternion _way;
        private float _along, _look;
        private int _shouts;
        private bool _calm;

        public CartTrap Trap => _trap;
        public CartSnare Snare_ => _film as CartSnare;
        public RoadBlock Block => _film as RoadBlock;
        public CartSnare.Cast Cast => _cast;
        public Ambush Band => ambush;
        /// <summary>It lies there and everybody is in his place.</summary>
        public bool Ready => _cast != null && _all.gameObject.activeSelf;
        /// <summary>For the tools.</summary>
        public string State => $"enabled {isActiveAndEnabled}, open {_trap != null}, set up {_cast != null}, middle {_middle}, ground {Ground(_middle, out _)}";
        /// <summary>Where he comes from, some way before it.</summary>
        public static (Vector3 At, Quaternion Way) Before(float metres)
        {
            (float x, float z) = CedarRoad.At(CedarRoad.Overturned.Along - metres);
            (float bx, float bz) = CedarRoad.At(CedarRoad.Overturned.Along - metres + 3f);
            return (new Vector3(x, 0f, z), Quaternion.LookRotation(new Vector3(bx - x, 0f, bz - z)));
        }

        /// <summary>Tools that begin on the road, where no story opens it.</summary>
        private static bool ByItself => Asked("-roadcheck") || Asked("-banditcheck") || Asked("-chargecheck") || Asked("-bowcheck") || Asked("-forest") && !Asked("-costs") && !Asked("-pictures") && !ForestWatch.Measures;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _horsemanship = FindFirstObjectByType<Horsemanship>();
            _gate = GetComponent<TollGate>();
        }

        private void Start() { if (ByItself) Open(null, Asked("-left") ? "TlD:60:1:12" : "", null); }

        /// <summary>From now on it waits for him.</summary>
        /// <param name="thirst">How the sword drinks; null when nobody has seen to it yet.</param>
        /// <param name="kept">What <see cref="CartTrap.Kept"/> said on another day.</param>
        public void Open(SwordThirst thirst, string kept, Action<string> keeps)
        {
            if (_trap != null) return;
            (_thirst, _trap, _keeps) = (thirst, CartTrap.From(kept), keeps);
            RoadPlace at = CedarRoad.Overturned;
            _middle = new Vector3(at.X, 0f, at.Z);
            Quaternion road = Before(0f).Way;
            _way = road * Quaternion.Euler(0f, Yaw, 0f); // whoever comes along the road looks at the man under it
            session.WokeUp += BrokenOff;
            talk.AsideTaken += Lift;
            talk.Said += Said;
            if (_trap.Stage == TrapStage.Over) { CutCheek(); player.Pack.Inherits(_trap); }
        }

        private void OnDestroy() { if (_film != null) _film.GivesBack(); }

        // ------------------------------------------------ setting it up
        internal static bool Ground(Vector3 at, out Vector3 point)
        {
            bool found = Physics.Raycast(new Vector3(at.x, 95f, at.z), Vector3.down, out RaycastHit hit, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore);
            point = hit.point;
            return found;
        }

        private bool _setsUp;

        private System.Collections.IEnumerator SetUp(Vector3 ground)
        {
            _setsUp = true;
            _middle = ground;
            _place = ground + Before(0f).Way * new Vector3(1.75f, 0f, .4f);
            _all = new GameObject("The overturned cart").transform;
            Instantiate(load, _place, _way, _all);
            Transform turned = Instantiate(cart, _place, _way, _all).transform;
            var hole = turned.gameObject.AddComponent<NavMeshObstacle>();
            (hole.shape, hole.center, hole.size, hole.carving) = (NavMeshObstacleShape.Box, new Vector3(0f, .5f, -.7f), new Vector3(3f, 1f, 1.7f), true);
            if (_thirst == null) _thirst = player.TryGetComponent(out SwordThirst awake) ? awake : ambush.WakesSword();

            yield return null;
            var cast = new CartSnare.Cast { Player = player, Rig = cameraRig, Hud = hud, Says = (who, words) => { if (words.Length > 0) talk.Murmur(words, who); else hud.Say("", ""); }, Cart = turned, Place = _place, Way = _way, Appears = Appears, Cut = () => WearsCheek(grazedCheek), Bleeds = CutCheek, Creaks = creaks, Knocks = knocks, Thuds = thuds, Rings = rings, Grazes = grazes };
            Vector3 stand = cast.At(0f, -CartSnare.StandsAt), comes = _way * Quaternion.Euler(0f, CartSnare.From, 0f) * Vector3.forward;
            // The leader last. Beaten they sit against the near edge, tied to the beams of the bed, and at the end of it.
            Vector3[] stands = { cast.At(CartSnare.YoungStands.x, CartSnare.YoungStands.y), cast.At(CartSnare.OldStands.x, CartSnare.OldStands.y), stand + comes * CartSnare.TalksAt };
            Vector3[] lie = { cast.At(1.9f, -3.9f), cast.At(-3.1f, -2.4f), stand + comes * 4.6f };
            bool over = _trap.Stage == TrapStage.Over;
            ambush.Lurks = true;
            turned.rotation = _way * Quaternion.Euler(over ? 0f : Snare.Pinned, 0f, 0f);
            yield return ambush.Set(new Ambush.Site
            {
                Cart = turned, Stands = stands, Ways = Array.ConvertAll(stands, s => Quaternion.LookRotation(Before(12f).At - new Vector3(s.x, 0f, s.z))),
                Seats = new[] { cast.At(.90f, -1.72f), cast.At(-1.00f, -1.72f), cast.At(-1.63f, -.62f) }, SeatWays = new[] { cast.Looks(180f), cast.Looks(180f), cast.Looks(-90f) },
                Was = over ? _trap : null, BowTaken = _trap.BowTaken, Lie = lie, LieWays = Array.ConvertAll(lie, s => Vector3.ProjectOnPlane(s - stand, Vector3.up).normalized),
                Placed = i =>
                {
                    if (i == 0) cast.Young = ambush.Men[0]; else if (i == 1) cast.Old = ambush.Men[1]; else (cast.Leader, cast.Bow) = (ambush.Men[2], ambush.Bow);
                    if (over) return;
                    if (i == 2) { ambush.Men[2].gameObject.SetActive(false); ambush.Bow.gameObject.SetActive(false); }
                    else LiesUnder(cast, i, 0f);
                }
            }, _thirst, _all);
            cast.Arrow = SplitArrow.Make(half, _all);
            _cast = cast;
        }

        internal static Vector3 Feet(Vector3 at) => Ground(at, out Vector3 point) ? point : at;

        // ------------------------------------------------ every moment
        private void Update()
        {
            if (_trap == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float far = Flat(here - _middle);
            if (_cast == null)
            {
                if (!_setsUp && far < Wakes && Ground(_middle, out Vector3 ground)) StartCoroutine(SetUp(ground));
                return;
            }
            bool sleeps = far > (_all.gameObject.activeSelf ? Sleeps : Wakes);
            if (_all.gameObject.activeSelf == sleeps) _all.gameObject.SetActive(!sleeps);
            if (sleeps || GameTime.Paused || Time.deltaTime <= 0f) return;

            Peace(_film == null && _trap.MayLift && far < Calm);
            if (_film != null)
            {
                talk.OfferAside(this, _film.Shot.Length > 0 && !_film.IsOver ? "Hold E  Skip" : "");
                if (_film is RoadBlock block) block.Goes(Time.deltaTime);
                return;
            }
            if (_trap.MayLift)
            {
                Lie(here);
                float aside = CedarRoad.Distance(here.x, here.z, out _along);
                switch (_trap.Tick(Time.deltaTime, far, _along - CedarRoad.Overturned.Along, aside))
                {
                    case TrapCall.Shouts: if (!talk.Busy) talk.Murmur(RoadWords.Shouts[_shouts++ % RoadWords.Shouts.Length], RoadWords.Old); break;
                    case TrapCall.Explains: talk.Murmur(RoadWords.Explains, RoadWords.Old); break;
                    case TrapCall.CallsAfter: talk.Murmur(RoadWords.CallsAfter, RoadWords.Old); break;
                    case TrapCall.LetsGoPast: Stop(); return;
                }
            }
            bool may = _trap.MayLift && !player.Rides && !player.Labours && !player.Works && _self.Target == null && Flat(here - _cast.At(0f, -CartSnare.StandsAt - .2f)) < Reach;
            talk.OfferAside(this, may ? "E  Lift the cart" : "");
            if ((_look += Time.deltaTime) > .4f) { _look = 0f; Remember(); }
        }

        /// <summary>While something is shown and said the horse stays where it was put.</summary>
        private static void HorseWaits(bool waits) { if (Steed.Here != null) Steed.Here.Waits = waits; }

        /// <summary>He comes to help: the sword stays where it is, and nobody is cut in two who lies under a cart.</summary>
        private void Peace(bool calm)
        {
            if (_calm == calm) return;
            _calm = calm;
            player.MayDraw = !calm;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private void Lie(Vector3 here)
        {
            float near = 1f - Mathf.InverseLerp(6f, 26f, Flat(here - _place));
            LiesUnder(_cast, 0, near);
            LiesUnder(_cast, 1, near);
            _cast.Cart.rotation = _way * Quaternion.Euler(Snare.Pinned + .12f * Mathf.Sin(Time.time * 3f), 0f, 0f);
        }

        /// <summary>The older one with his head and arms outside; the younger one, who is 0, deeper in the dark behind the mat.</summary>
        private void LiesUnder(CartSnare.Cast cast, int man, float near)
        {
            Bandit one = ambush.Men[man];
            float t = Time.time;
            one.Plays = true;
            one.Self.enabled = false; // no blade and no foot finds him
            one.Body.Hidden = true;
            Vector2 at = man == 0 ? CartSnare.YoungLies : CartSnare.OldLies;
            one.Lays(man == 0 ? Posture.Pinned(0f, 0f) : Posture.Pinned(near * (.55f + .45f * Mathf.Sin(t * 2.4f)), Mathf.Sin(t * 3f)), 1f, cast.At(at.x, at.y), cast.Looks(man == 0 ? CartSnare.YoungLooks : CartSnare.OldLooks));
        }

        /// <summary>From now on the leader is in the world: behind a tree, or wherever he is wanted.</summary>
        private void Appears(Vector3 at, Quaternion way)
        {
            Bandit leader = ambush.Men[2];
            leader.gameObject.SetActive(true);
            ambush.Bow.gameObject.SetActive(true);
            leader.Plays = true;
            leader.Lays(default, 0f, at, way);
        }

        /// <summary>The two can be fought.</summary>
        private void CanBeFought()
        {
            Peace(false);
            foreach (Bandit one in ambush.Men) one.Self.enabled = true;
        }

        // ------------------------------------------------ he helps
        private void Lift()
        {
            if (!talk.IsAsideOf(this) || !_trap.MayLift) return;
            Peace(false);
            var snare = new CartSnare(_cast);
            if (!player.Begin(snare)) return;
            _film = snare;
            HorseWaits(true);
            CanBeFought();
            talk.OfferAside(this, "");
            _trap.Lifts();
            snare.Over += () => Demand(RoadWords.Demand(HowHePassed));
            WakeHere();
        }

        /// <summary>He goes on without helping.</summary>
        private void Stop()
        {
            talk.OfferAside(this, "");
            CanBeFought();
            WakeHere();
            _cast.Cart.rotation = _way;
            Ride ride = _horsemanship.Riding;
            var block = new RoadBlock(_cast, ride != null && !ride.IsOver ? ride : null, _along > CedarRoad.Overturned.Along ? 1 : -1);
            block.Over += () => Demand(RoadWords.Stopped(HowHePassed));
            _film = block;
            HorseWaits(true);
        }

        private void WakeHere()
        {
            (Vector3 at, Quaternion way) = Before(30f);
            session.WakeAt(Feet(at), way);
        }

        private void Demand(Dialogue words)
        {
            _film.GivesBack();
            _trap.Talks();
            _cast.Leader.Self.Motor.Face(_self.transform.position - _cast.Leader.transform.position);
            talk.Play(words, _cast.Leader.transform, Fight);
        }

        /// <summary>He says no, and his left hand joins the right one.</summary>
        private void Said(Line line)
        {
            if (_trap.Stage != TrapStage.Talks || line.Who != TalkDirector.Self || line.Words != RoadWords.No) return;
            _self.SwordDrawn = player.KeepsSword = true;
            _body.Wields = SwordPoses.Ready;
        }

        private void Fight()
        {
            _trap.Fights();
            ambush.Lurks = false;
            ambush.Begin();
            _body.Wields = null;
            player.KeepsSword = false;
            _film = null;
            HorseWaits(false);
        }

        // ------------------------------------------------ what becomes of it
        /// <summary>He was beaten and wakes up on the road: they stand there, and nobody hides any more.</summary>
        private void BrokenOff()
        {
            if (_cast == null || _trap.Stage == TrapStage.Over) return;
            if (_film != null) { _film.GivesBack(); _film = null; }
            _trap.BrokenOff();
            HorseWaits(false);
            Peace(false);
            if (!_trap.Sprung) return; // something else has beaten him: they still lie there and wait
            CanBeFought();
            Appears(_cast.Leader.transform.position, _cast.Leader.transform.rotation);
            _cast.Cart.rotation = _way;
            foreach (Bandit one in ambush.Men) { one.Plays = false; one.Body.Hidden = false; }
            ambush.Lurks = false;
            _body.Wields = null;
            player.KeepsSword = false;
        }

        /// <summary>For the tool that looks at the fight alone: the three stand there, as after a defeat.</summary>
        public void StandReady()
        {
            _trap.Lifts();
            BrokenOff();
            foreach (Bandit one in ambush.Men) one.Again();
        }

        private void Remember()
        {
            if (_trap.Stage < TrapStage.Over) { if (!ambush.IsOver) return; _trap.IsOver(); }
            bool news = _trap.Knows(ambush.Pack.Coins, ambush.BowTaken, ambush.Pack.Arrows);
            for (int i = 0; i < CartTrap.Men; i++)
            {
                Bandit one = ambush.Men[i];
                news |= _trap.Knows(i, one.Self.Fighter.IsDead ? Fate.Dead : one.Tied ? Fate.Tied : Fate.Lies, one.Searched);
            }
            if (news) _keeps?.Invoke(_trap.Kept);
        }

        /// <summary>Another skin of his face, with the cut on the left cheek. It stays.</summary>
        private void CutCheek() => WearsCheek(cutCheek);

        private void WearsCheek(Texture2D skin)
        {
            foreach (SkinnedMeshRenderer part in player.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Material[] worn = part.sharedMaterials;
                for (int i = 0; i < worn.Length; i++)
                {
                    if (worn[i] == null || !worn[i].name.StartsWith("Samurai_skin")) continue;
                    var cut = new MaterialPropertyBlock();
                    cut.SetTexture("_BaseMap", skin);
                    part.SetPropertyBlock(cut, i);
                }
            }
        }

        public bool IsCut
        {
            get
            {
                foreach (SkinnedMeshRenderer part in player.GetComponentsInChildren<SkinnedMeshRenderer>())
                    for (int i = 0; i < part.sharedMaterials.Length; i++)
                    {
                        if (part.sharedMaterials[i] == null || !part.sharedMaterials[i].name.StartsWith("Samurai_skin")) continue;
                        var cut = new MaterialPropertyBlock();
                        part.GetPropertyBlock(cut, i);
                        if (cut.GetTexture("_BaseMap") == cutCheek) return true;
                    }
                return false;
            }
        }
    }
}
