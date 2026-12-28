using UnityEngine;

namespace Game
{
    /// <summary>The two reins: from the bit to the fists of the rider, or, when nobody holds them, over the neck to the front of the saddle. They hang a little.</summary>
    [DefaultExecutionOrder(150)] // after both bodies
    public sealed class ReinCords : MonoBehaviour
    {
        private const int Points = 12;
        /// <summary>Where they lie on the front of the saddle, on the horse as it stands, and how far beside the neck they hang.</summary>
        private static readonly Vector3 Laid = new Vector3(.07f, 1.555f, .17f);

        [SerializeField] private HorseBody body;
        [SerializeField] private LineRenderer left, right;

        private readonly Vector3[] _points = new Vector3[Points];

        /// <summary>Whose hands have them, and how firmly, 0..1.</summary>
        public SwordAnimator Rider { get; set; }
        public float Held { get; set; }

        private void LateUpdate()
        {
            left.enabled = right.enabled = body.IsAwake;
            if (!body.IsAwake) return;
            Draw(left, body.BitLeft, -1f);
            Draw(right, body.BitRight, 1f);
        }

        private void Draw(LineRenderer cord, Transform bit, float side)
        {
            Vector3 from = bit.position, end = body.OnSaddle(new Vector3(Laid.x * side, Laid.y, Laid.z));
            float held = Rider != null ? Mathf.SmoothStep(0f, 1f, Held) : 0f;
            if (held > 0f) end = Vector3.Lerp(end, side < 0f ? Rider.LeftFist : Rider.RightFist, held);
            // Beside the neck, not through it.
            Vector3 aside = body.SaddleWay * Vector3.right * side;
            float sag = Mathf.Lerp(.16f, .055f, held);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f), bow = 4f * t * (1f - t);
                _points[i] = Vector3.Lerp(from, end, t) + Vector3.down * (sag * bow) + aside * (.075f * bow * (1f + t));
            }
            cord.SetPositions(_points);
        }
    }
}
