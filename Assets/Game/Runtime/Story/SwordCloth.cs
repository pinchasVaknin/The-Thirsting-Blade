using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// The black cloth wound round sword and scabbard. As long as it is on, it is a still thing that goes with the scabbard; when the sword is drawn it comes undone,
    /// falls, and stays on the ground where it fell.
    /// </summary>
    public sealed class SwordCloth : MonoBehaviour
    {
        private const int Around = 13, Along = 40;
        private const float From = -.285f, To = .765f, Turns = 1.18f, Breadth = .46f; // metres along the scabbard; breadth of the cloth once it is open
        private const float FallTime = 5f, Step = 1f / 90f, Body = .19f;
        private const int Rounds = 7;

        private readonly Vector3[] _at = new Vector3[Around * Along], _was = new Vector3[Around * Along], _normals = new Vector3[Around * Along];
        private readonly float[] _across = new float[Around * Along], _down = new float[Around * Along];
        private Mesh _mesh;
        private Transform _wearer;
        private float _falls = -1f, _left;
        private Vector3 _ground, _slope;

        public bool Falling => _falls >= 0f;

        public static SwordCloth On(SwordAnimator wearer, Material cloth)
        {
            var thing = new GameObject("Black cloth");
            thing.transform.SetParent(wearer.Scabbard, false);
            var made = thing.AddComponent<SwordCloth>();
            made._wearer = wearer.transform;
            made.Wind();
            thing.AddComponent<MeshFilter>().sharedMesh = made._mesh;
            var look = thing.AddComponent<MeshRenderer>();
            look.sharedMaterial = cloth;
            look.shadowCastingMode = ShadowCastingMode.TwoSided;
            return made;
        }

        /// <summary>How the bundle is shaped: handle, guard, scabbard, tied together at both ends.</summary>
        private static Vector2 Thickness(float z)
        {
            float guard = Mathf.Exp(-Mathf.Pow(z / .022f, 2f)), handle = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-.03f, .02f, z));
            Vector2 wood = Vector2.Lerp(new Vector2(.0145f, .0262f), new Vector2(.0155f, .0205f), handle) + new Vector2(.021f, .0145f) * guard;
            float end = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(From, From + .02f, z)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(To - .03f, To, z));
            return wood * Mathf.Lerp(.25f, 1f, end);
        }

        private void Wind()
        {
            var uv = new Vector2[_at.Length];
            var faces = new int[(Around - 1) * (Along - 1) * 6];
            for (int i = 0, f = 0; i < Along; i++)
            for (int k = 0; k < Around; k++)
            {
                float z = Mathf.Lerp(From, To, i / (Along - 1f)), t = k / (Around - 1f), angle = 2f * Mathf.PI * Turns * t + z * 3.2f;
                // It was wound in slanting turns, one edge over the other, and tied twice.
                float turn = Mathf.Repeat(z / .085f + angle / (2f * Mathf.PI), 1f), fold = .0022f * (1f - turn) + .0008f * Mathf.Sin(z * 190f + angle * 3f);
                float tied = Mathf.Exp(-Mathf.Pow((z + .055f) / .008f, 2f)) + Mathf.Exp(-Mathf.Pow((z - .30f) / .008f, 2f));
                Vector2 thick = Thickness(z) + Vector2.one * (.0012f + fold + .0018f * t - .0022f * tied);
                float s = Mathf.Clamp01(z / .74f), bow = 2f * s - 1f, middle = z < 0f ? 0f : -.012f * Mathf.Min(1f, z / .03f) - .018f * (1f - bow * bow) + .012f * s;
                int p = i * Around + k;
                _at[p] = new Vector3(Mathf.Sin(angle) * thick.x, middle + Mathf.Cos(angle) * thick.y, z);
                uv[p] = new Vector2(t * Breadth * 3f, z * 3f);
                if (i == Along - 1 || k == Around - 1) continue;
                (faces[f++], faces[f++], faces[f++], faces[f++], faces[f++], faces[f++]) = (p, p + Around, p + 1, p + 1, p + Around, p + Around + 1);
            }
            _mesh = new Mesh { name = "Black cloth" };
            _mesh.MarkDynamic();
            _mesh.vertices = _at;
            _mesh.uv = uv;
            _mesh.triangles = faces;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        /// <summary>It slips off.</summary>
        public void Fall()
        {
            if (Falling) return;
            _falls = 0f;
            transform.GetPositionAndRotation(out Vector3 place, out Quaternion turn);
            transform.SetParent(null);
            transform.SetPositionAndRotation(place, Quaternion.identity);
            transform.localScale = Vector3.one;
            for (int i = 0; i < _at.Length; i++) _at[i] = turn * _at[i];
            (_ground, _slope) = Physics.Raycast(place + Vector3.up * .3f, Vector3.down, out RaycastHit hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? (hit.point - place, hit.normal) : (Vector3.down, Vector3.up);
            Vector3 aside = -_wearer.right * .5f - _wearer.forward * .25f + Vector3.up * .3f, flat = Vector3.Cross(turn * Vector3.forward, Vector3.up).normalized;
            for (int i = 0; i < _at.Length; i++)
            {
                int row = i / Around, k = i % Around;
                // It comes undone: one edge flies to this side, the other to that, not everywhere at once.
                float edge = k / (Around - 1f) - .5f, wave = Mathf.Sin(row * .38f + edge * 4f);
                _was[i] = _at[i] - (aside + flat * (edge * (2.6f + .7f * wave)) + Vector3.up * (.45f * wave)) * Step;
                _across[i] = k + 1 < Around ? Vector3.Distance(_at[i], _at[i + 1]) : 0f;
                _down[i] = row + 1 < Along ? Vector3.Distance(_at[i], _at[i + Around]) : 0f;
            }
        }

        private void Update()
        {
            if (!Falling) return;
            _left = Mathf.Min(_left + Time.deltaTime, .05f);
            for (; _left >= Step; _left -= Step) Move();
            _mesh.vertices = _at;
            Normals();
            _mesh.normals = _normals;
            _mesh.RecalculateBounds();
            if ((_falls += Time.deltaTime) > FallTime) enabled = false; // it lies
        }

        private void Move()
        {
            float open = Mathf.SmoothStep(0f, 1f, _falls / .4f), wide = Breadth / (Around - 1), long_ = (To - From) / (Along - 1);
            float slow = 1f - 1.6f * Step; // so thin a thing is held by the air
            Vector3 body = _wearer.position - transform.position;
            for (int i = 0; i < _at.Length; i++)
            {
                Vector3 now = _at[i];
                _at[i] = now + (now - _was[i]) * slow + Vector3.down * (7.5f * Step * Step);
                _was[i] = now;
            }
            for (int round = 0; round < Rounds; round++)
            {
                for (int i = 0; i < _at.Length; i++)
                {
                    int row = i / Around, k = i % Around;
                    if (k + 1 < Around) Pull(i, i + 1, Mathf.Lerp(_across[i], wide, open), 1f);
                    if (row + 1 < Along) Pull(i, i + Around, Mathf.Lerp(_down[i], long_, open), 1f);
                    if (k + 2 < Around) Pull(i, i + 2, wide * 2f, .12f * open);
                    if (row + 2 < Along) Pull(i, i + Around * 2, long_ * 2f, .12f * open);
                }
            }
            for (int i = 0; i < _at.Length; i++)
            {
                // The legs of whoever stands there, and the ground, where it stays.
                Vector3 from = _at[i] - body;
                float beside = new Vector2(from.x, from.z).magnitude;
                if (beside < Body && beside > .001f && from.y > 0f && from.y < 1f) { float push = (Body - beside) / beside; _at[i].x += from.x * push; _at[i].z += from.z * push; }
                float high = Vector3.Dot(_at[i] - _ground, _slope) - .008f - .004f * ((i * 7) % 5);
                if (high >= 0f) continue;
                _at[i] -= _slope * high;
                _was[i] = Vector3.Lerp(_was[i], _at[i], .6f);
            }
        }

        private void Pull(int a, int b, float rest, float firm)
        {
            Vector3 way = _at[b] - _at[a];
            float far = way.magnitude;
            if (far < 1e-5f) return;
            way *= (far - rest) / far * .5f * firm;
            _at[a] += way;
            _at[b] -= way;
        }

        private void Normals()
        {
            for (int i = 0; i < _at.Length; i++)
            {
                int row = i / Around, k = i % Around;
                Vector3 across = _at[k + 1 < Around ? i + 1 : i] - _at[k > 0 ? i - 1 : i], down = _at[row + 1 < Along ? i + Around : i] - _at[row > 0 ? i - Around : i];
                Vector3 face = Vector3.Cross(down, across).normalized;
                _normals[i] = face.y < 0f ? -face : face; // both sides are seen, and the light comes from above
            }
        }

        private void OnDestroy() => Destroy(_mesh);
    }
}
