using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The narrow ways into the woods and the open places at their ends: the glade where mugwort grows, and the camp by the cart road.</summary>
    internal static class Trails
    {
        public static readonly Vector2 Glade = new Vector2(57f, 12f), Camp = new Vector2(-56f, -14f);
        public const float GladeWide = 8.5f, CampWide = 9.5f;

        /// <summary>From the street behind the field to the glade.</summary>
        public static readonly Vector2[] ToGlade = { new Vector2(22f, 37.6f), new Vector2(29f, 34.5f), new Vector2(34f, 32.5f), new Vector2(40.5f, 28f), new Vector2(43.5f, 23f), new Vector2(49.5f, 19f), new Vector2(54f, 14.5f) };
        /// <summary>From the clearing west into the woods.</summary>
        public static readonly Vector2[] CartRoad = { new Vector2(-3f, 6f), new Vector2(-9f, 4f), new Vector2(-15f, 2.5f), new Vector2(-21.5f, -1.5f), new Vector2(-28.5f, -3.5f), new Vector2(-35f, -8.5f), new Vector2(-42.5f, -9.5f), new Vector2(-49f, -12.5f), new Vector2(-54f, -13.5f) };

        /// <summary>From the last street of the village through the hills to the cedars, where <see cref="Game.Core.CedarRoad"/> goes on.</summary>
        public static readonly Vector2[] North = { new Vector2(-45f, 45.5f), new Vector2(-47.6f, 50f), new Vector2(-48.6f, 57f), new Vector2(-47.4f, 65f), new Vector2(-43f, 73f), new Vector2(-36.5f, 80.5f), new Vector2(-31.5f, 87f), new Vector2(-30f, 93f), new Vector2(-30f, 101f) };

        /// <summary>How far the point is from such a line.</summary>
        public static float Distance(Vector2[] line, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], along = line[i + 1] - a;
                best = Mathf.Min(best, (p - a - along * Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude)).magnitude);
            }
            return best;
        }

        /// <summary>How far to the nearest trail or open place; 0 on it.</summary>
        public static float Distance(float x, float z)
        {
            var p = new Vector2(x, z);
            float open = Mathf.Min(Vector2.Distance(p, Glade) - GladeWide, Vector2.Distance(p, Camp) - CampWide);
            return Mathf.Max(0f, Mathf.Min(open, Distance(ToGlade, p), Distance(CartRoad, p)));
        }

        /// <summary>How feet and wheels have worn the ground.</summary>
        public static float Worn(float x, float z, float ragged)
        {
            var p = new Vector2(x, z);
            float Line(Vector2[] line, float from, float to) => Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(from, to, Distance(line, p) + ragged * .7f));
            float camp = .85f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(4.5f, 9f, Vector2.Distance(p, Camp) + ragged * 2f));
            return Mathf.Max(camp, Mathf.Max(.85f * Line(ToGlade, .5f, 1.4f), .9f * Line(CartRoad, 1.0f, 2.0f)));
        }

        /// <summary>May something grow here that nobody walks through?</summary>
        public static bool IsOutside(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            return Distance(ToGlade, p) > 1.7f + margin * .2f && Distance(CartRoad, p) > 2.4f + margin * .2f && Vector2.Distance(p, Glade) > GladeWide + margin * .4f && Vector2.Distance(p, Camp) > CampWide + margin * .4f;
        }
    }
}
