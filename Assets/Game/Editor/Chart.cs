using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using V = UnityEngine.Vector2;

namespace Game.EditorTools
{
    /// <summary>
    /// Paints the map of the region from what really stands in it, as maps were painted in the days of the samurai: roads seen from above, but hills, trees and houses
    /// as one sees them standing before them, with a brush, black ink and three or four thin colours, on a sheet that has been folded and carried about.
    /// What of it is seen is decided in the game (<see cref="MapView"/>).
    /// </summary>
    internal static partial class Chart
    {
        private const int Points = 1024, Pixels = 2048;
        private const float Half = 92f;
        private static readonly Color Ink = new Color(.10f, .085f, .08f), Grey = new Color(.42f, .40f, .38f), Paper = new Color(.80f, .70f, .52f), Clean = new Color(.86f, .775f, .605f);
        private static readonly Color Green = new Color(.46f, .60f, .47f), Blue = new Color(.47f, .60f, .64f), Earth = new Color(.76f, .57f, .38f), Red = new Color(.82f, .27f, .17f), Straw = new Color(.80f, .63f, .40f);
        private static Brush _brush;

        public static RegionDefinition.Landmark[] Landmarks(V clearing, Func<float, float> pathX)
        {
            RegionDefinition.Landmark Mark(string name, float x, float z) => new RegionDefinition.Landmark { name = name, at = new V(x, z) };
            return new[]
            {
                Mark("Shrine gate", pathX(-58f), -58f), Mark("Bamboo grove", pathX(-34f) + 9f, -34f), Mark("Clearing", clearing.x, clearing.y), Mark("Village gate", -20f, 23f), Mark("Well", -14.2f, 48.6f), Mark(Game.Core.LessonWords.Place, 8f, 31.6f),
                Mark("Smithy", -22f, 54f), Mark("Shop", -9f, 58.5f), Mark("Farmhouse", 15f, 47f), Mark("Field", 13f, 22f), Mark("Empty cottage", 34f, 51f), Mark("Glade", Trails.Glade.x, Trails.Glade.y), Mark("Camp by the cart road", Trails.Camp.x, Trails.Camp.y)
            };
        }

        public static void Describe(RegionDefinition region, RegionDefinition.Landmark[] landmarks)
        {
            region.map = Paths.Load<Texture2D>(Paths.Textures + "/chart_vale.png");
            region.mapNames = Paths.Load<Texture2D>(Paths.Textures + "/chart_vale_names.png");
            (region.mapCorner, region.mapWide, region.landmarks) = (V.one * -Half, Half * 2f, landmarks);
        }

        /// <param name="paths">How far a point is from the nearest path or street.</param>
        public static void Draw(Terrain terrain, Func<V, float> paths, RegionDefinition.Landmark[] landmarks)
        {
            (_corner, _size) = (V.one * -Half, V.one * Half * 2f);
            _brush = new Brush(Pixels, Pixels, Points);
            _brush.Everywhere((x, y, _) => Sheet(x, y));
            Frame("The Vale");
            Save("chart_paper", _brush, false);
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent == null).OrderByDescending(t => t.position.z).ThenBy(t => t.position.x).ToArray();
            _brush.Again(3);
            Ground(all, paths);
            Roads();
            foreach (Transform t in all) if (t.name.StartsWith("Crops")) Furrow(t);
            // From north to south: what is nearer stands before what is further away.
            var standing = all.Select(t => (t.position.z, (Action)(() => Thing(t)))).Concat(Hills(terrain, paths, all)).OrderByDescending(s => s.Item1);
            Color[] bare = (Color[])_brush.Page.Clone();
            foreach ((float _, Action paints) in standing) paints();
            Within(bare);
            Frame("The Vale");
            Worn();
            Save("chart_vale", _brush, false);
            Names(landmarks, "chart_vale_names");
            _brush = null;
        }

        /// <summary>The land on the sheet: its south-western corner, and how wide and how long it is.</summary>
        private static V _corner = V.one * -Half, _size = V.one * Half * 2f;
        private static V At(Vector3 world) => new V((world.x - _corner.x) / _size.x * Points, (world.z - _corner.y) / _size.y * Points);
        private static V At(V world) => At(new Vector3(world.x, 0f, world.y));
        private static V World(V point) => point / Points * 2f * Half - V.one * Half;
        private static float Noise(float x, float y, float each) => Brush.Noise(x, y, each);

