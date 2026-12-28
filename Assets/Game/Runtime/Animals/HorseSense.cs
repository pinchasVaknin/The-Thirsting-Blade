using UnityEngine;

namespace Game
{
    /// <summary>What a horse sees and feels of the world: how far the way before it is free, and what it already touches.</summary>
    internal sealed class HorseSense
    {
        private const int Everything = 1 << 0 | 1 << Layers.CharacterIndex;
        /// <summary>Its breast ahead of its middle; how wide it is; steps of the look ahead; how much the ground may rise and fall in a step.</summary>
        private const float Breast = .72f, Wide = .37f, Stride = 1.5f, Climbs = 1.05f, Falls = 1.25f, Low = .44f;

        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private readonly Collider[] _near = new Collider[12];
        private readonly Transform _self;
        private readonly CapsuleCollider _trunk;
        private readonly SphereCollider _head;

        /// <summary>Somebody it carries, who is in nobody's way.</summary>
        public Transform Rider;
        /// <summary>What stopped the last look, for tests; null if it was the ground or nothing.</summary>
        public Transform Seen { get; private set; }

        public HorseSense(Transform self, CapsuleCollider trunk, SphereCollider head) => (_self, _trunk, _head) = (self, trunk, head);

        /// <summary>Metres from the breast that are free if it goes on like this, at most <paramref name="far"/>.</summary>
        /// <param name="bends">Degrees it turns in a metre.</param>
        public float Free(Vector3 at, float yaw, float bends, float far)
        {
            Seen = null;
            Vector3 from = at + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Breast;
            if (!HorseGround.At(new Vector3(from.x, at.y, from.z), out Vector3 ground, out _)) return 0f;
            from = ground;
            for (float gone = 0f; gone < far; gone += Stride)
            {
                yaw += bends * Stride;
                Vector3 next = from + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Stride;
                bool stands = HorseGround.At(next, out ground, out _);
                float up = ground.y - from.y;
                if (stands) next = ground;
                float free = Mathf.Min(Clear(from + Vector3.up * .98f, next + Vector3.up * .98f, Wide, false), Clear(from + Vector3.up * Low, next + Vector3.up * Low, .13f, true));
                if (free < Stride) return gone + free;
                if (!stands || up > Climbs || up < -Falls) return gone;
                from = next;
            }
            return far;
        }

        private float Clear(Vector3 from, Vector3 to, float wide, bool low)
        {
            Vector3 way = to - from;
            float length = way.magnitude, best = length + .001f;
            int count = Physics.SphereCastNonAlloc(from, wide, way / length, _hits, length, Everything, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.distance <= 0f || hit.distance >= best || IsMine(hit.transform)) continue; // what it touches already pushes it away
                if (hit.normal.y > .62f && (low || hit.collider is TerrainCollider)) continue; // the ground itself
                best = hit.distance;
                Seen = hit.transform;
            }
            return best >= length ? Stride : best;
        }

        private bool IsMine(Transform thing) => thing.IsChildOf(_self) || Rider != null && thing.IsChildOf(Rider);

        /// <summary>The way out of what it stands in now, on the ground.</summary>
        public Vector3 Out()
        {
            Transform at = _trunk.transform;
            Vector3 middle = at.TransformPoint(_trunk.center), half = at.forward * (_trunk.height * .5f - _trunk.radius), off = Vector3.zero;
            int count = Physics.OverlapCapsuleNonAlloc(middle - half, middle + half, _trunk.radius, _near, Everything, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) off += Away(_trunk, _near[i]);
            count = Physics.OverlapSphereNonAlloc(at.TransformPoint(_head.center), _head.radius, _near, Layers.Scenery, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) off += Away(_head, _near[i]);
            off.y = 0f;
            return off;
        }

        private Vector3 Away(Collider mine, Collider other)
        {
            if (other is TerrainCollider || IsMine(other.transform)) return Vector3.zero;
            Transform a = mine.transform, b = other.transform;
            if (!Physics.ComputePenetration(mine, a.position, a.rotation, other, b.position, b.rotation, out Vector3 way, out float deep) || Mathf.Abs(way.y) > .8f) return Vector3.zero;
            way.y = 0f;
            return way.normalized * deep;
        }
    }
}
