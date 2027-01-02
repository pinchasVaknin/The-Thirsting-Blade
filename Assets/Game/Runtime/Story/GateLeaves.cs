using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>The two leaves of the toll gate and the bar across them. Shut, nothing gets through, and nobody finds a way through them.</summary>
    public sealed class GateLeaves
    {
        /// <summary>Metres from the middle to a hinge; how high the bar lies, and how far before the leaves; degrees they open.</summary>
        public const float Hinge = 1.74f, High = 1.39f, Before = .12f, Wide = 97f;
        private const float Long = 1.73f, Tall = 2.18f;

        private readonly Transform _left, _right;
        private readonly Quaternion _way;
        private readonly Vector3 _middle;
        private readonly NavMeshObstacle _hole;
        private readonly AudioClip _opens, _knocks;
        private float _open, _pace, _wanted;

        public Transform Bar { get; }
        /// <summary>0 shut, 1 wide open.</summary>
        public float Open => _open;
        public bool Barred { get; private set; } = true;
        public Vector3 BarLies => _middle - _way * Vector3.forward * Before + Vector3.up * High;

        /// <param name="way">Along the road, away from who comes from the Vale: the leaves open that way.</param>
        public GateLeaves(GameObject leaf, GameObject bar, Vector3 middle, Quaternion way, Transform into, AudioClip opens, AudioClip knocks)
        {
            (_middle, _way, _opens, _knocks) = (middle, way, opens, knocks);
            Transform Hang(int side)
            {
                var hinge = new GameObject("Leaf").transform;
                hinge.SetParent(into);
                hinge.SetPositionAndRotation(middle + way * new Vector3(side * Hinge, 0f, 0f), way);
                Transform wood = Object.Instantiate(leaf, hinge).transform;
                wood.localRotation = Quaternion.Euler(0f, 180f, 0f); // the bars look to the guards
                wood.localScale = new Vector3(side < 0 ? 1f : -1f, 1f, 1f);
                var solid = hinge.gameObject.AddComponent<BoxCollider>();
                (solid.center, solid.size) = (new Vector3(-side * Long * .5f, Tall * .5f, 0f), new Vector3(Long, Tall, .10f));
                var beside = hinge.gameObject.AddComponent<NavMeshObstacle>(); // open, one goes round it
                (beside.shape, beside.center, beside.size, beside.carving) = (NavMeshObstacleShape.Box, solid.center, solid.size, true);
                return hinge;
            }
            (_left, _right) = (Hang(-1), Hang(1));
            Bar = Object.Instantiate(bar, into).transform;
            var closes = new GameObject("Shut");
            closes.transform.SetParent(into);
            closes.transform.SetPositionAndRotation(middle, way);
            _hole = closes.AddComponent<NavMeshObstacle>();
            (_hole.shape, _hole.center, _hole.size, _hole.carving) = (NavMeshObstacleShape.Box, new Vector3(0f, 1f, 0f), new Vector3(3.5f, 2f, .5f), true);
            Shut();
        }

        public void Shut()
        {
            Barred = true;
            Bar.SetPositionAndRotation(BarLies, _way);
            Set(0f);
            (_wanted, _pace) = (0f, 0f);
        }

        /// <summary>It was opened on another day: the bar leans beside it.</summary>
        public void StandsOpen(Vector3 leans, Quaternion turned)
        {
            Barred = false;
            Bar.SetPositionAndRotation(leans, turned);
            Set(1f);
            _wanted = 1f;
        }

        public void Unbar() => Barred = false;
        public void Knock() => AudioSource.PlayClipAtPoint(_knocks, Bar.position, .6f);

        /// <summary>Somebody pushes them.</summary>
        public void Push()
        {
            if (_wanted > 0f || Barred) return;
            _wanted = 1f;
            AudioSource.PlayClipAtPoint(_opens, _middle + Vector3.up, .8f);
        }

        /// <summary>Somebody shuts them again; the bar is laid across once they meet.</summary>
        public void Pull()
        {
            if (_wanted <= 0f) return;
            _wanted = 0f;
            AudioSource.PlayClipAtPoint(_opens, _middle + Vector3.up, .8f);
        }

        private void Set(float open)
        {
            _open = open;
            _left.rotation = _way * Quaternion.Euler(0f, -Wide * open, 0f);
            _right.rotation = _way * Quaternion.Euler(0f, Wide * open, 0f);
            _hole.enabled = open < .9f;
        }

        public void Tick(float dt)
        {
            if (_open > _wanted)
            {
                _pace = Mathf.MoveTowards(_pace, _open < .25f ? .25f : .75f, dt * 1.1f);
                Set(Mathf.Max(_wanted, _open - _pace * dt));
                if (_open > 0f) return;
                Shut();
                Knock();
                return;
            }
            if (_open >= _wanted) return;
            _pace = Mathf.MoveTowards(_pace, _open > .72f ? .18f : .75f, dt * 1.1f); // heavy: slow to begin and to end
            Set(Mathf.Min(_wanted, _open + _pace * dt));
        }
    }
}
