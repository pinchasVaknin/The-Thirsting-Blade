using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>A small mark over a place where there is something to do. It is seen from afar, and gone once he is there.</summary>
    public sealed class WayMark
    {
        /// <summary>It comes again when he is so much further away than where it went; and is not seen from beyond.</summary>
        private const float Again = 5f, Far = 105f, Fades = 25f;

        private readonly Image _picture;
        private readonly float _high;
        private StoryPlace _place;
        private float _seen;
        private bool _there;

        /// <param name="high">So high over the ground, metres.</param>
        public WayMark(Transform hud, Sprite mark, float high = 2.7f)
        {
            _high = high;
            _picture = Hud.Picture(hud, mark, new Vector2(44f, 44f));
            _picture.rectTransform.anchorMin = _picture.rectTransform.anchorMax = Vector2.zero;
            _picture.enabled = false;
        }

        /// <param name="place">Where there is something to do, or null.</param>
        public void Tick(float dt, StoryPlace place, Camera view, Vector3 him, bool hidden)
        {
            if (place != _place && _seen <= 0f) (_place, _there) = (place, false);
            float far = _place != null ? _place.DistanceTo(him) : float.MaxValue;
            if (_place != null) _there = far < _place.Reach + (_there ? Again : 0f);
            bool shows = _place != null && _place == place && !_there && !hidden;
            _seen = Mathf.MoveTowards(_seen, shows ? 1f : 0f, dt * 2f);
            _picture.enabled = false;
            if (_seen <= 0f || _place == null) return;
            Vector3 at = view.WorldToViewportPoint(_place.transform.position + Vector3.up * _high);
            float alpha = _seen * Mathf.Clamp01((Far - far) / Fades);
            if (at.z <= 0f || at.x < -.05f || at.x > 1.05f || alpha <= 0f) return;
            _picture.enabled = true;
            float size = Mathf.Lerp(1.15f, .62f, Mathf.InverseLerp(12f, 80f, far)), sways = 1f + .05f * Mathf.Sin(Time.unscaledTime * 2.6f);
            _picture.rectTransform.position = new Vector3(at.x * view.pixelWidth, Mathf.Clamp(at.y, .12f, .93f) * view.pixelHeight, 0f);
            _picture.rectTransform.localScale = Vector3.one * (size * sways);
            _picture.color = new Color(1f, 1f, 1f, .95f * alpha);
        }
    }
}
