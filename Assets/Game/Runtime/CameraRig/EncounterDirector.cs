using UnityEngine;

namespace Game
{
    /// <summary>Decides which moments deserve a snapshot, and keeps them rare enough to stay special.</summary>
    public sealed class EncounterDirector : MonoBehaviour
    {
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private float length = 1.5f;
        [SerializeField] private float cooldown = 45f;

        private float _nextAllowed;

        private void OnEnable() => EnemyController.DuelStarted += OnDuelStarted;
        private void OnDisable() => EnemyController.DuelStarted -= OnDuelStarted;

        private void OnDuelStarted(Combatant enemy, Combatant player)
        {
            if (Time.time < _nextAllowed || player.DistanceTo(enemy) < 2.2f) return;
            _nextAllowed = Time.time + cooldown;
            cameraRig.Snapshot(enemy.transform, player.transform, length);
            GameTime.SlowMotion(.35f, length);
        }
    }
}
