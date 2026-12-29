using UnityEngine;

namespace Game
{
    /// <summary>One arm that reaches for a handle the way an arm does: hinged elbow, turning forearm, closed fist. Calibrates itself from the T-pose, so any humanoid works.</summary>
    public sealed class ArmRig
    {
        private const float FistForward = .085f;
        private const float FistBack = .028f;
        /// <summary>The strain at which an arm looks for another way to hold on.</summary>
        private const float Stuck = 12f;
        /// <summary>How much an elbow wants to be near the ribs: with one hand on the handle, and with two, where the other arm has a say.</summary>
        private const float TuckedIn = 450f, TuckedInTogether = 90f;
        /// <summary>Half the thickness of a finger, and how far its three joints bend when nothing is in the way.</summary>
        private const float FingerRound = .0075f, ThumbRound = .009f;
        private static readonly float[] MostBend = { 78f, 100f, 68f };
        private const float RollSpeed = 1200f, WristGive = 28f;
        /// <summary>How far collarbone and shoulder blade go along with the arm, degrees: up when it is raised, ahead when it reaches forward and across the chest, back when it is pulled back.</summary>
        private const float CollarUp = 31f, CollarAhead = 20f, CollarAcross = 12f, CollarBack = 10f;
        private const float CollarSpeed = 420f; // degrees per second: a shoulder is heavy, it does not jump when steel stops the hand

        /// <summary>Directions of the three thumb bones around a handle, in the T-pose of the right hand: palm down, fingers to the right.</summary>
        private static readonly Vector3[] ThumbClosed = { new Vector3(.58f, -.68f, .45f), new Vector3(.76f, -.62f, -.12f), new Vector3(.80f, -.28f, -.52f) };

        /// <summary>What the wrist can do, a little inside its real stops.</summary>
        private static readonly JointRange Grip = new JointRange(0, -20f, 20f, -20f, 40f, -60f, 50f), GripLeft = Grip.Mirrored();

        private float _swivel = float.NaN, _swivelSpeed, _turn, _turnSpeed, _roll, _rollSpeed;
        private Place _best;
        private int _probe;
        private Quaternion _give = Quaternion.identity;
        private readonly HumanJoints _joints;
        private readonly BodyShape _trunk;
        private readonly HumanBodyBones _collarJoint, _upperJoint, _lowerJoint, _handJoint;
        private readonly Transform _shoulder, _upper, _lower, _hand;
        private readonly Quaternion _restShoulder, _restUpper, _restLower, _restHand;
        private readonly Quaternion _chest; // the way the chest faces, seen from the bone that carries the collarbone
        private float _drop;
        private Quaternion _lifted;
        private readonly bool _right;
        private readonly Quaternion _fromBend;
        private readonly Quaternion _straightHand;
        private readonly Transform[] _fingers;
        /// <summary>For every finger joint: the axis it bends about and the way to the next joint, both in its own frame, and how far it is bent.</summary>
        private readonly Vector3[] _curl = new Vector3[15], _next = new Vector3[15];
        private readonly Quaternion[] _straight = new Quaternion[15];
        private readonly float[] _bend = new float[15];
        private float _thumb;
        private readonly Quaternion[] _fist, _openHand;

