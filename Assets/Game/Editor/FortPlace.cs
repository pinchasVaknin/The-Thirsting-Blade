using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The ruined fort as it stands on the land (<see cref="FortPlan"/>): its walls and gates, the hall and the keep above, what is left in the yards, and those who live there: the stable, the tavern, the tents. Who stands watch is put there by <see cref="FortGuards"/>; Raizo will sit in the keep.</summary>
    internal static class FortPlace
    {
        private static readonly Vector2[] Way = FortPlan.Way.Select(p => At(p.Right, p.Ahead)).ToArray();
        /// <summary>The hall and the keep, by their middles.</summary>
        private static readonly Vector2 Hall = new Vector2(2f, 166f), Keep = new Vector2(33f, 180f), Tavern = new Vector2(10f, 64f), Fire = new Vector2(33f, 52f), GreatFire = new Vector2(2f, 117f);
        /// <summary>Tents round the two fires: for everybody below, for those who have been with him longer above.</summary>
        private static readonly (string Tent, Vector2 At, Vector2 To)[] Tents =
        {
            ("FortTent", new Vector2(39.5f, 54.5f), Fire), ("FortTent", new Vector2(38.0f, 45.5f), Fire), ("FortTent", new Vector2(31.0f, 59.5f), Fire), ("FortTent", new Vector2(27.5f, 45.0f), Fire), ("FortTent", new Vector2(47.5f, 50.0f), Fire),
            ("FortTentGreat", new Vector2(-6.5f, 111.5f), GreatFire), ("FortTentGreat", new Vector2(9.5f, 110.5f), GreatFire)
        };
        private const float TavernYaw = 196f, Earth = .05f, Floor = .42f, Cushion = .055f;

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
            for (float x = -3f; x <= 3f; x += 3f) yield return Round(Tavern.x + x, Tavern.y, 3.4f);
            for (float x = -4f; x <= 4f; x += 2f) yield return Round(FortGuards.Stable.x + x, FortGuards.Stable.y + .6f, 2.9f);
            foreach ((string tent, Vector2 at, Vector2 _) in Tents) yield return Round(at.x, at.y, tent == "FortTent" ? 2.2f : 3.3f);
            yield return Round(Fire.x, Fire.y, 3f);
            yield return Round(GreatFire.x, GreatFire.y, 2.6f);
            foreach ((float right, float ahead, float yaw) in Ruins) { yield return Round(right, ahead, 4f); Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 3.4f; yield return Round(right + way.x, ahead + way.z, 3.4f); yield return Round(right - way.x, ahead - way.z, 3.4f); }
        }

        /// <summary>Houses of the soldiers, burnt down to their stones.</summary>
        private static readonly (float Right, float Ahead, float Yaw)[] Ruins = { (-62f, 34f, 90f), (-62f, 58f, 90f), (38f, 30f, 180f), (58f, 30f, 180f), (64f, 66f, 270f), (-56f, 168f, 90f), (-36f, 184f, 180f) };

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
            Set("Hitch", -39f, 20f, 60f, 2f);
            Set("WoodPile", 23.5f, 52.5f, 100f, 1.5f);
            foreach (Vector2 fire in new[] { Fire, GreatFire })
            {
                Set("CampFire", fire.x, fire.y, 10f, 2f);
                CampSite.Smoke(ground(fire.x, FortPlan.South + fire.y) + Vector3.up * .3f, null);
            }
            foreach ((string tent, Vector2 at, Vector2 to) in Tents) Set(tent, at.x, at.y, Mathf.Atan2(to.x - at.x, to.y - at.y) * Mathf.Rad2Deg, 3f);
            Set("WatchPost", FortGuards.Post.x, FortGuards.Post.y, 180f, 3f);
            Transform stable = Set("FortStable", FortGuards.Stable.x, FortGuards.Stable.y, 0f, 6f).transform, tavern = Set("FortTavern", Tavern.x, Tavern.y, TavernYaw, 6f).transform;
            for (int i = 0; i < 4; i++) // looking out over the rail
            {
                var horse = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/TiedHorse{i}.prefab"));
                horse.transform.SetPositionAndRotation(stable.TransformPoint(new Vector3((i - 1.5f) * 2.3f + .1f * (i % 2), .04f, -.05f - .12f * (i % 3))), stable.rotation * Quaternion.Euler(0f, 4f - 3f * i, 0f));
            }
            Settle(stable, tavern, ground);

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

        /// <summary>Those who live there and have no weapon: who pours, who keeps the horses, two who play and one who drinks. What they say: FortWords; when they run for cover: FortGuards.</summary>
        private static void Settle(Transform stable, Transform tavern, Func<float, float, Vector3> ground)
        {
            Transform all = new GameObject("People of the fort").transform;
            VillageSpot Spot(string name, Activity activity, Vector3 at, Quaternion looks, float softness = 0f, string called = null)
            {
                var spot = new GameObject($"{name} ({activity})").AddComponent<VillageSpot>();
                spot.transform.SetParent(all);
                spot.transform.SetPositionAndRotation(at, looks);
                Paths.Wire(spot, ("activity", activity), ("softness", softness));
                if (called != null) Paths.Wire(spot, ("called", called));
                return spot;
            }
            Quaternion To(Vector2 from, Vector2 to) => Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.y - from.y));
            VillageSpot Outside(string name, Activity activity, float right, float ahead, float toRight, float toAhead, string called = null) =>
                Spot(name, activity, ground(right, FortPlan.South + ahead), To(new Vector2(right, ahead), new Vector2(toRight, toAhead)), 0f, called);
            // As in make_fort.py: x along the front, y into the house.
            Vector3 In(Transform house, float x, float y, float height) => house.TransformPoint(new Vector3(-x, height, -y));
            Quaternion Looks(Transform house, float x, float y) => Quaternion.LookRotation(house.TransformDirection(new Vector3(-x, 0f, -y)));
            void Person(string prefab, string name, float pace, VillageSpot[] day, VillageSpot inside)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"), all);
                body.name = name;
                body.transform.SetPositionAndRotation(day[0].transform.position, day[0].transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", name), ("walkSpeed", pace), ("day", day.Cast<UnityEngine.Object>().ToArray()), ("story", new UnityEngine.Object[] { inside }));
            }
            // The bench stands behind the plank they drink at, and looks out over it to the yard.
            Transform Bench(float x, float y)
            {
                var bench = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/Bench.prefab"), all);
                bench.transform.SetPositionAndRotation(In(tavern, x, y, y > -2.7f ? Earth : 0f), tavern.rotation);
                if (y < -2.7f) { Vector3 at = bench.transform.position; bench.transform.position = ground(at.x, at.z); }
                return bench.transform;
            }
            Vector3 OnBench(Transform bench, float x) { Vector3 at = bench.TransformPoint(new Vector3(x, 0f, .57f)); at.y = bench.position.y; return at; }
            Transform within = Bench(-1.95f, -.62f), before = Bench(-1.9f, -3.55f);
            foreach ((Transform bench, float x) in new[] { (within, -.4f), (before, -.4f), (before, .4f) })
            {
                var seat = new GameObject("Seat (Bench)").AddComponent<Seat>();
                seat.transform.SetParent(all);
                seat.transform.SetPositionAndRotation(OnBench(bench, x), bench.rotation);
                Paths.Wire(seat, ("kind", SeatKind.Bench), ("softness", 0f));
            }

            Person("FortKeeper", FortWords.Keeper, 1.15f, new[] { Spot("Tavern", Activity.Stand, In(tavern, -1.55f, 1.55f, Earth), Looks(tavern, 0f, -1f)), Outside("Fort well", Activity.Stand, 14f, 44.4f, 14f, 46f), Spot("Tavern", Activity.Stand, In(tavern, -2.2f, 1.55f, Earth), Looks(tavern, .2f, -1f)) },
                Spot("Tavern", Activity.Stand, In(tavern, -1.9f, 1.55f, Earth), Looks(tavern, 0f, -1f), 0f, "inside"));
            Person("FortGroom", FortWords.Groom, .95f, new[] { Outside("Stable", Activity.Stand, -25.6f, 16.1f, -25.8f, 13f), Outside("Stable", Activity.Stand, -30.6f, 16.2f, -30.4f, 13f), Outside("Hay", Activity.Stand, -38.2f, 21.2f, -39f, 20f), Spot("Tavern bench", Activity.Bench, OnBench(before, -.4f), before.rotation) },
                Spot("Stable", Activity.Stand, ground(-34.4f, FortPlan.South + 12f), Quaternion.Euler(0f, 0f, 0f), 0f, "inside"));
            Person("FortGambler", FortWords.Player, 1.1f, new[] { Spot("Dice", Activity.Tea, In(tavern, 1.75f, -1.25f, Floor), Looks(tavern, 0f, 1f), Cushion), Outside("Fire", Activity.Rest, 34.9f, 53.3f, 33f, 52f), Spot("Dice", Activity.Tea, In(tavern, 1.75f, -1.25f, Floor), Looks(tavern, 0f, 1f), Cushion) },
                Spot("Tavern", Activity.Stand, In(tavern, 2.9f, .6f, Floor), Looks(tavern, -1f, -.4f), 0f, "inside"));
            Person("FortWinner", FortWords.Winner, 1.05f, new[] { Spot("Dice", Activity.Tea, In(tavern, 1.75f, .35f, Floor), Looks(tavern, 0f, -1f), Cushion) },
                Spot("Tavern", Activity.Stand, In(tavern, 2.2f, 1.5f, Floor), Looks(tavern, -.6f, -1f), 0f, "inside"));
            Person("FortDrinker", FortWords.Drinker, .8f, new[] { Spot("Tavern bench", Activity.Bench, OnBench(within, .4f), within.rotation), Outside("Fire", Activity.Rest, 31.2f, 50.9f, 33f, 52f) },
                Spot("Tavern", Activity.Stand, In(tavern, -3.1f, .3f, Earth), Looks(tavern, 1f, -.6f), 0f, "inside"));
        }

        private static float Away(float inside) => inside > 0f ? inside + 1f : -inside;
    }
}
