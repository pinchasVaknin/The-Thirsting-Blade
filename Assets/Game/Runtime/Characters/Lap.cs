using UnityEngine;

namespace Game
{
    /// <summary>
    /// The outline of folded legs under a skirt, seen from above: how far it goes from its middle to the front, the back and the sides, and how high it is there.
    /// Somebody who sits spreads the skirt over the legs and tucks the hem under; cloth that is only let fall onto them crumples.
    /// </summary>
    public struct Lap
    {
        public float Middle, Front, Back, Side, HighFront, HighBack, HighSide, Round;
        /// <summary>How high the seat is. Before it the skirt hangs down over the shins, elsewhere it ends on it.</summary>
        public float Bench;

        public static readonly Lap Kneeling = new Lap { Middle = -.03f, Front = .435f, Back = .40f, Side = .275f, HighFront = .165f, HighBack = .10f, HighSide = .17f, Round = 3.2f };
        public static readonly Lap CrossLegged = new Lap { Middle = -.02f, Front = .45f, Back = .30f, Side = .47f, HighFront = .14f, HighBack = .10f, HighSide = .19f, Round = 2.5f };
        public static readonly Lap OnABench = new Lap { Middle = -.55f, Front = .49f, Back = .20f, Side = .27f, HighFront = .575f, HighBack = .50f, HighSide = .51f, Round = 3.2f, Bench = .40f };

        public static Lap Of(Game.Core.SeatKind kind) => kind == Game.Core.SeatKind.Bench ? OnABench : kind == Game.Core.SeatKind.CrossLegged ? CrossLegged : Kneeling;

        /// <summary>A place on the skirt.</summary>
        /// <param name="belt">Where this thread leaves the belt, seen from the ground under the body.</param>
        /// <param name="way">Which way it hangs from there, on the ground.</param>
        /// <param name="along">Metres of cloth from the belt.</param>
        /// <param name="lies">It lies on the legs, rather than hanging down or being tucked under.</param>
        public Vector3 Point(Vector3 belt, Vector2 way, float along, float raised, out bool lies)
        {
            float x = Mathf.Abs(way.x), z = Mathf.Abs(way.y), ahead = way.y * way.y;
            float far = 1f / Mathf.Pow(Mathf.Pow(x / Side, Round) + Mathf.Pow(z / (way.y > 0f ? Front : Back), Round), 1f / Round);
            float high = Mathf.Lerp(HighSide, way.y > 0f ? HighFront : HighBack, ahead) + raised;
            var edge = new Vector3(way.x * far, high, Middle + way.y * far);
            Vector3 slope = edge - belt;
            float lap = slope.magnitude, down = high - .012f - Bench * (1f - Mathf.SmoothStep(0f, 1f, (way.y - .15f) / .35f));
            lies = along < lap;
            if (lies)
            {
                float t = along / lap;
                return belt + slope * t + Vector3.up * (.035f * Mathf.Sin(t * Mathf.PI));
            }
            along -= lap;
            // Over the knee and down, leaning out a little; what is left goes under the legs.
            if (along < down) return edge + new Vector3(way.x, 0f, way.y) * (.03f * Mathf.Sin(along / down * Mathf.PI * .5f)) + Vector3.down * along;
            along = Mathf.Min(along - down, far * .8f) * (Bench > 0f && way.y > 0f ? .15f : 1f); // before a bench nothing is tucked under
            return edge + new Vector3(way.x, 0f, way.y) * (.03f - along) + Vector3.down * down;
        }
    }
}
