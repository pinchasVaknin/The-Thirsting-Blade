using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The ruined fort as it stands on the land (<see cref="FortPlan"/>): its walls and gates, the hall and the keep above, and what is left in the yards. Who lives there comes later.</summary>
    internal static class FortPlace
    {
        private static readonly Vector2[] Way = FortPlan.Way.Select(p => At(p.Right, p.Ahead)).ToArray();
        /// <summary>The hall and the keep, by their middles.</summary>
        private static readonly Vector2 Hall = new Vector2(2f, 166f), Keep = new Vector2(33f, 180f);

        public static Vector2 At(float right, float ahead) => new Vector2(right, FortPlan.South + ahead);

        /// <summary>The land there.</summary>
        /// <param name="yard">How high the lowest yard lies.</param>
        public static float Land(Vector2 p, float h, float yard)
        {
            float right = p.x, ahead = p.y - FortPlan.South;
            if (FortPlan.Outside(right, ahead) > 50f) return h;
            float uneven = FortPlan.Lower.Inside(right, ahead) > 3f ? (Mathf.PerlinNoise(p.x * .13f, p.y * .13f) - .5f) * .16f : 0f;
            return yard + FortPlan.Height(right, ahead, h - yard) + uneven;
        }

        /// <summary>How open it is: 1 in the yards and before the gate, 0 in the wood.</summary>
        public static float Light(Vector2 p) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FortPlan.Bank, FortPlan.Bank + 9f, FortPlan.Outside(p.x, p.y - FortPlan.South)));

        /// <summary>How much bare earth shows: on the way, in the moat, and in patches where feet and fire have been.</summary>
        public static float Trodden(Vector2 p, float ragged)
        {
            float far = FortPlan.Outside(p.x, p.y - FortPlan.South);
            if (far > FortPlan.Bank) return 0f;
            float way = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 4.2f, Trails.Distance(Way, p) + ragged)), patch = .75f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.56f, .72f, Mathf.PerlinNoise(p.x * .06f + 11f, p.y * .06f + 37f)));
            return Mathf.Max(far > 0f ? .55f : patch, way);
        }

        /// <summary>No tree of the wood within, on the banks of the moat, or before the front: it is to be seen from the road.</summary>
        public static bool IsOpen(Vector2 p, float margin)
        {
            float ahead = p.y - FortPlan.South;
            return FortPlan.Outside(p.x, ahead) > FortPlan.Bank + margin && !(ahead < 0f && ahead > -46f && Mathf.Abs(p.x - FortPlan.Gate) < 20f - ahead * .9f);
        }

        /// <summary>Where a floor lies: no grass.</summary>
        public static IEnumerable<Vector3> Floors()
        {
            Vector3 Round(float right, float ahead, float far) => new Vector3(right, FortPlan.South + ahead, far);
            for (float x = -8f; x <= 8f; x += 4f) for (float z = -3f; z <= 3f; z += 3f) yield return Round(Hall.x + x, Hall.y + z, 5f);
            yield return Round(Keep.x, Keep.y, 11f);
            foreach ((float right, float ahead, float yaw) in Ruins) { yield return Round(right, ahead, 4f); Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 3.4f; yield return Round(right + way.x, ahead + way.z, 3.4f); yield return Round(right - way.x, ahead - way.z, 3.4f); }
        }

        /// <summary>Houses of the soldiers, burnt down to their stones.</summary>
        private static readonly (float Right, float Ahead, float Yaw)[] Ruins = { (-62f, 34f, 90f), (-62f, 58f, 90f), (38f, 30f, 180f), (58f, 30f, 180f), (64f, 66f, 270f), (20f, 72f, 180f), (-56f, 168f, 90f), (-36f, 184f, 180f) };

        public static void Place(Func<float, bool> holds, Func<string, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            if (!holds(FortPlan.South + 1f)) return;
            float yard = CedarRegion.Yard;
            GameObject Set(string thing, float right, float ahead, float yaw, float room, float size = 1f)
            {
                Vector2 at = At(right, ahead);
                GameObject one = put(thing, at.x, at.y, yaw, room);
                one.transform.localScale = Vector3.one * size;
                return one;
            }
            foreach (FortPiece p in FortPlan.Walls())
            {
                Transform one = Set(p.Model, p.Right, p.Ahead, p.Yaw, 3f).transform;
                one.position = new Vector3(one.position.x, yard + p.High, one.position.z);
            }
            void Level(string thing, Vector2 at, float yaw, float room)
            {
                Transform one = Set(thing, at.x, at.y, yaw, room).transform;
                one.position = new Vector3(one.position.x, yard + FortPlan.Upper.High, one.position.z);
            }
            Level("FortHall", Hall, 180f, 12f);
            Level("FortKeep", Keep, 180f, 12f);
            foreach ((float right, float ahead, float yaw) in Ruins) Set("FortRuin", right, ahead, yaw, 6f);

            // What his men use: along the way, and where the roads of the yards meet.
            foreach ((float right, float ahead) in new[] { (FortPlan.Gate - 7f, -12f), (FortPlan.Gate + 7f, -12f), (-50.5f, 91f), (-37.5f, 91f), (37.5f, 125f), (50.5f, 125f), (-11.5f, 158f), (15.5f, 158f) }) Set("FortBanner", right, ahead, 180f, 1f);
            foreach ((float right, float ahead) in new[] { (FortPlan.Gate - 4.6f, 9f), (FortPlan.Gate + 4.6f, 9f), (-49.5f, 126f), (38.5f, 158f), (49f, 158f), (-8f, 156.5f), (11f, 156.5f) })
            {
                Set("FireBasket", right, ahead, right * 31f, 1.2f);
                CampSite.Smoke(ground(right, FortPlan.South + ahead) + Vector3.up * .9f, null);
            }
            Set("Storehouse", -58f, 142f, 90f, 5f);
            Set("Well", 14f, 46f, 20f, 2f);
            Set("Cart", -24f, 24f, 130f, 2f);
            Set("StolenGoods", -50.5f, 146f, 75f, 2f);
            Set("StolenRice", -50.5f, 138f, 90f, 1.5f);
            Set("StolenRice", 18.5f, 161f, 200f, 1.5f);
            Set("TradeGoods", -20f, 27.5f, 200f, 2f);
            Set("Hitch", -72f, 18f, 90f, 2f);
            Set("WoodPile", 24f, 50f, 160f, 1.5f);
            Set("CampFire", 32f, 52f, 10f, 2f);
            CampSite.Smoke(ground(32f, FortPlan.South + 52f) + Vector3.up * .3f, null);
            Set("CampBed", 36.5f, 55f, 240f, 1.5f);
            Set("CampBed", 36f, 49f, 300f, 1.5f);

            // Twenty years of nobody sweeping: trees have come up in the yards.
            Set("RedMaple0", 24f, 12f, 30f, 3f, 1.25f);
            Set("RedMaple2", -52f, 82f, 130f, 3f, 1.1f);
            Set("RedMaple1", 46f, 82f, 250f, 3f, 1.3f);
            Set("BlackPine1", -80f, 84f, 10f, 3f, 1.15f);
            Set("BlackPine0", 80f, 46f, 80f, 3f, 1.2f);
            Set("BlackPine2", 82f, 150f, 200f, 3f, 1.1f);
            Set("BlackPine0", -82f, 180f, 300f, 3f, 1.2f);
            Set("RedMaple0", 62f, 116f, 300f, 3f, 1.1f);
            Set("RedMaple2", -10f, 186f, 60f, 3f, 1.35f);
            Set("BlackPine2", 64f, 190f, 20f, 3f);
            UnityEngine.Random.InitState(77);
            string[] low = { "WoodFern0", "WoodFern1", "Bush", "Rock0", "Rock2", "WoodFern1" };
            for (int i = 0, tries = 0; i < 90 && tries < 2000; tries++)
            {
                float right = UnityEngine.Random.Range(-88f, 88f), ahead = UnityEngine.Random.Range(4f, 212f);
                Vector2 at = At(right, ahead);
                // They keep to the foot of the walls, where nobody treads.
                float edge = Mathf.Min(Mathf.Abs(FortPlan.Lower.Inside(right, ahead)), Mathf.Min(Away(FortPlan.Middle.Inside(right, ahead)), Away(FortPlan.Upper.Inside(right, ahead))));
                if (edge < 2.4f || edge > 7f || Trails.Distance(Way, at) < 5f || !CedarRegion.IsFree(at.x, at.y, 1.6f)) continue;
                Set(low[i % low.Length], right, ahead, UnityEngine.Random.Range(0f, 360f), 1.2f, UnityEngine.Random.Range(.7f, 1.15f) * (low[i % low.Length].StartsWith("Rock") ? .5f : 1f));
                i++;
            }
        }

        private static float Away(float inside) => inside > 0f ? inside + 1f : -inside;
    }
}
