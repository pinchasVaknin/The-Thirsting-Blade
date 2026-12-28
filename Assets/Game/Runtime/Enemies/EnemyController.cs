using System;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>An armed wanderer: walks a route, warns off strangers, and duels if pressed. All tuning lives in its definition.</summary>
    [RequireComponent(typeof(Combatant))]
    public sealed class EnemyController : MonoBehaviour
    {
        private const float RepathTime = .4f;
        private const float RestTime = 3f;
        private const float ReturnDistance = 45f;

        [SerializeField] private Transform[] route;

        private Combatant _self;
        private Combatant _player;
        private Awareness _awareness;
        private DuelBrain _brain;
        private NavMeshPath _path;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private int _stop;
        private float _rest;
        private float _repath;

        /// <summary>An enemy has just decided to fight.</summary>
        public static event Action<Combatant, Combatant> DuelStarted;

        public Awareness Awareness => _awareness;

        /// <summary>The story speaks for him: he stands before the player and does not fight until <see cref="Challenge"/>.</summary>
        public bool Waits { get; set; }
        /// <summary>Killed once, he stays dead.</summary>
        public bool StaysDead { get; set; }
        /// <summary>Cut at while he waits.</summary>
        public event Action Attacked;

        /// <summary>The fight is broken off.</summary>
        public void StandDown()
        {
            Waits = true;
            _awareness.Forget();
        }

        public void Challenge()
        {
            Waits = false;
            if (_player == null) FindPlayer();
            _awareness.Provoke();
        }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => DuelStarted = null;

        private void Awake()
        {
            _self = GetComponent<Combatant>();
            _awareness = new Awareness(_self.Definition.ToAwarenessSpec());
            _brain = new DuelBrain(_self.Definition.ToDuelStyle(), GetInstanceID() ^ Environment.TickCount);
            _path = new NavMeshPath();
            _home = transform.position;
            _homeRotation = transform.rotation;
            _awareness.Changed += OnAwarenessChanged;
            _self.Fighter.StrikeReceived += (outcome, contact) => { if (Waits) Attacked?.Invoke(); else _awareness.Provoke(); };
        }

        private void Update()
        {
            if (_player == null && !FindPlayer()) return;
            float distance = _self.DistanceTo(_player);
            if (_self.Fighter.IsDead) { if (distance > ReturnDistance) ResetToHome(); return; }
            if (Waits) { StandBefore(distance); return; }

            if (_player.Fighter.IsDead) _awareness.Forget();
            else _awareness.Tick(Time.deltaTime, distance, CanSeePlayer());

            switch (_awareness.Level)
            {
                case AlertLevel.Calm: Patrol(); break;
                case AlertLevel.Warning: Warn(distance); break;
                case AlertLevel.Hostile: Duel(distance); break;
            }
        }

        /// <summary>Alive, calm and back at its post.</summary>
        public void ResetToHome()
        {
            if (StaysDead && _self.Fighter.IsDead) return;
            _self.Motor.SetSolid(true);
            _self.Motor.Teleport(_home, _homeRotation);
            _self.Fighter.Revive();
            _self.SwordDrawn = false;
            _awareness.Forget();
            GetComponent<SwordAnimator>().Recover();
        }

        /// <summary>Faces the player and goes a few steps after him, but never leaves his ground.</summary>
        private void StandBefore(float distance)
        {
            const float room = 4.6f, ground = 4.2f, follows = 18f;
            _self.Fighter.LowerGuard();
            _self.SwordDrawn = false;
            Vector3 to = _player.transform.position - transform.position, home = _home - transform.position;
            to.y = home.y = 0f;
            Vector3 way = distance > follows ? home : distance > room && (home.magnitude < ground || Vector3.Dot(home, to) > 0f) ? to : Vector3.zero;
            if (way.magnitude < .5f) way = Vector3.zero;
            _self.Motor.Move(way.normalized * (_self.Definition.walkSpeed * .7f));
            _self.Motor.Face(distance > follows && way != Vector3.zero ? way : to);
        }

        private void Patrol()
        {
            _self.Fighter.LowerGuard();
            _self.SwordDrawn = false;
            if (route == null || route.Length == 0 || (_rest -= Time.deltaTime) > 0f) { _self.Motor.Move(Vector3.zero); return; }
            if (!WalkTo(route[_stop].position, _self.Definition.walkSpeed)) return;
            _stop = (_stop + 1) % route.Length;
            _rest = RestTime;
        }

        private void Warn(float distance)
        {
            _self.Motor.Move(Vector3.zero);
            _self.Motor.Face(_player.transform.position - transform.position);
            _self.SwordDrawn = distance < _self.Definition.personalSpace;
        }

        private void Duel(float distance)
        {
            _self.SwordDrawn = true;
            Fighter fighter = _self.Fighter;
            DuelIntent intent = _brain.Tick(Time.deltaTime, fighter, _player.Fighter, distance);
            if (!_self.BladeReady) intent.Guard = intent.Strike = null;
            if (intent.Guard.HasValue) fighter.RaiseGuard(intent.Guard.Value); else fighter.LowerGuard();
            if (intent.Strike.HasValue) fighter.TryStrike(intent.Strike.Value);

            if (distance > 6f) { WalkTo(_player.transform.position, _self.Definition.runSpeed * .8f); return; }

            Vector3 forward = _player.transform.position - transform.position;
            forward.y = 0f;
            forward.Normalize();
            bool rooted = !fighter.CanAct && fighter.State != CombatState.Windup;
            Vector3 move = forward * intent.Advance + Vector3.Cross(Vector3.up, forward) * (intent.Sidestep * .6f);
            _self.Motor.Move(rooted ? Vector3.zero : Vector3.ClampMagnitude(move, 1f) * _self.Definition.duelSpeed);
            _self.Motor.Face(forward);
        }

        /// <summary>Follows the navigation mesh. Returns true on arrival.</summary>
        private bool WalkTo(Vector3 goal, float speed)
        {
            Vector3 gap = goal - transform.position;
            gap.y = 0f;
            if (gap.magnitude < .6f) { _self.Motor.Move(Vector3.zero); return true; }

            _repath -= Time.deltaTime;
            if (_repath <= 0f)
            {
                _repath = RepathTime;
                if (NavMesh.SamplePosition(goal, out NavMeshHit hit, 3f, NavMesh.AllAreas)) goal = hit.position;
                NavMesh.CalculatePath(transform.position, goal, NavMesh.AllAreas, _path);
            }
            Vector3 next = goal;
            Vector3[] corners = _path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                next = corners[i];
                Vector3 step = next - transform.position;
                step.y = 0f;
                if (step.magnitude > .4f) break;
            }
            Vector3 direction = next - transform.position;
            direction.y = 0f;
            _self.Motor.Move(direction.normalized * speed);
            _self.Motor.Face(direction);
            return false;
        }

        private bool CanSeePlayer()
        {
            Vector3 eye = transform.position + Vector3.up * 1.6f, chest = _player.transform.position + Vector3.up * 1.3f;
            bool behind = Vector3.Dot(transform.forward, (chest - eye).normalized) < -.25f;
            if (behind && _self.DistanceTo(_player) > 3f) return false;
            return !Physics.Linecast(eye, chest, Layers.Scenery, QueryTriggerInteraction.Ignore);
        }

        private bool FindPlayer()
        {
            foreach (Combatant other in Combatant.All)
                if (other.Definition.faction == Faction.Player) { _player = other; return true; }
            return false;
        }

        private void OnAwarenessChanged(AlertLevel level)
        {
            _self.Target = level == AlertLevel.Hostile ? _player : null;
            if (level == AlertLevel.Hostile && _player != null) DuelStarted?.Invoke(_self, _player);
        }
    }
}
