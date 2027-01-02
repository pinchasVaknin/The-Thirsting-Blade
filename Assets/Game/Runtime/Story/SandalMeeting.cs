using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Daikichi beside the high road (<see cref="Mender"/>): he sits on a fallen trunk and mends the sandal of a child. He talks, sees the sword, stands up and draws with a trembling hand, and then waits.
    /// Everything after that comes from what Ren does: the sword away, a blow, or his back. Beaten he goes on his knees. Whoever stays and speaks to him sends him home.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class SandalMeeting : MonoBehaviour
    {
        /// <summary>Metres: he is put there, or awake again; he sleeps; Ren keeps the sword in its scabbard; he begins to speak; a horse is stopped.</summary>
        private const float Wakes = 110f, Sleeps = 140f, Calm = 15f, Speaks = 6.5f, Stops = 13f;
        /// <summary>His feet before the middle of the trunk when he sits on it.</summary>
        private const float Before = .58f;
        private const float Near = 2.3f, GivesUpAt = 48f, Walks = 1.15f, Limps = .8f;

        /// <summary>Where the sandal is.</summary>
        private enum Kept { Hand, Fold, Ground, Right }

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField, Tooltip("Wakes the sword where no story has done it.")] private Ambush ambush;
        [SerializeField] private GameObject man, sandal;

        private Mender _mender;
        private Action<string> _keeps;
        private SwordThirst _thirst;
        private Combatant _self;
        private SwordAnimator _body;
        private Horsemanship _horsemanship;
        private Bandit _man;
        private Fighter _fighter;
        private Transform _sandal, _straw, _all, _laid;
        private Quaternion _fell;
        private Vector3 _ground, _from;
        private Quaternion _fromWay;
        private Kept _kept;
        private float _moved = 1f, _since, _breath, _tremble;
        private bool _busy, _struck, _calm, _talks, _onKnees, _leaves, _walksHome, _unarmed, _sinks, _toTrunk;
        private readonly Walker _walker = new Walker();
        private readonly Resolve _resolve = new Resolve();
        private readonly Lending _lending = new Lending();
        private MenderStage _was;

        public Mender Mender => _mender;
        public Bandit Man => _man;
        public Transform Sandal => _sandal;
        public SwordThirst Thirst => _thirst;
        /// <summary>He has left the forest and nobody has seen where to.</summary>
        public bool IsGone { get; private set; }
        public bool Leaves => _leaves;
        /// <summary>He sits there, or stands where he fought.</summary>
        public bool Ready => _man != null && _man.gameObject.activeInHierarchy;
        public float Seated => _man.Body.Seated;

        /// <summary>Tools that begin here, where no story opens it.</summary>
        public static bool ByItself => Asked("-sandalcheck");
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        /// <summary>Metres to the right of the trunk and ahead of it, as he sees it.</summary>
        public static Vector3 At(float right, float ahead) { (float x, float z) = CedarRoad.AtMender(right, ahead); return TollGate.Earth(new Vector3(x, 0f, z)); }
        public static Quaternion Way => Quaternion.Euler(0f, CedarRoad.MenderYaw, 0f);
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private float Distance => Flat(player.transform.position - _man.transform.position);

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _horsemanship = FindFirstObjectByType<Horsemanship>();
            _lending.Released += () => _onKnees = false;
        }

        private void Start()
        {
            if (!ByItself) return;
            Open(null, Asked("-parted") ? "p00" : Asked("-hurt") || Asked("-late") ? "u00" : Asked("-dead") ? "d00" : Asked("-home") ? "h00" : Asked("-gohei") ? "d10" : Asked("-told") ? "d11" : "", null);
        }

        /// <summary>From now on he sits there.</summary>
        /// <param name="kept">What <see cref="Core.Mender.Kept"/> said on another day.</param>
        public void Open(SwordThirst thirst, string kept, Action<string> keeps)
        {
            if (_mender != null) return;
            (_thirst, _mender, _keeps) = (thirst, Mender.From(kept), keeps);
            _was = _mender.Stage;
            IsGone = _mender.Stage == MenderStage.Home;
            session.WokeUp += BrokenOff;
            talk.AsideTaken += Take;
            talk.Said += Said;
            player.InsteadOfACut.Add(() => _man != null && _mender.MayBeKilled && Ready && Distance < Near); // no cut by accident beside a beaten man
        }

        // ------------------------------------------------ setting it up
        private void SetUp()
        {
            _all = new GameObject("Daikichi beside the road").transform;
            _all.gameObject.AddComponent<AfterTheBody>().Follows = Carries;
            if (_thirst == null) _thirst = player.TryGetComponent(out SwordThirst awake) ? awake : ambush.WakesSword();
            Vector3 at = At(0f, Before);
            _man = Instantiate(man, at, Way, _all).GetComponent<Bandit>();
            _man.name = man.name;
            _man.Join(new Band(1, false), at, Way, null);
            _man.Yields = true;
            _fighter = _man.Self.Fighter;
            _fighter.StrikeReceived += (outcome, contact) => _struck |= outcome != StrikeOutcome.Ignored;
            _sandal = Instantiate(sandal, _all).transform;
            _straw = Straw(sandal, _all);
            _man.Plays = true;
            Keep(Kept.Hand, true);
            switch (_mender.Stage)
            {
                case MenderStage.Hurt:
                    _fighter.EndsAs(false);
                    _unarmed = true;
                    Keep(Kept.Fold, true);
                    SitsAtOnce();
                    break;
                case MenderStage.Dead:
                    _man.WasLeft(Fate.Dead, false, At(.9f, 2.4f), Way * Vector3.right);
                    _sinks = _unarmed = true;
                    _ground = At(.4f, 1.7f);
                    Keep(Kept.Ground, true);
                    _sandal.gameObject.SetActive(!_mender.SandalTaken);
                    break;
                default: SitsAtOnce(); break;
            }
            _fighter.WasBeaten += Beaten;
            _fighter.Died += Dies;
        }

        private void SitsAtOnce()
        {
            _man.Self.Motor.Teleport(At(0f, Before) + Vector3.up * .02f, Way);
            Sits(_mender.Stage == MenderStage.Hurt ? Posture.HurtOnABench(0f) : Posture.Mending(0f), SeatKind.Bench, 1f, 0f);
        }

        // ------------------------------------------------ every moment
        private void Update()
        {
            player.IsKept = false;
            if (_mender == null || !streamer.Ready || !player.isActiveAndEnabled || IsGone) return;
            Vector3 middle = new Vector3(CedarRoad.Mender.X, 0f, CedarRoad.Mender.Z), here = player.transform.position;
            float far = Flat(here - middle), dt = Time.deltaTime;
            if (_man == null) { if (far < Wakes && At(0f, 0f).y != 0f) SetUp(); return; }
            bool sleeps = Mathf.Min(far, Distance) > (_all.gameObject.activeSelf ? Sleeps : Wakes);
            if (_all.gameObject.activeSelf == sleeps)
            {
                if (sleeps && _walksHome) { IsGone = true; Offer(""); }
                _all.gameObject.SetActive(!sleeps);
            }
            if (sleeps || GameTime.Paused || dt <= 0f || _self.Fighter.IsDead) return;

            player.IsKept = _talks || _busy || Distance < Core.Mender.Away && _mender.Stage is MenderStage.Armed or MenderStage.Kneels;
            _since += dt;
            _breath = Mathf.Sin(Time.time * 2.3f);
            Peace(_mender.Stage == MenderStage.Mends && Distance < Calm);
            if (_mender.MayBeAttacked && !_leaves && Attacked()) Fight();
            _struck = false;
            switch (_mender.Stage)
            {
                case MenderStage.Mends: Mends(dt); break;
                case MenderStage.Armed: Waits(dt); break;
                case MenderStage.Parted: Parted(dt); break;
                case MenderStage.Fights: if (Distance > GivesUpAt) { _man.StandDown(); _man.Plays = true; _mender.Flees(); } break;
                case MenderStage.Kneels: Kneels(dt); break;
                case MenderStage.Hurt: Hurt(dt); break;
                case MenderStage.Home: GoesHome(dt); break;
                case MenderStage.Dead: LiesThere(dt); break;
            }
            Offers();
            Finishes();
            if (_was == _mender.Stage) return;
            (_was, _since) = (_mender.Stage, 0f);
            Remember();
        }

        private void Remember() => _keeps?.Invoke(_mender.Kept);

        /// <summary>Gohei knows.</summary>
        public void Tells() { _mender.Tells(); Remember(); }

        /// <summary>He comes with nothing in his hand; the talk decides what is drawn.</summary>
        private void Peace(bool calm)
        {
            if (_calm == calm) return;
            _calm = calm;
            player.MayDraw = !calm;
        }

        /// <summary>He was struck, or a blow is coming at him.</summary>
        private bool Attacked()
        {
            if (_struck) return true;
            if (_self.Fighter.State != CombatState.Windup && _self.Fighter.State != CombatState.Strike || Distance > 3.1f) return false;
            return Vector3.Angle(_self.transform.forward, Vector3.ProjectOnPlane(_man.transform.position - _self.transform.position, Vector3.up)) < 60f;
        }

        // ------------------------------------------------ how he holds himself
        /// <summary>Goes down to it, or gets up from it, and stays.</summary>
        private bool Sits(in Posture pose, SeatKind seat, float goal, float takes)
        {
            SwordAnimator body = _man.Body;
            _man.Self.Motor.Move(Vector3.zero);
            body.Seat = seat;
            body.Seated = takes <= 0f ? goal : Mathf.MoveTowards(body.Seated, goal, Time.deltaTime / takes);
            bool down = body.Seated > 0f;
            body.Bends = down ? pose : (Posture?)null;
            body.OnTheGround = down;
            body.LapLaid = Mathf.SmoothStep(0f, 1f, body.Seated);
            return body.Seated == goal;
        }

        private void FacesRen(float within = 180f)
        {
            Vector3 to = Vector3.ProjectOnPlane(player.transform.position - _man.transform.position, Vector3.up);
            if (Vector3.Angle(_man.transform.forward, to) < within) _man.Self.Motor.Face(to);
        }

        private void LooksAtRen(bool looks) => _man.Body.LooksAt = looks ? player.transform.position + Vector3.up * 1.5f : (Vector3?)null;

        private void Keep(Kept where, bool atOnce = false)
        {
            if (_kept == where && !atOnce) return;
            (_kept, _moved, _from, _fromWay) = (where, atOnce ? 1f : 0f, _sandal.position, _sandal.rotation);
            _sandal.gameObject.SetActive(true);
        }

        /// <summary>The bodies are posed late in the frame; what is in a hand comes after them.</summary>
        [DefaultExecutionOrder(130)]
        private sealed class AfterTheBody : MonoBehaviour
        {
            public Action Follows;
            private void LateUpdate() => Follows();
        }

        /// <summary>The sandal is where his hand is, in the fold of his kimono, or on the ground.</summary>
        private void Carries()
        {
            if (_man == null) return;
            _moved = Mathf.MoveTowards(_moved, 1f, Time.deltaTime / (_kept == Kept.Ground ? .42f : _kept == Kept.Right ? .18f : .5f));
            Quaternion way = _man.transform.rotation;
            Vector3 at;
            Quaternion turn;
            switch (_kept)
            {
                case Kept.Hand: (at, turn) = InHand(_man.Body, false, _moved); break;
                case Kept.Fold: _man.Body.Worn(true, new Vector3(-.02f, 1.20f, .12f), Quaternion.Euler(-80f, 0f, 0f), out at, out turn); break;
                case Kept.Right: (at, turn) = InHand(_man.Body, true, _moved); break;
                default: (at, turn) = (_ground, _fell); break;
            }
            float t = _kept == Kept.Ground ? _moved * _moved : Mathf.SmoothStep(0f, 1f, _moved);
            _sandal.SetPositionAndRotation(Vector3.Lerp(_from, at, t), Quaternion.Slerp(_fromWay, turn, t));
            _straw.gameObject.SetActive(_kept == Kept.Hand && _moved >= 1f && _man.Body.Seated > .98f);
            if (_straw.gameObject.activeSelf) Stretch(_straw, at, turn, _man.Body.RightPinch);
            if (_kept == Kept.Fold && _moved >= 1f && _sandal.gameObject.activeSelf) _sandal.gameObject.SetActive(false);
        }

        /// <summary>Thickness of the straw sole, and how far behind its middle, near the heel, the fingers lie under it.</summary>
        private const float Sole = .0135f, AtHeel = .036f;

        /// <summary>The sandal in a hand: the sole on the fingers, the thumb on the heel, the toes to the little finger.</summary>
        public static (Vector3 At, Quaternion Turn) InHand(SwordAnimator body, bool right, float weight)
        {
            Pose held = body.HoldFlat(right, Sole, weight);
            return (held.position - held.rotation * Vector3.forward * AtHeel, held.rotation * Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>The straw he mends it with, a metre long and as thick as one; it wants <see cref="Stretch"/>.</summary>
        public static Transform Straw(GameObject sandal, Transform parent)
        {
            GameObject straw = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            straw.name = "Straw";
            DestroyImmediate(straw.GetComponent<Collider>());
            straw.transform.SetParent(parent, false);
            straw.GetComponent<Renderer>().sharedMaterial = Array.Find(sandal.GetComponentInChildren<Renderer>().sharedMaterials, m => m.name.StartsWith("straw"));
            return straw.transform;
        }

        /// <summary>From where it comes out of the sole to the fingers that pull it.</summary>
        public static void Stretch(Transform straw, Vector3 sandal, Quaternion turn, Vector3 fist)
        {
            Vector3 from = sandal + turn * new Vector3(-.034f, .009f, -.036f), way = fist - from;
            straw.SetPositionAndRotation(from + way * .5f, Quaternion.FromToRotation(Vector3.up, way));
            straw.localScale = new Vector3(.0034f, way.magnitude * .5f, .0034f);
        }

        /// <summary>It slips out of his kimono.</summary>
        private void DropsSandal(Vector3 at)
        {
            if (_kept == Kept.Ground) return;
            _ground = TollGate.Earth(at) + Vector3.up * .004f;
            _fell = _man.transform.rotation * Quaternion.Euler(0f, 35f, 0f);
            Keep(Kept.Ground);
        }

        // ------------------------------------------------ he mends, he talks, he draws
        private void Mends(float dt)
        {
            Sits(Posture.Mending(Time.time), SeatKind.Bench, 1f, 1.2f);
            if (_talks) return;
            LooksAtRen(false);
            float near = Distance;
            Ride ride = _horsemanship.Riding;
            if (ride != null && !ride.IsOver) { if (near < Stops) ride.Halts = true; return; }
            if (near > Speaks || _self.Target != null || talk.Busy || player.Labours || player.Works || player.PicksUp) return;
            WakesHere();
            if (_mender.Met) { Draws(); return; }
            _talks = true;
            HorseWaits(true);
            talk.Play(MenderWords.Meets(), _man.transform, () => { _talks = false; HorseWaits(false); Draws(); });
        }

        private static void HorseWaits(bool waits) { if (Steed.Here != null) Steed.Here.Waits = waits; }

        private void Said(Line line)
        {
            if (_man != null && _talks && line.Words == MenderWords.SeesTheSword) LooksAtRen(true);
        }

        private void WakesHere()
        {
            (Vector3 at, Quaternion way) = BanditCamp.OnTheRoad(CedarRoad.Mender.Along - 24f);
            session.WakeAt(at, way);
        }

        /// <summary>Both swords come out: his, and Ren's hand is faster than his thoughts. What then happens is up to the player.</summary>
        private void Draws()
        {
            _mender.Draws();
            Peace(false);
            _self.SwordDrawn = player.KeepsSword = true;
        }

        private void Waits(float dt)
        {
            Keep(Kept.Fold);
            LooksAtRen(true);
            if (Sits(Posture.Mending(Time.time), SeatKind.Bench, 0f, 1.0f))
            {
                FacesRen();
                _man.Self.SwordDrawn = true;
                Trembles(dt);
            }
            if (_since < 1.2f && _was == MenderStage.Armed) return; // Ren's own sword is still on its way out
            switch (_mender.Tick(dt, _self.SwordDrawn || !_body.Sheathed, Distance))
            {
                case MenderCall.Sheathed: LetsGo(); talk.Play(MenderWords.Sheathes(), _man.transform, null); break;
                case MenderCall.LeftHim: LetsGo(); break;
            }
        }

        private void LetsGo() { player.KeepsSword = false; _man.Body.Wields = null; }

        /// <summary>He holds the sword as he has learned it, and it does not keep still.</summary>
        private void Trembles(float dt)
        {
            _tremble += dt;
            float t = _tremble, shakes = .6f + .4f * Mathf.Sin(t * .9f);
            SwordPose pose = SwordPoses.Ready;
            pose.Guard += new Vector3(.0045f * Mathf.Sin(t * 41f) + .003f * Mathf.Sin(t * 27f), .006f * Mathf.Sin(t * 47f + 1f) - .03f, 0f) * shakes;
            pose.Rotation *= Quaternion.Euler(1.5f * shakes * Mathf.Sin(t * 44f), 1.1f * shakes * Mathf.Sin(t * 37f + 2f), 0f);
            _man.Body.Wields = pose;
        }

        // ------------------------------------------------ he has seen nobody
        private void Parted(float dt)
        {
            if (_busy) return;
            LooksAtRen(Distance < 9f);
            _man.Self.SwordDrawn = false;
            _man.Body.Wields = null;
            if (_leaves) return;
            bool seated = _man.Body.Seated > 0f;
            if (!seated && (talk.Busy || !_man.Body.Sheathed || _since < 1.5f || Distance < 4.5f && _since < 9f)) { _man.Self.Motor.Move(Vector3.zero); FacesRen(); return; }
            if (!seated && !AtTheTrunk(Walks)) return;
            Keep(Kept.Hand);
            Sits(Posture.Mending(Time.time), SeatKind.Bench, 1f, 1.3f);
        }

        /// <summary>Ren may stand in his way: then he goes round him, on the side that is nearer.</summary>
        private Vector3 PastRen(Vector3 goal)
        {
            Vector3 at = _man.transform.position, way = Vector3.ProjectOnPlane(goal - at, Vector3.up), ren = Vector3.ProjectOnPlane(player.transform.position - at, Vector3.up);
            float far = way.magnitude, ahead = Vector3.Dot(ren, way / Mathf.Max(far, .01f));
            if (ahead < -.1f || ahead > 1.9f || ahead > far + .3f) { _past = 0f; return goal; }
            Vector3 right = Vector3.Cross(Vector3.up, way).normalized;
            float aside = Vector3.Dot(ren, right);
            if (Mathf.Abs(aside) > .75f) { _past = 0f; return goal; }
            if (_past == 0f) _past = aside > 0f ? -1f : 1f; // and stays with it
            return at + right * (aside + _past * 1.0f) * 1.3f + way.normalized * Mathf.Max(ahead, .25f);
        }
        private float _past;

        /// <summary>He walks back to the trunk and turns round before it.</summary>
        private bool AtTheTrunk(float pace)
        {
            Vector3 goal = At(0f, Before), left = Vector3.ProjectOnPlane(goal - _man.transform.position, Vector3.up);
            CharacterMotor motor = _man.Self.Motor;
            if (left.magnitude > .5f && !_toTrunk) { _walker.Go(_man.Self, PastRen(goal), pace, .45f); return false; }
            _toTrunk = true;
            motor.Move(left.magnitude < .03f ? Vector3.zero : Vector3.ClampMagnitude(left * 3f, pace * .7f));
            motor.Face(Way * Vector3.forward);
            if (left.magnitude > .06f || Vector3.Angle(_man.transform.forward, Way * Vector3.forward) > 4f) { if (left.magnitude > .9f) _toTrunk = false; return false; }
            _toTrunk = false;
            return true;
        }

        // ------------------------------------------------ the fight, and how it ends
        private void Fight()
        {
            if (!_mender.Strikes()) return;
            talk.Interrupt();
            LetsGo();
            Keep(Kept.Fold);
            WakesHere();
            _man.Body.LooksAt = null;
            (_man.Body.Bends, _man.Body.OnTheGround, _man.Body.LapLaid) = (null, false, 0f);
            _man.Plays = false;
            _man.Attack(_self);
        }

        private void Beaten()
        {
            if (_mender.Stage == MenderStage.Hurt) return;
            _mender.IsBeaten();
            (_onKnees, _unarmed, _since) = (true, true, 0f);
            LetsGo();
            player.KeepsSword = true; // nothing is decided by waiting
            (_man.Body.LeftGiven, _man.Body.RightGiven) = (0f, 0f);
        }

        private void Kneels(float dt)
        {
            _man.Kneels = true;
            _man.Self.Motor.SetSolid(true);
            if (_since > .35f && Sits(Posture.OnHisKnees(_breath, 0f), SeatKind.Kneeling, 1f, 1.1f)) DropsSandal(_man.transform.position + _man.transform.rotation * new Vector3(.20f, 0f, .52f));
            FacesRen(100f);
            LooksAtRen(_since > 2.4f);
            if (_since < 1.7f) return;
            if (!_told) { _told = true; talk.Murmur(MenderWords.Beaten, MenderWords.Daikichi); }
            switch (_mender.Tick(dt, _self.SwordDrawn || !_body.Sheathed, Distance))
            {
                case MenderCall.Sheathed: player.KeepsSword = false; _busy = true; _gathers = 0f; talk.Play(MenderWords.Spares(), _man.transform, () => _helps = true); break;
                case MenderCall.LeftHim: player.KeepsSword = _onKnees = false; _gathers = 0f; break;
            }
        }
        private bool _told, _helps;
        private float _gathers = 1f;

        /// <summary>Still on his knees he takes the sandal up from the ground and puts it back into the fold.</summary>
        private void Gathers(float dt)
        {
            const float Takes = 2.6f, Has = .46f, Puts = .80f;
            _gathers = Mathf.Min(1f, _gathers + dt / Takes);
            float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, Has - .04f, _gathers)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Has + .02f, Puts - .04f, _gathers)));
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Has + .06f, Puts - .02f, _gathers)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Puts + .02f, 1f, _gathers)));
            Posture pose = Posture.TakesUp(Posture.OnHisKnees(_breath, 0f), _man.transform.InverseTransformPoint(_ground) / Size(_man.Body), down, up);
            Sits(pose, SeatKind.Kneeling, 1f, 1f);
            Keep(_gathers < Has ? Kept.Ground : _gathers < Puts ? Kept.Right : Kept.Fold);
        }

        // ------------------------------------------------ spared
        /// <summary>Ren gives him his hand and pulls him to his feet.</summary>
        private void HelpsHim()
        {
            _busy = _helps = false;
            if (!RoomFor(out Vector3 ahead, out Vector3 stand)) { _onKnees = false; return; }
            _turns = ahead;
            float ren = Size(_body);
            if (!player.Work(_lending, stand, -ahead, () => Posture.Lending(Wrist(player.transform, ren, _lending.Progress)), () => Lending.Reaches(_lending.Progress))) _onKnees = false;
        }

        private Vector3 _turns;

        /// <summary>A place before him where Ren can stand and get to: the trunk may lie between them, then he turns a little.</summary>
        private bool RoomFor(out Vector3 ahead, out Vector3 stand)
        {
            Vector3 he = _man.transform.position, ren = player.transform.position;
            for (int i = 0; i < 9; i++)
            {
                ahead = Quaternion.Euler(0f, (i + 1) / 2 * 28f * (i % 2 == 0 ? 1f : -1f), 0f) * _man.transform.forward;
                stand = TollGate.Earth(he + ahead * 1.02f);
                Vector3 way = stand + Vector3.up * .5f - (ren + Vector3.up * .5f);
                if (Physics.CheckCapsule(stand + Vector3.up * .5f, stand + Vector3.up * 1.4f, .27f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.SphereCast(ren + Vector3.up * .5f, .2f, way.normalized, out _, way.magnitude, Layers.Scenery, QueryTriggerInteraction.Ignore)) return true;
            }
            (ahead, stand) = (_man.transform.forward, he);
            return false;
        }

        private static float Size(SwordAnimator body) => body.GetComponentInChildren<Animator>().transform.lossyScale.y;

        /// <summary>Where the two hands meet; it goes up with him.</summary>
        private Vector3 Hands(float progress) => _man.transform.position + _man.transform.forward * .50f + Vector3.up * Mathf.Lerp(.70f, 1.02f, Lending.Raised(progress));

        private Vector3 Wrist(Transform who, float size, float progress)
        {
            Vector3 at = who.InverseTransformPoint(Hands(progress));
            return (at + new Vector3(.03f, 0f, -.075f)) / size;
        }

        private void Hurt(float dt)
        {
            SwordAnimator body = _man.Body;
            _man.Kneels = body.Seated > .5f;
            LooksAtRen(!_leaves && Distance < 9f);
            if (_gathers < 1f) { Gathers(dt); return; }
            if (_helps) HelpsHim();
            if (_busy || _leaves) return;
            body.Arms = Posture.Wounded;
            if (_lending.Going)
            {
                _man.Self.Motor.Face(_turns);
                float p = _lending.Progress, reaches = Lending.Reaches(p);
                Posture knees = Posture.OnHisKnees(_breath, 0f), arms = Posture.Wounded;
                var hand = new Posture.Limb { At = Wrist(_man.transform, Size(body), p), Bend = new Vector3(.8f, -.5f, -.3f), Turn = Quaternion.identity, Palm = -20f };
                knees.RightHand = Posture.Limb.Lerp(knees.RightHand, hand, reaches);
                arms.RightHand = hand;
                body.Arms = arms;
                (body.LeftGiven, body.RightGiven) = (1f, reaches);
                Sits(knees, SeatKind.Kneeling, 1f - Lending.Raised(p), 0f);
                return;
            }
            body.LeftGiven = Mathf.MoveTowards(body.LeftGiven, 1f, dt * 2f);
            body.RightGiven = 0f;
            Keep(Kept.Fold);
            if (_onKnees) _onKnees = false; // nobody gave him a hand
            if (body.Seat == SeatKind.Kneeling && body.Seated > 0f) { Sits(Posture.OnHisKnees(_breath, 0f), SeatKind.Kneeling, 0f, 1.6f); return; }
            if (body.Seated <= 0f && !AtTheTrunk(Limps)) return;
            Sits(Posture.HurtOnABench(_breath), SeatKind.Bench, 1f, 1.5f);
        }

        // ------------------------------------------------ E
        private void Offers()
        {
            bool free = !_busy && !_leaves && !_talks && (!talk.Busy || _mender.Stage == MenderStage.Kneels) && !player.Labours && !player.Works && !player.PicksUp && !player.Rides && _self.Target == null;
            string what = "";
            if (free)
                switch (_mender.Stage)
                {
                    case MenderStage.Armed: if (_since > 1.2f && Distance < 9f) what = "R  Put the sword away"; break;
                    case MenderStage.Kneels: if (_since > 1.7f && Distance < Near + 1.5f) what = "R  Put the sword away"; break;
                    case MenderStage.Parted:
                    case MenderStage.Hurt: if (Distance < Near + (_man.Body.Seated > 0f ? .3f : 0f) && _since > 1f) what = "E  Talk to Daikichi"; break;
                    case MenderStage.Dead: if (!_mender.SandalTaken && _kept == Kept.Ground && _moved >= 1f && !_thirst.InHim && Flat(player.transform.position - _ground) < 1.7f) what = "E  Take the sandal"; break;
                }
            Offer(what);
        }

        private void Offer(string what) => talk.OfferAside(this, what);

        private void Take()
        {
            if (_man == null || !talk.IsAsideOf(this)) return;
            if (_mender.MayBeSentHome) { talk.OfferAside(this, ""); _busy = true; talk.Play(MenderWords.SendsHome(), _man.transform, () => { _busy = false; _leaves = true; StartCoroutine(Leaving()); }); }
            else if (_mender.Stage == MenderStage.Dead)
                player.PickUp(_ground, () => { _sandal.gameObject.SetActive(false); _mender.TakesSandal(); Remember(); }, () => hud.Found(Find.Sandal));
        }

        /// <summary>The last thrust, only when he means it.</summary>
        private void Finishes()
        {
            bool may = _mender.MayBeKilled && !_busy && !_leaves && _gathers >= 1f && (_mender.Stage == MenderStage.Kneels ? _since > 1.7f : _man.Body.Seated >= 1f) && _self.BladeReady && _self.Target == null && !player.Labours && !player.Works && !player.PicksUp && Distance < Near;
            hud.Hold(this, may ? "Hold left button  Execute him" : "");
            float was = _resolve.Part;
            bool now = _resolve.Tick(Time.deltaTime, player.HoldsGrip, may);
            if (was > 0f || _resolve.Part > 0f) hud.Skips = _resolve.Part;
            if (!now) return;
            _man.Kneels = true;
            Offer("");
            player.Begin(new Finisher(player, _body, _man, _thirst, cameraRig, hud), true);
        }

        private void Dies()
        {
            _since = 0f;
            _deadPose = _man.Body.Seat == SeatKind.Kneeling && _man.Body.Seated > 0f;
            _mender.Dies();
            _man.Body.LooksAt = null;
            if (_man.Body.Seated > 0f) talk.Murmur(MenderWords.LastWords, MenderWords.Daikichi);
            else _sinks = true; // he fell where he stood
            if (player.KeepsSword && !_thirst.Drinks) player.KeepsSword = false;
        }
        private bool _deadPose;

        private void LiesThere(float dt)
        {
            if (!_sinks)
            {
                float dead = Mathf.Clamp01(_since / 1.6f);
                Posture pose = _deadPose ? Posture.OnHisKnees(0f, dead) : Posture.HurtOnABench(0f);
                if (!_deadPose) { pose.HeadPitch += 26f * dead; pose.ChestPitch += 9f * dead; }
                Sits(pose, _deadPose ? SeatKind.Kneeling : SeatKind.Bench, 1f, .1f);
                if (_since < 1.2f || _thirst.InHim) return;
                _sinks = true;
                Transform he = _man.transform;
                if (_deadPose) _man.Sinks(pose, he.position, -he.right); // over on his side, and the sandal stays in front of him
                else _man.Sinks(pose, TollGate.Earth(he.position + he.forward * .45f), he.right); // beside the trunk, not through it
                return;
            }
            if (!_mender.SandalTaken) DropsSandal(_man.transform.position + _man.transform.rotation * new Vector3(.45f, 0f, .35f));
        }

        // ------------------------------------------------ he goes home
        private IEnumerator Leaving()
        {
            SwordAnimator body = _man.Body;
            bool hurt = _mender.Stage == MenderStage.Hurt;
            _man.Kneels = false;
            LooksAtRen(false);
            while (body.Seated > 0f) { if (!GameTime.Paused) Sits(hurt ? Posture.HurtOnABench(_breath) : Posture.Mending(Time.time), SeatKind.Bench, 0f, 1.3f); Keep(Kept.Fold); yield return null; }
            _man.Self.Motor.Move(Vector3.zero);
            Keep(Kept.Fold);
            if (!_unarmed) yield return LaysDownSword();
            for (float t = 0f; t < .7f; t += Time.deltaTime) { FacesRen(); yield return null; }
            LooksAtRen(true);
            bool said = false;
            talk.Play(MenderWords.Leaves(), _man.transform, () => said = true);
            while (!said) { FacesRen(); _man.Self.Motor.Move(Vector3.zero); yield return null; }
            LooksAtRen(false);
            _mender.GoesHome();
            _walksHome = true;
        }

        /// <summary>He takes it from his side with its scabbard, bends down and leaves it there.</summary>
        private IEnumerator LaysDownSword()
        {
            SwordAnimator body = _man.Body;
            while (!body.Sheathed) yield return null;
            _laid = body.Likeness().transform;
            _laid.SetParent(_all, true);
            body.Hidden = true;
            _unarmed = true;
            Vector3 hip = _laid.position, ground = TollGate.Earth(_man.transform.position + _man.transform.rotation * new Vector3(-.10f, 0f, .50f)) + Vector3.up * .035f, held = hip;
            Quaternion way = _laid.rotation, across = _man.transform.rotation * Quaternion.Euler(0f, 78f, 90f), turned = way;
            const float Takes = 3.0f, Lowest = .48f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Takes)
            {
                float down = t < Lowest ? t / Lowest : 1f - Mathf.InverseLerp(Lowest + .06f, 1f, t);
                body.Bends = Posture.PickingUp(down * Picking.Down);
                body.Seated = Mathf.SmoothStep(0f, 1f, down);
                (body.OnTheGround, body.LapLaid) = (false, 0f);
                yield return null; // from here on it is the frame after
                Vector3 fist = body.RightFist;
                float hold = Mathf.SmoothStep(0f, 1f, t / (Lowest * .45f)), left = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Lowest * .82f, Lowest + .03f, t));
                (held, turned) = (Vector3.Lerp(hip, fist, hold), Quaternion.Slerp(way, across, Mathf.SmoothStep(0f, 1f, t / (Lowest * .8f))));
                _laid.SetPositionAndRotation(Vector3.Lerp(held, ground, left), turned);
            }
            _laid.SetPositionAndRotation(ground, across);
            (body.Bends, body.Seated) = (null, 0f);
        }

        /// <summary>South along the road, until nobody sees him any more.</summary>
        private void GoesHome(float dt)
        {
            Vector3 at = _man.transform.position;
            _man.Body.Arms = Posture.Wounded;
            bool hurt = _fighter.IsBeaten;
            if (hurt) _man.Body.LeftGiven = 1f;
            CedarRoad.Distance(at.x, at.z, out float along);
            (float x, float z) = CedarRoad.At(along - 7f);
            _walker.Go(_man.Self, PastRen(TollGate.Earth(new Vector3(x, 0f, z))), hurt ? Limps : Walks, .5f);
            if (_since < 6f || Distance < 14f || !StoryDirector.Unseen(at + Vector3.up * 1.5f)) return;
            _man.gameObject.SetActive(false);
            _sandal.gameObject.SetActive(false);
            IsGone = true;
            Offer("");
        }

        /// <summary>Ren was beaten and wakes up on the road: he sits there and mends, but now he knows who comes.</summary>
        private void BrokenOff()
        {
            if (_man == null) return;
            _mender.BrokenOff();
            Peace(false);
            if (_mender.Stage != MenderStage.Mends) return;
            player.KeepsSword = _talks = _busy = _helps = _told = false;
            _gathers = 1f;
            _man.Again();
            _man.Plays = true;
            _man.Body.Wields = null;
            Keep(Kept.Hand, true);
            SitsAtOnce();
        }
    }
}
