using UnityEngine;

namespace Game
{
    /// <summary>The map of the forest as it lies in the house of the charcoal burner, until Ren takes it.</summary>
    public sealed class MapSheet : MonoBehaviour
    {
        /// <summary>The one that is loaded, or null.</summary>
        public static MapSheet Here { get; private set; }

        private void OnEnable() => Here = this;
        private void OnDisable() { if (Here == this) Here = null; }
    }
}
