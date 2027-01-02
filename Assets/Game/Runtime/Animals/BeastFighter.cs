using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Lets a bear or a wolf fight: a <see cref="Combatant"/> like any other, so that sword, guard, arrow and kick are true of it too. <see cref="BeastWill"/> says what it wants, this leads it there and asks
    /// <see cref="BeastBody"/> for the movement. Paw and jaws hurt where they really are. It knows only the names of the movements and the moment in which each strikes: they can be changed without touching this.
    /// </summary>
    [RequireComponent(typeof(Combatant), typeof(HorseMotor), typeof(BeastBody))]
    [DefaultExecutionOrder(110)] // after its body has been posed
    public sealed class BeastFighter : MonoBehaviour, ITouchable
    {
        private const int Steps = 6;
        private const float Early = .14f, PushFades = 6f, Feels = 1.5f;

        [SerializeField] private BeastStyle style;
        [SerializeField, Tooltip("How thick its trunk and its head are, metres.")] private float trunk = .2f, skull = .13f;
        [SerializeField, Tooltip("So much higher a cut still finds it: a sword swung at a man would go over a wolf.")] private float lenient;
        [SerializeField, Tooltip("So far beyond paw and jaws it still reaches him, metres.")] private float beyond = .2f;
        [SerializeField, Tooltip("How far a blow throws it: 1 like a man.")] private float light = 1f;
        [SerializeField, Tooltip("A blow does not keep it from what it is about to do.")] private bool stubborn;
        [SerializeField] private float hurries = 5f, circlesAt = 2.6f;
        [SerializeField, Tooltip("Left and right, seen from its skull.")] private Vector3[] eyes;
        [SerializeField, Tooltip("Its skin with the eyes shut.")] private Texture2D shut;
        [SerializeField, Tooltip("What is under its pelt; head and paws keep theirs.")] private Texture2D flayed;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip calls, growls, yelps;

        private Combatant _self;
        private HorseMotor _motor;
        private BeastBody _body;
        private BeastWill _will;
        private Collider[] _solid;
        private Transform _croup, _chest, _head, _pawL, _pawR, _wristL, _wristR;
        private BeastAct _attack;
        private BeastDeed _deed;
        private bool _left, _begun, _wasLive;
        private Vector3 _from, _to, _push, _avoid;
        private float _feel, _waits;

        public Combatant Self => _self;
        public BeastBody Body => _body;
        public bool IsDead => _self.Fighter.IsDead;
        /// <summary>Whom it is after; null: it goes where <see cref="Goal"/> says.</summary>
        public Combatant Prey { get => _self.Target; set { if (_self.Target != value) _will.Rests(); _self.Target = value; } }
        /// <summary>The prey sits on a horse: it runs beside it and does not attack.</summary>
        public bool OutOfReach { get; set; }
        /// <summary>Without prey: where it goes, and how fast. Null: it stays.</summary>
        public Vector3? Goal { get; set; }
        public float Pace { get; set; } = 1.2f;
        /// <summary>Without prey and standing: what it turns to.</summary>
        public Vector3? Faces { get; set; }
        /// <summary>How often it has leapt, for the tools.</summary>
        public int Leaps { get; private set; }
        /// <summary>What it has touched so far, for the tools.</summary>
        public int Landed { get; private set; }

        private void Awake()
        {
            (_self, _motor, _body) = (GetComponent<Combatant>(), GetComponent<HorseMotor>(), GetComponent<BeastBody>());
            _will = new BeastWill(style, GetInstanceID());
            _solid = GetComponents<Collider>();
            foreach (Transform one in GetComponentsInChildren<Transform>(true))
                switch (one.name)
                {
                    case "Croup": _croup = one; break;
                    case "Chest": _chest = one; break;
                    case "Head": _head = one; break;
                    case "ToesFL": _pawL = one; break;
                    case "ToesFR": _pawR = one; break;
                    case "ForearmFL": _wristL = one; break;
                    case "ForearmFR": _wristR = one; break;
                }
            _self.Fighter.Died += Dies;
            _self.Fighter.StrikeReceived += (outcome, contact) => { if (!IsDead && outcome != StrikeOutcome.Ignored) IsHurt(); };
            _self.Jolted += thrown => _push = Vector3.ClampMagnitude(thrown, 3.4f) * light;
        }

        private void Start() => _self.Motor.enabled = false; // it goes on its own four legs

        public void PutAt(Vector3 at, float yaw)
        {
            _motor.Place(at, yaw);
            _body.Forget();
            (_push, Goal, Faces, _attack) = (Vector3.zero, null, null, null);
        }

        /// <summary>Alive and unhurt again.</summary>
        public void Again()
        {
            _self.Fighter.Revive();
            IsFlayed = false;
            Wear(false);
            foreach (Collider one in _solid) one.enabled = !(one is CharacterController);
            (_self.Target, _attack) = (null, null);
            _body.Forget();
        }

        /// <summary>It has lain here dead for a long time.</summary>
        public void LiesDead() { _self.Fighter.EndsAs(true); ShutsEyes(); LiesHere?.Invoke(this); }
        /// <summary>One that was dead already when Ren came.</summary>
        public static event Action<BeastFighter> LiesHere;

        /// <summary>A movement that is no attack: roars, howls, sniffs, rears up.</summary>
        public void Shows(BeastDeed deed)
        {
            if (IsDead || _attack != null || !_body.Do(deed)) return;
            if (deed == BeastDeed.Howl || deed == BeastDeed.Roar || deed == BeastDeed.Rear) Sounds(calls, deed == BeastDeed.Rear ? 2.6f : .7f);
        }

        public void Growls() => Sounds(growls);

        /// <summary>It strikes at whatever is before it.</summary>
        public void Attacks(BeastDeed deed, bool left = false)
        {
            if (IsDead || !_body.Do(deed, left)) return;
            (_deed, _left, _attack, _begun, _wasLive, _waits) = (deed, left, BeastActs.Of(_body.Kind, deed), false, false, 0f);
            if (deed == BeastDeed.Leap) Leaps++;
            Sounds(growls);
        }

        private void Sounds(AudioClip clip, float later = 0f)
        {
            if (clip == null) return;
            (voice.clip, voice.pitch) = (clip, UnityEngine.Random.Range(.93f, 1.07f));
            voice.PlayDelayed(later);
        }

        private float _shrinks;

        private void IsHurt()
        {
            Sounds(yelps);
            if (stubborn && (_attack != null || Time.time < _shrinks)) return; // or whoever goes on cutting never lets it strike
            _shrinks = Time.time + 5f;
            _attack = null;
            _body.Do(BeastDeed.Hit, UnityEngine.Random.value < .5f);
            if (!stubborn) _will.IsHurt();
        }

        private void Dies()
        {
            (_attack, Goal, Faces) = (null, null, null);
            _self.Target = null;
            _motor.Want(0f, 0f);
            _body.Threatens = _body.Stalks = false;
            _body.Stranger = null;
            _body.Do(BeastDeed.Die, UnityEngine.Random.value < .5f);
            Sounds(yelps);
            foreach (Collider one in _solid) one.enabled = false; // one steps over it
        }

        // ------------------------------------------------ its eyes
        public Transform Skull => _head;
        /// <summary>The eye that is seen: it lies on its side.</summary>
        public Vector3 Eye
        {
            get
            {
                Vector3 left = _head.TransformPoint(eyes[0]), right = _head.TransformPoint(eyes[1]);
                return left.y > right.y ? left : right;
            }
        }
        /// <summary>Level, from the eye to the top of its head as it lies.</summary>
        public Vector3 Crown => Vector3.ProjectOnPlane(Vector3.Cross(transform.forward, _head.TransformPoint(eyes[1]) - _head.TransformPoint(eyes[0])), Vector3.up).normalized;
        public bool HasEyesShut { get; private set; }

        public void ShutsEyes() => Wear(true);

        // ------------------------------------------------ its pelt
        public bool IsFlayed { get; private set; }
        /// <summary>Its pelt is taken.</summary>
        public void Flay() { IsFlayed = true; HasEyesShut = false; Wear(true); }
        /// <summary>The middle of its trunk, how thick that is, and level the way from there to its back as it lies.</summary>
        public Vector3 Flank => (_croup.position + _chest.position) * .5f;
        public Transform Middle => _chest;
        public float Thick => trunk * .8f;
        public Vector3 Spine => Vector3.Dot(Crown, Vector3.Cross(Vector3.up, _chest.position - _croup.position)) < 0f ? -Across : Across;
        private Vector3 Across => Vector3.ProjectOnPlane(Vector3.Cross(Vector3.up, _chest.position - _croup.position), Vector3.up).normalized;

        private void Wear(bool closed)
        {
            if (HasEyesShut == closed) return;
            HasEyesShut = closed;
            MaterialPropertyBlock skin = null;
            if (closed) (skin = new MaterialPropertyBlock()).SetTexture("_BaseMap", IsFlayed ? flayed : shut);
            foreach (Renderer one in GetComponentsInChildren<SkinnedMeshRenderer>())
                for (int i = 0; i < one.sharedMaterials.Length; i++) if (!one.sharedMaterials[i].name.Contains("mouth")) one.SetPropertyBlock(skin, i);
        }

        // ------------------------------------------------ where to
        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || GameTime.Paused) return;
            Slides(dt);
            if (IsDead) return;
            if (_attack != null) { Strikes(dt); return; }
            Combatant prey = _self.Target;
            if (prey == null)
            {
                if (Goal.HasValue) Goes(Goal.Value, Pace, .6f); else Stands(Faces);
                return;
            }
            Vector3 to = Vector3.ProjectOnPlane(prey.transform.position - transform.position, Vector3.up);
            float distance = to.magnitude, off = Vector3.Angle(transform.forward, to);
            if (!stubborn && _self.Fighter.State == CombatState.Stagger || prey.Fighter.IsOut) { Stands(prey.transform.position); return; }
            if (_body.Act != null) { Stands(prey.transform.position); return; } // it still shrinks from a blow; an attack begun now would be lost
            switch (_will.Tick(dt, distance, off, OutOfReach))
            {
                case BeastWish.Strikes: Attacks(BeastActs.Can(_body.Kind, BeastDeed.Strike) ? BeastDeed.Strike : BeastDeed.Snap, Vector3.Dot(transform.right, to) < 0f); break;
                case BeastWish.Leaps: Attacks(BeastDeed.Leap); break;
                case BeastWish.Closes: Goes(prey.transform.position, distance > 6f ? hurries : circlesAt, style.Stops); break;
                case BeastWish.Backs: Goes(transform.position - to.normalized * 5f, hurries, .1f); break;
                case BeastWish.Charges: Goes(prey.transform.position, hurries, style.Stops); break;
                case BeastWish.Circles:
                    Vector3 round = Quaternion.Euler(0f, _will.Side * 42f, 0f) * -to.normalized * style.Circles;
                    Goes(prey.transform.position + round, distance > style.Circles * 2f ? hurries : circlesAt, .2f);
                    break;
                default: Stands(prey.transform.position); break;
            }
        }

        private void Stands(Vector3? looks)
        {
            float off = looks.HasValue ? Off(looks.Value) : 0f;
            _motor.Want(0f, Mathf.Abs(off) < 5f ? 0f : off * 2.6f);
        }

        private float Off(Vector3 at) => Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(at - transform.position, Vector3.up), Vector3.up);

        private void Goes(Vector3 goal, float pace, float near)
        {
            Vector3 to = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
            if (to.magnitude < near) { Stands(goal); return; }
            // What stands in the way turns it aside; felt a few times a second.
            if ((_feel -= Time.deltaTime) <= 0f)
            {
                _feel = .12f;
                float ahead = Feels + _motor.Speed * .45f;
                Vector3 way = to.normalized;
                _avoid = Physics.SphereCast(transform.position + Vector3.up * .75f, .3f, transform.forward, out RaycastHit hit, ahead, Layers.Scenery, QueryTriggerInteraction.Ignore) && hit.normal.y < .5f
                    ? Vector3.Cross(Vector3.up, transform.forward) * ((Vector3.Dot(Vector3.Cross(Vector3.up, transform.forward), way + hit.normal) < 0f ? -1f : 1f) * (1.6f - hit.distance / ahead)) : Vector3.zero;
            }
            float off = Vector3.SignedAngle(transform.forward, to.normalized + _avoid * 1.6f, Vector3.up);
            _motor.Want(pace * Mathf.Lerp(1f, .3f, Mathf.InverseLerp(40f, 120f, Mathf.Abs(off))), off * 3f);
        }

        /// <summary>Thrown by a blow, and never standing inside of whom it is after.</summary>
        private void Slides(float dt)
        {
            Vector3 moved = _push * dt;
            _push *= Mathf.Exp(-PushFades * dt);
            Combatant prey = _self.Target;
            if (prey != null && !IsDead && !OutOfReach)
            {
                Vector3 from = Vector3.ProjectOnPlane(transform.position - prey.transform.position, Vector3.up);
                float room = Mathf.Max(style.Stops * .72f, trunk * 2.7f) - from.magnitude; // nobody stands in its jaws
                if (room > 0f) moved += (from.sqrMagnitude > .001f ? from.normalized : -transform.forward) * Mathf.Min(room, 2.4f * dt);
            }
            if (moved.sqrMagnitude < 1e-8f) return;
            if (moved.magnitude > .002f && Physics.Raycast(transform.position + Vector3.up * .7f, moved, .6f, Layers.Scenery, QueryTriggerInteraction.Ignore)) { _push = Vector3.zero; return; }
            Vector3 at = transform.position + moved;
            if (HorseGround.At(at, out Vector3 ground, out _)) at.y = ground.y;
            transform.position = at;
        }

        // ------------------------------------------------ its paw and its jaws
        /// <summary>How often it has struck, bitten or leapt.</summary>
        public int Attacked { get; private set; }

        private void Strikes(float dt)
        {
            Fighter me = _self.Fighter;
            _motor.Want(0f, _self.Target != null && !_begun ? Mathf.Clamp(Off(_self.Target.transform.position) * 3f, -90f, 90f) : 0f);
            _waits += dt;
            if (_body.Act != _attack) { if (_begun || _waits > 1.5f) _attack = null; return; } // over, or it never came to it
            if (_begun || _body.Since < _attack.Strikes - _self.Definition.weapon.windup - Early) return;
            if (_begun = me.TryStrike(_deed == BeastDeed.Leap ? BladeLine.Overhead : _deed == BeastDeed.Strike ? _left ? BladeLine.Left : BladeLine.Right : BladeLine.Thrust)) Attacked++;
        }

        private void LateUpdate()
        {
            if (_attack == null || Time.deltaTime <= 0f) return;
            Vector3 from, to;
            if (_deed == BeastDeed.Strike)
            {
                (from, to) = _left ? (_wristL.position, _pawL.position) : (_wristR.position, _pawR.position);
                to += (to - from).normalized * .05f + transform.forward * beyond;
            }
            else (from, to) = (_head.position, _head.position + transform.forward * (.24f + beyond));
            bool live = _self.Fighter.BladeIsLive;
            if (live && _wasLive && _self.Target != null) Sweeps(from, to);
            (_from, _to, _wasLive) = (from, to, live);
        }

        private void Sweeps(Vector3 from, Vector3 to)
        {
            for (int i = 1; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                if (!BladeTracer.FindContact(_self, _self.Target, Vector3.Lerp(_from, from, t), Vector3.Lerp(_to, to, t), .16f, out BodyZone zone, out Vector3 point)) continue;
                Landed++;
                _self.Strike(_self.Target, zone, point);
                return;
            }
        }

        // ------------------------------------------------ what can be struck
        public bool Touches(Vector3 bladeBase, Vector3 bladeTip, out BodyZone zone, out Vector3 point)
        {
            Vector3 up = Vector3.up * lenient;
            zone = BodyZone.Head;
            if (BladeGeometry.SegmentDistance(bladeBase, bladeTip, _head.position, _head.position + transform.forward * .16f, out point) < skull) return true;
            zone = BodyZone.Torso;
            if (BladeGeometry.SegmentDistance(bladeBase, bladeTip, _croup.position, _chest.position, out point) < trunk) return true;
            return lenient > 0f && BladeGeometry.SegmentDistance(bladeBase, bladeTip, _croup.position + up, _head.position + up, out point) < trunk;
        }

        public Transform Nearest(Vector3 point)
        {
            Transform best = _chest;
            if ((_croup.position - point).sqrMagnitude < (best.position - point).sqrMagnitude) best = _croup;
            return (_head.position - point).sqrMagnitude < (best.position - point).sqrMagnitude ? _head : best;
        }
    }
}
