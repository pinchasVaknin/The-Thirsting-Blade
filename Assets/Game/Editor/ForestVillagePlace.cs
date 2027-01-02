using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// What stands in the village in the forest and who lives there: four houses of boards round a wide open place, with much room between them. Metres to the right of the road and ahead of the middle
    /// (<see cref="CedarRoad.AtVillage"/>); turned 0 looks along the road to the north, 90 to the right. What the people say: ForestWords; how they take it that Ren comes: ForestFolk.
    /// </summary>
    internal static class ForestVillagePlace
    {
        private const float Earth = .05f, Floor = .42f, Cushion = .055f;

        private const string Hall = "ForestHall", OkikusHouse = "The house of Okiku", YasukesHouse = "The house of Yasuke", KiyosHouse = "The house of Kiyo";

        // What it is called here, prefab, right, ahead, turned, room round it.
        private static readonly (string Name, string Thing, float Right, float Ahead, float Turned, float Room)[] Things =
        {
            (Hall, Hall, -16.5f, 8f, 90f, 5.5f), (OkikusHouse, "ForestHouse0", 16.5f, -6f, -90f, 4.5f), (YasukesHouse, "ForestHouse1", 18.5f, 18f, -114f, 4.5f), (KiyosHouse, "ForestHouse0", -17f, -14f, 70f, 4.5f),
            (null, "Well", 7f, -1f, 0f, 2.4f), (null, "ShingleBlock", 12.5f, 10.5f, 90f, 2.4f), (null, "SawPlace", 24f, 8f, -62f, 3.6f), (null, "WoodPile", 27.5f, 1f, 84f, 2f), (null, "WoodPile", -24.5f, 15.5f, 68f, 2f),
            (null, "MushroomLogs", -26.5f, -3.5f, 76f, 2.6f), (null, "MushroomLogs", -27f, 1.8f, 84f, 2.6f), (null, "Cart", -13f, 20.5f, 24f, 2.6f),
            (null, "WheelSign", -1.6f, -37.5f, 172f, 1.2f), (null, "WheelSign", 11.6f, 37.5f, 8f, 1.2f), (null, "RedMaple1", -8.6f, -5.4f, 30f, 3f), (null, "RedMaple2", 10.5f, 25f, 200f, 3f),
            (null, "Crops", 10f, -19f, 0f, 2.2f), (null, "Crops", 14f, -19f, 0f, 2.2f), (null, "Crops", 10f, -20.02f, 0f, 2.2f), (null, "Crops", 14f, -20.02f, 0f, 2.2f), (null, "Crops", 10f, -21.04f, 0f, 2.2f), (null, "Crops", 14f, -21.04f, 0f, 2.2f),
            (RidersBench, "Bench", -8.6f, 13.5f, 90f, 1.6f), (BlindBench, "Bench", -13.2f, -15.9f, 70f, 1.6f),
            (null, "Bush", 21.5f, -11f, 40f, 1f), (null, "WoodFern1", 12.5f, -11.5f, 10f, .8f), (null, "WoodFern0", -21f, -8.4f, 90f, .8f), (null, "Bush", -21.5f, 14f, 200f, 1f), (null, "WoodFern1", 21.5f, 22.5f, 60f, .8f), (null, "WoodFern0", -20.5f, -19f, 140f, .8f)
        };
        private const string RidersBench = "Bench of Shinpachi", BlindBench = "Bench of Kiyo";

        private static Vector2 At(float right, float ahead) { (float x, float z) = CedarRoad.AtVillage(right, ahead); return new Vector2(x, z); }
        private static Vector2 Direction(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// <summary>No grass under a roof, nor where people work and stand.</summary>
        public static IEnumerable<Vector3> Floors()
        {
            foreach ((string name, string thing, float right, float ahead, float _, float _) in Things)
            {
                float wide = name == Hall ? 4.7f : thing.StartsWith("ForestHouse") ? 3.7f : thing == "Well" ? 2.2f : thing == "ShingleBlock" ? 2.3f : thing == "SawPlace" ? 2.8f : thing == "Crops" ? 1.9f : name != null ? 1.5f : 0f;
                Vector2 at = At(right, ahead);
                if (wide > 0f) yield return new Vector3(at.x, at.y, wide);
            }
        }

        public static void Place(Func<float, bool> holds, Func<string, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            if (!holds(CedarRoad.Village.Z)) return;
            var stands = new Dictionary<string, Transform>();
            foreach ((string name, string thing, float right, float ahead, float turned, float room) in Things)
            {
                Vector2 at = At(right, ahead);
                GameObject one = put(thing, at.x, at.y, CedarRoad.VillageYaw + turned, room);
                if (name == null) continue;
                one.name = name;
                stands[name] = one.transform;
            }

            // The fence: poles of cedar side by side, with the two gates where the road goes through.
            const float piece = 4.6f;
            var line = new List<Vector2>();
            for (int i = 0; i < 1440; i++) line.Add(At(Mathf.Cos(i * Mathf.PI / 720f) * CedarRoad.FenceWide, Mathf.Sin(i * Mathf.PI / 720f) * CedarRoad.FenceLong));
            foreach ((float x, float z, float yaw) in new[] { CedarRoad.SouthGate, CedarRoad.NorthGate }) 
            {
                put("ForestGate", x, z, yaw + 180f, 3f);
                // For the nights: a basket of iron with wood in it, outside beside the gate.
                Vector2 basket = new Vector2(x, z) + Direction(yaw) * 1.5f + Direction(yaw + 90f) * 3.1f;
                put("FireBasket", basket.x, basket.y, yaw + 25f, 1f);
            }
            int Beside((float X, float Z, float Yaw) gate, int way)
            {
                int i = line.Select((p, n) => (Vector2.Distance(p, new Vector2(gate.X, gate.Z)), n)).Min().n;
                while (Vector2.Distance(line[i], new Vector2(gate.X, gate.Z)) < 2.05f) i = (i + way + line.Count) % line.Count;
                return i;
            }
            foreach (int way in new[] { 1, -1 })
            {
                int from = Beside(CedarRoad.SouthGate, way), to = Beside(CedarRoad.NorthGate, -way), steps = ((to - from) * way + line.Count) % line.Count;
                float long_ = Enumerable.Range(0, steps).Sum(k => Vector2.Distance(line[(from + k * way + line.Count) % line.Count], line[(from + (k + 1) * way + line.Count) % line.Count]));
                int pieces = Mathf.CeilToInt(long_ / piece);
                for (int k = 0; k < pieces; k++)
                {
                    Vector2 a = line[(from + steps * k / pieces * way + line.Count) % line.Count], b = line[(from + steps * (k + 1) / pieces * way + line.Count) % line.Count], middle = (a + b) * .5f, along = b - a;
                    GameObject poles = put("Palisade", middle.x, middle.y, Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg, 1f);
                    poles.transform.localScale = new Vector3((along.magnitude + .06f) / piece, 1f, 1f);
                }
            }

            Transform all = new GameObject("People of the forest").transform;
            VillageSpot Spot(string name, Activity activity, Vector3 at, Quaternion looks, float softness = 0f)
            {
                var spot = new GameObject($"{name} ({activity})").AddComponent<VillageSpot>();
                spot.transform.SetParent(all);
                spot.transform.SetPositionAndRotation(at, looks);
                Paths.Wire(spot, ("activity", activity), ("softness", softness));
                return spot;
            }
            VillageSpot Called(string name, VillageSpot spot) { Paths.Wire(spot, ("called", name)); return spot; }
            VillageSpot Outside(string name, Activity activity, float right, float ahead, float turned) { Vector2 at = At(right, ahead); return Spot(name, activity, ground(at.x, at.y), Quaternion.Euler(0f, CedarRoad.VillageYaw + turned, 0f)); }
            // As in make_village.py: x along the front, y into the house.
            VillageSpot Inside(string house, Activity activity, float x, float y, Vector2 looks, float height = Earth, float softness = 0f)
            {
                Transform h = stands[house];
                return Spot(house, activity, h.TransformPoint(new Vector3(-x, height, -y)), Quaternion.LookRotation(h.TransformDirection(new Vector3(-looks.x, 0f, -looks.y))), softness);
            }
            Vector3 OnBench(string bench, float x) { Vector3 p = stands[bench].TransformPoint(new Vector3(x, 0f, .57f)); return ground(p.x, p.z); }
            void SeatBeside(string bench, float x)
            {
                var seat = new GameObject("Seat (Bench)").AddComponent<Seat>();
                seat.transform.SetParent(all);
                seat.transform.SetPositionAndRotation(OnBench(bench, x), stands[bench].rotation);
                Paths.Wire(seat, ("kind", SeatKind.Bench), ("softness", 0f));
            }
            void Person(string prefab, string name, float pace, VillageSpot[] day, params VillageSpot[] story)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"), all);
                body.name = name;
                body.transform.SetPositionAndRotation(day[0].transform.position, day[0].transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", name), ("walkSpeed", pace), ("day", day.Cast<UnityEngine.Object>().ToArray()), ("story", story.Cast<UnityEngine.Object>().ToArray()),
                    ("hammer", Props.Load("Mallet")), ("blind", prefab == "BlindWoman"));
            }

            Person("Headman", ForestWords.Headman, .95f, new[] { Outside("Square", Activity.Stand, -6.6f, 3.4f, 100f), Inside(Hall, Activity.Tea, .75f, -.55f, new Vector2(-1f, .45f), Floor, Cushion), Outside("Maple", Activity.Rest, -7.2f, -4.2f, 80f) },
                Called("meets", Outside("Headman meets him", Activity.Stand, -1.9f, -3.5f, 176f)), Called("gate", BeforeTheGate()));
            Person("WellWoman", ForestWords.WellWoman, 1.15f, new[] { Called("well", Outside("Forest well", Activity.Stand, 8.75f, -1.3f, -90f)), Outside("Forest field", Activity.Field, 11f, -20.53f, 0f), Outside("Forest field", Activity.Field, 14.4f, -19.51f, 0f) },
                Called("inside", Inside(OkikusHouse, Activity.Stand, -1.35f, 1.15f, new Vector2(.7f, -1f))));
            Person("Girl", ForestWords.Girl, 1.2f, new[] { Outside("Forest game", Activity.Play, 9.5f, 4f, 0f), Outside("Forest game", Activity.Play, 4.6f, 9f, 200f), Outside("Forest game", Activity.Play, 11.4f, -8.5f, 120f), Outside("Forest game", Activity.Play, 5.5f, -10.5f, 20f), Outside("Forest game", Activity.Play, -5.2f, -10f, 300f), Outside("Forest game", Activity.Play, -5.4f, 8.2f, 60f) },
                Called("door", Inside(OkikusHouse, Activity.Stand, .1f, -1.25f, new Vector2(0f, -1f))), Called("inside", Inside(OkikusHouse, Activity.Stand, -1.75f, -1.05f, new Vector2(1f, .1f))));
            Person("Sawyer", ForestWords.Sawyer, 1.2f, new[] { Spot("Shingles", Activity.Forge, AtBlock(.55f), Quaternion.Euler(0f, CedarRoad.VillageYaw - 90f, 0f)), Outside("Saw", Activity.Stand, 21.4f, 9.4f, 118f) },
                Called("inside", Inside(YasukesHouse, Activity.Stand, -1.5f, 1.05f, new Vector2(.7f, -1f))));
            Person("BlindWoman", ForestWords.Blind, .6f, new[] { Spot(BlindBench, Activity.Bench, OnBench(BlindBench, -.4f), stands[BlindBench].rotation) });
            Person("OldRider", ForestWords.Rider, .7f, new[] { Spot(RidersBench, Activity.Bench, OnBench(RidersBench, -.4f), stands[RidersBench].rotation) });
            SeatBeside(BlindBench, .4f);
            SeatBeside(RidersBench, .4f);

            VillageSpot BeforeTheGate()
            {
                (float x, float z, float yaw) = CedarRoad.SouthGate;
                Quaternion looks = Quaternion.Euler(0f, yaw, 0f);
                Vector3 p = new Vector3(x, 0f, z) + looks * new Vector3(.5f, 0f, 2.5f); // the leaves swing by there only when he is not
                return Spot("Headman before the gate", Activity.Stand, ground(p.x, p.z), looks);
            }
            Vector3 AtBlock(float before) { Vector2 at = At(12.5f + before, 10.5f); return ground(at.x, at.y); }
            foreach (string house in new[] { Hall, OkikusHouse }) CampSite.Smoke(stands[house].TransformPoint(new Vector3(0f, 4.6f, 0f)), null);
        }
    }
}
