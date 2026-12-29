using System;

namespace Game.Core
{
    /// <summary>
    /// Over a fence with the hands on it: one hand when he comes running and it is low enough, otherwise both. The hands stay where they were put, the legs go past beside them.
    /// </summary>
    public sealed class Vaulting
    {
        /// <summary>What can be got over: metres it is high, seen from where he stands; how thick; how far he may stand before it; how far down it may go beyond.</summary>
        public const float Low = .5f, High = 1.3f, Thick = .75f, Before = 1.05f, Drop = 1.0f;
        /// <summary>One hand is enough up to this height, for whoever is at least so fast.</summary>
        public const float OneHandHigh = 1.05f, OneHandSpeed = 2.6f;
        /// <summary>Parts of the whole: the hands are on it, he is off the ground, the legs are over it, the right hand lets go so that they can pass, the left one lets go, the feet are down.</summary>
        public const float Holds = .22f, Leaves = .27f, Over = .47f, RightGoes = .32f, LeftGoes = .33f, Lands = .80f;

        public Vaulting(float height, float speed)
        {
            OneHand = height <= OneHandHigh && speed >= OneHandSpeed;
            Length = OneHand ? .92f : 1.25f + .25f * Math.Max(0f, height - .9f);
        }

        public static bool MayBeGotOver(float height, float thick, float drop) => height >= Low && height <= High && thick <= Thick && drop <= Drop;

        public bool OneHand { get; }
        /// <summary>Seconds.</summary>
        public float Length { get; }
        public float Progress { get; private set; }
        public bool IsOver => Progress >= 1f;

        public void Tick(float dt) => Progress = Math.Min(1f, Progress + dt / Length);

        /// <summary>How far along the way from where he began (0) to where he comes down (1); it begins and ends with the speeds given, in parts of the way for the whole length.</summary>
        public static float Along(float progress, float from, float to)
        {
            float t = Math.Max(0f, Math.Min(1f, progress)), t2 = t * t, t3 = t2 * t;
            return from * (t3 - 2f * t2 + t) + (3f * t2 - 2f * t3) + to * (t3 - t2);
        }

        /// <summary>How firmly each hand is on it, 0..1.</summary>
        public float Left => Hand(LeftGoes);
        public float Right => OneHand ? 0f : Hand(RightGoes);
        private float Hand(float goes) => Smooth(Holds * .35f, Holds, Progress) * (1f - Smooth(goes, goes + .12f, Progress));

        /// <summary>How much of standing and walking is gone.</summary>
        public float Weight => Smooth(0f, .16f, Progress) * (1f - Smooth(.86f, 1f, Progress));

        private static float Smooth(float from, float to, float t) { t = Math.Max(0f, Math.Min(1f, (t - from) / (to - from))); return t * t * (3f - 2f * t); }
    }
}
