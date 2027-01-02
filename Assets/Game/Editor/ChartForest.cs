using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;
using V = UnityEngine.Vector2;

namespace Game.EditorTools
{
    /// <summary>
    /// The map of the cedar forest, as the charcoal burner has it: the high road from the Vale to the old fort. Painted from what the rules know of the road, so no scene is needed.
    /// It is drawn broader than the land is, or the road would be a thread. What nobody would tell a stranger is not on it: neither camp nor traps.
    /// </summary>
    internal static partial class Chart
    {
        private const float ForestSouth = 40f, ForestHigh = 1670f, ForestWide = 600f;
        public const string ForestPath = Paths.Root + "/Data/ForestMap.asset";

        private static RegionDefinition.Landmark[] InTheForest(V shrine)
        {
            RegionDefinition.Landmark Mark(string name, float x, float z, bool hidden = false) => new RegionDefinition.Landmark { name = name, at = new V(x, z), hidden = hidden };
            RegionDefinition.Landmark On(string name, RoadPlace p, bool hidden = false) => Mark(name, p.X, p.Z, hidden);
            return new[]
            {
                Mark("To the Vale", -30f, 118f), On("Charcoal burner", CedarRoad.Burner), Mark("Little shrine", shrine.x, shrine.y), On("Toll gate", CedarRoad.TollGate), On("Old house", CedarRoad.Ruin),
                On("Forest village", CedarRoad.Village), On("Hunter's hut", CedarRoad.Hunter), Mark("Ruined fort", 0f, FortPlan.South + 60f), On("Bandit camp", CedarRoad.Camp, true)
            };
        }

        /// <param name="ways">Side ways that lead to something the burner knows.</param>
        public static void DrawForest(V shrine, V[] stream, V[][] ways)
        {
            (_corner, _size) = (new V(-ForestWide * .5f, ForestSouth), new V(ForestWide, ForestHigh));
            RegionDefinition.Landmark[] names = InTheForest(shrine);
            _brush = new Brush(Pixels, Pixels, Points);
            _brush.Everywhere((x, y, _) => Sheet(x, y));
            _brush.Again(5);
            V[] road = Enumerable.Range(0, 220).Select(i => { (float x, float z) = CedarRoad.At(CedarRoad.Length * i / 219f); return At(new V(x, z)); }).ToArray();
            V[] open = names.Where(n => !n.hidden).Select(n => At(n.at)).ToArray();
            V[][] side = ways.Select(w => Fine(w).Select(p => At(p)).ToArray()).ToArray();
            V[] all = road.Concat(side.SelectMany(w => w)).ToArray(), water = Fine(stream).Select(p => At(p)).ToArray();
            float Off(V p) => all.Min(r => V.Distance(r, p));
            // How far the road is, on a coarse net: for every point of the sheet it would take too long.
            const int net = 65;
            var far = new float[net * net];
            for (int i = 0; i < far.Length; i++) far[i] = Off(new V(i % net, i / net) * Points / (net - 1f));
            float Away(float x, float y)
            {
                float u = Mathf.Clamp(x / Points * (net - 1), 0f, net - 1.001f), v = Mathf.Clamp(y / Points * (net - 1), 0f, net - 1.001f);
                int a = (int)u, b = (int)v;
                return Mathf.Lerp(Mathf.Lerp(far[b * net + a], far[b * net + a + 1], u - a), Mathf.Lerp(far[(b + 1) * net + a], far[(b + 1) * net + a + 1], u - a), v - b);
            }
            _brush.Everywhere((x, y, c) =>
            {
                float inside = Mathf.SmoothStep(0f, 1f, (Mathf.Min(Mathf.Min(x, y), Mathf.Min(Points - x, Points - y)) - 36f) / 14f);
                float wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 70f, Away(x, y) + Noise(x, y, 40f) * 30f)) * inside * (.8f + .7f * Noise(x, y, 26f));
                return new Color(c.r * Mathf.Lerp(1f, .78f, wood), c.g * Mathf.Lerp(1f, .885f, wood), c.b * Mathf.Lerp(1f, .78f, wood), 1f);
            });
            _brush.Stroke(water, t => 4.6f, Blue, .9f, .2f);
            foreach (float s in new[] { -5f, 5f }) _brush.Stroke(water.Select(p => p + new V(0f, s + _brush.Any(-.5f, .5f))).ToArray(), t => .7f, Ink, .75f, .6f);
            foreach (V[] w in side) for (int i = 0; i + 1 < w.Length; i += 2) _brush.Stroke(w[i], V.Lerp(w[i], w[i + 1], .9f), 1.2f, new Color(.55f, .20f, .12f), .9f);
            V[] Beside(float off) => road.Select((p, i) => { V d = (road[Mathf.Min(i + 1, road.Length - 1)] - road[Mathf.Max(i - 1, 0)]).normalized; return p + new V(-d.y, d.x) * off + new V(_brush.Any(-.4f, .4f), _brush.Any(-.4f, .4f)); }).ToArray();
            _brush.Stroke(road, t => 5f, new Color(.93f, .71f, .52f), .9f, .1f);
            foreach (float s in new[] { -5.5f, 5.5f }) _brush.Stroke(Beside(s), t => .75f, Ink, .8f, .6f);
            V over = water.OrderBy(p => road.Min(r => V.Distance(r, p))).First();
            foreach (float s in new[] { -3f, 0f, 3f }) _brush.Stroke(over + new V(-9f, s), over + new V(9f, s + .4f), 1f, Ink, .9f);