        public ArmRig(Animator animator, bool right, HumanJoints joints)
        {
            _right = right;
            _joints = joints;
            _collarJoint = right ? HumanBodyBones.RightShoulder : HumanBodyBones.LeftShoulder;
            _upperJoint = right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm;
            _lowerJoint = right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm;
            _handJoint = right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand;
            _shoulder = animator.GetBoneTransform(_collarJoint);
            _upper = animator.GetBoneTransform(_upperJoint);
            _lower = animator.GetBoneTransform(_lowerJoint);
            _hand = animator.GetBoneTransform(_handJoint);
            Transform root = animator.transform;
            _trunk = new BodyShape(animator);
            Quaternion toRoot = Quaternion.Inverse(root.rotation);
            if (_shoulder != null)
            {
                _restShoulder = _shoulder.localRotation;
                _chest = Quaternion.Inverse(_shoulder.parent.rotation) * root.rotation;
            }
            _restUpper = toRoot * _upper.rotation;
            _restLower = toRoot * _lower.rotation;
            _restHand = toRoot * _hand.rotation;
            _straightHand = Quaternion.Inverse(_lower.rotation) * _hand.rotation;
            // In the T-pose with palms down the elbow folds the forearm forward: that is its only hinge.
            _fromBend = Quaternion.Inverse(Quaternion.LookRotation(right ? Vector3.right : Vector3.left, right ? Vector3.down : Vector3.up));

            HumanBodyBones first = right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal;
            _fingers = new Transform[15];
            _fist = new Quaternion[15];
            _openHand = new Quaternion[15];
            for (int i = 0; i < 15; i++)
            {
                Transform bone = _fingers[i] = animator.GetBoneTransform(first + i);
                if (bone == null) continue;
                _openHand[i] = bone.localRotation;
                if (i < 3) continue;
                Vector3 axis = root.TransformDirection(Vector3.forward);
                float angle = (i % 3 == 0 ? 62f : 72f) * (right ? -1f : 1f);
                Quaternion curled = Quaternion.AngleAxis(angle, axis) * bone.rotation;
                _fist[i] = Quaternion.Inverse(bone.parent.rotation) * curled;
            }
            CloseThumb(root);
            for (int i = 0; i < 15; i++)
            {
                if (_fingers[i] == null) continue;
                Quaternion toBone = Quaternion.Inverse(_fingers[i].rotation);
                if (i % 3 < 2 && _fingers[i + 1] != null) _next[i] = toBone * (_fingers[i + 1].position - _fingers[i].position);
                else if (i > 0 && _fingers[i - 1] != null) _next[i] = toBone * (_fingers[i].position - _fingers[i - 1].position) * .8f; // to the tip
                // Fingers spread in the T-pose come together when they close, and bend square to the hand.
                Vector3 outwards = root.TransformDirection(right ? Vector3.right : Vector3.left);
                Quaternion together = i < 3 ? Quaternion.identity : Quaternion.FromToRotation(_fingers[i].rotation * _next[i], outwards);
                Quaternion parent = i < 3 || i % 3 == 0 ? _fingers[i].parent.rotation : Quaternion.FromToRotation(_fingers[i - 1].rotation * _next[i - 1], outwards) * _fingers[i - 1].rotation;
                _straight[i] = i < 3 ? _openHand[i] : Quaternion.Inverse(parent) * together * _fingers[i].rotation;
                _curl[i] = Quaternion.Inverse(together * _fingers[i].rotation) * root.TransformDirection(right ? Vector3.back : Vector3.forward);
            }
        }

        /// <summary>The thumb closes from the other side: down past the handle, then over the fingers.</summary>
        private void CloseThumb(Transform root)
        {
            Quaternion parentTurn = Quaternion.identity;
            Vector3 along = Vector3.zero;
            for (int i = 0; i < 3 && _fingers[i] != null; i++)
            {
                Transform bone = _fingers[i], next = i < 2 ? _fingers[i + 1] : null;
                if (next != null) along = next.position - bone.position; // the tip goes on the way the middle joint points
                Vector3 closed = ThumbClosed[i];
                if (!_right) closed.x = -closed.x;
                Quaternion turn = Quaternion.FromToRotation(along, root.TransformDirection(closed));
                _fist[i] = Quaternion.Inverse(parentTurn * bone.parent.rotation) * turn * bone.rotation;
                parentTurn = turn;
            }
        }

        /// <summary>The same; which way the body faces is known by now.</summary>
        public void RelaxShoulder(Vector3 forward, float drop) => RelaxShoulder(drop);

        /// <summary>Lets the shoulder drop to its natural place, whatever the leg animation was recorded with.</summary>
        public void RelaxShoulder(float drop)
        {
            _drop = drop;
            LiftShoulder(_shoulder == null ? Vector3.zero : _shoulder.parent.rotation * _chest * Vector3.down, 1f);
        }

