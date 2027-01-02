using System;

namespace Game.Core
{
    /// <summary>
    /// The rules of sword fighting for one fighter: what it may do now, and what a blade contact does to it.
    /// Knows nothing about input, animation or physics, so players and every kind of enemy share it.
    /// </summary>
    public sealed class Fighter
    {
        public const int MaxFlow = 3;
        private const float StrikeBufferTime = .25f;
        private const float FlowDamage = .2f;
        private const float FlowPressure = .3f;
        private const float ShakenTime = .45f;
        private const float GuardShift = 35f;
        private const float JostleBalance = 14f, JostleTime = .5f;

        private readonly FighterSpec _spec;
        private readonly WeaponSpec _weapon;
        private float _stateDuration;
        private float _sinceGuardRaised = float.MaxValue;
        private float _sinceGuardLowered = float.MaxValue;
        private bool _parryReady;
        private BladeLine? _bufferedStrike;
        private float _bufferAge;
        private float _bufferedReadiness;
        private BladeLine _guardAnchor;
        private bool _strikeSpent;
        private bool _open;
        private float _riposte;
        private float _sinceStagger = float.MaxValue;

        public Fighter(FighterSpec spec, WeaponSpec weapon)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            Health = new ResourcePool(spec.Health, spec.HealthRegen, spec.HealthRegenDelay);
            Stamina = new ResourcePool(spec.Stamina, spec.StaminaRegen, spec.StaminaRegenDelay);
            Balance = new ResourcePool(spec.Balance, spec.BalanceRegen, spec.BalanceRegenDelay);
        }

        public event Action<CombatState> StateChanged;
        public event Action<StrikeOutcome, StrikeContact> StrikeReceived;
        public event Action Died;
        /// <summary>He cannot go on, but he lives.</summary>
        public event Action WasBeaten;

        public ResourcePool Health { get; }
        public ResourcePool Stamina { get; }
        /// <summary>Composure. While it lasts wounds are shallow; when it is gone the fighter stands open.</summary>
        public ResourcePool Balance { get; }
        /// <summary>Balance lost: the next cut to land is decisive.</summary>
        public bool IsOpen => State == CombatState.Stagger && _open;
        /// <summary>How many cuts have flowed together, 0..MaxFlow. Each makes the next heavier.</summary>
        public int Flow { get; private set; }
        /// <summary>The line the blade can continue on right now without a pause, if any.</summary>
        public BladeLine? FlowLine => State == CombatState.Recovery ? BladeLines.FlowsInto(Line) : (BladeLine?)null;
        public bool RiposteReady => _riposte > 0f && CanAct;
        public CombatState State { get; private set; }
        /// <summary>Line of the current strike or guard.</summary>
        public BladeLine Line { get; private set; }
        public float StateTime { get; private set; }
        /// <summary>0..1 through a timed state; 0 for open-ended states.</summary>
        public float Progress => _stateDuration > 0f ? Math.Min(1f, StateTime / _stateDuration) : 0f;
        public bool IsDead => State == CombatState.Dead;
        /// <summary>Wounded too badly to fight. The next blade to reach him kills.</summary>
        public bool IsBeaten => State == CombatState.Beaten;
        /// <summary>Nobody has anything to fear from him any more.</summary>
        public bool IsOut => IsDead || IsBeaten;
        public bool CanAct => State == CombatState.Idle || State == CombatState.Guard;
        /// <summary>True while the blade can still land; a strike lands at most once.</summary>
        public bool BladeIsLive => State == CombatState.Strike && !_strikeSpent;

        /// <summary>His sword can do it (<see cref="Charging"/>).</summary>
        public bool MayLoad { get; set; }
        /// <summary>The steel is hot: what is let go now burns.</summary>
        public bool IsLoaded => State == CombatState.Load && StateTime >= Charging.Full;
        /// <summary>The cut on its way, or just over, is a burning one.</summary>
        public bool Burns { get; private set; }

