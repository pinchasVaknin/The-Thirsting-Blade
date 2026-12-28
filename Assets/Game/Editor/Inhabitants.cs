using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Who lives in the village and where they spend their day, and the places where the story needs them (what they say: BlackClothWords). A place is given as in make_village.py: x along the front of a house, y into it.
    /// </summary>
    internal static class Inhabitants
    {
        private const float Floor = .42f, Earth = .05f, Cushion = .055f, Mattress = .10f;

        public static void Settle(System.Func<float, float, Vector3> ground, Vector3 clearing)
        {
            Transform all = new GameObject("People").transform;
            VillageSpot Spot(string name, Activity activity, Vector3 at, Quaternion looks, float softness, QuiltCover cover = null)
            {
                var spot = new GameObject($"{name} ({activity})").AddComponent<VillageSpot>();
                spot.transform.SetParent(all);
                spot.transform.SetPositionAndRotation(at, looks);
                Paths.Wire(spot, ("activity", activity), ("softness", softness));
                if (cover != null) { cover.transform.SetParent(spot.transform, true); Paths.Wire(spot, ("cover", cover)); }
                return spot;
            }
            VillageSpot Outside(string name, Activity activity, float x, float z, float yaw, float softness = 0f) => Spot(name, activity, ground(x, z), Quaternion.Euler(0f, yaw, 0f), softness);
            VillageSpot Inside(string house, Activity activity, float x, float y, Vector2 looks, float height = Floor, float softness = 0f)
            {
                Transform h = GameObject.Find(house).transform;
                Vector3 at = h.TransformPoint(new Vector3(-x, height, -y));
                Quaternion way = Quaternion.LookRotation(h.TransformDirection(new Vector3(-looks.x, 0f, -looks.y)));
                QuiltCover cover = null;
                if (activity == Activity.Sleep)
                {
                    cover = Object.Instantiate(Props.Load("Quilt")).GetComponent<QuiltCover>();
                    cover.transform.SetPositionAndRotation(at + Vector3.up * .012f, way);
                }
                return Spot(house, activity, at, way, softness, cover);
            }
            VillageSpot Hearth(string house, float x, float y, Vector2 fire) => Inside(house, Activity.Tea, x, y, (fire - new Vector2(x, y)).normalized, Floor, Cushion);

            VillageSpot Called(string name, VillageSpot spot) { Paths.Wire(spot, ("called", name)); return spot; }
            VillageSpot Before(string house, Activity activity, float x, float y, Vector2 looks)
            {
                Transform h = GameObject.Find(house).transform;
                Vector3 at = h.TransformPoint(new Vector3(-x, 0f, -y));
                return Spot(house, activity, ground(at.x, at.z), Quaternion.LookRotation(h.TransformDirection(new Vector3(-looks.x, 0f, -looks.y))), 0f);
            }
            // The boy sits where the rock is about as high as his seat and nearly level, his face to the clearing, his feet in the air.
            VillageSpot OnRock(Transform rock, Vector3 middle)
            {
                const float size = .69f, seat = .40f * size;
                Vector3 best = Vector3.zero; Quaternion way = Quaternion.identity; float worst = float.MaxValue;
                Vector3 road = ground(middle.x, middle.z + 13f) + Vector3.up * 1.7f; // from there he must be seen
                Physics.SyncTransforms();
                for (float turn = -70f; turn <= 70f; turn += 10f)
                for (float d = 0f; d < 1.6f; d += .08f)
                {
                    Vector3 to = middle + Vector3.forward * 5f - rock.position; // half to the man, half to the road from the village to.y = 0f;
                    Quaternion looks = Quaternion.LookRotation(to) * Quaternion.Euler(0f, turn, 0f);
                    Vector3 hips = rock.position + looks * Vector3.forward * d;
                    float low = float.MaxValue, high = float.MinValue;
                    foreach (Vector3 off in new[] { Vector3.zero, Vector3.forward * .12f, Vector3.back * .14f, Vector3.left * .13f, Vector3.right * .13f })
                    {
                        Vector3 p = hips + looks * off;
                        float top = Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 9f, Layers.Scenery) && hit.collider.transform.IsChildOf(rock) ? hit.point.y : ground(p.x, p.z).y;
                        low = Mathf.Min(low, top); high = Mathf.Max(high, top);
                    }
                    Vector3 front = hips + looks * Vector3.forward * .38f;
                    float height = high - ground(hips.x, hips.z).y, before = Physics.Raycast(front + Vector3.up * 6f, Vector3.down, out RaycastHit f, 9f, Layers.Scenery) ? f.point.y : 0f;
                    float bad = (high - low) * 4f + Mathf.Abs(height - .95f) * .6f + (Physics.Linecast(road, new Vector3(hips.x, high + .12f, hips.z), Layers.Scenery) ? 2f : 0f) + Mathf.Max(0f, before - (high - seat * .7f)) * 3f + Mathf.Abs(turn) * .002f + (height < .3f ? 9f : 0f);
                    if (bad >= worst) continue;
                    worst = bad; way = looks;
                    best = new Vector3(hips.x, high - .012f - seat, hips.z) + looks * Vector3.forward * (.58f * size);
                }
                Debug.Log($"The boy sits on the rock at {best}, how bad: {worst:0.00}");
                return Spot("Rock", Activity.Perch, best, way, 0f);
            }

            // The cushions round the hearths, the beds, and the ground outside.
            var middle = new Vector2(1.82f, 0f);
            VillageSpot minkaTea = Hearth("Minka", -.95f, .1f, Vector2.zero), minkaTeaToo = Hearth("Minka", .98f, .15f, Vector2.zero);
            VillageSpot cottageTea = Hearth("Cottage0", 1.92f, 1.05f, middle), oldTea = Hearth("Cottage1", 1.92f, 1.05f, middle);
            VillageSpot minkaBed = Inside("Minka", Activity.Sleep, 4.65f, -.95f, new Vector2(0f, -1f), Floor, Mattress);
            VillageSpot cottageBed = Inside("Cottage0", Activity.Sleep, 1.15f, 2.15f, new Vector2(1f, 0f), Floor, Mattress), oldBed = Inside("Cottage1", Activity.Sleep, 1.15f, 2.15f, new Vector2(1f, 0f), Floor, Mattress);
            VillageSpot[] furrows = { Outside("Field", Activity.Field, 7.5f, 26.97f, 0f), Outside("Field", Activity.Field, 11.4f, 25.95f, 0f), Outside("Field", Activity.Field, 14.2f, 29.01f, 0f), Outside("Field", Activity.Field, 9.3f, 29.01f, 180f) };
            VillageSpot maple = Outside("Maple", Activity.Rest, -3.2f, 49.0f, 215f), mapleToo = Outside("Maple", Activity.Rest, -4.4f, 50.1f, 200f), byTheGate = Outside("Gate", Activity.Rest, -11.0f, 40.2f, 70f);
            VillageSpot well = Outside("Well", Activity.Stand, -13.3f, 47.0f, 330f), west = Outside("Street", Activity.Stand, -34f, 46.4f, 100f), east = Outside("Street", Activity.Stand, 22f, 37.6f, 285f), square = Outside("Square", Activity.Stand, -7.3f, 45.2f, 250f), shop = Outside("Stall", Activity.Stand, -9.6f, 51.4f, 25f);
            VillageSpot anvil = Inside("Smithy", Activity.Forge, .15f, -.80f, new Vector2(0f, 1f), Earth);
            VillageSpot stall = Outside("Shop", Activity.Sell, -8.4f, 53.3f, 180f, .095f);

            // Where the player may sit down: cushions that nobody of the house uses, two benches, and the ground under the maple.
            void SeatAt(string name, SeatKind kind, Vector3 at, Quaternion looks, float softness = 0f)
            {
                var seat = new GameObject($"Seat ({name})").AddComponent<Seat>();
                seat.transform.SetParent(all);
                seat.transform.SetPositionAndRotation(at, looks);
                Paths.Wire(seat, ("kind", kind), ("softness", softness));
            }
            void CushionOf(string house, float x, float y, Vector2 looksAt)
            {
                Transform h = GameObject.Find(house).transform;
                Vector3 at = h.TransformPoint(new Vector3(-x, Floor, -y)), to = h.TransformPoint(new Vector3(-looksAt.x, Floor, -looksAt.y));
                SeatAt(house, SeatKind.Kneeling, at, Quaternion.LookRotation(to - at), Cushion);
            }
            CushionOf("Minka", .1f, -1.05f, Vector2.zero);
            CushionOf("Minka", 3.3f, .32f, new Vector2(3.3f, -1f));
            foreach (string cottage in new[] { "Cottage0", "Cottage1", "Cottage0 (2)" }) { CushionOf(cottage, .87f, .1f, middle); CushionOf(cottage, 2.80f, -.15f, middle); }
            SeatAt("Maple", SeatKind.CrossLegged, ground(-2.1f, 48.2f), Quaternion.Euler(0f, 235f, 0f));
            foreach (GameObject bench in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Where(o => o.name.StartsWith("Bench") && o.transform.parent == null))
                foreach (float x in new[] { -.4f, .4f }) SeatAt("Bench", SeatKind.Bench, OnBench(bench.transform, x), bench.transform.rotation);
            Vector3 OnBench(Transform bench, float x) { Vector3 p = bench.TransformPoint(new Vector3(x, 0f, .57f)); p.y = ground(p.x, p.z).y; return p; }

            void Person(string prefab, string otherwise, string name, float pace, VillageSpot[] day, params VillageSpot[] story)
            {
                bool made = System.IO.File.Exists($"{Paths.Prefabs}/{prefab}.prefab");
                var body = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{(made ? prefab : otherwise)}.prefab"), all);
                body.name = name;
                body.transform.SetPositionAndRotation(day[0].transform.position, day[0].transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", name), ("walkSpeed", pace), ("day", day.Cast<Object>().ToArray()), ("story", story.Cast<Object>().ToArray()));
            }
            Transform rock = GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None).First(o => o.name.StartsWith("Rock1") && Vector3.Distance(o.transform.position, clearing + new Vector3(-8.5f, 0f, 5f)) < 3f).transform;
            VillageSpot onTheRock = Called("rock", OnRock(rock, clearing));
            VillageSpot square2 = Called("square", Outside("Ume waits", Activity.Stand, -9.6f, 47.4f, 262f)), beside = Called("beside", Inside("Smithy", Activity.Stand, -1.15f, -1.25f, new Vector2(0f, -1f), Earth));
            VillageSpot home = Called("home", Outside("Sota is back", Activity.Stand, -10.6f, 46.2f, 200f)), morning = Called("morning", Before("Cottage0 (2)", Activity.Rest, .75f, -6.6f, new Vector2(-.45f, 1f)));
            Called("hearth", minkaTeaToo); Called("anvil", anvil); Called("furrow", furrows[0]); Called("well", well);

            // What they say is in BlackClothWords.
            Person("Merchant", "Farmer", "Jinbei", 1.1f, new[] { stall });
            Person("Farmer", "Farmer", "Gohei", .95f, new[] { furrows[0], furrows[1], minkaTea, minkaBed, furrows[2], maple });
            Person("Weaver", "Weaver", "Oyuki", 1.15f, new[] { well, cottageTea, square, furrows[3], cottageBed, east });
            Person("Smith", "Farmer", "Tetsuzo", 1.2f, new[] { anvil, west, byTheGate, oldBed }, beside);
            Person("Grandmother", "Weaver", "Ume", .75f, new[] { minkaTeaToo, mapleToo, oldTea, shop }, square2);
            if (System.IO.File.Exists($"{Paths.Prefabs}/Boy.prefab"))
                Person("Boy", "Boy", "Sota", 1.2f, new[] { Outside("Play", Activity.Play, -11.5f, 46.6f, 90f), Outside("Play", Activity.Play, -24f, 44.6f, 80f), Outside("Play", Activity.Play, -7.4f, 41.5f, 0f), Outside("Play", Activity.Play, 1f, 41.2f, 300f), Outside("Play", Activity.Play, -10.5f, 50.6f, 180f), Outside("Play", Activity.Play, -17.5f, 47.3f, 120f) }, onTheRock, home, morning);
        }
    }
}