        /// <summary>Hangs the arm along two directions given relative to the body. The palm faces the thigh.</summary>
        public void Hang(Quaternion facing, Vector3 upperDirection, Vector3 lowerDirection, float curl)
        {
            Vector3 hinge = facing * Vector3.Cross(upperDirection, lowerDirection);
            Quaternion lower = Bent(facing * lowerDirection, hinge);
            LiftShoulder(facing * upperDirection, 1f);
            _upper.rotation = Bent(facing * upperDirection, hinge) * _restUpper;
            _joints.Limit(_upperJoint);
            _lower.rotation = lower * _restLower;
            _joints.Limit(_lowerJoint);
            _hand.rotation = _lower.rotation * _straightHand;
            Curl(curl);
        }

        /// <summary>
        /// Puts the fist around the point <paramref name="grip"/> of a handle running along <paramref name="handle"/>.
        /// The elbow may swing around the line from shoulder to hand and the fist may roll on the handle. The arm starts from
        /// how it is and moves to where shoulder, forearm and wrist have it easiest, so it never leaps from one answer to another.
        /// </summary>
        /// <param name="edge">Where the blade cuts, square to the handle: the mark from which the roll of the fist is counted.</param>
        /// <param name="dt">Time since the last call; negative takes the final position at once.</param>
        /// <param name="closed">How far the fingers close.</param>
        /// <param name="thing">What is held: its thickness, and whether it stays where it is while the arm adapts.</param>
        public void Hold(Vector3 grip, Vector3 handle, Vector3 edge, Vector3 elbowHint, float weight, float dt = -1f, float closed = 1f, Thing thing = default)
        {
            if (weight <= 0f) { _swivel = float.NaN; return; }
            bool fresh = dt < 0f || float.IsNaN(_swivel);
            var reach = new Reaching { Grip = grip, Handle = handle, Edge = edge, Usual = elbowHint, Roll = thing.Roll, Firm = thing.Firm };
            LiftShoulder(grip - _upper.position, weight);
            if (fresh) { _best = Search(reach); _swivel = _best.Swivel; _roll = _best.Roll; }
            // The shoulder goes with the upper arm, and the arm starts from the shoulder; two rounds settle it.
            for (int round = 0; round < 2; round++) LiftShoulder(Reach(reach, _swivel, _roll).Elbow - _upper.position, weight);
            if (_shoulder != null)
            {
                if (!fresh) _shoulder.localRotation = Quaternion.RotateTowards(_lifted, _shoulder.localRotation, CollarSpeed * dt);
                _lifted = _shoulder.localRotation;
            }
            _best = Improve(reach, _best);
            if (!fresh) _best = LookElsewhere(reach, _best);
            if (fresh) { _swivel = _best.Swivel; _roll = _best.Roll; _swivelSpeed = _rollSpeed = 0f; }
            else if (dt > 0f)
            {
                _swivel = Mathf.SmoothDamp(_swivel, _best.Swivel, ref _swivelSpeed, .05f, 900f, dt);
                _roll = Mathf.DeltaAngle(0f, Mathf.SmoothDampAngle(_roll, _best.Roll, ref _rollSpeed, .04f, RollSpeed, dt));
            }

            Hand arm = Reach(reach, _swivel, _roll);
            // A forearm turns fast, but not from one side to the other within a single frame.
            if (fresh) { _turn = arm.Turn; _turnSpeed = 0f; }
            else if (dt > 0f) _turn = Mathf.SmoothDamp(_turn, arm.Turn, ref _turnSpeed, .012f, 2600f, dt);
            _upper.rotation = Quaternion.Slerp(_upper.rotation, arm.Upper * _restUpper, weight);
            _joints.Limit(_upperJoint);
            // A real forearm turns along its whole length; without this the wrist alone takes the twist and collapses.
            _lower.rotation = Quaternion.Slerp(_lower.rotation, arm.Lower * Quaternion.AngleAxis(_turn, Vector3.right) * _restLower, weight);
            _joints.Limit(_lowerJoint);
            _hand.rotation = Quaternion.Slerp(_hand.rotation, arm.Fist * _restHand, weight);
            _joints.Limit(_handJoint);
            // The stop of the wrist gives a little: it takes hold within a few frames, never in a single one.
            Quaternion stopped = Quaternion.Inverse(arm.Fist * _restHand) * _hand.rotation;
            _give = fresh ? stopped : dt > 0f ? Quaternion.Slerp(_give, stopped, 1f - Mathf.Exp(-WristGive * dt)) : _give;
            if (weight >= 1f) _hand.rotation = arm.Fist * _restHand * _give;
            Slip = _hand.rotation * Quaternion.Inverse(arm.Fist * _restHand);
            Fist = _hand.position + Slip * (grip - arm.Wrist);
            if (thing.Firm > 0f && weight >= 1f) StayOn(grip, arm, thing.Firm);
            // A thing that goes with the hand lies in the fist; one that is fixed lies where it is.
            Quaternion slip = Quaternion.Slerp(Slip, Quaternion.identity, thing.Firm);
            Close(Vector3.Lerp(Fist, grip, thing.Firm), slip * handle, slip * edge, thing.Half == Vector2.zero ? new Vector2(.012f, .016f) : thing.Half, closed, weight, fresh ? -1f : dt);
        }

