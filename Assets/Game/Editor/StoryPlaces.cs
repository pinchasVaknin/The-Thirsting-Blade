using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>The places and things of the first chapter that are not people: where something is said, where he wakes up, what hangs or lies there.</summary>
    internal static class StoryPlaces
    {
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
