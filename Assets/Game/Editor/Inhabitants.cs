using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Who lives in the village, where they spend their day and what they say. A place is given as in make_village.py: x along the front of a house, y into it.
    /// </summary>
    internal static class Inhabitants
    {
        private const float Floor = .42f, Earth = .05f, Cushion = .055f, Mattress = .10f;

        public static void Settle(System.Func<float, float, Vector3> ground)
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
            foreach (string cottage in new[] { "Cottage0", "Cottage1" }) { CushionOf(cottage, .87f, .1f, middle); CushionOf(cottage, 2.80f, -.15f, middle); }
            SeatAt("Maple", SeatKind.CrossLegged, ground(-2.1f, 48.2f), Quaternion.Euler(0f, 235f, 0f));
            foreach (GameObject bench in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Where(o => o.name.StartsWith("Bench") && o.transform.parent == null))
                foreach (float x in new[] { -.4f, .4f }) SeatAt("Bench", SeatKind.Bench, OnBench(bench.transform, x), bench.transform.rotation);
            Vector3 OnBench(Transform bench, float x) { Vector3 p = bench.TransformPoint(new Vector3(x, 0f, .57f)); p.y = ground(p.x, p.z).y; return p; }

            void Person(string prefab, string otherwise, string name, float pace, string greeting, string farewell, string[] lines, params VillageSpot[] day)
            {
                bool made = System.IO.File.Exists($"{Paths.Prefabs}/{prefab}.prefab");
                var body = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{(made ? prefab : otherwise)}.prefab"), all);
                body.name = name;
                body.transform.SetPositionAndRotation(day[0].transform.position, day[0].transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", name), ("walkSpeed", pace), ("greeting", greeting), ("farewell", farewell), ("lines", lines), ("day", day.Cast<Object>().ToArray()));
            }
            Person("Merchant", "Farmer", "Jinbei", 1.1f, "Welcome, traveller! Come closer, looking costs nothing.", "Safe roads to you. My mat is always here.", new[]
            {
                "Jinbei is the name. Radishes, persimmons, tea bowls: if this valley makes it, I sell it.",
                "The persimmons are from the tree behind the storehouse. Sweet as a promise, and longer lasting.",
                "I am still counting my stock, so I cannot sell you anything today. Come back soon.",
                "You came past the clearing? There is a man with a sword there. He does not buy anything either."
            }, stall);
            Person("Farmer", "Farmer", "Gohei", .95f, "Hm? Ah. Good day to you.", "Well. The weeds will not wait.", new[]
            {
                "Forty years I have bent over this field. Now I stay bent without trying.",
                "Mind the rows when you walk. You step on a radish, you step on my supper."
            }, furrows[0], furrows[1], minkaTea, minkaBed, furrows[2], maple);
            Person("Weaver", "Weaver", "Oyuki", 1.15f, "Oh! A stranger. Welcome.", "Take care of that sleeve.", new[]
            {
                "I dye my own thread. This red is from madder root, it took three autumns to get it right.",
                "Your hakama has seen some road. Good cloth, though. It falls well."
            }, well, cottageTea, square, furrows[3], cottageBed, east);
            Person("Smith", "Farmer", "Tetsuzo", 1.2f, "Mind the sparks.", "Back to the fire.", new[]
            {
                "Hoes and sickles, mostly. Nobody here needs a sword. I hope it stays that way.",
                "Listen to the steel. When it rings clear, it is ready."
            }, anvil, west, byTheGate, oldBed);
            Person("Grandmother", "Weaver", "Ume", .75f, "Come in, come in. Mind your head.", "Do not be long. Tea does not like to wait.", new[]
            {
                "The kettle never leaves the fire in this house. Neither do I, if I can help it.",
                "I knew this path when it was only a deer track."
            }, minkaTeaToo, mapleToo, oldTea, shop);
            if (System.IO.File.Exists($"{Paths.Prefabs}/Boy.prefab"))
                Person("Boy", "Boy", "Sota", 1.2f, "Is that a real sword?", "Bet you cannot catch me!", new[]
                {
                    "I can run from the gate to the well before you count to twenty!",
                    "Grandmother says I must not go to the clearing. Did you go to the clearing?"
                }, Outside("Play", Activity.Play, -11.5f, 46.6f, 90f), Outside("Play", Activity.Play, -24f, 44.6f, 80f), Outside("Play", Activity.Play, -7.4f, 41.5f, 0f), Outside("Play", Activity.Play, 1f, 41.2f, 300f), Outside("Play", Activity.Play, -10.5f, 50.6f, 180f), Outside("Play", Activity.Play, -17.5f, 47.3f, 120f));
        }
    }
}
