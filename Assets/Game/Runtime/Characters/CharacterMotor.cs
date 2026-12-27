using UnityEngine;

namespace Game
{
    /// <summary>Moves a body over the ground. It is told where to go; it never decides.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        private const float Gravity = -20f;

        [SerializeField] private float acceleration = 14f;
        [SerializeField] private float turnSpeed = 620f;

        private CharacterController _controller;
        private Vector3 _wanted;
        private Vector3 _push, _pushed;
        private float _fall;
        private Vector3 _facing;

        /// <summary>Ground velocity actually achieved, metres per second.</summary>
        public Vector3 Velocity { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _facing = transform.forward;
        }

        public void Move(Vector3 velocity) => _wanted = Vector3.ProjectOnPlane(velocity, Vector3.up);

        public void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > .0001f) _facing = direction.normalized;
        }

        /// <summary>A burst that fades out: lunges, dodges, knock-back.</summary>
        public void Push(Vector3 velocity) => _push = velocity;

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _facing = rotation * Vector3.forward;
            Velocity = _wanted = _push = _pushed = Vector3.zero;
            _fall = 0f;
        }

        public void SetSolid(bool solid) => _controller.enabled = solid;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!_controller.enabled || dt <= 0f) return;

            Velocity = Vector3.MoveTowards(Velocity, _wanted, acceleration * dt);
            _push *= Mathf.Exp(-7f * dt);
            _pushed = Vector3.Lerp(_pushed, _push, 1f - Mathf.Exp(-24f * dt)); // a body takes a moment to be moved
            _fall = _controller.isGrounded && _fall < 0f ? -2f : _fall + Gravity * dt;
            _controller.Move((Velocity + _pushed + Vector3.up * _fall) * dt);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(_facing), turnSpeed * dt);
        }
    }
}
