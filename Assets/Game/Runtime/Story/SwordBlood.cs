using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// The blood that leaves the blade, and the blood that comes to it: drops that gather at the point, fall and lie on the ground, rise again when the sword wants them,
    /// and threads that go through the air from a dead man to the steel.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class SwordBlood : MonoBehaviour
    {
        private const int Drops = 14, Threads = 6, Rings = 44, Sides = 8;
        private const float DropSize = .0036f;

        private enum Is { Nowhere, Falling, Lying }

        private struct Drop
        {
            public Transform Body, Stain;
            public Is State;
            public Vector3 Speed, Home;
            public float Lies, Size;
        }

        private readonly Drop[] _drops = new Drop[Drops];
        private readonly Vector3[] _points = new Vector3[Threads * Rings * Sides], _normals = new Vector3[Threads * Rings * Sides];
        private SwordAnimator _wearer;
        private Transform _hanging, _pool;
        private Mesh _threads, _lies;
        private Material _soaked, _thin;
        private bool _fitted;
        private MeshRenderer _threadsShown;
        private AudioSource _voice;
        private AudioClip _drip;
        private float _gathered, _rises;
        private int _next;

        /// <summary>Where the threads go into the blade, metres from the point; 0 at the point itself.</summary>
        public float Mouth { get; set; }
        /// <summary>How thick the threads are.</summary>
        public float Thick { get => _thick; set { _thick = value; _thin.SetColor("_EmissionColor", _shines * (.7f + .3f * value)); } }
        private float _thick = 1f;
        private Color _shines;
        /// <summary>How wide and high they swing on their way, metres more than the shortest way.</summary>
        public float Arch { get; set; }
        /// <summary>Drops in a second; 0 is a dry blade.</summary>
        public float Rate { get; set; }
        /// <summary>The next drop gathers but does not let go.</summary>
        public bool Holds { get; set; }
        /// <summary>1 as in the world; less lets the eye follow a drop.</summary>
        public float Haste { get; set; } = 1f;
        /// <summary>0 the drops lie where they fell, 1 all of them are back at the point.</summary>
        public float Rises { get => _rises; set => _rises = Mathf.Clamp01(value); }
        /// <summary>How large the drop at the point is, 0..1.</summary>
        public float Hanging => _gathered;
        /// <summary>How far the drop at the point has been drawn up into the steel, 0..1.</summary>
        public float DrawnUp { get; set; }

        public static SwordBlood On(SwordAnimator wearer, Material wet, AudioClip drip, AudioSource voice)
        {
            var blood = new GameObject("Blood of the sword").AddComponent<SwordBlood>();
            (blood._wearer, blood._drip, blood._voice) = (wearer, drip, voice);
            Mesh tear = Tear(), stain = Stain();
            for (int i = 0; i < Drops; i++)
            {
                blood._drops[i].Body = blood.Thing("Drop", tear, wet);
                blood._drops[i].Stain = blood.Thing("Stain", stain, wet);
            }
            blood._hanging = blood.Thing("Hanging", tear, wet);
            // What soaks into the ground is darker and duller, and threads that thin would only glitter.
            blood._soaked = Soaked(wet);
            blood._thin = Look(wet, new Color(.30f, .004f, .004f), .45f, 1f);
            blood._shines = blood._thin.GetColor("_EmissionColor");
            for (int i = 0; i < Drops; i++) blood._drops[i].Stain.GetComponent<MeshRenderer>().sharedMaterial = blood._soaked;
            blood._lies = Stain();
            blood._pool = blood.Thing("Pool", blood._lies, blood._soaked);
            blood._threads = new Mesh { name = "Threads of blood", vertices = blood._points, triangles = Tubes(), bounds = new Bounds(Vector3.zero, Vector3.one * 5000f) };
            blood._threads.MarkDynamic();
            Transform threads = blood.Thing("Threads", blood._threads, blood._thin);
            blood._threadsShown = threads.GetComponent<MeshRenderer>();
            threads.gameObject.SetActive(true);
            blood._threadsShown.enabled = false;
            return blood;
        }

        /// <summary>What soaks into the ground: darker and duller than on steel.</summary>
        internal static Material Soaked(Material wet) => Look(wet, new Color(.20f, .004f, .003f), .52f, .25f);

        private static Material Look(Material wet, Color color, float smooth, float glow)
        {
            var look = new Material(wet);
            look.SetColor("_BaseColor", color);
            look.SetFloat("_Smoothness", smooth);
            look.SetColor("_EmissionColor", wet.GetColor("_EmissionColor") * glow);
            return look;
        }

        private Transform Thing(string name, Mesh shape, Material look)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(transform, false);
            thing.AddComponent<MeshFilter>().sharedMesh = shape;
            var shown = thing.AddComponent<MeshRenderer>();
            shown.sharedMaterial = look;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            thing.SetActive(false);
            return thing.transform;
        }

        /// <summary>Everything that was spilled is gone.</summary>
        public void Clean()
        {
            for (int i = 0; i < Drops; i++) Hide(ref _drops[i]);
            _pool.gameObject.SetActive(false);
            _fitted = false;
            _threadsShown.enabled = false;
            _hanging.gameObject.SetActive(false);
            (Rate, _gathered, _rises, DrawnUp, Holds, Haste) = (0f, 0f, 0f, 0f, false, 1f);
        }

        private static void Hide(ref Drop drop)
        {
            drop.State = Is.Nowhere;
            drop.Body.gameObject.SetActive(false);
            drop.Stain.gameObject.SetActive(false);
        }

        /// <summary>A pool under somebody who lies there.</summary>
        /// <param name="size">Its radius, metres; 0 hides it.</param>
        public void Pool(Vector3 under, float size)
        {
            _pool.gameObject.SetActive(size > .01f);
            if (size <= .01f || !Ground(under + Vector3.up, out RaycastHit hit)) return;
            _pool.SetPositionAndRotation(hit.point, Quaternion.identity);
            _pool.localScale = new Vector3(size, 1f, size * .8f);
            if (_fitted) return;
            _fitted = true;
            Fit(_lies, hit.point, PoolSize);
        }

        private const float PoolSize = .42f;

        /// <summary>The ground is not flat: every point of the pool lies on it.</summary>
        internal static void Fit(Mesh pool, Vector3 middle, float size)
        {
            Vector3[] points = pool.vertices;
            for (int i = 0; i < points.Length; i++)
                if (Ground(middle + new Vector3(points[i].x * size, 1f, points[i].z * size * .8f), out RaycastHit hit)) points[i].y = hit.point.y - middle.y + (i <= points.Length / 2 ? .009f : -.002f);
            pool.vertices = points;
            pool.RecalculateNormals();
        }

        internal static bool Ground(Vector3 from, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore);

        /// <summary>The very point of the steel: the blade is curved, so it is not where its line ends (katana() in build_models.py).</summary>
        public Vector3 Point => _wearer.Sword.TransformPoint(new Vector3(0f, .0215f, .717f));

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            float dt = Time.deltaTime * Haste;
            Vector3 tip = Point;
            Gather(tip, dt);
            for (int i = 0; i < Drops; i++) Move(ref _drops[i], i, tip, dt);
        }

        private void Gather(Vector3 tip, float dt)
        {
            if (Rate > 0f) _gathered = Mathf.Min(1f, _gathered + Rate * Time.deltaTime);
            float size = Mathf.SmoothStep(0f, 1f, _gathered) * (1f - DrawnUp);
            bool shows = Rate > 0f && size > .05f;
            if (_hanging.gameObject.activeSelf != shows) _hanging.gameObject.SetActive(shows);
            if (!shows) return;
            float trembles = Holds && _gathered >= 1f ? .0004f * Mathf.Sin(Time.time * 47f) : 0f;
            float stretch = Mathf.Lerp(.7f, 1.25f, _gathered);
            _hanging.position = tip + new Vector3(trembles, (DropSize * size * stretch) * (-1.2f + 2.2f * DrawnUp), 0f);
            _hanging.localScale = new Vector3(size, size * stretch, size) * DropSize;
            if (_gathered < 1f || Holds) return;
            _gathered = 0f;
            _hanging.gameObject.SetActive(false);
            ref Drop drop = ref _drops[_next = (_next + 1) % Drops];
            Hide(ref drop);
            (drop.State, drop.Speed, drop.Size, drop.Lies) = (Is.Falling, Vector3.zero, Random.Range(.8f, 1.15f), 0f);
            drop.Body.position = _hanging.position;
            drop.Body.localScale = Vector3.one * (DropSize * drop.Size);
            drop.Body.gameObject.SetActive(true);
        }

        private void Move(ref Drop drop, int index, Vector3 tip, float dt)
        {
            if (drop.State == Is.Nowhere) return;
            if (drop.State == Is.Falling)
            {
                Vector3 from = drop.Body.position;
                drop.Speed += Vector3.down * (9.81f * dt);
                Vector3 to = from + drop.Speed * dt;
                if (!Ground(from + Vector3.up * .3f, out RaycastHit hit)) { Hide(ref drop); return; }
                if (to.y > hit.point.y) { drop.Body.position = to; return; }
                drop.State = Is.Lying;
                drop.Home = hit.point + hit.normal * .006f;
                drop.Body.gameObject.SetActive(false);
                drop.Stain.SetPositionAndRotation(drop.Home, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, index * 77f, 0f));
                drop.Stain.gameObject.SetActive(true);
                _voice.PlayOneShot(_drip, .5f * Saved.Sound);
                return;
            }
            drop.Lies += dt;
            // One after the other they come together again, let go of the ground and go up the way they came down.
            float t = _rises <= 0f ? 0f : Mathf.Clamp01(_rises * 1.9f - .9f * (index * 5 % Drops) / Drops), gathers = Mathf.Clamp01(t / .25f), up = Mathf.Clamp01((t - .2f) / .8f);
            float wide = Mathf.SmoothStep(0f, 1f, drop.Lies / .10f) * (1f - gathers) * .026f * drop.Size;
            drop.Stain.localScale = new Vector3(wide, 1f, wide);
            if (t <= 0f) return;
            if (up >= 1f) { Hide(ref drop); return; }
            if (!drop.Body.gameObject.activeSelf) drop.Body.gameObject.SetActive(true);
            drop.Body.position = Vector3.Lerp(drop.Home, tip, up * up) + Vector3.up * (.012f * gathers) + new Vector3(Mathf.Sin(up * 9f + index), 0f, Mathf.Cos(up * 8f + index)) * (.012f * up * (1f - up) * 4f);
            drop.Body.localScale = new Vector3(gathers, gathers * (1f + up), gathers) * (DropSize * drop.Size);
        }

        /// <summary>The threads between a dead man and the point of the sword.</summary>
        /// <param name="head">How far they have come, 0..1.</param>
        /// <param name="tail">How far their ends have come after them; at 1 nothing is left.</param>
        public void Weave(Vector3 source, float head, float tail)
        {
            _threadsShown.enabled = head > 0f && tail < 1f;
            if (!_threadsShown.enabled) return;
            Vector3 tip = Point - _wearer.Sword.forward * Mouth, way = tip - source, flat = Vector3.ProjectOnPlane(way, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, flat);
            float now = Time.time;
            for (int n = 0; n < Threads; n++)
            {
                float own = n * 2.39f, spread = (n - (Threads - 1) * .5f) / Threads;
                Vector3 from = source + side * (spread * (.55f + Arch)) + flat * (.12f * Mathf.Sin(own)), swings = (side * (n % 2 == 0 ? .8f : -.8f) + Vector3.up * (.9f + .5f * Mathf.Sin(own * 3.1f)) - flat * .5f) * Arch;
                Vector3 low = from + Vector3.up * (.10f + .30f * Mathf.Abs(Mathf.Sin(own * 1.7f))) + flat * .15f + side * (spread * .35f) + swings, high = tip - flat * .22f + Vector3.down * (.16f + .10f * Mathf.Sin(own * 2.3f)) + side * (spread * .5f) + swings;
                // Each has its own haste.
                float reach = Mathf.Clamp01(head * 1.35f - .35f * (n * 3 % Threads) / Threads), left = Mathf.Clamp01(tail * 1.35f - .35f * (n * 5 % Threads) / Threads);
                reach *= reach * (3f - 2f * reach);
                Vector3 was = default, across = side;
                for (int r = 0; r < Rings; r++)
                {
                    float s = Mathf.Lerp(left, Mathf.Max(left, reach), r / (Rings - 1f)), o = 1f - s;
                    Vector3 at = o * o * o * from + 3f * o * o * s * low + 3f * o * s * s * high + s * s * s * tip;
                    float free = 4f * s * o;
                    at += side * (.035f * free * Mathf.Sin(s * 11f - now * 2.6f + own)) + Vector3.up * (.028f * free * Mathf.Sin(s * 14f - now * 3.3f + own * 2f));
                    Vector3 along = r == 0 ? way.normalized : (at - was).sqrMagnitude > 1e-10f ? (at - was).normalized : way.normalized;
                    was = at;
                    across = Vector3.ProjectOnPlane(across, along).normalized;
                    Vector3 third = Vector3.Cross(along, across);
                    // Lumps travel along them to the sword, and both ends are drawn out thin.
                    float ends = Mathf.Min(1f, 8f * Mathf.Min(r, Rings - 1 - r) / (Rings - 1f));
                    float thick = reach <= left ? 0f : (.0022f + .0046f * Mathf.Pow(.5f + .5f * Mathf.Sin(s * 26f - now * 7f + own * 3f), 3f)) * Thick * Mathf.Sqrt(ends) * (n % 2 == 0 ? 1.25f : .8f);
                    for (int k = 0; k < Sides; k++)
                    {
                        float a = k * Mathf.PI * 2f / Sides;
                        Vector3 outwards = across * Mathf.Cos(a) + third * Mathf.Sin(a);
                        int i = (n * Rings + r) * Sides + k;
                        _points[i] = at + outwards * thick;
                        _normals[i] = outwards;
                    }
                }
            }
            _threads.SetVertices(_points);
            _threads.SetNormals(_normals);
        }

        private static int[] Tubes()
        {
            var faces = new int[Threads * (Rings - 1) * Sides * 6];
            int f = 0;
            for (int n = 0; n < Threads; n++)
            for (int r = 0; r < Rings - 1; r++)
            for (int k = 0; k < Sides; k++)
            {
                int a = (n * Rings + r) * Sides + k, b = (n * Rings + r) * Sides + (k + 1) % Sides;
                (faces[f++], faces[f++], faces[f++], faces[f++], faces[f++], faces[f++]) = (a, b, a + Sides, b, b + Sides, a + Sides);
            }
            return faces;
        }

        /// <summary>Round below, drawn out above; radius 1.</summary>
        private static Mesh Tear()
        {
            const int rings = 12, sides = 12;
            var points = new Vector3[(rings + 1) * sides];
            var faces = new int[rings * sides * 6];
            int f = 0;
            for (int r = 0; r <= rings; r++)
            {
                float a = Mathf.PI * r / rings, wide = Mathf.Sin(a) * Mathf.Lerp(1f, .45f, Mathf.Clamp01(-Mathf.Cos(a))), high = -Mathf.Cos(a) * (r > rings / 2 ? 1.9f : 1f);
                for (int k = 0; k < sides; k++)
                {
                    float b = Mathf.PI * 2f * k / sides;
                    points[r * sides + k] = new Vector3(Mathf.Cos(b) * wide, high, Mathf.Sin(b) * wide);
                    if (r == rings) continue;
                    int p = r * sides + k, q = r * sides + (k + 1) % sides;
                    (faces[f++], faces[f++], faces[f++], faces[f++], faces[f++], faces[f++]) = (p, p + sides, q, q, p + sides, q + sides);
                }
            }
            var mesh = new Mesh { name = "Drop", vertices = points, triangles = faces };
            mesh.RecalculateNormals();
            return mesh;
        }

        /// <summary>A flat stain with an uneven rim, a little higher in the middle; radius 1.</summary>
        internal static Mesh Stain()
        {
            const int sides = 28;
            var points = new Vector3[1 + sides * 2];
            var normals = new Vector3[points.Length];
            var faces = new int[sides * 9];
            points[0] = new Vector3(0f, .004f, 0f);
            normals[0] = Vector3.up;
            int f = 0;
            for (int k = 0; k < sides; k++)
            {
                float a = Mathf.PI * 2f * k / sides, wide = .82f + .13f * Mathf.Sin(a * 3f + .7f) + .09f * Mathf.Sin(a * 7f) + (k % 9 == 4 ? .22f : 0f);
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                points[1 + k] = way * (wide * .8f) + Vector3.up * .003f;
                points[1 + sides + k] = way * wide - Vector3.up * .004f;
                normals[1 + k] = (Vector3.up + way * .06f).normalized;
                normals[1 + sides + k] = (Vector3.up + way * .2f).normalized;
                int next = (k + 1) % sides;
                (faces[f++], faces[f++], faces[f++]) = (0, 1 + next, 1 + k);
                (faces[f++], faces[f++], faces[f++], faces[f++], faces[f++], faces[f++]) = (1 + k, 1 + next, 1 + sides + k, 1 + next, 1 + sides + next, 1 + sides + k);
            }
            return new Mesh { name = "Stain", vertices = points, normals = normals, triangles = faces };
        }

        private void OnDestroy()
        {
            Destroy(_threads);
            Destroy(_lies);
            Destroy(_soaked);
            Destroy(_thin);
        }
    }
}
