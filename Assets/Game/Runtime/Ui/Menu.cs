using System;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Scene = Game.Core.Scene;

namespace Game
{
    /// <summary>
    /// The title over the living village, the pause, the settings and the way out. Mouse, arrows and gamepad do the same.
    /// While it is open in the game everything stands still exactly as it was (GameTime.Paused).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Menu : MonoBehaviour
    {
        private const string Controls =
            "W A S D   walk      Shift   run      Ctrl   stoop, quietly      Space   dodge, over a fence\n" +
            "E   talk, sit down, take      R   draw or sheathe the sword      Q   kick\n\n" +
            "<b>The sword</b>   The mouse is your sword hand: the blade guards wherever you hold it.\n" +
            "Left button held and swept: a cut in that direction.   Quick click: a thrust.\n" +
            "Right button: pull back a cut.   Kept down, once the sword is awake: a burning cut.\n\n" +
            "<b>The bow</b>   T   take it in hand, put it away\n" +
            "Left button kept down: draw.   Let go: shoot.   Right button: let it down.\n" +
            "Shift, fully drawn: hold your breath, once somebody has taught you.\n\n" +
            "<b>The horse</b>   C   whistle for it      W   ahead      Shift   gallop      S   stop      E   get off\n\n" +
            "B   bag      K   scroll of skills      M   map      Esc   pause";
        private const int Most = 6;
        private const float Left = 150f, High = 58f;

        private static readonly Color Ink = new Color(1f, .97f, .90f), Dim = new Color(.80f, .77f, .71f), Ember = new Color(1f, .43f, .24f);

        private readonly Choices _choices = new Choices();
        private readonly Text[] _lines = new Text[Most];
        private Canvas _canvas;
        private CanvasGroup _all;
        private Image _dark, _shade, _mark;
        private Text _name, _below, _page, _words, _hint;
        private bool _title, _open;
        private int _shown = -1;
        private Vector2 _mouse;

        /// <summary>The player begins at this scene. Asked on the title only.</summary>
        public event Action<Scene> Begins;
        public Choices Choices => _choices;
        public bool IsOpen => _open;
        /// <summary>Esc may open the pause: not on the title and not while it fades.</summary>
        public bool MayPause { get; set; }

        private void Awake()
        {
            Canvas canvas = _canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            _all = gameObject.AddComponent<CanvasGroup>();
            _all.alpha = 0f;
            Build();
        }

        // ------------------------------------------------ the pages
        public void OpenTitle()
        {
            _title = _open = true;
            _choices.Close();
            Free(true);
            Choice begin = new Choice("New story", () => { if (Saved.Story == null) Begin(Scene.Path); else Ask("Begin again from the first page?", "Yes, begin again", () => Begin(Scene.Path)); });
            Choice settings = new Choice("Settings", Settings), exit = new Choice("Exit", Exit);
            if (Saved.Story is Scene there) _choices.Lay("", new Choice("Continue", () => Begin(there)), begin, settings, exit);
            else _choices.Lay("", begin, settings, exit);
        }

        private void Begin(Scene scene)
        {
            Shut();
            Begins?.Invoke(scene);
        }

        public void Pause()
        {
            if (_open || !MayPause) return;
            _open = true;
            _title = false;
            _choices.Close();
            GameTime.Paused = true;
            AudioListener.pause = true;
            Free(true);
            _choices.Lay("Paused", new Choice("Continue", Resume), new Choice("Settings", Settings),
                new Choice("Title screen", () => Ask("Leave now? The story goes on from the beginning of this scene.", "To the title screen", ToTitle)),
                new Choice("Exit", () => Ask("Leave now? The story goes on from the beginning of this scene.", "Exit the game", Exit)));
        }

        public void Resume()
        {
            Shut();
            GameTime.Paused = false;
            AudioListener.pause = false;
            Free(false);
        }

        private void Settings() => _choices.Lay("Settings", new Choice("System", ShowSystem), new Choice("Help", ShowHelp), new Choice("Back", Back));

        private void ShowSystem() => _choices.Lay("System",
            new Choice("Sound", () => $"{Saved.Sound * 100f:0} %", by => Saved.Sound = Mathf.Round(Saved.Sound * 10f + by) / 10f),
            new Choice("Mouse speed", () => $"{Saved.Mouse * 100f:0} %", by => Saved.Mouse = Mathf.Round(Saved.Mouse * 10f + by) / 10f),
            new Choice("Screen", () => Saved.Window ? "Window" : "Full", _ => { Saved.Window = !Saved.Window; Saved.ShowScreen(); }),
            new Choice("Back", Back));

        /// <summary>All the keys; nothing of them stands on the screen while he plays (asked for by the user).</summary>
        private void ShowHelp() => _choices.Lay("Help", new Choice("Back", Back));

        private void Ask(string question, string yes, Action does) => _choices.Lay(question, new Choice("No", Back), new Choice(yes, does));

        private void Back()
        {
            Saved.Keep();
            if (!_choices.Back() && !_title) Resume();
        }

        private void Shut()
        {
            Saved.Keep();
            DeviceInput.WaitForRelease();
            _open = false;
        }

        private static void ToTitle()
        {
            Saved.Keep();
            Loose();
            SceneManager.LoadScene(0);
        }

        private static void Exit()
        {
            Saved.Keep();
            Application.Quit();
        }

        private static void Loose()
        {
            GameTime.Paused = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
        }

        private void OnDestroy() => AudioListener.pause = false;

        private static void Free(bool cursor)
        {
            Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursor;
        }

        // ------------------------------------------------ every frame
        private void Update()
        {
            _all.alpha = Mathf.MoveTowards(_all.alpha, _open ? 1f : 0f, Time.unscaledDeltaTime * (_title ? 1.5f : 7f));
            _canvas.enabled = _all.alpha > 0f; // two pictures over the whole screen cost something even when nobody sees them
            if (!_open)
            {
                if (_all.alpha <= 0f && _choices.Open) _choices.Close();
                if (!Saved.PlaysItself && (Pressed(k => k.escapeKey) || Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)) Pause();
                return;
            }
            Listen();
            if (_open) Show();
        }

        private static bool Pressed(Func<Keyboard, UnityEngine.InputSystem.Controls.KeyControl> key) => Keyboard.current != null && key(Keyboard.current).wasPressedThisFrame;

        private void Listen()
        {
            Gamepad pad = Gamepad.current;
            if (Pressed(k => k.escapeKey) || pad != null && (pad.buttonEast.wasPressedThisFrame || !_title && pad.startButton.wasPressedThisFrame)) { Back(); return; }
            if (Pressed(k => k.upArrowKey) || Pressed(k => k.wKey) || pad != null && pad.dpad.up.wasPressedThisFrame) _choices.Step(-1);
            if (Pressed(k => k.downArrowKey) || Pressed(k => k.sKey) || pad != null && pad.dpad.down.wasPressedThisFrame) _choices.Step(1);
            if (Pressed(k => k.leftArrowKey) || Pressed(k => k.aKey) || pad != null && pad.dpad.left.wasPressedThisFrame) _choices.Turn(-1);
            if (Pressed(k => k.rightArrowKey) || Pressed(k => k.dKey) || pad != null && pad.dpad.right.wasPressedThisFrame) _choices.Turn(1);
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 at = mouse.position.ReadValue();
                int under = Array.FindIndex(_lines, line => line.enabled && RectTransformUtility.RectangleContainsScreenPoint(line.rectTransform, at));
                if (under >= 0 && (at - _mouse).sqrMagnitude > 1f) _choices.Choose(under);
                _mouse = at;
                if (under >= 0 && mouse.leftButton.wasPressedThisFrame)
                {
                    _choices.Choose(under);
                    // On the value: its left half is less, its right half more.
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_lines[under].rectTransform, at, null, out Vector2 inside);
                    if (_choices.Lines[under].Turns != null) _choices.Turn(inside.x < ValueMiddle ? -1 : 1);
                    else _choices.Do();
                    return;
                }
                if (under >= 0 && mouse.rightButton.wasPressedThisFrame) { _choices.Choose(under); _choices.Turn(-1); }
            }
            if (Pressed(k => k.enterKey) || Pressed(k => k.numpadEnterKey) || Pressed(k => k.spaceKey) || pad != null && pad.buttonSouth.wasPressedThisFrame) _choices.Do();
        }

        private const float ValueAt = 400f, ValueMiddle = ValueAt + 75f;

        private void Show()
        {
            bool fresh = _shown != _choices.Page, first = _title && _choices.Title.Length == 0, controls = _choices.Title == "Help";
            _shown = _choices.Page;
            float top = controls ? -345f : first ? 110f : 90f;
            if (fresh)
            {
                _name.enabled = _below.enabled = _title;
                _page.text = _choices.Title;
                _words.enabled = controls;
                _dark.enabled = !_title;
                _hint.enabled = _choices.Title == "System";
            }
            for (int i = 0; i < Most; i++)
            {
                Text line = _lines[i];
                line.enabled = i < _choices.Lines.Count;
                if (!line.enabled) continue;
                Choice choice = _choices.Lines[i];
                bool chosen = i == _choices.Chosen;
                if (fresh) line.text = choice.Name;
                line.color = Color.Lerp(line.color, chosen ? Ink : Dim, fresh ? 1f : 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                line.rectTransform.anchoredPosition = new Vector2(Left, top - i * High);
                Text value = _values[i];
                value.enabled = choice.Value != null;
                if (value.enabled) { string now = choice.Value(); if (_was[i] != now || fresh) value.text = $"<   {_was[i] = now}   >"; value.color = line.color; }
            }
            for (int i = _choices.Lines.Count; i < Most; i++) _values[i].enabled = false;
            Vector2 mark = new Vector2(Left - 30f, top - _choices.Chosen * High);
            _mark.rectTransform.anchoredPosition = fresh ? mark : Vector2.Lerp(_mark.rectTransform.anchoredPosition, mark, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
        }

        // ------------------------------------------------ how it looks
        private readonly Text[] _values = new Text[Most];
        private readonly string[] _was = new string[Most];

        private void Build()
        {
            _dark = Fill(null, new Color(0f, 0f, 0f, .42f));
            _shade = Fill(Shade(), new Color(.02f, .015f, .02f, .88f)); // darker to the left, where the words are
            Font serif = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia", "Times New Roman" }, 90), plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _name = Label(serif, 104, Left - 6f, 330f, 1100f, 130f);
            _name.text = "The Thirsting Blade";
            _below = Label(serif, 36, Left, 245f, 1100f, 60f);
            _below.text = "Five Students";
            _below.color = Ember;
            _below.fontStyle = FontStyle.Italic;
            _page = Label(serif, 46, Left, 165f, 1300f, 70f);
            _words = Label(plain, 23, Left, 20f, 1200f, 330f);
            _words.text = Controls;
            _words.lineSpacing = 1.25f;
            _words.rectTransform.anchoredPosition = new Vector2(Left, -95f);
            _hint = Label(plain, 21, Left, -245f, 900f, 40f);
            _hint.text = "Left and right, or click on either side of a value";
            _hint.color = new Color(Dim.r, Dim.g, Dim.b, .6f);
            for (int i = 0; i < Most; i++)
            {
                _lines[i] = Label(plain, 34, Left, 0f, 640f, High);
                _values[i] = Label(plain, 30, 0f, 0f, 150f, High);
                RectTransform value = _values[i].rectTransform;
                value.SetParent(_lines[i].transform, false);
                value.anchorMin = value.anchorMax = value.pivot = new Vector2(0f, .5f);
                value.anchoredPosition = new Vector2(ValueAt, 0f);
                _values[i].alignment = TextAnchor.MiddleCenter;
                _values[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            _mark = Fill(null, Ember);
            RectTransform mark = _mark.rectTransform;
            mark.anchorMin = mark.anchorMax = mark.pivot = new Vector2(0f, .5f);
            mark.sizeDelta = new Vector2(4f, 32f);
        }

        private Image Fill(Sprite sprite, Color color)
        {
            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(transform, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            return image;
        }

        private Text Label(Font font, int size, float x, float y, float width, float height)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(transform, false);
            text.font = font;
            text.fontSize = size;
            text.color = Ink;
            text.alignment = TextAnchor.MiddleLeft;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, .7f);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return text;
        }

        private static Sprite Shade()
        {
            var texture = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 128; x++) texture.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, x / 90f)));
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 128f, 1f), Vector2.one * .5f);
        }
    }
}
