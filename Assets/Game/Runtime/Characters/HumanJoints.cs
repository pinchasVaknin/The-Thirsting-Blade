using UnityEngine;

namespace Game
{
    /// <summary>
    /// How far a joint turns, in degrees about the body's own axes in the T-pose: x points right, y up, z forward.
    /// One of the axes runs along the bone; turning about it is twist, the other two are swing.
    /// </summary>
    public readonly struct JointRange
    {
        private readonly Vector3 _min, _max;
        private readonly int _along;
        private readonly bool _hinge;

        public JointRange(int along, float minX, float maxX, float minY, float maxY, float minZ, float maxZ, bool box = false)
        {
            _along = along;
            _min = new Vector3(minX, minY, minZ);
            _max = new Vector3(maxX, maxY, maxZ);
            _hinge = box || maxZ - minZ < 20f; // elbows and knees bend one way only
        }

        /// <summary>The same joint on the other side of the body.</summary>
        public JointRange Mirrored() => new JointRange(_along, _min.x, _max.x, -_max.y, -_min.y, -_max.z, -_min.z, _hinge);

        public Vector3 Min => _min;
        public Vector3 Max => _max;
        public int Along => _along;

        /// <summary>A turn as three angles: twist about the bone, and swing about the two other axes.</summary>
        public Vector3 Split(Quaternion rotation)
        {
            if (rotation.w < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(_along == 0 ? rotation.x : rotation.y, rotation.w));
            Quaternion swing = rotation * Quaternion.Inverse(Quaternion.AngleAxis(twist, _along == 0 ? Vector3.right : Vector3.up));
            swing.ToAngleAxis(out float degrees, out Vector3 about);
            Vector3 angles = about * Mathf.DeltaAngle(0f, degrees);
            if (float.IsNaN(angles.x) || float.IsInfinity(angles.x)) angles = Vector3.zero;
            angles[_along] = twist;
            return angles;
        }

        public Quaternion Join(Vector3 angles)
        {
            float twist = angles[_along];
            angles[_along] = 0f;
            return Quaternion.AngleAxis(angles.magnitude, angles) * Quaternion.AngleAxis(twist, _along == 0 ? Vector3.right : Vector3.up);
        }

        /// <summary>Degrees a rotation turns about the x axis, the length of an arm in the T-pose.</summary>
        public static float Twist(Quaternion rotation) => Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(rotation.x, rotation.w));

        /// <summary>Turns a rotation back to the nearest one a human joint can make. <paramref name="excess"/> is how many degrees were too many.</summary>
        public Quaternion Clamp(Quaternion rotation, out float excess)
        {
            if (rotation.w < 0f) rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
            float along = _along == 0 ? rotation.x : rotation.y;
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(along, rotation.w));
            Vector3 axis = _along == 0 ? Vector3.right : Vector3.up;
            Quaternion swing = rotation * Quaternion.Inverse(Quaternion.AngleAxis(twist, axis));

            // Bent nearly all the way back a bone has no measurable twist; there the stop fades instead of snapping from side to side.
            float known = Mathf.InverseLerp(.2f, .5f, Mathf.Sqrt(along * along + rotation.w * rotation.w));
            float held = Mathf.Lerp(twist, Mathf.Clamp(twist, _min[_along], _max[_along]), known);
            excess = Mathf.Abs(twist - held);

