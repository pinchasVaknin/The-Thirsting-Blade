using UnityEngine;

namespace Game
{
    /// <summary>The straw mat that Ren carries rolled up below his bag. It is rolled out to his right and lies on the land as the land is.</summary>
    public sealed class BagMat : MonoBehaviour
    {
        /// <summary>Metres: along the way it is rolled, and across.</summary>
        public const float Long = 1.30f, Deep = .56f, Thick = .006f, Core = .012f;
        private const int Along = 130, Across = 7;
        private const float Hem = .030f;

        private Mesh _mesh;
        private Vector3[] _points, _normals;
        private readonly float[] _land = new float[Along * Across];

        /// <summary>How thick the roll is while that share of it lies flat.</summary>
        public static float Radius(float flat) => Mathf.Sqrt(Long * (1f - flat) * Thick / Mathf.PI + Core * Core);

        public static BagMat Make(Material straw, Material hem)
        {
            var thing = new GameObject("Bag mat");
            thing.AddComponent<MeshRenderer>().sharedMaterials = new[] { straw, hem };
            BagMat made = thing.AddComponent<BagMat>();
            made.Weave();
            thing.AddComponent<MeshFilter>().sharedMesh = made._mesh;
            return made;
        }

        /// <summary>From one side to the other: hem, edge of the hem, straw, edge, hem.</summary>
        private static float Row(int row) => row == 0 ? 0f : row == 1 ? Hem : row == Across - 1 ? Deep : row == Across - 2 ? Deep - Hem : Mathf.Lerp(Hem, Deep - Hem, (row - 1f) / (Across - 3f));

        private void Weave()
        {
            (_points, _normals) = (new Vector3[Along * Across], new Vector3[Along * Across]);
            var uv = new Vector2[_points.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(Row(i % Across), i / Across / (Along - 1f) * Long) * 1.6f;
            var straw = new int[(Along - 1) * (Across - 3) * 6];
            var hem = new int[(Along - 1) * 2 * 6];
            for (int x = 0, s = 0, h = 0; x < Along - 1; x++)
            for (int z = 0; z < Across - 1; z++)
            {
                int a = x * Across + z;
                bool edge = z == 0 || z == Across - 2;
                int[] into = edge ? hem : straw;
                int k = edge ? h : s;
                (into[k], into[k + 1], into[k + 2], into[k + 3], into[k + 4], into[k + 5]) = (a, a + 1, a + Across, a + Across, a + 1, a + Across + 1);
                if (edge) h += 6; else s += 6;
            }
            _mesh = new Mesh { name = "Bag mat" };
            _mesh.MarkDynamic();
            (_mesh.vertices, _mesh.uv, _mesh.subMeshCount) = (_points, uv, 2);
            _mesh.SetTriangles(straw, 0);
            _mesh.SetTriangles(hem, 1);
        }

        private void OnDestroy() => Destroy(_mesh);

        /// <summary>Feels the land where it will lie, once.</summary>
        /// <param name="begins">The end that is laid down first, in the middle of its depth.</param>
        public void Feel(Vector3 begins, Quaternion way)
        {
            for (int i = 0; i < _land.Length; i++)
            {
                Vector3 at = begins + way * new Vector3(i / Across / (Along - 1f) * Long, 0f, Row(i % Across) - Deep * .5f);
                _land[i] = Physics.Raycast(at + Vector3.up * .5f, Vector3.down, out RaycastHit hit, 1f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point.y - begins.y : 0f;
            }
        }

        /// <summary>The height of the land below that place, against where it begins.</summary>
        public float Land(float along) => _land[Mathf.Clamp(Mathf.RoundToInt(along / Long * (Along - 1)), 0, Along - 1) * Across + Across / 2];

        private float At(float along, float across)
        {
            int z = 0;
            for (int i = 1; i < Across; i++) if (Mathf.Abs(Row(i) - Deep * .5f - across) < Mathf.Abs(Row(z) - Deep * .5f - across)) z = i;
            return _land[Mathf.Clamp(Mathf.RoundToInt(along / Long * (Along - 1)), 0, Along - 1) * Across + z];
        }

        /// <summary>How something lies on the mat where the land below it slopes: turned with it, and on the highest place, never into it.</summary>
        /// <param name="along">Its middle, from where the mat begins, and across from the middle of the mat.</param>
        public float Under(float along, float across, Vector2 size, out Quaternion turned)
        {
            float w = size.x * .5f, d = size.y * .5f;
            float right = (At(along + w, across - d) + At(along + w, across) + At(along + w, across + d)) / 3f, left = (At(along - w, across - d) + At(along - w, across) + At(along - w, across + d)) / 3f;
            float far = (At(along - w, across + d) + At(along, across + d) + At(along + w, across + d)) / 3f, near = (At(along - w, across - d) + At(along, across - d) + At(along + w, across - d)) / 3f;
            float x = (right - left) / size.x, z = (far - near) / size.y, high = float.MinValue;
            for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) high = Mathf.Max(high, At(along + w * i * .5f, across + d * j * .5f) - x * w * i * .5f - z * d * j * .5f);
            turned = Quaternion.FromToRotation(Vector3.up, new Vector3(-x, 1f, -z));
            return high;
        }

        /// <param name="flat">How much of it lies flat, 0..1; at 0 it is a roll that may be anywhere.</param>
        /// <param name="lies">0 in his hand, 1 on the ground.</param>
        public void Lie(Vector3 begins, Quaternion way, float flat, float lies)
        {
            transform.SetPositionAndRotation(begins, way);
            float ends = Long * flat, thick = Radius(flat);
            for (int x = 0; x < Along; x++)
            {
                float s = x / (Along - 1f) * Long, px = s, py = .004f + .002f * Mathf.Sin(s * 23f);
                Vector3 normal = Vector3.up;
                if (s > ends)
                {
                    // Round and round, each time a little nearer to its middle.
                    float r = Mathf.Sqrt(Mathf.Max(Core * Core, thick * thick - (s - ends) * Thick / Mathf.PI)), turned = 2f * Mathf.PI * (thick - r) / Thick;
                    (px, py) = (ends + r * Mathf.Sin(turned), .004f + thick - r * Mathf.Cos(turned));
                    normal = new Vector3(-Mathf.Sin(turned), Mathf.Cos(turned), 0f);
                }
                int ground = Mathf.Clamp(Mathf.RoundToInt(px / Long * (Along - 1)), 0, Along - 1) * Across;
                for (int z = 0; z < Across; z++)
                {
                    float hem = z < 2 || z > Across - 3 ? .0015f : 0f;
                    _points[x * Across + z] = new Vector3(px, py + _land[ground + z] * lies, Row(z) - Deep * .5f) + normal * hem;
                    _normals[x * Across + z] = normal;
                }
            }
            _mesh.vertices = _points;
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
        }
    }
}
