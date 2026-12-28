using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The places and things of the first chapter that are not people: where something is said, where he wakes up, what hangs or lies there.</summary>
    internal static class StoryPlaces
    {
        /// <summary>Where the mugwort grows: in the glade at the end of the trail.</summary>
        public static readonly Vector2[] Mugwort =
        {
            new Vector2(53.2f, 9.6f), new Vector2(56.0f, 15.6f), new Vector2(59.6f, 13.4f), new Vector2(57.2f, 7.4f), new Vector2(61.4f, 9.4f), new Vector2(51.6f, 14.8f), new Vector2(59.4f, 17.6f), new Vector2(62.8f, 14.6f)
        };

        /// <summary>The cart with the cage, at the edge of the camp. Its door looks to the road, so that who comes along it sees the boy, and he sees the fight.</summary>
        public static Vector3 Cage(Func<float, float, Vector3> ground, Vector3 camp, out Quaternion way)
        {
            Vector3 at = ground(camp.x - 4.6f, camp.z + 4.6f), to = camp + new Vector3(3f, 0f, 1.5f) - at;
            to.y = 0f;
            way = Quaternion.LookRotation(to);
            return at;
        }

        private static Transform _all;

        private static StoryPlace Place(string name, Vector3 at, float yaw, float reach = 4f, string thing = null)
        {
            var place = new GameObject(name).AddComponent<StoryPlace>();
            place.transform.SetParent(_all);
            place.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            if (thing != null) PrefabUtility.InstantiatePrefab(Props.Load(thing), place.transform);
            Paths.Wire(place, ("called", name), ("reach", reach), ("hidden", thing != null));
            return place;
        }

        /// <summary>The camp stands before the ways are worked out: people walk round what is in it.</summary>
        public static void SetCamp(Func<float, float, Vector3> ground)
        {
            _all = new GameObject("Story").transform;
            StoryPlace things = Place(CampSite.Things, ground(Trails.Camp.x, Trails.Camp.y), 0f), tracks = Place(CampSite.Tracks, Vector3.zero, 0f);
            CampSite.Set(ground, things.transform, tracks.transform);
            foreach (StoryPlace place in new[] { things, tracks }) Paths.Wire(place, ("hidden", true));
            Vector3 cage = Cage(ground, ground(Trails.Camp.x, Trails.Camp.y), out Quaternion way);
            Place("Cage", cage, way.eulerAngles.y, 3f, "CageCart");
        }

        /// <summary>The places on the road through the cedars. They belong to the scene that never unloads, because the story sends him there before their land is loaded.</summary>
        public static void SetFar()
        {
            _all = new GameObject("Far places").transform;
            foreach (Game.Core.RoadPlace place in Game.Core.CedarRoad.Places) Place(place.Name, new Vector3(place.X, CedarRegion.Land(place.X, place.Z), place.Z), 0f, place.Wide);
        }

        /// <summary>The frame of it is part of the house; what moves stands here.</summary>
        private static void SetWinder(StrawMan man)
        {
            var works = new GameObject("Winder").AddComponent<Winder>();
            works.transform.SetParent(_all);
            float way = Winder.Way * Mathf.Deg2Rad;
            Vector3 out_ = man.transform.rotation * new Vector3(-Mathf.Cos(way), 0f, -Mathf.Sin(way));
            works.transform.SetPositionAndRotation(man.transform.position + out_ * Winder.Far, Quaternion.LookRotation(-out_));
            Transform Part(string name) { var part = (GameObject)PrefabUtility.InstantiatePrefab(Props.Load(name), works.transform); return part.transform; }
            Paths.Wire(works, ("man", man), ("crank", Part("WinderCrank")), ("shaft", Part("WinderShaft")), ("table", Part("WinderTable")), ("weight", Part("WinderWeight")), ("rope", Part("WinderRope")), ("creak", PrefabSetup.Sound("wood_creak")), ("knock", PrefabSetup.Sound("wood_knock")));
        }

        public static void Set(Func<float, float, Vector3> ground, Func<float, float> pathX, Vector2 clearing)
        {
            Vector3 OnPath(float z) => ground(pathX(z), z);

            Place("FirstTorii", OnPath(-59f), 0f, 4.5f);
            Place("Bamboo", OnPath(-36f), 0f, 5f);
            Place("EmptyClearing", ground(clearing.x, clearing.y), 0f, 6.5f);
            Place("Village", ground(-7.6f, 34.5f), 0f, 5f);
            Vector3 edge = ground(-43f, -9.6f), middle = ground(Trails.Camp.x, Trails.Camp.y);
            Place("ClearingEdge", edge, Mathf.Atan2(middle.x - edge.x, middle.z - edge.z) * Mathf.Rad2Deg);
            // The title: from the last bend of the path, over the gate to the roofs of the village.
            Vector3 outlook = OnPath(19f);
            outlook = ground(outlook.x + 3.5f, 19f) + Vector3.up * 2.3f;
            Vector3 over = ground(-9f, 46f) + Vector3.up * 2.6f - outlook;
            Place("Title", outlook, 0f).transform.rotation = Quaternion.LookRotation(over) * Quaternion.Euler(0f, -9f, 0f); // the words stand on the left
            // Where there is something to do; the mark over it goes when he is as near as the last number.
            Place("Farmhouse", ground(15f, 47f), 0f, 9f);
            Place("Forge", ground(-22f, 54f), 0f, 8f);
            Place("Camp", middle, 0f, 15f);
            Place("Glade", ground(Trails.Glade.x, Trails.Glade.y), 0f, Trails.GladeWide);
            Place("Square", ground(-9.6f, 47.4f), 0f);
            Place("RedCloth", ground(-6.75f, 52.75f), 180f, 4f, "RedCloth");
            Place("Token", middle, 0f, 2f, "Token");
            Place("Key", middle, 0f, 2f, "CageKey");
            // At the edge of the camp, seen from the road; from the first morning on.
            Place("Grave", ground(middle.x + 5.8f, middle.z - 5.2f), 312f, 3f, "Grave");
            Vector3 cage = Cage(ground, middle, out Quaternion way);
            Place("CageLock", cage + way * new Vector3(-.4825f, 1.30f, .835f), way.eulerAngles.y, 3f, "CageLock");
            Place("CageDoor", cage + way * new Vector3(.485f, .69f, .80f), way.eulerAngles.y, 3f, "CageDoor"); // a model's right is Unity's left: it closes the opening
            if (Mugwort.Length != StoryPlace.Plants) throw new InvalidOperationException("Not as many places as plants of mugwort");
            for (int i = 0; i < Mugwort.Length; i++)
            {
                StoryPlace plant = Place("Mugwort" + i, ground(Mugwort[i].x, Mugwort[i].y), i * 77f, 1.7f, "Mugwort");
                Paths.Wire(plant, ("hidden", false));
            }

            // The road north is closed with two hurdles while the village is afraid; on the first morning they are gone.
            Vector2 last = Trails.North[6], first = Trails.North[5];
            float across = Mathf.Atan2(last.x - first.x, last.y - first.y) * Mathf.Rad2Deg;
            StoryPlace closed = Place("NorthClosed", ground(last.x, last.y), across, 3f, "BrushFence");
            closed.transform.GetChild(0).localPosition = new Vector3(-1.32f, 0f, 0f);
            Transform second = ((GameObject)PrefabUtility.InstantiatePrefab(Props.Load("BrushFence"), closed.transform)).transform;
            second.localPosition = new Vector3(1.32f, 0f, .05f);
            foreach (Transform hurdle in closed.transform) hurdle.position = ground(hurdle.position.x, hurdle.position.z);
            var wall = new GameObject("Nobody goes round it").AddComponent<BoxCollider>();
            wall.transform.SetParent(closed.transform);
            wall.transform.SetPositionAndRotation(new Vector3(ValeRegion.Gap.x, 25f, ValeRegion.Gap.y), Quaternion.identity);
            wall.size = new Vector3(ValeRegion.GapWide + 2f, 90f, .6f);
            Place("RoadNorth", ground(ValeRegion.Gap.x, 90f), 0f, 9f);

            // The straw man stands on his foot in the practice house, and looks out.
            Transform hall = GameObject.Find("PracticeHouse").transform;
            var straw = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>(Paths.Prefabs + "/PracticeMan.prefab"), _all);
            straw.transform.SetPositionAndRotation(hall.TransformPoint(new Vector3(0f, .12f, -.1f)), hall.rotation);
            SetWinder(straw.GetComponent<StrawMan>());
            Place(Practice.Man, straw.transform.position, hall.eulerAngles.y, 7f);
            Place(Practice.Stands, hall.TransformPoint(new Vector3(0f, .12f, 1.1f)), hall.eulerAngles.y + 180f);
            Place(Practice.Rack, hall.TransformPoint(new Vector3(-.24f, 1.56f, -2.73f + .235f)), hall.eulerAngles.y + 90f);

            Transform cottage = GameObject.Find("Cottage0 (2)").transform;
            Vector3 In(float x, float y) => cottage.TransformPoint(new Vector3(-x, 0f, -y));
            Place("Bed", In(0f, 0f), 0f, 4.4f);
            Vector3 door = In(-.75f, -4.3f);
            Place("Morning", ground(door.x, door.z), cottage.eulerAngles.y);
            VillageSpot boy = UnityEngine.Object.FindObjectsByType<VillageSpot>(FindObjectsSortMode.None).First(s => s.Called == "morning");
            Place("Stick", boy.transform.position + boy.transform.rotation * new Vector3(.02f, .262f, .155f), boy.transform.eulerAngles.y + 4f, 1f, "WrappedStick");
        }
    }
}
