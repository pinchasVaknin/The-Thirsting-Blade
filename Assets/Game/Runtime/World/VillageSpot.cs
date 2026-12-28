using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>A place in the world where one person at a time does something. It looks the way the person will.</summary>
    public sealed class VillageSpot : MonoBehaviour
    {
        [SerializeField] private Activity activity;
        [SerializeField, Tooltip("How thick a cushion or mattress lies there, metres.")] private float softness;
        [SerializeField, Tooltip("A blanket that is pulled up over whoever sleeps here.")] private QuiltCover cover;

        [SerializeField, Tooltip("What the story calls this place, if it sends anybody here.")] private string called = "";

        private Place _place;

        public Place Place => _place ??= new Place(activity);
        public float Softness => softness;
        public string Called => called;

        public QuiltCover Quilt => cover;

        /// <summary>0 lies folded at the foot of the bed, 1 is pulled up.</summary>
        public void Cover(float down)
        {
            if (cover == null) return;
            cover.Follow(down);
        }

        private void Awake() => Cover(0f);
    }
}
