using UnityEngine;

namespace Game
{
    /// <summary>One piece of the world, stored as its own scene. Adding a region means adding a scene and one of these.</summary>
    [CreateAssetMenu(menuName = "Game/Region")]
    public sealed class RegionDefinition : ScriptableObject
    {
        public string sceneName;
        public Vector3 center;
        public float loadRadius = 220f;
        public float unloadRadius = 280f;
    }
}
