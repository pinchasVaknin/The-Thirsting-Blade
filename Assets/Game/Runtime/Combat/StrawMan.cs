using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// A man of straw on a post. He is a fighter like any other, so everything that is true of a cut is true of a cut at him; only he does not walk, bleed or tire.
    /// Struck, he sways and turns. When he strikes, the whole of him turns on the post and an arm comes round. Works in the floor turn him (<see cref="Winder"/>),
    /// so that he faces whoever fights him from whichever side.
    /// </summary>
    [RequireComponent(typeof(Combatant))]
    [DefaultExecutionOrder(105)] // after the swords
    public sealed class StrawMan : MonoBehaviour, ITouchable
    {
        private const float ArmHigh = 1.262f, ArmLong = 1.14f, ArmThick = .11f;
        private const float DrawnBack = 34f, Round = 150f; // degrees: back before the blow, and on past the front
        private const float Stiff = 34f, Calm = 2.6f, Turns = 16f, TurnsCalm = 2.4f, Reaches = 1.75f;
        /// <summary>He is turned to his opponent so fast, degrees each second; lets him go so far aside before that; and strikes when he looks at him.</summary>
        private const float Follows = 115f, Lets = 16f, Faces = 9f;
        private const int Steps = 6;

        [SerializeField] private Transform turns;
        [SerializeField] private float minPause = 1.5f, maxPause = 2.8f;

        private Combatant _self;
        private Vector2 _lean, _leanSpeed;
        private float _yaw, _yawSpeed, _armWas, _pause;
        private bool _wasLive, _touched, _moved, _follows;
        private Quaternion _home;

        /// <summary>The one that stands in the world, or null.</summary>
        public static StrawMan Here { get; private set; }

        public Combatant Body => _self;
        /// <summary>What drives him; without it he only stands there.</summary>
        public Winder Winder { get; set; }
        /// <summary>How he is turned in the world, degrees.</summary>
        public float Angle => transform.eulerAngles.y + _yaw;
        /// <summary>He strikes when somebody stands near him.</summary>
        public bool Strikes { get; set; }
        /// <summary>His arm has gone round and touched nothing.</summary>
        public event Action Missed;

        private void Awake()
        {
            _self = GetComponent<Combatant>();
            _home = transform.rotation;
            _self.Jolted += thrown => Sway(thrown);
            _self.Fighter.StateChanged += OnStateChanged;
        }

        private void Start() => _self.Motor.enabled = false; // he stands on his post

        private void OnEnable() => Here = this;
        private void OnDisable() { if (Here == this) Here = null; }

        /// <summary>The works turn him, whatever he does.</summary>
        public void Turn(float degrees) => transform.rotation *= Quaternion.Euler(0f, degrees, 0f);

        /// <summary>Slowly round to whoever fights him, or back to where he looked; he does not follow every step.</summary>
        /// <returns>True when he looks at him.</returns>
        private bool Follow(float dt)
        {
            Vector3 to = _self.Target != null ? _self.Target.transform.position - transform.position : _home * Vector3.forward;
            to.y = 0f;
            float off = Vector3.Angle(transform.forward, to);
            _follows = off > (_follows ? 1f : _self.Target != null ? Lets : 2f);
            if (_follows) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), Follows * dt);
            return off < Mathf.Max(Faces, Lets);
        }

        private void Sway(Vector3 thrown)
        {
            Vector3 local = transform.InverseTransformDirection(thrown);
            _leanSpeed += new Vector2(local.x, local.z) * 34f;
            _yawSpeed += local.x * 95f;
        }

        private void OnStateChanged(CombatState state)
        {
            if (state == CombatState.Strike) (_touched, _wasLive) = (false, false);
            if (state == CombatState.Recovery && !_touched) Missed?.Invoke();
            if (state == CombatState.Idle) _pause = UnityEngine.Random.Range(minPause, maxPause);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Fighter me = _self.Fighter;
            bool driven = Winder != null && Winder.Drives, faces = (Winder == null || !Winder.Going) && (me.State == CombatState.Idle || me.State == CombatState.Windup && me.Progress < .5f) && (driven || _self.Target == null) && Follow(dt);
            if (Strikes && driven && faces && _self.Target != null && me.State == CombatState.Idle && _self.DistanceTo(_self.Target) < Reaches && _self.Target.Fighter.State != CombatState.Stagger && (_pause -= dt) <= 0f)
            {
                me.TryStrike(UnityEngine.Random.value < .5f ? BladeLine.Right : BladeLine.Left);
                Winder.Struck();
            }
            if (!_moved && me.State == CombatState.Idle && _lean.sqrMagnitude + _leanSpeed.sqrMagnitude + Mathf.Abs(_yaw) + Mathf.Abs(_yawSpeed) < .01f) return; // he stands still
            _moved = false;

            // He turns to his right to bring the right arm back, and then to his left.
            float side = me.Line.Angle < 0f ? -1f : 1f;
            if (me.State == CombatState.Windup) Lead(Mathf.SmoothStep(0f, 1f, me.Progress * 1.15f) * DrawnBack * side, dt);
            else if (me.BladeIsLive) Lead(Mathf.Lerp(DrawnBack, -Round, Eased(me.Progress)) * side, dt);
            else
            {
                // Both arms are alike: he comes to rest at the nearer of the two.
                if (Mathf.Abs(_yaw) > 90f) _yaw -= 180f * Mathf.Sign(_yaw);
                _yawSpeed += (-Turns * _yaw - TurnsCalm * _yawSpeed) * dt;
                _yaw += _yawSpeed * dt;
            }
            for (float left = dt; left > 0f; left -= .01f)
            {
                float step = Mathf.Min(left, .01f);
                _leanSpeed += (-Stiff * _lean - Calm * _leanSpeed) * step;
                _lean = Vector2.ClampMagnitude(_lean + _leanSpeed * step, 15f);
            }
            turns.localRotation = Quaternion.AngleAxis(_lean.magnitude, new Vector3(_lean.y, 0f, -_lean.x)) * Quaternion.Euler(0f, _yaw, 0f);

            if (me.BladeIsLive && _self.Target != null)
            {
                if (_wasLive) Sweep(side);
                _wasLive = true;
            }
            _armWas = _yaw;
        }

        private static float Eased(float t) => t * t * (3f - 2f * t) * .5f + t * t * .5f;

        private void Lead(float yaw, float dt) => (_yawSpeed, _yaw, _moved) = ((yaw - _yaw) / dt * .5f, yaw, true);

        /// <summary>Where the arm has been since the last frame: a sword in its way stops it, a body is shoved.</summary>
        private void Sweep(float side)
        {
            Vector3 middle = transform.position + Vector3.up * ArmHigh;
            for (int i = 1; i <= Steps; i++)
            {
                Vector3 along = transform.rotation * Quaternion.Euler(0f, Mathf.Lerp(_armWas, _yaw, i / (float)Steps), 0f) * new Vector3(side, 0f, 0f);
                if (!BladeTracer.FindContact(_self, _self.Target, middle + along * .3f, middle + along * ArmLong, ArmThick, out BodyZone zone, out Vector3 point)) continue;
                _touched = true;
                _self.Strike(_self.Target, zone, point);
                return;
            }
        }

        public Transform Nearest(Vector3 point) => turns;

        public bool Touches(Vector3 bladeBase, Vector3 bladeTip, out BodyZone zone, out Vector3 point)
        {
            Vector3 P(float x, float y) => turns.TransformPoint(new Vector3(x, y, 0f));
            zone = BodyZone.Torso;
            if (BladeGeometry.SegmentDistance(bladeBase, bladeTip, P(0f, .70f), P(0f, 1.28f), out point) < .16f) return true;
            zone = BodyZone.Head;
            if (BladeGeometry.SegmentDistance(bladeBase, bladeTip, P(0f, 1.50f), P(0f, 1.57f), out point) < .12f) return true;
            zone = BodyZone.Arms;
            return BladeGeometry.SegmentDistance(bladeBase, bladeTip, P(-.52f, 1.265f), P(.52f, 1.265f), out point) < .06f;
        }
    }
}
