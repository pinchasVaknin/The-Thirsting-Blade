using UnityEngine;

namespace Game
{
    /// <summary>The trunk as an oval column, so that arms can tell when they would go through it.</summary>
    public readonly struct BodyShape
    {
        /// <summary>Half the width and depth of the trunk, metres, with the thickness of a forearm.</summary>
        private const float Wide = .165f, Deep = .135f;

        private readonly Transform _root, _belly, _neck;

        public BodyShape(Animator animator)
        {
            _root = animator.transform;
            _belly = animator.GetBoneTransform(HumanBodyBones.Spine);
            _neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        }

        /// <summary>Metres to the right, seen from the body.</summary>
        public float Aside(Vector3 way) => Vector3.Dot(way, _root.right);

        /// <summary>How deep a forearm would be inside the body: 0 beside it, 1 at the spine.</summary>
        public float Inside(Vector3 elbow, Vector3 wrist)
        {
            Vector3 low = _belly.position, spine = _neck.position - low;
            float deepest = 0f, length = spine.sqrMagnitude;
            for (int i = 0; i < 4; i++)
            {
                Vector3 at = Vector3.Lerp(elbow, wrist, i / 3f) - low;
                Vector3 off = _root.InverseTransformDirection(at - spine * Mathf.Clamp01(Vector3.Dot(at, spine) / length));
                deepest = Mathf.Max(deepest, 1f - Mathf.Sqrt(off.x * off.x / (Wide * Wide) + off.z * off.z / (Deep * Deep)));
            }
            return deepest;
        }
    }
}
