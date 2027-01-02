using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>What Ren has just put away, with its picture and what he sees when he looks at it. It goes by itself.</summary>
    public sealed class FoundCard
    {
        private const float Stays = 8f, High = 104f;

        private sealed class Row { public Image Picture; public Text Name, Words; }

        private readonly Row[] _rows = new Row[3];
        private readonly Sprite[] _pictures;
        private readonly Image _shade;
        private int _count;
        private float _left, _seen;

        /// <param name="pictures">Named "found_" and what they show.</param>
        public FoundCard(Hud hud, Sprite shade, Sprite[] pictures)
        {
            _pictures = pictures;
            _shade = Hud.Picture(hud.transform, shade, new Vector2(1250f, 300f));
            _shade.rectTransform.anchorMin = _shade.rectTransform.anchorMax = _shade.rectTransform.pivot = new Vector2(.5f, 1f);
            _shade.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            for (int i = 0; i < _rows.Length; i++)
            {
                var row = _rows[i] = new Row { Picture = Hud.Picture(hud.transform, null, new Vector2(76f, 76f)) };
                float y = -160f - i * High;
                RectTransform at = row.Picture.rectTransform;
                at.anchorMin = at.anchorMax = new Vector2(.5f, 1f);
                at.pivot = new Vector2(1f, 1f);
                at.anchoredPosition = new Vector2(-318f, y);
                row.Name = Left(hud.Label("", 28, TextAnchor.UpperLeft, new Vector2(.5f, 1f), new Vector2(-290f, y - 2f), new Vector2(860f, 40f)));
                row.Words = Left(hud.Label("", 23, TextAnchor.UpperLeft, new Vector2(.5f, 1f), new Vector2(-290f, y - 38f), new Vector2(860f, 40f)));
            }
            Paint();
        }

        private static Text Left(Text text) { text.rectTransform.pivot = new Vector2(0f, 1f); return text; }

        public bool Shown => _left > 0f || _seen > 0f;

        public void Show(params Find[] finds)
        {
            (_count, _left) = (Mathf.Min(finds.Length, _rows.Length), Stays);
            _shade.rectTransform.sizeDelta = new Vector2(1250f, _count > 2 ? 410f : 300f);
            for (int i = 0; i < _count; i++)
            {
                _rows[i].Picture.sprite = System.Array.Find(_pictures, p => p.name == "found_" + finds[i].Picture);
                _rows[i].Picture.enabled = _rows[i].Picture.sprite != null; // or a white square stands there
                (_rows[i].Name.text, _rows[i].Words.text) = (finds[i].Name, finds[i].Words);
            }
        }

        public void Tick(float dt, bool hidden)
        {
            if (!Shown) return;
            if (!hidden) _left -= dt;
            _seen = Mathf.MoveTowards(_seen, hidden || _left <= 0f ? 0f : 1f, dt * 2f);
            Paint();
        }

        private void Paint()
        {
            _shade.enabled = _seen > 0f;
            _shade.color = new Color(0f, 0f, 0f, .55f * _seen);
            for (int i = 0; i < _rows.Length; i++)
            {
                bool on = _seen > 0f && i < _count;
                _rows[i].Picture.enabled = _rows[i].Name.enabled = _rows[i].Words.enabled = on;
                if (!on) continue;
                float seen = Mathf.Clamp01(_seen * 1.6f - i * .5f);
                _rows[i].Picture.color = new Color(1f, 1f, 1f, seen);
                _rows[i].Name.color = new Color(.98f, .80f, .50f, .96f * seen);
                _rows[i].Words.color = new Color(1f, .98f, .93f, .92f * seen);
            }
        }
    }
}
