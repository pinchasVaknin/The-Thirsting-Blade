using System;

namespace Game.Core
{
    /// <summary>How well and how boldly an enemy fights. New enemy types are mostly new values here.</summary>
    public sealed class DuelStyle
    {
        public float ReactionTime { get; set; } = .20f;
        /// <summary>How fast the guard travels round the body, degrees per second. A cut from the far side beats a slow hand.</summary>
        public float GuardSpeed { get; set; } = 620f;
        /// <summary>How late the guard follows the side the opponent is threatening from.</summary>
        public float ShadowDelay { get; set; } = .40f;
        public float GuardSkill { get; set; } = .7f;
        public float PunishChance { get; set; } = .75f;
        public float ThrustChance { get; set; } = .18f;
        public float FeintChance { get; set; } = .12f;
        /// <summary>Chance that each cut flows into another one.</summary>
        public float FlowChance { get; set; } = .45f;
        /// <summary>Below this share of health the fighter stops waiting and presses.</summary>
        public float DesperateBelow { get; set; } = .5f;
        public float MinPause { get; set; } = .9f;
        public float MaxPause { get; set; } = 2.3f;
        public float StrikeRange { get; set; } = 2.1f;
        public float HoldRange { get; set; } = 2.7f;
        /// <summary>A committed cut keeps pressing in until this close.</summary>
        public float PressRange { get; set; } = 1.5f;
        /// <summary>How much sooner he strikes when the other one is turned away, spent or in the middle of something: 0 not at all, 6 almost at once.</summary>
        public float Opportunism { get; set; } = 2f;
        /// <summary>How eagerly he goes round to the side where nobody else is, 0..1.</summary>
        public float Flanks { get; set; } = .6f;
    }

    /// <summary>What a fighter sees when he is not alone with his opponent (<see cref="Crowd"/>).</summary>
    public struct DuelSight
    {
        public float Distance;
        /// <summary>The opponent looks at him: blows may be meant for him.</summary>
        public bool Faced;
        /// <summary>A comrade is in the way of his blade: he would cut him.</summary>
        public bool Blocked;
        /// <summary>Which way round the opponent gets him clear of his comrades, -1 or 1; 0 when he stands well.</summary>
        public float WayRound;
        /// <summary>The nearest comrade is so far away, metres.</summary>
        public float Room;

        public static DuelSight Alone(float distance) => new DuelSight { Distance = distance, Faced = true, Room = float.MaxValue };
    }

    /// <summary>What a duelist wants to do this frame. Movement is relative to the opponent, -1..1.</summary>
    public struct DuelIntent
    {
        public float Advance;
        public float Sidestep;
        public BladeLine? Guard;
        public BladeLine? Strike;
    }

    /// <summary>Decides like a swordsman: keep distance, read the opponent's windup, guard, then answer.</summary>
    public sealed class DuelBrain
    {
        private const float LoadTime = .28f;

        private readonly DuelStyle _style;
        private readonly Random _random;
        private float _pause;
        private float _circleTime;
        private float _circle = 1f;
        private bool _committed;
        private int _chain;
        private bool _willFeint;
        private bool _reading;
        private float _readTime;
        private BladeLine _readGuard;
        private BladeLine _held;
        private BladeLine _shadow;
        private float _shadowTime;
        private bool _loading;
        private BladeLine _load;
        private float _loadTime;
        private CombatState _lastOpponentState;

        public DuelBrain(DuelStyle style, int seed)
        {
            _style = style ?? throw new ArgumentNullException(nameof(style));
            _random = new Random(seed);
            _pause = Range(_style.MinPause, _style.MaxPause);
        }

        public DuelIntent Tick(float deltaTime, Fighter self, Fighter opponent, float distance) => Tick(deltaTime, self, opponent, DuelSight.Alone(distance));

