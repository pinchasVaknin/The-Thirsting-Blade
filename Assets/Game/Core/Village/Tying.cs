using System;

namespace Game.Core
{
    /// <summary>Down on one knee beside a man who sits against a wheel; the rope goes three times round him and the spokes; a knot, pulled tight; up again.</summary>
    public sealed class Tying : Handwork
    {
        public const float Length = 5.2f;
        public const int Turns = 3;
        /// <summary>Parts of the whole: he is down, the last turn is round, the knot is tight, he is up again.</summary>
        public const float Down = .14f, Wound = .66f, Knotted = .84f, Up = 1f;

        public Tying() : base(Length, Down + .02f, Turn(1), Turn(2), Knotted) { }

        protected override bool Regrets => true;

        /// <summary>So many turns of the rope lie round him; one more each time.</summary>
        public event Action<int> Round;
        public event Action Tight;

        private static float Turn(int turn) => Down + (Wound - Down) * turn / Turns;

        protected override void Comes(int moment) { if (moment < Turns) Round?.Invoke(moment + 1); else Tight?.Invoke(); }

        public static float Weight(float progress) => Smooth(progress / Down) * (1f - Smooth(Knotted + .03f, Up, progress));
        /// <summary>Where the hands are in going round, in turns.</summary>
        public static float Winds(float progress) => Turns * Math.Max(0f, Math.Min(1f, (progress - Down) / (Wound - Down)));
        /// <summary>How hard he pulls the knot.</summary>
        public static float Pulls(float progress) => Smooth(Wound + .03f, Knotted - .03f, progress) * (1f - Smooth(Knotted, Knotted + .04f, progress));
    }
}
