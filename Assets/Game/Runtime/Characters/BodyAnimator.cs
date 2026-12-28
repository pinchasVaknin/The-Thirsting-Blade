using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Feeds the Animator with leg movement, and turns the hips into the direction of travel while duelling.</summary>
    [RequireComponent(typeof(Combatant))]
    public sealed class BodyAnimator : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Duel = Animator.StringToHash("Duel");
        private static readonly int PlayRate = Animator.StringToHash("PlayRate");
        private static readonly int Death = Animator.StringToHash("Death");
        private static readonly int Move = Animator.StringToHash("Move");

        [SerializeField] private Animator animator;

        private Combatant _combatant;
        private float _duel;

        /// <summary>How far <see cref="Footwork"/> has taken over the legs from the walking animation: 1 in a duel, 0 when travelling or running.</summary>
        public float Footing { get; private set; }

        /// <summary>He stands to his sword although nobody is there to fight.</summary>
        public bool Planted { get; set; }

        /// <summary>How fast the legs go through their steps; other than 1 only where frames were deleted or added by hand.</summary>
        public float Pace { get; set; } = 1f;
        /// <summary>Metres a second along the way the hips face; negative goes backwards.</summary>
        public float Forward { get; private set; }

        /// <summary>Degrees the hips are turned away from the facing direction; the torso turns back by as much.</summary>
        public float HipYaw { get; private set; }

        private void Awake()
        {
            _combatant = GetComponent<Combatant>();
            _combatant.Fighter.StateChanged += OnStateChanged;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 local = transform.InverseTransformDirection(_combatant.Motor.Velocity);
            float speed = new Vector2(local.x, local.z).magnitude;
            bool duelling = _combatant.SwordDrawn && _combatant.Target != null;

            Footing = Mathf.MoveTowards(Footing, (duelling || Planted) && speed < 2.8f && !_combatant.Fighter.IsOut ? 1f : 0f, dt * 5f);
            float yaw = 0f, rate = 1f;
            // Only someone who runs with an opponent in view turns the hips away; footwork needs no such turn.
            if (duelling && Footing < 1f && speed > .15f)
            {
                yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) > 100f) { yaw -= 180f * Mathf.Sign(yaw); rate = -1f; }
                yaw = Mathf.Clamp(yaw, -55f, 55f); // no waist turns further than this
            }
            HipYaw = Mathf.Lerp(HipYaw, yaw * (1f - Footing), 1f - Mathf.Exp(-8f * dt));
            animator.transform.localRotation = Quaternion.Euler(0f, HipYaw, 0f);

            _duel = Mathf.MoveTowards(_duel, duelling ? 1f : 0f, dt * 4f);
            animator.SetFloat(Duel, _duel);
            animator.SetFloat(Speed, 0f); // only standing still is a recording; walking and running are the Gait
            animator.SetFloat(PlayRate, rate, .06f, dt);
            Forward = speed * rate;
        }

        private void OnStateChanged(CombatState state)
        {
            if (state == CombatState.Dead && TryGetComponent(out SwordAnimator sword) && sword.OnTheGround) return; // he sits already
            if (state == CombatState.Dead) animator.CrossFadeInFixedTime(Death, .15f);
            else if (state == CombatState.Idle && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Death) animator.CrossFadeInFixedTime(Move, .2f);
        }
    }
}
