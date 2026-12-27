using UnityEngine;

namespace Game
{
    /// <summary>
    /// Spreads the turning of an arm or a thigh along the limb. When a hand turns over, the skin at the elbow stays where it is
    /// and only the wrist end goes all the way round; without this the limb is wrung like a wet cloth at one joint.
    /// In the shoulder, another helper goes half the way with the arm, so that the flesh between trunk and arm stays round.
    /// The helper bones come from the model (skeleton.py). Turned after everything else has posed the body.
    /// </summary>
    public sealed class TwistBones
    {
        public const int Helpers = 3;

        private readonly struct Limb
        {
            public readonly Transform Bone;
            public readonly Transform[] Helper;
            public readonly Quaternion[] HelperRest;
            public readonly Quaternion ToRest, FromMiddle;
            public readonly Vector3 Along, Middle;

            public Limb(Transform bone, Transform end, Transform[] helper, Vector3 middle)
            {
                Bone = bone;
                Helper = helper;
                HelperRest = System.Array.ConvertAll(helper, h => h.localRotation);
                ToRest = Quaternion.Inverse(bone.localRotation);
                Along = bone.InverseTransformPoint(end.position).normalized;
                Middle = bone.InverseTransformDirection(middle).normalized;
                FromMiddle = Quaternion.Inverse(Quaternion.FromToRotation(Along, Middle));
            }
        }

        private readonly struct Shoulder
        {
            public readonly Transform Arm, Half;
            private readonly Quaternion _rest;
            private readonly Vector3 _along, _way;

            public Shoulder(Transform arm, Transform elbow, Transform half)
            {
                Arm = arm;
                Half = half;
                _rest = half.localRotation;
                _along = arm.InverseTransformPoint(elbow.position).normalized;
                _way = arm.localRotation * _along;
            }

            /// <summary>Only the swing of the arm: how it turns about its own length is not the shoulder's business.</summary>
            public void Apply() => Half.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(_way, Arm.localRotation * _along), .5f) * _rest;
        }

        private readonly Shoulder[] _shoulders = new Shoulder[2];
        private int _halves;
        private readonly Limb[] _limbs = new Limb[6];
        private int _count;

        /// <summary>Must be made while the body still stands in its T-pose.</summary>
        public TwistBones(Animator animator)
        {
            Transform root = animator.transform;
            // Twist is measured from the middle of what the joint can do, so it stays well defined over the whole range.
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                Add(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, new Vector3(side * .5f, -.6f, .6f));
                Transform arm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), half = arm.parent.Find(left ? "Half_LeftArm" : "Half_RightArm");
                if (half != null) _shoulders[_halves++] = new Shoulder(arm, animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), half);
                Add(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, Vector3.forward);
                Add(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg, left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, new Vector3(0f, -.75f, .65f));
            }

            void Add(HumanBodyBones bone, HumanBodyBones end, Vector3 middle)
            {
                Transform limb = animator.GetBoneTransform(bone);
                var helper = new Transform[Helpers];
                for (int i = 0; i < Helpers; i++)
                {
                    helper[i] = limb.Find($"Twist_{limb.name.Substring(limb.name.IndexOf(':') + 1)}_{i}");
                    if (helper[i] == null) return; // a model without helpers simply twists at the joint
                }
                _limbs[_count++] = new Limb(limb, animator.GetBoneTransform(end), helper, root.TransformDirection(middle));
            }
        }

        public int Limbs => _count;

        public void Apply()
        {
            for (int n = 0; n < _halves; n++) _shoulders[n].Apply();
            for (int n = 0; n < _count; n++)
            {
                Limb limb = _limbs[n];
                float twist = Twist(limb);
                for (int i = 0; i < Helpers; i++)
                    limb.Helper[i].localRotation = Quaternion.AngleAxis(twist * ((float)i / Helpers - 1f), limb.Along) * limb.HelperRest[i];
            }
        }

        /// <summary>Degrees the bone is turned about its own length.</summary>
        private static float Twist(in Limb limb)
        {
            Quaternion moved = limb.ToRest * limb.Bone.localRotation;
            Quaternion swing = Quaternion.FromToRotation(limb.Middle, moved * limb.Along);
            Quaternion twist = limb.FromMiddle * Quaternion.Inverse(swing) * moved;
            float along = twist.x * limb.Along.x + twist.y * limb.Along.y + twist.z * limb.Along.z;
            return Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(along, twist.w));
        }
    }
}
