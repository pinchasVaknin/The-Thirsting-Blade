using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Films a conversation: where the camera stands for every line. It stays on one side of the two, so that they always look at each other across the picture,
    /// never stands in a wall, and sees faces rather than the backs of heads.
    /// </summary>
    public sealed class TalkStage
    {
        private const float Skin = .12f, FaceSeen = 72f;

        /// <summary>Somebody before the camera.</summary>
        private sealed class Actor
        {
            private readonly Transform _root, _head;
            private readonly VillagerMind _mind;

            public Actor(Transform root)
            {
                _root = root;
                _mind = root.GetComponent<VillagerMind>();
                _head = root.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            }

            public Transform Root => _root;
            public Vector3 Head => _head.position + Vector3.up * .06f;
            public Vector3 Forward { get { Vector3 f = _mind != null ? _mind.Ahead : _root.forward; f.y = 0f; return f.normalized; } }
        }

        private readonly Staging _staging = new Staging();
        private readonly Actor _self, _other;
        private float _side = 1f;
        private Vector3 _eye, _focus, _drift;
        private float _angle, _since;
        private Actor _held;
        private bool _onBoth;
        private Vector3 Middle => (_self.Head + _other.Head) * .5f + Vector3.down * .18f;
        private Vector3 _heldFrom;

        public TalkStage(Transform self, Transform other)
        {
            (_self, _other) = (new Actor(self), new Actor(other));
            // The side with more room.
            float right = 0f, left = 0f;
            foreach (Actor who in new[] { _self, _other })
            {
                right += Free(who.Head, Across(1f), 2.5f);
                left += Free(who.Head, Across(-1f), 2.5f);
            }
            _side = right >= left ? 1f : -1f;
        }

        public Transform Other => _other.Root;
        /// <summary>There is a picture; otherwise the camera of the game goes on.</summary>
        public bool Stands { get; private set; }

        /// <summary>The picture for the next line.</summary>
        /// <param name="shown">Somebody to be seen instead of who speaks; may be null.</param>
        public void Cut(Line line, bool selfSpeaks, Transform shown)
        {
            Shot shot = _staging.Next(line);
            Actor who = selfSpeaks ? _self : _other, to = selfSpeaks ? _other : _self;
            _since = 0f;
            Stands = shown != null ? OnFace(new Actor(shown), _self, 2.5f, 1.5f)
                : shot == Shot.Both && OnBoth() || shot != Shot.Close && OverShoulder(who, to) || OnFace(who, to, 1.25f, .62f);
        }

        /// <summary>Puts the camera there, creeping nearer.</summary>
        public void Film(Camera view, float dt)
        {
            _since += dt;
            if (_onBoth) _focus = Vector3.Lerp(_focus, Middle, 1f - Mathf.Exp(-2.5f * dt)); // one of them may be getting up
            else if (_held != null) _focus = Vector3.Lerp(_focus, _held.Head + _heldFrom, 1f - Mathf.Exp(-2.5f * dt));
            Vector3 eye = _eye + _drift * (1f - Mathf.Exp(-_since * .16f));
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_focus - eye));
            view.fieldOfView = _angle;
        }

        private Vector3 Between { get { Vector3 to = _other.Head - _self.Head; to.y = 0f; return to.sqrMagnitude < .01f ? _self.Forward : to; } }
        private Vector3 Across(float side) => Vector3.Cross(Vector3.up, Between.normalized) * side;

        private static float Free(Vector3 from, Vector3 way, float far) =>
            Physics.SphereCast(from, Skin, way.normalized, out RaycastHit hit, far, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.distance : far;

        private static bool Sees(Vector3 eye, Vector3 point) => Free(point, eye - point, (eye - point).magnitude) >= (eye - point).magnitude - .01f;

        private bool Take(Vector3 eye, Vector3 focus, Actor held, float high)
        {
            float far = (focus - eye).magnitude;
            (_eye, _focus, _held, _onBoth, _heldFrom) = (eye, focus, held, held == null, held == null ? Vector3.zero : focus - held.Head);
            _angle = Mathf.Clamp(2f * Mathf.Atan(high * .5f / far) * Mathf.Rad2Deg, 14f, 52f);
            _drift = (focus - eye) * .10f;
            return true;
        }

        /// <summary>The two of them from the side.</summary>
        private bool OnBoth()
        {
            float apart = Between.magnitude;
            Vector3 middle = Middle;
            for (int turn = 0; turn < 2; turn++)
            {
                // A little from behind Ren, so that the other one is seen from the front.
                Vector3 way = (Across(_side) - Between.normalized * .45f).normalized;
                Vector3 eye = middle + way * Mathf.Max(2.3f, apart * 1.05f) + Vector3.up * .22f;
                if (Sees(eye, _self.Head) && Sees(eye, _other.Head)) return Take(eye, middle, null, Mathf.Max(1.6f, apart * .62f + .8f));
                _side = -_side;
            }
            return false;
        }

        private bool OverShoulder(Actor who, Actor to)
        {
            Vector3 way = to.Head - who.Head;
            way.y = 0f;
            if (Vector3.Angle(who.Forward, way) > FaceSeen) return false; // only the back of a head
            // Behind the listener, on the side where the camera stood before.
            Vector3 eye = to.Head + way.normalized * .72f + Across(_side) * .40f + Vector3.up * .05f;
            return Sees(eye, who.Head) && Sees(eye, to.Head) && Take(eye, who.Head + Vector3.down * .12f, who, 1.15f);
        }

        /// <summary>The face from before it, a little from the side.</summary>
        private bool OnFace(Actor who, Actor to, float far, float high)
        {
            Vector3 way = to.Head - who.Head;
            way.y = 0f;
            Vector3 ahead = Vector3.Slerp(who.Forward, way.normalized, Vector3.Angle(who.Forward, way) < 100f ? .5f : .15f);
            float side = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, ahead), Across(_side)));
            foreach (float reach in new[] { 1f, .75f })
            foreach (float turn in new[] { 24f, -24f, 48f, -48f, 5f })
            {
                Vector3 eye = who.Head + Quaternion.Euler(0f, turn * side, 0f) * ahead * (far * reach) + Vector3.up * .03f;
                // Nor may the listener stand in the picture.
                Vector3 line = eye - who.Head, listener = to.Head - who.Head;
                float along = Vector3.Dot(listener, line.normalized);
                if (along > 0f && along < line.magnitude + .35f && (listener - line.normalized * along).magnitude < .38f) continue;
                if (Sees(eye, who.Head)) return Take(eye, who.Head + Vector3.down * (high * .10f), who, high);
            }
            return false;
        }
    }
}
