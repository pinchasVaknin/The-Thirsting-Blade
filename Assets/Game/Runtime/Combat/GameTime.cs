using UnityEngine;

namespace Game
{
    /// <summary>The only owner of Time.timeScale. Overlapping requests keep the slowest speed until each one ends.</summary>
    public sealed class GameTime : MonoBehaviour
    {
        private static GameTime _instance;
        private float _stopUntil, _slowUntil, _slowScale = 1f;

        public static bool Paused { get; set; }

        /// <summary>Real seconds, whatever slow motion does, but none while the game is paused.</summary>
        public static float Step => Paused ? 0f : Time.unscaledDeltaTime;

        /// <summary>Waits so many real seconds; a pause does not count.</summary>
        public static System.Collections.IEnumerator Wait(float seconds)
        {
            while ((seconds -= Step) > 0f) yield return null;
        }

        private void Awake() => _instance = this;

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            Paused = false;
        }

        public static void HitStop(float seconds)
        {
            if (_instance != null) _instance._stopUntil = Mathf.Max(_instance._stopUntil, Time.unscaledTime + seconds);
        }

        public static void SlowMotion(float scale, float seconds)
        {
            if (_instance == null) return;
            bool slow = Time.unscaledTime < _instance._slowUntil;
            _instance._slowScale = slow ? Mathf.Min(_instance._slowScale, scale) : scale;
            _instance._slowUntil = Mathf.Max(_instance._slowUntil, Time.unscaledTime + seconds);
        }

        private void Update()
        {
            if (Paused)
            {
                Time.timeScale = 0f;
                _stopUntil += Time.unscaledDeltaTime;
                _slowUntil += Time.unscaledDeltaTime;
                return;
            }
            float now = Time.unscaledTime, scale = now < _slowUntil ? _slowScale : 1f;
            if (now < _stopUntil) scale = Mathf.Min(scale, .04f);
            Time.timeScale = scale;
        }
    }
}