        /// <summary>The wrist came to its stop and turned the fist off the thing. The arm gives way instead, until the thing is in the fist again.</summary>
        private void StayOn(Vector3 grip, in Hand arm, float share)
        {
            Quaternion turn = _hand.rotation;
            for (int round = 0; round < 3; round++)
            {
                Vector3 wrist = _hand.position + (grip - Fist) * share, elbow = _lower.position, shoulder = _upper.position;
                Vector3 joint = TwoBone.Joint(shoulder, elbow, _hand.position, wrist, elbow - (shoulder + wrist) * .5f, out Vector3 end);
                _upper.rotation = Quaternion.FromToRotation(elbow - shoulder, joint - shoulder) * _upper.rotation;
                _lower.rotation = Quaternion.FromToRotation(_hand.position - _lower.position, end - _lower.position) * _lower.rotation;
                _hand.rotation = turn;
                Slip = _hand.rotation * Quaternion.Inverse(arm.Fist * _restHand);
                Fist = _hand.position + Slip * (grip - arm.Wrist);
            }
        }

        /// <summary>
        /// Closes the hand as a hand closes: joint after joint, each finger bends until it lies on what is held, whatever its thickness.
        /// </summary>
        private void Close(Vector3 grip, Vector3 handle, Vector3 edge, Vector2 half, float closed, float weight, float dt)
        {
            Vector3 side = Vector3.Cross(handle, edge).normalized;
            Vector3 over = edge / (half.y + FingerRound), beside = side / (half.x + FingerRound);
            float quick = dt < 0f ? 1f : 1f - Mathf.Exp(-22f * dt);
            for (int finger = 3; finger < 15; finger += 3)
            {
                if (_fingers[finger] == null) continue;
                Quaternion turn = _hand.rotation;
                Vector3 at = _fingers[finger].position;
                for (int i = finger; i < finger + 3 && _fingers[i] != null; i++)
                {
                    Quaternion open = turn * _straight[i];
                    float bend = 0f, most = MostBend[i - finger];
                    while (bend < most && !Touches(at, open * Quaternion.AngleAxis(bend, _curl[i]) * _next[i], grip, over, beside)) bend += 4f;
                    bend = Mathf.Clamp(bend - 2f, 0f, most);
                    _bend[i] = Mathf.Lerp(_bend[i], bend, quick);
                    turn = open * Quaternion.AngleAxis(_bend[i], _curl[i]);
                    at += turn * _next[i];
                    _fingers[i].localRotation = Quaternion.Slerp(_fingers[i].localRotation, Quaternion.Slerp(_openHand[i], _straight[i], closed) * Quaternion.AngleAxis(_bend[i] * closed, _curl[i]), weight);
                }
            }

            if (_fingers[0] == null) return;
            over = edge / (half.y + ThumbRound);
            beside = side / (half.x + ThumbRound);
            float thumb = .3f;
            for (; thumb < 1.15f; thumb += .05f)
            {
                Quaternion turn = _hand.rotation;
                Vector3 at = _fingers[0].position;
                bool touches = false;
                for (int i = 0; i < 3 && _fingers[i] != null; i++)
                {
                    turn *= Quaternion.SlerpUnclamped(_openHand[i], _fist[i], thumb);
                    touches |= i > 0 && Touches(at, turn * _next[i], grip, over, beside);
                    at += turn * _next[i];
                }
                if (touches) break;
            }
            _thumb = Mathf.Lerp(_thumb, thumb, quick);
            for (int i = 0; i < 3 && _fingers[i] != null; i++)
                _fingers[i].localRotation = Quaternion.Slerp(_fingers[i].localRotation, Quaternion.SlerpUnclamped(_openHand[i], _fist[i], _thumb * closed), weight);
        }

