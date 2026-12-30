using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// How near bow and quiver come to the bag on his back, frame by frame: "-movecheck folder -worn". The bundle and the roll below it are one solid thing on a bone of its own, so what lies round it is worked out once;
    /// below zero is how deep one is in the other.
    /// </summary>
    public sealed class BackGear
    {
        private const float Cell = .012f, Reach = .16f, Fine = .010f;

        public struct Nearest { public float Bow, Quiver; public string BowAt, QuiverAt; }

        private readonly SkinnedMeshRenderer _worn;
        private readonly Transform _wood, _quiver;
        private readonly LineRenderer _string;
        private readonly Vector3[] _bow, _case;
        private readonly Matrix4x4 _toBag;
        private readonly float _size;
        private readonly int _bone;
        private readonly Vector3 _from;
        private readonly int _nx, _ny, _nz;
        private readonly float[] _off;

        public Nearest Now { get; private set; }
        public bool IsWorn => _worn.enabled;
        public Vector3 Middle => _worn.bones[_bone].TransformPoint(_worn.sharedMesh.bindposes[_bone].MultiplyPoint3x4(_from + new Vector3(_nx, _ny, _nz) * (Cell * .5f)));

        public BackGear(Animator body, Bow bow)
        {
            foreach (SkinnedMeshRenderer one in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (one.name == BagModel.Worn) _worn = one;
            _bone = System.Array.FindIndex(_worn.bones, b => b.name == BagModel.Carried);
            _size = body.transform.lossyScale.y;
            _wood = bow.GetComponentInChildren<SkinnedMeshRenderer>(true).transform;
            _string = bow.GetComponentInChildren<LineRenderer>(true);
            foreach (Transform one in bow.GetComponentsInChildren<Transform>(true)) if (_quiver == null && one.name.StartsWith("Quiver")) _quiver = one;
            _bow = Points(_wood.GetComponent<SkinnedMeshRenderer>().sharedMesh, Matrix4x4.identity);
            MeshFilter leather = _quiver.GetComponentInChildren<MeshFilter>(true);
            _case = Points(leather.sharedMesh, _quiver.worldToLocalMatrix * leather.transform.localToWorldMatrix);
            // Everything of the bag but the strap, which goes with the kimono.
            Mesh mesh = _worn.sharedMesh;
            Vector3[] at = mesh.vertices;
            var bag = new List<int>();
            for (int part = 0; part < mesh.subMeshCount; part++) if (!_worn.sharedMaterials[part].name.StartsWith("bag_strap")) bag.AddRange(mesh.GetTriangles(part));
            var bounds = new Bounds(at[bag[0]], Vector3.zero);
            foreach (int i in bag) bounds.Encapsulate(at[i]);
            bounds.Expand(Reach * 2f);
            _from = bounds.min;
            (_nx, _ny, _nz) = (Mathf.CeilToInt(bounds.size.x / Cell) + 1, Mathf.CeilToInt(bounds.size.y / Cell) + 1, Mathf.CeilToInt(bounds.size.z / Cell) + 1);
            _off = new float[_nx * _ny * _nz];
            System.Threading.Tasks.Parallel.For(0, _nz, z =>
            {
                for (int y = 0; y < _ny; y++)
                for (int x = 0; x < _nx; x++)
                {
                    Vector3 p = _from + new Vector3(x, y, z) * Cell;
                    float least = float.MaxValue, round = 0f;
                    for (int i = 0; i < bag.Count; i += 3)
                    {
                        Vector3 a = at[bag[i]] - p, b = at[bag[i + 1]] - p, c = at[bag[i + 2]] - p;
                        least = Mathf.Min(least, ToTriangle(a, b, c));
                        float la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
                        round += 2f * Mathf.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb);
                    }
                    _off[(z * _ny + y) * _nx + x] = Mathf.Sqrt(least) * (Mathf.Abs(round) > Mathf.PI * 2f ? -1f : 1f); // seen from inside it is all round
                }
            });
            _toBag = mesh.bindposes[_bone].inverse;
        }

        /// <summary>The surface as points no further apart than a finger is thick.</summary>
        private static Vector3[] Points(Mesh mesh, Matrix4x4 place)
        {
            Vector3[] at = mesh.vertices;
            int[] of = mesh.triangles;
            var all = new HashSet<Vector3>();
            for (int i = 0; i < of.Length; i += 3)
            {
                Vector3 a = at[of[i]], b = at[of[i + 1]], c = at[of[i + 2]];
                int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max((b - a).magnitude, Mathf.Max((c - a).magnitude, (c - b).magnitude)) / Fine));
                for (int u = 0; u <= n; u++) for (int v = 0; v <= n - u; v++) all.Add(place.MultiplyPoint3x4(a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n)));
            }
            var points = new Vector3[all.Count];
            all.CopyTo(points);
            return points;
        }

        private static float ToTriangle(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float area = n.sqrMagnitude;
            if (area > 1e-16f && Vector3.Dot(Vector3.Cross(b - a, n), a) >= 0f && Vector3.Dot(Vector3.Cross(c - b, n), b) >= 0f && Vector3.Dot(Vector3.Cross(a - c, n), c) >= 0f) { float off = Vector3.Dot(a, n); return off * off / area; }
            return Mathf.Min(ToEdge(a, b), Mathf.Min(ToEdge(b, c), ToEdge(c, a)));
        }

        private static float ToEdge(Vector3 a, Vector3 b)
        {
            Vector3 way = b - a;
            float t = Mathf.Clamp01(-Vector3.Dot(a, way) / Mathf.Max(way.sqrMagnitude, 1e-16f));
            return (a + way * t).sqrMagnitude;
        }

        /// <summary>After everything is posed. Millimetres; further than a hand away it says only that.</summary>
        public void Measure()
        {
            Matrix4x4 bag = _toBag * _worn.bones[_bone].worldToLocalMatrix;
            var now = new Nearest { Bow = Reach, Quiver = Reach, BowAt = "", QuiverAt = "" };
            Least(_bow, bag * _wood.localToWorldMatrix, ref now.Bow, ref now.BowAt);
            for (int k = 0; k < 2; k++)
            {
                Vector3 a = bag.MultiplyPoint3x4(_string.GetPosition(k)), b = bag.MultiplyPoint3x4(_string.GetPosition(k + 1));
                for (int i = 0; i <= 80; i++) { Vector3 p = Vector3.Lerp(a, b, i / 80f); float off = Off(p) - .002f; if (off < now.Bow) (now.Bow, now.BowAt) = (off, "its string"); }
            }
            if (_quiver.gameObject.activeInHierarchy) Least(_case, bag * _quiver.localToWorldMatrix, ref now.Quiver, ref now.QuiverAt);
            (now.Bow, now.Quiver) = (now.Bow * _size * 1000f, now.Quiver * _size * 1000f);
            Now = now;
        }

        /// <summary>The bag and the mat while his hands bring them round: every knot of the cloth against wood, string and leather taken as rods.</summary>
        public void MeasureLoose(MeshFilter[] cloths)
        {
            var now = new Nearest { Bow = Reach, Quiver = Reach, BowAt = "", QuiverAt = "" };
            _bowRod ??= Rod(_bow, 60);
            _caseRod ??= Rod(_case, 14);
            Vector3[] wood = System.Array.ConvertAll(_bowRod, r => _wood.TransformPoint(r)), leather = System.Array.ConvertAll(_caseRod, r => _quiver.TransformPoint(r));
            Vector3[] cord = { _string.GetPosition(0), _string.GetPosition(1), _string.GetPosition(2) };
            foreach (MeshFilter cloth in cloths)
            {
                if (!cloth.gameObject.activeInHierarchy) continue;
                Matrix4x4 place = cloth.transform.localToWorldMatrix;
                cloth.sharedMesh.GetVertices(_knots);
                for (int i = _turn++ % 4; i < _knots.Count; i += 4) // the others in the next frames
                {
                    Vector3 p = place.MultiplyPoint3x4(_knots[i]);
                    Along(p, wood, _bowRod, cloth.name + " at the wood", ref now.Bow, ref now.BowAt);
                    Along(p, cord, null, cloth.name + " at the string", ref now.Bow, ref now.BowAt);
                    if (_quiver.gameObject.activeInHierarchy) Along(p, leather, _caseRod, cloth.name, ref now.Quiver, ref now.QuiverAt);
                }
            }
            (now.Bow, now.Quiver) = (now.Bow * 1000f, now.Quiver * 1000f);
            Now = now;
        }

        private readonly List<Vector3> _knots = new List<Vector3>();
        private int _turn;
        private Vector4[] _bowRod, _caseRod;

        /// <summary>The middle line of something long, from its lower end up, and how thick it is there.</summary>
        private Vector4[] Rod(Vector3[] points, int parts)
        {
            float low = float.MaxValue, top = float.MinValue;
            foreach (Vector3 p in points) (low, top) = (Mathf.Min(low, p.y), Mathf.Max(top, p.y));
            var rod = new List<Vector4>();
            for (int i = 0; i < parts; i++)
            {
                float from = Mathf.Lerp(low, top, i / (float)parts), to = Mathf.Lerp(low, top, (i + 1f) / parts), thick = 0f;
                List<Vector3> here = new List<Vector3>();
                Vector3 middle = Vector3.zero;
                foreach (Vector3 p in points) if (p.y >= from && p.y <= to) { here.Add(p); middle += p; }
                if (here.Count == 0) continue;
                middle /= here.Count;
                foreach (Vector3 p in here) thick = Mathf.Max(thick, new Vector2(p.x - middle.x, p.z - middle.z).magnitude);
                rod.Add(new Vector4(middle.x, middle.y, middle.z, thick * _size));
            }
            return rod.ToArray();
        }

        private static void Along(Vector3 p, Vector3[] rod, Vector4[] thick, string what, ref float least, ref string where)
        {
            for (int i = 0; i + 1 < rod.Length; i++)
            {
                float off = Mathf.Sqrt(ToEdge(rod[i] - p, rod[i + 1] - p)) - (thick == null ? .002f : Mathf.Max(thick[i].w, thick[i + 1].w));
                if (off < least) (least, where) = (off, what);
            }
        }

        private void Least(Vector3[] points, Matrix4x4 into, ref float least, ref string where)
        {
            foreach (Vector3 one in points)
            {
                Vector3 p = into.MultiplyPoint3x4(one);
                float off = Off(p);
                if (off < least) (least, where) = (off, $"at {p.x:0.00} {p.y:0.00} {p.z:0.00}");
            }
        }

        private float Off(Vector3 p)
        {
            Vector3 g = (p - _from) / Cell;
            int x = (int)g.x, y = (int)g.y, z = (int)g.z;
            if (g.x < 0f || g.y < 0f || g.z < 0f || x >= _nx - 1 || y >= _ny - 1 || z >= _nz - 1) return Reach;
            float fx = g.x - x, fy = g.y - y, fz = g.z - z;
            int i = (z * _ny + y) * _nx + x, up = _nx, on = _nx * _ny;
            float Row(int k) => _off[k] + (_off[k + 1] - _off[k]) * fx;
            return Mathf.Lerp(Mathf.Lerp(Row(i), Row(i + up), fy), Mathf.Lerp(Row(i + on), Row(i + on + up), fy), fz);
        }
    }
}
