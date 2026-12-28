using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>The blood of somebody who lies on the ground: a pool that spreads under him, and stains where he is dragged. A sword that drinks takes it back.</summary>
    public sealed class Bleeding : MonoBehaviour
    {
        private const float Widest = .64f, Spreads = 7f, Between = .34f;
        private const int Most = 18;

        [SerializeField] private Material blood;

        private Transform _pool;
        private readonly Transform[] _stains = new Transform[Most];
        private readonly float[] _wide = new float[Most];
        private Mesh _under, _stain;
        private Vector3 _last;
        private float _time, _drunk;
        private int _count;
        private bool _bleeds;

        /// <summary>How much of it is gone into the sword, 0..1.</summary>
        public float Drunk { get => _drunk; set { _drunk = Mathf.Clamp01(value); Show(); } }

        /// <summary>He lies there; the wound is above this place.</summary>
        public void Begin(Vector3 at)
        {
            if (_bleeds || !SwordBlood.Ground(at + Vector3.up, out RaycastHit hit)) return;
            Make();
            (_bleeds, _time, _last) = (true, 0f, at);
            SwordBlood.Fit(_under, hit.point, Widest);
            _pool.SetPositionAndRotation(hit.point, Quaternion.identity);
            _pool.gameObject.SetActive(true);
            Show();
        }

        /// <summary>He is dragged over this place.</summary>
        public void Trail(Vector3 at)
        {
            if ((at - _last).magnitude > 1.5f) _last = at; // he was brought there out of sight
            if (!_bleeds || _count >= Most || (at - _last).magnitude < Between || !SwordBlood.Ground(at + Vector3.up, out RaycastHit hit)) return;
            Vector3 way = at - _last;
            _last = at;
            Transform one = _stains[_count];
            one.SetPositionAndRotation(hit.point + hit.normal * .007f, Quaternion.LookRotation(Vector3.ProjectOnPlane(way, hit.normal), hit.normal));
            _wide[_count] = Mathf.Lerp(.13f, .05f, _count / (Most - 1f)) * Random.Range(.8f, 1.2f); // less and less
            one.gameObject.SetActive(true);
            _count++;
            Show();
        }

        public void Clean()
        {
            (_bleeds, _drunk, _count) = (false, 0f, 0);
            if (_pool == null) return;
            _pool.gameObject.SetActive(false);
            foreach (Transform one in _stains) one.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_bleeds || _time > Spreads * 5f || _drunk > 0f) return;
            _time += Time.deltaTime;
            Show();
        }

        private void Show()
        {
            if (!_bleeds) return;
            float left = 1f - _drunk, wide = Widest * (1f - Mathf.Exp(-_time / Spreads)) * left;
            _pool.localScale = new Vector3(wide, 1f, wide * .8f);
            for (int i = 0; i < _count; i++) _stains[i].localScale = new Vector3(_wide[i] * left, .5f, _wide[i] * 2.6f * left);
        }

        private void Make()
        {
            if (_pool != null) return;
            (_under, _stain) = (SwordBlood.Stain(), SwordBlood.Stain());
            _pool = Thing(_under);
            for (int i = 0; i < Most; i++) _stains[i] = Thing(_stain);
        }

        private Transform Thing(Mesh shape)
        {
            var thing = new GameObject("Blood of " + name);
            thing.AddComponent<MeshFilter>().sharedMesh = shape;
            var shown = thing.AddComponent<MeshRenderer>();
            (shown.sharedMaterial, shown.shadowCastingMode) = (blood, ShadowCastingMode.Off);
            thing.SetActive(false);
            return thing.transform;
        }

        private void OnDestroy()
        {
            if (_pool == null) return;
            Destroy(_pool.gameObject);
            foreach (Transform one in _stains) if (one != null) Destroy(one.gameObject);
            Destroy(_under); Destroy(_stain);
        }
    }
}
