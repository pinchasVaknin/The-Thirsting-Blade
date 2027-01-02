using System;

namespace Game.Core
{
    /// <summary>
    /// Bending down for something on the ground: down to it, the hand closes, a pull, up again with it, and it goes into the fold of the kimono.
    /// </summary>
    public sealed class Picking : Handwork
    {
        public const float Length = 2.5f;
        /// <summary>Parts of the whole: the hand is there, it has the thing, the body is up again, the thing is put away.</summary>
        public const float Down = .30f, Has = .44f, Up = .74f, Away = .86f;

        public Picking() : base(Length, Has, Away) { }

        protected override bool Regrets => true;

        /// <summary>The hand has closed round it.</summary>
        public event Action Taken;
        /// <summary>It is out of sight.</summary>
        public event Action PutAway;

        protected override void Comes(int moment) => (moment == 0 ? Taken : PutAway)?.Invoke();

        /// <summary>How much of standing at ease is gone.</summary>
        public static float Weight(float progress) => Smooth(progress / Down) * (1f - Smooth(Away, 1f, progress));
    }
}
