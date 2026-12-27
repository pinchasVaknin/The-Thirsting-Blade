using System;

namespace Game.Core
{
    public enum AlertLevel { Calm, Warning, Hostile }

    public sealed class AwarenessSpec
    {
        public float NoticeRange { get; set; } = 16f;
        public float PersonalSpace { get; set; } = 7f;
        public float WarningTime { get; set; } = 3.5f;
        public float GiveUpRange { get; set; } = 32f;
    }

    /// <summary>Turns "what I can see" into calm, a warning, or a fight. Lets the player walk away from a warning.</summary>
    public sealed class Awareness
    {
        private readonly AwarenessSpec _spec;
        private float _tension;

        public Awareness(AwarenessSpec spec) => _spec = spec ?? throw new ArgumentNullException(nameof(spec));

        public event Action<AlertLevel> Changed;
        public AlertLevel Level { get; private set; }

        public void Tick(float deltaTime, float distance, bool canSee)
        {
            switch (Level)
            {
                case AlertLevel.Calm:
                    if (canSee && distance <= _spec.NoticeRange) Set(AlertLevel.Warning);
                    break;
                case AlertLevel.Warning:
                    bool close = canSee && distance <= _spec.PersonalSpace;
                    _tension = Math.Max(0f, _tension + (close ? deltaTime : -deltaTime * .5f));
                    if (_tension >= _spec.WarningTime || (canSee && distance <= _spec.PersonalSpace * .4f)) Set(AlertLevel.Hostile);
                    else if (distance > _spec.NoticeRange * 1.2f) Set(AlertLevel.Calm);
                    break;
                case AlertLevel.Hostile:
                    if (distance > _spec.GiveUpRange) Set(AlertLevel.Calm);
                    break;
            }
        }

        public void Provoke() => Set(AlertLevel.Hostile);
        public void Forget() => Set(AlertLevel.Calm);

        private void Set(AlertLevel level)
        {
            if (Level == level) return;
            Level = level;
            _tension = 0f;
            Changed?.Invoke(level);
        }
    }
}