        /// <summary>Holds a cut back, out of a guard or a cut that has not fallen yet.</summary>
        public bool HoldBack(BladeLine line)
        {
            if (!MayLoad || Stamina.Current < Charging.Costs || !CanAct && !(State == CombatState.Windup && Progress <= .85f) && !(State == CombatState.Recovery && Progress > .3f)) return false;
            _goes = false;
            Line = line.IsThrust ? BladeLine.Right : line;
            _bufferedStrike = null;
            Enter(CombatState.Load, 0f);
            return true;
        }

        /// <summary>Turns the cut that is held back to another side.</summary>
        public void Aim(BladeLine line) { if (State == CombatState.Load && !line.IsThrust) Line = line; }

        private bool _goes;

        /// <summary>The hand opens: a burning cut, at once or as soon as the steel is hot. Nothing, if he had hardly begun.</summary>
        public void LetGo()
        {
            if (State != CombatState.Load) return;
            if (!IsLoaded && StateTime >= Charging.Meant) { _goes = true; return; }
            if (!IsLoaded || !TryStrike(Line)) Enter(CombatState.Idle, 0f);
        }

        public void DropLoad() { if (State == CombatState.Load) Enter(CombatState.Idle, 0f); }

        /// <param name="readiness">0..1, how well the blade was already placed for this cut.</param>
        public bool TryStrike(BladeLine line, float readiness = 0f)
        {
            if (CanFlowInto(line) && !Stamina.IsEmpty)
            {
                Begin(line, true, readiness);
                return true;
            }
            if (State == CombatState.Load && !Stamina.IsEmpty)
            {
                Begin(line, false, 1f, IsLoaded && !line.IsThrust);
                return true;
            }
            if (!CanAct && !(_spec.Stubborn && State == CombatState.Stagger && !_open)) // its blow comes when its body strikes, wounded or not
            {
                bool canBuffer = State == CombatState.Recovery || State == CombatState.Strike;
                if (canBuffer) { _bufferedStrike = line; _bufferedReadiness = readiness; _bufferAge = 0f; }
                return false;
            }
            if (Stamina.IsEmpty) return false;

            Begin(line, _riposte > 0f, readiness);
            return true;
        }

        private bool CanFlowInto(BladeLine line) => State == CombatState.Recovery && BladeLines.Continues(Line, line);

        private void Begin(BladeLine line, bool flowing, float readiness, bool burns = false)
        {
            Flow = flowing ? Math.Min(MaxFlow, Flow + 1) : 0;
            Stamina.Drain(burns ? Charging.Costs : flowing ? _weapon.FlowStaminaCost : _weapon.StaminaCost);
            Line = line;
            Burns = burns;
            _riposte = 0f;
            _strikeSpent = false;
            _bufferedStrike = null;
            float windup = _weapon.Windup + (_weapon.LoadedWindup - _weapon.Windup) * readiness;
            Enter(CombatState.Windup, flowing ? Math.Min(windup, _weapon.FlowWindup) : windup);
        }

        /// <summary>Raises the guard or moves it to another line. During an early windup this is a feint.</summary>
        public bool RaiseGuard(BladeLine line)
        {
            if (line.IsThrust) line = BladeLine.Right;
            bool feint = State == CombatState.Windup && Progress <= _spec.FeintShare;
            if (!CanAct && !feint) return false;

            if (State != CombatState.Guard)
            {
                _parryReady = _sinceGuardLowered >= _spec.ParryCooldown && _sinceStagger >= ShakenTime;
                _sinceGuardRaised = 0f;
                Line = _guardAnchor = line;
                Enter(CombatState.Guard, 0f);
            }
            else if (BladeLine.Gap(line, _guardAnchor) > GuardShift)
            {
                // Swinging a settled blade into the blow turns it aside. Waving it about never settles, so it only blocks.
                _parryReady = _spec.ShiftParry && _sinceGuardRaised >= _spec.ParryCooldown && _sinceStagger >= ShakenTime;
                _sinceGuardRaised = 0f;
                _guardAnchor = line;
            }
            Line = line;
            return true;
        }

