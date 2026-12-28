using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// The bleeding leg of the horse and the white linen round it. While Ren winds it (<see cref="Bandaging"/>) the roll goes from hand to hand and grows thin, a strip leads from it
    /// to the leg, and as much of the cloth is seen as is on it already. Then it stays there, through the whole game, until somebody sets <see cref="IsOn"/> to false.
    /// The shapes are made by BandageMesh.cs; all of it is seen from the leg: 0 at the fetlock, y up to the hock, x away from the horse, z to its front.
    /// </summary>
    [DefaultExecutionOrder(130)] // after the hands
    public sealed class HorseBandage : MonoBehaviour
    {
        /// <summary>Where the lower edge of the first round and the upper edge of the last one lie, parts of the way from fetlock to hock; how wide the cloth is, metres.</summary>
        public const float Low = .09f, High = .74f, Wide = .068f;
        /// <summary>Corners of the cloth in one row across it, rows in one round.</summary>
        public const int Across = 4, Steps = 40;
        private const float Away = .050f, RollFull = .031f, RollEmpty = .011f, Lead = 1.05f, Puddle = .17f;

        [SerializeField] private Transform leg;
        [SerializeField] private MeshFilter wrap;
        [SerializeField] private Renderer knot, blood;
        [SerializeField] private Material linen, spilled;
        [SerializeField] private float length, radius;

        private readonly Vector3[] _edge = new Vector3[4];
        private Bandaging _work;
        private SwordAnimator _who;
        private Renderer _shown;
        private Mesh _cloth, _strip, _stain;
        private Vector3[] _rows;
        private Transform _roll, _tail;
        private bool _on;

        /// <summary>The cloth is on the leg, and nothing of the wound is seen.</summary>
        public bool IsOn
        {
            get => _on;
            set { _on = value; Learn(); Show(value ? 1f : 0f, value ? 1f : 0f); blood.enabled = !value; }
        }

        public Vector3 Middle => leg.TransformPoint(new Vector3(0f, length * (Low + High) * .5f, 0f));

        /// <summary>For tests: how far a fist is from the middle of the leg.</summary>
        public float Off(Vector3 fist)
        {
            Vector3 at = leg.InverseTransformPoint(fist);
            return new Vector2(at.x, at.z).magnitude;
        }

        private void Awake() => Learn();

        private void Learn()
        {
            if (_cloth != null) return;
            _cloth = wrap.mesh; // its own: how much of it is seen changes
            _rows = _cloth.vertices;
            _shown = wrap.GetComponent<Renderer>();
            Show(0f, 0f);
        }

        private void Start()
        {
            if (_on || !SwordBlood.Ground(leg.position + Vector3.up * .5f, out RaycastHit hit)) return;
            // What has run down lies under the leg, and stays there when the horse goes.
            _stain = SwordBlood.Stain();
            SwordBlood.Fit(_stain, hit.point, Puddle);
            Transform puddle = Thing("Blood of the horse", _stain, spilled, transform.parent);
            puddle.SetPositionAndRotation(hit.point, Quaternion.identity);
            puddle.localScale = new Vector3(Puddle, 1f, Puddle * .8f);
        }

        private void OnDestroy() { Destroy(_cloth); Destroy(_strip); Destroy(_stain); }

        private static Transform Thing(string name, Mesh shape, Material look, Transform under)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(under, false);
            thing.AddComponent<MeshFilter>().sharedMesh = shape;
            var shown = thing.AddComponent<MeshRenderer>();
            (shown.sharedMaterial, shown.shadowCastingMode) = (look, ShadowCastingMode.Off);
            return thing.transform;
        }

        /// <summary>He kneels down beside it.</summary>
        public void Begin(Bandaging work, SwordAnimator who)
        {
            (_work, _who) = (work, who);
            if (_roll != null) return;
            GameObject roll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(roll.GetComponent<Collider>());
            roll.GetComponent<Renderer>().sharedMaterial = linen;
            _roll = roll.transform;
            _strip = new Mesh { name = "Strip", vertices = _edge, uv = new[] { Vector2.zero, Vector2.up, Vector2.right, Vector2.one }, triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 } };
            _strip.MarkDynamic();
            _tail = Thing("Strip", _strip, linen, leg);
        }

        /// <summary>Where the two fists belong, seen from the leg: opposite each other, and behind it and before it they meet.</summary>
        public static void Hands(float progress, float radius, float length, out Vector3 left, out Vector3 right)
        {
            float winds = Bandaging.Winds(progress), a = winds * Bandaging.Rounds * 2f * Mathf.PI, far = radius + Away, side = Mathf.Abs(Mathf.Sin(a));
            float knots = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Bandaging.Wound, Bandaging.Wound + .03f, progress)), pulls = Mathf.Sin(Mathf.PI * 2f * Mathf.InverseLerp(Bandaging.Wound + .03f, Bandaging.Tied, progress));
            var at = new Vector3(Mathf.Cos(a) * far, Height(winds) * length, Mathf.Max(side * far, .034f) + knots * .05f * pulls * pulls);
            right = at;
            left = new Vector3(at.x, at.y, -at.z);
        }

        public void Hands(float progress, out Vector3 left, out Vector3 right)
        {
            Hands(progress, radius, length, out left, out right);
            (left, right) = (leg.TransformPoint(left), leg.TransformPoint(right));
        }

        /// <summary>The middle of the cloth at so much of its way up, 0..1.</summary>
        public static float Height(float winds) => Mathf.Lerp(Low + .09f, High - .09f, winds);

        /// <param name="cloth">How much of it is on the leg, and <paramref name="tied"/> how much of the knot.</param>
        private void Show(float cloth, float tied)
        {
            int rows = Mathf.Clamp(Mathf.RoundToInt(cloth * Bandaging.Rounds * Steps), 0, Bandaging.Rounds * Steps);
            _shown.enabled = rows > 0;
            _cloth.SetSubMesh(0, new SubMeshDescriptor(0, rows * (Across - 1) * 6), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            knot.enabled = tied > 0f;
            knot.transform.localScale = Vector3.one * Mathf.Lerp(.35f, 1f, tied);
        }

        private void LateUpdate()
        {
            if (_work == null || GameTime.Paused) return;
            float t = _work.Progress;
            bool winding = _work.Going && t >= Bandaging.Starts && t < Bandaging.Wound + .03f;
            _roll.gameObject.SetActive(_work.Going && t >= Bandaging.TakesOut && t < Bandaging.Wound + .03f);
            _tail.gameObject.SetActive(winding);
            if (!_work.Going) { _work = null; if (!_on) IsOn = false; return; }
            if (_on) return;
            float winds = Bandaging.Winds(t), ends = Mathf.InverseLerp(Bandaging.Wound, Bandaging.Wound + .03f, t);
            float laid = winds - Mathf.Min(winds, Lead / (2f * Mathf.PI * Bandaging.Rounds)) * (1f - ends);
            Show(laid, Mathf.InverseLerp(Bandaging.Wound + .02f, Bandaging.Tied - .02f, t));
            float inRight = Mathf.SmoothStep(0f, 1f, Bandaging.InTheRight(t)), thick = Mathf.Lerp(RollFull, RollEmpty, winds);
            Vector3 up = t < Bandaging.Starts ? Vector3.Slerp(_who.transform.up, leg.up, Mathf.InverseLerp(Bandaging.TakesOut, Bandaging.Starts, t)) : leg.up;
            _roll.SetPositionAndRotation(Vector3.Lerp(_who.LeftFist, _who.RightFist, inRight), Quaternion.LookRotation(leg.forward, up));
            _roll.localScale = new Vector3(thick * 2f, Wide * .5f, thick * 2f);
            if (!winding) return;
            int row = Mathf.Clamp(Mathf.RoundToInt(laid * Bandaging.Rounds * Steps), 0, Bandaging.Rounds * Steps) * Across;
            Vector3 roll = leg.InverseTransformPoint(_roll.position), half = Vector3.up * (Wide * .5f);
            (_edge[0], _edge[1], _edge[2], _edge[3]) = (_rows[row + 1], _rows[row + Across - 1], roll - half, roll + half);
            _strip.vertices = _edge;
            _strip.RecalculateNormals();
            _strip.RecalculateBounds();
        }
    }
}
