using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// How much life and breath Ren has, below at the left: life is the blade of a sword, from the guard to the point, breath the thread under it.
    /// The more the sword has him, the more it looks like it.
    /// </summary>
    public sealed class LifeSword
    {
        /// <summary>Seconds the red of a wound stays, and how fast the curse creeps on when it is seen.</summary>
        private const float Smarts = .7f, Creeps = .06f;
        private static readonly int Life = Shader.PropertyToID("_Life"), Wound = Shader.PropertyToID("_Wound"), Breath = Shader.PropertyToID("_Breath"),
            Corruption = Shader.PropertyToID("_Corruption"), Beat = Shader.PropertyToID("_Beat"), Seen = Shader.PropertyToID("_Seen");

        private readonly RawImage _picture;
        private readonly Material _look;
        private readonly RectTransform _place;
        private float _seen, _life = 1f, _wound = 1f, _since, _shakes, _corruption = -1f;

        public LifeSword(Transform hud, Material look)
        {
            _picture = new GameObject("Life", typeof(RectTransform)).AddComponent<RawImage>();
            _picture.transform.SetParent(hud, false);
            _picture.raycastTarget = false;
            _picture.texture = look.mainTexture;
            _picture.material = _look = new Material(look);
            _place = _picture.rectTransform;
            _place.anchorMin = _place.anchorMax = _place.pivot = Vector2.zero;
            _place.sizeDelta = new Vector2(576f, 108f);
        }

        /// <param name="corruption">How far the sword has him, 0..1.</param>
        public void Tick(float dt, Fighter who, float corruption, bool hidden)
        {
            _seen = Mathf.MoveTowards(_seen, hidden ? 0f : 1f, dt * 2.5f);
            float life = who.Health.Fraction;
            if (life < _life - .001f) (_since, _shakes) = (0f, Mathf.Clamp01(.35f + (_life - life) * 2f));
            _life = life > _life ? Mathf.MoveTowards(_life, life, dt * .8f) : life;
            if ((_since += dt) > Smarts) _wound = Mathf.MoveTowards(_wound, _life, dt * .5f);
            _wound = Mathf.Max(_wound, _life);
            _shakes = Mathf.MoveTowards(_shakes, 0f, dt * 2.2f);
            if (_corruption < 0f) _corruption = corruption; // so it was when the game was opened
            if (_seen >= 1f || corruption < _corruption) _corruption = Mathf.MoveTowards(_corruption, corruption, dt * Creeps);
            _picture.enabled = _seen > 0f;
            if (!_picture.enabled) return;
            float now = Time.unscaledTime, slow = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * 2.1f)), 6f);
            _look.SetFloat(Life, _life);
            _look.SetFloat(Wound, _wound);
            _look.SetFloat(Breath, who.Stamina.Fraction);
            _look.SetFloat(Corruption, _corruption);
            _look.SetFloat(Beat, slow);
            _look.SetFloat(Seen, _seen);
            _place.anchoredPosition = new Vector2(34f + 9f * _shakes * Mathf.Sin(now * 71f), 26f + 5f * _shakes * Mathf.Sin(now * 53f));
        }
    }
}
