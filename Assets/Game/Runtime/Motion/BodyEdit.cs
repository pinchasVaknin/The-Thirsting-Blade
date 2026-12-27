using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Lays corrections made by hand over a finished pose. The body stays connected: the sword goes with the right hand, the left hand stays
    /// on the handle, the feet stay on the ground when the hips move, and no joint passes its stop. The game and the motion editor both use exactly this.
    /// </summary>
    public sealed class BodyEdit
    {
        private static readonly HumanBodyBones[] Bones =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot
        };

        public static HumanBodyBones BoneOf(BodyPart part) =>
            part >= BodyPart.LeftThumb1 ? HumanBodyBones.LeftThumbProximal + (part - BodyPart.LeftThumb1) :
            part >= BodyPart.RightThumb1 ? HumanBodyBones.RightThumbProximal + (part - BodyPart.RightThumb1) : Bones[(int)part];

        private readonly Transform _root;
        private readonly HumanJoints _joints;
        private readonly BodyShape _trunk;
        private readonly Transform[] _bones = new Transform[Movements.AllParts];
        private readonly Quaternion[] _before = new Quaternion[Movements.AllParts], _written = new Quaternion[Movements.AllParts];
        /// <summary>Which way an elbow or knee points, and the axis it turns about, both in the frame of the bone above it.</summary>
        private readonly Vector3[] _pole = new Vector3[Movements.Parts], _hinge = new Vector3[Movements.Parts];

        public BodyEdit(Animator animator, HumanJoints joints)
        {
            _root = animator.transform;
            _joints = joints;
            _trunk = new BodyShape(animator);
            for (int i = 0; i < _bones.Length; i++) _bones[i] = animator.GetBoneTransform(BoneOf((BodyPart)i));
            foreach (BodyPart upper in new[] { BodyPart.RightUpperArm, BodyPart.LeftUpperArm, BodyPart.RightUpperLeg, BodyPart.LeftUpperLeg })
            {
                // In the T-pose elbows point back and knees forward.
                Transform bone = Bone(upper);
                Vector3 pole = _root.TransformDirection(upper >= BodyPart.RightUpperLeg ? Vector3.forward : Vector3.back);
                Quaternion toBone = Quaternion.Inverse(bone.rotation);
                _pole[(int)upper] = toBone * pole;
                _hinge[(int)upper] = toBone * Vector3.Cross(Bone(upper + 1).position - bone.position, pole).normalized;
            }
        }

        /// <summary>How far, in metres, a hand or foot was pulled off what it holds on to. More than a little means the change asks too much.</summary>
        public float PulledOff { get; private set; }

        public Transform Bone(BodyPart part) => _bones[(int)part];
        /// <summary>How the joint was before its own correction.</summary>
        public Quaternion Before(BodyPart part) => _before[(int)part];

        public float ArmsInsideTrunk => Mathf.Max(
            _trunk.Inside(Bone(BodyPart.RightLowerArm).position, Bone(BodyPart.RightHand).position),
            _trunk.Inside(Bone(BodyPart.LeftLowerArm).position, Bone(BodyPart.LeftHand).position));

        /// <param name="swordInHand">0 while the scabbard guides the sword, 1 when the right hand does.</param>
        /// <param name="leftGrip">What the left fist is closed around, before the corrections.</param>
        /// <param name="bothHands">Where the left hand is: 0 on the scabbard, 1 on the handle, negative when it holds nothing.</param>
        public void Apply(float[] values, Transform sword, Transform scabbard, float swordInHand, float bothHands, Vector3 leftGrip)
        {
            PulledOff = 0f;
            Transform right = Bone(BodyPart.RightHand), left = Bone(BodyPart.LeftHand);
            Quaternion toRight = Quaternion.Inverse(right.rotation);
            Vector3 swordAt = toRight * (sword.position - right.position);
            Quaternion swordTurn = toRight * sword.rotation;
            Hold onSword = Hold.Of(left, sword), onScabbard = Hold.Of(left, scabbard);
            Transform footR = Bone(BodyPart.RightFoot), footL = Bone(BodyPart.LeftFoot);
            Vector3 placeR = footR.position, placeL = footL.position;
            Quaternion turnR = footR.rotation, turnL = footL.rotation;

            var step = new Vector3(values[Movements.HipsPlace], values[Movements.HipsPlace + 1], values[Movements.HipsPlace + 2]);
            Bone(BodyPart.Hips).position += _root.rotation * step;
            bool hips = Turn(BodyPart.Hips, values) | step != Vector3.zero, moved = hips;
            for (BodyPart part = BodyPart.Spine; part <= BodyPart.RightHand; part++) moved |= Turn(part, values);

            if (moved && swordInHand > 0f)
                sword.SetPositionAndRotation(
                    Vector3.Lerp(sword.position, right.position + right.rotation * swordAt, swordInHand),
                    Quaternion.Slerp(sword.rotation, right.rotation * swordTurn, swordInHand));

            Vector3 inFist = Quaternion.Inverse(left.rotation) * (leftGrip - left.position);
            bool leftMoved = Turn(BodyPart.LeftShoulder, values);
            moved |= leftMoved;
            if (moved && bothHands >= 0f)
            {
                Vector3 place = Vector3.Lerp(onScabbard.Place(scabbard), onSword.Place(sword), bothHands);
                Reach(BodyPart.LeftUpperArm, place, Quaternion.Slerp(onScabbard.Turn(scabbard), onSword.Turn(sword), bothHands), Vector3.zero);
                PulledOff = Mathf.Max(PulledOff, Vector3.Distance(left.position, place));
            }
            var held = new Arm(this);
            bool arm = false, hand;
            for (BodyPart part = BodyPart.LeftUpperArm; part < BodyPart.LeftHand; part++) arm |= Turn(part, values);
            hand = Turn(BodyPart.LeftHand, values);
            if ((arm || hand) && bothHands >= 0f) KeepHold(held, hand, inFist);

            if (hips)
            {
                Reach(BodyPart.RightUpperLeg, placeR, turnR, Vector3.zero);
                Reach(BodyPart.LeftUpperLeg, placeL, turnL, Vector3.zero);
                PulledOff = Mathf.Max(PulledOff, Mathf.Max(Vector3.Distance(footR.position, placeR), Vector3.Distance(footL.position, placeL)));
            }
            for (BodyPart part = BodyPart.RightUpperLeg; part <= BodyPart.LeftFoot; part++) Turn(part, values);
            for (BodyPart part = BodyPart.RightThumb1; part <= BodyPart.LeftLittle3; part++) TurnFinger(part, values);
        }

        /// <summary>
        /// A hand that holds on does not let go. The elbow goes round the line from shoulder to hand to where it was put, and the hand
        /// turns only about what is in it; when a joint would come to its stop and pull the fist off, they go only as far as they can.
        /// </summary>
        private void KeepHold(Arm held, bool hand, Vector3 inFist)
        {
            Transform upper = Bone(BodyPart.LeftUpperArm), lower = Bone(BodyPart.LeftLowerArm), left = Bone(BodyPart.LeftHand);
            Quaternion turned = hand ? held.HandTurn * (Quaternion.Inverse(_before[(int)BodyPart.LeftHand]) * left.localRotation) : held.HandTurn;
            Vector3 elbow = lower.position - upper.position, fist = held.HandAt + held.HandTurn * inFist;
            float good = 0f, bad = 2f;
            for (int i = 0; i < 7 && good < 1f; i++)
            {
                float share = i == 0 ? 1f : (good + bad) * .5f;
                if (Lies(share)) good = share; else bad = share;
            }
            if (good < 1f && !Lies(good)) held.Restore(this);

            bool Lies(float share)
            {
                held.Restore(this);
                Quaternion turn = Quaternion.Slerp(held.HandTurn, turned, share);
                if (hand) Reach(BodyPart.LeftUpperArm, fist - turn * inFist, turn, lower.position - upper.position);
                Vector3 line = (left.position - upper.position).normalized;
                float round = Vector3.SignedAngle(Vector3.ProjectOnPlane(lower.position - upper.position, line), Vector3.ProjectOnPlane(elbow, line), line);
                upper.rotation = Quaternion.AngleAxis(round * share, line) * upper.rotation;
                _joints.Limit(HumanBodyBones.LeftUpperArm);
                // The palm is turned by the forearm, not by the wrist.
                for (int k = 0; k < 3; k++)
                {
                    left.rotation = turn;
                    Vector3 forearm = _joints.Angles(HumanBodyBones.LeftLowerArm);
                    forearm.x += _joints.Angles(HumanBodyBones.LeftHand).x - held.WristTwist;
                    _joints.Turn(HumanBodyBones.LeftLowerArm, forearm);
                }
                left.rotation = turn;
                _joints.Limit(HumanBodyBones.LeftHand);
                return Vector3.Distance(left.position + left.rotation * inFist, fist) < .004f;
            }
        }

        /// <summary>The left arm as it stood before its corrections.</summary>
        private readonly struct Arm
        {
            public readonly Vector3 HandAt;
            public readonly Quaternion HandTurn;
            public readonly float WristTwist;
            private readonly Quaternion _upper, _lower, _hand;

            public Arm(BodyEdit body)
            {
                Transform hand = body.Bone(BodyPart.LeftHand);
                HandAt = hand.position;
                HandTurn = hand.rotation;
                WristTwist = body._joints.Angles(HumanBodyBones.LeftHand).x;
                _upper = body.Bone(BodyPart.LeftUpperArm).localRotation;
                _lower = body.Bone(BodyPart.LeftLowerArm).localRotation;
                _hand = hand.localRotation;
            }

            public void Restore(BodyEdit body)
            {
                body.Bone(BodyPart.LeftUpperArm).localRotation = _upper;
                body.Bone(BodyPart.LeftLowerArm).localRotation = _lower;
                body.Bone(BodyPart.LeftHand).localRotation = _hand;
            }
        }

        /// <summary>Nobody sets the fingers of a fallen fighter anew each frame; so a finger still standing where it was put here starts from where it was before.</summary>
        private void TurnFinger(BodyPart part, float[] values)
        {
            Transform bone = Bone(part);
            if (bone == null) return;
            if (_written[(int)part] != default && bone.localRotation == _written[(int)part]) bone.localRotation = _before[(int)part];
            _written[(int)part] = Turn(part, values) ? bone.localRotation : default;
        }

        /// <summary>
        /// Bends a limb so that its hand or foot comes to <paramref name="target"/>, as far as the limb is long and its joints allow.
        /// </summary>
        /// <param name="pole">Where the elbow or knee should point; zero leaves it as it is.</param>
        public void Reach(BodyPart upper, Vector3 target, Quaternion turn, Vector3 pole)
        {
            Transform a = Bone(upper), b = Bone(upper + 1), c = Bone(upper + 2);
            if (pole == Vector3.zero) pole = a.rotation * _pole[(int)upper];
            Vector3 line = (target - a.position).normalized;
            if (Vector3.ProjectOnPlane(pole, line).sqrMagnitude < .0001f) pole = b.position - a.position;
            Vector3 joint = TwoBone.Joint(a.position, b.position, c.position, target, pole, out Vector3 end);
            Vector3 hinge = Vector3.Cross(line, pole);
            a.rotation = Quaternion.LookRotation(joint - a.position, hinge) * Quaternion.Inverse(Quaternion.LookRotation(b.position - a.position, a.rotation * _hinge[(int)upper])) * a.rotation;
            _joints.Limit(Bones[(int)upper]);
            b.rotation = Quaternion.FromToRotation(c.position - b.position, end - b.position) * b.rotation;
            _joints.Limit(Bones[(int)upper + 1]);
            c.rotation = turn;
            _joints.Limit(Bones[(int)upper + 2]);
        }

        /// <summary>Stops the joint at the end of its range.</summary>
        public void Limit(BodyPart part) { if (part != BodyPart.Hips) _joints.Limit(BoneOf(part)); }

        /// <summary>Writes how the joint is turned now as a correction of how it was.</summary>
        public void Read(BodyPart part, float[] values)
        {
            Quaternion turn = Quaternion.Inverse(_before[(int)part]) * Bone(part).localRotation;
            if (turn.w < 0f) turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
            var axis = new Vector3(turn.x, turn.y, turn.z);
            float sine = axis.magnitude;
            Vector3 degrees = sine < 1e-6f ? Vector3.zero : axis * (2f * Mathf.Rad2Deg * Mathf.Atan2(sine, turn.w) / sine);
            for (int i = 0; i < 3; i++) values[Movements.Channel(part) + i] = degrees[i];
        }

        private bool Turn(BodyPart part, float[] values)
        {
            int i = (int)part, at = Movements.Channel(part);
            Transform bone = _bones[i];
            if (bone == null) return false;
            _before[i] = bone.localRotation;
            var degrees = new Vector3(values[at], values[at + 1], values[at + 2]);
            float angle = degrees.magnitude;
            if (angle < .001f) return false;
            bone.localRotation *= Quaternion.AngleAxis(angle, degrees / angle);
            Limit(part);
            return true;
        }

        /// <summary>How a hand lies on a thing.</summary>
        private readonly struct Hold
        {
            private readonly Vector3 _place;
            private readonly Quaternion _turn;

            private Hold(Vector3 place, Quaternion turn) { _place = place; _turn = turn; }

            public static Hold Of(Transform hand, Transform thing)
            {
                Quaternion inverse = Quaternion.Inverse(thing.rotation);
                return new Hold(inverse * (hand.position - thing.position), inverse * hand.rotation);
            }

            public Vector3 Place(Transform thing) => thing.position + thing.rotation * _place;
            public Quaternion Turn(Transform thing) => thing.rotation * _turn;
        }
    }
}
