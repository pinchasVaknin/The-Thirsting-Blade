using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Buttons, labels and lines for tools. With the Input System alone Unity sends OnGUI no mouse events, so the mouse is handed in once a frame
    /// and everything happens while the screen is painted. All sizes are for a screen 1080 high.
    /// </summary>
    public sealed class Board
    {
        public static readonly Color Dark = new Color(.08f, .09f, .11f), Plain = new Color(.25f, .28f, .33f), Lit = new Color(.36f, .41f, .49f),
            Accent = new Color(1f, .72f, .25f), Quiet = new Color(.88f, .91f, .95f), Alarm = new Color(1f, .32f, .25f);

        private readonly GUIStyle _text = new GUIStyle { wordWrap = true, clipping = TextClipping.Clip };
        private readonly Dictionary<string, Vector2> _places = new Dictionary<string, Vector2>();
        private float _scale = 1f;

        public Vector2 Mouse { get; private set; }
        public bool Pressed { get; private set; }
        public bool Held { get; private set; }
        public bool Released { get; private set; }
        /// <summary>The mouse is over a panel or button, not over the scene.</summary>
        public bool Over { get; private set; }
        public float Width => Screen.width / _scale;

        /// <summary>Called in Update; keeps a click until it has been painted.</summary>
        public void Take(Vector2 screen, bool pressed, bool held, bool released)
        {
            _scale = Screen.height / 1080f;
            Mouse = new Vector2(screen.x, Screen.height - screen.y) / _scale;
            Pressed |= pressed;
            Released |= released;
            Held = held;
        }

        public void Begin()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            Over = false;
        }

        public void End() => Pressed = Released = false;

        public Vector2 ToBoard(Vector3 screen) => new Vector2(screen.x, Screen.height - screen.y) / _scale;
        public Vector3 ToScreen(Vector2 board) => new Vector3(board.x * _scale, Screen.height - board.y * _scale, 0f);

        public void Panel(Rect area)
        {
            Fill(area, Dark);
            if (area.Contains(Mouse)) Over = true;
        }

        public void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public void Label(Rect area, string text, int size = 17, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            _text.fontSize = size;
            _text.alignment = anchor;
            _text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _text.normal.textColor = color ?? Color.white;
            GUI.Label(area, text, _text);
        }

        public bool Button(Rect area, string text, bool on = false, int size = 16, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            _places[text] = area.center;
            bool over = area.Contains(Mouse);
            if (over) Over = true;
            Fill(area, on ? Accent : over ? Lit : Plain);
            if (anchor == TextAnchor.MiddleLeft) area.xMin += 8f;
            Label(area, text, size, on ? Color.black : Color.white, anchor);
            return over && Pressed;
        }

        public void Remember(string name, Vector2 at) => _places[name] = at;

        /// <summary>Where the button with this text was painted last; for tools that test themselves.</summary>
        public Vector2 Where(string button) => _places[button];

        public void Line(Vector2 a, Vector2 b, Color color, float width)
        {
            Vector2 along = b - a;
            Matrix4x4 was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(a, Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg), Vector3.one);
            Fill(new Rect(0f, -width * .5f, along.magnitude, width), color);
            GUI.matrix = was;
        }

        public void Dot(Vector2 at, float size, Color color)
        {
            Matrix4x4 was = GUI.matrix;
            GUI.matrix = was * Matrix4x4.TRS(at, Quaternion.Euler(0f, 0f, 45f), Vector3.one);
            Fill(new Rect(-size * .5f - 2f, -size * .5f - 2f, size + 4f, size + 4f), new Color(0f, 0f, 0f, .6f));
            Fill(new Rect(-size * .5f, -size * .5f, size, size), color);
            GUI.matrix = was;
        }
    }
}
