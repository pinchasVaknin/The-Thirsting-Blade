using System;

namespace Game.Core
{
    /// <summary>A bounded value that regenerates after a quiet period. Used for both health and stamina.</summary>
    public sealed class ResourcePool
    {
        private readonly float _regenPerSecond;
        private readonly float _regenDelay;
        private float _quietTime;

        public ResourcePool(float max, float regenPerSecond = 0f, float regenDelay = 0f)
        {
            if (max <= 0f) throw new ArgumentOutOfRangeException(nameof(max));
            Max = Current = max;
            _regenPerSecond = regenPerSecond;
            _regenDelay = regenDelay;
        }

        public float Max { get; }
        public float Current { get; private set; }
        public float Fraction => Current / Max;
        public bool IsEmpty => Current <= 0f;

        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Current = Math.Max(0f, Current - amount);
            _quietTime = 0f;
        }

        public void Restore(float amount)
        {
            if (amount > 0f) Current = Math.Min(Max, Current + amount);
        }

        public void Tick(float deltaTime)
        {
            _quietTime += deltaTime;
            if (_quietTime >= _regenDelay) Restore(_regenPerSecond * deltaTime);
        }
    }
}
