using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// The camp of Jubei, who passes for a trader with a lame horse: goods, a fire, a bed under a cloth, the horse at a rail; and the tracks that lead there from the clearing.
    /// The cage is set by <see cref="StoryPlaces"/>. All of it hangs under places of the story, and is there only as long as he is.
    /// </summary>
    internal static class CampSite
    {
        public const string Things = "CampThings", Tracks = "Tracks";

        /// <summary>Prefab, x and z from the middle of the camp, where its open side looks.</summary>
        private static readonly (string thing, float x, float z, float yaw)[] Stand =
        {
            ("TradeGoods", 1.2f, 6.6f, 182f), ("CampFire", -3.4f, -3.4f, 20f), ("CampBed", -1.6f, -7.6f, 12f), ("Hitch", -8.2f, -1.2f, 78f), ("RidingHorse", -6.3f, -1.0f, 258f), ("Coffer", 2.9f, 5.0f, 205f)
        };

        public static void Set(Func<float, float, Vector3> ground, Transform things, Transform tracks)
        {
            foreach ((string thing, float x, float z, float yaw) in Stand)
            {
                var o = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{thing}.prefab"), things);
                o.transform.SetPositionAndRotation(ground(Trails.Camp.x + x, Trails.Camp.y + z), Quaternion.Euler(0f, yaw, 0f));
            }
            Smoke(ground(Trails.Camp.x - 3.4f, Trails.Camp.y - 3.4f) + Vector3.up * .3f, things);
            var print = new GameObject("Tracks", typeof(MeshFilter), typeof(MeshRenderer));
            print.transform.SetParent(tracks, false);
            print.transform.position = Vector3.zero;
            Mesh mesh = MakeTracks(ground);
            string path = $"{Paths.Models}/Tracks.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            print.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = print.GetComponent<MeshRenderer>();
            look.sharedMaterial = ArtSetup.Material("track");
            look.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A thin smoke over the trees: seen before the camp is.</summary>
        internal static void Smoke(Vector3 at, Transform parent)
        {
            var system = new GameObject("Smoke").AddComponent<ParticleSystem>();
            system.transform.SetParent(parent);
            system.transform.SetPositionAndRotation(at, Quaternion.Euler(-90f, 0f, 0f));
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = new ParticleSystem.MinMaxCurve(.35f, .6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 1.0f);
            main.startLifetime = 11f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new Color(.62f, .63f, .66f, .20f);
            main.maxParticles = 60;
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 4.5f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = .08f;
            ParticleSystem.SizeOverLifetimeModule grows = system.sizeOverLifetime;
            grows.enabled = true;
            grows.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .5f, 1f, 5f));
            ParticleSystem.ColorOverLifetimeModule fades = system.colorOverLifetime;
            fades.enabled = true;
            var over = new Gradient();
            over.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .08f), new GradientAlphaKey(.5f, .5f), new GradientAlphaKey(0f, 1f) });
            fades.color = over;
            ParticleSystem.VelocityOverLifetimeModule drifts = system.velocityOverLifetime;
            drifts.enabled = true;
            drifts.space = ParticleSystemSimulationSpace.World;
            drifts.x = .16f; drifts.y = 0f; drifts.z = .07f;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ArtSetup.Material("smoke");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Two ruts of a loaded cart, and beside them the feet of a boy who runs.</summary>
        private static Mesh MakeTracks(Func<float, float, Vector3> ground)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<int>();
            Vector2[] road = Trails.CartRoad.Concat(new[] { Trails.Camp + new Vector2(-3f, 3.4f) }).ToArray();
            float length = 0f;
            for (int i = 0; i + 1 < road.Length; i++) length += Vector2.Distance(road[i], road[i + 1]);
            Vector2 On(float s)
            {
                int i = 0;
                while (i + 2 < road.Length && s > Vector2.Distance(road[i], road[i + 1])) s -= Vector2.Distance(road[i], road[i++ + 1]);
                float t = s / Vector2.Distance(road[i], road[i + 1]);
                Vector2 a = i > 0 ? road[i - 1] : road[i], b = road[i], c = road[i + 1], d = i + 2 < road.Length ? road[i + 2] : c; // round the corners
                return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }
            Vector2 Side(float s) { Vector2 d = (On(Mathf.Min(length - .01f, s + .2f)) - On(Mathf.Max(0f, s - .2f))).normalized; return new Vector2(d.y, -d.x); }
            void Point(Vector2 p, Vector2 uv)
            {
                points.Add(ground(p.x, p.y) + Vector3.up * .030f);
                normals.Add(Vector3.Cross(ground(p.x, p.y + .2f) - ground(p.x, p.y - .2f), ground(p.x + .2f, p.y) - ground(p.x - .2f, p.y)).normalized);
                uvs.Add(uv);
            }
            const float step = .2f;
            foreach (float wheel in new[] { -.62f, .62f })
            {
                int from = points.Count, n = Mathf.FloorToInt((length - .5f) / step);
                for (int i = 0; i <= n; i++)
                {
                    float s = i * step, wide = .055f + .022f * Mathf.PerlinNoise(s * .8f, wheel * 9f), way = wheel + .05f * (Mathf.PerlinNoise(s * .23f, 4f) - .5f);
                    Vector2 middle = On(s), side = Side(s);
                    Point(middle + side * (way - wide), new Vector2(0f, s));
                    Point(middle + side * (way + wide), new Vector2(.14f, s));
                    if (i == n || Mathf.PerlinNoise(s * .35f, wheel * 5f + 20f) < .20f) continue; // here the ground was hard
                    int k = from + i * 2;
                    faces.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                }
            }
            int foot = 0;
            for (float s = 1f; s < length - 2f; s += .82f, foot++)
            {
                Vector2 side = Side(s), ahead = new Vector2(-side.y, side.x), middle = On(s) + side * (1.12f + (foot % 2 == 0 ? .075f : -.075f) + .1f * Mathf.Sin(s * .4f));
                int from = points.Count;
                Point(middle, new Vector2(.5f, .5f));
                const int n = 9;
                for (int k = 0; k < n; k++)
                {
                    float a = k * 2f * Mathf.PI / n, slim = Mathf.Sin(a) > 0f ? .036f : .028f;
                    Point(middle + side * (Mathf.Cos(a) * slim) + ahead * (Mathf.Sin(a) * .088f), new Vector2(.5f + Mathf.Cos(a) * .1f, .5f + Mathf.Sin(a) * .2f));
                    faces.AddRange(new[] { from, from + 1 + (k + 1) % n, from + 1 + k });
                }
            }
            var mesh = new Mesh { name = "Tracks", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals.ConvertAll(v => v.y < 0f ? -v : v));
            mesh.SetUVs(0, uvs);
            mesh.SetColors(points.ConvertAll(_ => new Color(1f, 0f, 0f, 1f))); // the light Built.shader reads: open sky, no moss, no fire
            for (int i = 0; i < faces.Count; i += 3) // every face looks up
                if (Vector3.Cross(points[faces[i + 1]] - points[faces[i]], points[faces[i + 2]] - points[faces[i]]).y < 0f) (faces[i + 1], faces[i + 2]) = (faces[i + 2], faces[i + 1]);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
