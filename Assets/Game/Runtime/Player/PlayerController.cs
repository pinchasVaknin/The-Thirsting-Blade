using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Turns intent into action: free travel when alone, footwork and blade lines when someone draws on you.</summary>
    [RequireComponent(typeof(Combatant))]
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerController : MonoBehaviour
    {
        private const float DuelRange = 14f, ArrowRange = 26f;
        private const float DodgeSpeed = 7.5f, KickStep = 4.4f;
        private const float SheatheDelay = 5f;

        [SerializeField] private CameraRig cameraRig;

        private Combatant _self;
        private IPlayerIntentSource _input = new DeviceInput();
        private float _sinceDuel;
        private SwordAnimator _body;
        private Seat _seat;
        private readonly Sitting _sitting = new Sitting();

        /// <summary>The hand that carries the sword; the mouse moves it.</summary>
        public SwordHand Hand { get; } = new SwordHand();

        /// <summary>The player speaks to whoever is near.</summary>
        public event System.Action WantsToTalk;

        public void AskToTalk() => WantsToTalk?.Invoke();

        /// <summary>On the way to a seat, on it, or getting up.</summary>
        public bool Sits => _sitting.Going;
        public bool Seated => _sitting.Seated;

        public void SitDown(Seat seat)
        {
            if (_sitting.Going || IsAttacked || _self.Target != null || !_self.Fighter.CanAct) return;
            _seat = seat;
            _self.SwordDrawn = false;
            _sitting.Sit();
        }

        public void GetUp() => _sitting.Rise();

        /// <summary>False while the sword is wrapped up: it stays where it is, whatever the hand does.</summary>
        public bool MayDraw { get; set; } = true;
        /// <summary>The sword stays in the hand although nobody is there to fight.</summary>
        public bool KeepsSword { get; set; }
        /// <summary>The story holds him where he is.</summary>
        public bool StandsStill { get; set; }
        /// <summary>He is in conversation with somebody: he turns to them and stays until it is over.</summary>
        public Transform Partner { get; set; }
        /// <summary>He sits on the horse, or is on the way up or down: <see cref="Ride"/>.</summary>
        public bool Rides { get; set; }
        /// <summary>What was asked of him in this frame.</summary>
        public PlayerIntent Intent { get; private set; }
        /// <summary>The key to talk is kept down.</summary>
        public bool HoldsTalk { get; private set; }
        /// <summary>The button of the sword hand is kept down.</summary>
        public bool HoldsGrip => Intent.Grip;
        /// <summary>The seat he sits on, or null.</summary>
        public Seat SeatTaken => _sitting.Seated ? _seat : null;

        /// <summary>He bends down for something and puts it away.</summary>
        public bool PicksUp => _picking.Going;
        private readonly Picking _picking = new Picking();
        private Vector3 _lies;
        private System.Action _taken, _putAway;

        /// <param name="taken">Called when the hand has it.</param>
        /// <param name="putAway">Called when it is out of sight.</param>
        /// <returns>False when he cannot now.</returns>
        public bool PickUp(Vector3 lies, System.Action taken, System.Action putAway)
        {
            if (_picking.Going || _sitting.Going || IsAttacked || _self.Target != null || !_self.Fighter.CanAct) return false;
            (_lies, _taken, _putAway) = (lies, taken, putAway);
            _self.SwordDrawn = false;
            _picking.Begin();
            return true;
        }

        /// <summary>Something longer that he does by himself, on his own feet, until it says that it is over: he drags somebody.</summary>
        public interface ILabour
        {
            /// <summary>One frame of it. False once it is over.</summary>
            bool Goes(float dt);
        }

        /// <summary>A labour that he may leave again when he has changed his mind: the right button.</summary>
        public interface IRegrets { void Regret(); }

        /// <summary>He is thrown into it: nobody asks whether he can now.</summary>
        public void Falls(ILabour labour) => _labour = labour;

        /// <summary>Somebody keeps him here: he does not get on a horse in the middle of it.</summary>
        public bool IsKept { get; set; }

        public bool Labours => _labour != null;
        /// <summary>He is getting over something; null otherwise.</summary>
        public Vault Vaults => _labour as Vault;
        /// <summary>He goes stooped and quietly.</summary>
        public bool Stoops { get; private set; }
        private const float StoopSpeed = 1.2f;

        /// <summary>Something before him that he can get over, when nobody fights him.</summary>
        public bool MayVault(out Ledge ledge)
        {
            ledge = default;
            return !Labours && !Works && !_picking.Going && !_sitting.Going && !Rides && _self.Target == null && _self.Fighter.CanAct && Partner == null && !StandsStill && Ledge.Find(transform.position, transform.forward, out ledge);
        }
        private ILabour _labour;
        /// <summary>He is asked to go somewhere else while he labours.</summary>
        public bool WantsAway { get; private set; }
        /// <summary>Asked before a cut when nobody is there to fight, one after the other. True: something else has come of it.</summary>
        public System.Collections.Generic.List<System.Func<bool>> InsteadOfACut { get; } = new System.Collections.Generic.List<System.Func<bool>>();

        /// <summary>Ren with his bow; null before the world is there.</summary>
        public RenArcher Archer { get; set; }
        private bool HasBow => Archer != null && Archer.Out;
        /// <summary>Somebody fights him, also while he has the bow in his hand and no opponent for his sword.</summary>
        public bool IsAttacked { get; private set; }

        /// <summary>What he carries with him.</summary>
        public Pack Pack { get; } = new Pack();

        /// <param name="armed">He does it with the sword.</param>
        public bool Begin(ILabour labour, bool armed = false)
        {
            if (Labours || Works || _picking.Going || _sitting.Going || IsAttacked || _self.Target != null || !_self.Fighter.CanAct) return false;
            if (!armed) _self.SwordDrawn = false;
            _labour = labour;
            return true;
        }

        /// <summary>He does something with his hands at a place: opens a lock, bars a gate.</summary>
        public bool Works => _work != null && _work.Going;
        private Handwork _work;
        private Vector3 _stand, _toward;
        private System.Func<Posture> _pose;
        private System.Func<float> _given;

        /// <param name="stand">Where he stands while he does it.</param>
        /// <param name="toward">Where he looks.</param>
        /// <param name="pose">Asked every frame: how he holds himself.</param>
        /// <param name="given">Asked every frame: how much of standing at ease is gone.</param>
        public bool Work(Handwork work, Vector3 stand, Vector3 toward, System.Func<Posture> pose, System.Func<float> given)
        {
            if (Works || _picking.Going || _sitting.Going || IsAttacked || _self.Target != null || !_self.Fighter.CanAct) return false;
            (_work, _stand, _toward, _pose, _given) = (work, stand, Vector3.ProjectOnPlane(toward, Vector3.up), pose, given);
            _self.SwordDrawn = false;
            _work.Begin();
            return true;
        }

        /// <summary>Something is in the way (a body, a post) and he comes no nearer: near enough will do.</summary>
        private bool Blocked(float off, float enough)
        {
            if (Time.time - _triedAt > .3f) (_nearest, _since) = (float.MaxValue, 0f);
            _triedAt = Time.time;
            if (off < _nearest - .02f) (_nearest, _since) = (off, 0f);
            else _since += Time.deltaTime;
            return _since > .7f && off < enough;
        }
        private float _nearest, _since, _triedAt = -1f;

        private void DoWork()
        {
            Vector3 to = _stand - transform.position;
            to.y = 0f;
            bool begun = _work.Progress > 0f, there = to.magnitude < .035f || !begun && Blocked(to.magnitude, .5f);
            _self.Motor.Move(begun || there ? Vector3.zero : Vector3.ClampMagnitude(to * 4f, 1.3f));
            _self.Motor.Face(!begun && to.magnitude > .5f ? to : _toward);
            if (begun || _body.Sheathed) _work.Tick(Time.deltaTime, there && Vector3.Angle(transform.forward, _toward) < 3f && _body.Sheathed && _self.Motor.Velocity.magnitude < .1f);
            _body.Bends = _work.Going ? _pose() : (Posture?)null;
            _body.Seated = _work.Going ? _given() : 0f;
        }

        public void UseInput(IPlayerIntentSource source) => _input = source;

        private void Awake()
        {
            _self = GetComponent<Combatant>();
            _body = GetComponent<SwordAnimator>();
            _picking.Taken += () => _taken?.Invoke();
            _picking.PutAway += () => _putAway?.Invoke();
        }

        private void Update()
        {
            PlayerIntent intent = _input.Read();
            (Intent, HoldsTalk) = (intent, intent.HoldsTalk);
            Fighter fighter = _self.Fighter;
            if (fighter.IsDead) { _sitting.Rise(true); Sit(); }
            if (!Works && _work != null) { _work = null; _body.Bends = null; _body.Seated = 0f; } // left out from outside
            if (GameTime.Paused || fighter.IsDead || StandsStill && !_sitting.Going && !Works) { _self.Motor.Move(Vector3.zero); return; }

            if (cameraRig.InSnapshot)
            {
                _self.Motor.Move(Vector3.zero);
                if (intent.Skip) cameraRig.EndSnapshot();
                return;
            }

            if (intent.Stoop && _self.Target == null) Stoops = !Stoops;
            if (_self.Target != null || Labours || Works || Rides || _sitting.Going || Partner != null || intent.Run && intent.Move.sqrMagnitude > .1f) Stoops = false;
            _body.Stoops = Stoops;
            if (Labours)
            {
                if (intent.Feint) (_labour as IRegrets)?.Regret();
                WantsAway = intent.Move.sqrMagnitude > .1f || intent.Dodge;
                if (_labour.Goes(Time.deltaTime)) return;
                _labour = null;
                (_body.Bends, _body.Seated) = (null, 0f);
                _self.Motor.Move(Vector3.zero);
            }
            if (intent.Feint && Works && _work.MayRegret) _work.Leave();
            if (Works) { DoWork(); return; }
            ChooseTarget();
            bool converses = Partner != null && _self.Target == null;
            if (_self.Target == null && !converses) cameraRig.Turn(intent.Look);
            if (_picking.Going)
            {
                if (_self.Target != null || !fighter.CanAct || intent.Feint && _picking.MayRegret) _picking.Leave();
                BendDown();
                if (_picking.Going) return;
            }
            if (intent.Talk) AskToTalk();
            if (_sitting.Going)
            {
                bool danger = _self.Target != null || !fighter.CanAct;
                if (!StandsStill && !converses && (danger || intent.Move.sqrMagnitude > .1f && (_sitting.Down <= 0f || _sitting.Seated) || intent.Dodge || intent.Kick || intent.ToggleSword || intent.Grip || intent.Thrust)) _sitting.Rise(danger);
                Sit();
                if (_sitting.Going) return;
            }
            if (converses)
            {
                if (!KeepsSword) _self.SwordDrawn = false; // he speaks with the sword in his hand
                fighter.LowerGuard();
                _self.Motor.Move(Vector3.zero);
                if (Partner != null) _self.Motor.Face(Vector3.ProjectOnPlane(Partner.position - transform.position, Vector3.up)); // it may have ended with this key
                return;
            }
            if (intent.Dodge && MayVault(out Ledge ledge) && Begin(new Vault(this, cameraRig, ledge))) { _labour.Goes(Time.deltaTime); return; }
            if (HasBow) { _self.SwordDrawn = false; _sinceDuel = 0f; fighter.LowerGuard(); fighter.DropLoad(); }
            else HandleSword(intent, fighter);
            HandleMovement(intent, fighter);
        }

        /// <summary>One step nearer or back until the hand can reach it, turned to it, and down. First the sword goes home, however long that takes.</summary>
        private void BendDown()
        {
            const float arm = .46f;
            Vector3 to = _lies - transform.position;
            to.y = 0f;
            float off = to.magnitude - arm;
            bool begun = _picking.Progress > 0f, near = Mathf.Abs(off) < .07f || !begun && Blocked(Mathf.Abs(off), .55f);
            _self.Motor.Move(begun || near ? Vector3.zero : to.normalized * Mathf.Clamp(off * 4f, -.7f, 1.3f));
            if (!begun) _self.Motor.Face(to);
            if (begun || _body.Sheathed) _picking.Tick(Time.deltaTime, near && Vector3.Angle(transform.forward, to) < 6f && _body.Sheathed && _self.Motor.Velocity.magnitude < .12f);
            _body.Bends = _picking.Going ? Posture.PickingUp(_picking.Progress) : (Posture?)null;
            _body.Seated = _picking.Going ? Picking.Weight(_picking.Progress) : 0f;
        }

        /// <summary>Goes the last steps to the seat, turns, and goes down when the sword is away.</summary>
        private void Sit()
        {
            Vector3 to = _seat == null ? Vector3.zero : _seat.transform.position - transform.position;
            to.y = 0f;
            bool there = to.magnitude < .06f;
            bool walks = _sitting.Wanted && _sitting.Down <= 0f;
            _self.Motor.Move(walks && !there ? Vector3.ClampMagnitude(to * 3.5f, _self.Definition.walkSpeed * .7f) : Vector3.zero);
            if (walks && _seat != null) _self.Motor.Face(to.magnitude > .3f ? to : _seat.transform.forward);
            bool turned = _seat != null && Vector3.Angle(transform.forward, _seat.transform.forward) < 4f;
            _sitting.Tick(Time.deltaTime, there && turned && _body.Sheathed && _self.Motor.Velocity.magnitude < .1f);
            _body.Seated = _sitting.Down;
            if (_seat == null) return;
            _body.Seat = _seat.Kind;
            _body.Softness = _seat.Softness * _sitting.Down;
        }

        private readonly Attention _attention = new Attention();

        private void ChooseTarget()
        {
            _attention.Begin();
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                Combatant other = all[i];
                if (other.Target != _self || other.Fighter.IsOut) continue;
                float distance = _self.DistanceTo(other);
                bool has = other == _self.Target;
                if (distance >= (other.AtRange ? ArrowRange : DuelRange) + (has ? 1.5f : 0f)) continue;
                _attention.Consider(i, distance, has, other.AtRange);
            }
            int chosen = _attention.Decide(Time.deltaTime);
            Combatant best = chosen >= 0 ? all[chosen] : null;
            IsAttacked = best != null;
            if (HasBow) best = null; // he looks where he wants to shoot
            if (best != null && _self.Target == null) _self.SwordDrawn = true;
            _self.Target = best;
        }

        private void HandleSword(in PlayerIntent intent, Fighter fighter)
        {
            if (!MayDraw) { _self.SwordDrawn = false; fighter.LowerGuard(); fighter.DropLoad(); return; }
            if (intent.Feint) _pulled = fighter.State == CombatState.Windup ? fighter.Line : (BladeLine?)null; // before the guard forgets it
            _sinceDuel = KeepsSword || _self.Target != null || intent.Grip || fighter.State == CombatState.Load ? 0f : _sinceDuel + Time.deltaTime;
            if (intent.ToggleSword && _self.Target == null && fighter.CanAct) { _self.SwordDrawn = !_self.SwordDrawn; _sinceDuel = 0f; }
            if (_sinceDuel > SheatheDelay) _self.SwordDrawn = false;

            // The hand moves in real time even while the world slows down around a blow.
            BladeLine? strike = Hand.Move(Time.unscaledDeltaTime, intent.Look.x, intent.Look.y, intent.Grip, out float readiness);
            if (intent.Thrust) { strike = BladeLine.Thrust; readiness = .5f; }
            _self.GuardExtent = Hand.Extent;
            if (strike.HasValue && _self.Target == null) foreach (System.Func<bool> other in InsteadOfACut) if (other()) return;

            if (strike.HasValue) { _self.SwordDrawn = true; if (_self.BladeReady) fighter.TryStrike(strike.Value, readiness); }
            HoldBack(intent, fighter);
            if (_self.Target == null || !_self.BladeReady) fighter.LowerGuard();
            else if (fighter.CanAct || intent.Feint) fighter.RaiseGuard(Hand.Held);
        }

        private BladeLine? _pulled;
        private float _held;

        /// <summary>The button that pulls a cut back, kept down: the cut waits and the steel grows hot. The mouse turns it to another side; letting go, or a sweep, sends it off.</summary>
        private void HoldBack(in PlayerIntent intent, Fighter fighter)
        {
            _held = intent.HoldsBack ? _held + Time.deltaTime : 0f;
            if (fighter.State == CombatState.Load)
            {
                if (intent.Look.sqrMagnitude > .02f) fighter.Aim(fighter.Line.TurnedToward(Hand.Held, AimSpeed * Time.deltaTime));
                if (!intent.HoldsBack || !_self.BladeReady) fighter.LetGo();
                return;
            }
            if (_held < Charging.Holds || _spent || !_self.BladeReady) { _spent &= intent.HoldsBack; return; }
            _spent = fighter.HoldBack(_pulled ?? (fighter.State == CombatState.Recovery ? BladeLine.At(-fighter.Line.Angle) : Hand.Held)); // once for each time it is pressed
        }

        private const float AimSpeed = 240f;
        private bool _spent;

        private void HandleMovement(in PlayerIntent intent, Fighter fighter)
        {
            if (intent.Dodge) fighter.DropLoad(); // his skin first
            Quaternion heading = Quaternion.Euler(0f, cameraRig.Yaw, 0f);
            CharacterDefinition body = _self.Definition;
            Vector3 toTarget = default;
            if (_self.Target != null)
            {
                toTarget = _self.Target.transform.position - transform.position;
                toTarget.y = 0f;
                heading = Quaternion.LookRotation(toTarget);
            }
            Vector3 move = heading * new Vector3(intent.Move.x, 0f, intent.Move.y);

            if (intent.Dodge && fighter.TryDodge())
                _self.Motor.Push((move.sqrMagnitude > .1f ? move.normalized : -transform.forward) * DodgeSpeed);

            if (intent.Kick && fighter.TryKick()) _self.Motor.Push(transform.forward * KickStep);

            if (HasBow && Archer.Aims)
            {
                // Sideways to what he shoots at, and slowly, one foot after the other.
                _self.Motor.Move(move * (RenArcher.Walks * Footing(fighter.State)));
                _self.Motor.Face(heading * Quaternion.Euler(0f, Bow.Aside, 0f) * Vector3.forward);
                return;
            }

            float speed = _self.Target != null && !intent.Run ? body.duelSpeed : intent.Run ? body.runSpeed : Stoops ? StoopSpeed : body.walkSpeed;
            _self.Motor.Move(move * (speed * Footing(fighter.State)));
            if (_self.Target != null) _self.Motor.Face(toTarget);
            else if (move.sqrMagnitude > .01f) _self.Motor.Face(move);
            else if (fighter.State == CombatState.Windup) _self.Motor.Face(heading * Vector3.forward);
        }

        /// <summary>How freely the feet move in each state; a committed cut roots you.</summary>
        private static float Footing(CombatState state)
        {
            switch (state)
            {
                case CombatState.Idle: return 1f;
                case CombatState.Guard: return .9f;
                case CombatState.Windup: return .5f;
                case CombatState.Load: return .9f;
                case CombatState.Recovery: return .3f;
                default: return 0f;
            }
        }
    }
}
