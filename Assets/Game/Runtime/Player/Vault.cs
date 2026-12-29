using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Something low enough to get over: where its near and far edge are, how high it is, and where he comes down.</summary>
    public struct Ledge
    {
        /// <summary>The middle of the top.</summary>
        public Vector3 Top, Way, Lands;
        public float Height, Thick;

        private static readonly Collider[] InTheWay = new Collider[8];
        private const float Shoulders = .24f;

        /// <summary>Looks for one before him.</summary>
        public static bool Find(Vector3 at, Vector3 forward, out Ledge ledge)
        {
            ledge = default;
            Vector3 way = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            // The nearest thing between knee and breast.
            float near = float.MaxValue;
            Vector3 face = default;
            for (float high = .45f; high < Vaulting.High; high += .2f)
                if (Hit(at + Vector3.up * high, way, Vaulting.Before, out RaycastHit hit) && hit.distance < near) (near, face) = (hit.distance, hit.normal);
            if (near > Vaulting.Before) return false;
            Vector3 across = Vector3.ProjectOnPlane(-face, Vector3.up);
            if (across.sqrMagnitude < .3f || Vector3.Angle(across, way) > 48f) return false; // a slope, or he goes along it
            way = across.normalized;
            if (!Hit(at + Vector3.up * .45f, way, Vaulting.Before + .4f, out RaycastHit straight) && !Hit(at + Vector3.up * .85f, way, Vaulting.Before + .4f, out straight)) return false;
            near = Mathf.Min(near, straight.distance);

            // How high it is, and how thick: felt from above, a hand's breadth at a time.
            float top = 0f, far = near;
            bool on = false;
            for (float along = near + .02f; along < near + Vaulting.Thick + .3f; along += .05f)
            {
                bool there = Physics.Raycast(at + way * along + Vector3.up * (Vaulting.High + .55f), Vector3.down, out RaycastHit down, Vaulting.High + .55f - Vaulting.Low, Layers.Scenery, QueryTriggerInteraction.Ignore);
                if (there) (on, far, top) = (true, along, Mathf.Max(top, down.point.y - at.y));
                else if (on) break;
            }
            if (!on) return false;
            Vector3 beyond = at + way * (far + .62f);
            if (!Physics.Raycast(beyond + Vector3.up * (top + .4f), Vector3.down, out RaycastHit ground, top + .4f + Vaulting.Drop + .1f, Layers.Scenery, QueryTriggerInteraction.Ignore) || ground.normal.y < .75f) return false;
            float drop = at.y - ground.point.y;
            if (drop < -.45f || !Vaulting.MayBeGotOver(top, far - near, drop)) return false;
            // Nothing over it, and room to stand beyond.
            if (Physics.CheckCapsule(at + way * near + Vector3.up * (top + .48f), beyond + Vector3.up * (top + .48f), Shoulders + .1f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.CheckCapsule(ground.point + Vector3.up * .5f, ground.point + Vector3.up * 1.6f, Shoulders, Layers.Scenery, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.OverlapCapsuleNonAlloc(ground.point + Vector3.up * .5f, ground.point + Vector3.up * 1.6f, Shoulders, InTheWay, 1 << Layers.CharacterIndex) > 0) return false;
            ledge = new Ledge { Top = at + way * ((near + far) * .5f) + Vector3.up * top, Way = way, Lands = ground.point, Height = top, Thick = far - near };
            return true;
        }

        private static bool Hit(Vector3 from, Vector3 way, float far, out RaycastHit hit) => Physics.Raycast(from, way, out hit, far, Layers.Scenery, QueryTriggerInteraction.Ignore);
    }

    /// <summary>He gets over a fence with his hands on it (<see cref="Vaulting"/>). The hands stay where they touch it.</summary>
    public sealed class Vault : PlayerController.ILabour
    {
        private const float GoesOn = 1.9f;

        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly CameraRig _view;
        private readonly PlayerController _player;
        private readonly Ledge _ledge;
        private readonly Vaulting _course;
        private readonly Vector3 _left, _right;
        private readonly float _size;
        private Vector3 _from;
        private Quaternion _faced;
        private float _speed;
        private bool _begun;

        public Vaulting Course => _course;
        public Ledge Ledge => _ledge;

        public Vault(PlayerController player, CameraRig view, Ledge ledge)
        {
            (_player, _view, _ledge) = (player, view, ledge);
            (_self, _body) = (player.GetComponent<Combatant>(), player.GetComponent<SwordAnimator>());
            _size = _body.GetComponentInChildren<Animator>().transform.lossyScale.y;
            _speed = Mathf.Max(0f, Vector3.Dot(_self.Motor.Velocity, ledge.Way));
            _course = new Vaulting(ledge.Height, _speed);
            Vector3 aside = Vector3.Cross(Vector3.up, ledge.Way);
            // A little to the left of the middle: the legs pass on the right.
            _left = On(ledge.Top - aside * .27f);
            _right = On(ledge.Top + aside * .20f);
        }

        /// <summary>The wrist is as high over the top as a hand is thick.</summary>
        private Vector3 On(Vector3 at) => (Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out RaycastHit hit, .55f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point : at) + Vector3.up * .055f - _ledge.Way * .05f;

        private Vector3 Seen(Vector3 point) => Quaternion.Inverse(_self.transform.rotation) * (point - _self.transform.position) / _size;

        public bool Goes(float dt)
        {
            _view.Turn(_player.Intent.Look);
            if (!_begun)
            {
                if (!_body.Sheathed) { _self.Motor.Move(Vector3.zero); _self.Motor.Face(_ledge.Way); return true; }
                _begun = true;
                (_from, _faced) = (_self.transform.position, _self.transform.rotation);
                _self.Motor.Move(Vector3.zero);
                _self.Motor.SetSolid(false);
            }
            _course.Tick(dt);
            Vector3 flat = Vector3.ProjectOnPlane(_ledge.Lands - _from, Vector3.up);
            float p = _course.Progress, whole = Mathf.Max(.3f, flat.magnitude), along = Vaulting.Along(p, Mathf.Min(2.4f, _speed * _course.Length / whole), Mathf.Min(1.6f, GoesOn * _course.Length / whole));
            Vector3 at = _from + flat * along;
            at.y = Mathf.Lerp(_from.y, _ledge.Lands.y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Vaulting.Leaves, Vaulting.Lands, p)));
            _self.transform.SetPositionAndRotation(at, Quaternion.Slerp(_faced, Quaternion.LookRotation(_ledge.Way), Mathf.SmoothStep(0f, 1f, p / Vaulting.Holds)));
            _body.Bends = VaultPosture.Of(_course, (_ledge.Top.y - at.y) / _size, Seen(_left), Seen(_right));
            _body.Seated = _course.Weight;
            if (!_course.IsOver) return true;
            _self.Motor.Teleport(_self.transform.position + Vector3.up * .02f, _self.transform.rotation);
            _self.Motor.Move(Vector3.zero);
            return false;
        }
    }
}
