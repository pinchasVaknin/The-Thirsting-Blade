using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>Builds the first region: a shrine gate, a bamboo path, a clearing where a ronin waits, and a village (<see cref="Village"/>).</summary>
    internal static class ValeRegion
    {
        public const string SceneName = "Region_Vale";
        public const string DefinitionPath = Paths.Data + "/Vale.asset";
        private const float Half = 100f;
        private const float MaxHeight = 40f;
        private const int Resolution = 257;
        private static readonly Vector2 Clearing = new Vector2(PathX(6f), 6f);

        private static readonly List<Vector3> Taken = new List<Vector3>();
        private static Terrain _terrain;

        public static Vector3 PlayerStart => new Vector3(PathX(-68f), 12f, -68f);

        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Random.InitState(20);
            Taken.Clear();
            _terrain = MakeTerrain();
            PlaceLandmarks();
            PlaceNature();
            PlaceRonin();
            Fence();
            StoryPlaces.SetCamp(OnGround);
            Bake();
            Inhabitants.Settle(OnGround, OnGround(Trails.Camp.x, Trails.Camp.y));
            StoryPlaces.Set(OnGround, PathX, Clearing);
            RegionDefinition.Landmark[] names = Chart.Landmarks(Clearing, PathX);
            Chart.Draw(_terrain, FromPath, names);
            string path = $"{Paths.Scenes}/{SceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);

            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.sceneName = SceneName;
            Chart.Describe(region, names);
            Paths.Save(region, DefinitionPath);
        }

        private static float FromPath(Vector2 p) => Mathf.Min(PathDistance(p.x, p.y), Village.StreetDistance(p.x, p.y));

        /// <summary>Only the map, from the region as it was built last.</summary>
        [MenuItem("Game/Redraw Map")]
        public static void RedrawMap()
        {
            EditorSceneManager.OpenScene($"{Paths.Scenes}/{SceneName}.unity");
            RegionDefinition.Landmark[] names = Chart.Landmarks(Clearing, PathX);
            Chart.Draw(Object.FindFirstObjectByType<Terrain>(), FromPath, names);
            var region = Paths.Load<RegionDefinition>(DefinitionPath);
            Chart.Describe(region, names);
            EditorUtility.SetDirty(region);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------ ground
        internal static float PathX(float z) => 8f * Mathf.Sin((z + 68f) * .045f);

        private static float PathDistance(float x, float z)
        {
            float best = float.MaxValue;
            for (float s = -5f; s <= 5f; s += 1f)
            {
                float pz = Mathf.Clamp(z + s, -90f, 40f);
                best = Mathf.Min(best, new Vector2(x - PathX(pz), z - pz).magnitude);
            }
            return best;
        }

        private static float Height(float x, float z)
        {
            float rolling = Mathf.PerlinNoise(x * .014f + 40f, z * .014f + 40f) * 5f;
            float bumps = (Mathf.PerlinNoise(x * .06f + 9f, z * .06f) - .5f) * 2.4f + (Mathf.PerlinNoise(x * .19f, z * .19f + 5f) - .5f) * .5f;
            float open = Mathf.Min(Mathf.Min(PathDistance(x, z), Mathf.Min(Village.StreetDistance(x, z), Trails.Distance(x, z))), Mathf.Max(0f, Vector2.Distance(new Vector2(x, z), Clearing) - 8f));
            float h = 4f + rolling + bumps * Mathf.SmoothStep(.05f, 1f, open / 10f) - .12f * (1f - Mathf.SmoothStep(0f, 1f, open / 1.6f));
            float rim = Mathf.InverseLerp(66f, 100f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            return h + 17f * rim * rim * (1f + .5f * Mathf.PerlinNoise(x * .04f, z * .04f + 70f));
        }

        private static Terrain MakeTerrain()
        {
            var data = new TerrainData { heightmapResolution = Resolution, alphamapResolution = 256, baseMapResolution = 512 };
            data.size = new Vector3(Half * 2f, MaxHeight, Half * 2f);
            data.SetDetailResolution(256, 16);
            AssetDatabase.DeleteAsset(Paths.Scenes + "/ValeTerrain.asset");
            AssetDatabase.CreateAsset(data, Paths.Scenes + "/ValeTerrain.asset");

            var heights = new float[Resolution, Resolution];
            for (int j = 0; j < Resolution; j++)
            for (int i = 0; i < Resolution; i++)
                heights[j, i] = Village.Level(Height, World(i, Resolution - 1), World(j, Resolution - 1)) / MaxHeight;
            data.SetHeights(0, 0, heights);

            data.terrainLayers = new[] { Layer("grass", 3.1f), Layer("dirt", 2.6f), Layer("forest", 3.4f), Layer("rock", 5f) };
            const int a = 256;
            var weights = new float[a, a, 4];
            var tufts = new int[a, a];
            for (int j = 0; j < a; j++)
            for (int i = 0; i < a; i++)
            {
                float x = World(i, a - 1), z = World(j, a - 1);
                float ragged = (Mathf.PerlinNoise(x * .5f, z * .5f) - .5f) * 1.3f;
                float path = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.1f, 2.3f, PathDistance(x, z) + ragged));
                float worn = .75f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(4f, 8.5f, Vector2.Distance(new Vector2(x, z), Clearing) + ragged * 2f));
                float yard = Village.Worn(x, z, ragged);
                float dirt = Mathf.Max(Mathf.Max(path, worn), Mathf.Max(yard, Trails.Worn(x, z, ragged)));
                float rock = Mathf.InverseLerp(30f, 42f, data.GetSteepness(i / (a - 1f), j / (a - 1f)));
                float forest = Mathf.Clamp01(Mathf.PerlinNoise(x * .05f + 3f, z * .05f + 8f) * 1.7f - .45f) * .85f;
                float left = 1f - dirt;
                weights[j, i, 1] = dirt;
                weights[j, i, 3] = left * rock;
                left *= 1f - rock;
                weights[j, i, 2] = left * forest;
                weights[j, i, 0] = left * (1f - forest);
                float lush = left * (1f - forest * .8f);
                tufts[j, i] = lush > .75f ? 4 : lush > .5f ? 2 : lush > .25f ? 1 : 0;
            }
            data.SetAlphamaps(0, 0, weights);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    prototype = Paths.Load<GameObject>(Paths.Prefabs + "/GrassTuft.prefab"), usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                    minWidth = .9f, maxWidth = 1.5f, minHeight = .7f, maxHeight = 1.35f, noiseSpread = .3f, healthyColor = Color.white, dryColor = Color.white
                }
            };
            data.SetDetailLayer(0, 0, 0, tufts);

            Terrain terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
            terrain.transform.position = new Vector3(-Half, 0f, -Half);
            terrain.materialTemplate = GroundMaterial();
            terrain.heightmapPixelError = 9f;
            terrain.basemapDistance = 55f;
            terrain.detailObjectDistance = 45f;
            terrain.detailObjectDensity = 1f;
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.drawInstanced = true;
            return terrain;
        }

        private static Material GroundMaterial() => Paths.Save(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")) { enableInstancing = true }, Paths.Materials + "/ground.mat");

        private static TerrainLayer Layer(string name, float size) => Paths.Save(new TerrainLayer
        {
            diffuseTexture = Paths.Load<Texture2D>($"{Paths.Textures}/{name}.png"), normalMapTexture = Paths.Load<Texture2D>($"{Paths.Textures}/{name}_n.png"),
            tileSize = Vector2.one * size, smoothness = 0f, normalScale = .9f
        }, $"{Paths.Materials}/{name}.terrainlayer");

        private static float World(int index, int last) => index / (float)last * Half * 2f - Half;

        // ------------------------------------------------ things
        private static void PlaceLandmarks()
        {
            Torii(-58f, 1.0f);
            Torii(-24f, .82f);
            foreach (float z in new[] { -61f, -50f, -38f, -20f, 24f })
            {
                Put("StoneLantern", PathX(z) - 2.5f, z, Random.Range(-15f, 15f), 1f, 1.2f);
                Put("StoneLantern", PathX(z) + 2.5f, z, Random.Range(-15f, 15f), 1f, 1.2f);
            }
            Village.Place(Put, OnGround);
            Put("RedMaple0", Clearing.x + 9.5f, Clearing.y + 4f, 40f, 1.2f, 2.5f);
            foreach (Vector2 plant in StoryPlaces.Mugwort) Taken.Add(new Vector3(plant.x, plant.y, 1.9f)); // nothing grows into it, and one can walk round it
            Put("Rock1", Clearing.x - 8.5f, Clearing.y + 5f, 20f, 1.3f, 2.5f);
        }

        private static void Torii(float z, float scale)
        {
            float slope = Mathf.Atan2(PathX(z + 1f) - PathX(z - 1f), 2f) * Mathf.Rad2Deg;
            GameObject gate = Put("Torii", PathX(z), z, slope, scale, 3f);
            gate.transform.position -= Vector3.up * .05f;
        }

        private static void PlaceNature()
        {
            Scatter(new[] { "Bamboo0", "Bamboo1" }, 95, 1.5f, .8f, 1.25f, (x, z) => { float d = PathDistance(x, z); return z > -52f && z < -8f && d > 3.4f && d < 17f && Trails.IsOutside(x, z, 2f); });
            Scatter(PrefabSetup.Maples, 26, 4.5f, .85f, 1.25f, (x, z) => PathDistance(x, z) > 5.5f && z > -5f && (Vector2.Distance(new Vector2(x, z), Clearing) < 48f || Vector2.Distance(new Vector2(x, z), Trails.Glade) < 17f) && Open(x, z, 2f));
            Scatter(PrefabSetup.Pines, 330, 3.6f, .85f, 1.3f, (x, z) => PathDistance(x, z) > 6f && Open(x, z, 4f));
            Scatter(new[] { "Rock0", "Rock1", "Rock2" }, 34, 2.4f, .35f, 1.4f, (x, z) => PathDistance(x, z) > 3.2f && Open(x, z, 1f));
            Scatter(new[] { "Fern", "Bush", "Fern" }, 170, 1.4f, .5f, .95f, (x, z) => PathDistance(x, z) > 2.7f && Open(x, z, 0f) && Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 72f);
        }

        private static bool Open(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            return Vector2.Distance(p, Clearing) > 9.5f + margin && Village.IsOutside(x, z, margin) && Trails.IsOutside(x, z, margin);
        }

        private static void Scatter(string[] prefabs, int count, float spacing, float minScale, float maxScale, System.Func<float, float, bool> allowed)
        {
            for (int attempt = 0; attempt < count * 40 && count > 0; attempt++)
            {
                float x = Random.Range(-92f, 92f), z = Random.Range(-92f, 92f);
                if (!allowed(x, z) || !IsFree(x, z, spacing)) continue;
                Put(prefabs[Random.Range(0, prefabs.Length)], x, z, Random.Range(0f, 360f), Random.Range(minScale, maxScale), spacing);
                count--;
            }
        }

        private static bool IsFree(float x, float z, float radius)
        {
            foreach (Vector3 t in Taken)
                if (new Vector2(t.x - x, t.y - z).sqrMagnitude < Mathf.Pow(Mathf.Max(radius, t.z), 2f)) return false;
            return true;
        }

        private static GameObject Put(string prefab, float x, float z, float yaw, float scale, float room)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"));
            o.transform.SetPositionAndRotation(OnGround(x, z), Quaternion.Euler(0f, yaw, 0f));
            o.transform.localScale = Vector3.one * scale;
            bool still = !prefab.StartsWith("Fern") && !prefab.StartsWith("Bush");
            if (still) GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.OccludeeStatic);
            Taken.Add(new Vector3(x, z, room));
            return o;
        }

        private static Vector3 OnGround(float x, float z)
        {
            var p = new Vector3(x, 0f, z);
            p.y = _terrain.SampleHeight(p);
            return p;
        }

        private static void PlaceRonin()
        {
            var ronin = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>(Paths.Prefabs + "/Ronin.prefab"));
            ronin.transform.SetPositionAndRotation(OnGround(Trails.Camp.x + 1f, Trails.Camp.y) + Vector3.up * .05f, Quaternion.Euler(0f, 80f, 0f));
            var stops = new Object[3];
            Vector2[] at = { Trails.Camp + new Vector2(1f, 0f), Trails.Camp + new Vector2(-1.5f, 2.5f), Trails.Camp + new Vector2(3.5f, 2.5f) };
            for (int i = 0; i < stops.Length; i++)
            {
                Transform stop = new GameObject("Ronin stop " + i).transform;
                stop.position = OnGround(at[i].x, at[i].y);
                stops[i] = stop;
            }
            Paths.Wire(ronin.GetComponent<EnemyController>(), ("route", stops));
            Paths.Wire(ronin.GetComponent<Combatant>(), ("definition", Paths.Load<CharacterDefinition>(Paths.Data + "/Jubei.asset")));
        }

        /// <summary>Invisible walls on the ridge, until neighbouring regions exist.</summary>
        private static void Fence()
        {
            var walls = new GameObject("Edge of the region");
            for (int i = 0; i < 4; i++)
            {
                var wall = walls.AddComponent<BoxCollider>();
                bool alongX = i < 2;
                float side = i % 2 == 0 ? 1f : -1f;
                wall.center = alongX ? new Vector3(0f, 25f, side * 92f) : new Vector3(side * 92f, 25f, 0f);
                wall.size = alongX ? new Vector3(200f, 90f, 1f) : new Vector3(1f, 90f, 200f);
            }
        }

        private static void Bake()
        {
            var surface = new GameObject("Navigation").AddComponent<NavMeshSurface>();
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = Layers.Scenery;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(Paths.Scenes + "/ValeNavMesh.asset");
            AssetDatabase.CreateAsset(surface.navMeshData, Paths.Scenes + "/ValeNavMesh.asset");
        }
    }
}
