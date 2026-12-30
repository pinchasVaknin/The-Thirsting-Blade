using System;

namespace Game.Core
{
    /// <summary>
    /// The burning cut, which the sword itself teaches once it has woken: the right button kept down holds a cut back, the steel grows hot, and what is let go then goes deep.
    /// Whoever is struck while he holds it back loses it. It does not kill by itself, unless the other is near his end already.
    /// </summary>
    public static class Charging
    {
        /// <summary>The button is down so long that it is no feint any more, and the steel is hot, seconds.</summary>
        public const float Holds = .12f, Full = .6f;
        /// <summary>Let go after so long he means it: the cut waits until the steel is hot and goes off by itself.</summary>
        public const float Meant = .15f;
        /// <summary>The blade is where the cut will begin.</summary>
        public const float Raised = .26f;
        /// <summary>Breath: what the cut costs, and what each second costs in which he goes on holding it.</summary>
        public const float Costs = 20f, Tires = 6f;
        public const float Damage = 2.3f, Pressure = 2f;
        /// <summary>Whoever stops it with his blade reels so long.</summary>
        public const float Staggers = .75f;
        /// <summary>With no more life than this it can be his end; with more, this much is left to him.</summary>
        public const float NearEnd = .35f, Leaves = .12f;

        /// <summary>From where the blade reaches, metres between the two, and the longest step he takes to get there.</summary>
        public const float Reaches = 1.35f, Steps = 1.6f;
        /// <summary>The step into the empty air, when nobody is before him.</summary>
        public const float StepsAlone = .8f;
        /// <summary>A step and a half carries it: how far, so that nobody has to measure the distance by eye.</summary>
        public static float Step(float distance) => Math.Max(0f, Math.Min(Steps, distance - Reaches));

        /// <summary>How hot the steel is, 0..1: slowly at first.</summary>
        public static float Heat(float seconds)
        {
            float t = Math.Max(0f, Math.Min(1f, seconds / Full));
            return t * t * (3f - 2f * t);
        }

        /// <summary>What a burning cut takes from somebody.</summary>
        /// <param name="yieldsBelow">The share of life at which he gives up.</param>
        public static float Wound(float damage, float life, float most, float yieldsBelow)
        {
            if (life <= most * Math.Max(NearEnd, yieldsBelow + .12f)) return damage;
            return Math.Min(damage, life - most * Math.Max(Leaves, yieldsBelow + .03f));
        }
    }
}
