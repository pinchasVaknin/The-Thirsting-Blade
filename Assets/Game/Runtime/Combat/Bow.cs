using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// A bow and its quiver, and whoever has them: in his left hand, on his back, or lying on the ground. The wood bends as far as the hand has drawn the string;
    /// the string is a line between the tips. The arms are posed by <see cref="Posture.Shooting"/>; bow and arrow go where the hands really are.
    /// </summary>
    [DefaultExecutionOrder(107)] // after the body, before the arrows
    public sealed class Bow : MonoBehaviour
    {
        /// <summary>So far he is turned away from what he shoots at, degrees.</summary>
        public const float Aside = 60f;
        public const float Slings = 1.7f;
        /// <summary>Distance of the string from the grip at rest, and when it is fully drawn.</summary>
        private const float Braced = .145f, Full = .72f;
        // The tips at rest and drawn, as printed by make_bow.py.
        private static readonly Vector3 TopRest = new Vector3(0f, .9604f, -.145f), LowRest = new Vector3(0f, -.6076f, -.145f), TopDrawn = new Vector3(0f, .8477f, -.40f), LowDrawn = new Vector3(0f, -.5363f, -.40f);
        // Worn: slanting over the back, the string to it; the quiver at the right hip.
        private static readonly Vector3 OnBack = new Vector3(.02f, 1.20f, -.215f), AtHip = new Vector3(.235f, .93f, -.055f);
        /// <summary>
        /// With a bag it lies flat on his back, from the left shoulder to the right hip, away from the scabbard, and the bag lies over it, so much further out. Bow, quiver and bag then hang on one and the same bone:
        /// each on its own they went through each other. Checked by "-movecheck -worn".
        /// </summary>
        private static readonly Vector3 UnderBag = new Vector3(.03f, 1.26f, -.139f);
        private static readonly Quaternion FlatWay = Quaternion.LookRotation(new Vector3(1f, .5f, 0f), new Vector3(-.5f, 1f, .05f));
        private const float MakesRoom = .056f;
        private Transform _bag;
        private Vector3 _bagRest;
        private float _room;
        private static readonly Quaternion BackWay = Quaternion.LookRotation(Vector3.back, new Vector3(.52f, .85f, 0f)), HipWay = Quaternion.LookRotation(new Vector3(.25f, .30f, 1f), new Vector3(.20f, .95f, -.26f));

        [SerializeField] private SkinnedMeshRenderer wood;
        [SerializeField] private LineRenderer line;
        [SerializeField] private Transform quiver, nocked;
        [SerializeField] private Arrow shot;
        [SerializeField] private AudioClip bends, looses, sticks;
        [SerializeField] private int arrows = 40;

        private enum Where { InHand, OnTheWay, OnTheBack, Lies }

        private static readonly List<Bow> Bows = new List<Bow>();
        private readonly Arrow[] _shots = new Arrow[14];
        private int _next;
        private Archery _cycle;
        private SwordAnimator _body;
        private Combatant _archer;
        private Where _where;
        private float _sling, _bent, _bentSpeed, _given, _fell;
        private Vector3 _fallen, _quiverFallen, _from, _quiverFrom;
        private Quaternion _fallenWay, _quiverWay, _fromWay, _quiverFromWay;
        private AudioSource _voice, _creaks;
        private float _drew;

        public static IReadOnlyList<Bow> All => Bows;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Bows.Clear();

        /// <summary>He shoots at this one; null to carry it at his side.</summary>
        public Combatant Mark { get; set; }
        /// <summary>Nobody of his own stands in the way.</summary>
        public bool WayIsFree { get; set; }
        /// <summary>A shot of the story: called with the place of the arrow when the string is let go, and no other arrow flies. No mark warns of it.</summary>
        public System.Action<Vector3> Instead { get; set; }
        /// <summary>He does not want to hit: the arrow goes there.</summary>
        public Vector3? AimsAt { get; set; }
        public Archery Cycle => _cycle;
        /// <summary>How soon it shoots at its mark.</summary>
        public Threat Threat => _where == Where.InHand && Mark != null && Instead == null ? ArrowWarning.Of(_cycle.Drawn) : Threat.None;
        public bool Slung => _where == Where.OnTheBack;
        public bool Lies => _where == Where.Lies && _fell >= 1f;

        private void Awake()
        {
            for (int i = 0; i < _shots.Length; i++)
            {
                _shots[i] = Instantiate(shot);
                _shots[i].gameObject.SetActive(false);
            }
            nocked.gameObject.SetActive(false);
            // On the wood, which goes where the hand goes; this object itself stays where it was made.
            _voice = wood.gameObject.AddComponent<AudioSource>();
            (_voice.playOnAwake, _voice.spatialBlend, _voice.minDistance, _voice.maxDistance) = (false, .85f, 5f, 60f);
            _creaks = wood.gameObject.AddComponent<AudioSource>();
            (_creaks.playOnAwake, _creaks.clip, _creaks.spatialBlend, _creaks.minDistance, _creaks.maxDistance, _creaks.dopplerLevel) = (false, bends, 1f, 9f, 70f, 0f);
        }

        private void OnEnable() => Bows.Add(this);
        private void OnDisable() => Bows.Remove(this);

        private void OnDestroy() { foreach (Arrow one in _shots) if (one != null) Destroy(one.gameObject); }

        /// <summary>It belongs to him from now on, in his hand or on his back.</summary>
        public void GiveTo(SwordAnimator body, bool inHand)
        {
            LetGo();
            quiver.gameObject.SetActive(true);
            _body = body;
            _bag = null;
            foreach (Transform worn in body.GetComponentsInChildren<Transform>(true)) if (worn.name == BagModel.Carried) (_bag, _bagRest) = (worn, worn.localPosition);
            _archer = body.GetComponent<Combatant>();
            _where = inHand ? Where.InHand : Where.OnTheBack;
            Mark = null;
            (_sling, _bent, _bentSpeed) = (0f, 0f, 0f);
            _cycle = new Archery(arrows);
            _cycle.Looses += Loose;
            _cycle.Bends += () => _creaks.Play();
            foreach (Arrow one in _shots) if (one != null) { one.transform.SetParent(null); one.gameObject.SetActive(false); }
        }

        public bool IsWornBy(SwordAnimator body) => _body == body && _where == Where.OnTheBack;
        /// <summary>Its arrows are gone; the bow stays where it lies.</summary>
        public void IsEmptied() => quiver.gameObject.SetActive(false);

        /// <summary>He puts it on his back, to have his hands free.</summary>
        public void Sling() { if (_where == Where.InHand) (_where, _sling, Mark) = (Where.OnTheWay, 0f, null); }

        /// <summary>The strap is cut: bow and quiver fall where he stands.</summary>
        public void Fall()
        {
            if (_where == Where.Lies) return;
            LetGo();
            (_from, _fromWay, _quiverFrom, _quiverFromWay) = (wood.transform.position, wood.transform.rotation, quiver.position, quiver.rotation);
            Quaternion facing = _body.transform.rotation;
            Vector3 at = _body.transform.position - facing * Vector3.forward * .55f + facing * Vector3.right * .25f;
            (_fallen, _fallenWay) = OnGround(at, facing * new Vector3(.8f, 0f, .6f), .02f, true);
            (_quiverFallen, _quiverWay) = OnGround(at + facing * new Vector3(.35f, 0f, -.12f), facing * new Vector3(.9f, 0f, .3f), .05f, false);
            (_where, _fell) = (Where.Lies, 0f);
        }

        private static (Vector3, Quaternion) OnGround(Vector3 at, Vector3 along, float high, bool flat)
        {
            Vector3 normal = Vector3.up;
            if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 4f, Layers.Scenery, QueryTriggerInteraction.Ignore)) (at, normal) = (hit.point, hit.normal);
            Vector3 up = Vector3.ProjectOnPlane(along, normal).normalized;
            return (at + normal * high, Quaternion.LookRotation(flat ? Vector3.Cross(up, normal) : normal, up));
        }

        public Vector3 Place => wood.transform.position;

        private void LetGo()
        {
            if (_body != null) _body.LeftGiven = _body.RightGiven = 0f;
            if (_bag != null) _bag.localPosition = _bagRest;
            (_bag, _room) = (null, 0f);
            nocked.gameObject.SetActive(false);
        }

        private void Loose()
        {
            if (Instead != null) { _voice.PlayOneShot(looses, 1f); Instead(nocked.position); return; }
            Vector3 from = nocked.position, to = Mark.transform.position + Vector3.up * Random.Range(1.10f, 1.38f);
            to += Mark.Motor.Velocity * (Vector3.Distance(from, to) / ArrowFlight.Speed * .6f) + Vector3.Cross(Vector3.up, (to - from).normalized) * Random.Range(-.09f, .09f);
            if (AimsAt.HasValue) to = AimsAt.Value;
            Arrow one = _shots[_next = (_next + 1) % _shots.Length];
            one.Shoot(_archer, Mark, from, to, sticks);
            _voice.PlayOneShot(looses, 1f);
        }

        /// <summary>What the arms do, before the body is posed.</summary>
        private void Update()
        {
            if (_body == null || _where == Where.Lies || _where == Where.OnTheBack) return;
            float dt = Time.deltaTime;
            if (_where == Where.OnTheWay)
            {
                _sling += dt / Slings;
                _body.Arms = Posture.Slinging(Mathf.Clamp01(_sling));
                _body.LeftGiven = _body.RightGiven = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.86f, 1f, _sling));
                if (_sling < 1f) return;
                _where = Where.OnTheBack;
                _body.LeftGiven = _body.RightGiven = 0f;
                return;
            }
            bool shoots = Mark != null;
            if (shoots) _cycle.Tick(dt, WayIsFree); else _cycle.Leave();
            _given = Mathf.MoveTowards(_given, shoots ? 1f : 0f, dt * 2.2f);
            float given = Mathf.SmoothStep(0f, 1f, _given);
            _body.Arms = Posture.Lerp(Posture.CarryingABow, Posture.Shooting(_cycle.Raised, _cycle.Drawn, _cycle.Reaches), given);
            _body.LeftGiven = 1f;
            _body.RightGiven = given;
        }

        private void LateUpdate()
        {
            if (_body == null) return;
            float drawn = Threat == Threat.None ? 0f : _cycle.Drawn;
            if (drawn <= 0f && _drew > 0f) _creaks.Stop(); // let down
            _drew = drawn;
            float dt = Time.deltaTime;
            Transform bow = wood.transform;
            if (_where == Where.Lies)
            {
                if (_fell < 1f)
                {
                    _fell = Mathf.Min(1f, _fell + dt / .5f);
                    float down = _fell * _fell, turned = Mathf.SmoothStep(0f, 1f, _fell);
                    bow.SetPositionAndRotation(new Vector3(Mathf.Lerp(_from.x, _fallen.x, _fell), Mathf.Lerp(_from.y, _fallen.y, down), Mathf.Lerp(_from.z, _fallen.z, _fell)), Quaternion.Slerp(_fromWay, _fallenWay, turned));
                    quiver.SetPositionAndRotation(new Vector3(Mathf.Lerp(_quiverFrom.x, _quiverFallen.x, _fell), Mathf.Lerp(_quiverFrom.y, _quiverFallen.y, down), Mathf.Lerp(_quiverFrom.z, _quiverFallen.z, _fell)), Quaternion.Slerp(_quiverFromWay, _quiverWay, turned));
                }
                Bend(0f, null, dt);
                return;
            }
            _body.Worn(false, AtHip, HipWay, out Vector3 place, out Quaternion way);
            _body.Worn(true, OnBack, BackWay, out Vector3 back, out Quaternion backWay);
            if (_bag != null)
            {
                _room = Mathf.MoveTowards(_room, _where == Where.OnTheBack || _where == Where.OnTheWay && _sling > .4f ? MakesRoom : 0f, dt * .16f);
                _bag.localPosition = _bagRest;
                (place, way, back, backWay) = (_bag.TransformPoint(AtHip), _bag.rotation * HipWay, _bag.TransformPoint(UnderBag), _bag.rotation * FlatWay);
                _bag.localPosition = _bagRest + _bag.localRotation * (Vector3.back * _room);
            }
            quiver.SetPositionAndRotation(place, way);
            if (_where == Where.OnTheBack) { bow.SetPositionAndRotation(back, backWay); Bend(0f, null, dt); return; }

            Vector3 grip = _body.LeftFist;
            Quaternion facing = _body.transform.rotation, low = facing * Quaternion.LookRotation(new Vector3(-.12f, -1f, .30f), new Vector3(-.05f, .30f, 1f));
            if (_where == Where.OnTheWay)
            {
                float lifts = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .38f, _sling)), lies = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .80f, _sling));
                Quaternion held = Quaternion.Slerp(low, facing * Quaternion.LookRotation(new Vector3(0f, .9f, .5f), new Vector3(.8f, .3f, -.45f)), lifts);
                bow.SetPositionAndRotation(Vector3.Lerp(grip, back, lies), Quaternion.Slerp(held, backWay, lies));
                Bend(0f, null, dt);
                return;
            }
            float given = Mathf.SmoothStep(0f, 1f, _given), raised = _cycle.Raised;
            Vector3 fist = _body.RightFist, toMark = facing * Quaternion.Euler(0f, -Aside, 0f) * Vector3.forward;
            if (Mark != null) toMark = Vector3.Slerp(toMark, (Mark.transform.position + Vector3.up * 1.2f - grip).normalized, raised);
            Quaternion before = facing * Quaternion.LookRotation(new Vector3(-.75f, -.12f, .65f), new Vector3(.12f, .88f, .46f));
            Vector3 aims = Vector3.Slerp(toMark, (grip - fist).normalized, _cycle.Drawn);
            Quaternion out_ = Quaternion.LookRotation(aims, facing * new Vector3(.10f, 1f, 0f));
            bow.SetPositionAndRotation(grip, Quaternion.Slerp(low, Quaternion.Slerp(before, out_, raised), given));

            bool has = Mark != null && _cycle.HasArrow;
            if (nocked.gameObject.activeSelf != has) nocked.gameObject.SetActive(has);
            float free = Mathf.Clamp01(_cycle.Reaches);
            Vector3 onString = bow.TransformPoint(new Vector3(0f, 0f, -Braced));
            Vector3 notch = Vector3.Lerp(_cycle.Drawn > 0f ? Vector3.Lerp(onString, fist, Mathf.Clamp01(_cycle.Drawn * 6f)) : onString, fist, Mathf.Clamp01(free * 5f));
            if (has)
            {
                Quaternion pulled = facing * Quaternion.LookRotation(new Vector3(-.25f, -.9f, .3f), Vector3.forward), laid = Quaternion.LookRotation((grip + bow.up * .02f - notch).normalized, bow.up);
                Quaternion turn = Quaternion.Slerp(laid, pulled, Mathf.SmoothStep(0f, 1f, free));
                nocked.SetPositionAndRotation(notch + turn * Vector3.forward * Arrow.Half, turn);
            }
            Bend(_cycle.Drawn > 0f ? Mathf.Clamp01((Vector3.Distance(grip, notch) - Braced) / (Full - Braced)) : 0f, _cycle.Drawn > 0f ? notch : (Vector3?)null, dt);
        }

        /// <summary>The wood follows the hand; let go it springs back and trembles.</summary>
        private void Bend(float wanted, Vector3? notch, float dt)
        {
            if (notch.HasValue) (_bent, _bentSpeed) = (wanted, 0f);
            else
                for (float left = Mathf.Min(dt, .05f); left > 0f; left -= .002f)
                {
                    _bentSpeed += (-9000f * _bent - 34f * _bentSpeed) * .002f;
                    _bent += _bentSpeed * .002f;
                }
            _bent = Mathf.Clamp(_bent, -.12f, 1f);
            wood.SetBlendShapeWeight(0, Mathf.Max(0f, _bent) * 100f);
            Transform bow = wood.transform;
            Vector3 top = bow.TransformPoint(Vector3.LerpUnclamped(TopRest, TopDrawn, _bent)), low = bow.TransformPoint(Vector3.LerpUnclamped(LowRest, LowDrawn, _bent));
            line.SetPosition(0, top);
            line.SetPosition(1, notch ?? bow.TransformPoint(new Vector3(0f, 0f, -Mathf.LerpUnclamped(Braced, Full, _bent))));
            line.SetPosition(2, low);
        }
    }
}
