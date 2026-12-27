using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>Loads regions around the player in the background and drops the far ones, so the world can grow without a loading screen.</summary>
    public sealed class RegionStreamer : MonoBehaviour
    {
        private const float CheckInterval = .5f;

        [SerializeField] private RegionDefinition[] regions;
        [SerializeField] private Transform player;

        private readonly HashSet<RegionDefinition> _busy = new HashSet<RegionDefinition>();
        private float _next;

        public bool Ready { get; private set; }
        public event Action BecameReady;

        private void Awake() => Application.backgroundLoadingPriority = ThreadPriority.Low;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + CheckInterval;
            bool allNearLoaded = true;
            foreach (RegionDefinition region in regions)
            {
                float distance = Vector3.Distance(player.position, region.center);
                bool loaded = SceneManager.GetSceneByName(region.sceneName).isLoaded;
                if (distance < region.loadRadius && !loaded)
                {
                    allNearLoaded = false;
                    if (_busy.Add(region)) Track(region, SceneManager.LoadSceneAsync(region.sceneName, LoadSceneMode.Additive));
                }
                else if (distance > region.unloadRadius && loaded && _busy.Add(region)) Track(region, SceneManager.UnloadSceneAsync(region.sceneName));
            }
            if (Ready || !allNearLoaded) return;
            Ready = true;
            BecameReady?.Invoke();
        }

        private void Track(RegionDefinition region, AsyncOperation operation) => operation.completed += _ => { _busy.Remove(region); _next = 0f; };
    }
}
