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
        [Tooltip("Half of how wide and how long it is; the radii are measured from its edge. Zero: from its middle.")] public Vector2 halfSize;

        /// <summary>How far somebody is from it.</summary>
        public float DistanceTo(Vector3 point)
        {
            Vector3 to = point - center;
            return halfSize == Vector2.zero ? to.magnitude : new Vector2(Mathf.Max(0f, Mathf.Abs(to.x) - halfSize.x), Mathf.Max(0f, Mathf.Abs(to.z) - halfSize.y)).magnitude;
        }

        [System.Serializable]
        public struct Landmark
        {
            public string name;
            /// <summary>x and z in the world.</summary>
            public Vector2 at;
            /// <summary>Whoever painted the map did not know of it: only who has been there reads the name.</summary>
            public bool hidden;
        }

        [Header("Its map")]
        public Texture2D map;
        [Tooltip("The names of the landmarks written by hand, one after the other.")] public Texture2D mapNames;
        [Tooltip("The south-western corner of the map, and how long a side of it is.")] public Vector2 mapCorner;
        public float mapWide;
        [Tooltip("How long the map is from south to north; zero: as long as it is wide.")] public float mapHigh;
        public Landmark[] landmarks = new Landmark[0];

        /// <summary>A name has so much room on that sheet, in points, and there is room for so many.</summary>
        public const float NameWide = 320f, NameHigh = 40f;
        public const int NamesInAll = 16;
        /// <summary>Where the name of a landmark stands on the sheet, 0..1.</summary>
        public static Rect NameAt(int index) => new Rect(index % 2 * .5f, index / 2 / (NamesInAll * .5f), .5f, 1f / (NamesInAll * .5f));
    }
}
