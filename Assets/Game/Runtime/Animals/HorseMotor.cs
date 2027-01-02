using UnityEngine;

namespace Game
{
    /// <summary>Takes a horse over the ground: it gathers speed, brakes and turns only as a horse can. Whoever leads it says how fast and where to.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class HorseMotor : MonoBehaviour
    {
        [SerializeField] private HorseDefinition definition;

        private float _wantedSpeed, _wantedTurn, _gain, _turn;

        public HorseDefinition Definition => definition;
        /// <summary>Metres a second ahead, and what it gains in a second.</summary>
        public float Speed { get; private set; }
        public float Gain => _gain;
        /// <summary>Radians a second, to the right.</summary>
        public float Turn => _turn;

        /// <summary>Faster it must not be, whatever is wanted: something stands in the way. For that it brakes harder.</summary>
        public float Most { get; set; } = float.MaxValue;

        /// <summary>The reins are pulled: it stops sooner than by itself.</summary>
        public bool Firm { get; set; }

        /// <param name="speed">Metres a second.</param>
        /// <param name="turn">Degrees a second to the right.</param>
        public void Want(float speed, float turn) => (_wantedSpeed, _wantedTurn) = (Mathf.Max(0f, speed), turn);

        /// <summary>A leap or a fall has taken it out of its own legs: so fast it goes now, whatever it wanted.</summary>
        public void Launch(float speed) => (Speed, _gain) = (Mathf.Max(0f, speed), 0f);

        private float _falls;

        /// <summary>Puts it somewhere, standing.</summary>
        public void Place(Vector3 at, float yaw)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Speed = _gain = _turn = _wantedSpeed = _wantedTurn = 0f;
            if (HorseGround.At(at, out Vector3 ground, out _)) transform.position = ground;
        }

        private void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            float asked = Mathf.Min(_wantedSpeed, Most), gap = asked - Speed, brakes = definition.brakes * (Most < Speed - .1f ? 1.6f : Firm ? 1.35f : 1f);
            // The push swells and fades, it does not switch on: a horse leans into it first.
            float most = Mathf.Lerp(definition.startsWith, definition.gathers, Speed / 4f), wanted = Mathf.Clamp(gap * 2.2f, -brakes, most);
            _gain = Mathf.MoveTowards(_gain, wanted, dt * (Most < Speed ? 22f : 9f));
            float next = Speed + _gain * dt;
            if (asked <= .02f && next < .03f) { next = 0f; _gain = 0f; }
            Speed = Mathf.Max(0f, next);

            float limit = Mathf.Min(definition.turns, definition.grip / Mathf.Max(.5f, Speed) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float turn = Mathf.Clamp(_wantedTurn * Mathf.Deg2Rad, -limit, limit);
            _turn = Mathf.Lerp(_turn, turn, 1f - Mathf.Exp(-dt * 3.5f));
            if (Mathf.Abs(_turn) < .002f && turn == 0f) _turn = 0f;

            Quaternion half = Quaternion.AngleAxis(_turn * dt * .5f * Mathf.Rad2Deg, Vector3.up);
            Vector3 at = transform.position + half * transform.forward * (Speed * dt);
            if (HorseGround.At(at, out Vector3 ground, out _) && ground.y > at.y - .7f) (at.y, _falls) = (ground.y, 0f);
            else if (HorseGround.Under(at, out ground))
            {
                _falls += 9.8f * dt;
                at.y = Mathf.Max(ground.y, at.y - _falls * dt);
            }
            transform.SetPositionAndRotation(at, half * half * transform.rotation);
        }
    }

    /// <summary>What a hoof can stand on.</summary>
    public static class HorseGround
    {
        private const float Above = 1.2f, Below = 1.5f, Steps = .6f, Deep = 14f;

        public static bool At(Vector3 near, out Vector3 point, out Vector3 normal)
        {
            if (Physics.Raycast(near + Vector3.up * Above, Vector3.down, out RaycastHit hit, Above + Below, Layers.Scenery, QueryTriggerInteraction.Ignore))
            {
                // A deck or a rail over its back is no ground: under a bridge it would be lifted up onto it.
                if (hit.point.y > near.y + Steps && !(hit.collider is TerrainCollider) && Physics.Raycast(near + Vector3.up * Steps, Vector3.down, out RaycastHit under, Steps + Below, Layers.Scenery, QueryTriggerInteraction.Ignore)) hit = under;
                (point, normal) = (hit.point, hit.normal);
                return true;
            }
            (point, normal) = (near, Vector3.up);
            return false;
        }

        /// <summary>Nothing under it for a long way: it has come over an edge. Where it will land.</summary>
        public static bool Under(Vector3 near, out Vector3 point)
        {
            bool is_ = Physics.Raycast(near + Vector3.up * .3f, Vector3.down, out RaycastHit hit, Deep, Layers.Scenery, QueryTriggerInteraction.Ignore);
            point = is_ ? hit.point : near;
            return is_;
        }
    }
}
