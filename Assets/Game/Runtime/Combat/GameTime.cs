using UnityEngine;

namespace Game
{
    /// <summary>The only owner of Time.timeScale. Overlapping requests keep the slowest speed until each one ends.</summary>
    public sealed class GameTime : MonoBehaviour
    {
        private static GameTime _instance;
        private float _stopUntil, _slowUntil, _slowScale = 1f;

        public static bool Paused { get; set; }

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
            _instance._slowScale = scale;
            _instance._slowUntil = Time.unscaledTime + seconds;
        }

        private void Update()
        {
            float now = Time.unscaledTime, scale = now < _slowUntil ? _slowScale : 1f;
            if (now < _stopUntil) scale = Mathf.Min(scale, .04f);
            Time.timeScale = Paused ? 0f : scale;
        }
    }
}