        // ------------------------------------------------ the sheet
        private static Color Sheet(float x, float y)
        {
            float fibre = Noise(x, y * 6f, 2.5f) * .05f + Noise(x * 7f, y, 3f) * .03f, stain = Noise(x, y, 210f) * .20f + Noise(x + 400f, y, 70f) * .09f + Noise(x, y, 16f) * .03f;
            Color c = Paper * (1f + fibre + stain);
            float rim = Mathf.Min(Mathf.Min(x, y), Mathf.Min(Points - x, Points - y)) + Noise(x, y, 45f) * 60f, old = Mathf.SmoothStep(1f, 0f, rim / 90f);
            c = Color.Lerp(c, new Color(c.r * .66f, c.g * .55f, c.b * .42f), old * .62f);
            // It has been folded in four, and four again.
            for (int i = 1; i < 4; i++)
            {
                Fold(ref c, x - Points * i / 4f + Noise(y, i * 50f, 120f) * 3f, y, i == 2 ? 1f : .7f);
                Fold(ref c, y - Points * i / 4f + Noise(x, i * 90f, 120f) * 3f, x, i == 2 ? 1f : .7f);
            }
            // Damp has left a ring, and a few brown spots.
            float ring = new V(x - 838f, y - 236f).magnitude + Noise(x, y, 60f) * 46f - 92f;
            c *= 1f - .10f * Mathf.Exp(-ring * ring / 14f) - (ring < 0f ? .035f : 0f);
            float spot = Noise(x + 90f, y + 700f, 13f);
            if (spot > .33f) c = Color.Lerp(c, new Color(.52f, .36f, .20f), (spot - .33f) * 1.6f);
            c.a = 1f;
            return c;
        }

        private static void Fold(ref Color c, float off, float along, float deep)
        {
            float worn = .65f + .9f * Mathf.Max(0f, Noise(along, deep * 77f, 40f) + .25f);
            c *= 1f - deep * worn * .16f * Mathf.Exp(-off * off / 1.6f) + deep * worn * .10f * Mathf.Exp(-(off - 2.6f) * (off - 2.6f) / 3f) - deep * .035f * Mathf.Exp(-Mathf.Abs(off) / 26f) * (off > 0f ? 1f : -.6f);
        }

