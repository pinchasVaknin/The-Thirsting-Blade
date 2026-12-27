using UnityEngine;

namespace Game
{
    /// <summary>Finds how a limb of two bones bends so that its end reaches a point.</summary>
    public static class TwoBone
    {
        // Neither an elbow nor a knee closes further than about 150 degrees: cosine of the 32 degrees that remain.
        private const float FullyBent = .848f;
        private const float SoftFrom = .97f, SoftRoom = .025f;

        /// <summary>Where the elbow or knee has to be; <paramref name="reached"/> is the target, or as far toward it as the limb goes. It never opens past straight.</summary>
        /// <param name="soft">Slows down before the limb is straight.</param>
        public static Vector3 Joint(Vector3 root, Vector3 middle, Vector3 end, Vector3 target, Vector3 hint, out Vector3 reached, bool soft = false)
        {
            float upper = Vector3.Distance(root, middle), lower = Vector3.Distance(middle, end);
            Vector3 line = target - root, direction = line.normalized;
            float length = line.magnitude, whole = upper + lower;
            // The last degrees of straightening cost almost no distance, so a knee would snap through them. A soft end lets it arrive.
            if (soft && length > whole * SoftFrom) length = whole * (SoftFrom + SoftRoom * (1f - Mathf.Exp((SoftFrom - length / whole) / SoftRoom)));
            float distance = Mathf.Clamp(length, Mathf.Sqrt(upper * upper + lower * lower - 2f * upper * lower * FullyBent), (upper + lower) * .995f);
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            reached = root + direction * distance;
            return root + direction * along + Vector3.ProjectOnPlane(hint, direction).normalized * aside;
        }
    }
}
