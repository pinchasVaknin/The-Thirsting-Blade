using UnityEngine;

namespace Game
{
    /// <summary>
    /// Drawing the sword and putting it away, as one path that is walked forwards or backwards.
    /// The left hand holds the mouth of the scabbard and frees the guard with the thumb, the right takes the handle; the blade is drawn
    /// while the left hand pulls the scabbard back; the tip leaves, sweeps round in front, and only then the left hand joins on the handle.
    /// </summary>
    public sealed class SwordDraw
    {
        public const float DrawTime = 1.15f, SheatheTime = 1.7f;

        /// <summary>The moment the tip leaves the scabbard.</summary>
        public const float Free = .62f;
        /// <summary>From here on the left hand is done with the scabbard.</summary>
        public const float LeftFree = .80f;

        private const float ThumbPush = .022f;
        private const float PullBack = .13f;
        private const float RollOut = -45f; // the edge turns outwards, so the blade already cuts as it leaves
        private const float TurnAway = -30f;
        /// <summary>The curve of blade and scabbard as katana() in build_models.py makes them: part of a circle.</summary>
        private const float CurveRadius = 3.6f;
        private static readonly Vector3 CurveMiddle = new Vector3(0f, CurveRadius - .0125f, .30f);

        private const float ThighRoom = .135f, Soft = .03f; // metres between the middle of the thigh and of the scabbard before one feels the other

        private readonly Transform _body, _scabbard, _hip, _knee;
        private readonly Vector3 _place;
        private readonly Quaternion _turn;
        private readonly float _length;

        /// <summary>1 when the wearer sits: the sword is pushed up in the belt and lies level behind, clear of the lap and the ground.</summary>
        public float Seated { get; set; }

        public SwordDraw(Transform body, Transform scabbard, float bladeLength, Transform hip, Transform knee)
        {
            _hip = hip;
            _knee = knee;
            _body = body;
            _scabbard = scabbard;
            _place = scabbard.localPosition;
            _turn = scabbard.localRotation;
            _length = bladeLength;
        }

        /// <summary>How closed the right hand is on the handle.</summary>
        public static float RightHand(float t) => Ease(0f, .20f, t);

        /// <summary>The body makes room: the left hip and shoulder go back with the scabbard, the right shoulder follows the handle.</summary>
        public static float Twist(float t) => TurnAway * Ease(.08f, Free, t);

        /// <summary>Places the scabbard in the belt for this moment.</summary>
        public void MoveScabbard(float t)
        {
            float pulled = Ease(.26f, Free, t) * (1f - Ease(Free + .04f, .90f, t));
            float rolled = Ease(.16f, .50f, t) * (1f - Ease(Free + .04f, .95f, t));
            _scabbard.SetLocalPositionAndRotation(_place, _turn);
            Vector3 along = _scabbard.forward;
            // The mouth also swings a little towards the hand that draws.
            Quaternion open = Quaternion.AngleAxis(12f * pulled, Vector3.up) * Quaternion.AngleAxis(RollOut * rolled, along);
            _scabbard.SetPositionAndRotation(_scabbard.position + along * (PullBack * pulled), open * _scabbard.rotation);
            if (Seated > 0f)
            {
                Quaternion level = Quaternion.FromToRotation(along, _body.TransformDirection(new Vector3(-.52f, .03f, -.85f)));
                _scabbard.SetPositionAndRotation(_scabbard.position + Vector3.up * (.075f * Seated), Quaternion.Slerp(Quaternion.identity, level, Seated) * _scabbard.rotation);
            }
            _scabbard.position -= _body.right * (GivesWay() * (1f - .7f * Seated));
        }

        /// <summary>A thigh that comes up in a run pushes the scabbard aside: there is no room for the skirt between them otherwise.</summary>
        private float GivesWay()
        {
            Vector3 thigh = _knee.position - _hip.position;
            float nearest = ThighRoom;
            for (float s = .04f; s < .26f; s += .03f)
            {
                Vector3 at = _scabbard.position + _scabbard.forward * s, from = at - _hip.position;
                nearest = Mathf.Min(nearest, (from - thigh * Mathf.Clamp01(Vector3.Dot(from, thigh) / thigh.sqrMagnitude)).magnitude);
            }
            float missing = ThighRoom - nearest;
            return missing * missing / (missing + Soft);
        }

        /// <summary>The sword while the scabbard still guides it, seen from the body.</summary>
        public SwordPose Inside(float t)
        {
            float pull = Mathf.InverseLerp(.26f, Free, t);
            float outBy = ThumbPush * Ease(.14f, .24f, t) + (_length + .01f - ThumbPush) * Mathf.Pow(pull, 2f) * (1.45f - .45f * pull);
            // A curved blade can only leave a curved scabbard along the curve.
            Vector3 middle = _scabbard.position + _scabbard.rotation * CurveMiddle;
            Quaternion round = Quaternion.AngleAxis(outBy / CurveRadius * Mathf.Rad2Deg, _scabbard.right);
            // It rides on its back, so that the edge does not touch the wood.
            Vector3 lifted = _scabbard.up * .004f;
            return Local(middle + round * (_scabbard.position - middle) + lifted, round * _scabbard.rotation, Twist(t), 5f * Ease(.1f, .5f, t));
        }

        /// <summary>The free sword on its way round to <paramref name="end"/>.</summary>
        public SwordPose Sweep(float t, in SwordPose end)
        {
            float u = Ease(Free, 1f, t);
            SwordPose beside = new SwordPose(new Vector3(.22f, 1.10f, .48f), new Vector3(-.60f, .10f, .79f), new Vector3(.79f, 0f, .60f), TurnAway * .5f, 4f);
            return SwordPose.Through(Inside(Free), beside, end, u);
        }

        private SwordPose Local(Vector3 position, Quaternion rotation, float twist, float lean) => new SwordPose
        {
            Guard = _body.InverseTransformPoint(position), Rotation = Quaternion.Inverse(_body.rotation) * rotation, Twist = twist, Lean = lean
        };

        public static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    }
}
