using UnityEngine;

namespace Game
{
    /// <summary>Brings a hand to where a <see cref="Posture"/> wants it, from wherever the arm hangs now. The arm itself is moved by <see cref="ArmRig"/>.</summary>
    internal sealed class RestingArm
    {
        private readonly ArmRig _arm;
        private readonly HumanJoints _joints;
        private readonly HumanBodyBones _forearm, _wrist;
        private readonly Quaternion _flat; // the hand with the palm ahead and the fingers up, seen from the body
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
            _wrist = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            _hand = animator.GetBoneTransform(_wrist);
            // In the T-pose the fingers point outwards and the back of the hand up.
            Quaternion fromRest = Quaternion.Inverse(Quaternion.LookRotation(right ? Vector3.right : Vector3.left, Vector3.up));
            _flat = Quaternion.LookRotation(new Vector3(right ? .12f : -.12f, 1f, 0f), Vector3.back) * fromRest * Quaternion.Inverse(animator.transform.rotation) * _hand.rotation;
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
            if (hand.Flat > 0f) LayFlat(facing * Quaternion.Euler(90f * hand.Pressed + 28f * hand.Inward, 0f, 0f) * Quaternion.Euler(0f, 90f * hand.Inward * _turn, 0f), hand.Flat * weight);
            if (hand.Palm == 0f) return;
            _lower.rotation = Quaternion.AngleAxis(hand.Palm * weight * _turn, _hand.position - _lower.position) * _lower.rotation;
            _joints.Limit(_forearm);
        }

        /// <summary>The forearm turns the palm down, and then the wrist bends back, as whoever pushes a door does it.</summary>
        private void LayFlat(Quaternion facing, float weight)
        {
            Quaternion wanted = facing * _flat, off = wanted * Quaternion.Inverse(_hand.rotation);
            Vector3 along = (_hand.position - _lower.position).normalized;
            float turn = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(Vector3.Dot(new Vector3(off.x, off.y, off.z), along), off.w));
            _lower.rotation = Quaternion.AngleAxis(turn * weight, along) * _lower.rotation;
            _joints.Limit(_forearm);
            _hand.rotation = Quaternion.Slerp(_hand.rotation, wanted, weight);
            _joints.Limit(_wrist);
        }
    }
}
