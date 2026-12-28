using System;

namespace Game.Core
{
    /// <summary>The course of the last thrust into somebody who lies on the ground: the hands change to the grip of a knife, the sword goes up with the point down, waits for a breath, is driven in, stays, and is drawn out.</summary>
    public static class Finishing
    {
        /// <summary>Seconds: it is up, it goes down, it is in the ground.</summary>
        public const float Up = 1.45f, Falls = 1.75f, In = 1.90f;
        /// <summary>So long it takes to draw it out again.</summary>
        public const float Out = .6f, Back = .6f;
        /// <summary>The sword begins to go up; who need not turn his hands begins here.</summary>
        public const float Lifts = .85f;
        private const float Turns = .15f, Turned = .95f;
        /// <summary>It stays in him at least so long, and at most.</summary>
        public const float Least = .7f, Longest = 6f;

        /// <summary>How far the hands have changed to the grip of a knife.</summary>
        public static float Knife(float seconds) => Math.Max(0f, Math.Min(1f, (seconds - Turns) / (Turned - Turns)));

        /// <summary>How far the sword is on its way from before the belly to above him.</summary>
        public static float Lifted(float seconds) => Smooth((seconds - Lifts) / (Up - Lifts));

        /// <summary>How far the sword is raised, 1, or driven in, 0. Slow at first and then with all his weight.</summary>
        public static float Raised(float seconds)
        {
            if (seconds < Falls) return 1f;
            float t = Math.Min(1f, (seconds - Falls) / (In - Falls));
            return 1f - t * t;
        }

        /// <summary>How far it is out again, seconds after he began to draw it.</summary>
        public static float Drawn(float seconds) => Smooth(seconds / Out);

        /// <summary>How far he has gone back to holding it as before, once it is out.</summary>
        public static float Ended(float seconds) => Smooth((seconds - Out) / Back);

        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }
    }
}