        /// <summary>How the fingers bend under something thin and flat, joint by joint.</summary>
        private static readonly float[] UnderIt = { 26f, 12f, 6f };
        private float _flatThick = -1f, _thumbTip;
        private Quaternion _thumbRoot;
        private Pose _flat; // seen from the hand

        /// <summary>
        /// Something thin and flat lies on the four fingers and the thumb comes down on it, as one holds a book or the sole of a sandal. To be called after the body is posed.
        /// </summary>
        /// <param name="thick">From the side the fingers touch to the one under the thumb, metres.</param>
        /// <param name="weight">0 a hand half closed, 1 the grip.</param>
        /// <returns>Where the side on the fingers lies: its middle between them, up from the fingers to the thumb, ahead to where the thumb is.</returns>
        public Pose HoldFlat(float thick, float weight)
        {
            float size = _hand.lossyScale.y;
            for (int i = 3; i < 15; i++)
                if (_fingers[i] != null) _fingers[i].localRotation = Quaternion.Slerp(Quaternion.Slerp(_openHand[i], _fist[i], .5f), _straight[i] * Quaternion.AngleAxis(UnderIt[i % 3], _curl[i]), weight);
            if (_fingers[0] == null) return new Pose(_hand.position, _hand.rotation);
            if (_flatThick != thick) { _flatThick = thick; LayOnFingers(thick, size); }
            for (int i = 0; i < 3 && _fingers[i] != null; i++)
                _fingers[i].localRotation = Quaternion.Slerp(Quaternion.Slerp(_openHand[i], _fist[i], .5f), i == 0 ? _thumbRoot : Quaternion.Slerp(_openHand[i], _fist[i], _thumbTip), weight);
            return new Pose(_hand.TransformPoint(_flat.position), _hand.rotation * _flat.rotation);
        }

