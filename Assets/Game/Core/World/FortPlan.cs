using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>A length of wall, a corner or what stands on it: where, which way its face looks (0 is north), and how high its foot is over the lowest yard.</summary>
    public readonly struct FortPiece
    {
        public readonly string Model;
        public readonly float Right, Ahead, Yaw, High;

        public FortPiece(string model, float right, float ahead, float yaw, float high) => (Model, Right, Ahead, Yaw, High) = (model, right, ahead, yaw, high);
    }

    /// <summary>
    /// The plan of the ruined fort at the end of the cedar road: three yards, one above the other, each held by walls of stone, the lowest with a dry moat round it. The way up goes to and fro, as in every fort: through the
    /// great gate, left up the first ramp, right up the second. Places are metres to the right of its middle and ahead of its front wall. The land, the walls, the map and the tests all read it here.
    /// </summary>
    public static class FortPlan
    {
        /// <summary>Where its front stands on the land, and the middle of the great gate.</summary>
        public const float South = 1330f, Gate = -4f;
        /// <summary>A length of wall; from one yard to the next; how far the stone stands over the yard it holds; how deep the moat is and how far its floor and its outer bank reach.</summary>
        public const float Long = 8f, Step = 5f, Brim = .6f, Moat = 3.6f, Floor = 5.5f, Bank = 13f;

        /// <summary>A yard: its edges where the stone ends above, and the ramp that leads up to it, cut into its front.</summary>
        public readonly struct Yard
        {
            public readonly float Left, Right, Front, Back, High, RampLeft, RampFrom, RampTo;

            public Yard(float left, float right, float front, float back, float high, float rampLeft, float rampFrom, float rampTo) =>
                (Left, Right, Front, Back, High, RampLeft, RampFrom, RampTo) = (left, right, front, back, high, rampLeft, rampFrom, rampTo);

            public float RampRight => RampLeft + Long;
            public float RampMiddle => RampLeft + Long * .5f;
            /// <summary>Metres from its edge: more than 0 inside.</summary>
            public float Inside(float right, float ahead) => Math.Min(Math.Min(right - Left, Right - right), Math.Min(ahead - Front, Back - ahead));
        }

        public static readonly Yard Lower = new Yard(-92f, 92f, 0f, 216f, 0f, 0f, 0f, 0f), Middle = new Yard(-72f, 72f, 104f, 200f, Step, -48f, 96f, 120f), Upper = new Yard(-16f, 56f, 136f, 192f, Step * 2f, 40f, 128f, 152f);

        /// <summary>The way from the road to the hall, trodden by everybody.</summary>
        public static readonly (float Right, float Ahead)[] Way =
        {
            (Gate, -14f), (Gate, 12f), (-14f, 36f), (-34f, 66f), (-44f, 90f), (-44f, 122f), (-34f, 126f), (-10f, 122f), (24f, 118f), (40f, 121f), (44f, 128f), (44f, 153f), (34f, 156f), (14f, 154f), (4f, 158f)
        };

        private static float Smooth(float from, float to, float x) { float t = Math.Max(0f, Math.Min(1f, (x - from) / (to - from))); return t * t * (3f - 2f * t); }
        private static float Between(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Metres outside the front wall and the others; 0 within.</summary>
        public static float Outside(float right, float ahead)
        {
            float x = Math.Max(0f, Math.Abs(right) - Lower.Right), z = Math.Max(0f, Math.Max(-ahead, ahead - Lower.Back));
            return (float)Math.Sqrt(x * x + z * z);
        }

        /// <summary>How high the earth is over the lowest yard.</summary>
        /// <param name="wild">How high the land would be here without the fort.</param>
        public static float Height(float right, float ahead, float wild)
        {
            float far = Outside(right, ahead);
            // The earth falls away behind the stone, never before it.
            float yard = Yards(right, ahead), edge = Lower.Inside(right, ahead), side = Math.Abs(right - Gate);
            if (far <= 0f && edge > 1.3f) return yard;
            float rim = Between(0f, wild, Smooth(Bank + 2f, Bank + 34f, far)), ditch = far > 0f ? Between(-Moat, rim, Smooth(Floor, Bank, far)) : Between(-Moat, 0f, Smooth(.1f, 1.25f, edge));
            // Before the gate the moat was never dug.
            return ahead < 20f ? Between(rim, ditch, Smooth(3.6f, 8.2f, side)) : ditch;
        }

        private static float Yards(float right, float ahead)
        {
            float h = 0f;
            foreach (Yard yard in new[] { Middle, Upper })
            {
                float below = yard.High - Step, inside = yard.Inside(right, ahead), beside = Math.Max(yard.RampLeft - right, right - yard.RampRight), climbs = Between(below, yard.High, Math.Max(0f, Math.Min(1f, (ahead - yard.RampFrom) / (yard.RampTo - yard.RampFrom))));
                bool near = ahead > yard.RampFrom && ahead < yard.RampTo && beside < 4f;
                if (near && ahead < yard.Front) { h = Between(climbs, h, Smooth(-.2f, 3f, beside)); continue; } // where it begins, before the wall
                if (inside <= 0f && !near) continue;
                if (near) { h = beside <= 0f ? climbs : Between(climbs, yard.High, Smooth(.1f, 1.2f, Math.Min(beside, inside))); continue; }
                h = Between(below, yard.High, Smooth(.1f, 1.2f, inside));
            }
            return h;
        }

        /// <summary>Everything of the walls, the gates and the towers.</summary>
        public static IReadOnlyList<FortPiece> Walls()
        {
            var all = new List<FortPiece>();
            int count = 0;
            // What stands on a length of stone: whole, broken, burnt or nothing, never twice the same way side by side.
            string[] on = { "FortWall", "FortWall", "FortWallBroken", "FortWall", "FortWallBurnt", "FortWall", null, "FortWallBroken", "FortWall", "FortWall", "FortWallBurnt" };
            void Stone(float right, float ahead, float yaw, float top, bool whole = false)
            {
                all.Add(new FortPiece("FortStone", right, ahead, yaw, top));
                string wall = whole ? "FortWall" : on[count++ * 7 % on.Length];
                if (wall != null) all.Add(new FortPiece(wall, right, ahead, yaw, top));
            }
            // A corner has two legs of a full length; the first looks along its yaw, the second 90 degrees further.
            void Corner(float right, float ahead, float yaw, float top, string first, string second)
            {
                all.Add(new FortPiece("FortCorner", right, ahead, yaw, top));
                (float x, float z) = Way_(yaw);
                if (first != null) all.Add(new FortPiece(first, right - z * Long * .5f, ahead + x * Long * .5f, yaw, top));
                if (second != null) all.Add(new FortPiece(second, right - x * Long * .5f, ahead - z * Long * .5f, yaw + 90f, top));
            }
            void Round(Yard yard, Func<float, bool> gap, string[] towers)
            {
                float top = yard.High + Brim;
                (float right, float ahead, float yaw)[] corners = { (yard.Left, yard.Front, 180f), (yard.Right, yard.Front, 90f), (yard.Right, yard.Back, 0f), (yard.Left, yard.Back, 270f) };
                for (int i = 0; i < 4; i++)
                {
                    string wall = towers[i] == null ? "FortWall" : null;
                    Corner(corners[i].right, corners[i].ahead, corners[i].yaw, top, wall, wall);
                    if (towers[i] != null) all.Add(new FortPiece(towers[i], corners[i].right + (corners[i].right == yard.Left ? 3.7f : -3.7f), corners[i].ahead + (corners[i].ahead == yard.Front ? 3.7f : -3.7f), 180f, top));
                }
                for (float x = yard.Left + Long * 1.5f; x < yard.Right - Long; x += Long)
                {
                    if (!gap(x)) Stone(x, yard.Front, 180f, top, gap(x - Long) || gap(x + Long));
                    Stone(x, yard.Back, 0f, top);
                }
                for (float z = yard.Front + Long * 1.5f; z < yard.Back - Long; z += Long)
                {
                    Stone(yard.Left, z, 270f, top);
                    Stone(yard.Right, z, 90f, top);
                }
                if (yard.High <= 0f) return;
                // The ramp: two corners where it cuts into the front, a length of stone behind each, a gate where it arrives.
                Corner(yard.RampLeft, yard.Front, 90f, top, "FortWall", "FortWall");
                Corner(yard.RampRight, yard.Front, 180f, top, "FortWall", "FortWall");
                all.Add(new FortPiece("FortStone", yard.RampLeft, yard.Front + Long * 1.5f, 90f, top));
                all.Add(new FortPiece("FortStone", yard.RampRight, yard.Front + Long * 1.5f, 270f, top));
                all.Add(new FortPiece("FortInnerGate", yard.RampMiddle, yard.RampTo + 1.4f, 180f, yard.High));
            }
            Round(Lower, x => Math.Abs(x - Gate) < Long, new[] { "FortTower", "FortTowerBurnt", "FortTowerBurnt", "FortTower" });
            Round(Middle, x => Math.Abs(x - Middle.RampMiddle) < Long * 1.2f, new[] { "FortTower", null, null, "FortTowerBurnt" });
            Round(Upper, x => Math.Abs(x - Upper.RampMiddle) < Long * 1.2f, new[] { "FortTowerBurnt", null, null, null });
            all.Add(new FortPiece("FortGate", Gate, 0f, 180f, 0f));
            return all;
        }

        private static (float X, float Z) Way_(float yaw) => ((float)Math.Round(Math.Sin(yaw * Math.PI / 180.0)), (float)Math.Round(Math.Cos(yaw * Math.PI / 180.0)));
    }
}
