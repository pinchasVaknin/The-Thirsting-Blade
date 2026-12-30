using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// Ren's bag standing before him: one large cloth, from the tied bundle until it lies open round his things. Every moment of it was simulated by make_bag.py (BagCloth.bytes); here it is given its thickness and laid on the land.
    /// </summary>
    public sealed class BagModel : MonoBehaviour
    {
        /// <summary>What he has on his back is called so.</summary>
        public const string Worn = "BagWorn", Carried = "BagCarried";
        /// <summary>Metres: the height of the knot, and of what lies in it.</summary>
        public const float Knot = .205f, Floor = .014f;

        private const int Head = 12, Fields = 15;
        private const float Unit = 1f / 40000f, Field = .08f, Thick = .0016f, Hem = .0026f;

        [SerializeField] private TextAsset cloth;
        [SerializeField] private Material material;

        [StructLayout(LayoutKind.Sequential)]
        private struct Corner { public float3 At, Normal; public float4 Tangent; }

        private Mesh _mesh;
        private int _side, _moments;
        private NativeArray<short> _all;
        private NativeArray<Corner> _corners;
        private NativeArray<float3> _points;
        private NativeArray<float> _land;
        private NativeArray<int> _edge;

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1),
        };

        /// <summary>Where that hand holds the cloth, from the foot of the bag: -1 the left one, +1 the right one.</summary>
        /// <param name="opened">0 tied, 1 it lies open.</param>
        public static Vector3 Grip(float side, float opened)
        {
            float[] all = BagGrips.At;
            int moments = all.Length / 6;
            float t = Mathf.Clamp01(opened) * (moments - 1);
            int a = Mathf.Min((int)t, moments - 2), k = a * 6 + (side > 0f ? 3 : 0);
            return Vector3.Lerp(new Vector3(all[k], all[k + 1], all[k + 2]), new Vector3(all[k + 6], all[k + 7], all[k + 8]), t - a);
        }

        private void Awake()
        {
            NativeArray<byte> file = cloth.GetData<byte>();
            _side = file.GetSubArray(0, 4).Reinterpret<int>(1)[0];
            _moments = file.GetSubArray(4, 4).Reinterpret<int>(1)[0];
            int count = _side * _side, rim = 4 * (_side - 1);
            _all = file.GetSubArray(Head + _moments * 24, _moments * count * 6).Reinterpret<short>(1);
            _points = new NativeArray<float3>(count, Allocator.Persistent);
            _corners = new NativeArray<Corner>(count * 2 + rim * 2, Allocator.Persistent);
            _land = new NativeArray<float>(Fields * Fields, Allocator.Persistent);
            _edge = new NativeArray<int>(rim, Allocator.Persistent);
            for (int i = 0; i < _side - 1; i++) (_edge[i], _edge[i + _side - 1], _edge[i + 2 * (_side - 1)], _edge[i + 3 * (_side - 1)]) = (i, _side - 1 + i * _side, count - 1 - i, count - _side - i * _side);
            Sew(count, rim);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Two layers and the hem between them. The picture has the outside at its left, the inside at its right.</summary>
        private void Sew(int count, int rim)
        {
            var uv = new NativeArray<Vector2>(_corners.Length, Allocator.Temp);
            for (int k = 0; k < count; k++)
            {
                var at = new Vector2(k % _side / (_side - 1f) * .5f, k / _side / (_side - 1f));
                (uv[k], uv[k + count]) = (at + new Vector2(.5f, 0f), at);
            }
            for (int i = 0; i < rim; i++) uv[count * 2 + i * 2] = uv[count * 2 + i * 2 + 1] = uv[_edge[i] + count];
            var corners = new int[(_side - 1) * (_side - 1) * 12 + rim * 6];
            int n = 0;
            void Face(int a, int b, int c) { corners[n++] = a; corners[n++] = b; corners[n++] = c; }
            for (int j = 0; j + 1 < _side; j++)
            for (int i = 0; i + 1 < _side; i++)
            {
                int a = j * _side + i, b = a + _side;
                Face(a, b, a + 1); Face(a + 1, b, b + 1);
                Face(a + count, a + 1 + count, b + count); Face(a + 1 + count, b + 1 + count, b + count);
            }
            for (int i = 0; i < rim; i++)
            {
                int a = count * 2 + i * 2, b = count * 2 + (i + 1) % rim * 2;
                Face(a, b, a + 1); Face(b, b + 1, a + 1);
            }
            _mesh = new Mesh { name = "Bag cloth" };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(_corners.Length, Layout);
            _mesh.SetVertexBufferData(uv, 0, 0, uv.Length, 1);
            _mesh.SetTriangles(corners, 0, false);
            _mesh.bounds = new Bounds(new Vector3(0f, .1f, 0f), new Vector3(1.2f, .6f, 1.2f));
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            _points.Dispose();
            _corners.Dispose();
            _land.Dispose();
            _edge.Dispose();
        }

        /// <summary>Feels the land where the cloth will lie, once.</summary>
        /// <param name="stands">Where the foot of the bag will stand.</param>
        public void Feel(Vector3 stands, Quaternion way)
        {
            for (int i = 0; i < _land.Length; i++)
            {
                Vector3 at = stands + way * new Vector3((i % Fields - Fields / 2) * Field, 0f, (i / Fields - Fields / 2) * Field);
                _land[i] = Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out RaycastHit hit, 1f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point.y - stands.y : 0f;
            }
            float middle = _land[_land.Length / 2];
            for (int i = 0; i < _land.Length; i++) _land[i] -= middle;
        }

        /// <summary>How high something lies on the open cloth at that place.</summary>
        public float LiesAt(float x, float z, float reach)
        {
            int count = _side * _side, from = (_moments - 1) * count * 3;
            float high = 0f;
            for (int k = 0; k < count; k++)
            {
                float dx = _all[from + k * 3] * Unit - x, dz = _all[from + k * 3 + 2] * Unit - z, y = _all[from + k * 3 + 1] * Unit;
                if (dx * dx + dz * dz < reach * reach) high = Mathf.Max(high, y);
            }
            return high + Thick;
        }

        /// <param name="opened">0 tied, 1 it lies open.</param>
        /// <param name="stands">1 it stands on the land, 0 it is carried.</param>
        public void Show(float opened, float stands)
        {
            int count = _side * _side;
            float t = Mathf.Clamp01(opened) * (_moments - 1);
            int a = Mathf.Min((int)t, _moments - 2);
            var goes = new Goes { From = _all.GetSubArray(a * count * 3, count * 3), To = _all.GetSubArray((a + 1) * count * 3, count * 3), Share = t - a, Land = _land, Stands = stands, Points = _points };
            var dresses = new Dresses { Points = _points, Edge = _edge, Side = _side, Corners = _corners };
            dresses.Schedule(goes.Schedule(count, 1024)).Complete();
            _mesh.SetVertexBufferData(_corners, 0, 0, _corners.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        [BurstCompile]
        private struct Goes : IJobParallelFor
        {
            [ReadOnly] public NativeArray<short> From, To;
            [ReadOnly] public NativeArray<float> Land;
            public float Share, Stands;
            [WriteOnly] public NativeArray<float3> Points;

            public void Execute(int k)
            {
                float3 at = math.lerp(new float3(From[k * 3], From[k * 3 + 1], From[k * 3 + 2]), new float3(To[k * 3], To[k * 3 + 1], To[k * 3 + 2]), Share) * Unit;
                float x = math.clamp(at.x / Field + Fields / 2, 0f, Fields - 1.001f), z = math.clamp(at.z / Field + Fields / 2, 0f, Fields - 1.001f);
                int i = (int)x, j = (int)z, a = j * Fields + i;
                at.y += Stands * math.lerp(math.lerp(Land[a], Land[a + 1], x - i), math.lerp(Land[a + Fields], Land[a + Fields + 1], x - i), z - j);
                Points[k] = at;
            }
        }

        [BurstCompile]
        private struct Dresses : IJob
        {
            [ReadOnly] public NativeArray<float3> Points;
            [ReadOnly] public NativeArray<int> Edge;
            public int Side;
            [NativeDisableParallelForRestriction] public NativeArray<Corner> Corners;

            public void Execute()
            {
                int count = Side * Side;
                for (int k = 0; k < count; k++)
                {
                    int i = k % Side, j = k / Side, l = i > 0 ? k - 1 : k, r = i + 1 < Side ? k + 1 : k, n = j > 0 ? k - Side : k, f = j + 1 < Side ? k + Side : k;
                    float3 along = Points[r] - Points[l], inside = math.normalizesafe(math.cross(Points[f] - Points[n], along), math.up());
                    along = math.normalizesafe(along - inside * math.dot(along, inside), new float3(1f, 0f, 0f));
                    float edge = math.min(math.min(i, j), math.min(Side - 1 - i, Side - 1 - j)), thick = edge < 1.5f ? Hem : Thick;
                    Corners[k] = new Corner { At = Points[k] + inside * thick, Normal = inside, Tangent = new float4(along, 1f) };
                    Corners[k + count] = new Corner { At = Points[k] - inside * thick, Normal = -inside, Tangent = new float4(along, -1f) };
                }
                for (int e = 0; e < Edge.Length; e++)
                {
                    int k = Edge[e], before = Edge[(e + Edge.Length - 1) % Edge.Length], after = Edge[(e + 1) % Edge.Length];
                    float3 runs = math.normalizesafe(Points[after] - Points[before], new float3(1f, 0f, 0f)), away = math.normalizesafe(math.cross(runs, Corners[k].Normal), Corners[k].Normal);
                    var hem = new Corner { At = Corners[k].At, Normal = away, Tangent = new float4(runs, 1f) };
                    Corners[count * 2 + e * 2] = hem;
                    hem.At = Corners[k + count].At;
                    Corners[count * 2 + e * 2 + 1] = hem;
                }
            }
        }
    }
}