        /// <summary>Found once: seen from the hand it is always the same.</summary>
        private void LayOnFingers(float thick, float size)
        {
            Vector3 along = Vector3.zero, middle = Vector3.zero;
            var ends = new Vector3[12];
            for (int finger = 0; finger < 4; finger++)
            {
                Quaternion turn = _hand.rotation;
                Vector3 at = _fingers[3 + finger * 3].position;
                for (int k = 0; k < 3; k++)
                {
                    int i = 3 + finger * 3 + k;
                    turn *= _straight[i] * Quaternion.AngleAxis(UnderIt[k], _curl[i]);
                    if (k == 1) { along += (turn * _next[i]).normalized; middle += (at + turn * _next[i] * .5f) * .25f; }
                    at += turn * _next[i];
                    ends[finger * 3 + k] = at;
                }
            }
            along.Normalize();
            Vector3 ahead = Vector3.ProjectOnPlane(ends[0] - ends[9], along).normalized, up = Vector3.Cross(_right ? along : ahead, _right ? ahead : along); // the thumb is beside the index finger
            float over = float.MinValue;
            foreach (Vector3 end in ends) over = Mathf.Max(over, Vector3.Dot(end - middle, up));
            for (int finger = 3; finger < 15; finger += 3) over = Mathf.Max(over, Vector3.Dot(_fingers[finger].position - middle, up)); // the knuckles stand up too
            middle += up * (over + FingerRound * size);
            _flat = new Pose(_hand.InverseTransformPoint(middle), Quaternion.Inverse(_hand.rotation) * Quaternion.LookRotation(ahead, up));

            Vector3 wanted = middle + (ahead * .026f + along * .012f) * size + up * (thick + ThumbRound * size);
            float best = float.MaxValue, aside = 0f, down = 0f, tip = .5f;
            for (float step = 15f; step > 1f; step *= .5f)
            {
                (float fromAside, float fromDown, float fromTip) = (aside, down, tip);
                int far = step > 10f ? 3 : 1;
                for (int a = -far; a <= far; a++)
                for (int d = -far; d <= far; d++)
                for (int t = -far; t <= far; t++)
                {
                    float tryAside = fromAside + a * step, tryDown = fromDown + d * step, tryTip = Mathf.Clamp(fromTip + t * step / 90f, 0f, 1f);
                    Quaternion turn = Quaternion.AngleAxis(tryAside, up) * Quaternion.AngleAxis(tryDown, ahead) * _hand.rotation * _openHand[0];
                    Vector3 at = _fingers[0].position + turn * _next[0];
                    float sunk = 0f;
                    for (int i = 1; i < 3 && _fingers[i] != null; i++)
                    {
                        turn *= Quaternion.Slerp(_openHand[i], _fist[i], tryTip);
                        at += turn * _next[i];
                        if (i == 2 || Vector3.Dot(at - middle, along) > -.034f * size) sunk = Mathf.Max(sunk, thick + ThumbRound * size - Vector3.Dot(at - middle, up));
                    }
                    float off = (at - wanted).sqrMagnitude + 9f * sunk * sunk + 2e-9f * (tryAside * tryAside + tryDown * tryDown);
                    if (off < best) (best, aside, down, tip) = (off, tryAside, tryDown, tryTip);
                }
            }
            _thumbRoot = Quaternion.Inverse(_hand.rotation) * Quaternion.AngleAxis(aside, up) * Quaternion.AngleAxis(down, ahead) * _hand.rotation * _openHand[0];
            _thumbTip = tip;
            ThumbTurned = new Vector3(aside, down, tip);
        }

        /// <summary>For the tests: how far the root of the thumb is turned from the open hand, degrees, and how far its tip is bent.</summary>
        public Vector3 ThumbTurned { get; private set; }

        /// <summary>Whether a piece of a finger is in the oval of the thing that is held.</summary>
        private static bool Touches(Vector3 from, Vector3 along, Vector3 grip, Vector3 over, Vector3 beside)
        {
            for (int i = 1; i <= 4; i++)
            {
                Vector3 off = from + along * (i * .25f) - grip;
                float a = Vector3.Dot(off, over), b = Vector3.Dot(off, beside);
                if (a * a + b * b < 1f) return true;
            }
            return false;
        }

        /// <summary>What a hand holds.</summary>
        public struct Thing
        {
            /// <summary>Half its thickness, metres: from side to side, and from edge to back.</summary>
            public Vector2 Half;
            /// <summary>1 when it stays where it is and the arm must follow; 0 when it goes with the hand.</summary>
            public float Firm;
            /// <summary>How the fist lies on it, degrees from the edge; counts as far as it is firm. NaN when any way will do.</summary>
            public float Roll;
        }

        /// <summary>After <see cref="Hold"/>: where the middle of the closed fist really is, and how far it is turned from what the handle asked for.</summary>
        public Vector3 Fist { get; private set; }
        public Quaternion Slip { get; private set; } = Quaternion.identity;

        /// <summary>1 while both hands hold the same handle.</summary>
        public float Together { get; set; } = 1f;

        private struct Reaching { public Vector3 Grip, Handle, Edge, Usual; public float Roll, Firm; }

