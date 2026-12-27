using UnityEngine;

namespace Game
{
    /// <summary>
    /// Carries the sword from one movement into the next without a jump. A new movement takes over at once,
    /// but the place and the speed the sword still had fade out like a swinging weight.
    /// </summary>
    public sealed class PoseMotion
    {
        private struct Change
        {
            public Vector3 Guard, Turn; // metres, radians about an axis
            public Vector2 Body;        // twist and lean, degrees
            public Vector3 Arm;         // free hand, where the free arm is, step of the hips
        }

        private Change _left, _leftSpeed, _speed;

        public SwordPose Value { get; private set; }

        public void Reset(in SwordPose pose)
        {
            Value = pose;
            _left = _leftSpeed = _speed = default;
        }

        /// <summary>Follows a pose exactly, as a sword does inside its scabbard, and remembers how fast it goes.</summary>
        public void Track(in SwordPose pose, float dt)
        {
            if (dt <= 0f) return;
            _speed = Scale(Between(Value, pose), 1f / dt);
            Value = pose;
            _left = _leftSpeed = default;
        }

        /// <summary>Steel met steel: what is left of the speed.</summary>
        public void Stop(float keep) => _speed = Scale(_speed, keep);

        /// <param name="takeOver">The goal has jumped: start again from where the sword is and how it moves.</param>
        /// <param name="stiffness">How quickly the old movement fades; after 4 / stiffness seconds nearly nothing is left.</param>
        public void Move(in SwordPose goal, bool takeOver, float stiffness, float dt)
        {
            if (dt <= 0f) return;
            if (takeOver) { _left = Between(goal, Value); _leftSpeed = _speed; }
            float fade = Mathf.Exp(-stiffness * dt);
            Settle(ref _left.Guard, ref _leftSpeed.Guard, stiffness, fade, dt);
            Settle(ref _left.Turn, ref _leftSpeed.Turn, stiffness, fade, dt);
            Vector3 body = _left.Body, bodySpeed = _leftSpeed.Body;
            Settle(ref body, ref bodySpeed, stiffness, fade, dt);
            _left.Body = body;
            _leftSpeed.Body = bodySpeed;
            Settle(ref _left.Arm, ref _leftSpeed.Arm, stiffness, fade, dt);

            float radians = _left.Turn.magnitude;
            var next = new SwordPose
            {
                Guard = goal.Guard + _left.Guard,
                Rotation = radians < 1e-5f ? goal.Rotation : Quaternion.AngleAxis(radians * Mathf.Rad2Deg, _left.Turn / radians) * goal.Rotation,
                Twist = goal.Twist + _left.Body.x,
                Lean = goal.Lean + _left.Body.y,
                Free = goal.Free + _left.Arm.x, Arm = goal.Arm + _left.Arm.y, Step = goal.Step + _left.Arm.z
            };
            _speed = Scale(Between(Value, next), 1f / dt);
            Value = next;
        }

        // A critically damped spring, solved exactly, so it behaves the same at every frame rate.
        private static void Settle(ref Vector3 x, ref Vector3 v, float stiffness, float fade, float dt)
        {
            Vector3 pull = v + x * stiffness;
            x = (x + pull * dt) * fade;
            v = (v - pull * (stiffness * dt)) * fade;
        }

        private static Change Between(in SwordPose from, in SwordPose to)
        {
            Quaternion turn = to.Rotation * Quaternion.Inverse(from.Rotation);
            if (turn.w < 0f) turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
            var axis = new Vector3(turn.x, turn.y, turn.z);
            float sine = axis.magnitude;
            return new Change
            {
                Guard = to.Guard - from.Guard,
                Turn = sine < 1e-6f ? Vector3.zero : axis * (2f * Mathf.Atan2(sine, turn.w) / sine),
                Body = new Vector2(to.Twist - from.Twist, to.Lean - from.Lean),
                Arm = new Vector3(to.Free - from.Free, to.Arm - from.Arm, to.Step - from.Step)
            };
        }

        private static Change Scale(in Change c, float by) => new Change { Guard = c.Guard * by, Turn = c.Turn * by, Body = c.Body * by, Arm = c.Arm * by };
    }
}
