using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// What wakes in the blade: a crack from the guard towards the point, the light in it, and blood that creeps into it. A thin skin over both sides of the steel,
    /// drawn by Crack.shader. The blade is the one of katana() in build_models.py.
    /// </summary>
    public sealed class SwordMark : MonoBehaviour
    {
        private static readonly int GrownId = Shader.PropertyToID("_Grown"), HeatId = Shader.PropertyToID("_Heat"), BloodId = Shader.PropertyToID("_Blood");
        private const int Rows = 30;
        private const float Long = .72f, Off = .0004f;

        private Material _look;
        private Renderer _skin;
        private float _grown, _heat, _blood;

        /// <summary>How far along the blade the crack reaches, 0..1.</summary>
        public float Grown { get => _grown; set => Set(GrownId, ref _grown, value); }
        /// <summary>0 is a cold dark line, 1 glows.</summary>
        public float Heat { get => _heat; set => Set(HeatId, ref _heat, value); }
        /// <summary>1 wet all over, 0 all of it has gone into the crack.</summary>
        public float Blood { get => _blood; set => Set(BloodId, ref _blood, value); }

        private void Set(int id, ref float now, float value)
        {
            now = value;
            _look.SetFloat(id, value);
            _skin.enabled = _grown > 0f || _blood > 0f;
        }

        public static SwordMark On(SwordAnimator wearer, Material crack)
        {
            var thing = new GameObject("Crack");
            thing.transform.SetParent(wearer.Sword, false);
            thing.AddComponent<MeshFilter>().sharedMesh = Skin();
            var mark = thing.AddComponent<SwordMark>();
            mark._skin = thing.AddComponent<MeshRenderer>();
            mark._skin.sharedMaterial = mark._look = new Material(crack);
            mark._skin.shadowCastingMode = ShadowCastingMode.Off;
            mark.Grown = mark.Heat = mark.Blood = 0f;
            return mark;
        }

        private static Mesh Skin()
        {
            var points = new Vector3[(Rows + 1) * 6];
            var normals = new Vector3[points.Length];
            var uv = new Vector2[points.Length];
            var faces = new int[Rows * 2 * 2 * 6];
            int f = 0;
            for (int i = 0; i <= Rows; i++)
            {
                float t = i / (float)Rows, bow = 2f * t - 1f, middle = -.018f * (1f - bow * bow) + .012f * t, w = .031f - .008f * t, th = .0034f - .001f * t;
                float k = Mathf.Clamp01((t - .945f) / .055f), edge = -w * Mathf.Pow(1f - k, .7f), ridge = -w * .32f * (1f - k * .8f);
                for (int side = 0; side < 2; side++)
                for (int p = 0; p < 3; p++)
                {
                    float x = p == 0 ? 0f : p == 1 ? th : th * .8f, y = p == 0 ? edge : p == 1 ? ridge : 0f, sign = side == 0 ? 1f : -1f;
                    int at = i * 6 + side * 3 + p;
                    points[at] = new Vector3(sign * (x + Off), y + middle + .012f * k, t * Long);
                    normals[at] = new Vector3(sign, p == 0 ? -.12f : 0f, 0f).normalized;
                    uv[at] = new Vector2(t, y / -.031f); // across: 0 at the back, 1 at the edge
                    if (i == Rows || p == 2) continue;
                    int a = at, b = at + 1, c = at + 6, d = at + 7;
                    (faces[f++], faces[f++], faces[f++], faces[f++], faces[f++], faces[f++]) = side == 0 ? (a, b, c, b, d, c) : (a, c, b, b, c, d);
                }
            }
            return new Mesh { name = "Skin of the blade", vertices = points, normals = normals, uv = uv, triangles = faces };
        }

        private void OnDestroy() => Destroy(_look);
    }
}