        public void LowerGuard()
        {
            if (State != CombatState.Guard) return;
            _sinceGuardLowered = 0f;
            Enter(CombatState.Idle, 0f);
        }

        public bool TryDodge()
        {
            if (!CanAct || Stamina.IsEmpty) return false;
            Stamina.Drain(_spec.DodgeCost);
            Enter(CombatState.Dodge, _spec.DodgeTime);
            return true;
        }

        private bool _kickLanded;

        /// <summary>A kick to get somebody off him. It opens his own guard for as long as it lasts.</summary>
        public bool TryKick()
        {
            if (!CanAct || Stamina.IsEmpty) return false;
            Stamina.Drain(_spec.KickCost);
            _kickLanded = false;
            Enter(CombatState.Kick, Kicking.Length);
            return true;
        }

        /// <summary>The foot can land now; it does so only once.</summary>
        public bool FootIsLive => State == CombatState.Kick && !_kickLanded && StateTime >= Kicking.From && StateTime <= Kicking.Until;

        public void KickLanded() => _kickLanded = true;

        /// <summary>A foot in the belly. No guard stops it, and a cut that was being drawn back for comes to nothing.</summary>
        public StrikeOutcome ReceiveKick()
        {
            if (IsOut) return StrikeOutcome.Ignored;
            if (State == CombatState.Dodge && Progress <= _spec.DodgeSafeShare) return StrikeOutcome.Evaded;
            Shake(_spec.KickBalanceLoss, _spec.KickStagger);
            return StrikeOutcome.Hit;
        }

        /// <summary>The contact this fighter's live blade makes with <paramref name="zone"/>.</summary>
        public StrikeContact MakeContact(BodyZone zone, bool fromFront)
        {
            float damage = Line.IsThrust ? _weapon.ThrustDamage : _weapon.Damage;
            return new StrikeContact(Line, damage * (Burns ? Charging.Damage : 1f + Flow * FlowDamage), _weapon.GuardPressure * (Burns ? Charging.Pressure : 1f + Flow * FlowPressure), zone, fromFront, Burns);
        }

        /// <summary>Applies an opponent's blade to this fighter and says what happened.</summary>
        public StrikeOutcome Receive(in StrikeContact contact)
        {
            StrikeOutcome outcome = Resolve(contact);
            if (outcome != StrikeOutcome.Ignored) StrikeReceived?.Invoke(outcome, contact);
            if (outcome != StrikeOutcome.Ignored) TellTheEnd();
            return outcome;
        }

        /// <summary>An arrow reaches the body. Whether a blade was in its way is found out in the world, not here.</summary>
        public StrikeOutcome Pierce(float damage, BodyZone zone)
        {
            if (IsOut) return StrikeOutcome.Ignored;
            if (State == CombatState.Dodge && Progress <= _spec.DodgeSafeShare) return StrikeOutcome.Evaded;
            Health.Drain(damage * ZoneFactor(zone));
            if (!GivesOut()) Shake(damage, _spec.HitStagger);
            StrikeReceived?.Invoke(StrikeOutcome.Hit, new StrikeContact(BladeLine.Thrust, damage, 0f, zone, true)); // who is struck by it knows that he is attacked
            TellTheEnd();
            return StrikeOutcome.Hit;
        }

        /// <summary>He is out, whatever life he had: dead, or beaten.</summary>
        public void EndsAs(bool dead)
        {
            if (IsDead || IsBeaten && !dead) return;
            Health.Drain(Health.Max);
            if (!dead) Health.Restore(1f);
            Enter(dead ? CombatState.Dead : CombatState.Beaten, 0f);
            TellTheEnd();
        }

