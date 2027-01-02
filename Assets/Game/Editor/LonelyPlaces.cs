using System;
using System.Collections.Generic;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>What stands where somebody lives alone in the cedar forest, or lived: the charcoal burner with his kiln, a house nobody came back to, the hut of a hunter who is out.</summary>
    internal static class LonelyPlaces
    {
        /// <summary>A yard seen from its house: right and ahead of the middle, in metres. Ahead is where people come from.</summary>
        private readonly struct Yard
        {
            public readonly Vector2 Middle;
            public readonly float Yaw;

            public Yard(RoadPlace place, float yaw) => (Middle, Yaw) = (new Vector2(place.X, place.Z), yaw);

            public Vector2 At(float right, float ahead)
            {
                float a = Yaw * Mathf.Deg2Rad;
                return Middle + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * right + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ahead;
            }
        }

        private static readonly Yard Burner = new Yard(CedarRoad.Burner, 134f), Ruin = new Yard(CedarRoad.Ruin, 65f), Hunter = new Yard(CedarRoad.Hunter, 272f);

        // Prefab, right, ahead, how far it is turned from the yard, room round it.
        private static readonly (string Thing, float Right, float Ahead, float Turned, float Room)[] AtTheBurner =
        {
            ("BurnerHut", 2.6f, -4.6f, -6f, 4.5f), ("Kiln", -5.2f, -1.6f, 42f, 3f), ("WoodPile", -7.4f, 3.4f, 78f, 2f), ("WoodPile", -8.6f, .6f, 72f, 2f), ("CampFire", .2f, 2.6f, 0f, 2f)
        },
        AtTheRuin = { ("RuinedHouse", 0f, -1.6f, 0f, 5f), ("RedMaple1", -4.4f, -5.2f, 40f, 2f), ("WoodFern0", -1.5f, -2.4f, 0f, .8f), ("WoodFern1", -3.3f, -.9f, 90f, .8f), ("WoodFern1", -2.9f, 1.9f, 200f, .8f), ("WoodFern0", .9f, 2.2f, 150f, .8f), ("WoodFern1", 4.5f, 2.0f, 30f, .8f), ("Bush", 5.2f, -2.4f, 70f, 1f) },
        AtTheHunter = { ("HunterHut", .8f, -3.0f, 5f, 4.5f), ("SkinFrame", -5.2f, .2f, 28f, 2f), ("WoodPile", 6.2f, -.8f, -70f, 2f), ("Bench", 3.2f, .1f, 5f, 1.4f) };

        /// <summary>Where no grass grows: place and how far round it. In the ruin only under what is left of the roof.</summary>
        public static IEnumerable<Vector3> Floors()
        {
            Vector3 Round(Vector2 at, float far) => new Vector3(at.x, at.y, far);
            yield return Round(Burner.At(2.6f, -4.6f), 3.7f);
            yield return Round(Burner.At(-5.2f, -1.6f), 2.6f);
            yield return Round(Burner.At(.2f, 2.6f), 2.6f);
            yield return Round(Ruin.At(1.9f, -1.6f), 3.1f);
            yield return Round(Hunter.At(.8f, -3.0f), 3.7f);
        }

        /// <param name="holds">Does this piece of the forest reach so far north?</param>
        /// <param name="put">Prefab, x, z, yaw, room round it.</param>
        public static void Place(Func<float, bool> holds, Func<string, float, float, float, float, GameObject> put, Func<float, float, Vector3> ground)
        {
            void Set(Yard yard, (string Thing, float Right, float Ahead, float Turned, float Room)[] things)
            {
                foreach ((string thing, float right, float ahead, float turned, float room) in things)
                {
                    Vector2 at = yard.At(right, ahead);
                    GameObject stands = put(thing, at.x, at.y, yard.Yaw + turned, room);
                    if (thing is "HunterHut" or "SkinFrame") SetPelts(stands.transform);
                    if (thing == "RuinedHouse") { SetBox(stands.transform); SetKnife(stands.transform); }
                    if (thing == "BurnerHut") SetMap(stands.transform);
                }
            }
            if (holds(Burner.Middle.y))
            {
                Set(Burner, AtTheBurner);
                Vector2 kiln = Burner.At(-5.2f, -1.6f), flue = kiln - Direction(Burner.Yaw + 42f) * 1.5f;
                CampSite.Smoke(ground(flue.x, flue.y) + Vector3.up * 1.6f, null);
                Settle();
            }
            if (holds(Ruin.Middle.y)) Set(Ruin, AtTheRuin);
            if (holds(Hunter.Middle.y)) 
            {
                Set(Hunter, AtTheHunter);
                SetHunter();
                // The round of straw he shoots at, beside the path; it looks to the hut (BowLessons).
                Vector2 straw = new Vector2(59.5f, 1077.6f), hut = Hunter.At(3.2f, 1.5f) - straw;
                put("ArcheryTarget", straw.x, straw.y, Mathf.Atan2(hut.x, hut.y) * Mathf.Rad2Deg, 2f);
            }

            // He sits before his hut, once somebody has kept the bear from him; before that he lies where it has caught him (BearAttack).
            void SetHunter()
            {
                VillageSpot Spot(string name, Activity activity, Vector2 at, float yaw, string called)
                {
                    var spot = new GameObject(name).AddComponent<VillageSpot>();
                    spot.transform.SetPositionAndRotation(ground(at.x, at.y), Quaternion.Euler(0f, yaw, 0f));
                    Paths.Wire(spot, ("activity", activity), ("softness", 0f), ("called", called));
                    return spot;
                }
                float bench = Hunter.Yaw + 5f;
                VillageSpot sits = Spot("Hunter (Bench)", Activity.Bench, Hunter.At(3.2f, .1f) + Direction(bench) * .57f + Direction(bench + 90f) * .42f, bench, "bench"); // to one side: there is room for Ren
                Vector2 middle = Hunter.At(3.2f, .1f) + Direction(bench) * .57f;
                var seat = new GameObject("Seat (Hunter's bench)").AddComponent<Seat>();
                seat.transform.SetPositionAndRotation(ground(middle.x, middle.y), Quaternion.Euler(0f, bench, 0f));
                Paths.Wire(seat, ("kind", SeatKind.Bench), ("softness", 0f), ("aside", -.42f));
                VillageSpot lies = Spot("Hunter (Bear)", Activity.Stand, new Vector2(CedarRoad.Bear.X, CedarRoad.Bear.Z), BearAttack.Turned, "hunt");
                var body = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/Hunter.prefab"));
                body.name = HuntWords.Hunter;
                body.transform.SetPositionAndRotation(sits.transform.position, sits.transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", HuntWords.Hunter), ("walkSpeed", .8f), ("day", new UnityEngine.Object[] { sits }), ("story", new UnityEngine.Object[] { lies }));
            }

            // On the floor at the end of the house, against the wall, stands a box. Places as in make_village.py (ruined_house).
            void SetBox(Transform house)
            {
                var box = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/KeepsakeBox.prefab"));
                box.transform.SetPositionAndRotation(house.TransformPoint(3.34f, .28f, -1.60f), house.rotation * Quaternion.Euler(0f, -90f, 0f));
            }

            // Beside the cold hearth lies what they cooked with. Places as in make_village.py (ruined_house).
            void SetKnife(Transform house)
            {
                var knife = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/OldKnife.prefab"));
                knife.transform.SetPositionAndRotation(house.TransformPoint(.62f, .042f, 1.06f), house.rotation * Quaternion.Euler(0f, 128f, 0f));
                Paths.Wire(knife.AddComponent<LyingGood>(), ("what", Goods.OldKnife));
            }

            // The pelts at the hunter's. Places as in make_village.py (hunter_hut, skin_frame); the neck of a pelt looks to -z, its fur up.
            void SetPelts(Transform house)
            {
                void Lay(string thing, Vector3 at, Quaternion turn, float size = 1f)
                {
                    var pelt = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{thing}.prefab"));
                    pelt.transform.SetPositionAndRotation(house.TransformPoint(at), house.rotation * turn);
                    pelt.transform.localScale *= size;
                }
                if (house.name.StartsWith("SkinFrame")) { Lay("BearPelt", new Vector3(0f, 1.09f, -.215f), Quaternion.LookRotation(new Vector3(0f, -1f, .22f), new Vector3(0f, .22f, 1f))); return; }
                Lay("BearPelt", new Vector3(-1.83f, 1.40f, 1.96f), Quaternion.LookRotation(Vector3.down, Vector3.forward), .95f); // on the wall beside the door
                Lay("BearPelt", new Vector3(-1.86f, .457f, -.42f), Quaternion.Euler(0f, 4f, 0f), 1.1f);                            // where he sleeps
                for (int i = 0; i < 4; i++) Lay("FoldedWolf", new Vector3(2.37f, .785f + i * .034f, .78f), Quaternion.Euler(0f, 90f + 5f * Mathf.Sin(i * 2.3f), 0f));
                for (int i = 0; i < 2; i++) Lay("FoldedBear", new Vector3(2.37f, .785f + i * .034f, .42f), Quaternion.Euler(0f, 90f - 4f * i, 0f));
            }

            // On the boards by his bed lies the map of the road. Places as in make_village.py (hut).
            void SetMap(Transform house)
            {
                var sheet = new GameObject("Map of the road", typeof(MeshFilter), typeof(MeshRenderer), typeof(MapSheet));
                sheet.GetComponent<MeshFilter>().sharedMesh = Chart.SheetOnTheFloor();
                sheet.GetComponent<MeshRenderer>().sharedMaterial = ArtSetup.Material("map_sheet");
                sheet.transform.SetPositionAndRotation(house.TransformPoint(-1.27f, .424f, .79f), house.rotation * Quaternion.Euler(0f, 74f, 0f));
            }

            // He sits by his fire, where he sees the kiln and the path. There is room for one more.
            void Settle()
            {
                Vector2 fire = Burner.At(.2f, 2.6f), his = Burner.At(1.65f, 2.2f), other = Burner.At(-1.1f, 3.35f);
                Quaternion To(Vector2 from, Vector2 to) => Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.y - from.y));
                var spot = new GameObject("Fire (Rest)").AddComponent<VillageSpot>();
                spot.transform.SetPositionAndRotation(ground(his.x, his.y), To(his, Burner.At(-.6f, 3.6f)));
                Paths.Wire(spot, ("activity", Activity.Rest), ("softness", 0f));
                var seat = new GameObject("Seat (Fire)").AddComponent<Seat>();
                seat.transform.SetPositionAndRotation(ground(other.x, other.y), To(other, fire));
                Paths.Wire(seat, ("kind", SeatKind.CrossLegged), ("softness", 0f));
                var body = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/Burner.prefab"));
                body.name = CedarWords.Burner;
                body.transform.SetPositionAndRotation(spot.transform.position, spot.transform.rotation);
                Paths.Wire(body.GetComponent<VillagerMind>(), ("personName", CedarWords.Burner), ("walkSpeed", 1f), ("day", new UnityEngine.Object[] { spot }), ("story", new UnityEngine.Object[0]));
            }
        }

        private static Vector2 Direction(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
    }
}
