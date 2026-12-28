using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The linen round the leg of the riding horse, its knot, and the blood that runs down there before, all fitted to the skin of the model. The cloth goes round in a screw line, each round
    /// over a half of the one below, and is pulled tight: it spans what is hollow between bone and sinews.
    /// </summary>
    internal static class BandageMesh
    {
        private const int Around = 48;

        /// <param name="skin">The finest version of the horse, still as it was modelled.</param>
        public static HorseBandage Put(GameObject horse, SkinnedMeshRenderer skin)
        {
            Transform Bone(string name) => horse.GetComponentsInChildren<Transform>().First(t => t.name == name);
            string side = HorseBody.HurtSide > 0f ? "HR" : "HL";
            Transform cannon = Bone("Cannon" + side);
            Vector3 low = Bone("Pastern" + side).position, up = (cannon.position - low).normalized;
            float length = (cannon.position - low).magnitude;
            var leg = new GameObject("Bandage").transform;
            leg.SetPositionAndRotation(low, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, up), up));

            List<Vector3> corners = Skin(skin, leg, length);
            Known.Clear();
            float radius = Tight(corners, length * .4f).Average();
            Material linen = ArtSetup.Lit("linen", Color.white, "linen", .06f), blood = ArtSetup.Lit("blood_on_coat", new Color(.42f, .014f, .010f), null, .66f);
            Renderer wrap = Thing("Wrap", Keep(Cloth(corners, length, out Vector3 end)), linen, leg), knot = Thing("Knot", Keep(Knot()), linen, leg), wound = Thing("Wound", Keep(Blood(corners, length)), blood, leg);
            knot.transform.localPosition = end;
            leg.SetParent(cannon, true);
            wrap.enabled = knot.enabled = false;

            var bandage = horse.AddComponent<HorseBandage>();
            Paths.Wire(bandage, ("leg", leg), ("wrap", wrap.GetComponent<MeshFilter>()), ("knot", knot), ("blood", wound), ("linen", linen), ("spilled", ArtSetup.Material("blood_on_ground")), ("length", length), ("radius", radius));
            var group = horse.GetComponent<LODGroup>();
            LOD[] versions = group.GetLODs();
            for (int i = 0; i < versions.Length; i++) versions[i].renderers = versions[i].renderers.Concat(new[] { wrap, knot, wound }).ToArray();
            group.SetLODs(versions);
            return bandage;
        }

        private static Mesh Keep(Mesh mesh)
        {
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            string at = $"{Paths.Models}/Bandage{mesh.name}.asset";
            AssetDatabase.DeleteAsset(at);
            AssetDatabase.CreateAsset(mesh, at);
            return Paths.Load<Mesh>(at);
        }

        private static Renderer Thing(string name, Mesh mesh, Material look, Transform under)
        {
            var thing = new GameObject(name) { layer = Layers.CharacterIndex };
            thing.transform.SetParent(under, false);
            thing.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = thing.AddComponent<MeshRenderer>();
            shown.sharedMaterial = look;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the leg below casts the same one
            return shown;
        }

        /// <summary>The triangles of this leg, three corners each, seen from it.</summary>
        private static List<Vector3> Skin(SkinnedMeshRenderer skin, Transform leg, float length)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            Vector3[] points = baked.vertices.Select(p => leg.InverseTransformPoint(skin.transform.TransformPoint(p))).ToArray();
            int[] all = baked.triangles;
            Object.DestroyImmediate(baked);
            var found = new List<Vector3>();
            for (int i = 0; i < all.Length; i += 3)
            {
                Vector3 a = points[all[i]], b = points[all[i + 1]], c = points[all[i + 2]], m = (a + b + c) / 3f;
                if (m.y < -.1f || m.y > length + .1f || new Vector2(m.x, m.z).magnitude > .14f) continue;
                found.AddRange(new[] { a, b, c });
            }
            return found;
        }

        /// <summary>How far the skin is from the middle at this height, in that direction.</summary>
        private static float Far(List<Vector3> corners, float height, float angle)
        {
            Vector3 way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), from = new Vector3(0f, height, 0f);
            float far = 0f;
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 e = corners[i + 1] - corners[i], f = corners[i + 2] - corners[i], p = Vector3.Cross(way, f), s = from - corners[i], q = Vector3.Cross(s, e);
                float det = Vector3.Dot(e, p);
                if (Mathf.Abs(det) < 1e-10f) continue;
                float u = Vector3.Dot(s, p) / det, v = Vector3.Dot(way, q) / det;
                if (u < 0f || v < 0f || u + v > 1f) continue;
                far = Mathf.Max(far, Vector3.Dot(f, q) / det);
            }
            return far;
        }

        private static readonly Dictionary<int, float[]> Known = new Dictionary<int, float[]>();

        /// <summary>The same all round, for something that is pulled tight and spans the hollows.</summary>
        private static float[] Tight(List<Vector3> corners, float height)
        {
            int key = Mathf.RoundToInt(height * 500f);
            if (Known.TryGetValue(key, out float[] tight)) return tight;
            var at = new Vector2[Around];
            for (int i = 0; i < Around; i++)
            {
                float a = 2f * Mathf.PI * i / Around;
                at[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Far(corners, key / 500f, a);
            }
            tight = new float[Around];
            for (int k = 0; k < Around; k++)
            {
                float a = 2f * Mathf.PI * k / Around;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                tight[k] = at[k].magnitude;
                for (int i = 1; i < Around / 2; i++) for (int j = 1; i + j < Around / 2; j++)
                {
                    Vector2 p = at[(k + i) % Around], q = at[(k - j + Around) % Around];
                    float cross = way.x * (q.y - p.y) - way.y * (q.x - p.x);
                    if (Mathf.Abs(cross) > 1e-9f) tight[k] = Mathf.Max(tight[k], (p.x * (q.y - p.y) - p.y * (q.x - p.x)) / cross);
                }
            }
            return Known[key] = tight;
        }

        private static Vector3 On(List<Vector3> corners, float height, float angle, float over)
        {
            float at = Mathf.Repeat(angle / (2f * Mathf.PI), 1f) * Around;
            float[] tight = Tight(corners, height);
            float far = Mathf.Lerp(tight[(int)at % Around], tight[((int)at + 1) % Around], at - (int)at) + over;
            return new Vector3(Mathf.Cos(angle) * far, height, Mathf.Sin(angle) * far);
        }

        /// <summary>In the order in which it is wound: HorseBandage shows only the first part of its triangles.</summary>
        private static Mesh Cloth(List<Vector3> corners, float length, out Vector3 end)
        {
            const int across = HorseBandage.Across, rows = Bandaging.Rounds * HorseBandage.Steps;
            float[] share = { -.5f, -.49f, .05f, .5f }, over = { .0030f, .0105f, .0085f, .0045f };
            var points = new Vector3[(rows + 1) * across];
            var uv = new Vector2[points.Length];
            var triangles = new int[rows * (across - 1) * 6];
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows, a = 2f * Mathf.PI * Bandaging.Rounds * t, middle = HorseBandage.Height(t) * length, frays = .0016f * Mathf.Sin(a * 3.1f) + .0011f * Mathf.Sin(a * 7.3f + 1f);
                for (int k = 0; k < across; k++)
                {
                    points[i * across + k] = On(corners, middle + share[k] * HorseBandage.Wide + frays, a, over[k] + .0008f * Mathf.Sin(a * 5.3f + k * 2f));
                    uv[i * across + k] = new Vector2(t * Bandaging.Rounds, share[k] + .5f);
                }
            }
            for (int i = 0, n = 0; i < rows; i++) for (int k = 0; k + 1 < across; k++)
            {
                int a = i * across + k;
                foreach (int corner in new[] { a, a + 1, a + across, a + across, a + 1, a + across + 1 }) triangles[n++] = corner;
            }
            end = On(corners, HorseBandage.Height(1f) * length, 0f, .009f);
            return new Mesh { name = "Wrap", vertices = points, uv = uv, triangles = triangles };
        }

        /// <summary>Two ends crossed over each other, which hang down. x looks away from the leg.</summary>
        private static Mesh Knot()
        {
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            void Band(Vector3[] line, float[] wide, float thick)
            {
                int first = points.Count, n = line.Length;
                for (int i = 0; i < n; i++)
                {
                    Vector3 along = (line[Mathf.Min(i + 1, n - 1)] - line[Mathf.Max(i - 1, 0)]).normalized, across = Vector3.Cross(Vector3.right, along).normalized, away = Vector3.Cross(along, across);
                    foreach (Vector3 p in new[] { across * wide[i] + away * thick, -across * wide[i] + away * thick, -across * wide[i] - away * thick, across * wide[i] - away * thick }) { points.Add(line[i] + p); uv.Add(new Vector2(i * .08f, .22f + .5f * wide[i])); }
                }
                for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 4; k++)
                {
                    int a = first + i * 4 + k, b = first + i * 4 + (k + 1) % 4;
                    foreach (int corner in new[] { a, b, a + 4, a + 4, b, b + 4 }) { triangles.Add(corner); }
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Band(new[] { new Vector3(0f, .012f * s, -.022f), new Vector3(.010f, .004f * s, -.010f), new Vector3(.013f, -.002f * s, .003f), new Vector3(.006f, -.010f * s, .020f) }, new[] { .007f, .010f, .010f, .006f }, .0035f);
                float far = s < 0 ? 1f : .78f;
                Band(new[] { new Vector3(.006f, 0f, .006f * s), new Vector3(.014f, -.012f, .017f * s), new Vector3(.012f, -.040f * far, .026f * s), new Vector3(.007f, -.078f * far, .030f * s), new Vector3(.009f, -.100f * far, .036f * s) }, new[] { .006f, .009f, .013f, .014f, .015f }, .0012f);
            }
            return new Mesh { name = "Knot", vertices = points.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
        }

        /// <summary>A cut across the leg, and what runs down from it. The cloth covers all of it.</summary>
        private static Mesh Blood(List<Vector3> corners, float length)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            // A patch round a line on the skin: a broad middle, thin edges.
            void Run(float fromHeight, float fromAngle, float toHeight, float toAngle, int steps, System.Func<float, float> wide, float winds, bool upright)
            {
                int first = points.Count;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, h = Mathf.Lerp(fromHeight, toHeight, t) * length, a = Mathf.Lerp(fromAngle, toAngle, t) + winds * Mathf.Sin(t * 7f + fromAngle * 5f), w = wide(t);
                    for (int k = -1; k <= 1; k++)
                    {
                        float skin = Mathf.Max(.02f, Far(corners, h, a)), at = upright ? a + k * w / skin : a, up = upright ? h : h + k * w;
                        float far = Far(corners, up, at) + (k == 0 ? .0030f : .0008f);
                        points.Add(new Vector3(Mathf.Cos(at) * far, up, Mathf.Sin(at) * far));
                    }
                }
                for (int i = 0; i < steps; i++) for (int k = 0; k < 2; k++)
                {
                    int a = first + i * 3 + k;
                    triangles.AddRange(new[] { a, a + 1, a + 3, a + 3, a + 1, a + 4 });
                }
            }
            const float turned = .80f; // from the outside towards the front: seen by whoever comes, and by the camera when he kneels
            Run(.545f, turned - .62f, .605f, turned + .66f, 14, t => .0125f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t))) + .0004f, 0f, false);
            (float Angle, float To, float Wide)[] runs = { (-.45f, .28f, .0070f), (-.20f, .150f, .0105f), (.06f, .34f, .0065f), (.29f, .130f, .0115f), (.52f, .23f, .0075f) };
            foreach ((float angle, float to, float wide) in runs)
                Run(.575f + .04f * angle, turned + angle, to, turned + angle * .8f, 22, t => wide * (t < .1f ? 1.6f - 6f * t : t > .93f ? 1.25f * Mathf.Sqrt(Mathf.Max(0f, 1f - (t - .93f) / .07f)) + .05f : t > .8f ? Mathf.Lerp(.75f, 1.25f, (t - .8f) / .13f) : Mathf.Lerp(1f, .75f, t / .8f)), .05f, true);
            // Whichever way round a strip was laid, it looks out from the leg.
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = points[triangles[i]], n = Vector3.Cross(points[triangles[i + 1]] - a, points[triangles[i + 2]] - a);
                if (n.x * a.x + n.z * a.z < 0f) (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
            }
            return new Mesh { name = "Blood", vertices = points.ToArray(), uv = new Vector2[points.Count], triangles = triangles.ToArray() };
        }
    }
}
