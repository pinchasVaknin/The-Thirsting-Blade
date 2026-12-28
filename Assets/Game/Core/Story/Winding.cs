using System;

namespace Game.Core
{
    /// <summary>Winding up the straw man: a hand on the handle, a few heavy turns that lift the stone, and the hand lets go.</summary>
    public sealed class Winding : Handwork
    {
        public const float Length = 4.8f;
        /// <summary>How often the handle goes round.</summary>
        public const int Rounds = 3;
        /// <summary>Parts of the whole: the hand is on the handle, begins to turn, has turned, is off it.</summary>
        public const float Grips = .13f, Turns = .15f, Turned = .87f;

        public Winding() : base(Length, Turned) { }

        /// <summary>The stone is up.</summary>
        public event Action Wound;

        protected override void Comes(int moment) => Wound?.Invoke();

        public static float Weight(float progress) => Smooth(progress / Grips) * (1f - Smooth(Turned, 1f, progress));

        /// <summary>How often the handle has gone round. It goes hard on the way up and easier on the way down.</summary>
        public static float Round(float progress)
        {
            float t = Rounds * Smooth(Turns, Turned, progress);
            return t - .045f * (float)Math.Sin(2d * Math.PI * t);
        }
    }
}
