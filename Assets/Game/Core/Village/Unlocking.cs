using System;

namespace Game.Core
{
    /// <summary>
    /// Opening the cage: the key out of the kimono, into the lock, a turn; the lock falls; the other hand takes the door, draws it open and lets it swing.
    /// </summary>
    public sealed class Unlocking : Handwork
    {
        public const float Length = 5.6f;
        /// <summary>Parts of the whole: the key comes to light, is in the lock, begins to turn, has turned; the left hand has the door; the door begins to move, he lets go of it, it stands open.</summary>
        public const float Shows = .10f, In = .30f, Turns = .36f, Turned = .45f, Grips = .60f, Pulls = .62f, LetsGo = .84f, Open = .97f;
        /// <summary>He draws the door so far himself, a part of its way.</summary>
        public const float Drawn = .36f;

        public Unlocking() : base(Length, Turned, Pulls, Open) { }

        /// <summary>The lock springs open and falls.</summary>
        public event Action Unlocked;
        public event Action DoorMoves;
        public event Action DoorOpen;

        protected override void Comes(int moment) => (moment == 0 ? Unlocked : moment == 1 ? DoorMoves : DoorOpen)?.Invoke();

        public static float Weight(float progress) => Smooth(progress / Shows) * (1f - Smooth(LetsGo + .02f, 1f, progress));

        /// <summary>How far the door is open, 0..1: slowly as long as his hand is on it, then by its own weight.</summary>
        public static float Door(float progress) =>
            progress <= LetsGo ? Drawn * Eased((progress - Pulls) / (LetsGo - Pulls)) : Drawn + (1f - Drawn) * RunsOut((progress - LetsGo) / (Open - LetsGo));

        // The two pieces meet with the same speed: 2 * Drawn / (LetsGo - Pulls) before, (1 - Drawn) * k / (Open - LetsGo) after.
        private static float Eased(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t; }
        private static float RunsOut(float t)
        {
            const float k = 2f * Drawn / (LetsGo - Pulls) * (Open - LetsGo) / (1f - Drawn);
            t = Math.Max(0f, Math.Min(1f, t));
            return k * t + (3f - 2f * k) * t * t + (k - 2f) * t * t * t; // starts with speed k, ends at rest
        }

        /// <summary>How far the key is turned, 0..1.</summary>
        public static float Key(float progress) => Smooth(Turns, Turned, progress);
    }
}
