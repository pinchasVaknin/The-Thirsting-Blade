using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    /// <summary>
    /// The cedar forest north of the Vale: ground, the high road (<see cref="CedarRoad"/>), a stream with a bridge, side ways, the wood and those who live alone in it (<see cref="LonelyPlaces"/>). In five pieces, one behind the other, each a scene of its own.
    /// The places on the road are level and open; what stands on them comes later.
    /// </summary>
    internal static class CedarRegion
    {
        private const float MaxHeight = 90f, Level = 22.6f, Deck = 24.2f, Deep = .45f;
        private const int Resolution = 513, Paint = 512;

        /// <summary>From the road to the little shrine, and past the village up to a place with a view.</summary>
        private static readonly Vector2[] ToShrine = { new Vector2(57f, 274f), new Vector2(70f, 281f), new Vector2(83f, 292f), new Vector2(93f, 306f), new Vector2(97f, 317f) },
            ToView = { new Vector2(-64f, 925f), new Vector2(-76f, 938f), new Vector2(-88f, 953f), new Vector2(-97f, 970f) },
            ToBurner = { new Vector2(16.5f, 209f), new Vector2(10f, 214.5f), new Vector2(4.5f, 221f), new Vector2(-2f, 226.5f), new Vector2(-8f, 227f), new Vector2(-11.4f, 231.3f) },
            ToCamp = { new Vector2(45.5f, 633f), new Vector2(51f, 630f), new Vector2(56f, 625f), new Vector2(61.5f, 621.5f), new Vector2(66f, 617f) },
            ToRuin = { new Vector2(57.5f, 757f), new Vector2(50f, 752.5f), new Vector2(43f, 746f), new Vector2(36f, 743f), new Vector2(32f, 740.6f) },
            ToHunter = { new Vector2(43.5f, 1075f), new Vector2(52f, 1078f), new Vector2(61f, 1075f), new Vector2(71f, 1072.5f), new Vector2(78.5f, 1071.4f) };
        private static readonly Vector2[][] SideWays = { ToShrine, ToView, ToBurner, ToCamp, ToRuin, ToHunter, CedarRoad.RoundVillage.Select(p => new Vector2(p.X, p.Z)).ToArray() };
        /// <summary>Level and open: the places on the road, and the lonely ones beside it.</summary>
        private static readonly RoadPlace[] Clearings = CedarRoad.Places.Where(p => p.Name != CedarRoad.Fort.Name).Concat(CedarRoad.Lonely).Append(CedarRoad.Overturned).Append(CedarRoad.Mender).Append(CedarRoad.Bear).Append(CedarRoad.Wolves).ToArray();
        /// <summary>Where a floor lies: no grass comes up through it. Place, how far round it.</summary>
        private static readonly List<Vector3> Floors = new List<Vector3>();
        private static readonly Vector2 Shrine = new Vector2(98f, 322f), View = new Vector2(-98f, 975f);
        private const float ShrineWide = 6.5f, ViewWide = 7f;

        /// <summary>The stream comes from the eastern hills and leaves in the west. It crosses the road once.</summary>
        private static readonly Vector2[] Stream =
        {
            new Vector2(150f, 905f), new Vector2(128f, 893f), new Vector2(105f, 878f), new Vector2(84f, 868f), new Vector2(64f, 848f), new Vector2(44f, 830f), new Vector2(29f, 811f), new Vector2(17.4f, 802.4f),
            new Vector2(4f, 793f), new Vector2(-12f, 774f), new Vector2(-34f, 763f), new Vector2(-56f, 757f), new Vector2(-80f, 742f), new Vector2(-108f, 738f), new Vector2(-150f, 731f)
        };
        private const int Crossing = 7;

        private static readonly List<Vector3> Taken = new List<Vector3>();
        private static Terrain _terrain;
        private static float _south;

        public static string SceneOf(int piece) => "Region_Cedar" + piece;
        public static string DefinitionOf(int piece) => $"{Paths.Data}/Cedar{piece}.asset";
        public static IEnumerable<string> Scenes => Enumerable.Range(0, CedarRoad.Pieces).Select(SceneOf);
        public static string[] Definitions => Enumerable.Range(0, CedarRoad.Pieces).Select(DefinitionOf).ToArray();

        public static void Build()
        {
            DrawMap();
            for (int i = 0; i < CedarRoad.Pieces; i++) Build(i);
        }

        internal static void DrawMap() => Chart.DrawForest(Shrine, Stream, new[] { ToShrine, ToBurner, ToRuin, ToHunter });

        private static void Build(int piece)
        {
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Random.InitState(300 + piece);
            Taken.Clear();
            _south = CedarRoad.South + piece * CedarRoad.Piece;
            Floors.Clear();
            Floors.AddRange(LonelyPlaces.Floors());
            Floors.AddRange(TollPlace.Floors());
            Floors.AddRange(CampPlace.Floors());
            Floors.AddRange(ForestVillagePlace.Floors());
            Floors.AddRange(FortPlace.Floors());
            Floors.Add(new Vector3(CedarRoad.Overturned.X + 1f, CedarRoad.Overturned.Z, 4.5f)); // where the cart lies: RoadTrap puts it there
            (float mx, float mz) = CedarRoad.AtMender(0f, .8f);
            Floors.Add(new Vector3(mx, mz, 1.9f)); // where the man with the sandal has his feet
            _terrain = MakeTerrain(piece);
            var wood = new GameObject("Wood").transform;
            PlaceThings();
            PlaceNature(wood);
            if (Holds(Stream[Crossing].y)) MakeWater(wood);
            Fence(piece);
            ValeRegion.Bake($"Cedar{piece}NavMesh");
            EditorSceneManager.SaveScene(scene, $"{Paths.Scenes}/{SceneOf(piece)}.unity");

            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.sceneName = SceneOf(piece);
            region.center = new Vector3(0f, 0f, _south + CedarRoad.Piece * .5f);
            region.halfSize = new Vector2(CedarRoad.Half, CedarRoad.Piece * .5f);
            (region.loadRadius, region.unloadRadius) = (210f, 260f); // the mist hides everything beyond
            Paths.Save(region, DefinitionOf(piece));
        }

        private static readonly Vector2[] Tracks = CedarRoad.HunterTracks.Select(p => new Vector2(p.X, p.Z)).ToArray();

        private static bool Holds(float z) => z >= _south && z < _south + CedarRoad.Piece;

        // ------------------------------------------------ ground
        private static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));

        /// <summary>The land without its places: it climbs from the Vale to the fort.</summary>
        private static float Hills(float x, float z, float road)
        {
            float climb = 7f + 27f * Smooth(120f, 1230f, z) + 1.6f * Mathf.Sin(z * .021f);
            float rolling = (Mathf.PerlinNoise(x * .011f + 70f, z * .011f + 20f) - .5f) * 9f;
            float bumps = (Mathf.PerlinNoise(x * .055f + 31f, z * .055f) - .5f) * 3f + (Mathf.PerlinNoise(x * .17f, z * .17f + 9f) - .5f) * .7f;
            float higher = Mathf.PerlinNoise(x * .02f + 5f, z * .02f + 90f) * 9f * Smooth(16f, 75f, road);
            float rim = Mathf.Max(Mathf.InverseLerp(104f, 150f, Mathf.Abs(x)), Mathf.InverseLerp(CedarRoad.North - 44f, CedarRoad.North, z));
            return climb + rolling + bumps * Smooth(1f, 11f, road) + higher - .12f * (1f - Smooth(0f, 2f, road)) + 22f * rim * rim * (1f + .5f * Mathf.PerlinNoise(x * .04f, z * .04f + 70f));
        }

        /// <summary>How far to the nearest way that leaves the road.</summary>
        private static float ToSideWay(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Vector2[] way in SideWays) best = Mathf.Min(best, Trails.Distance(way, p));
            return best;
        }

        private static float Height(float x, float z)
        {
            float road = CedarRoad.Distance(x, z), h = Hills(x, z, Mathf.Min(road, ToSideWay(new Vector2(x, z))));
            var p = new Vector2(x, z);
            void Flat(float px, float pz, float wide, float slope, float to) => h = Mathf.Lerp(h, to, 1f - Smooth(wide, wide + slope, Vector2.Distance(p, new Vector2(px, pz))));
            foreach (RoadPlace place in Clearings) Flat(place.X, place.Z, place.Wide, place.Wide * .5f + 14f, Hills(place.X, place.Z, 0f));
            h = TollPlace.Land(p, h, Hills(CedarRoad.TollGate.X, CedarRoad.TollGate.Z, 0f));
            if (z > FortPlan.South - 51f) h = FortPlace.Land(p, h, Yard);
            Flat(Shrine.x, Shrine.y, ShrineWide, 7f, Hills(Shrine.x, Shrine.y, 0f));
            Flat(View.x, View.y, ViewWide, 17f, Hills(View.x, View.y, 0f) + 7f);
            Flat(Stream[Crossing].x, Stream[Crossing].y, 9f, 16f, Deck);
            // The bed of the stream. Beside the road the banks are steep, so that the bridge need not be long.
            float water = Water(p, out float level), bank = Mathf.Lerp(4.5f, 14f, Smooth(3f, 16f, road));
            float deep = Deep * (.6f + .9f * Mathf.PerlinNoise(x * .31f + 4f, z * .31f + 61f)); // pools and shallows
            h = Mathf.Lerp(Mathf.Min(h, level - deep), h, Smooth(2.3f, bank, water));
            // Where the land lies lower than the water it is raised to a bank, or the water would hang in the air.
            h = Mathf.Max(h, Mathf.Lerp(Mathf.Lerp(level - deep, level + .28f, Smooth(2.3f, 4.4f, water)), h, Smooth(8.5f, 20f, water)));
            // At the southern edge it is the land of the Vale that goes on.
            float vale = 1f - Smooth(CedarRoad.South, CedarRoad.South + 45f, z);
            return vale > 0f ? Mathf.Lerp(h, ValeRegion.Land(x, CedarRoad.South), vale) : h;
        }

        internal static float Land(float x, float z) => Height(x, z);

        /// <summary>How high the lowest yard of the fort lies.</summary>
        internal static float Yard => Hills(FortPlan.Gate, FortPlan.South - 16f, 0f);

        /// <summary>How far the middle of the stream is, and how high it stands there.</summary>
        private static float Water(Vector2 p, out float level)
        {
            float best = float.MaxValue, run = 0f, at = 0f;
            for (int i = 0; i + 1 < Stream.Length; i++)
            {
                Vector2 a = Stream[i], along = Stream[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude), far = (p - a - along * t).magnitude;
                if (far < best) (best, at) = (far, run + t * along.magnitude);
                run += along.magnitude;
            }
            _levels ??= Levels();
            float place = Mathf.Clamp(at / Every, 0f, _levels.Length - 1.001f);
            level = Mathf.Lerp(_levels[(int)place], _levels[(int)place + 1], place - (int)place);
            return best;
        }

        private const float Every = 2f;
        private static float[] _levels;

        /// <summary>How high the water stands along its way: as the land lies, but never uphill, and nowhere steeper than it can run. Under the bridge it is given.</summary>
        private static float[] Levels()
        {
            float total = 0f, crossing = 0f;
            for (int i = 0; i + 1 < Stream.Length; i++) { if (i == Crossing) crossing = total; total += Vector2.Distance(Stream[i], Stream[i + 1]); }
            int n = Mathf.CeilToInt(total / Every) + 1, over = Mathf.RoundToInt(crossing / Every);
            var land = new float[n];
            for (int k = 0; k < n; k++)
            {
                float s = Mathf.Min(k * Every, total - .01f);
                int i = 0;
                while (i + 2 < Stream.Length && s > Vector2.Distance(Stream[i], Stream[i + 1])) s -= Vector2.Distance(Stream[i], Stream[++i]);
                Vector2 way = (Stream[i + 1] - Stream[i]).normalized, p = Stream[i] + way * s;
                land[k] = float.MaxValue;
                for (float off = -6f; off <= 6f; off += 3f) land[k] = Mathf.Min(land[k], Hills(p.x + way.y * off, p.y - way.x * off, CedarRoad.Distance(p.x, p.y)) - .35f);
            }
            const float least = .006f * Every, most = .085f * Every;
            var levels = new float[n];
            levels[over] = Level;
            for (int k = over + 1; k < n; k++) levels[k] = k < over + 9 ? levels[k - 1] - least : Mathf.Clamp(land[k], levels[k - 1] - most, levels[k - 1] - least);
            for (int k = over - 1; k >= 0; k--) levels[k] = k > over - 9 ? levels[k + 1] + least : Mathf.Clamp(land[k], levels[k + 1] + least, levels[k + 1] + most);
            var smooth = new float[n];
            for (int k = 0; k < n; k++)
            {
                int wide = Mathf.Min(2, Mathf.Min(k, n - 1 - k));
                for (int j = -wide; j <= wide; j++) smooth[k] += levels[k + j] / (2 * wide + 1);
            }
            return smooth;
        }

        private static Terrain MakeTerrain(int piece)
        {
            var data = new TerrainData { heightmapResolution = Resolution, alphamapResolution = Paint, baseMapResolution = 512 };
            data.size = new Vector3(CedarRoad.Half * 2f, MaxHeight, CedarRoad.Piece);
            data.SetDetailResolution(Paint, 16);
            string path = $"{Paths.Scenes}/Cedar{piece}Terrain.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            float X(int i, int n) => Mathf.Lerp(-CedarRoad.Half, CedarRoad.Half, i / (n - 1f));
            float Z(int j, int n) => _south + CedarRoad.Piece * j / (n - 1f);

            var heights = new float[Resolution, Resolution];
            for (int j = 0; j < Resolution; j++)
            for (int i = 0; i < Resolution; i++)
                heights[j, i] = Height(X(i, Resolution), Z(j, Resolution)) / MaxHeight;
            data.SetHeights(0, 0, heights);

            data.terrainLayers = new[] { "grass", "dirt", "forest", "rock" }.Select(name => Paths.Load<TerrainLayer>($"{Paths.Materials}/{name}.terrainlayer")).ToArray();
            var weights = new float[Paint, Paint, 4];
            var tufts = new int[Paint, Paint];
            for (int j = 0; j < Paint; j++)
            for (int i = 0; i < Paint; i++)
            {
                float x = X(i, Paint), z = Z(j, Paint), ragged = (Mathf.PerlinNoise(x * .5f, z * .5f) - .5f) * 1.3f;
                var p = new Vector2(x, z);
                float road = CedarRoad.Distance(x, z), side = ToSideWay(p), open = 0f, trodden = 0f;
                foreach (RoadPlace place in Clearings)
                {
                    float far = Vector2.Distance(p, new Vector2(place.X, place.Z)) + ragged * 2f;
                    open = Mathf.Max(open, 1f - Smooth(place.Wide - 2f, place.Wide + 5f, far));
                    trodden = Mathf.Max(trodden, (place.Name == CedarRoad.Ruin.Name ? .15f : place.Name == CedarRoad.Overturned.Name ? .3f : .65f) * (1f - Smooth(place.Wide * .35f, place.Wide * .75f, far)));
                }
                open = Mathf.Max(open, FortPlace.Light(p));
                trodden = Mathf.Max(trodden, FortPlace.Trodden(p, ragged));
                float dirt = Mathf.Max(Mathf.Max(1f - Smooth(1.7f, 3.1f, road + ragged), .8f * (1f - Smooth(.5f, 1.4f, side + ragged * .7f))), Mathf.Max(trodden, .3f * (1f - Smooth(.3f, 1.1f, Trails.Distance(Tracks, p) + ragged * .5f))));
                float bed = 1f - Smooth(3f, 5.2f, Water(p, out _) + ragged), rock = Mathf.Max(Mathf.InverseLerp(32f, 44f, data.GetSteepness(i / (Paint - 1f), j / (Paint - 1f))), bed);
                // Under the cedars there is hardly any grass: brown needles and moss. It is green where light falls in, beside the road and in the open places.
                float light = Mathf.Max(open, 1f - Smooth(3f, 11f, road + ragged * 3f)), needles = Mathf.Clamp01(.95f - light * .75f - .35f * Mathf.PerlinNoise(x * .045f + 3f, z * .045f + 8f) * (1f - light));
                float left = 1f - dirt;
                weights[j, i, 1] = dirt;
                weights[j, i, 3] = left * rock;
                left *= 1f - rock;
                weights[j, i, 2] = left * needles;
                weights[j, i, 0] = left * (1f - needles);
                float lush = left * light;
                tufts[j, i] = lush > .7f ? 2 : lush > .35f ? 1 : left > .8f && Mathf.PerlinNoise(x * .11f + 50f, z * .11f) > .68f && road < 60f ? 1 : 0;
                if (Trails.Distance(Tracks, p) < 1.1f) tufts[j, i] = 0; // the prints are to be seen
                foreach (Vector3 floor in Floors) if ((new Vector2(floor.x, floor.y) - p).sqrMagnitude < floor.z * floor.z) tufts[j, i] = 0;
            }
            data.SetAlphamaps(0, 0, weights);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = new[] { ValeRegion.Grass() };
            data.SetDetailLayer(0, 0, 0, tufts);

            Terrain terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
            terrain.name = "Ground " + piece;
            terrain.transform.position = new Vector3(-CedarRoad.Half, 0f, _south);
            ValeRegion.Look(terrain);
            terrain.allowAutoConnect = true; // the pieces know each other as soon as two are loaded, and draw their common edge alike
            CloseSeam(piece);
            return terrain;
        }

        /// <summary>A strip of dark earth lying just below both grounds along the southern edge: where they are drawn with different corners there is a small step, and the sky would shine through under it.</summary>
        private static void CloseSeam(int piece)
        {
            const int along = 513, across = 7;
            const float half = 2.7f, below = .10f;
            var points = new List<Vector3>();
            var faces = new List<int>();
            for (int i = 0; i < along; i++)
            for (int j = 0; j < across; j++)
            {
                float x = Mathf.Lerp(-CedarRoad.Half, CedarRoad.Half, i / (along - 1f)), z = _south + Mathf.Lerp(-half, half, j / (across - 1f));
                points.Add(new Vector3(x, (z < CedarRoad.South ? ValeRegion.Land(x, z) : Height(x, z)) - below, z));
                int f = points.Count - 1;
                if (i > 0 && j > 0) faces.AddRange(new[] { f - across - 1, f - across, f, f - across - 1, f, f - 1 });
            }
            var mesh = new Mesh { name = "Seam" };
            mesh.SetVertices(points);
            mesh.SetNormals(points.ConvertAll(_ => Vector3.up));
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            string path = $"{Paths.Scenes}/Cedar{piece}Seam.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var seam = new GameObject("Seam", typeof(MeshFilter), typeof(MeshRenderer));
            seam.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = seam.GetComponent<MeshRenderer>();
            look.sharedMaterial = ArtSetup.Material("under_ground");
            look.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------ things
        private static Vector3 OnGround(float x, float z)
        {
            var p = new Vector3(x, 0f, z);
            p.y = _terrain.SampleHeight(p);
            return p;
        }

        private static void PlaceThings()
        {
            Vector2 over = Stream[Crossing];
            if (Holds(over.y))
            {
                CedarRoad.Distance(over.x, over.y, out float along);
                (float ax, float az) = CedarRoad.At(along - 4f);
                (float bx, float bz) = CedarRoad.At(along + 4f);
                (float x, float z) = CedarRoad.At(along);
                GameObject bridge = Put("Bridge", x, z, Mathf.Atan2(bx - ax, bz - az) * Mathf.Rad2Deg, 1f, 6f, null);
                bridge.transform.position = new Vector3(x, Deck - .10f, z);
            }
            if (Holds(Shrine.y))
            {
                float back = Mathf.Atan2(ToShrine[3].x - Shrine.x, ToShrine[3].y - Shrine.y) * Mathf.Rad2Deg; // it looks to whoever comes up the path
                Put("Hokora", Shrine.x, Shrine.y + 1.5f, back, 1f, 3f, null);
                var place = new GameObject(CedarRoad.Shrine).AddComponent<StoryPlace>();
                place.transform.SetPositionAndRotation(OnGround(Shrine.x, Shrine.y + 1.5f), Quaternion.Euler(0f, back, 0f));
                Paths.Wire(place, ("called", CedarRoad.Shrine), ("reach", 2.6f));
                Put("Torii", 78f, 287.8f, 48f, .62f, 3f, null);
                foreach (float s in new[] { -1f, 1f }) Put("StoneLantern", Shrine.x + s * 1.9f, Shrine.y - .6f, 10f * s, .85f, 1.4f, null);
                Put("RedMaple1", Shrine.x + 5.6f, Shrine.y + 5f, 60f, 1.1f, 3f, null);
            }
            if (Holds(CedarRoad.Hunter.Z)) HuntTracks.Place(OnGround);
            TollPlace.Place(Holds, (prefab, x, z, yaw, room) => Put(prefab, x, z, yaw, 1f, room, null), OnGround);
            CampPlace.Place(Holds, (prefab, x, z, yaw, room) => Put(prefab, x, z, yaw, 1f, room, null), OnGround);
            ForestVillagePlace.Place(Holds, (prefab, x, z, yaw, room) => Put(prefab, x, z, yaw, 1f, room, null), OnGround);
            FortPlace.Place(Holds, (prefab, x, z, yaw, room) => Put(prefab, x, z, yaw, 1f, room, null), OnGround);
            if (Holds(CedarRoad.Mender.Z))
            {
                Put("FallenTrunk", CedarRoad.Mender.X, CedarRoad.Mender.Z, CedarRoad.MenderYaw, 1f, 2.6f, null);
                (float fx, float fz) = CedarRoad.AtMender(-2.5f, -.7f);
                Put("WoodFern0", fx, fz, 40f, 1f, .8f, null);
                (fx, fz) = CedarRoad.AtMender(1.3f, -.95f);
                Put("WoodFern1", fx, fz, 150f, .85f, .8f, null);
            }
            LonelyPlaces.Place(Holds, (prefab, x, z, yaw, room) => Put(prefab, x, z, yaw, 1f, room, null), OnGround);
            if (Holds(View.y))
            {
                Put("RedMaple0", View.x + 6.5f, View.y + 4f, 200f, 1.25f, 3f, null);
                Put("Rock1", View.x - 2.8f, View.y - 3.5f, 40f, 1.1f, 2.5f, null);
            }
        }

        /// <summary>A ribbon that lies in the bed, wider than the water: the land covers its edges. Its corners know how deep it is there (red), how wild (green: it falls, or a stone stands in it) and which way it runs (texture).</summary>
        private static void MakeWater(Transform wood)
        {
            Scatter(wood, new[] { "Rock0", "Rock2" }, 16, 2.5f, .22f, .5f, (x, z, road) => Water(new Vector2(x, z), out _) < 2.2f && road > 6f);
            var stones = new List<Vector3>(); // place and how far from its middle it reaches
            foreach (Transform one in wood)
                if (one.name.StartsWith("Rock") && Water(new Vector2(one.position.x, one.position.z), out _) < 5f) stones.Add(new Vector3(one.position.x, one.position.z, one.GetComponentInChildren<Renderer>().bounds.extents.magnitude * .58f));
            var middle = new List<Vector3>();
            const int across = 24;
            const float half = 8f;
            var points = new List<Vector3>();
            var where = new List<Vector2>();
            var depth = new List<Color>();
            var faces = new List<int>();
            var dry = new List<bool>();
            float run = 0f;
            for (int i = 0; i + 1 < Stream.Length; i++)
            {
                Vector2 Way(int k) => (Stream[Mathf.Min(k + 1, Stream.Length - 1)] - Stream[Mathf.Max(k - 1, 0)]).normalized;
                float long_ = (Stream[i + 1] - Stream[i]).magnitude;
                int n = Mathf.CeilToInt(long_ / .8f);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    Vector2 at = Vector2.Lerp(Stream[i], Stream[i + 1], t), way = Vector2.Lerp(Way(i), Way(i + 1), t).normalized, side = new Vector2(way.y, -way.x);
                    Water(at, out float level);
                    Water(at + way * 2f, out float below);
                    float falls = .42f * Mathf.InverseLerp(.06f, .17f, level - below) * Mathf.Lerp(.35f, 1.25f, Mathf.PerlinNoise(run * .16f, 3.7f)); // torn in places, never white all over
                    if (k % 3 == 0) middle.Add(new Vector3(at.x, level, at.y));
                    for (int c = 0; c <= across; c++)
                    {
                        float off = Mathf.Lerp(-half, half, c / (float)across);
                        Vector2 p = at + side * off;
                        points.Add(new Vector3(p.x, level, p.y));
                        where.Add(new Vector2(off, run + t * long_) * .25f);
                        float deep = level - Height(p.x, p.y), wild = falls;
                        foreach (Vector3 stone in stones)
                        {
                            Vector2 from = p - new Vector2(stone.x, stone.y);
                            float behind = Vector2.Dot(from, way), beside = Vector2.Dot(from, side);
                            if (behind > 0f) behind *= .38f; // it is drawn out with the water
                            wild = Mathf.Max(wild, 1f - Smooth(stone.z * .8f, stone.z + .75f, Mathf.Sqrt(behind * behind + beside * beside)));
                        }
                        dry.Add(deep < -.3f);
                        depth.Add(new Color(Mathf.Clamp01(deep / .6f), wild, 0f, 1f));
                        int f = points.Count - 1, back = f - across - 1;
                        if (c > 0 && back > 0 && !(dry[f] && dry[f - 1] && dry[back] && dry[back - 1])) faces.AddRange(new[] { back - 1, back, f, back - 1, f, f - 1 });
                    }
                }
                run += long_;
            }
            if (Vector3.Cross(points[faces[1]] - points[faces[0]], points[faces[2]] - points[faces[0]]).y < 0f) faces.Reverse();
            var mesh = new Mesh { name = "Stream" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, where);
            mesh.SetColors(depth);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            string path = Paths.Scenes + "/Stream.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var water = new GameObject("Stream", typeof(MeshFilter), typeof(MeshRenderer));
            water.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = water.GetComponent<MeshRenderer>();
            look.sharedMaterial = ArtSetup.Material("stream");
            look.shadowCastingMode = ShadowCastingMode.Off;
            water.layer = 4; // it does not mirror itself
            var sound = new GameObject("Voice of the stream").AddComponent<AudioSource>();
            sound.transform.SetParent(water.transform, false);
            (sound.clip, sound.loop, sound.playOnAwake, sound.volume, sound.spatialBlend, sound.minDistance, sound.maxDistance, sound.dopplerLevel, sound.spread) = (PrefabSetup.Sound("brook"), true, true, .5f, 1f, 2.5f, 34f, 0f, 90f);
            water.AddComponent<Brook>().Lies(middle.ToArray(), sound);
        }

        // ------------------------------------------------ the wood
        private static bool Open(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            // Trees were felled below the place with the view, so that the village is seen from there.
            Vector2 look = new Vector2(CedarRoad.Village.X, CedarRoad.Village.Z) - View;
            float t = Vector2.Dot(p - View, look) / look.sqrMagnitude;
            if (margin > 2f && t > 0f && t < 1f && (p - View - look * t).magnitude < 6f + 14f * t) return false;
            foreach (RoadPlace place in Clearings) if (Vector2.Distance(p, new Vector2(place.X, place.Z)) < place.Wide + margin) return false;
            return TollPlace.IsOpen(p, margin) && FortPlace.IsOpen(p, margin) && Vector2.Distance(p, Shrine) > ShrineWide + margin * .5f && Vector2.Distance(p, View) > ViewWide + margin * .5f && ToSideWay(p) > 1.7f + margin * .3f && Trails.Distance(Tracks, p) > 1.3f + margin * .3f && Water(p, out _) > 3.2f + margin * .5f;
        }

        private static void PlaceNature(Transform wood)
        {
            // Old cedars stand in two rows where the road begins, planted by somebody long dead.
            for (float s = 30f; s < CedarRoad.TollGate.Along - 24f; s += 8.5f)
            {
                (float ax, float az) = CedarRoad.At(s - 2f);
                (float bx, float bz) = CedarRoad.At(s + 2f);
                Vector2 way = new Vector2(bx - ax, bz - az).normalized, middle = new Vector2(ax + bx, az + bz) * .5f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 at = middle + new Vector2(way.y, -way.x) * side * Random.Range(4.7f, 5.4f) + way * Random.Range(-1f, 1f);
                    float yaw = Random.Range(0f, 360f), size = Random.Range(.92f, 1.12f);
                    if (Random.value > .12f && Holds(at.y) && Open(at.x, at.y, 1f)) Put("Cedar2", at.x, at.y, yaw, size, 4f, wood);
                }
            }
            // The wood: thick beside the road, where it is seen, thinner behind.
            const float cell = 6.2f;
            for (float cz = _south + cell * .5f; cz < _south + CedarRoad.Piece; cz += cell)
            for (float cx = -138f; cx < 138f; cx += cell)
            {
                float x = cx + Random.Range(-2.4f, 2.4f), z = cz + Random.Range(-2.4f, 2.4f), yaw = Random.Range(0f, 360f), size = Random.Range(.8f, 1.15f), chance = Random.value;
                int kind = Random.value < .5f ? 0 : Random.value < .75f ? 1 : 2;
                float road = CedarRoad.Distance(x, z), wanted = road < 40f ? .84f : road < 75f ? .62f : .36f;
                if (chance > wanted || road < 5.2f || !Holds(z) || !Open(x, z, 3f) || !IsFree(x, z, 3.4f)) continue;
                Put("Cedar" + kind, x, z, yaw, size, 3.4f, wood);
            }
            Scatter(wood, PrefabSetup.Maples, 9, 6f, .85f, 1.2f, (x, z, road) => road > 6f && road < 24f && Open(x, z, 1.5f));
            Scatter(wood, new[] { "Rock0", "Rock1", "Rock2" }, 34, 2.4f, .4f, 1.5f, (x, z, road) => road > 3.8f && road < 70f && Open(x, z, 1f));
            Scatter(wood, new[] { "Rock0", "Rock2" }, 26, 1.2f, .25f, .7f, (x, z, road) => Water(new Vector2(x, z), out _) is > 2f and < 4.2f && road > 4f);
            Scatter(wood, new[] { "WoodFern0", "WoodFern1", "WoodFern1", "Bush" }, 330, 1f, .75f, 1.25f, (x, z, road) => road > 3.4f && road < 26f && Open(x, z, .5f) && Mathf.PerlinNoise(x * .09f + 12f, z * .09f + 40f) > .46f); // they stand in groups
        }

        private static void Scatter(Transform wood, string[] prefabs, int count, float spacing, float minScale, float maxScale, System.Func<float, float, float, bool> allowed)
        {
            for (int attempt = 0; attempt < count * 40 && count > 0; attempt++)
            {
                float x = Random.Range(-130f, 130f), z = Random.Range(_south, _south + CedarRoad.Piece);
                if (!allowed(x, z, CedarRoad.Distance(x, z)) || !IsFree(x, z, spacing)) continue;
                Put(prefabs[Random.Range(0, prefabs.Length)], x, z, Random.Range(0f, 360f), Random.Range(minScale, maxScale), spacing, wood);
                count--;
            }
        }

        internal static bool IsFree(float x, float z, float radius)
        {
            foreach (Vector3 t in Taken)
                if (new Vector2(t.x - x, t.y - z).sqrMagnitude < Mathf.Pow(Mathf.Max(radius, t.z), 2f)) return false;
            return true;
        }

        private static GameObject Put(string prefab, float x, float z, float yaw, float scale, float room, Transform into)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(Paths.Load<GameObject>($"{Paths.Prefabs}/{prefab}.prefab"), into);
            o.transform.SetPositionAndRotation(OnGround(x, z), Quaternion.Euler(0f, yaw, 0f));
            o.transform.localScale = Vector3.one * scale;
            Taken.Add(new Vector3(x, z, room));
            return o;
        }

        /// <summary>Invisible walls on the hills. In the south there is a gap for the road.</summary>
        private static void Fence(int piece)
        {
            var walls = new GameObject("Edge of the forest");
            void Wall(float x, float z, float wide, float deep)
            {
                var wall = walls.AddComponent<BoxCollider>();
                (wall.center, wall.size) = (new Vector3(x, 45f, z), new Vector3(wide, 130f, deep));
            }
            foreach (float side in new[] { -1f, 1f }) Wall(side * 136f, _south + CedarRoad.Piece * .5f, 1f, CedarRoad.Piece);
            if (piece == 0) foreach (float side in new[] { -1f, 1f }) Wall(ValeRegion.Gap.x + side * (ValeRegion.GapWide * .5f + 85f), CedarRoad.South, 170f, 1f);
            if (piece == CedarRoad.Pieces - 1) Wall(0f, CedarRoad.North - 10f, 300f, 1f);
        }
    }
}
