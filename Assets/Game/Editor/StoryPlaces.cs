using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The places and things of the first chapter that are not people: where something is said, where he wakes up, what hangs or lies there.</summary>
    internal static class StoryPlaces
    {
        /// <summary>Where the mugwort grows: along the eastern edge of the village, behind the field.</summary>
        public static readonly Vector2[] Mugwort =
        {
            new Vector2(26.6f, 33.4f), new Vector2(29.4f, 30.6f), new Vector2(32.4f, 33.8f), new Vector2(27.4f, 26.6f), new Vector2(33.2f, 28.4f), new Vector2(36.2f, 35.4f), new Vector2(30.2f, 23.8f), new Vector2(24.8f, 21.6f)
        };

        /// <summary>The cart with the cage, at the edge of the clearing under the maple. Its door looks across the grass, so that who comes down the path sees the boy, and he sees the fight.</summary>
        public static Vector3 Cage(Func<float, float, Vector3> ground, Vector3 clearing, out Quaternion way)
        {
            Vector3 at = ground(clearing.x + 5.6f, clearing.z + 6.2f), to = clearing + new Vector3(-1.5f, 0f, 4.6f) - at;
            to.y = 0f;
            way = Quaternion.LookRotation(to);
            return at;
        }

        public static void Set(Func<float, float, Vector3> ground, Func<float, float> pathX, Vector2 clearing)
        {
            Transform all = new GameObject("Story").transform;
            StoryPlace Place(string name, Vector3 at, float yaw, float reach = 4f, string thing = null)
            {
                var place = new GameObject(name).AddComponent<StoryPlace>();
                place.transform.SetParent(all);
                place.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                if (thing != null) PrefabUtility.InstantiatePrefab(Props.Load(thing), place.transform);
                Paths.Wire(place, ("called", name), ("reach", reach), ("hidden", thing != null));
                return place;
            }
            Vector3 OnPath(float z) => ground(pathX(z), z);

            Place("FirstTorii", OnPath(-59f), 0f, 4.5f);
            Place("Bamboo", OnPath(-36f), 0f, 5f);
            Place("EmptyClearing", ground(clearing.x, clearing.y), 0f, 6.5f);
            Place("Village", ground(-7.6f, 34.5f), 0f, 5f);
            Vector3 edge = OnPath(clearing.y + 13.5f), middle = ground(clearing.x, clearing.y);
            Place("ClearingEdge", edge, Mathf.Atan2(middle.x - edge.x, middle.z - edge.z) * Mathf.Rad2Deg);
            // The title: from the last bend of the path, over the gate to the roofs of the village.
            Vector3 outlook = OnPath(19f);
            outlook = ground(outlook.x + 3.5f, 19f) + Vector3.up * 2.3f;
            Vector3 over = ground(-9f, 46f) + Vector3.up * 2.6f - outlook;
            Place("Title", outlook, 0f).transform.rotation = Quaternion.LookRotation(over) * Quaternion.Euler(0f, -9f, 0f); // the words stand on the left
            Place("Square", ground(-9.6f, 47.4f), 0f);
            Place("RedCloth", ground(-6.75f, 52.75f), 180f, 4f, "RedCloth");
            Place("Token", middle, 0f, 2f, "Token");
            Place("Key", middle, 0f, 2f, "CageKey");
            Vector3 cage = Cage(ground, middle, out Quaternion way);
            Place("Cage", cage, way.eulerAngles.y, 3f, "CageCart");
            Place("CageDoor", cage + way * new Vector3(.485f, .69f, .80f), way.eulerAngles.y, 3f, "CageDoor"); // a model's right is Unity's left: it closes the opening
            if (Mugwort.Length != StoryPlace.Plants) throw new InvalidOperationException("Not as many places as plants of mugwort");
            for (int i = 0; i < Mugwort.Length; i++)
            {
                StoryPlace plant = Place("Mugwort" + i, ground(Mugwort[i].x, Mugwort[i].y), i * 77f, 1.7f, "Mugwort");
                Paths.Wire(plant, ("hidden", false));
            }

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