        /// <summary>One of the many ways to hold the same handle: how far the elbow swings out and the fist rolls, degrees.</summary>
        private struct Place { public float Swivel, Roll, Strain; }

        /// <summary>Looks everywhere. Only for an arm that comes from nowhere.</summary>
        private Place Search(in Reaching reach)
        {
            var best = new Place { Strain = float.MaxValue };
            for (float swivel = -120f; swivel <= 120f; swivel += 20f)
                for (float roll = -180f; roll < 180f; roll += 20f) Try(reach, swivel, roll, ref best);
            return Improve(reach, best);
        }

        /// <summary>Goes downhill from where the arm is, in ever smaller steps.</summary>
        private Place Improve(in Reaching reach, Place best)
        {
            best.Strain = Reach(reach, best.Swivel, best.Roll).Strain;
            for (float step = 12f; step > 1f; step *= .5f)
            {
                Place from = best;
                Try(reach, from.Swivel + step, from.Roll, ref best);
                Try(reach, from.Swivel - step, from.Roll, ref best);
                Try(reach, best.Swivel, from.Roll + step, ref best);
                Try(reach, best.Swivel, from.Roll - step, ref best);
            }
            return best;
        }

        /// <summary>Tries a few far places each frame, and changes to one of them only when the arm is really stuck where it is.</summary>
        private Place LookElsewhere(in Reaching reach, Place best)
        {
            if (best.Strain < Stuck) return best;
            var other = new Place { Strain = best.Strain - Stuck * .7f };
            for (int i = 0; i < 12; i++)
            {
                _probe = (_probe + 7) % 108;
                Try(reach, _best.Swivel + (_probe % 9 - 4) * 25f, _best.Roll + _probe / 9 * 30f, ref other);
            }
            return other.Roll == 0f && other.Swivel == 0f ? best : other;
        }

        private void Try(in Reaching reach, float swivel, float roll, ref Place best)
        {
            if (Mathf.Abs(swivel) > 130f) return;
            float strain = Reach(reach, swivel, roll).Strain;
            if (strain < best.Strain) best = new Place { Swivel = swivel, Roll = Mathf.DeltaAngle(0f, roll), Strain = strain };
        }

        /// <summary>One way to reach the handle: turns of the bones from the T-pose, and how uncomfortable it is.</summary>
        private struct Hand
        {
            public Quaternion Upper, Lower, Fist;
            public Vector3 Wrist, Elbow;
            public float Turn, Strain;
        }

