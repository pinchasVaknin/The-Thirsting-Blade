using System;

namespace Game.Core
{
    /// <summary>He pulls one of his arrows out of a tree or a wall and puts it back into the quiver.</summary>
    public sealed class Plucking : Handwork
    {
        public const float Length = 1.5f;
        /// <summary>The fist closes round it; it is out; it is in the quiver.</summary>
        public const float Grips = .30f, Out = .52f, Stowed = .80f;

        public Plucking() : base(Length, Grips, Stowed) { }

        protected override bool Regrets => true;

        public event Action Taken, PutAway;
        public static float Weight(float progress) => Smooth(0f, .15f, progress) * (1f - Smooth(.85f, 1f, progress));

        protected override void Comes(int moment) { if (moment == 0) Taken?.Invoke(); else PutAway?.Invoke(); }
    }
}
