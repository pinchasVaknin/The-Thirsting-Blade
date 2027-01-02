using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    /// <summary>
    /// One camera, three ways of looking: wide while travelling, close over the shoulder in a duel,
    /// and short cinematic snapshots. Everything blends, nothing cuts except a snapshot.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class CameraRig : MonoBehaviour
    {
        [System.Serializable]
        private struct Framing
        {
            public float distance, height, side, fieldOfView;

            public static Framing Lerp(in Framing a, in Framing b, float t) => new Framing
            {
                distance = Mathf.Lerp(a.distance, b.distance, t), height = Mathf.Lerp(a.height, b.height, t),
                side = Mathf.Lerp(a.side, b.side, t), fieldOfView = Mathf.Lerp(a.fieldOfView, b.fieldOfView, t)
            };
        }

        [SerializeField] private Camera view;
        public Camera View => view;
        [SerializeField] private Combatant player;
        [SerializeField] private Volume snapshotLook;
        [SerializeField] private Framing travel = new Framing { distance = 4.3f, height = 1.55f, side = .35f, fieldOfView = 58f };
        [SerializeField] private Framing duel = new Framing { distance = 2.9f, height = 1.58f, side = .5f, fieldOfView = 50f };
        [SerializeField, Tooltip("When several fight him: further back, to see who comes from the side.")] private Framing crowd = new Framing { distance = 4.0f, height = 1.72f, side = .45f, fieldOfView = 57f };
        [SerializeField] private Framing seated = new Framing { distance = 3.1f, height = 1.0f, side = .3f, fieldOfView = 56f };
        [SerializeField, Tooltip("Over the shoulder, with the bow in his hand.")] private Framing bow = new Framing { distance = 1.95f, height = 1.60f, side = .56f, fieldOfView = 54f };
        [SerializeField] private Framing ride = new Framing { distance = 5.2f, height = 2.15f, side = .35f, fieldOfView = 58f };
        [SerializeField, Tooltip("The horse gallops.")] private Framing gallop = new Framing { distance = 7.2f, height = 2.35f, side = .25f, fieldOfView = 65f };
        [SerializeField, Tooltip("Degrees the duel camera swings out to the right, so the player never hides the opponent.")] private float duelSwing = 28f;
        [SerializeField, Range(0f, 1f)] private float shakeStrength = .7f;

        /// <summary>He aims with the bow; and how far it is drawn: the view comes nearer.</summary>
        public bool AimsBow { get; set; }
        public float Draws { get; set; }
        /// <summary>He holds his breath: so many degrees narrower.</summary>
        public float Nearer { get; set; }
        private float _bow;

        private float _pitch = 10f;
        private float _duelBlend, _crowdBlend;
        private float _trauma;
        private float _pushIn;
        private float _reach = 4f;
        private Vector3 _pivot;
        private bool _placed;
        private SwordAnimator _body;
        private int _rehearse = 5;

        private Transform _snapA, _snapB;
        private float _snapTime, _snapLength;

        public float Yaw { get; private set; }
        public bool InSnapshot => _snapLength > 0f;

        /// <summary>The horse he sits on; the view goes with it instead of with him, who is thrown up and down. Null when he walks.</summary>
        public Transform Mount { get; set; }
        /// <summary>How far it is in a gallop, 0..1.</summary>
        public float Gallops { get; set; }
        private float _riding, _mountYaw, _sinceTurned, _far;

        /// <summary>It turns with the horse, and comes back behind it when the mouse has rested for a while.</summary>
        private void GoWithMount(float dt)
        {
            _riding = Mathf.MoveTowards(_riding, Mount != null ? 1f : 0f, dt * .55f);
            _far = Mathf.Lerp(_far, Mount != null ? Gallops : 0f, Ease(1.6f, dt));
            if (Mount == null) { _mountYaw = float.NaN; return; }
            float yaw = Mount.eulerAngles.y, turned = float.IsNaN(_mountYaw) ? 0f : Mathf.DeltaAngle(_mountYaw, yaw);
            bool goes = (Mount.position - _pivot).sqrMagnitude > .0009f;
            _mountYaw = yaw;
            Yaw += turned;
            _sinceTurned += dt;
            if (goes && _sinceTurned > 2f) Yaw = Mathf.LerpAngle(Yaw, yaw, Ease(.9f * Mathf.Clamp01(_sinceTurned - 2f), dt));
        }

        public void Turn(Vector2 look)
        {
            if (look.sqrMagnitude > .0004f) _sinceTurned = 0f;
            look *= 1f - .45f * _bow * Draws; // a steady hand
            Yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, -35f, 65f);
        }

        /// <summary>Adds shake from 0 (none) to 1 (violent). It fades by itself in real time.</summary>
        public void Kick(float trauma) => _trauma = Mathf.Min(1f, _trauma + trauma);

        /// <summary>Leans the view into a decisive moment, 0..1, and eases back by itself.</summary>
        public void PushIn(float strength) => _pushIn = Mathf.Max(_pushIn, strength);

        /// <summary>Frames two fighters from the side for a moment.</summary>
        public void Snapshot(Transform first, Transform second, float seconds)
        {
            _snapA = first;
            _snapB = second;
            _snapTime = 0f;
            _snapLength = seconds;
        }

        /// <summary>Rests on a thing for a while, very near. It cannot be skipped.</summary>
        /// <param name="along">Where on it to look, in its own space.</param>
        /// <param name="from">The way from there to the camera, in the world.</param>
        public void Dwell(Transform thing, Vector3 along, Vector3 from, float seconds)
        {
            (_snapA, _snapB, _along, _from, _snapTime, _snapLength) = (thing, null, along, from, 0f, seconds);
        }

        private Vector3 _along, _from;

        public void EndSnapshot() { if (_snapB != null) _snapLength = 0f; }

        /// <summary>A conversation is being filmed; null goes back to the player.</summary>
        public TalkStage Stage { get; set; }

        /// <summary>Somebody else places the camera, after everything has moved; null goes back to the player.</summary>
        public System.Action<Camera> Director { get; set; }

        /// <summary>For whoever directs the camera: what is further away than x is no longer sharp, and beyond y not at all, metres. Null for the usual picture.</summary>
        public Vector2? Focus { get; set; }
        private bool _focused;
        private UnityEngine.Rendering.Universal.DepthOfField _lens;

        private void Focuses()
        {
            if (Director == null) Focus = null;
            if (!Focus.HasValue && !_focused) return;
            if (_lens == null) snapshotLook.profile.TryGet(out _lens);
            _focused = Focus.HasValue;
            Vector2 wanted = Focus ?? new Vector2(9f, 20f);
            _lens.gaussianStart.Override(wanted.x);
            _lens.gaussianEnd.Override(wanted.y);
            snapshotLook.weight = _focused ? 1f : 0f;
        }

        private Transform _outlook;

        /// <summary>Stands at a place and looks over the land, breathing a little; null goes back to the player.</summary>
        public void Overlook(Transform place) => _outlook = place;

        private void Behold()
        {
            float t = Time.unscaledTime;
            view.transform.SetPositionAndRotation(_outlook.position + _outlook.right * (.35f * Mathf.Sin(t * .11f)) + Vector3.up * (.06f * Mathf.Sin(t * .23f)), _outlook.rotation * Quaternion.Euler(.3f * Mathf.Sin(t * .17f), 1.1f * Mathf.Sin(t * .09f), 0f));
            view.fieldOfView = 46f;
        }

        /// <summary>Looks that way at once: after everything was dark.</summary>
        public void LookAlong(float yaw, float pitch = 10f)
        {
            (Yaw, _pitch, _pivot) = (yaw, pitch, player.transform.position);
        }

        private void LateUpdate()
        {
            if (GameTime.Paused) return;
            if (!player.isActiveAndEnabled) { _placed = false; return; }
            float dt = Time.unscaledDeltaTime;
            if (!_placed)
            {
                _placed = true;
                Yaw = player.transform.eulerAngles.y;
                _pivot = player.transform.position;
            }
            GoWithMount(dt);
            _pivot = Vector3.Lerp(_pivot, Mount != null ? Mount.position : player.transform.position, Ease(16f, dt));
            _trauma = Mathf.Max(0f, _trauma - dt * 1.9f);
            _pushIn = Mathf.Max(0f, _pushIn - dt * 1.1f);

            if (InSnapshot && (_snapTime += dt) >= _snapLength) _snapLength = 0f;
            snapshotLook.weight = Mathf.MoveTowards(snapshotLook.weight, InSnapshot && _snapB != null ? 1f : 0f, dt * 5f);
            // The first use of a look makes the graphics card stop and prepare it. That happens here, while the screen is still dark.
            if (_rehearse > 0) snapshotLook.weight = --_rehearse > 0 ? 1f : 0f;
            Follow(dt);
            if (InSnapshot) FrameSnapshot();
            else if (Stage != null && Stage.Stands) Stage.Film(view, dt);
            if (Director != null) Director(view);
            Focuses();
            if (_outlook != null) Behold();
            Shake();
        }

        private void Follow(float dt)
        {
            Combatant target = player.Target;
            var all = Combatant.All;
            int against = 0;
            for (int i = 0; i < all.Count; i++) if (all[i].Target == player && !all[i].Fighter.IsOut) against++;
            _crowdBlend = Mathf.MoveTowards(_crowdBlend, against > 1 ? 1f : 0f, dt * .9f);
            float several = Mathf.SmoothStep(0f, 1f, _crowdBlend);
            _duelBlend = Mathf.MoveTowards(_duelBlend, target != null ? 1f : 0f, dt * 1.6f);
            if (target != null)
            {
                Vector3 line = target.transform.position + Vector3.up * 1.15f - (_pivot + Vector3.up * 1.45f);
                float yaw = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg - duelSwing * (1f - .35f * several);
                Yaw = Mathf.LerpAngle(Yaw, yaw, Ease(Mathf.Lerp(6.5f, 4.2f, several), dt)); // from one to the other without a jerk
                _pitch = Mathf.Lerp(_pitch, 9f, Ease(4f, dt));
            }
            if (_body == null) _body = player.GetComponent<SwordAnimator>();
            Framing f = Framing.Lerp(Framing.Lerp(travel, seated, Mathf.SmoothStep(0f, 1f, _body.Astride ? 0f : _body.Seated)), Framing.Lerp(duel, crowd, several), Mathf.SmoothStep(0f, 1f, _duelBlend));
            if (_riding > 0f) f = Framing.Lerp(f, Framing.Lerp(ride, gallop, Mathf.SmoothStep(0f, 1f, _far)), Mathf.SmoothStep(0f, 1f, _riding));
            _bow = Mathf.MoveTowards(_bow, AimsBow ? 1f : 0f, dt * 3.2f);
            if (_bow > 0f)
            {
                f = Framing.Lerp(f, bow, Mathf.SmoothStep(0f, 1f, _bow));
                f.fieldOfView -= (8f * Draws + Mathf.SmoothStep(0f, 1f, Nearer / Core.HeldBreath.Nearer) * Core.HeldBreath.Nearer) * _bow;
                if (_body.Stoops) f.height -= .22f * _bow;
            }
            float close = Mathf.SmoothStep(0f, 1f, _pushIn);
            f.fieldOfView -= 8f * close;
            f.distance *= 1f - .12f * close;
            Quaternion rotation = Quaternion.Euler(_pitch, Yaw, 0f);
            Vector3 anchor = _pivot + Vector3.up * f.height;
            float free = Room(anchor, rotation, f.side, f.distance);
            // Pull in at once so walls never cut the view, ease back out.
            _reach = free < _reach ? free : Mathf.Lerp(_reach, free, Ease(4f, dt));
            view.transform.SetPositionAndRotation(Place(anchor, rotation, f.side, f.distance, _reach), rotation);
            view.fieldOfView = f.fieldOfView;
        }

        /// <summary>How far back the camera may go before a wall or a roof comes between it and the player.</summary>
        public static float Room(Vector3 anchor, Quaternion rotation, float side, float distance)
        {
            Vector3 way = (rotation * new Vector3(side, 0f, -distance)).normalized;
            return Physics.SphereCast(anchor, .22f, way, out RaycastHit hit, distance, Layers.Scenery, QueryTriggerInteraction.Ignore) ? Mathf.Max(.6f, hit.distance) : distance;
        }

        /// <summary>Where the camera is when it is so far back.</summary>
        public static Vector3 Place(Vector3 anchor, Quaternion rotation, float side, float distance, float reach) =>
            anchor + rotation * new Vector3(side * reach / distance, 0f, -reach);

        private void FrameSnapshot()
        {
            float t = _snapTime / _snapLength;
            if (_snapB == null) { FrameThing(t); return; }
            Vector3 a = _snapA.position, b = _snapB.position, line = b - a;
            line.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, line.normalized);
            // Low and close behind the challenger's hip, drifting: the blade in front, the player beyond.
            Vector3 position = a - line.normalized * 1.25f + side * Mathf.Lerp(1.05f, .75f, t) + Vector3.up * Mathf.Lerp(1.0f, 1.15f, t);
            Vector3 focus = Vector3.Lerp(a, b, .55f) + Vector3.up * 1.2f;
            if (Physics.Raycast(position + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 6f, Layers.Scenery)) position.y = Mathf.Max(position.y, ground.point.y + .35f);
            view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            view.fieldOfView = 38f;
        }

        private void FrameThing(float t)
        {
            // Comes slowly nearer while it goes along the steel.
            Vector3 focus = _snapA.TransformPoint(Vector3.Lerp(_along * .8f, _along * 1.25f, Mathf.SmoothStep(0f, 1f, t))), eye = focus + _from * Mathf.Lerp(1.12f, .82f, Mathf.SmoothStep(0f, 1f, t));
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            view.fieldOfView = 40f;
        }

        private void Shake()
        {
            float amount = _trauma * _trauma * shakeStrength, t = Time.unscaledTime * 24f;
            if (amount <= 0f) return;
            view.transform.rotation *= Quaternion.Euler(Noise(t, 0f) * 1.8f * amount, Noise(t, 7f) * 1.8f * amount, Noise(t, 13f) * 2.4f * amount);
        }

        private static float Noise(float t, float seed) => Mathf.PerlinNoise(t, seed) * 2f - 1f;
        private static float Ease(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
    }
}
