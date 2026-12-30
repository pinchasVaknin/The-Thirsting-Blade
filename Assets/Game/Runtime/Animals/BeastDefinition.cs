using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What a bear or a wolf can do: which of them it is, its speeds, how soon it reaches them and how sharply it turns.</summary>
    [CreateAssetMenu(menuName = "Game/Beast")]
    public sealed class BeastDefinition : HorseDefinition
    {
        public BeastKind kind;
        [Tooltip("Metres a second when it creeps up on somebody, low over the ground.")]
        public float stalks = .7f;
    }
}