            swing.ToAngleAxis(out float degrees, out Vector3 about);
            Vector3 bend = about * Mathf.DeltaAngle(0f, degrees);
            if (float.IsNaN(bend.x) || float.IsInfinity(bend.x)) bend = Vector3.zero;
            Vector3 allowed = bend;
            if (_hinge) allowed = Vector3.Max(_min, Vector3.Min(_max, bend));
            else
            {
                // A ball joint: the ends of its range form an oval, not a box.
                float reach = 0f;
                for (int i = 0; i < 3; i++)
                {
                    if (i == _along) continue;
                    float limit = Mathf.Max(1f, bend[i] < 0f ? -_min[i] : _max[i]);
                    reach += bend[i] * bend[i] / (limit * limit);
                }
                if (reach > 1f) allowed = bend / Mathf.Sqrt(reach);
            }
            allowed[_along] = 0f;
            bend[_along] = 0f;
            excess = Mathf.Max(excess, Vector3.Distance(bend, allowed));
            if (excess <= .001f) return rotation;
            return Quaternion.AngleAxis(allowed.magnitude, allowed) * Quaternion.AngleAxis(held, axis);
        }
    }

    /// <summary>
    /// The stops of a real body: an elbow opens until the arm is straight and no further, a knee never bends forward, a neck turns only so far.
    /// Calibrates itself from the T-pose, so every humanoid gets the same human limits.
    /// </summary>
    public sealed class HumanJoints
    {
        private const int X = 0, Y = 1;
        private static readonly JointRange Back = new JointRange(Y, -14f, 32f, -24f, 24f, -17f, 17f);
        private static readonly JointRange Neck = new JointRange(Y, -30f, 35f, -40f, 40f, -22f, 22f);
        private static readonly JointRange Head = new JointRange(Y, -28f, 28f, -42f, 42f, -18f, 18f);
        // Right side; the left is mirrored. Arms: y minus is forward, z plus is up.
        private static readonly JointRange Collar = new JointRange(X, -15f, 15f, -32f, 20f, -14f, 40f);
        private static readonly JointRange Shoulder = new JointRange(X, -95f, 95f, -138f, 45f, -105f, 95f);
        private static readonly JointRange Elbow = new JointRange(X, -88f, 88f, -150f, 0f, -4f, 4f);
        private static readonly JointRange Wrist = new JointRange(X, -22f, 22f, -25f, 45f, -78f, 68f);
        // Legs: x minus is forward for the thigh, x plus bends the knee.
        private static readonly JointRange Hip = new JointRange(Y, -125f, 32f, -45f, 45f, -28f, 50f);
        private static readonly JointRange Knee = new JointRange(Y, 0f, 150f, -18f, 18f, -5f, 5f);
        private static readonly JointRange Ankle = new JointRange(Y, -30f, 52f, -28f, 28f, -25f, 25f);

        // Fingers: z minus bends toward the palm, y spreads. The thumb has its own axes, see AddThumb.
        private static readonly JointRange Knuckle = new JointRange(X, -15f, 15f, -28f, 28f, -95f, 30f, true);
        private static readonly JointRange FingerMiddle = new JointRange(X, -12f, 12f, -14f, 14f, -112f, 4f, true);
        private static readonly JointRange FingerTip = new JointRange(X, -12f, 12f, -14f, 14f, -80f, 10f, true);
        private static readonly JointRange ThumbBase = new JointRange(X, -60f, 60f, -50f, 50f, -60f, 45f, true);
        private static readonly JointRange ThumbJoint = new JointRange(X, -40f, 40f, -40f, 40f, -85f, 15f, true);

        private readonly Transform[] _bones = new Transform[(int)HumanBodyBones.LastBone];
        private readonly Transform[] _parents = new Transform[(int)HumanBodyBones.LastBone];
        private readonly Quaternion[] _rest = new Quaternion[(int)HumanBodyBones.LastBone];
        private readonly Quaternion[] _parentRest = new Quaternion[(int)HumanBodyBones.LastBone];
        private readonly JointRange[] _ranges = new JointRange[(int)HumanBodyBones.LastBone];

        public HumanJoints(Animator animator)
        {
            HumanBodyBones top = animator.GetBoneTransform(HumanBodyBones.UpperChest) != null ? HumanBodyBones.UpperChest : HumanBodyBones.Chest;
            Add(animator, HumanBodyBones.Spine, HumanBodyBones.Hips, Back);
            Add(animator, HumanBodyBones.Chest, HumanBodyBones.Spine, Back);
            if (top == HumanBodyBones.UpperChest) Add(animator, top, HumanBodyBones.Chest, Back);
            Add(animator, HumanBodyBones.Neck, top, Neck);
            Add(animator, HumanBodyBones.Head, HumanBodyBones.Neck, Head);
            Both(animator, HumanBodyBones.RightShoulder, HumanBodyBones.LeftShoulder, top, top, Collar);
            Both(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightShoulder, HumanBodyBones.LeftShoulder, Shoulder);
            Both(animator, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm, Elbow);
            Both(animator, HumanBodyBones.RightHand, HumanBodyBones.LeftHand, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm, Wrist);
            Both(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, HumanBodyBones.Hips, Hip);
            Both(animator, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftUpperLeg, Knee);
            Both(animator, HumanBodyBones.RightFoot, HumanBodyBones.LeftFoot, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftLowerLeg, Ankle);
            Fingers(animator, HumanBodyBones.RightThumbProximal, HumanBodyBones.RightHand, true);
            Fingers(animator, HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftHand, false);
        }

        /// <summary>Every finger gets a frame of its own: x along the finger, z the axis it bends about.</summary>
        private void Fingers(Animator animator, HumanBodyBones first, HumanBodyBones hand, bool right)
        {
            Transform root = animator.transform;
            for (int i = 0; i < 15; i++)
            {
                Transform bone = animator.GetBoneTransform(first + i);
                if (bone == null) continue;
                int joint = i % 3;
                Transform next = joint < 2 ? animator.GetBoneTransform(first + i + 1) : null, before = joint > 0 ? animator.GetBoneTransform(first + i - 1) : null;
                if (next == null && before == null) continue;
                Vector3 along = root.InverseTransformDirection(next != null ? next.position - bone.position : bone.position - before.position).normalized;
                Vector3 bend = Vector3.forward;
                // A thumb folds across the palm, about an axis that lies askew.
                if (i < 3) bend = right ? new Vector3(-.45f, -.81f, -.37f) : new Vector3(.45f, -.81f, -.37f);
                Vector3 x = right ? along : -along, z = Vector3.ProjectOnPlane(bend, x).normalized;
                JointRange range = i < 3 ? joint == 0 ? ThumbBase : ThumbJoint : joint == 0 ? Knuckle : joint == 1 ? FingerMiddle : FingerTip;
                Add(animator, first + i, joint == 0 ? hand : first + i - 1, right ? range : range.Mirrored(), Quaternion.LookRotation(z, Vector3.Cross(z, x)));
            }
        }

        // ---- a joint as numbers

        /// <summary>How the joint is turned from the T-pose, about its own axes, in degrees.</summary>
        public Vector3 Angles(HumanBodyBones joint)
        {
            int i = (int)joint;
            return _bones[i] == null ? Vector3.zero : _ranges[i].Split(Quaternion.Inverse(_parents[i].rotation * _parentRest[i]) * _bones[i].rotation * _rest[i]);
        }

        /// <summary>Turns the joint to these angles, or as near as it can go.</summary>
        public void Turn(HumanBodyBones joint, Vector3 angles)
        {
            int i = (int)joint;
            if (_bones[i] == null) return;
            _bones[i].rotation = _parents[i].rotation * _parentRest[i] * _ranges[i].Clamp(_ranges[i].Join(Vector3.Max(_ranges[i].Min, Vector3.Min(_ranges[i].Max, angles))), out _) * Quaternion.Inverse(_rest[i]);
        }

        public void Range(HumanBodyBones joint, int axis, out float min, out float max)
        {
            min = _ranges[(int)joint].Min[axis];
            max = _ranges[(int)joint].Max[axis];
        }

        /// <summary>One of the axes of the joint, in the world. The one along the bone goes with the bone.</summary>
        public Vector3 Axis(HumanBodyBones joint, int axis)
        {
            int i = (int)joint;
            if (_bones[i] == null) return Vector3.up;
            Quaternion frame = axis == _ranges[i].Along ? _bones[i].rotation * _rest[i] : _parents[i].rotation * _parentRest[i];
            return frame * (axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward);
        }

        /// <summary>The largest correction since it was last cleared, and the joint that needed it. Zero means every pose was humanly possible.</summary>
        public float Worst { get; set; }
        public HumanBodyBones WorstJoint { get; private set; }
        /// <summary>What was asked of that joint, as a turn from the T-pose.</summary>
        public Quaternion WorstTurn { get; private set; }

        /// <summary>Stops the joint at the end of its range.</summary>
        public void Limit(HumanBodyBones joint)
        {
            int i = (int)joint;
            if (_bones[i] == null) return;
            Quaternion parent = _parents[i].rotation * _parentRest[i];
            Quaternion asked = Quaternion.Inverse(parent) * _bones[i].rotation * _rest[i];
            Quaternion allowed = _ranges[i].Clamp(asked, out float excess);
            if (excess <= .01f) return;
            if (excess > Worst) { Worst = excess; WorstJoint = joint; WorstTurn = asked; }
            _bones[i].rotation = parent * allowed * Quaternion.Inverse(_rest[i]);
        }

        /// <summary>How far outside its range the joint would be if its bone were turned to <paramref name="rotation"/>.</summary>
        public float Excess(HumanBodyBones joint, Quaternion rotation)
        {
            int i = (int)joint;
            if (_bones[i] == null) return 0f;
            _ranges[i].Clamp(Quaternion.Inverse(_parents[i].rotation * _parentRest[i]) * rotation * _rest[i], out float excess);
            return excess;
        }

        public void LimitTrunk()
        {
            Limit(HumanBodyBones.Spine);
            Limit(HumanBodyBones.Chest);
            Limit(HumanBodyBones.UpperChest);
            Limit(HumanBodyBones.Neck);
            Limit(HumanBodyBones.Head);
        }

        public void LimitLegs()
        {
            Limit(HumanBodyBones.LeftUpperLeg);
            Limit(HumanBodyBones.LeftLowerLeg);
            Limit(HumanBodyBones.LeftFoot);
            Limit(HumanBodyBones.RightUpperLeg);
            Limit(HumanBodyBones.RightLowerLeg);
            Limit(HumanBodyBones.RightFoot);
        }

        private void Both(Animator animator, HumanBodyBones right, HumanBodyBones left, HumanBodyBones rightParent, HumanBodyBones leftParent, JointRange range)
        {
            Add(animator, right, rightParent, range);
            Add(animator, left, leftParent, range.Mirrored());
        }

        private void Add(Animator animator, HumanBodyBones joint, HumanBodyBones parent, JointRange range, Quaternion? frame = null)
        {
            int i = (int)joint;
            _bones[i] = animator.GetBoneTransform(joint);
            _parents[i] = animator.GetBoneTransform(parent);
            if (_parents[i] == null) _bones[i] = null;
            if (_bones[i] == null) return;
            Quaternion root = animator.transform.rotation * (frame ?? Quaternion.identity);
            _rest[i] = Quaternion.Inverse(_bones[i].rotation) * root;
            _parentRest[i] = Quaternion.Inverse(_parents[i].rotation) * root;
            _ranges[i] = range;
        }
    }
}
