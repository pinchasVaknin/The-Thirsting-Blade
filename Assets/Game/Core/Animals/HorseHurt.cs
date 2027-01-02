using System;

namespace Game.Core
{
    /// <summary>
    /// What wolves do to the horse when Ren stays in the saddle (Docs/Later.md): every bite counts, and with the last one it goes down and he with it. Left alone for a while it forgets a bite.
    /// Down, it cannot get up by itself: he helps it, once nobody is after him any more.
    /// </summary>
    public sealed class HorseHurt
    {
        public const int Bears = 3;
        public const float Forgets = 25f;
        /// <summary>Seconds: it falls, it gets up.</summary>
        public const float Falls = .95f, Rises = 2.3f;

        private float _calm;

        public int Bites { get; private set; }
        public bool IsDown { get; private set; }
        /// <summary>0 on its legs, 1 on its side.</summary>
        public float Down { get; private set; }

        /// <returns>True when this one brings it down.</returns>
        public bool IsBitten()
        {
            if (IsDown || Down > 0f) return false;
            _calm = 0f;
            return IsDown = ++Bites >= Bears;
        }

        public void IsHelped() => (IsDown, Bites) = (false, 0);

        /// <summary>It stands again as if nothing had been: Ren woke up elsewhere.</summary>
        public void Again() => (IsDown, Bites, Down, _calm) = (false, 0, 0f, 0f);

        public void Tick(float dt)
        {
            Down = IsDown ? Math.Min(1f, Down + dt / Falls) : Math.Max(0f, Down - dt / Rises);
            if (IsDown || Bites == 0 || (_calm += dt) < Forgets) return;
            (Bites, _calm) = (Bites - 1, 0f);
        }

        /// <summary>How far it lies over: a fall begins slowly and ends hard, getting up is a heave.</summary>
        public static float Over(float down, bool falls) => falls ? down * down * (1.6f - .6f * down) : down * down * (3f - 2f * down);
    }

    /// <summary>Ren takes the reins of the fallen horse and it gets up with him.</summary>
    public sealed class HelpingUp : Handwork
    {
        public const float Length = 2.9f, Heaves = .46f;
        public HelpingUp() : base(Length, Heaves) { }
        public event Action Up;
        protected override void Comes(int moment) => Up?.Invoke();
    }
}
