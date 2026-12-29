using UnityEngine;

namespace Game
{
    /// <summary>The little chest among the goods of Jubei: its lid, and the coins in it.</summary>
    public sealed class Coffer : MonoBehaviour
    {
        private const float Wide = 105f, Takes = .7f;

        [SerializeField] private Transform hinge;
        [SerializeField] private GameObject coins;
        [SerializeField] private AudioClip creak;

        private float _open;
        private bool _opens;

        /// <summary>Null as long as it is not in the world.</summary>
        public static Coffer Here { get; private set; }
        public Transform Coins => coins == null ? null : coins.transform;

        private void OnEnable() => Here = this;
        private void OnDisable() { if (Here == this) Here = null; }

        public void Open()
        {
            if (_opens) return;
            _opens = true;
            AudioSource.PlayClipAtPoint(creak, transform.position, .5f);
        }

        /// <summary>He has been here on another day.</summary>
        public void IsEmpty()
        {
            (_opens, _open) = (true, 1f);
            Turn();
            if (coins != null) Destroy(coins);
            coins = null;
        }

        private void Turn() => hinge.localRotation = Quaternion.Euler(-Wide * Mathf.SmoothStep(0f, 1f, _open), 0f, 0f);

        private void Update()
        {
            if (!_opens || _open >= 1f) return;
            _open = Mathf.Min(1f, _open + Time.deltaTime / Takes);
            Turn();
        }
    }
}
