using System;

namespace Game.Core
{
    /// <summary>The course of the sword drinking a man it has killed: threads of his blood come through the air, go into the cracks, and the steel glows and beats once.</summary>
    public static class Drinking
    {
        public const float Length = 4.6f;
        /// <summary>He has fallen, and his blood rises.</summary>
        public const float Rises = .8f;
        /// <summary>It beats like a heart.</summary>
        public const float Beats = 3.45f;

        /// <summary>How far the threads have come, and how far their ends have come after them.</summary>
        public static float Head(float seconds) => Part(Rises, 2.2f, seconds);
        public static float Tail(float seconds) => Part(2.1f, 3.5f, seconds);
        /// <summary>What is gone of the blood under him.</summary>
        public static float Drained(float seconds) => Smooth(Part(1.1f, 3.2f, seconds));
        /// <summary>What has gone into the cracks of the blood on the blade.</summary>
        public static float Drunk(float seconds) => Part(2.1f, 3.8f, seconds);
        public static float Glow(float seconds)
        {
            float beat = seconds - Beats;
            return .55f * Smooth(Part(1.9f, 3.1f, seconds)) * (1f - Smooth(Part(3.6f, Length, seconds)))
                + 1.1f * (float)Math.Exp(-Math.Pow((beat - .07f) / .10f, 2)) + .8f * (float)Math.Exp(-Math.Pow((beat - .34f) / .13f, 2));
        }

        private static float Part(float from, float to, float t) => Math.Max(0f, Math.Min(1f, (t - from) / (to - from)));
        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
