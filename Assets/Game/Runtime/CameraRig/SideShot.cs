using UnityEngine;

namespace Game
{
    /// <summary>
    /// A very short scene from the side: the camera swings away from behind Ren until both he and the other are seen, comes slowly nearer to the wound, and swings back.
    /// It takes nothing from the player: he can move at any time, and it lets go.
    /// </summary>
    public sealed class SideShot
    {
        private const float SwingsIn = .65f, SwingsOut = .55f, Nears = 4.5f, Far = 3.0f, Near = 2.6f, Angle = 40f;

        private readonly CameraRig _rig;
        private readonly Hud _hud;
        private readonly Transform _wound;
        private readonly Vector3 _toRen, _across;
        private readonly float _free;
        private float _share, _time;
        private bool _leaves;

        /// <param name="toRen">Level, from the wounded to Ren.</param>
        public SideShot(CameraRig rig, Hud hud, Camera view, Combatant ren, Combatant other, Transform wound, Vector3 toRen)
        {
            (_rig, _hud, _wound, _toRen) = (rig, hud, wound, toRen);
            Vector3 across = Vector3.Cross(Vector3.up, toRen);
            float a = Worth(across, view, ren, other, out float roomA), b = Worth(-across, view, ren, other, out float roomB);
            (_across, _free) = a >= b ? (across, roomA) : (-across, roomB);
            rig.Director = Film;
            hud.Quiet = true;
        }

        /// <summary>Back to the player.</summary>
        public void Leave() => _leaves = true;

        private Vector3 Middle(float high) => new Vector3(_wound.position.x, _wound.position.y + high, _wound.position.z) + _toRen * .3f;

        /// <summary>How good this side is: room for the camera, nobody in the way, and not far to swing.</summary>
        private float Worth(Vector3 across, Camera view, Combatant ren, Combatant other, out float room)
        {
            Vector3 from = Middle(.7f);
            room = Physics.SphereCast(from, .2f, across, out RaycastHit hit, Far, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.distance : Far;
            float worth = room / Far + .15f * Vector3.Dot(across, (view.transform.position - from).normalized);
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == ren || all[i] == other) continue;
                Vector3 there = Vector3.ProjectOnPlane(all[i].transform.position - from, Vector3.up);
                float along = Vector3.Dot(there, across);
                if (along > 0f && along < room + .3f && (there - across * along).magnitude < .8f) worth -= .6f;
            }
            return worth;
        }

        private void Film(Camera view)
        {
            float dt = GameTime.Step;
            _time += dt;
            _share = Mathf.MoveTowards(_share, _leaves ? 0f : 1f, dt / (_leaves ? SwingsOut : SwingsIn));
            if (_leaves && _share <= 0f) { _rig.Director = null; _hud.Quiet = false; return; }
            float near = Mathf.SmoothStep(0f, 1f, _time / Nears), share = Mathf.SmoothStep(0f, 1f, _share);
            Vector3 at = Middle(Mathf.Lerp(.72f, .66f, near));
            Vector3 eye = at + _across * Mathf.Min(_free, Mathf.Lerp(Far, Near, near)) + Vector3.up * .22f;
            if (Physics.Raycast(eye + Vector3.up * 1.2f, Vector3.down, out RaycastHit ground, 3f, Layers.Scenery, QueryTriggerInteraction.Ignore)) eye.y = Mathf.Max(eye.y, ground.point.y + .3f);
            view.transform.GetPositionAndRotation(out Vector3 behind, out Quaternion looks);
            view.transform.SetPositionAndRotation(Vector3.Lerp(behind, eye, share), Quaternion.Slerp(looks, Quaternion.LookRotation(at - eye), share));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, Angle, share);
        }
    }
}
