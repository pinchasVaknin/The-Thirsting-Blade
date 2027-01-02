using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Little: Ren's life and breath as a sword, what there is to do and a mark over the place, a small sign where an enemy cut is about to arrive.
    /// How the other one is doing is read from his body.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        private const string Controls =
            "The mouse is your sword hand: the blade guards wherever you hold it\n" +
            "Hold left button and sweep to cut in any direction     Quick click  Thrust\n" +
            "Right button  Pull back a cut     Kept down  Hold it until the steel burns\n" +
            "WASD  Move     Shift  Run     Space  Dodge, over a fence     Q  Kick     Ctrl  Stoop\n" +
            "E  Talk, sit down     R  Draw sword     B  Bag     K  Scroll     M  Map     H  Hide help     Esc  Pause";
        private const string RiderControls = "W  Ahead     Shift  Gallop     S  Slow down, stop\nA D  Turn     E  Get off     M  Map     H  Hide help     Esc  Pause";
        private const string BowControls = "Left button kept down  Draw     Let go  Shoot     Right button  Let it down\nT  Put the bow away     R  Sword     Ctrl  Stoop     Space  Dodge\nE  Take an arrow back     M  Map     H  Hide help     Esc  Pause", HasABow = "\nT  Take the bow in hand";
        private const string Whistle = "\nC  Whistle for the horse";

        [SerializeField] private Combatant player;
        [SerializeField] private Camera view;
        [SerializeField] private Material life;
        [SerializeField] private TextAsset shards;
        [SerializeField] private Sprite way, book, aim;
        [SerializeField] private Sprite[] found;

        private Image _wound, _fade, _mark;
        private float _pain;
        private Text _help, _message, _speaker, _speech, _offer;
        private float _fadeGoal = 1f;
        private Text _tale, _taleBelow;
        private bool _telling;
        private TaskPanel _tasks;
        private LessonPanel _lesson;
        private LifeSword _life;
        private WayMark[] _ways;
        private WayMark _learn;
        private ArrowMark[] _arrows;
        private FoundCard _found;
        private readonly StoryPlace[] _goals = new StoryPlace[2];
        private Image _above, _below, _skip;
        private float _film;

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            Build();
        }

        /// <summary>What is being said now.</summary>
        public string Speech => _speech.text;
        /// <summary>What somebody says, below in the middle. Empty takes it away.</summary>
        public void Say(string who, string line)
        {
            _speaker.text = who;
            _speech.text = line;
        }

        /// <summary>What there is to do, at the top left.</summary>
        public void ToDo(System.Collections.Generic.List<Task> tasks)
        {
            _tasks.Set(tasks);
            for (int i = 0; i < _goals.Length; i++) _goals[i] = i < tasks.Count ? StoryPlace.Find(tasks[i].At) : null;
        }

        /// <summary>Where it is, for the map; null for nothing.</summary>
        public System.Collections.Generic.IReadOnlyList<StoryPlace> Goals => _goals;

        /// <summary>Where something can be learned, whatever the story wants; null when there is nothing.</summary>
        public StoryPlace Learns { get; set; }

        /// <summary>The lesson that is going on; null for none.</summary>
        public Lesson Lesson { get => _lesson.Lesson; set => _lesson.Lesson = value; }

        public bool LessonRunDown { set => _lesson.RunDown = value; }

        /// <summary>What he has just found.</summary>
        public void Found(params Find[] finds) => _found.Show(finds);

        /// <summary>The bows that are drawn against him.</summary>
        public System.Collections.Generic.IReadOnlyList<ArrowMark> Arrows => _arrows;

        /// <summary>How far the sword has him, 0..1.</summary>
        public float Corruption { get; set; }

        /// <summary>What the player can do here and now.</summary>
        public string Offered => _offer.text;
        public void Offer(string what) { if (_offer.text != what) _offer.text = what; }

        /// <summary>What the sword can do here with its button kept down: a line of its own, so that nothing else takes its place. Empty words of whoever wrote it take it away.</summary>
        public void Hold(object by, string what)
        {
            if (what.Length > 0) _holdOf = by;
            else if (_holdOf != by) return;
            else _holdOf = null;
            if (_hold.text != what) _hold.text = what;
        }
        public string Held => _hold.text;
        private object _holdOf;
        private Text _hold;

        /// <summary>Words on the black screen, and smaller ones below; empty takes them away.</summary>
        public void Tell(string words, string below = "", bool upright = false)
        {
            _telling = words.Length > 0;
            if (!_telling) return; // they fade
            _tale.text = words;
            _tale.fontStyle = upright ? FontStyle.Normal : FontStyle.Italic;
            _taleBelow.text = below;
        }

        /// <summary>He sits on the horse; he has one.</summary>
        public bool Riding { set { if (_riding != value) { _riding = value; WriteHelp(); } } }
        public bool HasHorse { set { if (_hasHorse != value) { _hasHorse = value; WriteHelp(); } } }
        private bool _riding, _hasHorse, _hasBow, _bowInHand;
        public bool HasBow { set { if (_hasBow != value) { _hasBow = value; WriteHelp(); } } }
        public bool BowInHand { set { if (_bowInHand != value) { _bowInHand = value; WriteHelp(); } } }
        private void WriteHelp()
        {
            if (_help == null) return;
            string on = _hasHorse && _hasBow ? HasABow + "     " + Whistle.Substring(1) : _hasHorse ? Whistle : _hasBow ? HasABow : "";
            _help.text = _riding ? RiderControls : _bowInHand ? BowControls : Controls + on;
        }

        /// <summary>The mark in the middle where the arrow goes: how much of it is seen, how far the string is drawn, and whether he may shoot there. And how many arrows he has left.</summary>
        public void Aiming(float shown, float drawn, bool free, int arrows, float told)
        {
            bool hidden = Quiet || Film || GameTime.Paused;
            shown = hidden ? 0f : shown;
            for (int i = 0; i < _cross.Length; i++)
            {
                Image one = _cross[i];
                one.enabled = shown > .01f;
                if (!one.enabled) continue;
                one.color = free ? new Color(1f, .98f, .93f, shown * (i == 0 ? .95f : .35f + .55f * drawn)) : new Color(.85f, .25f, .18f, shown * .9f);
                if (i > 0) one.rectTransform.anchoredPosition = Quaternion.Euler(0f, 0f, 120f * i - 30f) * Vector3.right * Mathf.Lerp(34f, 14f, drawn);
            }
            _quiver.enabled = told > .01f && !hidden;
            if (!_quiver.enabled) return;
            _quiver.color = new Color(1f, .98f, .93f, .9f * told);
            if (_counted == arrows) return;
            _counted = arrows;
            _quiver.text = arrows == 0 ? "No arrows left" : arrows == 1 ? "1 arrow" : arrows + " arrows";
        }

        private readonly Image[] _cross = new Image[4];
        private Text _quiver;
        private int _counted = -1;

        /// <summary>A moment without help on the screen.</summary>
        public bool Quiet { get; set; }

        /// <summary>How far the key has been held to skip a conversation, 0..1.</summary>
        public float Skips { get; set; }

        /// <summary>A conversation is filmed: dark bands above and below.</summary>
        public bool Film { get; set; }

        public bool IsDark => _fade.color.a >= 1f;
        public bool IsClear => _fade.color.a <= 0f;

        public void FadeIn() => _fadeGoal = 0f;
        public void FadeOut() => _fadeGoal = 1f;
        /// <summary>Black now, however slowly the pictures come: something changes that nobody may see change.</summary>
        public void Darken()
        {
            _fadeGoal = 1f;
            _fade.color = Color.black;
            _fade.enabled = true;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.hKey.wasPressedThisFrame) Saved.Help = !Saved.Help;

            float dt = GameTime.Step;
            Color fade = _fade.color;
            fade.a = Mathf.MoveTowards(fade.a, _fadeGoal, dt * 1.2f);
            _fade.color = fade;
            _fade.enabled = fade.a > 0f;
            Color tale = _tale.color;
            tale.a = Mathf.MoveTowards(tale.a, _telling ? .92f : 0f, dt * .9f);
            _tale.color = _taleBelow.color = tale;
            _film = Mathf.MoveTowards(_film, Film ? 1f : 0f, dt * 2.8f);
            _above.enabled = _below.enabled = _film > 0f;
            if (_film > 0f) _above.rectTransform.sizeDelta = _below.rectTransform.sizeDelta = new Vector2(0f, Band * Mathf.SmoothStep(0f, 1f, _film));
            _skip.enabled = Skips > .08f;
            if (_skip.enabled) _skip.rectTransform.sizeDelta = new Vector2(300f * Mathf.Clamp01(Skips), 3f);
            bool away = Quiet || Film || GameTime.Paused || _fadeGoal > 0f || _telling, busy = away || player.Target != null || _speech.text.Length > 0;
            _hold.enabled = !away;
            _tasks.Tick(dt, busy);
            _found.Tick(dt, away);
            for (int i = 0; i < _ways.Length; i++) _ways[i].Tick(dt, _goals[i], view, player.transform.position, away || player.Target != null);
            _learn.Tick(dt, Learns, view, player.transform.position, away || player.Target != null);
            _lesson.Tick(dt, away);
            if (player.Fighter == null) return;
            Warn(dt, away || player.Fighter.IsDead);

            Fighter me = player.Fighter;
            _life.Tick(dt, me, Corruption, away);
            _help.enabled = Saved.Help && !Quiet && !Film && !GameTime.Paused && player.Target == null && _speech.text.Length == 0 && _offer.text.Length < 40; // the words of people come first, and a long offer reaches into it
            float hurt = 1f - me.Health.Fraction;
            if (hurt > _pain + .01f) _pain = Mathf.Min(1f, hurt + .45f);
            _pain = Mathf.MoveTowards(_pain, hurt, dt * .6f);
            _wound.color = new Color(.22f, .01f, .01f, _pain * .85f);
            _wound.enabled = _pain > 0f;
            _message.text = me.IsDead ? "You have fallen" : "";
            UpdateMark(me, dt);
        }

        /// <summary>Every bow that is drawn against him has a mark of its own.</summary>
        private void Warn(float dt, bool hidden)
        {
            for (int i = 0; i < Bow.All.Count && !hidden; i++)
            {
                Bow bow = Bow.All[i];
                if (bow.Threat == Threat.None || bow.Mark != player) continue;
                ArrowMark free = null;
                foreach (ArrowMark one in _arrows)
                {
                    if (one.Bow == bow) { free = null; break; }
                    if (one.Bow == null) free ??= one;
                }
                free?.TakeUp(bow);
            }
            foreach (ArrowMark one in _arrows) one.Tick(dt, view, hidden);
        }

        private void UpdateMark(Fighter me, float dt)
        {
            Combatant target = player.Target;
            bool warned = target != null && !me.IsDead && target.Fighter.State == CombatState.Windup;
            Color color = _mark.color;
            color.a = Mathf.MoveTowards(color.a, warned ? .8f : 0f, dt * (warned ? 9f : 5f));
            _mark.color = color;
            if (!warned) return;
            Vector3 screen = view.WorldToScreenPoint(target.transform.position + Vector3.up * 1.3f);
            // On the side the blade will arrive from, which is also where to hold your own.
            BladeLine strike = target.Fighter.Line;
            float side = BladeLines.GuardAgainst(strike).Angle;
            Vector3 offset = strike.IsThrust ? Vector3.zero : Quaternion.Euler(0f, 0f, -side) * Vector3.up * (78f * transform.localScale.x);
            _mark.rectTransform.position = new Vector3(screen.x, screen.y, 0f) + offset;
            _mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -side);
            _mark.rectTransform.sizeDelta = strike.IsThrust ? new Vector2(12f, 12f) : new Vector2(34f, 11f);
        }

        private void Build()
        {
            _wound = Picture(transform, EdgeSprite(), Vector2.zero);
            Fill(_wound);
            _mark = Picture(transform, WedgeSprite(), new Vector2(34f, 11f));
            _mark.color = new Color(1f, .90f, .78f, 0f);

            for (int i = 0; i < _cross.Length; i++)
            {
                _cross[i] = Picture(transform, HazeSprite(), i == 0 ? new Vector2(8f, 8f) : new Vector2(16f, 4.5f));
                _cross[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, 120f * i - 30f);
                _cross[i].enabled = false;
            }
            _quiver = Label("", 24, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 128f), new Vector2(500f, 40f));
            _quiver.enabled = false;

            _ways = new[] { new WayMark(transform, way), new WayMark(transform, way) };
            _learn = new WayMark(transform, book, 4.9f);
            _arrows = new[] { new ArrowMark(transform, aim), new ArrowMark(transform, aim), new ArrowMark(transform, aim) };
            _life = new LifeSword(transform, life, shards);
            _above = BandAt(1f);
            _below = BandAt(0f);
            _help = Label(Controls, 21, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-36f, 30f), new Vector2(1100f, 200f));
            _message = Label("", 46, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0f, 120f), new Vector2(1200f, 100f));
            _speech = Label("", 32, TextAnchor.UpperCenter, new Vector2(.5f, 0f), new Vector2(0f, 70f), new Vector2(1150f, 100f));
            _speaker = Label("", 24, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 176f), new Vector2(800f, 40f));
            _speaker.color = new Color(.96f, .80f, .55f, .95f);
            _offer = Label("", 22, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 30f), new Vector2(800f, 40f));
            _hold = Label("", 22, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 62f), new Vector2(800f, 40f));
            _skip = Picture(transform, null, Vector2.zero);
            _skip.color = new Color(.96f, .80f, .55f, .95f);
            _skip.rectTransform.anchorMin = _skip.rectTransform.anchorMax = new Vector2(.5f, 0f);
            _skip.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            _tasks = new TaskPanel(this);
            _lesson = new LessonPanel(this);
            _found = new FoundCard(this, HazeSprite(), found);
            _fade = Picture(transform, null, Vector2.zero);
            _fade.color = Color.black;
            Fill(_fade);
            _tale = Label("", 38, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0f, 20f), new Vector2(1300f, 260f));
            _taleBelow = Label("", 24, TextAnchor.UpperCenter, new Vector2(.5f, .5f), new Vector2(0f, -90f), new Vector2(1300f, 60f));
            _taleBelow.fontStyle = FontStyle.Italic;
            _tale.color = _taleBelow.color = new Color(1f, .98f, .93f, 0f);
        }

        private const float Band = 128f;

        private Image BandAt(float side)
        {
            Image band = Picture(transform, null, Vector2.zero);
            band.color = Color.black;
            RectTransform rect = band.rectTransform;
            (rect.anchorMin, rect.anchorMax, rect.pivot) = (new Vector2(0f, side), new Vector2(1f, side), new Vector2(.5f, side));
            return band;
        }

        private static void Fill(Image image)
        {
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
        }

        internal static Image Picture(Transform parent, Sprite sprite, Vector2 size)
        {
            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.rectTransform.sizeDelta = size;
            image.raycastTarget = false;
            return image;
        }

        internal Text Label(string content, int size, TextAnchor align, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(transform, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.lineSpacing = 1.2f;
            text.alignment = align;
            text.color = new Color(1f, .98f, .93f, .92f);
            text.raycastTarget = false;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, .8f);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            return text;
        }

        /// <summary>Clear in the middle, solid toward the edges of the screen.</summary>
        private static Sprite EdgeSprite()
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2f - 1f, v = (y + .5f) / n * 2f - 1f;
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1.35f, Mathf.Sqrt(u * u + v * v))));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, n, n), Vector2.one * .5f);
        }

        /// <summary>Solid in the middle, nothing at the edges: a shade behind words.</summary>
        internal static Sprite HazeSprite()
        {
            const int n = 32;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = Mathf.Abs((x + .5f) / n * 2f - 1f), v = Mathf.Abs((y + .5f) / n * 2f - 1f);
                pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.45f, 1f, u)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.45f, 1f, v)));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, n, n), Vector2.one * .5f);
        }

        /// <summary>A soft brush-stroke arc, thick in the middle and pointed at the ends.</summary>
        private static Sprite WedgeSprite()
        {
            const int w = 96, h = 32;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) / w * 2f - 1f, v = (y + .5f) / h * 2f - 1f;
                float distance = Mathf.Abs(v - (.35f - .9f * u * u)) - .42f * (1f - u * u);
                pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(-distance * 7f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, w, h), Vector2.one * .5f);
        }
    }
}
