using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// The map: M opens and closes it, the world waits. It shows what Ren has seen, bare paper for the rest, where he stands, and a mark where there is something to do,
    /// even where he has never been. What he sees is remembered from day to day.
    /// </summary>
    [DefaultExecutionOrder(-60)] // before the menu, so that the key that closes the map does not open the pause
    public sealed class MapView : MonoBehaviour
    {
        /// <summary>How far he looks round, metres, and how often.</summary>
        private const float LooksFar = 21f, LooksAgain = .5f, Wide = 940f;
        private static readonly int Seen = Shader.PropertyToID("_Seen");

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private Menu menu;
        [SerializeField] private RegionDefinition region;
        [SerializeField] private Material chart;
        [SerializeField] private Texture2D paper;
        [SerializeField] private Sprite mark, book;

        private Explored _known;
        private Texture2D _knownPicture;
        private readonly byte[] _pixels = new byte[Explored.Fields * Explored.Fields];
        private Combatant _self;
        private Canvas _canvas;
        private CanvasGroup _all;
        private RawImage _sheet;
        private Material _look;
        private RectTransform _him;
        private RawImage[] _names;
        /// <summary>The last mark is the book: where something can be learned.</summary>
        private const int Learns = 2;
        private readonly Image[] _marks = new Image[3];
        private float _since, _shown;
        private bool _open, _stale = true;
        private int _givesBack;

        public bool IsOpen => _open;
        public Explored Known => _known;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            Remember("");
            Build();
        }

        /// <summary>What was known when the game was left; empty for a new story.</summary>
        public void Remember(string kept)
        {
            _known = new Explored(region.mapCorner.x, region.mapCorner.y, region.mapWide, kept);
            _stale = true;
        }

        /// <summary>He has come this way before: from one point to the other.</summary>
        public void Walked(Vector3 from, Vector3 to)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 6f);
            for (int i = 0; i <= steps; i++) { Vector3 p = Vector3.Lerp(from, to, i / Mathf.Max(1f, steps)); _stale |= _known.Sees(p.x, p.z, LooksFar); }
        }

        private bool MayOpen => menu.MayPause && !menu.IsOpen && player.isActiveAndEnabled && _self.Target == null && !_self.Fighter.IsDead && !player.StandsStill && player.Partner == null && !hud.Film && !hud.Quiet && hud.IsClear;

        private void Update()
        {
            if (_givesBack > 0 && --_givesBack == 0) menu.MayPause = true;
            if ((_since += Time.deltaTime) > LooksAgain && menu.MayPause)
            {
                _since = 0f;
                Vector3 here = player.transform.position;
                if (_known.Sees(here.x, here.z, LooksFar)) { _stale = true; Saved.Known = _known.Kept; }
            }
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool key = keys != null && keys.mKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame;
            if (_open && (key || keys != null && keys.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
            else if (!_open && key) Open();
            _shown = Mathf.MoveTowards(_shown, _open ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _canvas.enabled = _shown > 0f;
            if (!_canvas.enabled) return;
            _all.alpha = _shown;
            _look.SetFloat(Seen, _shown);
            _sheet.rectTransform.localScale = Vector3.one * Mathf.Lerp(.96f, 1f, Mathf.SmoothStep(0f, 1f, _shown));
            float beats = 1f + .10f * Mathf.Sin(Time.unscaledTime * 3.2f);
            foreach (Image m in _marks) m.rectTransform.localScale = Vector3.one * beats;
        }

        /// <returns>False when this is no moment for it.</returns>
        public bool Open()
        {
            if (_open || !MayOpen) return false;
            _open = true;
            menu.MayPause = false;
            GameTime.Paused = AudioListener.pause = true;
            Show();
            return true;
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            GameTime.Paused = AudioListener.pause = false;
            DeviceInput.WaitForRelease();
            _givesBack = 2;
        }

        private Vector2 Place(Vector3 at) => new Vector2((at.x - region.mapCorner.x) / region.mapWide, (at.z - region.mapCorner.y) / region.mapWide);

        private static void Put(RectTransform what, Vector2 at)
        {
            what.anchorMin = what.anchorMax = new Vector2(Mathf.Clamp(at.x, .015f, .985f), Mathf.Clamp(at.y, .015f, .985f));
        }

        private void Show()
        {
            if (_stale)
            {
                _stale = false;
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = _known[i % Explored.Fields, i / Explored.Fields] ? byte.MaxValue : (byte)0;
                _knownPicture.LoadRawTextureData(_pixels);
                _knownPicture.Apply(false);
            }
            Put(_him, Place(player.transform.position));
            _him.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
            for (int i = 0; i < _marks.Length; i++)
            {
                StoryPlace goal = i == Learns ? hud.Learns : i < hud.Goals.Count ? hud.Goals[i] : null;
                _marks[i].enabled = goal != null;
                if (goal != null) Put(_marks[i].rectTransform, Place(goal.transform.position));
            }
            for (int i = 0; i < _names.Length; i++) _names[i].enabled = _known.Knows(region.landmarks[i].at.x, region.landmarks[i].at.y);
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 5;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            _all = gameObject.AddComponent<CanvasGroup>();
            Image dark = Hud.Picture(transform, null, Vector2.zero);
            (dark.rectTransform.anchorMin, dark.rectTransform.anchorMax, dark.color) = (Vector2.zero, Vector2.one, new Color(.02f, .02f, .025f, .72f));

            _knownPicture = new Texture2D(Explored.Fields, Explored.Fields, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _sheet = new GameObject("Sheet", typeof(RectTransform)).AddComponent<RawImage>();
            _sheet.transform.SetParent(transform, false);
            _sheet.raycastTarget = false;
            _sheet.texture = region.map;
            _sheet.material = _look = new Material(chart);
            _look.SetTexture("_Paper", paper);
            _look.SetTexture("_Known", _knownPicture);
            _sheet.rectTransform.sizeDelta = Vector2.one * Wide;
            _sheet.rectTransform.anchoredPosition = new Vector2(0f, 14f);

            _names = new RawImage[region.landmarks.Length];
            for (int i = 0; i < _names.Length; i++)
            {
                _names[i] = new GameObject("Name of " + region.landmarks[i].name, typeof(RectTransform)).AddComponent<RawImage>();
                _names[i].transform.SetParent(_sheet.transform, false);
                (_names[i].texture, _names[i].uvRect, _names[i].raycastTarget) = (region.mapNames, RegionDefinition.NameAt(i), false);
                _names[i].rectTransform.sizeDelta = new Vector2(RegionDefinition.NameWide, RegionDefinition.NameHigh);
                Vector2 at = Place(new Vector3(region.landmarks[i].at.x, 0f, region.landmarks[i].at.y));
                Put(_names[i].rectTransform, at);
                _names[i].rectTransform.pivot = new Vector2(Mathf.Clamp(.5f, 1f - (1f - at.x) * Wide / RegionDefinition.NameWide, at.x * Wide / RegionDefinition.NameWide), 1f);
                _names[i].rectTransform.anchoredPosition = new Vector2(0f, -10f);
            }
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = Hud.Picture(_sheet.transform, i == Learns ? book : mark, new Vector2(52f, 52f));
                _marks[i].rectTransform.pivot = new Vector2(.5f, .08f);
            }
            Image him = Hud.Picture(_sheet.transform, Arrow(), new Vector2(34f, 34f));
            _him = him.rectTransform;
            Text below = Write(transform, "M   close", 22, new Color(1f, .97f, .90f, .85f));
            below.rectTransform.anchorMin = below.rectTransform.anchorMax = new Vector2(.5f, 0f);
            below.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            _canvas.enabled = false;
        }

        private static Text Write(Transform parent, string words, int size, Color colour)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            (text.text, text.fontSize, text.color, text.alignment, text.raycastTarget) = (words, size, colour, TextAnchor.MiddleCenter, false);
            text.fontStyle = FontStyle.Italic;
            text.rectTransform.sizeDelta = new Vector2(300f, 28f);
            return text;
        }

        /// <summary>Where he is and where he looks: a red arrowhead with a dark rim.</summary>
        private static Sprite Arrow()
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = Mathf.Abs(x + .5f - n * .5f), v = y + .5f;
                float outside = Mathf.Max((u * 2.3f + v - 60f) / 2.5f, (14f + (n * .5f - u) * .28f - v - 6f) / 1.04f); // two edges from the point, and a notch behind
                float a = Mathf.Clamp01(.5f - outside), inner = Mathf.Clamp01(.5f - outside - 4f);
                Color c = Color.Lerp(new Color(.12f, .03f, .02f), new Color(.80f, .13f, .07f), inner);
                c.a = a;
                pixels[y * n + x] = c;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, n, n), Vector2.one * .5f);
        }
    }
}
