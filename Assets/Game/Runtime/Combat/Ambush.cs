using System;
using System.Collections;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// Men who fight together: three by a cart, a leader with a bow and two under him, or the two at the toll gate, whom nobody leads. It puts them there, begins the fight, and says what can be done with them afterwards: tie, search, take the bow; with the sword drawn and the button kept down he kills (<see cref="Resolve"/>).
    /// </summary>
    [DefaultExecutionOrder(115)] // the ropes after the bodies
    public sealed class Ambush : MonoBehaviour
    {
        private const float LetsGo = 48f;
        private const float Begins = 11f, Near = 1.75f, Before = .82f;
        private const int Arrows = 12;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private Menu menu;
        [SerializeField, Tooltip("The bow is for the last of them, who leads; without one nobody does.")] private GameObject cart, bow, ropeTurn, ropeKnot;
        [SerializeField] private GameObject[] men;
        [SerializeField] private AudioClip pulls, drip, bloodRises, heartbeat;
        [SerializeField] private Material crack, wetBlood;

        // Where they sit, seen from the cart: against the one wheel, against the other, against the side of the bed.
        private static readonly Vector3[] Seats = { new Vector3(.97f, 0f, -.25f), new Vector3(-.97f, 0f, -.25f), new Vector3(.86f, 0f, .66f) };
        private static readonly float[] SeatYaws = { 90f, -90f, 90f };
        // Where they stand when he comes, and where he comes from.
        private static readonly Vector3[] Stands = { new Vector3(-1.5f, 0f, -.4f), new Vector3(1.6f, 0f, .2f), new Vector3(.5f, 0f, 4.4f) };
        private static readonly Vector3 CartAt = new Vector3(-3.6f, 0f, 3.6f), Comes = new Vector3(0f, 0f, -12.5f);
        private const float CartYaw = 25f;
        [SerializeField, Tooltip("What each of them has on him, mon.")] private int[] coins = { 14, 9, 46 };
        [SerializeField] private string ties = "E  Tie him to the cart";

        private Bandit[] _men = new Bandit[3];
        private Transform[,] _ropes;
        private bool Led => bow != null;
        private readonly Tying _tying = new Tying();
        private CameraRig _rig;
        private Band _band;
        private Bow _bow;
        private Bandit _near, _tied, _toTie;
        private Combatant _self;
        private SwordAnimator _body;
        private bool _begun, _ready, _bowTaken;
        private float _size;

        public Band Band => _band;
        public SwordThirst Thirst { get; private set; }
        public Bandit[] Men => _men;
        public Bow Bow => _bow;
        public Pack Pack => player.Pack;
        /// <summary>They are at him.</summary>
        public bool Begun => _begun;
        public bool Ready => _ready;
        public Transform Cart { get; private set; }

        /// <summary>They do not begin by themselves when he comes near: somebody else leads them.</summary>
        public bool Lurks { get; set; }
        /// <summary>They have all been beaten.</summary>
        public bool IsOver => _ready && _band.IsOver;
        public bool BowTaken => _bowTaken;

        /// <summary>Where they stand, and where they sit once they are beaten: three of each, the leader last.</summary>
        public struct Site
        {
            public Transform Cart;
            public Vector3[] Stands, Seats;
            public Quaternion[] Ways, SeatWays;
            /// <summary>Called in the same frame in which one of them is made, before anybody can see him there.</summary>
            public Action<int> Placed;
            /// <summary>It was over on another day: what became of them, where they lie and which way. Null while it is still to come.</summary>
            public IFates Was;
            public Vector3[] Lie, LieWays;
        }

        /// <summary>"-bandits": the trial in the clearing, without the story.</summary>
        public static bool Asked => Array.Exists(Environment.GetCommandLineArgs(), a => a == "-bandits" || a == "-banditcheck");

        private void Awake()
        {
            _tying.Round += n => { if (n <= Core.Tying.Turns) _ropes[Index(_tied), n - 1].gameObject.SetActive(true); };
            _tying.Tight += () =>
            {
                _ropes[Index(_tied), Core.Tying.Turns].gameObject.SetActive(true);
                _tied.Tie();
                AudioSource.PlayClipAtPoint(pulls, _tied.SeatAt + Vector3.up * .5f, .5f);
            };
            _men = new Bandit[men.Length];
            _ropes = new Transform[men.Length, Core.Tying.Turns + 1];
            if (Asked && Led) StartCoroutine(Prepare());
        }

        private int Index(Bandit one) => Array.IndexOf(_men, one);

        private static Vector3 Ground(Vector3 at) =>
            Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 9f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point : at;

        private IEnumerator Prepare()
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _size = player.GetComponentInChildren<Animator>().transform.lossyScale.y;
            foreach (EnemyController other in FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            Vector3 middle = StoryPlace.Find("EmptyClearing").transform.position;

            Vector3[] stands = Array.ConvertAll(Stands, s => Ground(middle + s));
            Vector3 comes = Ground(middle + Comes);
            Quaternion way = Quaternion.Euler(0f, CartYaw, 0f);
            Vector3 cartAt = Ground(middle + CartAt);
            Vector3[] seats = Array.ConvertAll(Seats, s => Ground(cartAt + way * s));
            Transform stands_ = Instantiate(cart, cartAt, way).transform;
            var hole = stands_.gameObject.AddComponent<NavMeshObstacle>();
            (hole.shape, hole.center, hole.size, hole.carving) = (NavMeshObstacleShape.Box, new Vector3(0f, .5f, .4f), new Vector3(1.4f, 1f, 3.4f), true);

            Quaternion looks = Quaternion.LookRotation(Vector3.ProjectOnPlane(middle - comes, Vector3.up));
            session.WakeAt(comes, looks);
            _self.Motor.Teleport(comes + Vector3.up * .04f, looks);
            FindFirstObjectByType<CameraRig>().LookAlong(looks.eulerAngles.y);
            var site = new Site { Cart = stands_, Stands = stands, Seats = seats, Ways = Array.ConvertAll(stands, s => Quaternion.LookRotation(Vector3.ProjectOnPlane(comes - s, Vector3.up))), SeatWays = Array.ConvertAll(SeatYaws, yaw => way * Quaternion.Euler(0f, yaw, 0f)) };
            yield return Set(site, WakesSword(), null);
            menu.MayPause = true;
        }

        /// <summary>As it is after the first chapter: the sword has woken. For whoever tries something without the story.</summary>
        public SwordThirst WakesSword()
        {
            _body = player.GetComponent<SwordAnimator>();
            var inside = gameObject.AddComponent<AudioSource>();
            (inside.ignoreListenerVolume, inside.playOnAwake) = (true, false);
            SwordMark mark = SwordMark.On(_body, crack);
            (mark.Grown, mark.Heat) = (StoryDirector.FirstCrack, StoryDirector.Ember);
            return SwordThirst.On(player, mark, SwordBlood.On(_body, wetBlood, drip, inside), inside, new SwordThirst.Sounds { Rises = bloodRises, Heartbeat = heartbeat }, StoryDirector.Ember);
        }

        /// <summary>One man in a frame: all at once would be felt by whoever rides towards them.</summary>
        /// <param name="into">What they belong to; null for nothing.</param>
        public IEnumerator Set(Site site, SwordThirst thirst, Transform into)
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _size = player.GetComponentInChildren<Animator>().transform.lossyScale.y;
            _rig = FindFirstObjectByType<CameraRig>();
            (Cart, Thirst) = (site.Cart, thirst);
            _band = new Band(Led ? men.Length - 1 : men.Length, Led);
            if (Led)
            {
                _bow = Instantiate(bow, into).GetComponent<Bow>();
                _bow.gameObject.SetActive(false); // until there is somebody to hold it
            }
            for (int i = 0; i < men.Length; i++)
            {
                _men[i] = Instantiate(men[i], site.Stands[i], site.Ways[i], into).GetComponent<Bandit>();
                _men[i].name = men[i].name;
                _men[i].Join(_band, site.Seats[i], site.SeatWays[i], Led && i == men.Length - 1 ? _bow : null);
                for (int k = 0; k <= Core.Tying.Turns; k++)
                {
                    _ropes[i, k] = Instantiate(k < Core.Tying.Turns ? ropeTurn : ropeKnot, into).transform;
                    _ropes[i, k].gameObject.SetActive(false);
                }
                if (_men[i].Leads) _bow.gameObject.SetActive(true);
                if (site.Was != null) WasLeft(site.Was, i, site.Lie[i], site.LieWays[i]);
                site.Placed?.Invoke(i);
                for (int wait = 0; wait < 25; wait++) yield return null;
            }
            session.WokeUp += Again;
            talk.AsideTaken += Take;
            player.InsteadOfACut.Add(() => Beaten() != null); // beside him no cut by accident
            _ready = true;
        }

        /// <summary>It was over on another day: everybody is as he was left.</summary>
        private void WasLeft(IFates was, int man, Vector3 lies, Vector3 way)
        {
            _begun = true;
            _men[man].WasLeft(was.FateOf(man), was.IsSearched(man), lies, way);
            if (_men[man].Tied) for (int k = 0; k <= Core.Tying.Turns; k++) _ropes[man, k].gameObject.SetActive(true);
            if (!_men[man].Leads || !Pack.Bow) return;
            _bowTaken = true;
            _bow.GiveTo(_body, false);
        }

        /// <summary>He was beaten and wakes up: they stand there as before.</summary>
        private void Again()
        {
            if (IsOver && !Asked) return; // it is over for good; what beat him now was somebody else
            _band.Begin();
            (_begun, _toTie, _tied) = (false, null, null);
            Thirst.Clean();
            foreach (Bandit one in _men) one.Again();
            foreach (Transform rope in _ropes) rope.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_ready) return;
            if (_begun && _self.Fighter.IsDead) { foreach (Bandit one in _men) one.StandDown(); return; }
            if (_begun && !_band.IsOver && Nearest() > LetsGo) // he is gone, and they do not run after him for ever
            {
                foreach (Bandit one in _men) one.StandDown();
                _begun = false;
            }
            if (!_begun && !Lurks && !_self.Fighter.IsDead)
                foreach (Bandit one in _men) if (one.Self.DistanceTo(_self) < Begins) { Begin(); break; }
            if (_tied != null)
            {
                _tied.Bound = Mathf.MoveTowards(_tied.Bound, 1f, Time.deltaTime / .8f);
                if (!player.Works) { if (!_tied.Tied) Unbind(_tied); _tied = null; }
            }
            if (_toTie != null && !player.Labours) { TieUp(_toTie); _toTie = null; }
            Offer();
            Finishes();
        }

        private float Nearest()
        {
            float nearest = float.MaxValue;
            foreach (Bandit one in _men) if (!one.Self.Fighter.IsOut) nearest = Mathf.Min(nearest, one.Self.DistanceTo(_self));
            return nearest;
        }

        /// <summary>All of them against him, now.</summary>
        public void Begin()
        {
            _begun = true;
            foreach (Bandit one in _men) one.Plays = false;
            foreach (Bandit one in _men) one.Attack(_self);
        }

        private void Unbind(Bandit one)
        {
            one.Bound = 0f;
            for (int k = 0; k <= Core.Tying.Turns; k++) _ropes[Index(one), k].gameObject.SetActive(false);
        }

        private bool BowIsNear => Led && !_bowTaken && _bow.Lies && Flat(_bow.Place) < Near;
        private float Flat(Vector3 at) => Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude;

        private static Vector3 Lies(Bandit one) => one.Sits ? one.SeatAt : one.Place;

        private void Offer()
        {
            _near = null;
            string what = "";
            if (_band.IsOver && !player.Works && !player.Labours && !player.PicksUp && _self.Target == null && !_self.Fighter.IsDead)
            {
                float nearest = Near;
                foreach (Bandit one in _men)
                {
                    bool gone = one.Self.Fighter.IsDead;
                    if (!gone && !one.Sits && !one.Lies || gone && one.Searched) continue;
                    float away = Flat(Lies(one));
                    if (away < nearest) (nearest, _near) = (away, one);
                }
                if (_near != null) what = (_near.Searched ? "" : _near.Self.Fighter.IsDead || _near.Tied ? "E  Search him" : ties) + (_near.Self.Fighter.IsDead ? "" : (_near.Searched ? "" : "     ") + (_self.BladeReady ? "Hold left button  Finish him" : "R  Draw the sword"));
                if (BowIsNear && (_near == null || Flat(_bow.Place) < nearest)) (_near, what) = (null, "E  Take the bow and quiver");
            }
            talk.OfferAside(this, what);
        }

        /// <summary>The nearest who lies there or sits at the cart and still lives; also who was spared before.</summary>
        private Bandit Beaten()
        {
            if (!_band.IsOver) return null;
            Bandit him = null;
            float nearest = Near + .15f;
            foreach (Bandit one in _men)
                if ((one.Lies || one.Sits) && one.Self.Fighter.IsBeaten && Flat(Lies(one)) < nearest) (nearest, him) = (Flat(Lies(one)), one);
            return him;
        }

        /// <summary>The last thrust, only when he means it.</summary>
        private void Finishes()
        {
            Bandit him = _self.BladeReady && _self.Target == null && !player.Labours && !player.Works && !player.PicksUp && !GameTime.Paused ? Beaten() : null;
            float was = _resolve.Part;
            bool now = _resolve.Tick(Time.deltaTime, player.HoldsGrip, him != null);
            if (was > 0f || _resolve.Part > 0f) hud.Skips = _resolve.Part;
            if (now) player.Begin(new Finisher(player, _body, him, Thirst, _rig, hud), true);
        }
        private readonly Resolve _resolve = new Resolve();

        private void Take()
        {
            if (!talk.IsAsideOf(this)) return;
            if (_near == null)
            {
                if (BowIsNear) player.PickUp(_bow.Place, () => { _bowTaken = true; _bow.GiveTo(_body, false); Pack.TakeBow(Arrows); }, () => hud.Found(Find.Bow, Find.Arrows(Arrows)));
                return;
            }
            Bandit one = _near;
            if (one.Searched) return;
            if (!one.Self.Fighter.IsDead && !one.Tied) 
            {
                // The two who sit on the same side leave no room between them: Ren steps away to the outer side.
                if (one.Sits) TieUp(one);
                else player.Begin(new Drag(_self, _body, one, hud, one.Leads ? -1f : 1f, () => _toTie = one));
                return;
            }
            Vector3 at = Lies(one);
            if (one.Sits) at += one.SeatWay * Vector3.forward * .22f;
            int had = coins[Index(one)];
            player.PickUp(at, () => one.Searched = true, () => { Pack.TakeCoins(had); hud.Found(Find.Coins(had)); });
        }

        private void TieUp(Bandit one)
        {
            Vector3 ahead = one.SeatWay * Vector3.forward, stand = Ground(one.SeatAt + ahead * Before);
            Vector3 chest = new Vector3(0f, .60f, Before - .10f) / _size;
            if (player.Work(_tying, stand, -ahead, () => Posture.Tying(_tying.Progress, chest), () => Core.Tying.Weight(_tying.Progress))) _tied = one;
        }

        /// <summary>The rope lies round the chest, wherever the chest is.</summary>
        private void LateUpdate()
        {
            if (!_ready) return;
            for (int i = 0; i < _men.Length; i++)
                for (int k = 0; k <= Core.Tying.Turns; k++)
                {
                    if (!_ropes[i, k].gameObject.activeSelf) continue;
                    bool knot = k == Core.Tying.Turns;
                    _men[i].Body.Worn(true, new Vector3(knot ? .05f : 0f, knot ? 1.21f : 1.14f + .065f * k, knot ? .185f : 0f), Quaternion.Euler(0f, 0f, knot ? 0f : (k - 1) * 3f), out Vector3 at, out Quaternion turn);
                    _ropes[i, k].SetPositionAndRotation(at, turn);
                }
        }
    }
}
