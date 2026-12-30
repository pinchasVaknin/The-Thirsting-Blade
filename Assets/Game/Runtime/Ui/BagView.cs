using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// The bag: B, and Ren kneels down, takes it from his back, rolls out his mat, sets the bag on it, undoes the knot and spreads the cloth open. Small things stay in it, scroll and arrows he lays beside it; pelts and knives were rolled up in the mat. Every kind has its own place (<see cref="BagPlaces"/>).
    /// It is seen with his own eyes. A pointer goes with the mouse: what it points at is lighter, and beside it a small scroll unrolls in the air, fire goes over it from its middle and leaves the words there: what it is, how many there are and what it is for.
    /// The world goes on meanwhile. Whoever attacks makes him pack up. The course is <see cref="Unpacking"/>, the body and the places of all things <see cref="BagPosture"/>.
    /// </summary>
    [DefaultExecutionOrder(120)] // after the body, before the camera
    public sealed class BagView : MonoBehaviour
    {
        /// <summary>The middle of what he lays out before his knees, metres; how uneven the land may be there.</summary>
        private const float Ahead = .60f, Uneven = .20f, Pressed = .86f;
        /// <summary>What lies in the open cloth, above its foot.</summary>
        private const float OnTheCloth = .013f;
        private static readonly int LaidDown = Shader.PropertyToID("_LaidDown");

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private Menu menu;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private SandalMeeting meeting;
        [SerializeField] private ScrollView scroll;
        [SerializeField] private Material straw, hem, paper;
        [SerializeField] private GameObject bag, rolled, coins, comb, sandal, map, fang, meat, wolf, bear, oldKnife, hunterKnife, arrow;
        [SerializeField] private AudioClip rustles, clinks;

        private sealed class Laid { public Transform Thing; public Belonging What; public BagPlaces.Spot Spot; public Bounds Box; public float Land; }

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
        private Vector3 _middle, _touches, _eye, _tips;
        private Transform _head;
        private Vector3 _ahead, _up;
        private SwordAnimator _sword;
        private HangingCloth _skirt;
        private float _open;
        private Quaternion _way;
        /// <summary>On the screen, 0 to 1.</summary>
        private Vector2 _pointer;
        private RectTransform _arrow;
        private int _at;
        private string _shown;
        private bool _arrows;
        private int _heard;
        private Text _name, _says, _words, _keys;
        private RectTransform _card, _uncovers;
        private Material _sheet;
        private Belonging _written;
        private float _unrolled, _burns;
        private Image _shade;
        private CanvasGroup _page;

        /// <summary>For the check: as if he had the sandal of the boy.</summary>
        public bool WithSandal { get; set; }

        public bool IsOpen => _work.IsOpen;
        public bool Going => _work.Going;
        public IReadOnlyList<Belonging> Things => _all;
        /// <summary>What the pointer is on, or nothing.</summary>
        public Belonging Looks => _at >= 0 && _at < _things.Count ? _things[_at].What : null;
        /// <summary>For the check: where that lies, and the cloth.</summary>
        public Vector3 LiesAt => Looks != null ? Top(_at) : Vector3.zero;
        public string Tells => $"{_things.Count} things, pointer {_pointer}, open {IsOpen}, going {Going}, hurries {_work.Hurries}, target {(_self.Target != null ? _self.Target.name : "-")}, after him {Comes()}";
        public Vector2 Pointer => _pointer;
        /// <summary>What is written on the small scroll, once it is open.</summary>
        public string Written => _unrolled >= .99f && _burns >= Uncovers ? _name.text + ": " + _says.text : "";
        public float Unrolled => _unrolled;
        /// <summary>His own face before his eyes: that must never be.</summary>
        public bool SeesHimself { get; private set; }
        /// <summary>How far ahead the picture looks: 0 straight down, below it back at him.</summary>
        public float LooksAhead => _share <= .9f ? 1f : Vector3.Dot(cameraRig.View.transform.forward, _way * Vector3.forward);
        public int SeenAt(int thing) => _things[thing].Thing.childCount;
        public Vector3 Middle => _middle;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            var body = player.GetComponentInChildren<Animator>();
            (_size, _head) = (body.transform.lossyScale.y, body.GetBoneTransform(HumanBodyBones.Head));
            (_ahead, _up) = (_head.InverseTransformDirection(body.transform.forward), _head.InverseTransformDirection(body.transform.up)); // he stands upright now
            foreach (Renderer one in player.GetComponentsInChildren<Renderer>(true)) if (one.name == BagModel.Worn) _worn = one;
            _sword = player.GetComponent<SwordAnimator>();
            _skirt = player.GetComponent<HangingCloth>();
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
            if (keys.Talk && Looks?.What == Belongs.Scroll) scroll.Open();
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
                    Vector3 at = middle + across * (i % 4 * .47f - .47f) + toward * ((i / 4 - 1) * .27f);
                    even = Physics.Raycast(at + Vector3.up * .9f, Vector3.down, out RaycastHit hit, 1.5f, Layers.Scenery, QueryTriggerInteraction.Ignore);
                    (least, most, sum) = (Mathf.Min(least, hit.point.y), Mathf.Max(most, hit.point.y), sum + hit.point.y);
                }
                if (!even || most - least > Uneven) continue;
                middle.y = sum / 12f;
                if (Physics.CheckBox(middle + across * .18f + Vector3.up * .55f, new Vector3(.62f, .33f, .28f), Quaternion.LookRotation(toward), Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                return true;
            }
            (middle, toward) = (default, default);
            return false;
        }

        private void Lay()
        {
            _all.Clear();
            _all.AddRange(Baggage.Of(player.Pack, WithSandal || meeting.Mender != null && meeting.Mender.SandalTaken && !meeting.Mender.Told));
            _mat = BagMat.Make(straw, hem);
            _mat.Feel(InWorld(BagPosture.Begins + Vector3.up * Ground), _way);
            _bag = Instantiate(bag).GetComponent<BagModel>();
            _bag.Feel(InWorld(BagPosture.Stands + Vector3.up * Ground), _way);
            _arrows = false;
            foreach (Belonging one in _all) Put(one);
            // The points of the arrows lie beyond the mat, on the land as it is there.
            Vector3 tips = InWorld(BagPlaces.Of(Belongs.Arrows).At + new Vector3(0f, Ground, .44f));
            _tips = Physics.Raycast(tips + Vector3.up * .5f, Vector3.down, out RaycastHit land, 1f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? land.point : tips;
            (_at, _heard, _pointer) = (-1, 0, new Vector2(.5f, .55f));
            _touches = Touched(-1);
        }

        private GameObject Model(Belongs what) => what switch
        {
            Belongs.Scroll => rolled, Belongs.Coins => coins, Belongs.Comb => comb, Belongs.Sandal => sandal, Belongs.Map => map, Belongs.Fangs => fang, Belongs.Meat => meat,
            Belongs.WolfPelts => wolf, Belongs.BearPelts => bear, Belongs.OldKnife => oldKnife, Belongs.HunterKnife => hunterKnife, _ => arrow
        };

        private void Put(Belonging what)
        {
            BagPlaces.Spot spot = BagPlaces.Of(what.What);
            Transform all = new GameObject(what.What.ToString()).transform;
            for (int i = 0; i < what.Shown; i++)
            {
                (Vector3 at, float turned) = BagPlaces.InThePile(what.What, i);
                Transform one = Instantiate(Model(what.What), all).transform;
                if (what.What == Belongs.Arrows) (at.z, turned) = (at.z + BagPosture.Held, 0f);
                one.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, spot.Turned + turned, what.What == Belongs.Arrows ? 40f * i : 0f));
            }
            var laid = new Laid { What = what, Thing = all, Spot = spot, Box = Around(all) };
            _things.Add(laid);
            _arrows |= what.What == Belongs.Arrows;
            if (spot.InTheCloth) laid.Land = _bag.Weigh(new Rect(spot.On.position - new Vector2(BagPosture.Stands.x, BagPosture.Stands.z), spot.On.size));
        }

        /// <summary>The box round all of a pile, as it stands itself.</summary>
        private static Bounds Around(Transform all)
        {
            Bounds box = default;
            bool any = false;
            foreach (MeshFilter one in all.GetComponentsInChildren<MeshFilter>())
            {
                Bounds own = one.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = all.InverseTransformPoint(one.transform.TransformPoint(own.center + Vector3.Scale(own.extents, new Vector3((c & 1) * 2 - 1, (c & 2) - 1, (c & 4) / 2 - 1))));
                    if (any) box.Encapsulate(corner); else (box, any) = (new Bounds(corner, Vector3.zero), true);
                }
            }
            return box;
        }

        private float Ground => (_middle.y - player.transform.position.y) / _size;
        private Vector3 InWorld(Vector3 seen) => player.transform.position + _way * (seen * _size);

        /// <summary>The middle of a pile, on top of it. Of the arrows the feathers: the pelts stand before the rest.</summary>
        private Vector3 Top(int thing) { Laid one = _things[thing]; if (one.What.What == Belongs.Arrows) return one.Thing.TransformPoint(new Vector3(0f, one.Box.max.y, one.Box.min.z + .13f)); return one.Thing.TransformPoint(one.Box.center + Vector3.up * one.Box.extents.y); }

        /// <summary>The hand goes along the near edge to what he looks at and never over it, or it would hide it from him.</summary>
        private Vector3 Touched(int thing) => thing < 0 || _things[thing].Spot.InTheCloth ? BagPosture.Bag(1f, Ground) + new Vector3(-BagPosture.Rests.x, BagPosture.Rests.y, BagPosture.Rests.z) / _size
            : new Vector3(Mathf.Clamp(_things[thing].Spot.At.x, .20f, .48f), Ground + .03f, .235f);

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
            // As long as the cloth stands round them the things in it lie close together.
            float spread = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, .88f, opened)), front = BagPosture.Begins.x + BagMat.Long * flat;
            _bag.Show(opened, set, spread);
            for (int i = 0; i < _things.Count; i++)
            {
                Laid one = _things[i];
                Belongs what = one.What.What;
                // Pelts and knives come out from under the roll: they were rolled up in the mat.
                float past = Mathf.Min(one.Spot.On.xMax + .095f, BagPosture.Begins.x + BagMat.Long - .005f), comes = Mathf.InverseLerp(past - .080f, past, front); // all of it before the mat ends
                bool seen = what == Belongs.Arrows ? laid > Unpacking.Wide : one.Spot.InTheCloth || what is Belongs.Scroll or Belongs.Sandal ? opened > .30f : comes > 0f;
                one.Thing.gameObject.SetActive(seen);
                if (!seen) continue;
                Vector3 at;
                Quaternion way = Quaternion.identity;
                if (one.Spot.InTheCloth) at = stands + _way * ((one.Spot.At - BagPosture.Stands) * Mathf.Lerp(.42f, 1f, spread)) + Vector3.up * (OnTheCloth + one.Land * spread);
                else if (what == Belongs.Scroll)
                {
                    float lies = Mathf.InverseLerp(Unpacking.Takes, Unpacking.AllOut, laid);
                    at = InWorld(BagPosture.Scroll(laid, ground)) + Vector3.up * Mathf.Lerp(land, _mat.Land((BagPosture.ScrollLies.x - BagPosture.Begins.x) * _size), lies);
                    way = Quaternion.Slerp(Quaternion.Euler(0f, 78f, 0f), way, lies);
                }
                else if (what == Belongs.Sandal)
                {
                    // In the same hand as the scroll; on the way he lets it down.
                    float down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, .62f, BagPosture.Carried(laid)));
                    Vector3 lies = Rests(one.Spot, ground, out Quaternion slope);
                    way = Quaternion.Slerp(way, slope, down);
                    at = Vector3.Lerp(InWorld(BagPosture.Scroll(laid, ground)) + _way * new Vector3(-.075f, 0f, .02f) + Vector3.up * land, lies, down);
                }
                else if (what == Belongs.Arrows)
                {
                    float lies = Mathf.InverseLerp(Unpacking.Wide + .02f, Unpacking.AllOut - .02f, laid);
                    at = InWorld(BagPosture.Arrows(laid, ground)) + Vector3.up * (_mat.Land((BagPosture.ArrowsLie.x - BagPosture.Begins.x) * _size) * lies);
                    float falls = Mathf.Atan2(at.y - _tips.y, .44f + BagPosture.Held) * Mathf.Rad2Deg;
                    way = Quaternion.Slerp(Quaternion.Euler(22f, 14f, 0f), Quaternion.Euler(Mathf.Clamp(falls, -9f, 9f), 0f, 0f), lies);
                }
                else
                {
                    at = Rests(one.Spot, ground, out way);
                    one.Thing.localScale = new Vector3(1f, Mathf.Lerp(.12f, 1f, Mathf.SmoothStep(0f, 1f, comes)), 1f);
                }
                one.Thing.SetPositionAndRotation(at, _way * way);
            }
            Shader.SetGlobalVector(LaidDown, new Vector4(_middle.x, _middle.y, _middle.z, Pressed * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, Unpacking.Lies, laid))));
            Sound(laid);
            // He only sits there: his skirt before his eyes must not tremble. Once all lies open it does not move at all.
            _open = _work.IsOpen ? _open + Time.deltaTime : 0f;
            if (_skirt != null) (_skirt.Calm, _skirt.Resting) = (laid > Unpacking.Down + .03f, _open > .8f);
            _light.enabled = laid > Unpacking.Out;
            _light.intensity = 1.1f * Mathf.InverseLerp(Unpacking.Out, Unpacking.Wide, laid);
            _light.transform.position = _middle + Vector3.up * .95f + player.transform.forward * .35f;
            Lights(_work.IsOpen ? _at : -1);
            _touches = Vector3.Lerp(_touches, Touched(_at), 1f - Mathf.Exp(-7f * Time.deltaTime));
        }

        /// <summary>Where a thing lies on the mat, and how it is turned with the land.</summary>
        private Vector3 Rests(in BagPlaces.Spot spot, float ground, out Quaternion turned) =>
            InWorld(spot.At + Vector3.up * ground) + Vector3.up * (_mat.Under((spot.At.x - BagPosture.Begins.x) * _size, (spot.At.z - BagPosture.Begins.z) * _size, spot.On.size, out turned) + .008f);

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
            _open = 0f;
            if (_skirt != null) (_skirt.Calm, _skirt.Resting) = (false, false);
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
            _pointer += new Vector2(keys.Look.x * .0085f, keys.Look.y * .015f);
            _pointer = new Vector2(Mathf.Clamp(_pointer.x, .01f, .99f), Mathf.Clamp(_pointer.y, .02f, .99f));
            bool steps = keys.Move.sqrMagnitude > .3f;
            if (steps && !_stepped) Steps(keys.Move.normalized);
            _stepped = steps;
            _at = Under(_pointer);
        }

        /// <summary>What the pointer is on: the nearest to his eye. Small things are easier to hit than they are large.</summary>
        private int Under(Vector2 pointer)
        {
            Ray look = cameraRig.View.ViewportPointToRay(pointer);
            foreach (float wider in new[] { .004f, .030f })
            {
                int best = -1;
                float least = float.MaxValue;
                for (int i = 0; i < _things.Count; i++)
                {
                    Laid one = _things[i];
                    Bounds box = one.Box;
                    box.Expand(wider * 2f);
                    var own = new Ray(one.Thing.InverseTransformPoint(look.origin), one.Thing.InverseTransformDirection(look.direction));
                    if (box.IntersectRay(own, out float far) && far < least) (best, least) = (i, far);
                }
                if (best >= 0) return best;
            }
            return -1;
        }

        private Vector2 OnScreen(int thing) => cameraRig.View.WorldToViewportPoint(Top(thing));

        /// <summary>With the keys: to the next thing on that side.</summary>
        private void Steps(Vector2 way)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < _things.Count; i++)
            {
                Vector2 to = OnScreen(i) - _pointer;
                to.x *= 1.78f;
                float along = Vector2.Dot(to, way), off = to.magnitude * 2f - along;
                if (i != _at && along > .02f && off < least) (best, least) = (i, off);
            }
            if (best >= 0) _pointer = OnScreen(best);
        }

        /// <summary>For the check: the pointer goes there.</summary>
        public void LookAt(int thing) => _pointer = OnScreen(thing);

        // ------------------------------------------------ the camera and the words
        private bool _films, _bare;
        /// <summary>So much ahead of him for every metre down he looks at least.</summary>
        private const float Steep = .34f;

        private void Films(bool wanted)
        {
            if (wanted == _films) return;
            if (wanted) { if (cameraRig.Director != null) return; cameraRig.Director = Film; hud.Quiet = true; }
            _films = wanted;
        }

        /// <summary>From behind him over his right shoulder into his own eyes; they go with his head and rest on what his hands do, then on all that lies there.</summary>
        private void Film(Camera view)
        {
            bool closer = _films;
            _share = Mathf.MoveTowards(_share, closer ? 1f : 0f, GameTime.Step / (closer ? 1.5f : .9f));
            // The handle at his hip would stand right before his eyes and hide what lies there.
            if (_share > .8f != _bare) _sword.Hidden = _bare = !_bare;
            if (!closer && _share <= 0f) { cameraRig.Director = null; hud.Quiet = false; return; }
            float share = Mathf.SmoothStep(0f, 1f, _share), all = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Unpacking.Wide - .06f, 1f, _work.Laid));
            Vector3 at = InWorld(Vector3.Lerp(new Vector3(-.06f, Ground + .05f, .50f), new Vector3(.21f, Ground, .60f), all));
            // His eyes, a little before them, and always looking ahead: never straight down, let alone back at him. They go with his head at once: left behind, they would see his face from inside.
            Vector3 ahead = _head.TransformDirection(_ahead), up = _head.TransformDirection(_up), eye = _head.position + (ahead * .135f + up * .085f) * _size;
            Vector3 below = Quaternion.Inverse(_way) * (at - eye);
            at += _way * Vector3.forward * Mathf.Max(0f, -below.y * Steep - below.z);
            _eye = _share <= .02f ? eye : Vector3.Lerp(_eye, eye, 1f - Mathf.Exp(-32f * GameTime.Step));
            view.transform.GetPositionAndRotation(out Vector3 behind, out Quaternion looks);
            Vector3 beside = eye + _way * new Vector3(.62f, .30f, .50f); // round his right side, so that it comes from before him and not through his head
            view.transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(behind, beside, share), Vector3.Lerp(beside, _eye, share), share), Quaternion.Slerp(looks, Quaternion.LookRotation(at - _eye, _way * Vector3.forward), share));
            SeesHimself = false;
            foreach (Vector2 of in new[] { new Vector2(.10f, .01f), new Vector2(.11f, .05f), new Vector2(.09f, -.03f) }) // mouth, nose, chin
            {
                Vector3 seen = view.WorldToViewportPoint(_head.position + (ahead * of.x + up * of.y) * _size);
                SeesHimself |= share > .9f && seen.z > 0f && seen.x > 0f && seen.x < 1f && seen.y > 0f && seen.y < 1f;
            }
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 56f, share);
        }

        private void Tell(string what) => (_words.text, _keys.text, _told) = (what, "", 2.2f);

        private void Words()
        {
            Films(_work.Going && !_work.Packs && _work.Laid > .06f);
            bool open = _work.IsOpen && !scroll.IsOpen && !menu.IsOpen;
            _page.alpha = Mathf.MoveTowards(_page.alpha, open || _told > 0f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            _shade.enabled = open;
            _arrow.gameObject.SetActive(open);
            Card(open);
            if (!open) { _shown = null; return; }
            _arrow.anchorMin = _arrow.anchorMax = _pointer;
            string keys = Looks?.What == Belongs.Scroll ? "E  unroll it          B  pack up" : "B  pack up";
            if (_shown == keys) return;
            (_shown, _words.text, _keys.text) = (keys, "", keys);
        }

        private const float HalfWide = 255f, HalfHigh = 104f, Farthest = .64f, Uncovers = 1.05f;
        private static readonly int Sheet = Shader.PropertyToID("_Sheet"), Hole = Shader.PropertyToID("_Hole"), Moment = Shader.PropertyToID("_Moment");

        /// <summary>The small scroll in the air beside what he looks at. It rolls up before it tells of something else.</summary>
        private void Card(bool open)
        {
            float step = GameTime.Step;
            Belonging looks = open ? Looks : null;
            if (looks != _written) { _unrolled = Mathf.MoveTowards(_unrolled, 0f, step * 7f); if (_unrolled <= 0f) Write(looks); }
            else if (looks != null) _unrolled = Mathf.MoveTowards(_unrolled, 1f, step * 2.6f);
            _burns = _unrolled <= 0f ? 0f : _burns + step;
            _card.gameObject.SetActive(_written != null && _unrolled > 0f);
            if (!_card.gameObject.activeSelf) return;
            int thing = _things.FindIndex(t => t.What == _written);
            if (thing >= 0)
            {
                // At the side where there is more room, and never over what it tells of.
                Vector2 size = ((RectTransform)transform).rect.size, at = OnScreen(thing);
                float side = at.x > .5f ? -1f : 1f, room = HalfWide + 90f;
                at = Vector2.Scale(at, size) + new Vector2(side * (room + (_written.What is Belongs.WolfPelts or Belongs.BearPelts ? 190f : 90f)), 60f + 5f * Mathf.Sin(Time.unscaledTime * 1.3f));
                _card.anchoredPosition = new Vector2(Mathf.Clamp(at.x, room, size.x - room), Mathf.Clamp(at.y, HalfHigh + 130f, size.y - HalfHigh - 60f));
            }
            // Fire breaks out of its middle and goes over the whole sheet; behind it the words stand, and stay.
            float wide = 1f - Mathf.Pow(1f - _unrolled, 3f), eaten = Farthest * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, Uncovers, _burns));
            float heat = Mathf.InverseLerp(.10f, .22f, _burns) * (1f - Mathf.InverseLerp(Uncovers - .15f, Uncovers + .20f, _burns));
            float behind = eaten * 208f - 30f; // in pixels, as the shader has it; so far within the flames they are read
            _uncovers.sizeDelta = new Vector2(_burns >= Uncovers ? HalfWide * 2f : behind > 45f ? Mathf.Min(HalfWide, 2.3f * behind * Mathf.Sqrt(1f - 45f * 45f / (behind * behind))) * 2f : 0f, HalfHigh * 2f);
            _sheet.SetVector(Sheet, new Vector4(Mathf.Lerp(14f, HalfWide, wide), HalfHigh, HalfWide, HalfWide * 2f));
            _sheet.SetVector(Hole, new Vector4(HalfWide, 0f, eaten, heat * wide));
            _sheet.SetVector(Moment, new Vector4(Time.unscaledTime % 600f, 0f, Mathf.Clamp01(_unrolled * 5f), HalfWide));
            float ink = Mathf.InverseLerp(.45f, .85f, _unrolled);
            (_name.color, _says.color) = (new Color(.10f, .07f, .055f, ink), new Color(.10f, .07f, .055f, ink * .92f));
        }

        private void Write(Belonging what)
        {
            _written = what;
            if (what == null) return;
            (_name.text, _says.text, _burns) = (what.Looks.Name, what.Looks.Words, 0f);
            AudioSource.PlayClipAtPoint(rustles, _middle, .16f);
        }

        private void MakeCard()
        {
            var sheet = new GameObject("Small scroll", typeof(RectTransform)).AddComponent<RawImage>();
            _card = sheet.rectTransform;
            _card.SetParent(transform, false);
            Vector2 size = new Vector2(HalfWide * 2f + 200f, HalfHigh * 2f + 260f);
            (_card.anchorMin, _card.anchorMax, _card.sizeDelta) = (Vector2.zero, Vector2.zero, size);
            _sheet = new Material(paper);
            _sheet.SetFloat("_Card", 1f);
            _sheet.SetVector("_Screen", size);
            _sheet.SetTexture("_Film", Texture2D.blackTexture);
            (sheet.material, sheet.raycastTarget) = (_sheet, false);
            var mask = new GameObject("Words", typeof(RectTransform)).AddComponent<RectMask2D>();
            mask.softness = new Vector2Int(40, 0);
            _uncovers = mask.rectTransform;
            _uncovers.SetParent(_card, false);
            Font hand = Font.CreateDynamicFontFromOSFont(new[] { "Gabriola", "Palatino Linotype", "Georgia" }, 48);
            _name = On(hand, 48, new Vector2(HalfWide * 2f - 60f, 56f), 52f);
            _says = On(hand, 32, new Vector2(HalfWide * 2f - 120f, 120f), -36f);
            _says.lineSpacing = .74f;
            _card.gameObject.SetActive(false);
        }

        private Text On(Font hand, int size, Vector2 box, float high)
        {
            Text text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(_uncovers, false);
            (text.font, text.fontSize, text.alignment, text.raycastTarget) = (hand, size, TextAnchor.MiddleCenter, false);
            (text.horizontalOverflow, text.verticalOverflow) = (HorizontalWrapMode.Wrap, VerticalWrapMode.Overflow);
            (text.rectTransform.sizeDelta, text.rectTransform.anchoredPosition) = (box, new Vector2(0f, high));
            return text;
        }

        private void OnDestroy() => Destroy(_sheet);

        /// <summary>A pointer of paper with an edge of ink.</summary>
        private static Sprite Painted()
        {
            const int n = 64;
            var picture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Vector2[] line = { new Vector2(6f, 58f), new Vector2(17f, 14f), new Vector2(27f, 29f), new Vector2(46f, 32f) };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var at = new Vector2(x + .5f, y + .5f);
                bool inside = false;
                float far = float.MaxValue;
                for (int i = 0, k = line.Length - 1; i < line.Length; k = i++)
                {
                    Vector2 a = line[k], b = line[i], ab = b - a;
                    far = Mathf.Min(far, Vector2.Distance(at, a + ab * Mathf.Clamp01(Vector2.Dot(at - a, ab) / ab.sqrMagnitude)));
                    if (a.y > at.y != b.y > at.y && at.x < a.x + ab.x * (at.y - a.y) / ab.y) inside = !inside;
                }
                float deep = inside ? far : -far;
                Color colour = Color.Lerp(new Color(.10f, .07f, .05f), new Color(.98f, .93f, .82f), Mathf.InverseLerp(.8f, 2.2f, deep));
                colour.a = Mathf.InverseLerp(-2.6f, -1.2f, deep);
                picture.SetPixel(x, y, colour);
            }
            picture.Apply();
            return Sprite.Create(picture, new Rect(0f, 0f, n, n), new Vector2(6f / n, 58f / n));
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
            _shade = Hud.Picture(transform, Hud.HazeSprite(), new Vector2(900f, 130f));
            _shade.color = new Color(0f, 0f, 0f, .55f);
            RectTransform low = _shade.rectTransform;
            low.anchorMin = low.anchorMax = new Vector2(.5f, 0f);
            low.anchoredPosition = new Vector2(0f, 62f);
            _words = Line(26, 140f, new Color(1f, .98f, .93f, .95f));
            _keys = Line(20, 62f, new Color(1f, .98f, .93f, .7f));
            MakeCard();
            _arrow = Hud.Picture(transform, Painted(), new Vector2(44f, 44f)).rectTransform;
            _arrow.pivot = new Vector2(6f / 64f, 58f / 64f);
            _arrow.gameObject.SetActive(false);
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