        /// <summary>His blade was in the way of an arrow: it costs breath, and whoever has none left loses his balance over it.</summary>
        public void TurnAside()
        {
            if (Stamina.Current < _spec.ArrowCost) Balance.Drain(_spec.ArrowCost * 2f);
            Stamina.Drain(_spec.ArrowCost);
        }

        /// <summary>Somebody was thrown against him: whatever he was about to do comes to nothing.</summary>
        public void Jostle()
        {
            if (CanAct || State == CombatState.Windup || State == CombatState.Load || State == CombatState.Recovery) Shake(JostleBalance, JostleTime);
        }

        /// <summary>Too little life left to go on: dead, or beaten if he is one who gives up.</summary>
        private bool GivesOut()
        {
            if (_spec.YieldsBelow > 0f && Health.Fraction <= _spec.YieldsBelow)
            {
                Health.Restore(Math.Max(0f, 1f - Health.Current));
                Enter(CombatState.Beaten, 0f);
                return true;
            }
            if (!Health.IsEmpty) return false;
            Enter(CombatState.Dead, 0f);
            return true;
        }

        private void TellTheEnd()
        {
            if (IsDead) Died?.Invoke();
            else if (IsBeaten) WasBeaten?.Invoke();
        }

        /// <summary>Tells the striker how its own blow ended.</summary>
        public void OnStrikeLanded(StrikeOutcome outcome)
        {
            if (State != CombatState.Strike) return;
            _strikeSpent = true;
            if (outcome == StrikeOutcome.Blocked) Recoil(_spec.BlockedRecoil);
            else if (outcome == StrikeOutcome.Clashed) { Balance.Drain(_spec.ClashBalanceLoss); Recoil(_spec.ClashRecoil); }
            else if (outcome == StrikeOutcome.Parried) Shake(_spec.ParriedBalanceLoss, _spec.ParriedStagger);
        }

        public void Revive()
        {
            Health.Restore(Health.Max);
            Stamina.Restore(Stamina.Max);
            Balance.Restore(Balance.Max);
            _riposte = 0f;
            _bufferedStrike = null;
            Enter(CombatState.Idle, 0f);
        }

        public void Tick(float deltaTime)
        {
            if (IsOut) { StateTime += deltaTime; return; }
            StateTime += deltaTime;
            _sinceGuardRaised += deltaTime;
            _sinceGuardLowered += deltaTime;
            _bufferAge += deltaTime;
            _sinceStagger = State == CombatState.Stagger ? 0f : _sinceStagger + deltaTime;
            _riposte = Math.Max(0f, _riposte - deltaTime);
            Health.Tick(deltaTime);
            if (State != CombatState.Stagger) Balance.Tick(State == CombatState.Guard ? deltaTime * .8f : deltaTime);
            if (State == CombatState.Load)
            {
                // It cannot be carried about for ever.
                if (IsLoaded) Stamina.Drain(Charging.Tires * deltaTime);
                if (Stamina.IsEmpty) Enter(CombatState.Idle, 0f);
                else if (_goes && IsLoaded) LetGo();
            }
            else if (State != CombatState.Guard) Stamina.Tick(deltaTime);
            else Stamina.Tick(deltaTime * .7f);

            if (_stateDuration > 0f && StateTime >= _stateDuration) LeaveTimedState();
        }

