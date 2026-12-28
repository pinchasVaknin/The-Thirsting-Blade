using System;

namespace Game.Core
{
    /// <summary>A man who cannot walk is dragged backwards by the armpits: his hips follow whoever pulls like a trailer, and the feet of the one who pulls go backwards step by step.</summary>
    public static class Hauling
    {
        /// <summary>From the feet of the one who pulls to the hips of the one who is pulled, metres.</summary>
        public const float Reach = .80f;
        /// <summary>Metres of two steps backwards, short under such a weight.</summary>
        public const float Stride = .62f;
        private const float Behind = -.17f, High = .06f;

        /// <summary>The hips stay at <see cref="Reach"/> from the one who pulls, on the side where they were.</summary>
        public static void Follow(float pullerX, float pullerZ, ref float hipsX, ref float hipsZ)
        {
            float x = hipsX - pullerX, z = hipsZ - pullerZ, far = (float)Math.Sqrt(x * x + z * z);
            if (far < .001f) { hipsZ = pullerZ + Reach; return; }
            (hipsX, hipsZ) = (pullerX + x / far * Reach, pullerZ + z / far * Reach);
        }

        /// <summary>Where a foot is after so many metres backwards: how far ahead of him, and how high. On the ground it stays where it is.</summary>
        public static void Foot(int foot, float walked, out float ahead, out float lifted)
        {
            float t = walked / Stride + foot * .5f;
            t -= (float)Math.Floor(t);
            if (t < .5f) { (ahead, lifted) = (Behind + Stride * t, 0f); return; }
            float s = (t - .5f) * 2f, eased = s * s * (3f - 2f * s);
            (ahead, lifted) = (Behind + Stride * .5f * (1f - eased), High * (float)Math.Sin(Math.PI * s));
        }

        /// <summary>He pulls in heaves, once with every step: 1 on the average.</summary>
        public static float Heave(float walked) => 1f + .35f * (float)Math.Sin(walked / Stride * 4.0 * Math.PI);
    }
}
