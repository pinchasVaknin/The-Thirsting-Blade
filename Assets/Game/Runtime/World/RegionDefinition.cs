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

        [System.Serializable]
        public struct Landmark
        {
            public string name;
            /// <summary>x and z in the world.</summary>
            public Vector2 at;
        }

        [Header("Its map")]
        public Texture2D map;
        [Tooltip("The south-western corner of the map, and how long a side of it is.")] public Vector2 mapCorner;
        public float mapWide;
        public Landmark[] landmarks = new Landmark[0];
    }
}
