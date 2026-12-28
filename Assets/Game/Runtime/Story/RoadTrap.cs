using System;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// The overturned cart on the high road (<see cref="CartTrap"/>): puts it and the three men there while Ren is far away, lets the man under it call, begins the film (<see cref="CartSnare"/>),
    /// the talk and the fight, which is that of <see cref="Ambush"/>, and remembers what has become of everybody.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class RoadTrap : MonoBehaviour
    {
        /// <summary>Metres from the cart: it is set up, or awake again; it sleeps. The land under it is there from much further on.</summary>
        private const float Wakes = 150f, Sleeps = 185f;
        private const float Reach = 1.15f, Waits = 21f, Yaw = 25f, Springs = 2.5f;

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
        private CartSnare.Cast _cast;
        private CartSnare _snare;
        private SwordThirst _thirst;
        private Action<string> _keeps;
        private Combatant _self;
        private SwordAnimator _body;
        private Transform _all;
        private Vector3 _middle, _place;
        private Quaternion _way;
        private float _along, _look, _springs = -1f, _angle, _dropped, _sinceDrop, _creptOld, _creptYoung;
        private int _shouts;
        private bool _shoots;

        public CartTrap Trap => _trap;
        public CartSnare Snare_ => _snare;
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
        private static bool ByItself => Asked("-roadcheck") || Asked("-forest") && !Asked("-costs") && !Asked("-pictures") && !ForestWatch.Measures;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
        }

        private void Start() { if (ByItself && !Ambush.Asked) Open(null, Asked("-left") ? "TlD:60:1:12" : "", null); }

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
            if (_trap.Stage == TrapStage.Over) CutCheek();
        }

        private void OnDestroy() { if (_snare != null) _snare.GivesBack(); }

        // ------------------------------------------------ setting it up
        private static bool Ground(Vector3 at, out Vector3 point)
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
            if (_thirst == null) _thirst = ambush.WakesSword();

            yield return null;
            var cast = new CartSnare.Cast { Player = player, Rig = cameraRig, Hud = hud, Says = (who, words) => { if (words.Length > 0) talk.Murmur(words, who); else hud.Say("", ""); }, Cart = turned, Place = _place, Way = _way, Cut = () => WearsCheek(grazedCheek), Bleeds = CutCheek, Creaks = creaks, Knocks = knocks, Thuds = thuds, Rings = rings, Grazes = grazes };
            Vector3 stand = cast.At(0f, -CartSnare.StandsAt), comes = _way * Quaternion.Euler(0f, CartSnare.From, 0f) * Vector3.forward;
            // The leader last. Beaten they sit against the near edge, tied to the beams of the bed, and at the end of it.
            Vector3[] stands = { cast.At(CartSnare.YoungStands.x, CartSnare.YoungStands.y), cast.At(CartSnare.OldStands.x, CartSnare.OldStands.y), stand + comes * CartSnare.TalksAt };
            ambush.Lurks = true;
            yield return ambush.Set(new Ambush.Site
            {
                Cart = turned, Stands = stands, Ways = Array.ConvertAll(stands, s => Quaternion.LookRotation(Before(12f).At - new Vector3(s.x, 0f, s.z))),
                Seats = new[] { cast.At(.90f, -1.72f), cast.At(-1.00f, -1.72f), cast.At(-1.63f, -.62f) }, SeatWays = new[] { cast.Looks(180f), cast.Looks(180f), cast.Looks(-90f) }
            }, _thirst, _all);
            (cast.Young, cast.Old, cast.Leader, cast.Bow) = (ambush.Men[0], ambush.Men[1], ambush.Men[2], ambush.Bow);
            cast.Arrow = SplitArrow.Make(half, _all);
            if (_trap.Stage == TrapStage.Over)
            {
                Vector3[] lie = { cast.At(1.9f, -3.9f), cast.At(-3.1f, -2.4f), stand + comes * 4.6f };
                ambush.WasLeft(_trap, lie, Array.ConvertAll(lie, s => Vector3.ProjectOnPlane(s - stand, Vector3.up).normalized));
                _cast = cast;
                yield break;
            }
            _angle = Snare.Pinned;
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

            if (_snare != null)
            {
                talk.OfferAside(this, _snare.Shot.Length > 0 && !_snare.IsOver ? "Hold E  Skip" : "");
                return;
            }
            if (_springs >= 0f) Spring(Time.deltaTime);
            else if (_trap.MayLift) Lie(here);
            if (_trap.Stage == TrapStage.Waits && !_trap.Sprung)
            {
                CedarRoad.Distance(here.x, here.z, out _along);
                switch (_trap.Tick(Time.deltaTime, far, _along - CedarRoad.Overturned.Along, _self.SwordDrawn, player.Rides))
                {
                    case TrapCall.Shouts: if (!talk.Busy) talk.Murmur(RoadWords.Shouts[_shouts++ % RoadWords.Shouts.Length], RoadWords.Old); break;
                    case TrapCall.Explains: talk.Murmur(RoadWords.Explains, RoadWords.Old); break;
                    case TrapCall.SeesSword: Begins(RoadWords.SeesSword, false); break;
                    case TrapCall.LetsGoPast: Begins(RoadWords.LetsGoPast, true); break;
                }
            }
            bool may = _trap.MayLift && !player.Rides && !player.Labours && !player.Works && _self.Target == null && Flat(here - _cast.At(0f, -CartSnare.StandsAt - .2f)) < Reach;
            talk.OfferAside(this, may ? "E  Lift the cart" : "");
            if ((_look += Time.deltaTime) > .4f) { _look = 0f; Remember(); }
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        /// <summary>One under the cart, his head and arms outside; the other one deeper in the dark, behind the mat.</summary>
        private void Lie(Vector3 here)
        {
            float near = 1f - Mathf.InverseLerp(6f, 26f, Flat(here - _place)), t = Time.time;
            if (!_cast.Leader.Plays)
            {
                foreach (Bandit one in ambush.Men) one.Plays = true;
                Vector3 comes = _way * Quaternion.Euler(0f, CartSnare.From, 0f) * Vector3.forward;
                _cast.Leader.Lays(default, 0f, Feet(_cast.At(0f, -CartSnare.StandsAt) + comes * Waits), Quaternion.LookRotation(-comes));
            }
            Vector2 a = CartSnare.OldLies, b = CartSnare.YoungLies;
            _cast.Old.Body.Hidden = _cast.Young.Body.Hidden = true;
            _cast.Old.Lays(Posture.Pinned(near * (.55f + .45f * Mathf.Sin(t * 2.4f)), Mathf.Sin(t * 3f)), 1f, _cast.At(a.x, a.y), _cast.Looks(180f));
            _cast.Young.Lays(Posture.Pinned(0f, 0f), 1f, _cast.At(b.x, b.y), _cast.Looks(CartSnare.YoungLooks));
            _cast.Cart.rotation = _way * Quaternion.Euler(_angle + .12f * Mathf.Sin(t * 3f), 0f, 0f);
        }

        // ------------------------------------------------ he helps
        private void Lift()
        {
            if (!talk.IsAsideOf(this) || !_trap.MayLift) return;
            _snare = new CartSnare(_cast);
            if (!player.Begin(_snare)) { _snare = null; return; }
            talk.OfferAside(this, "");
            _trap.Lifts();
            _snare.Over += Demand;
            WakeHere();
        }

        private void WakeHere()
        {
            (Vector3 at, Quaternion way) = Before(30f);
            session.WakeAt(Feet(at), way);
        }

        private void Demand()
        {
            _snare.GivesBack();
            _trap.Talks();
            _cast.Leader.Self.Motor.Face(_self.transform.position - _cast.Leader.transform.position);
            talk.Play(RoadWords.Demand(), _cast.Leader.transform, Fight);
        }

        /// <summary>He says no, and his left hand joins the right one.</summary>
        private void Said(Line line)
        {
            if (_trap.Stage == TrapStage.Talks && line.Who == TalkDirector.Self && line.Words == RoadWords.No) _body.Wields = SwordPoses.Ready;
        }

        private void Fight()
        {
            _trap.Fights();
            ambush.Lurks = false;
            ambush.Begin();
            _body.Wields = null;
            player.KeepsSword = false;
            _snare = null;
        }

        // ------------------------------------------------ he does not
        /// <summary>They come out by themselves.</summary>
        private void Begins(string words, bool shoots)
        {
            WakeHere();
            talk.OfferAside(this, "");
            talk.Murmur(words, RoadWords.Old);
            (_springs, _shoots, _sinceDrop, _creptOld, _creptYoung) = (0f, shoots, 0f, 0f, 0f);
            Vector3 stand = _cast.At(0f, -CartSnare.StandsAt), comes = _way * Quaternion.Euler(0f, CartSnare.From, 0f) * Vector3.forward;
            _cast.Leader.Self.Motor.Face(-comes);
            _goal = stand + comes * CartSnare.Shoots;
        }
        private Vector3 _goal;

        private void Spring(float dt)
        {
            _springs += dt;
            float t = _springs;
            // The older one heaves it up with his back, and they are out before it falls.
            _angle = t < 1.6f ? Mathf.Lerp(Snare.Pinned, Snare.Raised, Mathf.SmoothStep(0f, 1f, t / .45f)) : Snare.Falls(Snare.Raised, t - 1.6f);
            if (t - dt < 1.6f + Snare.Lands(Snare.Raised) && t >= 1.6f + Snare.Lands(Snare.Raised)) AudioSource.PlayClipAtPoint(thuds, _cast.At(0f, -CartSnare.Edge), 1f);
            _cast.Cart.rotation = _way * Quaternion.Euler(_angle, 0f, 0f);
            Out(_cast.Old, Mathf.Clamp(t / 1.05f, 0f, 1f) + Mathf.Clamp01((t - 1.05f) / .8f), CartSnare.OldLies, CartSnare.OldRises, CartSnare.OldLooks, ref _creptOld);
            Out(_cast.Young, Mathf.Clamp(t / 1.35f, 0f, 1f) + Mathf.Clamp01((t - 1.35f) / .8f), CartSnare.YoungLies, CartSnare.YoungRises, CartSnare.YoungLooks, ref _creptYoung);
            Combatant leader = _cast.Leader.Self;
            Vector3 left = Vector3.ProjectOnPlane(_goal - leader.transform.position, Vector3.up), him = _self.transform.position - leader.transform.position;
            if (_shoots)
            {
                // Past him, into the road before him: he shall stop.
                Bow bow = _cast.Bow;
                bow.Mark = _self;
                bow.WayIsFree = true;
                Vector3 side = Vector3.Cross(Vector3.up, him).normalized;
                bow.AimsAt = _self.transform.position + _self.transform.forward * 3.5f + side * 1.3f;
                leader.Motor.Move(Vector3.zero);
                leader.Motor.Face(Quaternion.Euler(0f, Bow.Aside, 0f) * him);
                if (bow.Cycle.Arrows < _arrows) { _shoots = false; (bow.Mark, bow.AimsAt) = (null, null); }
            }
            else
            {
                leader.Motor.Move(Vector3.ClampMagnitude(left * 2f, 2.4f));
                leader.Motor.Face(left.magnitude > .5f ? left : him);
            }
            _arrows = _cast.Bow.Cycle.Arrows;
            if (t < Springs || _shoots && t < 5f) return;
            _springs = -1f;
            (_cast.Bow.Mark, _cast.Bow.AimsAt) = (null, null);
            ambush.Lurks = false;
            ambush.Begin();
        }
        private int _arrows;

        private void Out(Bandit one, float comes, Vector2 lies, Vector2 rises, float looks, ref float crept)
        {
            if (comes >= 2f)
            {
                if (one.Body.Seated > 0f) one.Lays(default, 0f, _cast.At(rises.x, rises.y), one.transform.rotation);
                one.Body.Hidden = false;
                one.Self.Motor.Move(Vector3.zero);
                one.Self.Motor.Face(_self.transform.position - one.transform.position);
                one.Self.SwordDrawn = true;
                return;
            }
            Vector3 from = _cast.At(lies.x, lies.y), to = _cast.At(rises.x, rises.y);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(comes));
            crept = t * Vector3.Distance(from, to);
            Vector3 place = Vector3.Lerp(from, to, t), him = Vector3.ProjectOnPlane(_self.transform.position - place, Vector3.up).normalized;
            one.Body.Hidden = comes < 1.15f;
            one.Lays(Posture.ComesOut(comes, crept), comes < 1.8f ? 1f : Mathf.Max(.01f, 1f - Mathf.InverseLerp(1.8f, 2f, comes)), place, Quaternion.LookRotation(Vector3.Slerp(Vector3.Slerp(_cast.Looks(looks) * Vector3.forward, (to - from).normalized, t * 2f), him, comes - 1f)));
        }

        // ------------------------------------------------ what becomes of it
        /// <summary>He was beaten and wakes up on the road: they stand there, and nobody hides any more.</summary>
        private void BrokenOff()
        {
            if (_cast == null || _trap.Stage == TrapStage.Over) return;
            if (_snare != null) { _snare.GivesBack(); _snare = null; }
            _trap.BrokenOff();
            _springs = -1f;
            _angle = _trap.Sprung ? 0f : Snare.Pinned;
            _cast.Cart.rotation = _way;
            foreach (Bandit one in ambush.Men) { one.Plays = false; one.Body.Hidden = false; }
            ambush.Lurks = !_trap.Sprung;
            player.KeepsSword = false;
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
