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
        [SerializeField, Tooltip("The Vale; he has its map from the beginning.")] private RegionDefinition region;
        [SerializeField, Tooltip("The cedar forest: the burner's map, once Ren has taken it.")] private RegionDefinition forest;
        [SerializeField] private Material chart;
        [SerializeField] private Texture2D paper;
        [SerializeField] private Sprite mark, book;

        /// <summary>One land, its sheet, and what he has seen of it.</summary>
        private sealed class Page
        {
            public RegionDefinition Land;
            public Explored Known;
            public RawImage[] Names;
            /// <summary>It was painted by somebody who knew all of it.</summary>
            public bool Whole;
            public float High => Land.mapHigh > 0f ? Land.mapHigh : Land.mapWide;
            /// <summary>The sheet is broader than the land: what is known is kept in fields as long as they are wide on the paper.</summary>
            private float Broad => High / Land.mapWide;
            public void Begin(string kept) => Known = new Explored(Land.mapCorner.x * Broad, Land.mapCorner.y, High, kept);
            public bool Sees(Vector3 at, float far) => Known.Sees(at.x * Broad, at.z, far);
            public bool Knows(Vector2 at) => Known.Knows(at.x * Broad, at.y);
            public Vector2 Place(Vector3 at) => new Vector2((at.x - Land.mapCorner.x) / Land.mapWide, (at.z - Land.mapCorner.y) / High);
        }

        /// <summary>From here on he is in the forest; how far he looks round there, enough for the coarser fields.</summary>
        private const float ForestBegins = 95f, LooksFarther = 40f;
        private Page _vale, _wood, _page;
        private Text _below;
        private Explored _known => _vale.Known;
        private Texture2D _knownPicture;
        private readonly byte[] _pixels = new byte[Explored.Fields * Explored.Fields];
        private Combatant _self;
        private Canvas _canvas;
        private CanvasGroup _all;
        private RawImage _sheet;
        private Material _look;
        private RectTransform _him;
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
            (_vale, _wood) = (new Page { Land = region }, new Page { Land = forest, Whole = true });
            _page = _vale;
            Remember("");
            _wood.Begin("");
            Build();
        }

        /// <summary>What was known when the game was left; empty for a new story.</summary>
        public void Remember(string kept)
        {
            _vale.Begin(kept);
            _stale = true;
        }

        /// <summary>The same for the forest.</summary>
        public void RememberForest(string kept) => _wood.Begin(kept);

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
                if (_vale.Sees(here, LooksFar)) { _stale = true; Saved.Known = _known.Kept; }
                if (here.z > ForestBegins && _wood.Sees(here, LooksFarther)) Saved.KnownForest = _wood.Known.Kept;
            }
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool key = keys != null && keys.mKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame;
            if (_open && (key || keys != null && keys.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
            else if (!_open && key) Open();
            else if (_open && player.Pack.HasForestMap && (keys != null && (keys.aKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) || pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))) Turn(_page == _vale);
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
            Turn(player.Pack.HasForestMap && player.transform.position.z > ForestBegins);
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

        /// <summary>The sheet of the forest is the one that lies above.</summary>
        public bool ShowsForest => _page == _wood;

        /// <summary>The other sheet comes to lie above.</summary>
        public void Turn(bool toForest)
        {
            Page page = toForest ? _wood : _vale;
            _stale |= page != _page;
            _page = page;
            _sheet.texture = page.Land.map;
            _below.text = player.Pack.HasForestMap ? $"M   close          A  D   {(toForest ? "the Vale" : "the cedar road")}" : "M   close";
            Show();
        }

        private Vector2 Place(Vector3 at) => _page.Place(at);

        private static void Put(RectTransform what, Vector2 at)
        {
            what.anchorMin = what.anchorMax = new Vector2(Mathf.Clamp(at.x, .015f, .985f), Mathf.Clamp(at.y, .015f, .985f));
        }

        private void Show()
        {
            if (_stale)
            {
                _stale = false;
                for (int i = 0; i < _pixels.Length; i++) _pixels[i] = _page.Whole || _page.Known[i % Explored.Fields, i / Explored.Fields] ? byte.MaxValue : (byte)0;
                _knownPicture.LoadRawTextureData(_pixels);
                _knownPicture.Apply(false);
            }
            Put(_him, Place(player.transform.position));
            _him.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
            for (int i = 0; i < _marks.Length; i++)
            {
                StoryPlace goal = i == Learns ? hud.Learns : i < hud.Goals.Count ? hud.Goals[i] : null;
                _marks[i].enabled = goal != null && !(ShowsForest && i > 0);
                if (goal == null) continue;
                Vector3 at = goal.transform.position;
                // What he has to do in the forest begins with the road that leaves the Vale; on this sheet it is the end of it.
                if (ShowsForest && at.z < ForestBegins) at = new Vector3(CedarRoad.Fort.X, 0f, CedarRoad.Fort.Z);
                Put(_marks[i].rectTransform, Place(at));
            }
            foreach (Page page in new[] { _vale, _wood })
                for (int i = 0; i < page.Names.Length; i++) page.Names[i].enabled = page == _page && (page.Whole && !page.Land.landmarks[i].hidden || page.Knows(page.Land.landmarks[i].at));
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

            foreach (Page page in new[] { _vale, _wood }) Letter(page);
            for (int i = 0; i < _marks.Length; i++)
            {
                _marks[i] = Hud.Picture(_sheet.transform, i == Learns ? book : mark, new Vector2(52f, 52f));
                _marks[i].rectTransform.pivot = new Vector2(.5f, .08f);
            }
            Image him = Hud.Picture(_sheet.transform, Arrow(), new Vector2(34f, 34f));
            _him = him.rectTransform;
            _below = Write(transform, "M   close", 22, new Color(1f, .97f, .90f, .85f));
            _below.rectTransform.sizeDelta = new Vector2(700f, 28f);
            _below.rectTransform.anchorMin = _below.rectTransform.anchorMax = new Vector2(.5f, 0f);
            _below.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            _canvas.enabled = false;
        }

        private void Letter(Page page)
        {
            RegionDefinition land = page.Land;
            RawImage[] names = page.Names = new RawImage[land.landmarks.Length];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = new GameObject("Name of " + land.landmarks[i].name, typeof(RectTransform)).AddComponent<RawImage>();
                names[i].transform.SetParent(_sheet.transform, false);
                (names[i].texture, names[i].uvRect, names[i].raycastTarget) = (land.mapNames, RegionDefinition.NameAt(i), false);
                names[i].rectTransform.sizeDelta = new Vector2(RegionDefinition.NameWide, RegionDefinition.NameHigh);
                Vector2 at = page.Place(new Vector3(land.landmarks[i].at.x, 0f, land.landmarks[i].at.y));
                Put(names[i].rectTransform, at);
                names[i].rectTransform.pivot = new Vector2(Mathf.Clamp(.5f, 1f - (1f - at.x) * Wide / RegionDefinition.NameWide, at.x * Wide / RegionDefinition.NameWide), 1f);
                names[i].rectTransform.anchoredPosition = new Vector2(0f, -10f);
            }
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
