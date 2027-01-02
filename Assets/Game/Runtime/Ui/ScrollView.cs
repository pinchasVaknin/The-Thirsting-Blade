using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// The scroll of what Ren can do (<see cref="Skill"/>): K, or E when it lies before him. An old scroll that stays rolled up at both ends, in parts one after the other; the world waits.
    /// E on something he can: fire eats a hole into the paper, and behind it he is seen doing it. What he may still learn only glows. Paper, rolls and fire are drawn by Scroll.shader;
    /// what is written on the whole length is laid out here once, photographed, and given to it.
    /// </summary>
    [DefaultExecutionOrder(-60)] // before the menu, so that the key that closes it does not open the pause
    public sealed class ScrollView : MonoBehaviour
    {
        private const float HalfWide = 745f, HalfHigh = 338f, Column = 372f, Heading = 128f, Margin = 200f, Picture = 322f, PictureUp = 128f;
        /// <summary>Seconds the fire takes, one showing of a movement, and the pause after it.</summary>
        private const float Burns = 1.15f, Shows = 1.5f, Rests = .65f;
        private const int Frames = 25;

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private Menu menu;
        [SerializeField] private Material look;
        [SerializeField] private Sprite[] pictures;
        [SerializeField] private Texture2D[] films;
        [SerializeField] private AudioClip rustles, burns;

        private static readonly int Screen_ = Shader.PropertyToID("_Screen"), Sheet = Shader.PropertyToID("_Sheet"), Hole = Shader.PropertyToID("_Hole"), Moment = Shader.PropertyToID("_Moment"), Ink = Shader.PropertyToID("_Ink"), Film = Shader.PropertyToID("_Film");

        private Combatant _self;
        private Canvas _canvas;
        private Text _below;
        private Material _look;
        private RenderTexture _written;
        private AudioSource _rustle, _fire;
        private readonly float[] _places = new float[Skill.All.Count];
        private float _long, _shown, _middle, _moved, _burnt, _heat, _since;
        private bool _open, _stepped;
        private int _givesBack, _at, _lit = -1;

        public bool IsOpen => _open;
        /// <summary>He can do it: from the beginning, or because it was shown to him.</summary>
        public static bool Can(Skill one) => one.State == Skilled.Has || one.Picture == "charge" && Saved.Burns || one.Picture == "bow" && Saved.Breath;
        public Skill Looks => Skill.All[_at];
        /// <summary>He is seen behind the paper.</summary>
        public bool ShowsHim => _lit >= 0 && _burnt >= 1f;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            float at = Margin;
            for (int i = 0; i < Skill.All.Count; i++)
            {
                if (i == 0 || Skill.All[i].Part != Skill.All[i - 1].Part) at += Heading;
                _places[i] = at + Column * .5f;
                at += Column;
            }
            _long = at + Margin * .8f;
            Build();
        }

        private void OnDestroy()
        {
            Destroy(_look);
            if (_written != null) _written.Release();
        }

        private bool MayOpen => menu.MayPause && !menu.IsOpen && player.isActiveAndEnabled && _self.Target == null && !_self.Fighter.IsDead && !player.StandsStill && player.Partner == null && !hud.Film && hud.IsClear;

        private void Update()
        {
            if (_givesBack > 0 && --_givesBack == 0) menu.MayPause = true;
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Mouse mouse = Mouse.current;
            bool key = keys != null && keys.kKey.wasPressedThisFrame || pad != null && pad.dpad.right.wasPressedThisFrame && !_open;
            bool wakes = _open && _shown > .8f && (keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) || mouse != null && Application.isFocused && mouse.leftButton.wasPressedThisFrame || pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (_open && (key || keys != null && (keys.escapeKey.wasPressedThisFrame || keys.bKey.wasPressedThisFrame) || pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
            else if (!_open && key && !hud.Quiet) Open();
            else if (wakes) Wake();
            float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
            _shown = Mathf.MoveTowards(_shown, _open ? 1f : 0f, step * (_open ? .95f : 2.6f));
            _canvas.enabled = _shown > 0f;
            if (!_canvas.enabled)
            {
                if (_written != null) { _written.Release(); Destroy(_written); _written = null; }
                return;
            }
            if (_open) Point(keys, pad, mouse);
            Burn(step);
            Draw(step);
        }

        /// <returns>False when this is no moment for it.</returns>
        public bool Open()
        {
            if (_open || !MayOpen) return false;
            _open = true;
            menu.MayPause = false;
            GameTime.Paused = AudioListener.pause = true;
            _rustle.PlayOneShot(rustles, .7f * Saved.Sound);
            if (_written == null) Write();
            LookAt(_at);
            _middle = Shown(_at) + 190f; // it comes to rest while it is drawn open
            return true;
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            (_lit, _burnt, _heat) = (-1, 0f, 0f);
            _fire.Stop();
            GameTime.Paused = AudioListener.pause = false;
            DeviceInput.WaitForRelease();
            _givesBack = 2;
        }

        public void LookAt(int skill)
        {
            skill = Mathf.Clamp(skill, 0, Skill.All.Count - 1);
            if (skill != _at && _open) _rustle.PlayOneShot(rustles, .16f * Saved.Sound);
            _at = skill;
            _below.text = (Can(Looks) ? "E   wake it" : "") + (Can(Looks) ? "          " : "") + "A  D   further along          K   roll it up";
        }

        /// <summary>The paper takes fire at what he looks at.</summary>
        public void Wake()
        {
            if (_lit == _at && _heat > .3f) return;
            (_lit, _burnt, _since) = (_at, 0f, 0f);
            Texture2D film = System.Array.Find(films, f => f.name == "film_" + Looks.Picture);
            if (film != null) _look.SetTexture(Film, film);
            _fire.volume = 0f;
            _fire.Play();
        }

        private float Shown(int skill) => Mathf.Clamp(_places[skill], HalfWide + 70f, _long - HalfWide - 70f);

        private void Burn(float step)
        {
            // Whoever looks elsewhere lets it heal; so does what nobody has shown him yet.
            bool has = _lit >= 0 && Can(Skill.All[_lit]), goes = _lit == _at && _open && (has || _since < .75f);
            _since += step;
            _burnt = Mathf.MoveTowards(_burnt, goes ? has ? 1f : .13f : 0f, step / (goes ? has ? Burns : 5f : .7f));
            _heat = Mathf.MoveTowards(_heat, goes ? has ? Mathf.Lerp(1f, .62f, Mathf.InverseLerp(Burns, Burns + 1f, _since)) : .75f : 0f, step * (goes ? 3f : 1.3f));
            if (_lit >= 0 && !goes && _burnt <= 0f && _heat <= 0f) _lit = -1;
            _fire.volume = _heat * .55f * Saved.Sound;
            if (_heat <= 0f && _fire.isPlaying) _fire.Stop();
        }

        private void Draw(float step)
        {
            _middle = Mathf.Lerp(_middle, Shown(_at), 1f - Mathf.Exp(-6.5f * step));
            float open = 1f - Mathf.Pow(1f - _shown, 3f);
            Vector2 size = ((RectTransform)transform).rect.size;
            float time = Time.unscaledTime % 600f, moment = Mathf.Max(0f, _since - Burns * .55f) % (Shows + Rests);
            _look.SetVector(Screen_, size);
            _look.SetVector(Sheet, new Vector4(Mathf.Lerp(18f, Mathf.Min(HalfWide, size.x * .5f - 90f), open), HalfHigh, _middle, _long));
            _look.SetVector(Hole, new Vector4(_lit < 0 ? -9999f : _places[_lit], PictureUp + 12f, Mathf.SmoothStep(0f, 1f, _burnt), _heat));
            _look.SetVector(Moment, new Vector4(time, Mathf.Min(1f, moment / Shows) * (Frames - 1), Mathf.Clamp01(_shown * 5f), _places[_at]));
            _below.enabled = _open && _shown > .8f;
        }

        private void Point(Keyboard keys, Gamepad pad, Mouse mouse)
        {
            float steps = pad != null ? pad.leftStick.ReadValue().x : 0f;
            if (keys != null) steps += (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
            if (Mathf.Abs(steps) > .5f && !_stepped) LookAt(_at + (steps > 0f ? 1 : -1));
            _stepped = Mathf.Abs(steps) > .5f;
            if (mouse == null || !Application.isFocused) return;
            // The hand draws it along: so far for one picture, and a little more before it lets go of the one it has.
            _moved += mouse.delta.ReadValue().x * Saved.Mouse - Mathf.Sign(mouse.scroll.ReadValue().y) * (Mathf.Abs(mouse.scroll.ReadValue().y) > .01f ? 300f : 0f);
            _moved = Mathf.MoveTowards(_moved, 0f, 40f * Time.unscaledDeltaTime);
            if (Mathf.Abs(_moved) < 260f) return;
            LookAt(_at + (_moved > 0f ? 1 : -1));
            _moved = 0f;
        }

        // ------------------------------------------------ what is written

        private static readonly Color Brush = new Color(.10f, .070f, .055f), Seal = new Color(.60f, .10f, .055f);

        /// <summary>The whole length as one picture, dark on white. It is there only as long as the scroll is open.</summary>
        private void Write()
        {
            var far = new GameObject("Writing") { layer = 5 };
            far.transform.position = new Vector3(0f, -4000f, 0f);
            var page = far.AddComponent<Canvas>();
            page.renderMode = RenderMode.WorldSpace;
            ((RectTransform)far.transform).sizeDelta = new Vector2(_long, HalfHigh * 2f);
            Font hand = Font.CreateDynamicFontFromOSFont(new[] { "Gabriola", "Palatino Linotype", "Georgia" }, 60);
            for (int i = 0; i < Skill.All.Count; i++)
            {
                Skill one = Skill.All[i];
                float x = _places[i] - _long * .5f, strong = Can(one) ? 1f : one.State == Skilled.MayLearn ? .50f : .65f;
                if (i == 0 || one.Part != Skill.All[i - 1].Part)
                {
                    float at = x - Column * .5f - Heading * .5f;
                    Image line = Put(page.transform, null, new Vector2(3f, 540f), new Vector2(at + 40f, 0f), new Color(Seal.r, Seal.g, Seal.b, .55f));
                    line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, .4f);
                    Text part = Line(page.transform, hand, 66, Seal, new Vector2(560f, 90f), new Vector2(at - 4f, 0f));
                    part.text = Skill.Called(one.Part);
                    part.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
                string called = "skill_" + (one.Picture ?? "blot" + i % 4);
                Put(page.transform, System.Array.Find(pictures, p => p.name == called), new Vector2(Picture, Picture), new Vector2(x, PictureUp), new Color(1f, 1f, 1f, strong));
                Text name = Line(page.transform, hand, 58, Brush, new Vector2(Column, 60f), new Vector2(x, -92f));
                name.text = one.State == Skilled.Unknown ? "" : one.Name;
                name.color = new Color(Brush.r, Brush.g, Brush.b, Mathf.Max(.78f, strong));
                Text words = Line(page.transform, hand, 36, Brush, new Vector2(Column - 34f, 180f), new Vector2(x, -238f));
                words.text = one.Words;
                (words.alignment, words.horizontalOverflow, words.lineSpacing) = (TextAnchor.UpperCenter, HorizontalWrapMode.Wrap, .78f);
                words.color = new Color(Brush.r, Brush.g, Brush.b, Mathf.Max(.84f, strong));
            }
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.enabled = false;
            eye.transform.position = far.transform.position + Vector3.back * 10f;
            (eye.orthographic, eye.orthographicSize, eye.aspect, eye.nearClipPlane, eye.farClipPlane) = (true, HalfHigh, _long / (HalfHigh * 2f), 1f, 20f);
            (eye.clearFlags, eye.backgroundColor, eye.cullingMask) = (CameraClearFlags.SolidColor, Color.white, 1 << 5);
            _written = new RenderTexture(Mathf.RoundToInt(_long), Mathf.RoundToInt(HalfHigh * 2f), 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Scroll", wrapMode = TextureWrapMode.Clamp };
            eye.targetTexture = _written;
            page.worldCamera = eye;
            Canvas.ForceUpdateCanvases();
            eye.Render();
            eye.targetTexture = null;
            _look.SetTexture(Ink, _written);
            far.SetActive(false);
            Destroy(eye.gameObject);
            Destroy(far);
        }

        private static Image Put(Transform page, Sprite picture, Vector2 size, Vector2 at, Color colour)
        {
            Image image = Hud.Picture(page, picture, size);
            (image.rectTransform.anchoredPosition, image.color, image.gameObject.layer) = (at, colour, 5);
            return image;
        }

        private static Text Line(Transform page, Font font, int size, Color colour, Vector2 box, Vector2 at)
        {
            var text = new GameObject("Text", typeof(RectTransform)) { layer = 5 }.AddComponent<Text>();
            text.transform.SetParent(page, false);
            (text.font, text.fontSize, text.color, text.alignment, text.raycastTarget) = (font, size, colour, TextAnchor.MiddleCenter, false);
            (text.horizontalOverflow, text.verticalOverflow) = (HorizontalWrapMode.Overflow, VerticalWrapMode.Overflow);
            (text.rectTransform.sizeDelta, text.rectTransform.anchoredPosition) = (box, at);
            return text;
        }

        private void Build()
        {
            _look = new Material(look);
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 6;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            _rustle = gameObject.AddComponent<AudioSource>();
            _fire = gameObject.AddComponent<AudioSource>();
            foreach (AudioSource one in new[] { _rustle, _fire }) (one.ignoreListenerPause, one.playOnAwake) = (true, false);
            (_fire.clip, _fire.loop) = (burns, true);
            var all = new GameObject("Paper", typeof(RectTransform)).AddComponent<RawImage>();
            all.transform.SetParent(transform, false);
            (all.rectTransform.anchorMin, all.rectTransform.anchorMax, all.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
            (all.material, all.raycastTarget) = (_look, false);
            _below = Line(transform, Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 20, new Color(1f, .97f, .90f, .7f), new Vector2(900f, 40f), new Vector2(0f, -450f));
            _below.fontStyle = FontStyle.Italic;
            _canvas.enabled = false;
        }
    }
}
