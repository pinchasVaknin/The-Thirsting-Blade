using UnityEngine;

namespace Game
{
    /// <summary>Ren's bag standing before him: a knot of two halves, and a mouth that is drawn wide.</summary>
    public sealed class BagModel : MonoBehaviour
    {
        /// <summary>What he has on his back is called so.</summary>
        public const string Worn = "BagWorn";
        /// <summary>Metres: how far out and how high the rim is when it is open, the height of the knot, and of what lies in it.</summary>
        public const float Rim = .165f, High = .148f, Knot = .20f, Floor = .072f;

        [SerializeField] private SkinnedMeshRenderer skin;
        [SerializeField] private Transform left, right;

        private Transform _inside;

        private void Awake() => _inside = transform.Find("BagFloor");

        /// <summary>Where the halves of the knot are, beside the middle: +1 is the one at the right.</summary>
        public static Vector3 Half(float side, float untied, float open) =>
            Vector3.Lerp(new Vector3(side * (.045f + .05f * untied), Knot + .015f * Mathf.Sin(Mathf.PI * untied), 0f), new Vector3(side * Rim, High + .01f, 0f), open);

        /// <param name="untied">How far the knot has come apart.</param>
        /// <param name="open">How wide the mouth is.</param>
        public void Show(float untied, float open)
        {
            skin.SetBlendShapeWeight(0, 100f * open);
            Hang(left, -1f, untied, open);
            Hang(right, 1f, untied, open);
            _inside.gameObject.SetActive(open > .04f);
            _inside.localScale = new Vector3(Mathf.Lerp(.25f, 1f, open), Mathf.Lerp(.9f, 1f, open), Mathf.Lerp(.25f, 1f, open));
        }

        /// <summary>The ears are drawn off each other, tremble a little while it is undone, and hang over the rim in the end.</summary>
        private static void Hang(Transform half, float side, float untied, float open)
        {
            const float neck = .183f;
            float loose = untied * (1f - open), shakes = Mathf.Sin(untied * 19f) * Mathf.Sin(Mathf.PI * untied);
            Quaternion turned = Quaternion.Euler(shakes * 7f, 0f, -side * (18f * loose + 118f * open));
            Vector3 at = Vector3.Lerp(new Vector3(side * .030f * untied, neck + .012f * loose, 0f), new Vector3(side * .180f, .132f, 0f), open);
            half.localRotation = turned;
            half.localPosition = at - turned * new Vector3(0f, neck, 0f);
        }
    }
}
