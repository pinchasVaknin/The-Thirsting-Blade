using System;

namespace Game.Core
{
    /// <summary>What Ren does for an animal he had to kill (asked for by the user): he kneels, lays his hand on its brow, draws it down over the eye, stays a moment with his head bowed, and gets up.</summary>
    public static class LastService
    {
        public const float Length = 7.2f;
        /// <summary>Parts of the whole: he is down, the hand lies on the brow, the eye is shut, the hand leaves it, he begins to rise.</summary>
        public const float Down = .19f, Lays = .34f, Shut = .50f, Leaves = .74f, Rises = .80f;

        /// <summary>How far the hand has gone over the eye, 0..1.</summary>
        public static float Strokes(float progress) => Smooth(Lays, Shut, progress);
        public static float Weight(float progress) => Smooth(0f, Down, progress) * (1f - Smooth(Rises, 1f, progress));
        /// <summary>The hand covers the eye: only then may its picture change.</summary>
        public static bool IsShut(float progress) => progress > (Lays + Shut) * .5f;

        private static float Smooth(float from, float to, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }
}
