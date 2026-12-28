using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Draws the map of the region from what really stands in it, in ink on paper: the lie of the land, paths, trees, rocks, houses. What of it is seen is decided in the game (<see cref="MapView"/>).
    /// </summary>
    internal static class Chart
    {
        private const int Size = 1024;
        private const float Half = 92f;
        private static readonly Color Ink = new Color(.17f, .13f, .10f), Paper = new Color(.83f, .75f, .60f);
        private static Color[] _page;

        public static void Describe(RegionDefinition region, Vector2 clearing, Func<float, float> pathX)
        {
            region.map = Paths.Load<Texture2D>(Paths.Textures + "/chart_vale.png");
            (region.mapCorner, region.mapWide) = (Vector2.one * -Half, Half * 2f);
            RegionDefinition.Landmark Mark(string name, float x, float z) => new RegionDefinition.Landmark { name = name, at = new Vector2(x, z) };
            region.landmarks = new[]
            {
                Mark("Shrine gate", pathX(-58f), -58f), Mark("Bamboo grove", pathX(-34f) + 9f, -34f), Mark("Clearing", clearing.x, clearing.y), Mark("Village gate", -7.75f, 32f), Mark("Well", -14.2f, 48.6f),
                Mark("Smithy", -22f, 54f), Mark("Shop", -9f, 58.5f), Mark("Farmhouse", 15f, 47f), Mark("Field", 11f, 26f), Mark("Empty cottage", 34f, 51f), Mark("Glade", Trails.Glade.x, Trails.Glade.y), Mark("Camp by the cart road", Trails.Camp.x, Trails.Camp.y)
            };
        }

        /// <param name="paths">How far a point is from the nearest path or street.</param>
        public static void Draw(Terrain terrain, Func<Vector2, float> paths)
        {
            _page = new Color[Size * Size];
            for (int i = 0; i < _page.Length; i++) _page[i] = Sheet(i % Size, i / Size);
            Write("chart_paper");
            Land(terrain, paths);
            var all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null).OrderByDescending(t => t.position.z).ToArray();
            foreach (Transform t in all) if (t.name.StartsWith("Crops")) Furrow(t);
            foreach (Transform t in all) if (t.name.StartsWith("BambooFence") || t.name.StartsWith("BrushFence")) Stroke(At(t.TransformPoint(Vector3.left * 1.3f)), At(t.TransformPoint(Vector3.right * 1.3f)), 1.1f, Ink, .7f);
            foreach (Transform t in all) Thing(t);
            Write("chart_vale");
            _page = null;
        }

        private static Vector2 At(Vector3 world) => new Vector2((world.x + Half) / (2f * Half) * Size, (world.z + Half) / (2f * Half) * Size);
        private static Vector2 Ground(float px, float py) => new Vector2(px / Size * 2f * Half - Half, py / Size * 2f * Half - Half);
        private static float Noise(float x, float y, float each) => Mathf.PerlinNoise(x / each + 31f, y / each + 7f) - .5f;

        private static Color Sheet(int x, int y)
        {
            float fibre = Noise(x, y, 3f) * .035f + Noise(x, y * 5f, 40f) * .04f, stain = Noise(x, y, 190f) * .16f + Noise(x, y, 60f) * .07f;
            Color c = Paper * (1f + fibre + stain);
            c.b *= 1f - .25f * Mathf.Max(0f, -stain * 3f);
            c.a = 1f;
            return c;
        }

        private static void Land(Terrain terrain, Func<Vector2, float> paths)
        {
            var heights = new float[Size + 1, Size + 1];
            for (int y = 0; y <= Size; y++)
            for (int x = 0; x <= Size; x++) { Vector2 g = Ground(x, y); heights[y, x] = terrain.SampleHeight(new Vector3(g.x, 0f, g.y)); }
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float h = heights[y, x], dx = (heights[y, x + 1] - h), dy = (heights[y + 1, x] - h), slope = new Vector2(dx, dy).magnitude;
                Blend(x, y, Ink, Mathf.Clamp01((dx * .7f - dy * .7f) * 1.3f) * .55f); // the light comes from the upper left
                Blend(x, y, Color.white, Mathf.Clamp01((dy * .7f - dx * .7f) * 1.3f) * .22f);
                float level = h / 2f, off = Mathf.Abs(level - Mathf.Round(level)) * 2f / Mathf.Max(slope, .004f);
                if (off < 1f && slope > .006f) Blend(x, y, new Color(.42f, .28f, .17f), (1f - off) * .30f); // a line for every two metres
                Vector2 g = Ground(x + .5f, y + .5f);
                float wild = Noise(x, y, 9f) * 1.1f, way = Mathf.Min(paths(g) - 1.5f, Trails.Distance(Trails.CartRoad, g) - 1.05f) + wild, trail = Trails.Distance(Trails.ToGlade, g) - .7f + wild * .5f;
                float open = Mathf.Min(Vector2.Distance(g, Trails.Glade) - Trails.GladeWide, Vector2.Distance(g, Trails.Camp) - 7f) + wild * 2f, to = Mathf.Min(way, trail);
                Blend(x, y, new Color(.95f, .89f, .75f), Mathf.Clamp01(-to * 3f + .4f) * .85f);
                Blend(x, y, Ink, Mathf.Clamp01(1f - Mathf.Abs(to - .12f) * 5f) * .55f);
                Blend(x, y, new Color(.95f, .89f, .75f), Mathf.Clamp01(-open) * .30f);
            }
        }

        private static void Thing(Transform t)
        {
            string name = t.name;
            Vector2 at = At(t.position);
            float size = t.localScale.x;
            if (name.StartsWith("BlackPine")) Pine(at, 10.5f * size);
            else if (name.StartsWith("RedMaple")) Maple(at, 7.5f * size);
            else if (name.StartsWith("Bamboo") && !name.StartsWith("BambooF")) Bamboo(at, 11f * size);
            else if (name.StartsWith("Rock")) { if (size > .7f) Rock(at, 4f * size); }
            else if (name.StartsWith("Minka")) House(t, 7.6f, 5.6f, new Color(.62f, .47f, .28f));
            else if (name.StartsWith("Cottage")) House(t, 5.0f, 3.9f, new Color(.62f, .47f, .28f));
            else if (name.StartsWith("Shop") || name.StartsWith("Storehouse")) House(t, name[1] == 'h' ? 5.4f : 3.6f, name[1] == 'h' ? 4f : 3.4f, new Color(.36f, .40f, .44f));
            else if (name.StartsWith("Smithy") || name.StartsWith("Barn")) House(t, 4.6f, 3.6f, new Color(.48f, .38f, .30f));
            else if (name.StartsWith("Torii")) Torii(at, 13f, new Color(.60f, .16f, .09f));
            else if (name.StartsWith("VillageGate")) Torii(at, 12f, Ink);
            else if (name.StartsWith("Well")) { Disc(at, 5f, Ink, .9f); Disc(at, 3.4f, new Color(.35f, .48f, .55f), 1f); }
        }

        // ------------------------------------------------ the brush
        private static void Blend(int x, int y, Color c, float a)
        {
            if (a <= 0f || x < 0 || y < 0 || x >= Size || y >= Size) return;
            Color was = _page[y * Size + x];
            _page[y * Size + x] = new Color(Mathf.Lerp(was.r, c.r, a), Mathf.Lerp(was.g, c.g, a), Mathf.Lerp(was.b, c.b, a), 1f);
        }

        /// <param name="distance">How far a point is outside the shape, in points of the picture; below 0 inside.</param>
        private static void Fill(Vector2 from, Vector2 to, Func<Vector2, float> distance, Color c, float a)
        {
            for (int y = Mathf.FloorToInt(from.y); y <= to.y; y++)
            for (int x = Mathf.FloorToInt(from.x); x <= to.x; x++) Blend(x, y, c, Mathf.Clamp01(.5f - distance(new Vector2(x + .5f, y + .5f))) * a);
        }

        private static void Disc(Vector2 at, float r, Color c, float a) => Fill(at - Vector2.one * (r + 1f), at + Vector2.one * (r + 1f), p => Vector2.Distance(p, at) - r, c, a);

        private static void Stroke(Vector2 a, Vector2 b, float wide, Color c, float alpha) =>
            Fill(Vector2.Min(a, b) - Vector2.one * (wide + 1f), Vector2.Max(a, b) + Vector2.one * (wide + 1f), p => { Vector2 d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(.01f, d.sqrMagnitude))).magnitude - wide; }, c, alpha);

        private static void Shape(Vector2[] corners, Color c, float alpha, float rim = 1f)
        {
            Vector2 low = corners.Aggregate(Vector2.Min), high = corners.Aggregate(Vector2.Max), middle = corners.Aggregate((a, b) => a + b) / corners.Length;
            float Out(Vector2 p)
            {
                float most = float.MinValue;
                for (int i = 0; i < corners.Length; i++)
                {
                    Vector2 a = corners[i], d = (corners[(i + 1) % corners.Length] - a).normalized, n = new Vector2(d.y, -d.x);
                    if (Vector2.Dot(middle - a, n) > 0f) n = -n;
                    most = Mathf.Max(most, Vector2.Dot(p - a, n));
                }
                return most;
            }
            Fill(low - Vector2.one * 2f, high + Vector2.one * 2f, Out, c, alpha);
            if (rim > 0f) Fill(low - Vector2.one * 3f, high + Vector2.one * 3f, p => Mathf.Abs(Out(p)) - rim, Ink, .9f);
        }

        private static void Pine(Vector2 at, float s)
        {
            float lean = Noise(at.x, at.y, 5f) * 2f;
            Stroke(at, at + Vector2.up * s * .4f, .8f, Ink, .85f);
            for (int i = 0; i < 3; i++)
            {
                float y = at.y + s * (.22f + .28f * i), w = s * (.46f - .12f * i);
                Shape(new[] { new Vector2(at.x - w, y), new Vector2(at.x + w, y), new Vector2(at.x + lean * .3f, y + s * .42f) }, new Color(.29f, .35f, .25f), .92f, 0f);
                Stroke(new Vector2(at.x - w, y), new Vector2(at.x + w, y), .55f, Ink, .75f);
            }
        }

        private static void Maple(Vector2 at, float s)
        {
            Stroke(at, at + Vector2.up * s * .7f, .8f, Ink, .85f);
            foreach (Vector2 p in new[] { new Vector2(-.45f, .8f), new Vector2(.45f, .85f), new Vector2(0f, 1.2f), new Vector2(0f, .75f) }) { Disc(at + p * s, s * .47f, new Color(.32f, .11f, .06f), .75f); Disc(at + p * s + new Vector2(-.4f, .5f), s * .39f, new Color(.70f, .27f, .12f), .9f); }
        }

        private static void Bamboo(Vector2 at, float s)
        {
            for (int i = -1; i <= 1; i++)
            {
                Vector2 foot = at + Vector2.right * i * 1.9f, top = foot + new Vector2(i * 1.4f, s * (1f - .13f * Mathf.Abs(i)));
                Stroke(foot, top, .5f, new Color(.30f, .38f, .18f), .85f);
                Stroke(top, top + new Vector2(2.2f, -1.7f), .6f, new Color(.30f, .38f, .18f), .8f);
                Stroke(Vector2.Lerp(foot, top, .7f), Vector2.Lerp(foot, top, .7f) + new Vector2(-2.2f, -1.4f), .6f, new Color(.30f, .38f, .18f), .8f);
            }
        }

        private static void Rock(Vector2 at, float s) =>
            Shape(new[] { at + new Vector2(-s, 0f), at + new Vector2(-s * .5f, s * .85f), at + new Vector2(s * .4f, s), at + new Vector2(s, s * .3f), at + new Vector2(s * .8f, -s * .1f) }, new Color(.58f, .55f, .50f), 1f, .6f);

        /// <summary>From above: the roof, its ridge, and the side that lies in the shade.</summary>
        private static void House(Transform t, float halfWide, float halfDeep, Color roof)
        {
            Vector2 P(float x, float z) => At(t.TransformPoint(new Vector3(x, 0f, z)));
            Vector2[] north = { P(-halfWide, 0f), P(halfWide, 0f), P(halfWide, -halfDeep), P(-halfWide, -halfDeep) }, south = { P(-halfWide, 0f), P(halfWide, 0f), P(halfWide, halfDeep), P(-halfWide, halfDeep) };
            Fill(At(t.position) - Vector2.one * 60f, At(t.position) + Vector2.one * 60f, p => { Vector3 l = t.InverseTransformPoint(new Vector3(Ground(p.x - 3f, p.y + 3f).x, t.position.y, Ground(p.x - 3f, p.y + 3f).y)); return Mathf.Max(Mathf.Abs(l.x) - halfWide, Mathf.Abs(l.z) - halfDeep) * 5.5f; }, Ink, .30f);
            Shape(north, roof * .74f, 1f);
            Shape(south, roof, 1f);
            for (int i = 1; i < 8; i++) { float x = Mathf.Lerp(-halfWide, halfWide, i / 8f); Stroke(P(x, -halfDeep), P(x, halfDeep), .35f, Ink, .28f); }
            Stroke(P(-halfWide, 0f), P(halfWide, 0f), 1.5f, Ink, .9f);
        }

        private static void Torii(Vector2 at, float s, Color c)
        {
            foreach (float x in new[] { -.36f, .36f }) Stroke(at + new Vector2(x * s, 0f), at + new Vector2(x * s, s * .8f), 1.2f, c, 1f);
            Stroke(at + new Vector2(-.42f * s, s * .56f), at + new Vector2(.42f * s, s * .56f), .9f, c, 1f);
            Stroke(at + new Vector2(-.62f * s, s * .86f), at + new Vector2(.62f * s, s * .86f), 1.5f, c, 1f);
        }

        private static void Furrow(Transform t)
        {
            Vector2 a = At(t.TransformPoint(Vector3.left * 2f)), b = At(t.TransformPoint(Vector3.right * 2f));
            Stroke(a, b, 1.1f, new Color(.50f, .37f, .23f), .85f);
            for (int i = 0; i < 6; i++) Disc(Vector2.Lerp(a, b, (i + .5f) / 6f) + Vector2.up, 1.1f, new Color(.33f, .42f, .20f), .9f);
        }

        private static void Write(string name)
        {
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            picture.SetPixels(_page);
            string path = $"{Paths.Textures}/{name}.png";
            File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.wrapMode == TextureWrapMode.Clamp && importer.maxTextureSize == 2048) return;
            (importer.wrapMode, importer.maxTextureSize, importer.textureCompression) = (TextureWrapMode.Clamp, 2048, TextureImporterCompression.CompressedHQ);
            importer.SaveAndReimport();
        }
    }
}