        /// <summary>Whatever has been painted over the edge or where the name and the needle belong is taken away again.</summary>
        private static void Within(Color[] bare)
        {
            int i = 0;
            _brush.Everywhere((x, y, c) =>
            {
                Color was = bare[i++];
                float edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(Points - x, Points - y)) - 36f, ragged = Noise(x, y, 9f) * 7f;
                float name = Mathf.Max(752f - x, 852f - y) + ragged, needle = new V(x - 92f, y - 915f).magnitude - 56f + ragged;
                return Color.Lerp(was, c, Mathf.Clamp01(Mathf.Min(edge, Mathf.Min(name, needle)) * .5f + .5f));
            });
        }

        /// <summary>Where the ink has cracked away along the folds.</summary>
        private static void Worn()
        {
            _brush.Everywhere((x, y, c) =>
            {
                float near = float.MaxValue;
                for (int i = 1; i < 4; i++) near = Mathf.Min(near, Mathf.Min(Mathf.Abs(x - Points * i / 4f + Noise(y, i * 50f, 120f) * 3f), Mathf.Abs(y - Points * i / 4f + Noise(x, i * 90f, 120f) * 3f)));
                float gone = Mathf.Clamp01((1.3f - near + Noise(x, y, 7f) * 3.2f) * .8f) * .7f;
                return gone > 0f ? Color.Lerp(c, Sheet(x, y) * 1.04f, gone) : c;
            });
        }

        /// <summary>What was drawn by whoever began the map: two lines round it, its name, and where north is.</summary>
        private static void Frame(string title)
        {
            _brush.Again(1);
            foreach ((float inside, float wide) in new[] { (27f, 1.9f), (34f, .6f) })
            {
                float a = inside, b = Points - inside;
                foreach ((V from, V to) in new[] { (new V(a, a), new V(b, a)), (new V(b, a), new V(b, b)), (new V(b, b), new V(a, b)), (new V(a, b), new V(a, a)) })
                {
                    V[] line = Enumerable.Range(0, 12).Select(i => V.Lerp(from, to, i / 11f) + new V(_brush.Any(-.7f, .7f), _brush.Any(-.7f, .7f))).ToArray();
                    _brush.Stroke(line, t => wide, Ink, .85f, .35f);
                }
            }
            // The name on a slip of cleaner paper, with a red seal below it.
            V[] slip = { new V(772f, 908f), new V(976f, 911f), new V(975f, 974f), new V(773f, 972f) };
            _brush.Cover(slip, Clean, .9f);
            for (int i = 0; i < 4; i++) _brush.Stroke(slip[i], slip[(i + 1) % 4], .9f, Ink, .85f);
            _brush.Again(11);
            float half = _brush.Write(title, V.zero, 22f, Ink, true) * .5f, letters = 22f * Mathf.Min(1f, 88f / half); // it stays on its slip
            half *= letters / 22f;
            _brush.Again(11);
            _brush.Write(title, new V(868f - half, 927f), letters, Ink);
            V seal = new V(948f, 876f);
            _brush.Wash(new[] { seal, seal + new V(23f, .6f), seal + new V(22.4f, 23f), seal + new V(-.4f, 22.4f) }, new Color(.80f, .16f, .10f), 1.15f);
            foreach (float y in new[] { 5.5f, 11.5f, 17.5f }) _brush.Cover(Slab(seal + new V(4.5f, y), seal + new V(18.5f, y), .95f), Clean, .9f);
            _brush.Cover(Slab(seal + new V(11.5f, 4f), seal + new V(11.5f, 19f), .95f), Clean, .9f);
            // North.
            V north = new V(92f, 908f);
            _brush.Stroke(Enumerable.Range(0, 15).Select(i => north + new V(Mathf.Sin(i / 14f * 6.1f + .3f), Mathf.Cos(i / 14f * 6.1f + .3f)) * 25f).ToArray(), t => 1.9f - 1.1f * t, Ink, .8f, .7f);
            _brush.Stroke(new[] { north + new V(0f, -19f), north, north + new V(.6f, 33f) }, t => 2.1f - 1.5f * t, Ink, .9f, .2f);
            _brush.Stroke(new[] { north + new V(-8f, 17f), north + new V(.6f, 34f), north + new V(8.6f, 17f) }, t => 1.5f, new Color(.72f, .17f, .10f), 1f, .1f);
            _brush.Write("N", north + new V(-7f, 41f), 9f, Ink);
        }

        private static V[] Slab(V a, V b, float half)
        {
            V n = new V(a.y - b.y, b.x - a.x).normalized * half;
            return new[] { a + n, b + n, b - n, a - n };
        }

        // ------------------------------------------------ the land
        private static void Ground(Transform[] all, Func<V, float> paths)
        {
            V[] houses = all.Where(IsHouse).Select(t => At(t.position)).ToArray();
            _brush.Everywhere((x, y, c) =>
            {
                V p = new V(x, y), w = World(p);
                float off = Mathf.Min(paths(w), Trails.Distance(w.x, w.y)) + Noise(x, y, 40f) * 14f, yard = houses.Length == 0 ? 999f : houses.Min(h => V.Distance(h, p)) / Points * 2f * Half + Noise(x, y, 30f) * 7f;
                float inside = Mathf.SmoothStep(0f, 1f, (Mathf.Min(Mathf.Min(x, y), Mathf.Min(Points - x, Points - y)) - 36f) / 14f);
                float wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 17f, Mathf.Min(off, yard - 4f))) * inside * (.75f + .8f * Noise(x, y, 26f)), trodden = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(4f, 12f, yard)) * inside;
                Color to = new Color(c.r * Mathf.Lerp(1f, .80f, wood), c.g * Mathf.Lerp(1f, .885f, wood), c.b * Mathf.Lerp(1f, .79f, wood), 1f);
                return new Color(to.r * Mathf.Lerp(1f, 1.04f, trodden), to.g * Mathf.Lerp(1f, .99f, trodden), to.b * Mathf.Lerp(1f, .90f, trodden), 1f);
            });
        }

        /// <summary>The ways as a broad stroke of earth and red, with a thin line of ink at each side; the trail to the glade only in dashes.</summary>
        private static void Roads()
        {
            void Road(IEnumerable<V> world, float wide)
            {
                V[] line = world.Select(w => At(w)).ToArray();
                V[] Beside(float off) => line.Select((p, i) => { V d = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized; return p + new V(-d.y, d.x) * off + new V(_brush.Any(-.4f, .4f), _brush.Any(-.4f, .4f)); }).ToArray();
                _brush.Stroke(line, t => wide, new Color(.93f, .71f, .52f), .85f, .1f);
                foreach (float side in new[] { -1f, 1f }) _brush.Stroke(Beside(side * (wide + .5f)), t => .75f, Ink, .8f, .6f);
            }
            foreach (V[] street in Village.Ways) Road(Fine(street), 5.2f);
            Road(Enumerable.Range(0, 34).Select(i => { float z = Mathf.Lerp(-86f, 38f, i / 33f); return new V(ValeRegion.PathX(z), z); }), 5.6f);
            Road(Fine(Trails.CartRoad), 4.6f);
            Road(Fine(Trails.North).Where(p => p.y < 87f), 5.0f);
            V[] trail = Fine(Trails.ToGlade).Select(w => At(w)).ToArray();
            for (int i = 0; i + 1 < trail.Length; i += 2) _brush.Stroke(trail[i], V.Lerp(trail[i], trail[i + 1], .9f), 1.3f, new Color(.55f, .20f, .12f), .9f);
            foreach (V open in new[] { Trails.Glade, Trails.Camp })
            {
                V at = At(open);
                for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = _brush.Any(30f, 40f); V p = at + new V(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .75f); Tuft(p, _brush.Any(3f, 5f)); }
            }
        }

        private static V[] Fine(V[] line)
        {
            var way = new List<V>();
            for (int i = 0; i + 1 < line.Length; i++) { int n = Mathf.Max(1, Mathf.RoundToInt((line[i + 1] - line[i]).magnitude / 2f)); for (int k = 0; k < n; k++) way.Add(V.Lerp(line[i], line[i + 1], k / (float)n)); }
            way.Add(line[line.Length - 1]);
            return way.ToArray();
        }

        /// <summary>Hills where nobody walks: the higher the land, the higher they are drawn.</summary>
        private static IEnumerable<(float, Action)> Hills(Terrain terrain, Func<V, float> paths, Transform[] all)
        {
            var hills = new List<(float, Action)>();
            V[] houses = all.Where(IsHouse).Select(t => new V(t.position.x, t.position.z)).ToArray();
            for (float z = 80f; z > -84f; z -= 11.5f)
            for (float x = -80f; x < 82f; x += 14.5f)
            {
                V at = new V(x + _brush.Any(-4.5f, 4.5f), z + _brush.Any(-3.5f, 3.5f));
                float off = Mathf.Min(Mathf.Min(paths(at), paths(at + V.up * 7f)), Mathf.Min(Trails.Distance(at.x, at.y), Trails.Distance(at.x, at.y + 7f)));
                off = Mathf.Min(off, houses.Min(h => Mathf.Min(V.Distance(h, at), V.Distance(h, at + V.up * 6f))) - 3f);
                if (off < 13f || Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > 79f || at.x > 50f && at.y > 60f || at.x < -64f && at.y > 60f) continue;
                float edge = Mathf.InverseLerp(38f, 78f, Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y))), high = terrain.SampleHeight(new Vector3(at.x, 0f, at.y));
                float size = Mathf.Lerp(24f, 58f, Mathf.Clamp01(edge * .75f + high / 40f * .6f)) * _brush.Any(.8f, 1.15f);
                int seed = Mathf.RoundToInt(x * 13f + z * 71f);
                hills.Add((at.y, () => Hill(At(at), size, seed)));
            }
            return hills;
        }

        private static void Hill(V foot, float high, int seed)
        {
            _brush.Again(seed);
            float wide = high * _brush.Any(.95f, 1.25f), peak = _brush.Any(-.18f, .18f);
            var ridge = new List<V>();
            const int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n * 2f - 1f, off = (u - peak) / (u < peak ? 1f + peak : 1f - peak), y = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(off)), 1.25f) * .72f + .28f * Mathf.Exp(-off * off * 9f);
                y += Mathf.Sin(u * 7f + seed) * .05f * (1f - Mathf.Abs(off)) + _brush.Any(-.02f, .02f);
                ridge.Add(foot + new V(u * wide, Mathf.Max(0f, y) * high));
            }
            float Fade(V p) => Mathf.SmoothStep(0f, 1f, (p.y - foot.y) / (high * .75f));
            _brush.Cover(ridge, Paper * .97f, 1f, p => .45f + .55f * Fade(p));
            bool blue = seed % 3 == 0;
            _brush.Wash(ridge, blue ? Blue : Green, .95f, Fade);
            _brush.Wash(ridge.Skip(n / 2).Concat(new[] { foot + new V(peak * wide, high * .1f) }).ToArray(), Grey, .38f, Fade);
            _brush.Stroke(ridge, t => .55f + 1.15f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.05f)), Ink, .88f, .5f);
            // Folds run down from the ridge, on the side away from the light more of them.
            for (int i = 3; i < n - 1; i++)
            {
                if (_brush.Any(0f, 1f) < (i < n / 2 ? .55f : .2f)) continue;
                V from = ridge[i] + new V(0f, -1.5f);
                float down = (from.y - foot.y) * _brush.Any(.25f, .6f), lean = (ridge[i].x - foot.x - peak * wide) * .35f;
                _brush.Stroke(new[] { from, from + new V(lean * .3f + _brush.Any(-1f, 1f), -down * .5f), from + new V(lean, -down) }, t => .85f * (1f - .8f * t), Ink, .62f, .6f);
            }
            for (int i = 2; i < n - 1; i++) if (_brush.Any(0f, 1f) < .35f) _brush.Dab(ridge[i] + new V(_brush.Any(-2f, 2f), 1f), 1.7f, 1.4f, new Color(.22f, .30f, .20f), .9f);
        }

        // ------------------------------------------------ what stands on it
        private static bool IsHouse(Transform t) => new[] { "Minka", "Cottage", "Shop", "Storehouse", "Smithy", "Barn", "PracticeHouse" }.Any(t.name.StartsWith);

        private static void Thing(Transform t)
        {
            string name = t.name;
            V at = At(t.position);
            float size = t.localScale.x;
            _brush.Again(Mathf.RoundToInt(at.x * 7f + at.y * 131f));
            if (name.StartsWith("BlackPine")) Pine(at, 17f * size);
            else if (name.StartsWith("RedMaple")) Maple(at, 15f * size);
            else if (name.StartsWith("BambooFence") || name.StartsWith("BrushFence")) Panel(At(t.TransformPoint(Vector3.left * 1.3f)), At(t.TransformPoint(Vector3.right * 1.3f)));
            else if (name.StartsWith("Bamboo")) Bamboo(at, 17f * size);
            else if (name.StartsWith("Rock")) { if (size > .7f) Rock(at, 5f * size); }
            else if (name.StartsWith("Minka")) House(at, 31f, 25f, 20f, Straw, true);
            else if (name.StartsWith("Cottage")) House(at, 23f, 18f, 15f, Straw, true);
            else if (name.StartsWith("Shop")) House(at, 24f, 11f, 16f, new Color(.56f, .60f, .64f), false);
            else if (name.StartsWith("Storehouse")) House(at, 14f, 10f, 18f, new Color(.56f, .60f, .64f), false);
            else if (name.StartsWith("PracticeHouse")) House(at, 17f, 10f, 13f, new Color(.66f, .54f, .42f), false);
            else if (name.StartsWith("Smithy") || name.StartsWith("Barn")) House(at, 19f, 11f, 13f, new Color(.66f, .54f, .42f), false);
            else if (name.StartsWith("Torii")) Torii(at, 24f, Red);
            else if (name.StartsWith("VillageGate")) Torii(at, 21f, new Color(.30f, .24f, .20f));
            else if (name.StartsWith("Well")) Well(at);
        }

        private static void Pine(V at, float s)
        {
            float lean = _brush.Any(-.22f, .22f) * s;
            V Up(float t) => at + new V(lean * t * t + Mathf.Sin(t * 5f) * s * .04f, s * t);
            _brush.Stroke(new[] { Up(0f), Up(.35f), Up(.7f), Up(1f) }, t => s * .055f * (1.2f - .7f * t), Ink, .9f, .3f);
            foreach ((float t, float side, float wide) in new[] { (.42f, -1f, .34f), (.58f, 1f, .36f), (.76f, -1f, .27f), (1f, 0f, .30f) })
            {
                V mid = Up(t) + new V(side * s * .24f, s * .04f);
                if (side != 0f) _brush.Stroke(Up(t - .08f), mid, s * .03f, Ink, .8f);
                _brush.Dab(mid, s * wide, s * .13f, new Color(.36f, .47f, .33f), .95f);
                for (int i = 0; i < 6; i++) { V p = mid + new V(_brush.Any(-.9f, .9f) * s * wide, _brush.Any(-.35f, .8f) * s * .11f); _brush.Stroke(p, p + new V(_brush.Any(-.03f, .03f), .075f) * s, .42f, Ink, .8f, 0f); }
            }
        }

        private static void Maple(V at, float s)
        {
            _brush.Stroke(new[] { at, at + new V(s * .05f, s * .35f), at + new V(-s * .04f, s * .8f) }, t => s * .06f * (1.1f - .7f * t), Ink, .9f);
            _brush.Stroke(at + new V(s * .04f, s * .35f), at + new V(s * .34f, s * .75f), s * .035f, Ink, .85f);
            _brush.Stroke(at + new V(s * .04f, s * .42f), at + new V(-s * .32f, s * .72f), s * .03f, Ink, .85f);
            for (int i = 0; i < 11; i++) { float a = i * 2.4f, r = Mathf.Sqrt((i + .5f) / 11f) * .52f; _brush.Dab(at + new V(Mathf.Cos(a) * r, .88f + Mathf.Sin(a) * r * .72f) * s, s * _brush.Any(.11f, .19f), s * _brush.Any(.09f, .14f), i % 4 == 0 ? new Color(.92f, .52f, .24f) : Red, .82f); }
        }

        private static void Bamboo(V at, float s)
        {
            var leaf = new Color(.32f, .42f, .24f);
            for (int i = -1; i <= 1; i++)
            {
                V foot = at + V.right * i * s * .17f, top = foot + new V(i * .10f + _brush.Any(-.05f, .1f), _brush.Any(.82f, 1.08f)) * s;
                _brush.Stroke(new[] { foot, V.Lerp(foot, top, .5f), top + new V(s * .06f, 0f) }, t => .62f, new Color(.36f, .44f, .26f), .95f, .2f);
                foreach (float t in new[] { .55f, .78f, 1f })
                    foreach (float side in new[] { -1f, 1f }) { V p = V.Lerp(foot, top, t); _brush.Stroke(new[] { p, p + new V(side * .10f, -.01f) * s, p + new V(side * .21f, -.11f) * s }, u => .95f * (1f - .85f * u), leaf, .92f, .1f); }
            }
        }

        private static void Rock(V at, float s)
        {
            V[] o = { at + new V(-s, 0f), at + new V(-s * .62f, s * .75f), at + new V(s * .2f, s), at + new V(s * .9f, s * .4f), at + new V(s, 0f) };
            _brush.Cover(o, Clean * .95f, .9f);
            _brush.Wash(o.Skip(2).Concat(new[] { at }).ToArray(), Grey, .55f);
            _brush.Stroke(o, t => .5f + .7f * t, Ink, .88f, .4f);
            _brush.Stroke(o[2], at + new V(s * .1f, s * .3f), .5f, Ink, .7f);
        }

        private static void Tuft(V at, float s)
        {
            for (int i = -1; i <= 1; i++) _brush.Stroke(at + V.right * i * .7f, at + new V(i * s * .35f, s), .4f, new Color(.30f, .36f, .22f), .85f, 0f);
        }

        private static void Panel(V a, V b)
        {
            _brush.Stroke(a + V.up * 2.6f, b + V.up * 2.6f, .42f, Ink, .7f);
            for (int i = 0; i < 5; i++) { V p = V.Lerp(a, b, (i + .5f) / 5f); _brush.Stroke(p, p + new V(_brush.Any(-.3f, .3f), 4.6f), .42f, Ink, .8f, 0f); }
        }

        /// <summary>As one sees it standing before it: a wall with posts, and the roof, which is most of the house.</summary>
        /// <param name="half">Half its breadth.</param>
        private static void House(V at, float half, float roof, float wall, Color cover, bool thatch)
        {
            at += V.down * wall * .5f;
            wall *= .62f;
            float ridge = half * (thatch ? .52f : .86f), out_ = half * 1.16f;
            V[] face = { at + new V(-half * .88f, 0f), at + new V(half * .88f, 0f), at + new V(half * .88f, wall), at + new V(-half * .88f, wall) };
            V[] top = { at + new V(-out_, wall * .82f), at + new V(-ridge, wall + roof), at + new V(ridge, wall + roof), at + new V(out_, wall * .82f), at + new V(0f, wall * .92f) };
            _brush.Cover(face, Clean * 1.03f, 1f);
            _brush.Wash(face, Earth, .42f, p => .3f + .7f * Mathf.InverseLerp(at.y, at.y + wall, p.y));
            _brush.Wash(new[] { at + new V(-half * .16f, 0f), at + new V(half * .22f, 0f), at + new V(half * .22f, wall), at + new V(-half * .16f, wall) }, new Color(.24f, .20f, .18f), .9f);
            for (int i = 0; i <= 4; i++) { float x = Mathf.Lerp(-.88f, .88f, i / 4f) * half; _brush.Stroke(at + new V(x, wall), at + new V(x, -.4f), .75f, Ink, .9f); }
            _brush.Stroke(at + new V(-half, 0f), at + new V(half, -.3f), .8f, Ink, .85f);
            _brush.Cover(top, Clean, 1f);
            _brush.Wash(top, cover, 1f);
            _brush.Wash(new[] { at + new V(ridge * .3f, wall), at + new V(ridge * .55f, wall + roof), top[2], top[3] }, Grey, .32f);
            int lines = Mathf.RoundToInt(half * .62f);
            for (int i = 1; i < lines; i++)
            {
                float u = i / (float)lines * 2f - 1f;
                V high = at + new V(u * ridge, wall + roof - 1.5f), low = at + new V(u * out_ * .97f, wall * .9f);
                if (thatch) { float a = _brush.Any(0f, .5f), b = a + _brush.Any(.25f, .5f); _brush.Stroke(V.Lerp(high, low, a), V.Lerp(high, low, b), .42f, Ink, .62f, .3f); }
                else _brush.Stroke(high, low, .45f, Ink, .62f, .3f);
            }
            _brush.Stroke(top[1], top[0], 1.15f, Ink, .92f);
            _brush.Stroke(top[2], top[3], 1.25f, Ink, .92f);
            _brush.Stroke(top[0], top[3], thatch ? 1.6f : 1.1f, Ink, .92f);
            _brush.Stroke(top[1] + new V(-2.5f, .4f), top[2] + new V(2.5f, .4f), thatch ? 2f : 1.6f, Ink, .95f, .2f);
            if (thatch) for (int i = -2; i <= 2; i++) { V p = at + new V(ridge * i * .4f, wall + roof); _brush.Stroke(p + new V(-1.6f, -2.2f), p + new V(1.6f, 3.4f), .7f, Ink, .9f, 0f); }
        }

        private static void Torii(V at, float s, Color c)
        {
            at += V.down * s * .25f;
            foreach (float x in new[] { -.36f, .36f }) { _brush.Cover(Slab(at + new V(x * s, 0f), at + new V(x * .94f * s, s * .8f), s * .05f), Clean, .9f); _brush.Stroke(at + new V(x * s, 0f), at + new V(x * .94f * s, s * .8f), s * .07f, c, 1f, .1f); }
            _brush.Stroke(at + new V(-.44f * s, s * .55f), at + new V(.44f * s, s * .55f), s * .045f, c, 1f, .1f);
            _brush.Stroke(new[] { at + new V(-.66f * s, s * .90f), at + new V(0f, s * .81f), at + new V(.66f * s, s * .91f) }, t => s * .075f, c, 1f, .1f);
            _brush.Stroke(new[] { at + new V(-.68f * s, s * .97f), at + new V(0f, s * .88f), at + new V(.68f * s, s * .98f) }, t => s * .03f, Ink, .95f, .2f);
        }

        private static void Well(V at)
        {
            foreach (float o in new[] { -3f, 3f }) { _brush.Stroke(at + new V(-6.5f, o), at + new V(6.5f, o + .4f), 1f, Ink, .95f, .1f); _brush.Stroke(at + new V(o, 6.5f), at + new V(o + .2f, -6.5f), 1f, Ink, .95f, .1f); }
            _brush.Dab(at, 2.6f, 2.6f, Blue, .9f);
        }

        private static void Furrow(Transform t)
        {
            V a = At(t.TransformPoint(Vector3.left * 2f)), b = At(t.TransformPoint(Vector3.right * 2f));
            _brush.Stroke(a, b, 1.7f, Earth, .7f);
            _brush.Stroke(a + V.down * 1.6f, b + V.down * 1.6f, .4f, Ink, .55f, .6f);
            for (int i = 0; i < 5; i++) { V p = V.Lerp(a, b, (i + .5f) / 5f); _brush.Stroke(p, p + new V(-1.3f, 2.5f), .42f, new Color(.30f, .42f, .22f), .95f, 0f); _brush.Stroke(p, p + new V(1.3f, 2.4f), .42f, new Color(.30f, .42f, .22f), .95f, 0f); }
        }

        // ------------------------------------------------ the names
        /// <summary>One line for each place, in its order, two beside each other; the paper round the letters is a little cleaner, so that they can be read over anything.</summary>
        private static void Names(RegionDefinition.Landmark[] landmarks, string file)
        {
            const float wide = RegionDefinition.NameWide, high = RegionDefinition.NameHigh;
            var sheet = new Brush(2048, 1024, wide * 2f);
            sheet.Everywhere((x, y, c) => Color.white);
            if (landmarks.Length > RegionDefinition.NamesInAll) throw new InvalidOperationException("More names than the sheet has room for");
            for (int i = 0; i < landmarks.Length; i++)
            {
                Rect r = RegionDefinition.NameAt(i);
                float x = r.x * wide * 2f, y = r.y * high * RegionDefinition.NamesInAll / 2f;
                sheet.Again(i + 40);
                float half = sheet.Write(landmarks[i].name, V.zero, 11.5f, Color.black, true) * .5f;
                if (half > wide * .5f - 6f) throw new InvalidOperationException($"'{landmarks[i].name}' is too long for the map");
                sheet.Again(i + 40);
                sheet.Write(landmarks[i].name, new V(x + wide * .5f - half, y + high * .36f), 11.5f, Color.black);
            }
            float[] ink = sheet.Page.Select(c => 1f - c.r).ToArray(), round = Blur(Blur(ink, sheet.Wide, 9), sheet.Wide, 6);
            for (int i = 0; i < ink.Length; i++)
            {
                float behind = Mathf.Clamp01(round[i] * 4.5f) * .80f, all = Mathf.Max(ink[i], behind);
                Color c = Color.Lerp(Clean, Ink, all > 0f ? ink[i] / Mathf.Max(ink[i], all) : 0f);
                c.a = all;
                sheet.Page[i] = c;
            }
            Save(file, sheet, true);
        }

        private static float[] Blur(float[] a, int wide, int r)
        {
            int high = a.Length / wide;
            foreach ((int step, int lines, int length, int next) in new[] { (1, high, wide, wide), (wide, wide, high, 1) })
            {
                var b = new float[a.Length];
                for (int l = 0; l < lines; l++)
                {
                    float sum = 0f;
                    for (int i = -r; i < length; i++)
                    {
                        if (i + r < length) sum += a[l * next + (i + r) * step];
                        if (i - r - 1 >= 0) sum -= a[l * next + (i - r - 1) * step];
                        if (i >= 0) b[l * next + i * step] = sum / (2 * r + 1);
                    }
                }
                a = b;
            }
            return a;
        }

        private static void Save(string name, Brush sheet, bool clear)
        {
            var picture = new Texture2D(sheet.Wide, sheet.High, clear ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            picture.SetPixels(sheet.Page);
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
