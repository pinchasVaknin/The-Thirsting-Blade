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

        private Vector3 _start;
        private Quaternion _startRotation;

        private void Awake()
        {
            QualitySettings.vSyncCount = 1;
            LODGroup.crossFadeAnimationDuration = 1f; // seconds in which a thing dissolves from one version into the next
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
            Cursor.lockState = CursorLockMode.Locked;
            hud.FadeIn();
        }

        private IEnumerator WakeUpAgain()
        {
            yield return new WaitForSecondsRealtime(2.6f);
            hud.FadeOut();
            yield return new WaitForSecondsRealtime(1.2f);
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) enemy.ResetToHome();
            player.Motor.SetSolid(true);
            player.Fighter.Revive();
            player.SwordDrawn = false;
            player.Target = null;
            player.GetComponent<SwordAnimator>().Recover();
            PlaceAtStart();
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
