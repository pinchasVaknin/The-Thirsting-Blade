using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The body as capsules that follow the bones, so a cut to the leg is a cut to the leg.</summary>
    public sealed class HurtBody : MonoBehaviour, ITouchable
    {
        private struct Part
        {
            public Transform From, To;
            public float Radius;
            public BodyZone Zone;
        }

        [SerializeField] private Animator animator;
        private Part[] _parts;

        private void Awake()
        {
            _parts = new[]
            {
                Make(HumanBodyBones.Head, HumanBodyBones.Head, .13f, BodyZone.Head),
                Make(HumanBodyBones.Hips, HumanBodyBones.Neck, .17f, BodyZone.Torso),
                Make(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, .06f, BodyZone.Arms),
                Make(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, .06f, BodyZone.Arms),
                Make(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftFoot, .09f, BodyZone.Legs),
                Make(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot, .09f, BodyZone.Legs)
            };
        }

        /// <summary>True when the blade segment touches the body. Reports the part it cuts deepest into.</summary>
        public bool Touches(Vector3 bladeBase, Vector3 bladeTip, out BodyZone zone, out Vector3 point)
        {
            zone = BodyZone.Torso;
            point = default;
            float deepest = 0f;
            foreach (Part part in _parts)
            {
                Vector3 up = part.Zone == BodyZone.Head ? Vector3.up * .08f : Vector3.zero;
                float depth = part.Radius - BladeGeometry.SegmentDistance(bladeBase, bladeTip, part.From.position + up, part.To.position + up, out Vector3 at);
                if (depth <= deepest) continue;
                deepest = depth;
                zone = part.Zone;
                point = at;
            }
            return deepest > 0f;
        }

        /// <summary>The bone an arrow sticks in that came in here.</summary>
        public Transform Nearest(Vector3 point)
        {
            Transform best = transform;
            float nearest = float.MaxValue;
            foreach (Part part in _parts)
            {
                float d = BladeGeometry.SegmentDistance(point, point, part.From.position, part.To.position, out _);
                if (d < nearest) (nearest, best) = (d, part.From);
            }
            return best;
        }

        private Part Make(HumanBodyBones from, HumanBodyBones to, float radius, BodyZone zone) => new Part
        {
            From = animator.GetBoneTransform(from), To = animator.GetBoneTransform(to), Radius = radius, Zone = zone
        };
    }
}
