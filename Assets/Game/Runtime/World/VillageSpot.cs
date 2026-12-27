using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A place in the world where one person at a time does something. It looks the way the person will.</summary>
    public sealed class VillageSpot : MonoBehaviour
    {
        [SerializeField] private Activity activity;
        [SerializeField, Tooltip("How thick a cushion or mattress lies there, metres.")] private float softness;
        [SerializeField, Tooltip("A blanket that is pulled up over whoever sleeps here.")] private Transform cover;

        private Place _place;

        public Place Place => _place ??= new Place(activity);
        public float Softness => softness;

        /// <summary>0 lies folded at the foot of the bed, 1 is pulled up.</summary>
        public void Cover(float drawn)
        {
            if (cover == null) return;
            Vector3 size = cover.localScale;
            size.z = Mathf.Lerp(.2f, 1f, drawn);
            size.y = Mathf.Lerp(.7f, 1f, drawn);
            cover.localScale = size;
        }

        private void Awake() => Cover(0f);
    }
}
