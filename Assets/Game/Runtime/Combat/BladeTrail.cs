using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The faint blur of fast steel, exactly where it passed. It should be felt rather than noticed.
    /// </summary>
    [RequireComponent(typeof(Combatant), typeof(SwordAnimator))]
    public sealed class BladeTrail : MonoBehaviour
    {
        private const int Samples = 20;
        private const int Smooth = 4;
        private const int Rows = (Samples - 1) * Smooth + 1;
        private const float Life = .07f;

        [SerializeField] private Material material;

        private static readonly Color Steel = new Color(.80f, .87f, 1f), Lava = new Color(1f, .07f, .015f);

        private readonly Vector3[] _base = new Vector3[Samples], _tip = new Vector3[Samples];
        private readonly float[] _born = new float[Samples];
        private readonly Vector3[] _vertices = new Vector3[Rows * 2];
        private readonly Color[] _colors = new Color[Rows * 2];
        private Combatant _combatant;
        private SwordAnimator _sword;
        private GameObject _view;
        private Mesh _mesh;
        private int _count;

        private void Awake()
        {
            _combatant = GetComponent<Combatant>();
            _sword = GetComponent<SwordAnimator>();
            _sword.Posed += Record;
            _mesh = new Mesh { name = "Blade trail" };
            _mesh.MarkDynamic();
            var uv = new Vector2[Rows * 2];
            for (int i = 0; i < uv.Length; i++) uv[i] = Vector2.one * .5f; // the solid centre of the soft dot
            var triangles = new int[(Rows - 1) * 6];
            for (int i = 0, t = 0; i < Rows - 1; i++)
            {
                int v = i * 2;
                triangles[t++] = v; triangles[t++] = v + 1; triangles[t++] = v + 2;
                triangles[t++] = v + 2; triangles[t++] = v + 1; triangles[t++] = v + 3;
            }
            _mesh.vertices = _vertices;
            _mesh.uv = uv;
            _mesh.triangles = triangles;

            _view = new GameObject("Blade trail");
            _view.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var view = _view.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _view.SetActive(false);
        }

        private void OnDisable() { if (_view != null) _view.SetActive(false); _count = 0; }

        private void OnDestroy()
        {
            Destroy(_view);
            Destroy(_mesh);
        }

        private void Record()
        {
            Fighter fighter = _combatant.Fighter;
            if (fighter.State == CombatState.Windup) _count = 0;
            bool cutting = fighter.State == CombatState.Strike || fighter.State == CombatState.Recovery && fighter.StateTime < .05f;
            if (cutting) Add(Vector3.Lerp(_sword.BladeBase, _sword.BladeTip, .45f), _sword.BladeTip);
            bool visible = _count > 2 && Time.time - _born[_count - 1] < Life;
            if (_view.activeSelf != visible) _view.SetActive(visible);
            if (visible) Draw();
        }

        private void Add(Vector3 inner, Vector3 tip)
        {
            if (_count > 0 && (_tip[_count - 1] - tip).sqrMagnitude < .0004f) return;
            if (_count == Samples)
            {
                System.Array.Copy(_base, 1, _base, 0, Samples - 1);
                System.Array.Copy(_tip, 1, _tip, 0, Samples - 1);
                System.Array.Copy(_born, 1, _born, 0, Samples - 1);
                _count--;
            }
            _base[_count] = inner;
            _tip[_count] = tip;
            _born[_count++] = Time.time;
        }

        private void Draw()
        {
            bool burns = _combatant.Fighter.Burns;
            Color color = burns ? Lava : Steel;
            int rows = (_count - 1) * Smooth + 1;
            for (int r = 0; r < Rows; r++)
            {
                float at = Mathf.Min(r, rows - 1) / (float)Smooth;
                int i = Mathf.Min((int)at, _count - 2);
                float t = at - i, along = at / (_count - 1);
                float fresh = Mathf.Clamp01(1f - (Time.time - Mathf.Lerp(_born[i], _born[i + 1], t)) / Life);
                Vector3 inner = Curve(_base, i, t), tip = Curve(_tip, i, t);
                // Thin where the stroke began, full at the blade, like a loaded brush.
                _vertices[r * 2] = Vector3.Lerp(tip, inner, Mathf.Sqrt(along) * fresh);
                _vertices[r * 2 + 1] = tip;
                color.a = 0f;
                _colors[r * 2] = color;
                color.a = fresh * (burns ? .5f : .22f);
                _colors[r * 2 + 1] = color;
            }
            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
        }

        private Vector3 Curve(Vector3[] p, int i, float t)
        {
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(_count - 1, i + 2)];
            return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }
    }
}