            var standing = new List<(float, Action)>();
            void Stands(V at, Action paints) => standing.Add((at.y, paints));
            // Hills at the rims, cedars wherever nobody walks.
            for (float y = 960f; y > 50f; y -= 47f)
            for (float x = 70f; x < 970f; x += 74f)
            {
                V at = new V(x + _brush.Any(-22f, 22f), y + _brush.Any(-14f, 14f));
                float off = Mathf.Min(Off(at), Off(at + V.up * 30f)), rim = Mathf.InverseLerp(120f, 430f, Mathf.Abs(at.x - Points * .5f));
                if (InFort(at, 34f) || off < 74f || _brush.Any(0f, 1f) > .35f + rim * .6f) continue;
                float size = Mathf.Lerp(26f, 60f, rim) * _brush.Any(.8f, 1.15f);
                int seed = Mathf.RoundToInt(x * 13f + y * 71f);
                Stands(at, () => Hill(at, size, seed));
            }
            for (int i = 0; i < 620; i++)
            {
                V at = new V(_brush.Any(48f, 976f), _brush.Any(46f, 965f));
                float off = Mathf.Min(Off(at), Off(at + V.up * 16f));
                if (InFort(at, 12f) || off < 17f || off > _brush.Any(60f, 330f) || open.Any(o => Mathf.Abs(o.x - at.x) < 46f && at.y - o.y > -34f && at.y - o.y < 30f) || water.Min(w => V.Distance(w, at)) < 9f) continue;
                float high = _brush.Any(15f, 22f);
                Stands(at, () => Cedar(at, high));
            }
            var wood = new Color(.66f, .54f, .42f);
            var stone = new Color(.56f, .60f, .64f);
            void House_(RoadPlace p, float dx, float dy, float half, Color cover, bool thatch) { V at = At(new V(p.X, p.Z)) + new V(dx, dy); Stands(at, () => House(at, half, half * .72f, half * .75f, cover, thatch)); }
            House_(CedarRoad.Burner, 0f, 0f, 17f, Straw, true);
            House_(CedarRoad.Hunter, 0f, 0f, 16f, wood, false);
            House_(CedarRoad.Ruin, 0f, 0f, 15f, Grey, false);
            foreach ((float dx, float dy, float half) in new[] { (-30f, 8f, 15f), (30f, 12f, 17f), (-27f, -14f, 14f), (28f, -12f, 14f) }) House_(CedarRoad.Village, dx, dy, half, wood, false);
            V little = At(shrine), gate = At(new V(CedarRoad.TollGate.X, CedarRoad.TollGate.Z));
            Stands(little, () => Torii(little, 24f, Red));
            Stands(gate, () => { foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) Panel(gate + new V(s * (13f + k * 12f), -2f), gate + new V(s * (25f + k * 12f), -2f)); Torii(gate, 30f, new Color(.30f, .24f, .20f)); });
            // The fort: three yards, one behind the other, its towers and the keep above all.
            V In(float right, float ahead) => At(new V(right, FortPlan.South + ahead));
            void Line(V a, V b) { int n = Mathf.CeilToInt(V.Distance(a, b) / 22f); for (int k = 0; k < n; k++) _brush.Stroke(V.Lerp(a, b, k / (float)n), V.Lerp(a, b, (k + 1.1f) / n), 1.3f, Ink, .8f); } // in short strokes, or the hand swings
            void Front(FortPlan.Yard yard, float open)
            {
                V a = In(yard.Left, yard.Front), b = In(yard.Right, yard.Front);
                int n = Mathf.RoundToInt((b.x - a.x) / 12f);
                Stands(a, () => { for (int k = 0; k < n; k++) { V p = V.Lerp(a, b, k / (float)n), q = V.Lerp(a, b, (k + 1f) / n); if (Mathf.Abs((p.x + q.x) * .5f - In(open, 0f).x) > 8f) Panel(p, q); } });
                foreach (float side in new[] { yard.Left, yard.Right }) { V low = In(side, yard.Front), high = In(side, yard.Back); Stands(high, () => Line(low, high)); }
                Stands(In(yard.Left, yard.Back), () => Line(In(yard.Left, yard.Back), In(yard.Right, yard.Back)));
            }
            Front(FortPlan.Lower, FortPlan.Gate);
            Front(FortPlan.Middle, FortPlan.Middle.RampMiddle);
            Front(FortPlan.Upper, FortPlan.Upper.RampMiddle);
            foreach ((float right, float ahead, float half) in new[] { (-88f, 4f, 9f), (88f, 4f, 9f), (FortPlan.Gate, 2f, 12f), (-68f, 108f, 8f), (2f, 160f, 13f) }) { V at = In(right, ahead); Stands(at, () => House(at, half, half * .8f, half * .8f, stone, false)); }
            V keep = In(33f, 176f);
            Stands(keep, () => { House(keep, 17f, 14f, 9f, stone, false); House(keep + V.up * 19f, 11f, 9f, 11f, stone, false); });
            Color[] bare = (Color[])_brush.Page.Clone();
            int n = 0;
            foreach ((float _, Action paints) in standing.OrderByDescending(s => s.Item1)) { _brush.Again(100 + n++); paints(); }
            Within(bare);
            Frame("Cedar Road");
            Worn();
            Save("chart_forest", _brush, false);
            Names(names, "chart_forest_names");
            _brush = null;

            var region = ScriptableObject.CreateInstance<RegionDefinition>();
            region.map = Paths.Load<Texture2D>(Paths.Textures + "/chart_forest.png");
            region.mapNames = Paths.Load<Texture2D>(Paths.Textures + "/chart_forest_names.png");
            (region.mapCorner, region.mapWide, region.mapHigh, region.landmarks) = (_corner, ForestWide, ForestHigh, names);
            Paths.Save(region, ForestPath);
            ArtSetup.Lit("map_sheet", Color.white, "chart_forest", .06f);
        }

        private static bool InFort(V at, float margin) { V a = At(new V(FortPlan.Lower.Left, FortPlan.South)), b = At(new V(FortPlan.Lower.Right, FortPlan.South + FortPlan.Lower.Back)); return at.x > a.x - margin && at.x < b.x + margin && at.y > a.y - margin && at.y < b.y + margin; }

        /// <summary>The same sheet as it lies in a house: half a pace wide, not quite flat after being folded so long.</summary>
        public static Mesh SheetOnTheFloor()
        {
            const int n = 16;
            const float wide = .44f;
            var points = new List<Vector3>();
            var uvs = new List<V>();
            var faces = new List<int>();
            for (int y = 0; y <= n; y++)
            for (int x = 0; x <= n; x++)
            {
                float u = x / (float)n, v = y / (float)n, fold = Mathf.Abs(Mathf.Repeat(u * 2f, 1f) - .5f) + Mathf.Abs(Mathf.Repeat(v * 2f, 1f) - .5f), corner = Mathf.Pow(Mathf.Abs(u - .5f) * 2f, 6f) * Mathf.Pow(Mathf.Abs(v - .5f) * 2f, 6f);
                points.Add(new Vector3((u - .5f) * wide, .004f + (1f - fold) * .007f + corner * (u > .5f ? .035f : .012f), (v - .5f) * wide));
                uvs.Add(new V(u, v));
                if (x == n || y == n) continue;
                int i = y * (n + 1) + x;
                faces.AddRange(new[] { i, i + n + 1, i + 1, i + 1, i + n + 1, i + n + 2 });
            }
            var mesh = new Mesh { name = "MapSheet" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Paths.Save(mesh, Paths.Models + "/MapSheet.asset");
            return Paths.Load<Mesh>(Paths.Models + "/MapSheet.asset");
        }

        /// <summary>Tall and narrow, its branches hanging a little.</summary>
        private static void Cedar(V at, float s)
        {
            V[] o = { at + new V(-s * .27f, s * .14f), at + new V(-s * .13f, s * .5f), at + new V(0f, s * 1.08f), at + new V(s * .13f, s * .5f), at + new V(s * .27f, s * .14f) };
            _brush.Stroke(at, at + new V(0f, s * .3f), s * .05f, Ink, .9f);
            _brush.Cover(o, Clean * .95f, .8f);
            _brush.Wash(o, new Color(.38f, .50f, .38f), 1f);
            _brush.Stroke(at + new V(0f, s * .2f), at + new V(_brush.Any(-.4f, .4f), s * 1.1f), .55f, Ink, .8f);
            for (int i = 0; i < 4; i++)
            {
                float t = .22f + i * .2f, w = s * .30f * (1.05f - t);
                foreach (float side in new[] { -1f, 1f }) _brush.Stroke(new[] { at + new V(0f, s * (t + .08f)), at + new V(side * w * .6f, s * (t + .02f)), at + new V(side * w, s * (t - .05f)) }, u => .7f * (1f - .6f * u), Ink, .75f, .3f);
            }
        }
    }
}
