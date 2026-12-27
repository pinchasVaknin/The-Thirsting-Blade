using UnityEngine;

namespace Game
{
    /// <summary>Brings a hand to where a <see cref="Posture"/> wants it, from wherever the arm hangs now. The arm itself is moved by <see cref="ArmRig"/>.</summary>
    internal sealed class RestingArm
    {
        private readonly ArmRig _arm;
        private readonly HumanJoints _joints;
        private readonly HumanBodyBones _forearm;
        private readonly Transform _upper, _lower, _hand;
        private readonly float _turn;

        public RestingArm(Animator animator, bool right, ArmRig arm, HumanJoints joints)
        {
            _arm = arm;
            _joints = joints;
            _turn = right ? -1f : 1f;
            _forearm = right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm;
            _upper = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            _lower = animator.GetBoneTransform(_forearm);
            _hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        }

        /// <param name="size">How large the body is, 1 as modelled.</param>
        /// <param name="weight">0 as the arm hangs, 1 at the place.</param>
        public void Reach(Transform body, float size, in Posture.Limb hand, float curl, float weight)
        {
            Quaternion facing = body.rotation, inverse = Quaternion.Inverse(facing);
            Vector3 wasUpper = _lower.position - _upper.position, wasLower = _hand.position - _lower.position;
            // The collarbone goes with the arm and moves the shoulder; the second round starts from where it came to.
            for (int round = 0; round < 2; round++)
            {
                Vector3 shoulder = _upper.position, target = body.position + facing * hand.At * size;
                Vector3 elbow = TwoBone.Joint(shoulder, _lower.position, _hand.position, target, facing * hand.Bend, out Vector3 wrist);
                Vector3 upper = Vector3.Slerp(wasUpper.normalized, (elbow - shoulder).normalized, weight), lower = Vector3.Slerp(wasLower.normalized, (wrist - elbow).normalized, weight);
                _arm.Hang(facing, inverse * upper, inverse * lower, Mathf.Lerp(.4f, curl, weight));
            }
            if (hand.Palm == 0f) return;
            _lower.rotation = Quaternion.AngleAxis(hand.Palm * weight * _turn, _hand.position - _lower.position) * _lower.rotation;
            _joints.Limit(_forearm);
        }
    }
}
