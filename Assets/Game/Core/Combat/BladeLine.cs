using System;

namespace Game.Core
{
    /// <summary>
    /// Where a cut comes from, or where a guard is held, as an angle seen by the acting fighter:
    /// 0 is above, 90 the right side, -90 the left side, 180 below. A thrust has no angle.
    /// A cut from my right therefore arrives on my opponent's left.
    /// </summary>
    public readonly struct BladeLine : IEquatable<BladeLine>
    {
        private BladeLine(float angle, bool thrust)
        {
            Angle = angle;
            IsThrust = thrust;
        }

        public float Angle { get; }
        public bool IsThrust { get; }

        public static BladeLine Overhead => At(0f);
        public static BladeLine Left => At(-90f);
        public static BladeLine Right => At(90f);
        public static BladeLine Low => At(180f);
        public static BladeLine Thrust => new BladeLine(0f, true);

        public static BladeLine At(float degrees) => new BladeLine(Wrap(degrees), false);

        /// <summary>The side a direction points to, x to the right and y up.</summary>
        public static BladeLine Towards(float x, float y) => At((float)(Math.Atan2(x, y) * 180d / Math.PI));

        /// <summary>Degrees between two lines, 0..180. A thrust is far from everything but another thrust.</summary>
        public static float Gap(BladeLine a, BladeLine b) =>
            a.IsThrust || b.IsThrust ? (a.IsThrust == b.IsThrust ? 0f : 180f) : Math.Abs(Wrap(a.Angle - b.Angle));

        /// <summary>This line turned toward another by at most the given angle.</summary>
        public BladeLine TurnedToward(BladeLine goal, float degrees)
        {
            float gap = Wrap(goal.Angle - Angle);
            return Math.Abs(gap) <= degrees ? goal : At(Angle + Math.Sign(gap) * degrees);
        }

        public bool Equals(BladeLine other) => IsThrust == other.IsThrust && Angle == other.Angle;
        public override bool Equals(object obj) => obj is BladeLine other && Equals(other);
        public override int GetHashCode() => IsThrust ? 1000 : Angle.GetHashCode();
        public static bool operator ==(BladeLine a, BladeLine b) => a.Equals(b);
        public static bool operator !=(BladeLine a, BladeLine b) => !a.Equals(b);
        public override string ToString() => IsThrust ? "Thrust" : $"{Angle:0}";

        private static float Wrap(float degrees)
        {
            degrees %= 360f;
            return degrees > 180f ? degrees - 360f : degrees <= -180f ? degrees + 360f : degrees;
        }
    }

    /// <summary>How lines of attack and defence meet.</summary>
    public static class BladeLines
    {
        /// <summary>A guard stops cuts arriving within this many degrees of where the blade is held.</summary>
        public const float GuardReach = 50f;
        private const float FlowReach = 65f;

        /// <summary>Where to hold the blade to meet a strike coming from <paramref name="strike"/>.</summary>
        public static BladeLine GuardAgainst(BladeLine strike) => strike.IsThrust ? BladeLine.Right : BladeLine.At(-strike.Angle);

        /// <summary>A blade held to either side also turns a thrust away; one held high or low leaves the body open to it.</summary>
        public static bool Covers(BladeLine guard, BladeLine strike)
        {
            if (strike.IsThrust) return Math.Abs(Math.Abs(guard.Angle) - 90f) <= GuardReach;
            return BladeLine.Gap(guard, GuardAgainst(strike)) <= GuardReach;
        }

        /// <summary>Where a cut leaves the blade: on the far side of where it began.</summary>
        public static BladeLine FlowsInto(BladeLine finished) => finished.IsThrust ? BladeLine.Overhead : BladeLine.At(finished.Angle + 180f);

        /// <summary>The next stroke starts about where the last one ended. A cut that ends low leaves the point ready to thrust.</summary>
        public static bool Continues(BladeLine finished, BladeLine next)
        {
            if (finished.IsThrust) return !next.IsThrust;
            if (next.IsThrust) return Math.Abs(finished.Angle) <= FlowReach;
            return BladeLine.Gap(FlowsInto(finished), next) <= FlowReach;
        }

        /// <summary>Two cuts thrown at the same moment into the same space meet in the middle.</summary>
        public static bool Collide(BladeLine a, BladeLine b) => !a.IsThrust && !b.IsThrust && BladeLine.Gap(b, GuardAgainst(a)) <= GuardReach;
    }
}
