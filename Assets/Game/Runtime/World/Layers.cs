using UnityEngine;

namespace Game
{
    /// <summary>Physics layers by meaning. Characters sit on their own layer; everything else solid is scenery.</summary>
    public static class Layers
    {
        public const int CharacterIndex = 8;
        public static readonly LayerMask Scenery = 1 << 0;
    }
}
