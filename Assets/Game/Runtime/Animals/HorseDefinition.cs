using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What a horse can do: its speeds, how soon it reaches them and how sharply it turns.</summary>
    [CreateAssetMenu(menuName = "Game/Horse")]
    public sealed class HorseDefinition : ScriptableObject
    {
        public HorsePaces paces = new HorsePaces();
        [Tooltip("Metres a second gained in a second, from standing and in a gallop.")]
        public float startsWith = 1.5f, gathers = 2.6f;
        [Tooltip("Metres a second lost in a second when it is asked to stop.")]
        public float brakes = 3.2f;
        [Tooltip("Degrees a second it turns at most, walking slowly or on the spot.")]
        public float turns = 62f;
        [Tooltip("How hard it can lean on its legs in a bend, metres a second squared. Fast it turns wider.")]
        public float grip = 4.5f;
    }
}
