using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ren with his bow, in the manner of Skyrim (the user's wish): a key takes it from his back, the left button kept down draws, let go it shoots, the right one lets it down.
    /// He shoots where the mark in the middle of the picture lies. The hands are <see cref="Drawing"/>, bow and arrow <see cref="Bow"/>. What he has shot stays there and can be taken back.
    /// Nobody of the village can be hit.
    /// </summary>
    [DefaultExecutionOrder(-9)] // after the player, before the bodies
    public sealed class RenArcher : MonoBehaviour
    {
        /// <summary>Metres a second with a raised bow.</summary>
        public const float Walks = 1.35f;
        private const float Farthest = 120f, Near = 1.3f, LowEnough = .5f, HighEnough = 1.95f, KeepsOff = .5f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private GameObject bow;
        [SerializeField] private AudioClip heart;

        private readonly Drawing _hands = new Drawing();
        /// <summary>What the hunter has taught him; while he learns it he may try it.</summary>
        public HeldBreath Breath { get; } = new HeldBreath();
        public bool Learns { get; set; }
        /// <summary>He lets go: asked before the arrow flies.</summary>
        public event System.Action Shot;
        /// <summary>The arrow he shot last; some of his lie about still.</summary>
        public Arrow Last { get; private set; }
        public bool ArrowsLie { get { for (int i = 0; _bow != null && i < _bow.RenArrows.Count; i++) if (_bow.RenArrows[i] != null && _bow.RenArrows[i].Rests) return true; return false; } }

        private readonly Plucking _plucks = new Plucking();
        private Combatant _self;
        private SwordAnimator _body;
        private Transform _hand;
        private Bow _bow;
        private Arrow _near, _taking;
        private bool _wanted, _thenSword, _looks;
        private float _shown, _told, _scan;
        private Vector3 _shaft;

        /// <summary>It is in his hand, or on the way there or back.</summary>
        public bool Out => _wanted || _bow != null && !_bow.Slung && !_bow.Lies;
        public bool InHand => _bow != null && _bow.InHand;
        /// <summary>He is at it: he stands sideways and goes slowly.</summary>
        public bool Aims => InHand && _hands.Aims;
        public Drawing Hands => _hands;
        public Bow Bow => _bow;
        /// <summary>Where the arrow would go, and whether he may shoot there.</summary>
        public Vector3 Point { get; private set; }
        public bool MayShoot { get; private set; }

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _hand = player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            player.Archer = this;
            _hands.Looses += Loose;
            _plucks.Taken += () => { if (_taking != null) Savings.InHand(_taking.transform, _hand, player.transform); };
            _plucks.PutAway += Stow;
            Breath.Beats += () => AudioSource.PlayClipAtPoint(heart, cameraRig.View.transform.position, .8f);
            talk.AsideTaken += TakeBack;
        }

        /// <summary>His hands are free for it.</summary>
        private bool May => player.isActiveAndEnabled && !_self.Fighter.IsDead && player.MayDraw && !player.StandsStill && player.Partner == null && !player.Rides && !player.Labours && !player.Sits && (_taking != null || !player.Works && !player.PicksUp) && !cameraRig.InSnapshot && !hud.Film;

        /// <summary>The one he wears; if he comes from another day, a new one of the same kind.</summary>
        private void FindBow()
        {
            if (_bow != null && !_bow.Lies || !player.Pack.Bow || _self.Fighter.IsDead) return;
            for (int i = 0; _bow == null && i < Bow.All.Count; i++) if (Bow.All[i].IsWornBy(_body)) _bow = Bow.All[i];
            if (_bow == null || _bow.Lies)
            {
                if (_bow == null) _bow = Instantiate(bow).GetComponent<Bow>();
                _bow.GiveTo(_body, false);
            }
            // It came from a place that falls asleep when he is far away: left there it would vanish from his back, and he could draw neither it nor the sword.
            _bow.transform.SetParent(null, true);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(_bow.gameObject, player.gameObject.scene);
            _bow.IsLedBy(_hands);
        }

        private void Update()
        {
            if (GameTime.Paused) { Tell(0f); return; }
            if (!player.isActiveAndEnabled) return;
            FindBow();
            if (_bow == null) return;
            float dt = Time.deltaTime;
            if (_self.Fighter.IsDead) { if (Out) { _wanted = false; _hands.Leave(); _bow.Fall(); } Rest(dt); return; }
            PlayerIntent keys = player.Intent;
            bool may = May;
            if (keys.Bow && may) { if (Out) PutAway(); else _wanted = true; }
            if (keys.ToggleSword && Out) { PutAway(); _thenSword = true; }
            if (!may) { if (Out) PutAway(); _thenSword = false; }
            if (_wanted)
            {
                if (_self.Fighter.State == CombatState.Load) _self.Fighter.DropLoad();
                if (_body.SwordIsAway && _self.Fighter.CanAct) { _bow.Unsling(); _wanted = false; _told = 3f; }
            }
            if (_thenSword && _bow.Slung) { _thenSword = false; _self.SwordDrawn = true; }
            if (InHand)
            {
                Fighter fighter = _self.Fighter;
                if (!fighter.CanAct) _hands.Leave();
                bool hands = fighter.CanAct && _taking == null;
                Looks();
                _hands.Tick(dt, hands && keys.Grip, keys.Feint, player.Pack.Arrows, MayShoot);
                if (keys.Grip && player.Pack.Arrows <= 0) _told = 1.5f;
            }
            Rest(dt);
            Offers(dt);
        }

        /// <summary>What everybody else has to know of it.</summary>
        private void Rest(float dt)
        {
            bool aims = Aims;
            Breath.Tick(GameTime.Step, (Saved.Breath || Learns) && aims && player.Intent.Run, _hands.Drawn);
            if (Breath.Holds) GameTime.SlowMotion(HeldBreath.Pace, .08f);
            cameraRig.Nearer = Breath.Near * HeldBreath.Nearer;
            _body.HasBow = Out && _taking == null;
            _body.Shoots = aims;
            _body.Hurries = _wanted && player.IsAttacked;
            if (aims || _looks) { _body.LooksAt = aims ? Point : (Vector3?)null; _looks = aims; }
            (cameraRig.AimsBow, cameraRig.Draws) = (aims, InHand ? _hands.Drawn : 0f);
            _shown = Mathf.MoveTowards(_shown, aims ? 1f : InHand && _taking == null ? .45f : 0f, dt * 5f);
            _told = Mathf.Max(0f, _told - dt);
            Tell(_shown);
        }

        private void Tell(float shown) => hud.Aiming(shown, _hands.Drawn, MayShoot, player.Pack.Arrows, Mathf.Clamp01(_told * 2f));

        public void PutAway()
        {
            _wanted = false;
            _hands.Leave();
            if (_bow != null && !_bow.Slung && !_bow.Lies) _bow.Sling();
        }

        /// <summary>What the mark lies on. The view stands beside him, so it must be found how far away that is, or the arrow would pass it.</summary>
        private void Looks()
        {
            Transform eye = cameraRig.View.transform;
            Vector3 way = eye.forward, from = eye.position + way * Mathf.Max(.2f, Vector3.Dot(player.transform.position + Vector3.up * 1.4f - eye.position, way) + .4f);
            float far = Physics.Raycast(from, way, out RaycastHit hit, Farthest, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.distance : Farthest;
            Vector3 end = from + way * far;
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                Combatant one = all[i];
                if (one == _self || one.Fighter.IsDead) continue;
                Vector3 feet = one.transform.position;
                if (BladeGeometry.SegmentDistance(from, end, feet + Vector3.up * .2f, feet + Vector3.up * 1.6f, out Vector3 met) > .38f) continue;
                far = Mathf.Min(far, Vector3.Dot(met - from, way));
            }
            Point = from + way * far;
            MayShoot = !InTheWay(from, Point);
            _bow.Aim = (Point - (player.transform.position + Vector3.up * 1.42f)).normalized;
        }

        /// <summary>Somebody of the village, or the horse.</summary>
        private static bool InTheWay(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < VillagerMind.All.Count; i++)
            {
                Vector3 feet = VillagerMind.All[i].transform.position;
                if (VillagerMind.All[i].isActiveAndEnabled && BladeGeometry.SegmentDistance(from, to, feet + Vector3.up * .2f, feet + Vector3.up * 1.6f, out _) < KeepsOff) return true;
            }
            if (Steed.Here == null) return false;
            Transform horse = Steed.Here.transform;
            return BladeGeometry.SegmentDistance(from, to, horse.position + Vector3.up * 1.1f - horse.forward * .8f, horse.position + Vector3.up * 1.4f + horse.forward * .9f, out _) < KeepsOff;
        }

        private void Loose(float power)
        {
            if (!player.Pack.ShootsOne()) return;
            Shot?.Invoke();
            _bow.Fly(Point, power);
            Last = _bow.Flown;
            _told = 2.5f;
        }

        // ------------------------------------------------ taken back
        private void Offers(float dt)
        {
            bool free = _taking == null && !talk.Busy && !Aims && !player.Works && !player.PicksUp && !player.Labours && !player.Rides && !player.Sits && !player.IsAttacked && _self.Target == null;
            if (!free) _near = null;
            else if ((_scan -= dt) <= 0f)
            {
                _scan = .12f;
                _near = null;
                float nearest = Near;
                Vector3 here = player.transform.position;
                for (int i = 0; i < _bow.RenArrows.Count; i++)
                {
                    Arrow one = _bow.RenArrows[i];
                    if (one == null || !one.Rests || one == _given && Time.time < _givenUntil) continue;
                    Vector3 to = one.transform.position - here;
                    float high = to.y, off = new Vector2(to.x, to.z).magnitude;
                    if (off >= nearest || high < -.5f || high > HighEnough || one.GetComponentInParent<Combatant>() is Combatant man && !man.Fighter.IsOut) continue;
                    (nearest, _near) = (off, one);
                }
            }
            talk.OfferAside(this, _near == null ? "" : _near.GetComponentInParent<Combatant>() != null ? "E  Pull your arrow out of him" : "E  Take your arrow back", true);
        }

        private Arrow _given;
        private float _givenUntil;

        private void TakeBack()
        {
            if (!talk.IsAsideOf(this) || _near == null || _taking != null) return;
            Arrow one = _near;
            Vector3 at = one.transform.position, here = player.transform.position;
            _taking = one;
            bool goes;
            if (at.y - here.y < LowEnough) goes = player.PickUp(at, () => { if (one != null) Savings.InHand(one.transform, _hand, player.transform); }, Stow);
            else
            {
                Vector3 way = Vector3.ProjectOnPlane(one.transform.forward, Vector3.up).normalized;
                if (way == Vector3.zero) way = player.transform.forward;
                // Out of a body it is pulled from where he stands: behind the shaft there may be a post, or the man himself.
                if (one.GetComponentInParent<Combatant>() != null && Vector3.ProjectOnPlane(at - here, Vector3.up) is var to && to.magnitude > .1f) way = to.normalized;
                _shaft = at - one.transform.forward * .12f;
                Vector3 stand = _shaft - way * .44f - Vector3.Cross(Vector3.up, way) * .12f;
                stand.y = here.y;
                goes = player.Work(_plucks, stand, way, () => Posture.PluckingAnArrow(_plucks.Progress, Quaternion.Inverse(player.transform.rotation) * (_shaft - player.transform.position) / _body.transform.lossyScale.y), () => Plucking.Weight(_plucks.Progress));
            }
            if (!goes) _taking = null;
            else StartCoroutine(Taking());
        }

        /// <summary>Something may come between: then it stays where it is.</summary>
        private System.Collections.IEnumerator Taking()
        {
            Arrow one = _taking;
            while (player.Works || player.PicksUp) yield return null;
            _taking = null;
            if (one != null && one.Rests) (_given, _givenUntil) = (one, Time.time + 6f); // it did not come out: for a while whatever else is to be done here comes first
        }

        private void Stow()
        {
            if (_taking == null) return;
            _taking.TakenBack();
            player.Pack.TakesOneBack();
            hud.Found(Find.OneArrow.Of(player.Pack.Arrows));
            _told = 2.5f;
        }
    }
}
