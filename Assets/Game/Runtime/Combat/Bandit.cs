using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// One of the band by the road. He decides alone when to strike, sees where his comrades stand (<see cref="Crowd"/>), and comes from where nobody looks.
    /// Beaten he lets go of the sword, goes down and lies there bleeding; whoever wants him at the cart has to drag him (<see cref="Drag"/>). The leader has the bow first; when, says <see cref="Band"/>.
    /// </summary>
    [RequireComponent(typeof(Combatant))]
    public sealed class Bandit : MonoBehaviour
    {
        private const float FallsDown = 1.5f, Stunned = .45f, TooNear = 1.9f, KeepsAway = 7.5f, BelowHim = 3.6f, Watches = 6.5f, FarOff = 6f;

        private enum Doing { Waits, Plays, Fights, Hurt, Falls, Lies, Hauled, Sits }

        private Combatant _self, _foe;
        private SwordAnimator _body;
        private CharacterSounds _sounds;
        private DuelBrain _brain;
        private readonly Walker _walker = new Walker();
        private Doing _doing;
        private Vector3 _home, _seat, _lies, _way;
        private Quaternion _homeWay, _seatWay;
        private float _time, _fall, _raised, _leans, _bound, _dead, _arms, _round, _looks, _jerk;
        private Bleeding _bleeding;
        private Transform _hipsBone;
        private Bow _bow;
        private Band _band;
        private Vector3? _foot;
        private Vector3 _top;
        private float _sat;
        private Posture _seatPose;

        public Combatant Self => _self;
        public Bow Bow => _bow;
        public bool Leads => _bow != null;
        /// <summary>He lies where he was struck down.</summary>
        public bool Lies => _doing == Doing.Lies;
        /// <summary>He sits against the cart.</summary>
        public bool Sits => _doing == Doing.Sits || Kneels;
        /// <summary>Beaten he does not fall: the story leads him, on his knees (<see cref="SandalMeeting"/>).</summary>
        public bool Yields { get; set; }
        /// <summary>He is on his knees or sits, where he is; whoever kills him does it from the front.</summary>
        public bool Kneels { get; set; }
        /// <summary>Where the middle of him is.</summary>
        public Vector3 Place => _hipsBone.position;
        public bool Tied { get; private set; }
        public bool Searched { get; set; }
        /// <summary>How far his arms are behind him, 0..1.</summary>
        public float Bound { get => _bound; set => _bound = value; }
        public Vector3 SeatAt => Kneels ? transform.position : _seat;
        public Quaternion SeatWay => Kneels ? transform.rotation : _seatWay;
        public SwordAnimator Body => _body;

        private void Awake()
        {
            _self = GetComponent<Combatant>();
            _body = GetComponent<SwordAnimator>();
            _sounds = GetComponent<CharacterSounds>();
            _bleeding = GetComponent<Bleeding>();
            _hipsBone = GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            _brain = new DuelBrain(_self.Definition.ToDuelStyle(), GetInstanceID() ^ System.Environment.TickCount);
            _self.Fighter.WasBeaten += Beaten;
            _self.Fighter.Died += Dies;
            _self.Fighter.StateChanged += state => { if (state == CombatState.Windup && _foe != null && Behind) _sounds.Stamp(); if (state == CombatState.Stagger && Leads) _band.LeaderPressed(); };
            _self.Fighter.StrikeReceived += (outcome, contact) => { if (Leads && outcome != StrikeOutcome.Ignored) _band.LeaderPressed(); };
        }

        /// <param name="seat">Where he sits once he is beaten, looking along <paramref name="way"/>.</param>
        /// <param name="bow">Only the leader has one.</param>
        public void Join(Band band, Vector3 seat, Quaternion way, Bow bow)
        {
            (_band, _seat, _seatWay, _bow) = (band, seat, way, bow);
            (_home, _homeWay) = (transform.position, transform.rotation);
            if (bow != null) bow.GiveTo(_body, true);
        }

        public void Attack(Combatant foe)
        {
            if (_doing > Doing.Plays) return;
            (_foe, _doing) = (foe, Doing.Fights);
            _self.Target = foe;
        }

        /// <summary>His opponent lies on the ground.</summary>
        public void StandDown()
        {
            if (_doing == Doing.Fights) _doing = Doing.Waits;
            (_foe, _self.Target, _self.AtRange) = (null, null, false);
            _self.SwordDrawn = false;
            _self.Fighter.LowerGuard();
            _self.Motor.Move(Vector3.zero);
            if (_bow != null) _bow.Mark = null;
        }

        /// <summary>He stands up on something: its middle, and the foot of the steps that lead straight down from it. He does not leave it as long as he shoots.</summary>
        public void Perches(Vector3 top, Vector3 foot) => (_top, _foot) = (top, foot);
        private bool IsUp => _foot.HasValue && transform.position.y > _foot.Value.y + .12f && _doing <= Doing.Fights;

        public void Tie() => Tied = true;

        /// <summary>The story leads him; false leaves him standing where he is.</summary>
        public bool Plays
        {
            get => _doing == Doing.Plays;
            set { if (_doing <= Doing.Plays) _doing = value ? Doing.Plays : Doing.Waits; }
        }

        /// <summary>While the story leads him: he lies, creeps or gets up there, as far as <paramref name="given"/> says; at 0 he is on his feet again.</summary>
        public void Lays(in Posture pose, float given, Vector3 at, Quaternion way)
        {
            if (given > 0f)
            {
                _self.Motor.SetSolid(false);
                transform.SetPositionAndRotation(at, way);
                (_body.Bends, _body.Seated) = (pose, given);
                return;
            }
            (_body.Bends, _body.Seated) = (null, 0f);
            _self.Motor.SetSolid(true);
            _self.Motor.Teleport(at + Vector3.up * .02f, way);
        }

        /// <summary>So he was left on another day.</summary>
        public void WasLeft(Fate fate, bool searched, Vector3 at, Vector3 way)
        {
            if (fate == Fate.Stands) return;
            _self.Fighter.EndsAs(false); // his weapon falls
            _self.Fighter.EndsAs(fate == Fate.Dead);
            (_doing, _fall, _lies, _way, _arms, _dead, Searched, _body.OnTheGround) = (Doing.Lies, 1f, at, way, 1f, fate == Fate.Dead ? 1f : 0f, searched, true);
            _self.Motor.SetSolid(false);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            if (fate != Fate.Tied) { _bleeding.Begin(at - way * .15f); return; }
            (_doing, _leans, _bound, Tied) = (Doing.Sits, 1f, 1f, true);
        }

        /// <summary>As if nothing had happened.</summary>
        public void Again()
        {
            (_doing, _time, _fall, _raised, _leans, _bound, _dead, _arms) = (Doing.Waits, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
            (_sat, Kneels) = (0f, false);
            _bleeding.Clean();
            (Tied, Searched, _self.Spared, _self.AtRange) = (false, false, false, false);
            (_foe, _self.Target) = (null, null);
            _self.SwordDrawn = false;
            _self.Fighter.Revive();
            _body.Recover();
            _self.Motor.SetSolid(true);
            _self.Motor.Teleport(_home, _homeWay);
            if (_bow != null) _bow.GiveTo(_body, true);
        }

        /// <summary>Which way he looked when he was put there.</summary>
        public Quaternion HomeWay => _homeWay;
        public void GoesHome() => _self.Motor.Teleport(_home + Vector3.up * .02f, _homeWay);
        /// <summary>Another place where he will sit once he is beaten.</summary>
        public void SitsAt(Vector3 seat, Quaternion way) => (_seat, _seatWay) = (seat, way);

        private bool Behind => Vector3.Angle(_foe.transform.forward, Vector3.ProjectOnPlane(transform.position - _foe.transform.position, Vector3.up)) > 65f;

        private void Beaten()
        {
            (_doing, _time, _sat, _seatPose) = (Doing.Hurt, 0f, _body.Bends.HasValue ? 0f : _body.Seated, Posture.Of(_body.Seat));
            _self.Spared = true;
            Drops();
            if (Yields) { _doing = Doing.Plays; return; }
            if (Leads) _band.LeaderOut(); else _band.ManOut();
        }

        private void Dies()
        {
            if (Yields && _doing == Doing.Plays) { (_self.Target, _jerk) = (null, 1f); return; }
            if (_doing <= Doing.Fights)
            {
                Drops();
                (_doing, _time) = (Doing.Hurt, 0f);
                if (Leads) _band.LeaderOut(); else _band.ManOut();
            }
            else (_self.Target, _jerk) = (null, 1f);
        }

        /// <summary>The blade is out of him: he sinks from his knees, or from where he sat, to the ground.</summary>
        /// <param name="lies">Where the middle of him comes to lie, and which way his feet are.</param>
        public void Sinks(in Posture from, Vector3 lies, Vector3 way)
        {
            (_doing, _time, _sat, _seatPose, _fall, _lies, _way, Kneels) = (Doing.Falls, 0f, 1f, from, .02f, lies, way, false);
            _self.Motor.SetSolid(false);
            _body.OnTheGround = true;
        }

        private void Drops()
        {
            (_foe, _self.Target, _self.AtRange) = (null, null, false);
            if (_self.Fighter.IsBeaten) _body.Disarm();
            _self.SwordDrawn = false;
            if (_bow != null) _bow.Fall();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_doing > Doing.Fights) { GoesDown(dt); return; }
            if (_doing == Doing.Plays) return;
            if (_doing == Doing.Waits || _foe == null) { _self.Motor.Move(Vector3.zero); return; }
            if (Leads && _band.Leader < LeaderOrder.Fights) { Leading(dt); return; }
            Fight(dt);
        }

        // ------------------------------------------------ with the sword
        private DuelSight Look()
        {
            Vector3 at = transform.position, foe = _foe.transform.position;
            var crowd = new Crowd(at.x, at.z, foe.x, foe.z, _foe.transform.eulerAngles.y);
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != _self && all[i].Definition.faction == _self.Definition.faction && !all[i].Fighter.IsOut) crowd.Comrade(all[i].transform.position.x, all[i].transform.position.z);
            DuelSight sight = crowd.See(_round != 0f);
            _round = sight.WayRound;
            return sight;
        }

        private void Fight(float dt)
        {
            if (GetsUp(dt)) return;
            _self.SwordDrawn = true;
            _self.AtRange = false;
            if (IsUp && _foe.transform.position.y < transform.position.y - .55f) { GoesDownTheSteps(); return; }
            Fighter fighter = _self.Fighter;
            DuelSight sight = Look();
            DuelIntent intent = _brain.Tick(dt, fighter, _foe.Fighter, sight);
            if (!_self.BladeReady) intent.Guard = intent.Strike = null;
            if (intent.Guard.HasValue) fighter.RaiseGuard(intent.Guard.Value); else fighter.LowerGuard();
            if (intent.Strike.HasValue) fighter.TryStrike(intent.Strike.Value);
            if (sight.Distance > FarOff) { _walker.Go(_self, _foe.transform.position, _self.Definition.runSpeed * .75f); return; }

            Vector3 ahead = Vector3.ProjectOnPlane(_foe.transform.position - transform.position, Vector3.up).normalized;
            bool rooted = !fighter.CanAct && fighter.State != CombatState.Windup;
            Vector3 move = ahead * intent.Advance + Vector3.Cross(Vector3.up, ahead) * (intent.Sidestep * .8f);
            _self.Motor.Move(rooted ? Vector3.zero : Vector3.ClampMagnitude(move, 1f) * _self.Definition.duelSpeed);
            _self.Motor.Face(ahead);
        }

        /// <summary>He sat, and has to get on his feet first.</summary>
        private bool GetsUp(float dt)
        {
            if (_body.Seated <= 0f || _body.Bends.HasValue) return false;
            _body.Seated = Mathf.MoveTowards(_body.Seated, 0f, dt / .75f);
            _self.SwordDrawn = false;
            _self.Motor.Move(Vector3.zero);
            return true;
        }

        private void GoesDownTheSteps()
        {
            _self.Fighter.LowerGuard();
            Vector3 way = Vector3.ProjectOnPlane(_foot.Value - _top, Vector3.up).normalized, from = Vector3.ProjectOnPlane(transform.position - _top, Vector3.up), aside = from - way * Vector3.Dot(from, way);
            bool onTop = transform.position.y > _top.y - .1f && aside.magnitude > .16f;
            Vector3 to = onTop ? -aside : Vector3.ProjectOnPlane(_foot.Value + way * .3f - transform.position, Vector3.up);
            _self.Motor.Move(to.normalized * 1.7f);
            _self.Motor.Face(way);
        }

        // ------------------------------------------------ with the bow
        private void Leading(float dt)
        {
            if (GetsUp(dt)) return;
            _self.SwordDrawn = false;
            Vector3 to = Vector3.ProjectOnPlane(_foe.transform.position - transform.position, Vector3.up);
            float distance = to.magnitude;
            if (distance < (IsUp ? BelowHim : TooNear)) _band.LeaderPressed();
            bool shoots = _band.Leader == LeaderOrder.Shoots;
            _self.AtRange = shoots;
            _bow.Mark = shoots ? _foe : null;
            if (_band.Leader == LeaderOrder.PutsBowAway)
            {
                _bow.Sling();
                if (_bow.Slung) _band.BowIsAway();
            }
            if (shoots && (_looks -= dt) <= 0f)
            {
                _looks = .12f;
                Vector3 eye = transform.position + Vector3.up * 1.45f, chest = _foe.transform.position + Vector3.up * 1.2f;
                _bow.WayIsFree = !Look().Blocked && !Physics.Linecast(eye, chest, Layers.Scenery, QueryTriggerInteraction.Ignore);
            }
            // He gives ground while he has not begun to draw; who draws a bow stands.
            bool gives = shoots && distance < KeepsAway && _bow.Cycle.Drawn <= 0f || _band.Leader == LeaderOrder.PutsBowAway && distance < 5f || _band.Leader == LeaderOrder.Watches && distance < Watches;
            _self.Motor.Move(gives && !IsUp ? -to.normalized * 1.5f : Vector3.zero);
            _self.Motor.Face(shoots ? Quaternion.Euler(0f, Bow.Aside, 0f) * to : to);
        }

        // ------------------------------------------------ out of the fight
        private void GoesDown(float dt)
        {
            _time += dt;
            bool dead = _self.Fighter.IsDead;
            if (dead && _fall <= 0f) // he falls where he stands
            {
                _body.LeftGiven = _body.RightGiven = 0f;
                if (_time > 1.2f) _bleeding.Begin(Place);
                return;
            }
            if (dead) _dead = Mathf.MoveTowards(_dead, 1f, dt / .7f);
            _arms = Mathf.MoveTowards(_arms, 1f, dt * 3f);
            _body.Arms = Posture.Wounded;
            _body.LeftGiven = _body.RightGiven = Mathf.SmoothStep(0f, 1f, _arms);
            if (_doing == Doing.Hurt)
            {
                _self.Motor.Move(Vector3.zero);
                if (_time < Stunned) return;
                (_doing, _time, _lies, _way) = (Doing.Falls, 0f, transform.position, transform.forward);
                _self.Motor.SetSolid(false);
                _body.OnTheGround = true;
            }
            if (_doing == Doing.Falls)
            {
                _fall = Mathf.Min(1f, _fall + dt / FallsDown);
                if (_fall >= 1f) { _doing = Doing.Lies; _bleeding.Begin(_lies - _way * .15f); }
            }
            if (_doing == Doing.Sits) transform.SetPositionAndRotation(_seat, _seatWay);
            else
            {
                Quaternion lies = OnTheSlope(_lies, _way, out Vector3 place);
                float t = _fall >= 1f ? 1f : 1f - Mathf.Exp(-6f * dt);
                transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(transform.position, place, t), _seat, _leans), Quaternion.Slerp(Quaternion.Slerp(transform.rotation, lies, t), _seatWay, _leans));
            }
            float now = Time.time * 2.3f + _seat.x, breath = Mathf.Sin(now) * (1f - _dead), writhes = Mathf.Sin(now * .31f) * Mathf.Sin(now * .47f) * (1f - _dead);
            // The blade goes in: the whole body starts once.
            _jerk = Mathf.MoveTowards(_jerk, 0f, dt * 1.6f);
            float starts = Mathf.Sin(_jerk * _jerk * Mathf.PI);
            breath += 2.5f * starts;
            writhes += 1.3f * starts;
            Posture pose = Posture.StruckDown(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, 1f, _fall)), _dead * _dead * (3f - 2f * _dead), breath, writhes);
            if (_raised > 0f) pose = Posture.Lerp(pose, Posture.Dragged(Mathf.Sin(now * 1.7f)), _raised);
            if (_sat > 0f) // he was struck where he sat, and sinks back from there
            {
                float down = Mathf.SmoothStep(0f, 1f, _fall * 1.6f);
                pose = Posture.Lerp(_seatPose, pose, down);
                if (_fall >= 1f) _sat = 0f;
            }
            if (_leans > 0f) pose = Posture.SetAgainst(pose, Posture.Against(Mathf.SmoothStep(0f, 1f, _bound), _dead * _dead * (3f - 2f * _dead), breath), _leans);
            _body.Bends = pose;
            _body.LapLaid = _leans;
            _body.Seated = _sat > 0f ? 1f : Mathf.Min(1f, _fall * 2.1f);
        }

        /// <summary>Lying he is as steep as the ground; what stands on it does not count.</summary>
        private static Quaternion OnTheSlope(Vector3 at, Vector3 way, out Vector3 place)
        {
            place = at;
            if (SwordBlood.Ground(at + Vector3.up * .6f, out RaycastHit middle)) place.y = middle.point.y;
            float feet = Height(place + way * .6f, place.y), head = Height(place - way * .6f, place.y);
            return Quaternion.LookRotation(new Vector3(way.x * 1.2f, feet - head, way.z * 1.2f));
        }

        private static float Height(Vector3 at, float otherwise) => SwordBlood.Ground(at + Vector3.up * .5f, out RaycastHit hit) && Mathf.Abs(hit.point.y - otherwise) < .25f ? hit.point.y : otherwise;

        /// <summary>Somebody has him under the arms.</summary>
        /// <param name="hips">Where his hips are on the ground.</param>
        /// <param name="feet">Which way his feet are.</param>
        /// <param name="raised">How far his back is off the ground, 0..1.</param>
        public void Haul(Vector3 hips, Vector3 feet, float raised)
        {
            (_doing, _lies, _way, _raised) = (Doing.Hauled, hips, feet, raised);
            _bleeding.Trail(hips);
        }

        /// <summary>He is let go again, and lies where he is.</summary>
        public void LaidDown() { if (_doing == Doing.Hauled) (_doing, _raised) = (Doing.Lies, 0f); }

        /// <summary>He is heaved against the wheel; at 1 he sits there.</summary>
        public void SetAgainst(Vector3 hips, float leans)
        {
            (_lies, _leans) = (hips, leans);
            if (leans >= 1f) _doing = Doing.Sits;
        }
    }
}
