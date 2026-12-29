using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// An arrow that meets the edge of a sword and is split by it, from the point to the notch: each half bends away to its side of the steel as far as it is past it, while the rest still comes.
    /// Where the two pass is given; then they fall to the ground, and stay there; the left one sticks in what is behind him, if there is something.
    /// </summary>
    [DefaultExecutionOrder(131)] // after the sword has its place
    public sealed class SplitArrow : MonoBehaviour
    {
        private const float Half = Arrow.Half, Opens = 1.25f;

        private sealed class Part
        {
            public Transform Body;
            public Mesh Mesh;
            public Vector3[] Rest, Now;
            public Vector3 To, Speed, Spin;
            public bool Falls, Lies, Flies;
        }

        private readonly Part[] _parts = new Part[2];
        private SwordAnimator _sword;
        private Transform _head;
        private Vector3 _from, _meets, _way;
        private float _past, _deep, _shift, _chips;
        private bool _met, _cut, _flies;

        /// <summary>Seconds since the string was let go.</summary>
        public float Flown { get; private set; }
        public bool Met => _met;
        /// <summary>Where it meets the steel, and which way it flies.</summary>
        public Vector3 Meets => _meets;
        public Vector3 Way => _way;
        /// <summary>How near one half is to a point, metres: 0 the right one, 1 the left one; for the tools.</summary>
        public float Off(int half, Vector3 point)
        {
            Vector3 at = _parts[half].Body.InverseTransformPoint(point);
            float nearest = float.MaxValue;
            foreach (Vector3 one in _parts[half].Now) nearest = Mathf.Min(nearest, (one - at).magnitude);
            return nearest;
        }

        /// <summary>The left cheek of somebody, where it is cut.</summary>
        public static Vector3 Cheek(Transform head, Transform body) => head.position + body.rotation * new Vector3(-.071f, -.004f, .075f) * head.lossyScale.y;

        public event System.Action Splits, Grazes;
        /// <summary>The left half has struck something, there.</summary>
        public event System.Action<Vector3> Sticks;
        /// <summary>Where the left half shall go when it is past him.</summary>
        public Vector3? Ends { get; set; }
        /// <summary>The middle of the arrow, or of its left half.</summary>
        public Vector3 Place_ => _parts[1].Body.position;

        public static SplitArrow Make(GameObject half, Transform into)
        {
            var arrow = new GameObject("Split arrow").AddComponent<SplitArrow>();
            arrow.transform.SetParent(into, false);
            for (int i = 0; i < 2; i++)
            {
                var part = new Part { Body = Instantiate(half, arrow.transform).transform };
                var shape = part.Body.GetComponentInChildren<MeshFilter>();
                Matrix4x4 inside = part.Body.worldToLocalMatrix * shape.transform.localToWorldMatrix;
                part.Mesh = Instantiate(shape.sharedMesh); // its own, to be bent
                part.Mesh.MarkDynamic();
                part.Rest = part.Mesh.vertices;
                Vector3[] normals = part.Mesh.normals;
                // The half looks to one side; the other one is the same turned about the shaft.
                Quaternion turned = Quaternion.Euler(0f, 0f, 180f * i);
                for (int k = 0; k < part.Rest.Length; k++) (part.Rest[k], normals[k]) = (turned * inside.MultiplyPoint3x4(part.Rest[k]), (turned * inside.MultiplyVector(normals[k])).normalized);
                part.Now = (Vector3[])part.Rest.Clone();
                part.Mesh.vertices = part.Now;
                part.Mesh.normals = normals;
                part.Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 3f);
                shape.transform.SetParent(part.Body, false);
                shape.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                shape.transform.localScale = Vector3.one;
                shape.sharedMesh = part.Mesh;
                arrow._parts[i] = part;
            }
            arrow.gameObject.SetActive(false);
            return arrow;
        }

        private void OnDestroy() { foreach (Part one in _parts) if (one != null) Destroy(one.Mesh); }

        /// <summary>It is let go at whoever holds this sword and raises it in time.</summary>
        public void Fly(Vector3 from, SwordAnimator sword)
        {
            (_from, _sword, _flies, _met, _cut, Flown) = (from, sword, true, false, false, 0f);
            _head = sword.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            foreach (Part one in _parts) { (one.Falls, one.Lies, one.Flies) = (false, false, false); one.Rest.CopyTo(one.Now, 0); one.Mesh.vertices = one.Now; }
            gameObject.SetActive(true);
            Place();
        }

        /// <summary>Nobody watched: both halves lie behind him.</summary>
        public void LieAt(Vector3 left, Vector3 right, float yaw)
        {
            gameObject.SetActive(true);
            _flies = false;
            for (int i = 0; i < 2; i++)
            {
                Part one = _parts[i];
                (one.Falls, one.Lies) = (true, true);
                one.Rest.CopyTo(one.Now, 0);
                one.Mesh.vertices = one.Now;
                one.Body.SetPositionAndRotation(i == 0 ? right : left, Quaternion.Euler(0f, yaw + 35f * i, 90f));
            }
        }

        /// <summary>The place of the edge at the height of his cheeks.</summary>
        private Vector3 Edge()
        {
            Vector3 low = _sword.BladeBase, along = _sword.Sword.forward;
            float s = along.y > .3f ? (_head.position.y - low.y) / along.y : .34f;
            return low + along * Mathf.Clamp(s, .12f, .66f);
        }

        private void Place()
        {
            if (!_met) _meets = Edge();
            Vector3 to = _meets - _from;
            if (!_met) _way = to.normalized;
            // Its own up is the steel, so that its two halves are what lies to both sides of the edge.
            Quaternion turn = Quaternion.LookRotation(_way, Vector3.ProjectOnPlane(_sword.Sword.forward, _way));
            if (_met) turn = _turn; else _turn = turn;
            // The feathers turn it, and it still swings a little from the string; both are gone when it comes to the steel.
            float early = _met ? 0f : Mathf.Clamp01(1f - Flown / Snare.Flies);
            turn *= Quaternion.Euler(1.6f * early * Mathf.Sin(Flown * 70f), 2.2f * early * Mathf.Sin(Flown * 62f), 620f * early);
            _past = (Flown - Snare.Flies) * Mathf.Max(Snare.Speed, 1f);
            // Before it is near it covers the way in the time it has.
            float left = Flown < Snare.Flies ? to.magnitude * (1f - Flown / Snare.Flies) : -_past;
            Vector3 point = _meets - _way * left;
            foreach (Part one in _parts) if (!one.Falls) one.Body.SetPositionAndRotation(point - _way * Half, turn);
        }
        private Quaternion _turn;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _sword == null) return;
            Flown += dt;
            if (_flies)
            {
                Place();
                if (Flown >= Snare.Flies && !_met) Meet();
                if (_met) Bend();
            }
            foreach (Part one in _parts) if (one.Falls && !one.Lies) { if (one.Flies) Flies(one, dt); else Fall(one, dt); }
        }

        private void Meet()
        {
            (_met, _struck, _chips) = (true, 0f, 0f);
            Transform body = _sword.transform;
            // The left half along the left cheek; the right one between the steel and the shoulder of the arm that holds it.
            Vector3 cheek = Cheek(_head, body), room = _head.position + body.rotation * new Vector3(.135f, -.045f, .075f) * _head.lossyScale.y;
            _deep = Mathf.Max(.1f, Vector3.Dot(cheek - _meets, _way));
            Quaternion inverse = Quaternion.Inverse(_turn);
            for (int i = 0; i < 2; i++)
            {
                Vector3 to = inverse * ((i == 0 ? room : cheek) - _meets - _way * _deep);
                _parts[i].To = new Vector3(to.x, to.y, 0f);
            }
            Splits?.Invoke();
        }

        /// <summary>So far aside is what is so far past the steel.</summary>
        private float Aside(float past) => past <= _shift ? 0f : Mathf.Pow((past - _shift) / (_deep - _shift), Opens);

        private void Bend()
        {
            _shift = Mathf.Min(0f, Vector3.Dot(Edge() - _meets, _way)); // the sword goes on, against it
            if (_past < 2f * Half && (_chips += Time.deltaTime * 420f) > 1f) { ContactEffects.Splinters(_meets + _way * _shift, _way, 1); _chips = 0f; }
            if (_past > _deep && !_cut)
            {
                _cut = true;
                Grazes?.Invoke();
            }
            foreach (Part one in _parts)
            {
                for (int k = 0; k < one.Rest.Length; k++) one.Now[k] = one.Rest[k] + one.To * Aside(_past - Half + one.Rest[k].z);
                one.Mesh.vertices = one.Now;
            }
            if (_past < 2f * Half + .25f) return;
            _flies = false;
            foreach (Part one in _parts)
            {
                // Free of the steel they are straight again, and turn over.
                float middle = _past - Half;
                Vector3 off = one.To * Aside(middle), along = (Vector3.forward + one.To * ((Aside(middle + .1f) - Aside(middle - .1f)) / .2f)).normalized;
                one.Body.SetPositionAndRotation(one.Body.position + _turn * off, _turn * Quaternion.FromToRotation(Vector3.forward, along));
                one.Rest.CopyTo(one.Now, 0);
                one.Mesh.vertices = one.Now;
                one.Speed = _turn * along * (Snare.Speed * .45f) + Vector3.up * 1.1f;
                one.Spin = new Vector3(420f, one == _parts[0] ? 260f : -330f, 0f);
                one.Falls = true;
                if (one == _parts[1] && Ends.HasValue) Goes(one, Ends.Value);
            }
        }

        /// <summary>It keeps its way like an arrow and sticks in what it meets.</summary>
        private void Goes(Part one, Vector3 to)
        {
            Vector3 way = (to - one.Body.position).normalized;
            if (!Physics.Raycast(one.Body.position, way, out _target, 9f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return;
            (one.Flies, one.Speed) = (true, way * (Snare.Speed * .8f));
        }
        private RaycastHit _target;
        private float _struck;

        private void Flies(Part one, float dt)
        {
            const float deep = .07f;
            Quaternion way = Quaternion.LookRotation(one.Speed, one.Body.up);
            Vector3 left = _target.point - (one.Body.position + one.Body.forward * (Half - deep));
            if (Vector3.Dot(left, one.Speed) > one.Speed.magnitude * dt * one.Speed.magnitude)
            {
                one.Body.SetPositionAndRotation(one.Body.position + one.Speed * dt, Quaternion.RotateTowards(one.Body.rotation, way, 900f * dt));
                return;
            }
            if (_struck <= 0f) Sticks?.Invoke(_target.point);
            _struck += dt;
            // It trembles until it is still.
            float shakes = 5f * Mathf.Exp(-_struck * 5f) * Mathf.Sin(_struck * 75f);
            Quaternion still = Quaternion.LookRotation(one.Speed, Vector3.up) * Quaternion.Euler(shakes, shakes * .5f, 40f);
            one.Body.SetPositionAndRotation(_target.point - still * Vector3.forward * (Half - deep), still);
            one.Lies = _struck > 1.4f;
        }

        private static void Fall(Part one, float dt)
        {
            one.Speed += Vector3.down * (9.8f * dt);
            one.Body.Rotate(one.Spin * dt, Space.Self);
            Vector3 next = one.Body.position + one.Speed * dt;
            if (one.Speed.y < 0f && Physics.Linecast(one.Body.position + Vector3.up * .3f, next, out RaycastHit ground, Layers.Scenery, QueryTriggerInteraction.Ignore))
            {
                one.Lies = true;
                Vector3 along = Vector3.ProjectOnPlane(one.Body.forward, ground.normal);
                one.Body.SetPositionAndRotation(ground.point + ground.normal * .01f, Quaternion.LookRotation(along.sqrMagnitude > .001f ? along : Vector3.forward, ground.normal) * Quaternion.Euler(0f, 0f, 90f));
                return;
            }
            one.Body.position = next;
        }
    }
}
