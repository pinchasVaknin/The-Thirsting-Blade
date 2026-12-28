using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A weapon as data. A new weapon is a new asset of this type, not new code.</summary>
    [CreateAssetMenu(menuName = "Game/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public GameObject bladePrefab;
        [Tooltip("None: it is never put away, but carried on the shoulder.")] public GameObject scabbardPrefab;
        [Tooltip("Distance from the guard to the tip, metres.")] public float bladeLength = .72f;
        [Tooltip("Distance of the left fist from the guard, metres: a longer handle is held wider.")] public float leftGrip = .208f;
        public float damage = 11f;
        public float thrustDamage = 13f;
        public float guardPressure = 16f;
        public float staminaCost = 16f;
        public float windup = .46f;
        [Tooltip("Windup of a cut that flows out of the previous one.")] public float flowWindup = .32f;
        [Tooltip("Windup when the blade was already held where the cut begins.")] public float loadedWindup = .28f;
        public float strike = .22f;
        public float recovery = .42f;

        public WeaponSpec ToSpec() => new WeaponSpec
        {
            Damage = damage, ThrustDamage = thrustDamage, GuardPressure = guardPressure, StaminaCost = staminaCost,
            Windup = windup, FlowWindup = flowWindup, LoadedWindup = loadedWindup, Strike = strike, Recovery = recovery
        };
    }
}
