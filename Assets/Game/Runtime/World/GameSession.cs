using System.Collections;
using UnityEngine;

namespace Game
{
    /// <summary>The life of one play session: wait for the world, start, die, wake up again at the gate.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private Combatant player;
        [SerializeField] private Hud hud;

        /// <summary>The world stands and the player is in it; the screen is still dark. Whoever answers true opens it himself.</summary>
        public System.Func<bool> Opens { get; set; }
        /// <summary>Awake again after a defeat.</summary>
        public event System.Action WokeUp;

        /// <summary>From now on he wakes up here.</summary>
        public void WakeAt(Vector3 place, Quaternion way) => (_start, _startRotation) = (place, way);

        private Vector3 _start;
        private Quaternion _startRotation;

        private void Awake()
        {
            QualitySettings.vSyncCount = 1;
            LODGroup.crossFadeAnimationDuration = 1f; // seconds in which a thing dissolves from one version into the next
            Saved.Hush = 1f;
            Saved.ShowScreen();
            _start = player.transform.position;
            _startRotation = player.transform.rotation;
            player.gameObject.SetActive(false);
            streamer.BecameReady += Begin;
        }

        private void Begin()
        {
            player.gameObject.SetActive(true);
            PlaceAtStart();
            player.Fighter.Died += () => StartCoroutine(WakeUpAgain());
            if (Opens != null && Opens()) return;
            Cursor.lockState = CursorLockMode.Locked;
            hud.FadeIn();
        }

        private IEnumerator WakeUpAgain()
        {
            yield return GameTime.Wait(2.6f);
            hud.FadeOut();
            yield return GameTime.Wait(1.2f);
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) enemy.ResetToHome();
            player.Motor.SetSolid(true);
            player.Fighter.Revive();
            player.SwordDrawn = false;
            player.Target = null;
            player.GetComponent<SwordAnimator>().Recover();
            PlaceAtStart();
            WokeUp?.Invoke();
            hud.FadeIn();
        }

        private void PlaceAtStart()
        {
            Vector3 position = _start;
            if (Physics.Raycast(_start + Vector3.up * 50f, Vector3.down, out RaycastHit hit, 120f, Layers.Scenery)) position = hit.point;
            player.Motor.Teleport(position, _startRotation);
        }
    }
}
