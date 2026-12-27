using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Almost nothing: a small mark where an enemy cut is about to arrive, and darkening edges as you bleed.
    /// Everything else is read from the bodies.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        private const string Controls =
            "The mouse is your sword hand: the blade guards wherever you hold it\n" +
            "Hold left button and sweep to cut in any direction     Quick click  Thrust\n" +
            "Right button  Pull back a cut\n" +
            "WASD  Move     Shift  Run     Space  Dodge\n" +
            "E  Talk, sit down     R  Draw sword     H  Hide help     Esc  Pause";

        [SerializeField] private Combatant player;
        [SerializeField] private Camera view;

        private Image _wound, _fade, _mark;
        private bool _wantsHelp = true;
        private float _pain;
        private Text _help, _message, _speaker, _speech, _offer;
        private float _fadeGoal = 1f;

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

        /// <summary>What somebody says, below in the middle. Empty takes it away.</summary>
        public void Say(string who, string line)
        {
            _speaker.text = who;
            _speech.text = line;
        }

        /// <summary>What the player can do here and now.</summary>
        public void Offer(string what) { if (_offer.text != what) _offer.text = what; }

        public void FadeIn() => _fadeGoal = 0f;
        public void FadeOut() => _fadeGoal = 1f;

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.hKey.wasPressedThisFrame) _wantsHelp = !_wantsHelp;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) SetPaused(!GameTime.Paused);
            if (GameTime.Paused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) SetPaused(false);

            float dt = Time.unscaledDeltaTime;
            Color fade = _fade.color;
            fade.a = Mathf.MoveTowards(fade.a, _fadeGoal, dt * 1.2f);
            _fade.color = fade;
            if (player.Fighter == null) return;

            Fighter me = player.Fighter;
            _help.enabled = _wantsHelp && player.Target == null && _speech.text.Length == 0; // the words of people come first
            float hurt = 1f - me.Health.Fraction;
            if (hurt > _pain + .01f) _pain = Mathf.Min(1f, hurt + .45f);
            _pain = Mathf.MoveTowards(_pain, hurt, dt * .6f);
            _wound.color = new Color(.22f, .01f, .01f, _pain * .85f);
            _message.text = GameTime.Paused ? "Paused. Click to continue" : me.IsDead ? "You have fallen" : "";
            UpdateMark(me, dt);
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

        private static void SetPaused(bool paused)
        {
            GameTime.Paused = paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        }

        private void Build()
        {
            _wound = Picture(transform, EdgeSprite(), Vector2.zero);
            Fill(_wound);
            _mark = Picture(transform, WedgeSprite(), new Vector2(34f, 11f));
            _mark.color = new Color(1f, .90f, .78f, 0f);

            _help = Label(Controls, 21, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-36f, 30f), new Vector2(1100f, 200f));
            _message = Label("", 46, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0f, 120f), new Vector2(1200f, 100f));
            _speech = Label("", 32, TextAnchor.UpperCenter, new Vector2(.5f, 0f), new Vector2(0f, 70f), new Vector2(1150f, 100f));
            _speaker = Label("", 24, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 176f), new Vector2(800f, 40f));
            _speaker.color = new Color(.96f, .80f, .55f, .95f);
            _offer = Label("", 22, TextAnchor.LowerCenter, new Vector2(.5f, 0f), new Vector2(0f, 30f), new Vector2(800f, 40f));
            _fade = Picture(transform, null, Vector2.zero);
            _fade.color = Color.black;
            Fill(_fade);
        }

        private static void Fill(Image image)
        {
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
        }

        private static Image Picture(Transform parent, Sprite sprite, Vector2 size)
        {
            var image = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.rectTransform.sizeDelta = size;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(string content, int size, TextAnchor align, Vector2 anchor, Vector2 position, Vector2 box)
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
