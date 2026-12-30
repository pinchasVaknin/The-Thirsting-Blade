using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Whoever goes in under a roof is still seen: the camera comes in after them, however steeply it looks down.</summary>
    public sealed class CameraTests
    {
        [TestCase("Minka")]
        [TestCase("Cottage0")]
        [TestCase("Cottage1")]
        [TestCase("Shop")]
        [TestCase("Smithy")]
        [TestCase("Barn")]
        [TestCase("PracticeHouse")]
        [TestCase("BurnerHut")]
        [TestCase("HunterHut")]
        [TestCase("ForestHouse0")]
        [TestCase("ForestHall")]
        [TestCase("RuinedHouse")]
        [TestCase("VillageGate")]
        [TestCase("Well")]
        [TestCase("Torii")]
        public void NoRoofComesBetweenTheCameraAndThePlayer(string model)
        {
            GameObject house = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{model}.prefab")), ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bool backs = Physics.queriesHitBackfaces;
            try
            {
                house.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(60f, 1f, 60f);
                ground.transform.position = new Vector3(0f, -.5f, 0f);
                // What is seen, as something that can be asked: on a layer of its own, from both sides.
                const int seen = 30;
                Renderer near = house.GetComponentsInChildren<Renderer>().OrderBy(r => r.name).First();
                var look = new GameObject("Seen") { layer = seen };
                look.transform.SetParent(near.transform, false);
                Mesh mesh = near.GetComponent<MeshFilter>().sharedMesh;
                look.AddComponent<MeshCollider>().sharedMesh = mesh;
                Physics.SyncTransforms();
                Bounds bounds = near.bounds;
                int views = 0;
                var hidden = new Dictionary<string, int>();
                string first = "";
                for (float x = bounds.min.x; x <= bounds.max.x; x += .6f)
                for (float z = bounds.min.z; z <= bounds.max.z; z += .65f)
                {
                    if (!Physics.Raycast(new Vector3(x, 1.9f, z), Vector3.down, out RaycastHit floor, 3f, Layers.Scenery)) continue;
                    if (floor.point.y > .6f || Physics.CheckCapsule(floor.point + Vector3.up * .45f, floor.point + Vector3.up * 1.5f, .3f, Layers.Scenery)) continue;
                    for (int yaw = 0; yaw < 360; yaw += 40)
                    foreach (int pitch in new[] { -20, 10, 30, 45, 65 })
                    {
                        Vector3 anchor = floor.point + Vector3.up * 1.55f;
                        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
                        Vector3 eye = CameraRig.Place(anchor, rotation, .35f, 4.3f, CameraRig.Room(anchor, rotation, .35f, 4.3f));
                        views++;
                        Physics.queriesHitBackfaces = true;
                        bool covered = Physics.Linecast(anchor, eye, out RaycastHit hit, 1 << seen);
                        Physics.queriesHitBackfaces = backs;
                        if (!covered) continue;
                        string what = Material(mesh, near, hit.triangleIndex) + (hit.point.y > 2.2f ? " above" : " beside");
                        hidden[what] = hidden.TryGetValue(what, out int n) ? n + 1 : 1;
                        if (first == "" && what.EndsWith("above")) first = $"{what} at {hit.point}, player {floor.point}, yaw {yaw}, pitch {pitch}, camera {eye}";
                    }
                }
                Debug.Log($"CAMERA {model}: {views} views, hidden by {string.Join(", ", hidden.Select(h => $"{h.Key} {h.Value}"))}; {first}");
                Assert.That(views, Is.GreaterThan(50));
                Assert.That(hidden.Where(h => h.Key.EndsWith("above")).Sum(h => h.Value) / (float)views, Is.LessThan(.012f), first);
            }
            finally
            {
                Physics.queriesHitBackfaces = backs;
                Object.DestroyImmediate(house);
                Object.DestroyImmediate(ground);
            }
        }

        private static string Material(Mesh mesh, Renderer renderer, int triangle)
        {
            for (int i = 0, at = 0; i < mesh.subMeshCount; i++)
            {
                at += (int)mesh.GetIndexCount(i) / 3;
                if (triangle < at) return renderer.sharedMaterials[i].name;
            }
            return "?";
        }
    }
}