        private StrikeOutcome Resolve(in StrikeContact contact)
        {
            if (IsDead) return StrikeOutcome.Ignored;
            if (IsBeaten) { Health.Drain(Health.Max); Enter(CombatState.Dead, 0f); return StrikeOutcome.Hit; }
            if (State == CombatState.Dodge && Progress <= _spec.DodgeSafeShare) return StrikeOutcome.Evaded;

            if (IsOpen)
            {
                Health.Drain(contact.Damage * _spec.DecisiveFactor);
                Balance.Restore(Balance.Max);
                if (!GivesOut()) Stagger(_spec.DecisiveStagger);
                return StrikeOutcome.Decisive;
            }
            bool cutting = BladeIsLive || State == CombatState.Windup && Progress > .7f;
            if (cutting && contact.FromFront && BladeLines.Collide(contact.Line, Line))
            {
                _strikeSpent = true;
                Balance.Drain(_spec.ClashBalanceLoss);
                Recoil(_spec.ClashRecoil);
                return StrikeOutcome.Clashed;
            }
            bool covered = State == CombatState.Guard && contact.FromFront && BladeLines.Covers(Line, contact.Line);
            if (!covered)
            {
                float wound = contact.Damage * ZoneFactor(contact.Zone);
                Health.Drain(contact.Burning ? Charging.Wound(wound, Health.Current, Health.Max, _spec.YieldsBelow) : wound);
                if (!GivesOut()) Shake(contact.GuardPressure * 1.2f, _spec.HitStagger);
                return StrikeOutcome.Hit;
            }
            if (_parryReady && _sinceGuardRaised <= _spec.ParryWindow)
            {
                Stamina.Restore(contact.GuardPressure);
                Balance.Restore(contact.GuardPressure);
                _riposte = _spec.RiposteTime;
                return StrikeOutcome.Parried;
            }
            Balance.Drain(contact.GuardPressure);
            if (!Balance.IsEmpty)
            {
                if (contact.Burning) Stagger(Charging.Staggers);
                return StrikeOutcome.Blocked;
            }
            Shake(0f, _spec.OpenTime);
            return StrikeOutcome.GuardBroken;
        }

        private void LeaveTimedState()
        {
            switch (State)
            {
                case CombatState.Windup:
                    Enter(CombatState.Strike, _weapon.Strike);
                    break;
                case CombatState.Strike:
                    Recoil(_weapon.Recovery);
                    break;
                case CombatState.Kick when !_kickLanded:
                    Flow = 0;
                    _kickLanded = true;
                    _stateDuration += Kicking.Missed; // off his balance for a moment
                    break;
                default:
                    if (IsOpen) Balance.Restore(Balance.Max * .6f);
                    Flow = 0;
                    Enter(CombatState.Idle, 0f);
                    if (_bufferedStrike.HasValue && _bufferAge <= StrikeBufferTime) TryStrike(_bufferedStrike.Value, _bufferedReadiness);
                    _bufferedStrike = null;
                    break;
            }
        }

        /// <summary>The cut is over; if the next one was already asked for and the blade is in the right place, it flows on.</summary>
        private void Recoil(float duration)
        {
            Enter(CombatState.Recovery, duration);
            if (_bufferedStrike.HasValue && _bufferAge <= StrikeBufferTime && CanFlowInto(_bufferedStrike.Value)) TryStrike(_bufferedStrike.Value, _bufferedReadiness);
        }

        /// <summary>Costs balance; when none is left the fighter stands open instead of merely flinching.</summary>
        private void Shake(float balance, float stagger)
        {
            Balance.Drain(balance);
            bool open = Balance.IsEmpty;
            if (_spec.Stubborn && !open && (State == CombatState.Windup || State == CombatState.Strike)) return;
            Stagger(open ? _spec.OpenTime : stagger, open);
        }

        private void Stagger(float duration, bool open = false)
        {
            _open = open;
            _bufferedStrike = null;
            _riposte = 0f;
            Flow = 0;
            Enter(CombatState.Stagger, duration);
        }

        private void Enter(CombatState state, float duration)
        {
            if (state != CombatState.Windup && state != CombatState.Strike && state != CombatState.Recovery) Burns = false;
            State = state;
            StateTime = 0f;
            _stateDuration = duration;
            StateChanged?.Invoke(state);
        }

        private static float ZoneFactor(BodyZone zone)
        {
            switch (zone)
            {
                case BodyZone.Head: return 1.8f;
                case BodyZone.Arms: return .6f;
                case BodyZone.Legs: return .7f;
                default: return 1f;
            }
        }
    }
}
