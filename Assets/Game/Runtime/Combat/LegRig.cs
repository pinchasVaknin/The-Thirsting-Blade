using UnityEngine;

namespace Game
{
    /// <summary>Hips and legs: takes them from the recording of someone standing, from the <see cref="Gait"/> when moving, or from <see cref="Footwork"/> in a duel, or anywhere between the two.</summary>
    public sealed class LegRig
    {
        // In the T-pose the leg points down and the knee folds backwards about the axis to the right.
        private static readonly Quaternion FromBend = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.right));

        /// <summary>The recordings hold the soles this far above the ground.</summary>
        private const float RecordedLift = .009f;

        private readonly Transform _root, _hips;
        private readonly Transform[] _thigh = new Transform[2], _knee = new Transform[2], _foot = new Transform[2], _toes = new Transform[2];
        private readonly Quaternion[] _restThigh = new Quaternion[2], _restKnee = new Quaternion[2], _restFoot = new Quaternion[2];
        private readonly Vector3[] _place = new Vector3[2], _bend = new Vector3[2];
        private readonly Quaternion[] _turn = new Quaternion[2];
        private readonly float[] _tiptoe = new float[2];
        private readonly Quaternion _restHips;
        private readonly float _hipsHeight, _ankleHeight, _toesHeight, _sole, _length;

        public LegRig(Animator animator)
        {
            _root = animator.transform;
            Quaternion toRoot = Quaternion.Inverse(_root.rotation);
            _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            _restHips = toRoot * _hips.rotation;
            for (int i = 0; i < 2; i++)
            {
                _thigh[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                _knee[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                _foot[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                _toes[i] = animator.GetBoneTransform(i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                _restThigh[i] = toRoot * _thigh[i].rotation;
                _restKnee[i] = toRoot * _knee[i].rotation;
                _restFoot[i] = toRoot * _foot[i].rotation;
            }
            _hipsHeight = _hips.position.y - _root.position.y;
            _ankleHeight = _foot[0].position.y - _root.position.y;
            _sole = _root.localPosition.y;
            _toesHeight = _toes[0] != null ? _toes[0].position.y - _root.position.y : 0f;
            Vector3 ball = _toes[0] != null ? toRoot * (_toes[0].position - _foot[0].position) : new Vector3(0f, -.06f, .12f);
            Gait = new Gait(_ankleHeight + _sole, ball.z, _ankleHeight + _sole + ball.y, _root.lossyScale.y);
            _length = Vector3.Distance(_thigh[0].position, _knee[0].position) + Vector3.Distance(_knee[0].position, _foot[0].position);
        }

        /// <summary>Walking and running on these legs.</summary>
        public Gait Gait { get; }
        /// <summary>Which way the hips face, whatever the axes of the bone.</summary>
        public Quaternion HipsFrame => _hips.rotation * Quaternion.Inverse(_restHips);
        public Vector3 LeftFoot => _foot[0].position;
        public Vector3 RightFoot => _foot[1].position;

        /// <param name="hipYaw">World direction of the hips in the stance.</param>
        /// <param name="straighten">Degrees that turn the hips of a crooked recording to where its legs are going; <paramref name="toes"/> does the same for the feet.</param>
        /// <param name="twist">Degrees the hips turn with the sword.</param>
        /// <summary>How far the hips are ahead of the middle of the stance, metres.</summary>
        public float Shift { get; set; }

        /// <summary>How the body sits, kneels, lies or bends, and how far it has gone there from standing. Only people of the village do.</summary>
        public Posture Seat { get; set; }
        public float Seated { get; set; }

        public void Pose(Footwork stance, float weight, float sink, float hipYaw, float straighten, float toes, float twist, Vector3 forward)
        {
            for (int i = 0; i < 2; i++)
            {
                _place[i] = _foot[i].position + Vector3.down * RecordedLift;
                _turn[i] = Quaternion.AngleAxis(toes, Vector3.up) * _foot[i].rotation;
                // The hinge of the knee sits in the thigh. Read from there it is known even when the leg is straight and shows no bend.
                _bend[i] = _thigh[i].rotation * Quaternion.Inverse(_restThigh[i]) * Vector3.forward;
            }
            Vector3 hips = _hips.position + Vector3.down * (sink * (1f - weight) + RecordedLift);
            Quaternion turn = Quaternion.AngleAxis(straighten, Vector3.up) * _hips.rotation;
            if (Gait.Weight > 0f && weight < 1f) Walk(twist, ref hips, ref turn);
            if (weight > 0f) TakeStance(stance, weight, sink, hipYaw, forward, ref hips, ref turn);

            if (Stoops > 0f)
            {
                Vector3 facing = _root.forward;
                hips += (Vector3.down * .20f - facing * .07f) * (_root.lossyScale.y * Stoops);
                turn = Quaternion.AngleAxis(20f * Stoops, _root.right) * turn;
                for (int i = 0; i < 2; i++) _bend[i] = Vector3.Slerp(_bend[i].normalized, (facing + _root.right * (i == 0 ? -.12f : .12f)).normalized, Stoops);
            }
            if (Seated > 0f) TakeSeat(ref hips, ref turn);
            else if (KickLift > 0f) Kick(ref hips, ref turn);

            _hips.SetPositionAndRotation(hips, turn);
            for (int i = 0; i < 2; i++) StayAboveGround(i);
            for (int i = 0; i < 2; i++)
            {
                Vector3 hip = _thigh[i].position;
                Vector3 knee = TwoBone.Joint(hip, _knee[i].position, _foot[i].position, _place[i], _bend[i], out Vector3 end, true);
                Vector3 hinge = Vector3.Cross(_bend[i], end - hip);
                _thigh[i].rotation = Quaternion.LookRotation(knee - hip, hinge) * FromBend * _restThigh[i];
                _knee[i].rotation = Quaternion.LookRotation(end - knee, hinge) * FromBend * _restKnee[i];
                _foot[i].rotation = _turn[i];
            }
        }

        private void Walk(float twist, ref Vector3 hips, ref Quaternion turn)
        {
            float weight = Gait.Weight;
            Quaternion facing = _root.rotation;
            Vector3 ground = _root.position - Vector3.up * _sole;
            Vector3 off = Gait.Hips(out float yaw, out float roll, out float tilt);
            hips = Vector3.Lerp(hips, _root.position + Vector3.up * _hipsHeight + facing * off, weight);
            turn = Quaternion.Slerp(turn, Quaternion.AngleAxis(twist, Vector3.up) * facing * Quaternion.Euler(tilt, yaw, roll) * _restHips, weight);
            for (int i = 0; i < 2; i++)
            {
                Vector3 place = Gait.Foot(i, out float pitch);
                Quaternion heading = facing * Quaternion.Euler(0f, i == 0 ? -5f : 5f, 0f);
                _place[i] = Vector3.Lerp(_place[i], ground + facing * place, weight);
                _turn[i] = Quaternion.Slerp(_turn[i], heading * Quaternion.Euler(pitch, 0f, 0f) * _restFoot[i], weight);
                _bend[i] = Vector3.Slerp(_bend[i].normalized, heading * Vector3.forward, weight);
            }
        }

        /// <summary>The right leg is lifted for a kick, 0..1, and the foot is out from the folded knee, 0..1.</summary>
        public float KickLift { get; set; }
        /// <summary>How far he goes stooped, on soft knees, 0..1.</summary>
        public float Stoops { get; set; }
        public float KickReach { get; set; }
        /// <summary>How high he has jumped, metres.</summary>
        public float Hops { get; set; }
        public Vector3 RightKnee => _knee[1].position;

        /// <summary>The weight goes over the left foot, the right knee comes up, and the sole goes out before him at the height of a belly.</summary>
        private void Kick(ref Vector3 hips, ref Quaternion turn)
        {
            Quaternion facing = _root.rotation;
            float size = _root.lossyScale.y, lift = KickLift, reach = KickReach;
            Vector3 over = _place[0] - hips;
            over.y = 0f;
            hips += over * (.62f * lift) + facing * new Vector3(0f, -.015f, -.05f * reach) * (size * lift);
            turn = Quaternion.AngleAxis(-13f * reach * lift, facing * Vector3.right) * Quaternion.AngleAxis(-10f * reach * lift, Vector3.up) * turn;
            // Off the ground the other leg hangs, bent a little, its toes down.
            hips.y += Hops * size;
            _place[0].y += Hops * 1.15f * size;
            _turn[0] = Quaternion.AngleAxis(150f * Hops, facing * Vector3.right) * _turn[0];
            Vector3 middle = new Vector3(_root.position.x, hips.y, _root.position.z);
            Vector3 folded = facing * new Vector3(.11f, -.42f, .19f), out_ = facing * new Vector3(.03f, -.04f, .80f);
            _place[1] = Vector3.Lerp(_place[1], middle + Vector3.Lerp(folded, out_, reach) * size, lift);
            _turn[1] = Quaternion.Slerp(_turn[1], facing * Quaternion.Euler(Mathf.Lerp(12f, -72f, reach), 0f, 0f) * _restFoot[1], lift);
            _bend[1] = Vector3.Slerp(_bend[1].normalized, facing * new Vector3(.12f, .35f, 1f).normalized, lift);
        }

        private void TakeSeat(ref Vector3 hips, ref Quaternion turn)
        {
            Quaternion facing = _root.rotation;
            Vector3 ground = _root.position - Vector3.up * _sole;
            float size = _root.lossyScale.y;
            hips = Vector3.Lerp(hips, ground + facing * Seat.Hips * size, Seated);
            turn = Quaternion.Slerp(turn, facing * Quaternion.Euler(Seat.HipsPitch, Seat.HipsYaw, Seat.HipsRoll) * _restHips, Seated);
            for (int i = 0; i < 2; i++)
            {
                Posture.Limb foot = i == 0 ? Seat.LeftFoot : Seat.RightFoot;
                _place[i] = Vector3.Lerp(_place[i], ground + facing * foot.At * size, Seated);
                _turn[i] = Quaternion.Slerp(_turn[i], facing * foot.Turn * _restFoot[i], Seated);
                _bend[i] = Vector3.Slerp(_bend[i].normalized, facing * foot.Bend.normalized, Seated);
            }
        }

        /// <summary>Lifts a foot whose sole would go into the ground; it starts to give a little before, so the foot never stops dead.</summary>
        private void StayAboveGround(int i)
        {
            const float soft = .01f;
            float floor = _root.position.y, deep = floor + _ankleHeight - .02f - _place[i].y;
            if (_toes[i] != null)
            {
                Vector3 toes = _turn[i] * Quaternion.Inverse(_foot[i].rotation) * (_toes[i].position - _foot[i].position);
                deep = Mathf.Max(deep, floor + _toesHeight - _place[i].y - toes.y);
            }
            deep = Mathf.Lerp(deep, -soft, Seated * 4f); // a foot that somebody sits on lies on its back
            if (deep <= -soft) return;
            _place[i].y += deep >= soft ? deep : (deep + soft) * (deep + soft) / (4f * soft);
        }

        private void TakeStance(Footwork stance, float weight, float sink, float hipYaw, Vector3 forward, ref Vector3 hips, ref Quaternion turn)
        {
            // The weight rests between the feet, as low as the stance is deep and as the longer leg allows.
            Vector3 root = _root.position, middle = Vector3.Lerp(root, stance.Middle, .55f) + forward * Shift;
            // Beyond that a trailing foot rises on its toes instead of dragging the whole body down.
            float height = root.y + _hipsHeight - sink - .012f * stance.InStep, leg = _length * .97f, lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 to = stance.Place(i) - middle;
                float aside = new Vector2(to.x, to.z).magnitude;
                float allowed = stance.Place(i).y + _sole + _ankleHeight + Mathf.Sqrt(Mathf.Max(.2f, leg * leg - aside * aside)) + .04f;
                _tiptoe[i] = Mathf.Clamp((height - allowed) * 190f, 0f, 32f);
                lowest = Mathf.Max(lowest, height - allowed);
            }
            height -= .045f * lowest / (lowest + .045f);
            hips = Vector3.Lerp(hips, new Vector3(middle.x, height, middle.z), weight);
            turn = Quaternion.Slerp(turn, Quaternion.Euler(0f, hipYaw, 0f) * _restHips, weight);
            for (int i = 0; i < 2; i++)
            {
                Quaternion heading = Quaternion.Euler(0f, stance.Yaw(i), 0f);
                float heel = Mathf.Max(stance.HeelLift(i), _tiptoe[i]);
                _place[i] = Vector3.Lerp(_place[i], stance.Place(i) + Vector3.up * (_sole + _ankleHeight + heel * .0022f), weight);
                _turn[i] = Quaternion.Slerp(_turn[i], heading * Quaternion.Euler(heel, 0f, 0f) * _restFoot[i], weight);
                // A knee points over the toes.
                _bend[i] = Vector3.Slerp(_bend[i].normalized, (heading * Vector3.forward + forward).normalized, weight);
            }
        }
    }
}
