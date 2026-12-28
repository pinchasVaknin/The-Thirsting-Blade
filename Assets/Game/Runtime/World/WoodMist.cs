using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Under the cedars the mist is thicker than in the Vale. It comes slowly along the first stretch of the road, and lets the wood end where the far trees are no longer drawn.</summary>
    public sealed class WoodMist : MonoBehaviour
    {
        private const float InTheWood = .0125f, From = CedarRoad.South - 20f, To = CedarRoad.South + 75f;

        [SerializeField] private Transform player;
        private float _outside, _now;

        private void Awake() => _outside = _now = RenderSettings.fogDensity;

        private void Update()
        {
            float wanted = Mathf.Lerp(_outside, InTheWood, Mathf.InverseLerp(From, To, player.position.z));
            if (Mathf.Abs(wanted - _now) < 1e-5f) return;
            RenderSettings.fogDensity = _now = wanted;
        }
    }
}
