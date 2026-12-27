using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The quilt of a bed, shaped by those who sleep under it. For every moment of lying down the people of the village are laid down here, and the quilt is draped
    /// over their legs and bodies: one blend shape each. It is a thick cloth with a hem and an open end at the head, and never a box: it rises only where
    /// somebody is under it. Folded at the foot of the mattress it is closed all round.
    /// z goes from the head to the feet, y up from the floor.
    /// </summary>
    internal static class QuiltMesh
    {
        private const int Across = 33, Lining = 5, Hem = 3, Along = 34, Moments = 16;
        private const float Mattress = .10f, Thick = .04f, Foot = 1.20f;
        private const float Cell = .02f, FromX = -.8f, FromZ = -.7f;
        private const int CellsX = 81, CellsZ = 101;
        private static readonly string[] Sleepers = { "Farmer", "Weaver", "Smith", "Grandmother" };

        public static Mesh Make(out byte[] heights)
        {
            const int coarse = QuiltCover.CellsX * QuiltCover.CellsZ;
            heights = new byte[coarse * (Moments + 1)];
            var shapes = new Vector3[Moments + 1][];
            for (int m = 0; m <= Moments; m++)
            {
                float down = Mathf.Lerp(VillagerMind.QuiltMoves, 1f, m / (float)Moments);
                float[] drape = Drape(down);
                shapes[m] = Shape(down, drape);
                for (int j = 0; j < QuiltCover.CellsZ; j++) for (int i = 0; i < QuiltCover.CellsX; i++)
                    heights[m * coarse + j * QuiltCover.CellsX + i] = (byte)Mathf.Clamp(At(drape, QuiltCover.FromX + i * QuiltCover.Cell, QuiltCover.FromZ + j * QuiltCover.Cell) / QuiltCover.Unit, 0f, 255f);
            }
            const int rows = Lining + Hem + Along;
            var corners = new int[(Across - 1) * (rows - 1) * 6];
            for (int j = 0, k = 0; j + 1 < rows; j++)
            for (int i = 0; i + 1 < Across; i++)
            {
                int a = j * Across + i;
                foreach (int corner in new[] { a, a + Across, a + 1, a + 1, a + Across, a + Across + 1 }) corners[k++] = corner;
            }
            var uv = new Vector2[Across * rows];
            for (int j = 0; j < rows; j++) for (int i = 0; i < Across; i++) uv[j * Across + i] = new Vector2(shapes[Moments][i + j * Across].x, j * .05f) * 1.5f;
            var mesh = new Mesh { name = "Quilt", vertices = shapes[0], uv = uv, triangles = corners };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            Vector3[] normals = mesh.normals;
            for (int m = 1; m <= Moments; m++)
            {
                var shape = new Mesh { vertices = shapes[m], triangles = corners };
                shape.RecalculateNormals();
                Vector3[] turned = shape.normals, moved = new Vector3[turned.Length];
                Object.DestroyImmediate(shape);
                for (int i = 0; i < moved.Length; i++) { moved[i] = shapes[m][i] - shapes[0][i]; turned[i] -= normals[i]; }
                mesh.AddBlendShapeFrame("drawn", 100f * m / Moments, moved, turned, null);
            }
            mesh.bounds = new Bounds(new Vector3(0f, .35f, .4f), new Vector3(1.6f, 1f, 2f));
            return mesh;
        }

        private static Vector3[] Shape(float down, float[] drape)
        {
            const int rows = Lining + Hem + Along;
            var at = new Vector3[Across * rows];
            float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(VillagerMind.QuiltMoves, VillagerMind.QuiltMoves + .16f, down));
            float side = Mathf.Lerp(.47f, .68f, open), foot = Mathf.Lerp(.99f, Foot, open), low = Mathf.Lerp(Mattress - .01f, 0f, open);
            for (int i = 0; i < Across; i++)
            {
                float u = i / (Across - 1f) * 2f - 1f, x = Mathf.Sign(u) * (1f - Mathf.Pow(1f - Mathf.Abs(u), 1.35f)) * side; // closer together where it turns down
                float hem = Posture.Hem(down) + .15f * open * x * x / (side * side); // drawn up in the middle, the corners stay behind
                float rim = Round((side - Mathf.Abs(x)) / Mathf.Lerp(.06f, .10f, open));
                float Top(float z) => Mathf.Lerp(low, Lies(x, z), rim);
                float Lies(float px, float z)
                {
                    float pile = Mattress + .135f + .018f * Mathf.Cos(px * 3.1f) + .006f * Mathf.Sin(px * 17f + z * 9f);
                    float crease = .006f * Mathf.Sin(px * 13f + z * 5f) + .005f * Mathf.Sin(z * 19f - px * 7f);
                    return Mathf.Max(Mathf.Lerp(pile, 0f, open), At(drape, px, z) + Thick + crease * open);
                }
                float top = Top(hem + Thick * .5f), under = Mathf.Max(low, top - Thick);
                for (int j = 0; j < Lining; j++)
                {
                    float inwards = (Lining - j) / (float)Lining;
                    float z = hem + Thick * .5f + inwards * .24f;
                    // Open it goes on inside, close over the body; folded it is the wall that closes the pile.
                    var lining = new Vector3(x, Mathf.Max(low, Top(z) - Thick), z);
                    var wall = new Vector3(x, Mathf.Lerp(under, low, inwards), hem + .015f * (1f - inwards));
                    at[j * Across + i] = Vector3.Lerp(wall, lining, open);
                }
                for (int j = 0; j < Hem; j++)
                {
                    float turn = j / (Hem - 1f) * Mathf.PI;
                    at[(Lining + j) * Across + i] = new Vector3(x, Mathf.Lerp(under, top, .5f - .5f * Mathf.Cos(turn)), hem + Thick * .5f * (1f - Mathf.Sin(turn)));
                }
                for (int j = 0; j < Along; j++)
                {
                    float v = 1f - Mathf.Pow(1f - (j + 1f) / Along, 1.25f), z = Mathf.Lerp(hem + Thick * .5f, foot, v);
                    at[(Lining + Hem + j) * Across + i] = new Vector3(x, Mathf.Lerp(low, Top(z), Round((foot - z) / Mathf.Lerp(.07f, .12f, open))), z);
                }
            }
            return at;
        }

        /// <summary>From 0 at the edge to 1, round like cloth that turns down.</summary>
        private static float Round(float inwards)
        {
            float left = 1f - Mathf.Clamp01(inwards);
            return Mathf.Sqrt(1f - left * left);
        }

        private static float At(float[] map, float x, float z)
        {
            float a = Mathf.Clamp((x - FromX) / Cell, 0f, CellsX - 1.001f), b = Mathf.Clamp((z - FromZ) / Cell, 0f, CellsZ - 1.001f);
            int i = (int)a, j = (int)b;
            return Mathf.Lerp(Mathf.Lerp(map[j * CellsX + i], map[j * CellsX + i + 1], a - i), Mathf.Lerp(map[(j + 1) * CellsX + i], map[(j + 1) * CellsX + i + 1], a - i), b - j);
        }

        /// <summary>How high a cloth lies over everybody who may be under it at this moment.</summary>
        private static float[] Drape(float down)
        {
            var body = new float[CellsX * CellsZ];
            for (int j = 0; j < CellsZ; j++) for (int i = 0; i < CellsX; i++)
                body[j * CellsX + i] = Mathf.Abs(FromX + i * Cell) < .53f && FromZ + j * Cell < 1.05f ? Mattress : 0f;
            float hem = Posture.Hem(down);
            foreach (string who in Sleepers)
            {
                GameObject person = VillagerSheet.Awake(who, Vector3.zero, Quaternion.identity);
                var pose = person.GetComponent<VillagerBody>();
                pose.Softness = Mattress * down;
                pose.Show(Activity.Sleep, down, 0f);
                GameObject still = PoseSheet.Freeze(person);
                foreach (MeshFilter part in still.GetComponentsInChildren<MeshFilter>()) Mark(body, part, hem - .01f);
                Object.DestroyImmediate(still);
                Object.DestroyImmediate(person);
            }
            // Cloth spans hollows, falls away beside the body and has no sharp folds.
            float[] cloth = Slope(body, 1.15f);
            for (int round = 0; round < 3; round++) cloth = Smooth(cloth);
            for (int j = 0; j < CellsZ; j++) for (int i = 0; i < CellsX; i++)
            {
                // Sleeves and belt in motion lie a little higher than those laid down here.
                float sleeves = .025f * Mathf.InverseLerp(.24f, .06f, FromZ + j * Cell);
                cloth[j * CellsX + i] = Mathf.Max(cloth[j * CellsX + i], body[j * CellsX + i] - .01f) + sleeves;
            }
            return Smooth(cloth);
        }

        private static void Mark(float[] map, MeshFilter part, float from)
        {
            Vector3[] points = part.sharedMesh.vertices;
            for (int i = 0; i < points.Length; i++) points[i] = part.transform.position + part.transform.rotation * Vector3.Scale(points[i], part.transform.localScale);
            void Point(Vector3 p)
            {
                int i = Mathf.RoundToInt((p.x - FromX) / Cell), j = Mathf.RoundToInt((p.z - FromZ) / Cell);
                if (p.z < from || i < 0 || j < 0 || i >= CellsX || j >= CellsZ) return;
                map[j * CellsX + i] = Mathf.Max(map[j * CellsX + i], p.y);
            }
            int[] corners = part.sharedMesh.triangles;
            for (int t = 0; t < corners.Length; t += 3)
            {
                Vector3 a = points[corners[t]], b = points[corners[t + 1]], c = points[corners[t + 2]];
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a - b).magnitude, (b - c).magnitude, (c - a).magnitude) / Cell), 1, 12);
                for (int u = 0; u <= steps; u++) for (int v = 0; u + v <= steps; v++) Point(a + (b - a) * (u / (float)steps) + (c - a) * (v / (float)steps));
            }
        }

        /// <summary>Lifts what lies beside something high, so that nothing is steeper than this.</summary>
        private static float[] Slope(float[] map, float steepest)
        {
            var cloth = (float[])map.Clone();
            float straight = steepest * Cell, across = straight * 1.4142f;
            void From(int i, int j, int di, int dj, float falls)
            {
                int a = i + di, b = j + dj;
                if (a >= 0 && b >= 0 && a < CellsX && b < CellsZ) cloth[j * CellsX + i] = Mathf.Max(cloth[j * CellsX + i], cloth[b * CellsX + a] - falls);
            }
            for (int j = 0; j < CellsZ; j++) for (int i = 0; i < CellsX; i++) { From(i, j, -1, 0, straight); From(i, j, 0, -1, straight); From(i, j, -1, -1, across); From(i, j, 1, -1, across); }
            for (int j = CellsZ - 1; j >= 0; j--) for (int i = CellsX - 1; i >= 0; i--) { From(i, j, 1, 0, straight); From(i, j, 0, 1, straight); From(i, j, 1, 1, across); From(i, j, -1, 1, across); }
            return cloth;
        }

        private static float[] Smooth(float[] map)
        {
            var result = new float[map.Length];
            for (int j = 0; j < CellsZ; j++) for (int i = 0; i < CellsX; i++)
            {
                float sum = 0f, parts = 0f;
                for (int b = Mathf.Max(0, j - 1); b <= Mathf.Min(CellsZ - 1, j + 1); b++) for (int a = Mathf.Max(0, i - 1); a <= Mathf.Min(CellsX - 1, i + 1); a++) { sum += map[b * CellsX + a]; parts++; }
                result[j * CellsX + i] = sum / parts;
            }
            return result;
        }
    }
}
