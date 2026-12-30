using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// The bag: B, and Ren kneels down, takes it from his back, rolls out his mat, sets the bag on it, undoes the knot and spreads the cloth open. Small things stay in the middle of it, what is large he lays beside it.
    /// The camera is before him and looks into it; the mouse leads his look from one thing to the next, and a few words come with it.
    /// The world goes on meanwhile. Whoever attacks makes him pack up. The course is <see cref="Unpacking"/>, the body and the places of all things <see cref="BagPosture"/>.
    /// </summary>
    [DefaultExecutionOrder(120)] // after the body, before the camera
    public sealed class BagView : MonoBehaviour
    {
        /// <summary>The middle of what he lays out before his knees, metres; how uneven the land may be there.</summary>
        private const float Ahead = .60f, Uneven = .20f, Pressed = .74f;
        private static readonly int LaidDown = Shader.PropertyToID("_LaidDown");

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private Menu menu;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private SandalMeeting meeting;
        [SerializeField] private ScrollView scroll;
        [SerializeField] private Material straw, hem;
        [SerializeField] private GameObject bag, rolled, coins, comb, sandal, arrow;
        [SerializeField] private AudioClip rustles, clinks;

        private sealed class Laid { public Transform Thing; public Belonging What; public Vector3 At; public Quaternion Turn; public Place Where; }
        /// <summary>In the bag, or on the mat, where a hand lays it.</summary>
        private enum Place { Bag, Scroll, Arrows }

        private readonly Unpacking _work = new Unpacking();
        private readonly List<Laid> _things = new List<Laid>();
        private readonly List<Belonging> _all = new List<Belonging>();
        private Combatant _self;
        private float _size, _share, _looks, _told;
        private BagMat _mat;
        private BagModel _bag;
        private Renderer _worn;
        private MaterialPropertyBlock _lit;
        private Light _light;
        private int _litAt = -1;
        private Vector3 _middle, _touches, _eye;
        private Quaternion _way;
        private Vector2 _pointer;
        private int _at;
        private bool _shown, _arrows;
        private int _heard;
        private Text _name, _words, _keys;
        private Image _shade;
        private CanvasGroup _page;

        public bool IsOpen => _work.IsOpen;
        public bool Going => _work.Going;
        public IReadOnlyList<Belonging> Things => _all;
        /// <summary>What he looks at.</summary>
        public Belonging Looks => _at >= 0 && _at < _things.Count ? _things[_at].What : null;
        /// <summary>For the check: where that lies, and the cloth.</summary>
        public Vector3 LiesAt => _things[_at].Thing.position;
        public Vector3 Middle => _middle;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _size = player.GetComponentInChildren<Animator>().transform.lossyScale.y;
            foreach (Renderer one in player.GetComponentsInChildren<Renderer>(true)) if (one.name == BagModel.Worn) _worn = one;
            _lit = new MaterialPropertyBlock();
            // What he looks at must be seen in the shade of the woods too.
            _light = new GameObject("Light on the bag").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            (_light.type, _light.range, _light.color, _light.shadows, _light.enabled) = (LightType.Point, 2.2f, new Color(1f, .93f, .82f), LightShadows.None, false);
            Build();
        }

        private void OnDisable() => Shader.SetGlobalVector(LaidDown, Vector4.zero);

        private bool May => menu.MayPause && !menu.IsOpen && player.isActiveAndEnabled && _self.Target == null && _self.Fighter.CanAct && !player.StandsStill && player.Partner == null && !player.Rides && !player.Labours && !player.Works
            && !player.PicksUp && !player.Sits && !talk.Busy && !hud.Film && !hud.Quiet && hud.IsClear;

        private void Update()
        {
            if (GameTime.Paused || !player.isActiveAndEnabled) return;
            PlayerIntent keys = player.Intent;
            if (!_work.Going)
            {
                if (keys.Bag && May && !Open()) Tell("No room here to lay anything down.");
                return;
            }
            if (_self.Target != null || Comes()) _work.Pack(true);
            else if (keys.Bag || keys.Dodge || keys.Move.sqrMagnitude > .5f && !_work.IsOpen) _work.Pack();
            if (!_work.IsOpen) return;
            Point(keys);
            if (keys.Talk && Looks.What == Belongs.Scroll) scroll.Open();
        }

        /// <summary>Somebody is after him and near.</summary>
        private bool Comes()
        {
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Target == _self && !all[i].Fighter.IsOut && _self.DistanceTo(all[i]) < 26f) return true;
            return false;
        }

        // ------------------------------------------------ laying it out
        /// <returns>False when there is no room.</returns>
        public bool Open()
        {
            if (!May || !Room(out _middle, out Vector3 toward)) return false;
            _way = Quaternion.LookRotation(toward);
            if (!player.Work(_work, player.transform.position, toward, Pose, () => Unpacking.Weight(_work.Laid))) return false;
            _work.LayOut();
            _eye = Eye();
            Lay();
            return true;
        }

        public void Close() => _work.Pack();

        /// <summary>Even land and nothing on it, ahead of him if it can be, else to one side.</summary>
        private bool Room(out Vector3 middle, out Vector3 toward)
        {
            Vector3 here = player.transform.position;
            foreach (float turned in new[] { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 140f, -140f, 180f })
            {
                toward = Quaternion.Euler(0f, turned, 0f) * player.transform.forward;
                middle = here + toward * (Ahead * _size);
                Vector3 across = Vector3.Cross(Vector3.up, toward);
                float least = here.y, most = here.y, sum = 0f;
                bool even = true;
                for (int i = 0; i < 12 && even; i++)
                {
                    Vector3 at = middle + across * (i % 4 * .37f - .47f) + toward * ((i / 4 - 1) * .27f);
                    even = Physics.Raycast(at + Vector3.up * .9f, Vector3.down, out RaycastHit hit, 1.5f, Layers.Scenery, QueryTriggerInteraction.Ignore);
                    (least, most, sum) = (Mathf.Min(least, hit.point.y), Mathf.Max(most, hit.point.y), sum + hit.point.y);
                }
                if (!even || most - least > Uneven) continue;
                middle.y = sum / 12f;
                if (Physics.CheckBox(middle + across * .08f + Vector3.up * .55f, new Vector3(.50f, .33f, .28f), Quaternion.LookRotation(toward), Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                return true;
            }
            (middle, toward) = (default, default);
            return false;
        }

        private void Lay()
        {
            _all.Clear();
            _all.AddRange(Baggage.Of(player.Pack, meeting.Mender != null && meeting.Mender.SandalTaken && !meeting.Mender.Told));
            _mat = BagMat.Make(straw, hem);
            _mat.Feel(InWorld(BagPosture.Begins + Vector3.up * Ground), _way);
            _bag = Instantiate(bag).GetComponent<BagModel>();
            _bag.Feel(InWorld(BagPosture.Stands + Vector3.up * Ground), _way);
            _arrows = false;
            foreach (Belonging one in _all)
                switch (one.What)
                {
                    case Belongs.Scroll: Put(one, rolled, Place.Scroll, default, 24f); break;
                    case Belongs.Comb: Put(one, comb, Place.Bag, new Vector2(.035f, .055f), 160f); break;
                    case Belongs.Sandal: Put(one, sandal, Place.Bag, new Vector2(-.070f, -.005f), 170f); break;
                    case Belongs.Coins: Purse(one); break;
                    case Belongs.Arrows: Bunch(one); break;
                }
            (_at, _heard) = (0, 0);
            _pointer = Spot(0);
            _touches = Touched(0);
        }

        private void Put(Belonging what, GameObject model, Place where, Vector2 at, float turned) =>
            _things.Add(new Laid { What = what, Thing = Instantiate(model).transform, Where = where, At = new Vector3(at.x, where == Place.Bag ? _bag.LiesAt(at.x, at.y, .03f) : BagModel.Floor, at.y), Turn = Quaternion.Euler(0f, turned, 0f) });

        private static readonly (float X, float Z, float Turned)[] Strings = { (.075f, -.035f, 20f), (.020f, -.075f, -70f), (.085f, .025f, 130f), (.005f, -.020f, 200f) };

        private void Purse(Belonging what)
        {
            var all = new GameObject("Purse");
            for (int i = 0; i < what.Count; i++)
            {
                Transform one = Instantiate(coins, all.transform).transform;
                one.localPosition = new Vector3(Strings[i].X - Strings[0].X, .006f * i, Strings[i].Z - Strings[0].Z);
                one.localRotation = Quaternion.Euler(0f, Strings[i].Turned, 0f);
            }
            _things.Add(new Laid { What = what, Thing = all.transform, At = new Vector3(Strings[0].X, _bag.LiesAt(Strings[0].X, Strings[0].Z, .04f), Strings[0].Z), Turn = Quaternion.identity });
        }

        private void Bunch(Belonging what)
        {
            var all = new GameObject("Arrows");
            for (int i = 0; i < what.Count; i++)
            {
                Transform one = Instantiate(arrow, all.transform).transform;
                float off = i - (what.Count - 1) * .5f;
                one.localPosition = new Vector3(off * .013f, .008f + .009f * (i % 2), .012f * Mathf.Sin(i * 2.4f));
                one.localRotation = Quaternion.Euler(0f, off * 1.1f, 40f * i);
            }
            _arrows = true;
            _things.Add(new Laid { What = what, Thing = all.transform, Where = Place.Arrows });
        }

        private float Ground => (_middle.y - player.transform.position.y) / _size;
        private Vector3 InWorld(Vector3 seen) => player.transform.position + _way * (seen * _size);

        /// <summary>Where a thing lies while all is open, as he sees it.</summary>
        private Vector3 Lies(int thing)
        {
            Laid one = _things[thing];
            return one.Where switch { Place.Scroll => BagPosture.Scroll(1f, Ground), Place.Arrows => BagPosture.Arrows(1f, Ground), _ => BagPosture.Bag(1f, Ground) + one.At / _size };
        }

        private Vector2 Spot(int thing) { Vector3 at = Lies(thing); return new Vector2(at.x, at.z) * _size; }

        /// <summary>The hand goes to what lies on the mat. At what lies in the cloth he only looks, the hand at its edge, so that it hides nothing.</summary>
        private Vector3 Touched(int thing) => _things[thing].Where == Place.Bag ? BagPosture.Bag(1f, Ground) + new Vector3(-BagPosture.Rests.x, BagPosture.Rests.y, BagPosture.Rests.z) / _size : Lies(thing) + new Vector3(.03f, .01f, -.05f);

        private Posture Pose() => BagPosture.At(_work.Laid, Ground, 1f / _size, _arrows, _touches);

        private void LateUpdate()
        {
            if (_told > 0f) _told -= GameTime.Step;
            if (_mat != null)
            {
                if (!_work.Going) Clear();
                else if (!GameTime.Paused) Shows();
            }
            Words();
        }

        private void Shows()
        {
            float laid = _work.Laid, ground = Ground, flat = Unpacking.Rolled(laid), opened = Unpacking.Opened(laid);
            bool off = laid > Unpacking.Off;
            if (_worn != null) _worn.enabled = !off;
            _mat.gameObject.SetActive(off);
            _bag.gameObject.SetActive(off);
            Vector3 begins = InWorld(BagPosture.Roll(laid, ground, out float turned));
            _mat.Lie(begins, _way * Quaternion.Euler(0f, turned, 0f), flat, Mathf.InverseLerp(Unpacking.Lies - .08f, Unpacking.Lies, laid));
            Vector3 stands = InWorld(BagPosture.Bag(laid, ground));
            float land = _mat.Land((BagPosture.Stands.x - BagPosture.Begins.x) * _size), set = Mathf.InverseLerp(Unpacking.Out, Unpacking.Stands, laid);
            stands.y += land * set;
            _bag.transform.SetPositionAndRotation(stands, _way * Quaternion.Euler(Mathf.Lerp(-40f, 0f, Mathf.InverseLerp(Unpacking.Off, Unpacking.Lies - .06f, laid)), 0f, 0f));
            _bag.Show(opened, set);
            for (int i = 0; i < _things.Count; i++)
            {
                Laid one = _things[i];
                bool lies = laid > Unpacking.Takes, seen = one.Where == Place.Arrows ? laid > Unpacking.Wide : laid > (Unpacking.Knot + Unpacking.Undone) * .5f; // the knot is still over it
                one.Thing.gameObject.SetActive(seen);
                if (!seen) continue;
                Vector3 at;
                Quaternion way = one.Turn;
                if (one.Where == Place.Bag) at = stands + _way * one.At;
                else if (one.Where == Place.Scroll)
                {
                    at = InWorld(BagPosture.Scroll(laid, ground)) + Vector3.up * (lies ? _mat.Land((BagPosture.ScrollLies.x - BagPosture.Begins.x) * _size) : land);
                    way = Quaternion.Slerp(Quaternion.Euler(0f, 78f, 0f), one.Turn, Mathf.InverseLerp(Unpacking.Takes, Unpacking.AllOut, laid));
                }
                else
                {
                    at = InWorld(BagPosture.Arrows(laid, ground)) + Vector3.up * (_mat.Land((BagPosture.ArrowsLie.x - BagPosture.Begins.x) * _size) * Mathf.InverseLerp(Unpacking.Takes, Unpacking.AllOut, laid));
                    way = Quaternion.Slerp(Quaternion.Euler(68f, 20f, 0f), Quaternion.Euler(0f, 74f, 0f), Mathf.InverseLerp(Unpacking.Wide + .02f, Unpacking.AllOut - .02f, laid));
                }
                one.Thing.SetPositionAndRotation(at, _way * way);
            }
            Shader.SetGlobalVector(LaidDown, new Vector4(_middle.x, _middle.y, _middle.z, Pressed * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, Unpacking.Lies, laid))));
            Sound(laid);
            _light.enabled = laid > Unpacking.Out;
            _light.intensity = 1.1f * Mathf.InverseLerp(Unpacking.Out, Unpacking.Wide, laid);
            _light.transform.position = _middle + Vector3.up * .95f + player.transform.forward * .35f;
            Lights(_work.IsOpen ? _at : -1);
            _touches = Vector3.Lerp(_touches, Touched(_at), 1f - Mathf.Exp(-7f * Time.deltaTime));
        }

        /// <summary>The mat, the cloth, and the coins.</summary>
        private void Sound(float laid)
        {
            int now = laid > Unpacking.Wide - .02f ? 3 : laid > Unpacking.Undone ? 2 : laid > Unpacking.Lies ? 1 : 0;
            if (now == _heard) return;
            _heard = now;
            if (now == 3 && _all.Exists(a => a.What == Belongs.Coins)) AudioSource.PlayClipAtPoint(clinks, _middle, .22f);
            else if (now is 1 or 2) AudioSource.PlayClipAtPoint(rustles, _middle, .5f);
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>What he looks at is a little lighter than the rest.</summary>
        private void Lights(int thing)
        {
            if (thing == _litAt) return;
            for (int i = 0; i < _things.Count; i++)
            {
                if (i != thing && i != _litAt) continue;
                foreach (Renderer one in _things[i].Thing.GetComponentsInChildren<Renderer>())
                {
                    Material[] all = one.sharedMaterials;
                    for (int k = 0; k < all.Length; k++)
                    {
                        if (i != thing) { one.SetPropertyBlock(null, k); continue; }
                        _lit.SetColor(BaseColor, all[k].GetColor(BaseColor) * 1.55f);
                        one.SetPropertyBlock(_lit, k);
                    }
                }
            }
            _litAt = thing;
        }

        private void Clear()
        {
            _light.enabled = false;
            Destroy(_mat.gameObject);
            Destroy(_bag.gameObject);
            (_mat, _bag, _litAt) = (null, null, -1);
            foreach (Laid one in _things) Destroy(one.Thing.gameObject);
            _things.Clear();
            if (_worn != null) _worn.enabled = true;
            Shader.SetGlobalVector(LaidDown, Vector4.zero);
        }

        // ------------------------------------------------ looking
        private bool _stepped;

        private void Point(in PlayerIntent keys)
        {
            // As the camera sees it: to the right is to the right on the screen.
            Transform view = cameraRig.View.transform;
            Vector3 right = Quaternion.Inverse(_way) * Vector3.ProjectOnPlane(view.right, Vector3.up).normalized, up = Vector3.Cross(right, Vector3.up);
            Vector2 OnTheMat(Vector2 seen) => new Vector2(right.x * seen.x + up.x * seen.y, right.z * seen.x + up.z * seen.y);
            _pointer += OnTheMat(keys.Look) * .012f;
            _pointer = new Vector2(Mathf.Clamp(_pointer.x, -.45f, .60f), Mathf.Clamp(_pointer.y, .35f, .90f));
            bool steps = keys.Move.sqrMagnitude > .3f;
            if (steps && !_stepped) Steps(OnTheMat(keys.Move));
            _stepped = steps;
            int best = _at;
            float least = Off(_at) - .015f; // it stays with what it has until another is clearly nearer
            for (int i = 0; i < _things.Count; i++) if (Off(i) < least) (best, least) = (i, Off(i));
            _at = best;
        }

        private float Off(int i) => Vector2.Distance(_pointer, Spot(i));

        /// <summary>With the keys: to the next thing on that side.</summary>
        private void Steps(Vector2 way)
        {
            int best = -1;
            float least = float.MaxValue;
            Vector2 from = Spot(_at);
            for (int i = 0; i < _things.Count; i++)
            {
                Vector2 to = Spot(i) - from;
                float along = Vector2.Dot(to, way.normalized), off = to.magnitude * 2f - along;
                if (i != _at && along > .01f && off < least) (best, least) = (i, off);
            }
            if (best >= 0) (_at, _pointer) = (best, Spot(best));
        }

        /// <summary>For the check: he looks at that.</summary>
        public void LookAt(int thing) => (_at, _pointer) = (thing, Spot(thing));

        // ------------------------------------------------ the camera and the words
        private bool _films;

        private void Films(bool wanted)
        {
            if (wanted == _films) return;
            if (wanted) { if (cameraRig.Director != null) return; cameraRig.Director = Film; hud.Quiet = true; }
            _films = wanted;
        }

        private static readonly Vector3[] Eyes = { new Vector3(.10f, 1.10f, .78f), new Vector3(-.55f, 1.12f, .62f), new Vector3(.70f, 1.12f, .60f) };

        /// <summary>Before him, so that his face, his hands and what lies there are seen; wherever there is room.</summary>
        private Vector3 Eye()
        {
            Vector3 from = _middle + Vector3.up * .5f;
            foreach (Vector3 one in Eyes)
            {
                Vector3 to = _middle + _way * one - from;
                if (!Physics.SphereCast(from, .16f, to.normalized, out _, to.magnitude, Layers.Scenery, QueryTriggerInteraction.Ignore)) return one;
            }
            return new Vector3(.10f, 1.25f, .45f);
        }

        /// <summary>Down on what lies there, and back again.</summary>
        private void Film(Camera view)
        {
            bool closer = _films;
            _share = Mathf.MoveTowards(_share, closer ? 1f : 0f, GameTime.Step / (closer ? 1.3f : .8f));
            if (!closer && _share <= 0f) { cameraRig.Director = null; hud.Quiet = false; return; }
            float share = Mathf.SmoothStep(0f, 1f, _share);
            Vector3 at = _middle + _way * new Vector3(_arrows ? .07f : -.03f, .05f, -.05f), eye = _middle + _way * _eye;
            view.transform.GetPositionAndRotation(out Vector3 behind, out Quaternion looks);
            view.transform.SetPositionAndRotation(Vector3.Lerp(behind, eye, share), Quaternion.Slerp(looks, Quaternion.LookRotation(at - eye), share));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 47f, share);
        }

        private void Tell(string what) => (_name.text, _words.text, _keys.text, _told) = ("", what, "", 2.2f);

        private void Words()
        {
            Films(_work.Going && !_work.Packs && _work.Laid > .06f);
            bool open = _work.IsOpen && !scroll.IsOpen && !menu.IsOpen;
            _page.alpha = Mathf.MoveTowards(_page.alpha, open || _told > 0f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            _shade.enabled = open;
            if (!open) { _shown = false; return; }
            Belonging what = Looks;
            if (_shown && _name.text == what.Looks.Name) return;
            _shown = true;
            (_name.text, _words.text) = (what.Looks.Name, what.Looks.Words);
            _keys.text = what.What == Belongs.Scroll ? "E  unroll it          B  pack up" : "B  pack up";
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;
            _page = gameObject.AddComponent<CanvasGroup>();
            _page.alpha = 0f;
            _shade = Hud.Picture(transform, Hud.HazeSprite(), new Vector2(1300f, 280f));
            _shade.color = new Color(0f, 0f, 0f, .55f);
            RectTransform low = _shade.rectTransform;
            low.anchorMin = low.anchorMax = new Vector2(.5f, 0f);
            low.anchoredPosition = new Vector2(0f, 130f);
            _name = Line(34, 190f, new Color(.98f, .80f, .50f, .98f));
            _words = Line(26, 140f, new Color(1f, .98f, .93f, .95f));
            _keys = Line(20, 62f, new Color(1f, .98f, .93f, .7f));
        }

        private Text Line(int size, float high, Color colour)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(transform, false);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            (text.fontSize, text.color, text.alignment, text.raycastTarget) = (size, colour, TextAnchor.MiddleCenter, false);
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, .8f);
            RectTransform at = text.rectTransform;
            at.anchorMin = at.anchorMax = new Vector2(.5f, 0f);
            at.anchoredPosition = new Vector2(0f, high);
            at.sizeDelta = new Vector2(1300f, 50f);
            return text;
        }
    }
}