        private Hand Reach(in Reaching reach, float swivel, float roll)
        {
            Vector3 grip = reach.Grip, handle = reach.Handle, usual = reach.Usual;
            Vector3 fingers = Quaternion.AngleAxis(roll, handle) * reach.Edge;
            Vector3 shoulder = _upper.position;
            Vector3 wrist = grip - (grip - shoulder).normalized * FistForward;
            Vector3 elbow = default, forearm = default, hinge = default;
            var arm = new Hand();
            // The wrist's place depends on the fist and the fist on the forearm; three rounds settle it.
            for (int round = 0; round < 3; round++)
            {
                Vector3 line = (wrist - shoulder).normalized;
                Vector3 hint = Quaternion.AngleAxis(swivel, line) * Vector3.ProjectOnPlane(usual, line).normalized;
                elbow = TwoBone.Joint(shoulder, _lower.position, _hand.position, wrist, hint, out Vector3 end);
                forearm = (end - elbow).normalized;
                hinge = Vector3.Cross(hint, line);
                if (round == 2) break;

                // A handle does not lie square in the palm but diagonally across it; this is what keeps a swordsman's wrists straight.
                float along = Vector3.Dot(forearm, handle);
                float slant = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(along, -1f, 1f)) * .65f, -.25f, .80f);
                float cos = Mathf.Cos(slant), sin = Mathf.Sin(slant);
                Vector3 across = handle * cos - fingers * sin, palm = fingers * cos + handle * sin;
                Vector3 back = Vector3.Cross(across, _right ? palm : -palm);
                arm.Fist = Quaternion.LookRotation(across, back);
                wrist = grip - palm * FistForward + back * FistBack;
            }
            arm.Wrist = wrist;
            arm.Elbow = elbow;
            arm.Upper = Bent(elbow - shoulder, hinge);
            arm.Lower = Bent(forearm, hinge);
            Quaternion bent = Quaternion.Inverse(arm.Lower) * arm.Fist;
            // First the forearm turns, then the wrist bends in the frame this leaves it in.
            float turn = JointRange.Twist(bent);
            arm.Turn = turn * .88f;
            (_right ? Grip : GripLeft).Clamp(Quaternion.AngleAxis(-arm.Turn, Vector3.right) * bent, out float wristStrain);
            // Between the stops nothing hurts, but the middle is easier than the ends; this gives every pose one best place.
            float bendOfWrist = Quaternion.Angle(Quaternion.AngleAxis(turn, Vector3.right), bent), comfort = bendOfWrist * bendOfWrist / 1800f + arm.Turn * arm.Turn / 8000f;
            float turnStrain = Mathf.Max(0f, Mathf.Abs(arm.Turn) - 80f);
            float shoulderStrain = _joints.Excess(_upperJoint, arm.Upper * _restUpper);
            // Elbows belong near the ribs; they go out only when the hands need it.
            float wide = Mathf.Max(0f, _trunk.Aside(elbow - shoulder) * (_right ? 1f : -1f) - .03f);
            float raised = Mathf.Max(0f, elbow.y - shoulder.y);
            arm.Strain = wristStrain * wristStrain / 100f + turnStrain * turnStrain / 100f + shoulderStrain * shoulderStrain / 100f + raised * 2f + _trunk.Inside(elbow, wrist) * 6f + wide * wide * Mathf.Lerp(TuckedIn, TuckedInTogether, Together) + swivel * swivel / 5000f + comfort;
            float rolled = Mathf.DeltaAngle(roll, reach.Roll);
            if (!float.IsNaN(reach.Roll)) arm.Strain += reach.Firm * rolled * rolled / 60f;
            return arm;
        }

        /// <summary>The turn from the T-pose that points a bone along a direction with the elbow's hinge on the given axis.</summary>
        private Quaternion Bent(Vector3 direction, Vector3 hinge) => Quaternion.LookRotation(direction, hinge) * _fromBend;

        private void Curl(float weight)
        {
            for (int i = 0; i < _fingers.Length; i++)
                if (_fingers[i] != null) _fingers[i].localRotation = Quaternion.Slerp(_openHand[i], _fist[i], weight);
        }

        /// <summary>
        /// Collarbone and shoulder blade go with the arm: they carry a good part of every movement of it, a third of raising it. An arm that is raised without them stands
        /// in the shoulder like the leg of a roast chicken.
        /// </summary>
        /// <param name="arm">Where the upper arm points.</param>
        private void LiftShoulder(Vector3 arm, float weight)
        {
            if (_shoulder == null || arm == Vector3.zero) return;
            Quaternion chest = _shoulder.parent.rotation * _chest;
            Vector3 way = Quaternion.Inverse(chest) * arm.normalized;
            float side = _right ? 1f : -1f, raised = Mathf.Acos(Mathf.Clamp(-way.y, -1f, 1f)) * Mathf.Rad2Deg;
            float up = CollarUp * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 160f, raised)) - _drop;
            float ahead = CollarAhead * Mathf.Max(0f, way.z) - CollarBack * Mathf.Max(0f, -way.z) + CollarAcross * Mathf.Max(0f, -way.x * side);
            Quaternion lifted = chest * Quaternion.Euler(0f, -side * ahead, 0f) * Quaternion.Euler(0f, 0f, side * up) * Quaternion.Inverse(chest) * _shoulder.parent.rotation * _restShoulder;
            _shoulder.rotation = Quaternion.Slerp(_shoulder.rotation, lifted, weight);
            _joints.Limit(_collarJoint);
        }
    }
}
