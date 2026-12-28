using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>What the straw man teaches just now, above in the middle: the thing, how it is done with the hand, and a point for every time it has to be done.</summary>
    public sealed class LessonPanel
    {
        private const float Apart = 26f;

        private readonly Text _title, _how, _leave;
        private readonly Image[] _points = new Image[4];
        private readonly Image _shade;
        private LessonStep _step;
        private int _count = -1;
        private float _seen, _glow;
        private Lesson _shown;

        public Lesson Lesson { get; set; }
        /// <summary>Nothing drives the straw man any more.</summary>
        public bool RunDown { get; set; }
        private bool _down;

        public LessonPanel(Hud hud)
        {
            _shade = Hud.Picture(hud.transform, Hud.HazeSprite(), new Vector2(1250f, 210f));
            _shade.rectTransform.anchorMin = _shade.rectTransform.anchorMax = new Vector2(.5f, 1f);
            _shade.rectTransform.anchoredPosition = new Vector2(0f, -96f);
            _title = hud.Label("", 36, TextAnchor.UpperCenter, new Vector2(.5f, 1f), new Vector2(0f, -38f), new Vector2(1200f, 50f));
            _how = hud.Label("", 25, TextAnchor.UpperCenter, new Vector2(.5f, 1f), new Vector2(0f, -88f), new Vector2(1200f, 40f));
            _leave = hud.Label(LessonWords.End, 21, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 30f), new Vector2(800f, 36f));
            for (int i = 0; i < _points.Length; i++)
            {
                _points[i] = Hud.Picture(hud.transform, null, new Vector2(11f, 11f));
                _points[i].rectTransform.anchorMin = _points[i].rectTransform.anchorMax = new Vector2(.5f, 1f);
                _points[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Paint();
        }

        public void Tick(float dt, bool hidden)
        {
            if (Lesson != null) _shown = Lesson;
            _seen = Mathf.MoveTowards(_seen, Lesson != null && !hidden ? 1f : 0f, dt * 2.5f);
            _glow = Mathf.MoveTowards(_glow, _shown != null && _shown.Resting ? 1f : 0f, dt * 5f);
            if (_shown != null && (_step != _shown.Step || _count != _shown.Count || _down != RunDown))
            {
                _down = RunDown;
                (_step, _count) = (_shown.Step, _shown.Count);
                (_title.text, _how.text) = _down ? (LessonWords.RunDown, LessonWords.WindAgain) : (LessonWords.Title(_step), LessonWords.How(_step));
                for (int i = 0; i < _points.Length; i++) _points[i].rectTransform.anchoredPosition = new Vector2((i - (_shown.Needed - 1) * .5f) * Apart, -146f);
            }
            Paint();
        }

        private void Paint()
        {
            bool on = _seen > .002f;
            _title.enabled = _how.enabled = _leave.enabled = _shade.enabled = on;
            for (int i = 0; i < _points.Length; i++) _points[i].enabled = on && _shown != null && i < _shown.Needed;
            if (!on) return;
            var gold = new Color(1f, .78f, .36f);
            Color plain = Color.Lerp(new Color(1f, .98f, .93f), gold, _glow);
            _shade.color = new Color(.03f, .025f, .02f, .50f * _seen);
            _title.color = new Color(plain.r, plain.g, plain.b, _seen);
            _how.color = new Color(1f, .98f, .93f, .92f * _seen * (1f - .6f * _glow));
            _leave.color = new Color(1f, .98f, .93f, .75f * _seen);
            for (int i = 0; i < _points.Length; i++) _points[i].color = i < _count ? new Color(gold.r, gold.g, gold.b, _seen) : new Color(1f, .98f, .93f, .28f * _seen);
        }
    }
}
