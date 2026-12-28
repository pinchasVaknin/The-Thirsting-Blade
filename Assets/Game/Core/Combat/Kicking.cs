using System;

namespace Game.Core
{
    /// <summary>The course of a kick: a small hop, the knee comes up, the foot goes out, comes back and is set down. Who kicks into the air needs longer to stand again.</summary>
    public static class Kicking
    {
        public const float Length = .78f, Missed = .35f;
        /// <summary>Seconds during which the foot can land.</summary>
        public const float From = .20f, Until = .38f;
        private const float Knee = .20f, Out = .30f, Back = .40f, Folded = .52f, Leaves = .07f, Lands = .45f;

        /// <summary>How far the leg has left the ground, 0..1.</summary>
        public static float Lifted(float seconds) => Smooth(0f, Knee, seconds) * (1f - Smooth(Folded - .06f, Length, seconds));
        /// <summary>How far the foot is out, from the folded knee, 0..1.</summary>
        public static float Reaches(float seconds) => Smooth(Knee - .03f, Out, seconds) * (1f - Smooth(Back, Folded, seconds));

        /// <summary>He jumps into it: how high he is off the ground, 0..1. Highest just before the foot lands.</summary>
        public static float Hop(float seconds)
        {
            float t = (seconds - Leaves) / (Lands - Leaves);
            return t <= 0f || t >= 1f ? 0f : 4f * t * (1f - t);
        }

        private static float Smooth(float from, float to, float t) { t = Math.Max(0f, Math.Min(1f, (t - from) / (to - from))); return t * t * (3f - 2f * t); }
    }
}