        public DuelIntent Tick(float deltaTime, Fighter self, Fighter opponent, in DuelSight sight)
        {
            var intent = new DuelIntent();
            float distance = sight.Distance;
            if (self.IsOut || opponent.IsOut) return intent;

            bool desperate = self.Health.Fraction < _style.DesperateBelow;
            ReadOpponent(deltaTime, opponent, sight);
            KeepDistance(deltaTime, sight, ref intent);

            // Stand and meet the blade; backing away forever would leave every cut short.
            if (_reading) intent.Advance = 0f;
            if (self.State == CombatState.Windup) intent.Advance = distance > _style.PressRange ? 1f : 0f;

            if (self.State == CombatState.Stagger) _chain = 0;
            if (_chain > 0 && self.FlowLine.HasValue && distance < _style.StrikeRange + .5f)
            {
                _chain--;
                intent.Strike = self.FlowLine;
                return intent;
            }
            if (opponent.IsOpen || self.RiposteReady) { _pause = 0f; _reading = false; }

            if (_reading && _readTime >= _style.ReactionTime)
            {
                _committed = false;
                _loading = false;
                _held = _held.TurnedToward(_readGuard, _style.GuardSpeed * deltaTime);
                intent.Guard = _held;
                return intent;
            }
            if (_willFeint && self.State == CombatState.Windup && self.Progress > .4f)
            {
                _willFeint = false;
                _pause = .15f;
                _chain = 0;
                _held = self.Line.IsThrust ? BladeLine.Right : self.Line;
                intent.Guard = _held;
                return intent;
            }

            Shadow(deltaTime, self, opponent);
            if (self.CanAct) intent.Guard = _held;

            _pause -= deltaTime * (Tempts(opponent, sight) ? 1f + _style.Opportunism : 1f);
            if (sight.Blocked) { _committed = _loading = false; return intent; } // he would cut his own man
            if (self.CanAct && _pause <= 0f && self.Stamina.Fraction > .25f) _committed = true;
            if (!_committed) return intent;

            intent.Advance = distance > _style.StrikeRange ? 1f : 0f;
            if (!_loading)
            {
                // The blade goes back to where the cut will start. An attentive opponent can see it.
                _loading = true;
                _loadTime = 0f;
                _load = ChooseLine(opponent);
            }
            _loadTime += deltaTime;
            bool hurried = opponent.IsOpen || self.RiposteReady;
            if (distance <= _style.StrikeRange && self.CanAct && (hurried || _loadTime > LoadTime))
            {
                _loading = false;
                intent.Guard = null;
                intent.Strike = _load;
                _committed = false;
                _willFeint = !opponent.IsOpen && _random.NextDouble() < _style.FeintChance;
                _pause = Range(_style.MinPause, _style.MaxPause) * (desperate ? .6f : 1f);
                _chain = 0;
                while (_chain < Fighter.MaxFlow && _random.NextDouble() < _style.FlowChance + (desperate ? .2f : 0f)) _chain++;
            }
            return intent;
        }

        /// <summary>The other one cannot answer right now. Alone with him that is read from his cuts; among several it is mostly his back.</summary>
        private static bool Tempts(Fighter opponent, in DuelSight sight) =>
            !sight.Faced || opponent.Stamina.Fraction < .2f || opponent.State == CombatState.Load || sight.Room < float.MaxValue && (opponent.State == CombatState.Recovery || opponent.State == CombatState.Stagger);

        /// <summary>Between blows the blade is never still: it loads the coming cut, or covers the side the opponent threatens.</summary>
        private void Shadow(float deltaTime, Fighter self, Fighter opponent)
        {
            _shadowTime -= deltaTime;
            if (_shadowTime <= 0f)
            {
                _shadowTime = _style.ShadowDelay * Range(.7f, 1.3f);
                BladeLine threat = opponent.State == CombatState.Guard ? BladeLine.At(-opponent.Line.Angle) : BladeLine.Overhead;
                _shadow = BladeLine.At(threat.Angle + Range(-25f, 25f));
            }
            BladeLine goal = _loading && !_load.IsThrust ? _load : _shadow;
            _held = _held.TurnedToward(goal, _style.GuardSpeed * .6f * deltaTime);
        }

        private void ReadOpponent(float deltaTime, Fighter opponent, in DuelSight sight)
        {
            bool threatening = opponent.State == CombatState.Windup || opponent.State == CombatState.Strike;
            if (opponent.State == CombatState.Windup && _lastOpponentState != CombatState.Windup && sight.Faced && sight.Distance < _style.HoldRange * 1.6f)
            {
                _reading = true;
                _readTime = 0f;
                bool reads = _random.NextDouble() < _style.GuardSkill;
                _readGuard = reads ? BladeLines.GuardAgainst(opponent.Line) : AnyLine();
            }
            _readTime += deltaTime;

            bool strikeEnded = _reading && !threatening;
            bool opened = opponent.State == CombatState.Stagger && _lastOpponentState != CombatState.Stagger;
            if (strikeEnded) _reading = false;
            if ((strikeEnded || opened) && _random.NextDouble() < _style.PunishChance) _pause = Math.Min(_pause, .08f);
            _lastOpponentState = opponent.State;
        }

        private void KeepDistance(float deltaTime, in DuelSight sight, ref DuelIntent intent)
        {
            float distance = sight.Distance;
            _circleTime -= deltaTime;
            if (_circleTime <= 0f)
            {
                _circleTime = Range(1.2f, 3f);
                _circle = _random.Next(3) - 1;
            }
            float error = distance - _style.HoldRange;
            intent.Advance = Math.Abs(error) < .25f ? 0f : Math.Max(-1f, Math.Min(1f, error));
            intent.Sidestep = distance < _style.HoldRange * 1.7f ? _circle : 0f;
            if (sight.WayRound != 0f && distance < _style.HoldRange * 2.2f) intent.Sidestep = sight.WayRound * Math.Max(sight.Blocked ? 1f : 0f, _style.Flanks) * 1.6f;
        }

        private BladeLine ChooseLine(Fighter opponent)
        {
            if (_random.NextDouble() < _style.ThrustChance) return BladeLine.Thrust;
            BladeLine line = AnyLine();
            bool wouldBeMet = opponent.State == CombatState.Guard && BladeLines.Covers(opponent.Line, line);
            return wouldBeMet ? BladeLine.At(line.Angle + 120f) : line;
        }

        /// <summary>Any angle, but more often from above than from below, as swordsmen cut.</summary>
        private BladeLine AnyLine()
        {
            float angle = Range(-1f, 1f);
            return BladeLine.At(Math.Sign(angle) * (float)Math.Pow(Math.Abs(angle), 1.3) * 165f);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
