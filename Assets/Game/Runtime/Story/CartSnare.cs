using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The film of the overturned cart (<see cref="Snare"/>): Ren lifts it with both hands, two men come out from under it and stand on both sides of him, a string is heard from the trees.
    /// He lets go, turns and draws in one movement, the arrow is split by the edge as it comes up, one half goes between sword and shoulder, the other one cuts his cheek.
    /// Left out by holding the key, everything is as it would be afterwards.
    /// </summary>
    public sealed class CartSnare : PlayerController.ILabour
    {
        /// <summary>Who and what takes part. Places are seen from the cart: right, up and ahead of its hinge, metres; its near edge is at -Edge.</summary>
        public sealed class Cast
        {
            public PlayerController Player;
            public CameraRig Rig;
            public Hud Hud;
            public Action<string, string> Says;
            public Transform Cart;
            public Vector3 Place;
            public Quaternion Way;
            public Bandit Young, Old, Leader;
            public Bow Bow;
            public SplitArrow Arrow;
            /// <summary>The wound on his cheek.</summary>
            public Action Cut, Bleeds;
            public AudioClip Creaks, Knocks, Thuds, Rings, Grazes;

            public Vector3 At(float x, float z, float high = 0f) => Place + Way * new Vector3(x, high, z);
            public Quaternion Looks(float yaw) => Way * Quaternion.Euler(0f, yaw, 0f);
        }

        public const float Edge = 1.42f, StandsAt = Edge + .36f, Grip = .27f, SkipsAfter = .7f;
        /// <summary>From which side the arrow comes, degrees from where he looks while he lifts, and from how far; so near the leader comes to talk.</summary>
        public const float From = -130f, Shoots = 14f, TalksAt = 8.2f;
        public static readonly Vector2 OldLies = new Vector2(-.78f, -1.28f), YoungLies = new Vector2(.28f, -.72f), OldRises = new Vector2(-2.25f, -2.20f), YoungRises = new Vector2(1.60f, -3.05f), OldStands = new Vector2(-2.45f, -1.55f), YoungStands = new Vector2(1.55f, -3.60f);

        /// <summary>The younger one lies across under the bed of the cart, or he would look out behind the mat.</summary>
        public const float OldLooks = 180f, YoungLooks = 112f;

        private enum Part { Goes, Lifts, Flight, Settles }

        private readonly Cast _c;
        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly Transform _head;
        private readonly float _size;
        private Part _part;
        private float _time, _angle, _held, _sinceDrop, _dropped, _walkedOld, _walkedYoung, _settled;
        private int _said;
        private bool _letGo, _creaked, _landed, _drawing, _bowSounds, _skipped, _placed, _over;
        private Vector3 _comes;
        private string _shot = "";

        /// <summary>The film is over: the leader begins to talk.</summary>
        public event Action Over;
        public SplitArrow Arrow => _c.Arrow;
        /// <summary>What is filmed now, for the tools.</summary>
        public string Shot => _shot;
        public bool IsOver => _over;
        public float Clock => _time;

        public CartSnare(Cast cast)
        {
            _c = cast;
            _self = cast.Player.GetComponent<Combatant>();
            _body = cast.Player.GetComponent<SwordAnimator>();
            var bones = cast.Player.GetComponentInChildren<Animator>();
            (_head, _size) = (bones.GetBoneTransform(HumanBodyBones.Head), bones.transform.lossyScale.y);
            _angle = Snare.Pinned;
            _comes = cast.Way * Quaternion.Euler(0f, From, 0f) * Vector3.forward;
            _c.Arrow.Splits += Splits;
            _c.Arrow.Grazes += Grazes;
        }

        private Vector3 Stand => _c.At(0f, -StandsAt);
        private Vector3 Leader(float far) => Stand + _comes * far;
        private static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        public bool Goes(float dt)
        {
            if (_over) return false;
            if (_part != Part.Goes && Skips()) { Finish(); return false; }
            switch (_part)
            {
                case Part.Goes: Goes(); break;
                case Part.Lifts: Lifts(dt); break;
                case Part.Flight: Flies(dt); break;
                default: Settles(dt); break;
            }
            _c.Cart.rotation = _c.Way * Quaternion.Euler(_angle, 0f, 0f);
            return !_over;
        }

        private bool Skips()
        {
            if (!_c.Player.HoldsTalk) (_held, _letGo) = (0f, true);
            else if (_letGo) _held += GameTime.Step;
            _c.Hud.Skips = _held / SkipsAfter;
            return _held >= SkipsAfter;
        }

        /// <summary>To the edge of the cart, on his own feet.</summary>
        private void Goes()
        {
            _time += Time.deltaTime;
            Vector3 to = Vector3.ProjectOnPlane(Stand - _self.transform.position, Vector3.up), ahead = _c.Way * Vector3.forward;
            _self.Motor.Move(Vector3.ClampMagnitude(to * 4f, 1.4f));
            _self.Motor.Face(to.magnitude > .5f ? to : ahead);
            bool there = to.magnitude < .04f && Vector3.Angle(_self.transform.forward, ahead) < 3f && _body.Sheathed;
            if (!there && _time < 5f) return;
            _self.Motor.Teleport(Stand + Vector3.up * .02f, _c.Way);
            (_part, _time) = (Part.Lifts, 0f);
            Steed horse = Steed.Here;
            if (horse != null && horse.Master != null && Vector3.Distance(horse.transform.position, _self.transform.position) < 12f)
            {
                // It waits back on the road, out of every picture; the first of them hides that it goes there.
                (Vector3 back, Quaternion looks) = RoadTrap.Before(16f);
                horse.Place(RoadTrap.Feet(back), looks.eulerAngles.y);
            }
            _c.Hud.Film = true;
            _c.Rig.Director = Film;
            _shot = "lifts";
        }

        // ------------------------------------------------ until the arrow
        private void Lifts(float dt)
        {
            float before = _time;
            _time += dt;
            float t = _time;
            bool Now(float when) => before < when && t >= when;
            _angle = Snare.Angle(t) + .35f * Snare.Strains(t) * Mathf.Sin(t * 17f) * Mathf.InverseLerp(Snare.Grips, Snare.Moves, t);
            _self.Motor.Move(Vector3.zero);
            _self.Motor.Face(_c.Way * Vector3.forward);
            Holds(Snare.Bends(t), t);
            if (Now(Snare.Moves)) Sound(_c.Creaks, _c.At(0f, -.7f, .4f), .8f, .8f);
            if (Now(Snare.Moves + .7f)) _c.Says(RoadWords.Old, RoadWords.Higher);
            if (Now(Snare.High + .35f)) _c.Says(RoadWords.Old, RoadWords.HoldIt);

            Comes(_c.Old, Snare.Comes(t, Snare.Old), OldLies, OldRises, OldStands, ref _walkedOld, OldLooks, t < 3.3f ? .5f + .5f * Mathf.Sin(t * 3f) : 0f);
            Comes(_c.Young, Snare.Comes(t, Snare.Young), YoungLies, YoungRises, YoungStands, ref _walkedYoung, YoungLooks, 0f);
            bool surrounded = t > Snare.Stand;
            _c.Old.Self.SwordDrawn = _c.Young.Self.SwordDrawn = surrounded;
            _body.LooksAt = t < Snare.Old + 1f ? (Vector3?)null : t < Snare.Stand - .5f ? _c.Old.Body.Sword.position : t < Snare.Draws + 1.1f ? _c.Young.transform.position + Vector3.up * 1.5f : (Vector3?)null;
            if (!_placed && t > Snare.Young + .4f)
            {
                _placed = true; // the picture shows the ground before the cart
                _c.Leader.Lays(default, 0f, Leader(Shoots), Quaternion.LookRotation(-_comes));
            }
            _shot = t < 2.3f ? "lifts" : t < Snare.Old - .15f ? "strains" : t < Snare.Stand - .6f ? "come out" : t < Snare.Draws + .55f ? "surrounded" : "listens";

            if (t < Snare.Draws - Archery.Takes - Archery.Nocks) return;
            // From the trees, behind his back.
            Bow bow = _c.Bow;
            bow.Instead = Loosed;
            (bow.Mark, bow.WayIsFree) = (_self, true);
            _c.Leader.Self.Motor.Move(Vector3.zero);
            _c.Leader.Self.Motor.Face(Quaternion.Euler(0f, Bow.Aside, 0f) * (_self.transform.position - _c.Leader.transform.position));
        }

        /// <summary>His hands under the edge, wherever it is.</summary>
        private void Holds(float bent, float t)
        {
            Vector3 Seen(float side) => Quaternion.Inverse(_self.transform.rotation) * (_c.Cart.TransformPoint(new Vector3(side * Grip, -.01f, -Edge)) - _self.transform.position) / _size + new Vector3(0f, -.035f, -.075f);
            _body.Bends = Posture.Lifting(bent, Snare.Up(t), Snare.Strains(t), Mathf.Sin(t * 31f) * Mathf.Sin(t * 13f), Seen(-1f), Seen(1f));
            _body.Seated = Mathf.Clamp01(bent * 2.5f);
        }

        private void Comes(Bandit one, float comes, Vector2 lies, Vector2 rises, Vector2 stands, ref float walked, float looks, float calls)
        {
            Vector3 from = _c.At(lies.x, lies.y), to = _c.At(rises.x, rises.y);
            if (comes >= 2f)
            {
                // On his feet, and round to where he wants to stand.
                if (one.Body.Seated > 0f) one.Lays(default, 0f, to, one.transform.rotation);
                Vector3 left = Vector3.ProjectOnPlane(_c.At(stands.x, stands.y) - one.transform.position, Vector3.up);
                one.Self.Motor.Move(Vector3.ClampMagnitude(left * 3f, 1.3f));
                one.Self.Motor.Face(_self.transform.position - one.transform.position);
                return;
            }
            float goes = Mathf.Clamp01(comes), eased = goes * goes * (3f - 2f * goes);
            walked = eased * Vector3.Distance(from, to);
            // Out from under it straight ahead, then to the side.
            Vector3 corner = _c.At(Mathf.Lerp(lies.x, rises.x, .25f), Mathf.Lerp(lies.y, rises.y, .75f));
            Vector3 place = Vector3.Lerp(Vector3.Lerp(from, corner, eased), Vector3.Lerp(corner, to, eased), eased);
            Vector3 way = Vector3.Slerp(Vector3.Slerp(_c.Looks(looks) * Vector3.forward, _c.Way * Vector3.back, goes * 2.5f), (to - corner).normalized, eased), him = Vector3.ProjectOnPlane(_self.transform.position - place, Vector3.up).normalized;
            way = Vector3.Slerp(way, him, Mathf.SmoothStep(0f, 1f, comes - 1f));
            Posture pose = comes <= 0f ? Posture.Pinned(calls, Mathf.Sin(Time.time * 4f)) : Posture.ComesOut(comes, walked);
            one.Body.Hidden = comes < 1.15f;
            one.Lays(pose, comes < 1.8f ? 1f : Mathf.Max(.01f, 1f - Mathf.InverseLerp(1.8f, 2f, comes)), place, Quaternion.LookRotation(way));
        }

        private void Sound(AudioClip clip, Vector3 at, float volume, float pitch = 1f)
        {
            if (clip == null) return;
            var voice = new GameObject("Sound").AddComponent<AudioSource>();
            voice.transform.position = at;
            (voice.clip, voice.volume, voice.pitch, voice.spatialBlend, voice.minDistance) = (clip, volume, pitch, .7f, 4f);
            voice.Play();
            UnityEngine.Object.Destroy(voice.gameObject, clip.length / pitch + 2f);
        }

        // ------------------------------------------------ the arrow
        private void Loosed(Vector3 from)
        {
            _c.Bow.Mark = null;
            if (_part != Part.Lifts) return;
            _c.Says("", "");
            _c.Arrow.Fly(from, _body);
            (_part, _dropped, _sinceDrop) = (Part.Flight, _angle, 0f);
        }

        private void Flies(float dt)
        {
            SplitArrow arrow = _c.Arrow;
            float t = arrow.Flown;
            GameTime.SlowMotion(Snare.Pace(t), .05f);
            _self.Motor.Move(Vector3.zero);
            _shot = t < .16f ? "loosed" : t < Snare.Flies - .13f ? "turns" : "split";
            if (t > Snare.LetsGo)
            {
                Drops(dt);
                _self.Motor.Face(_comes);
                _body.Seated = Mathf.Clamp01(1f - (t - Snare.LetsGo) / .13f);
                if (_body.Seated <= 0f) _body.Bends = null;
            }
            if (t > Snare.Hand && !_drawing)
            {
                _drawing = true;
                (_body.DrawsInto, _body.Haste, _body.LooksAt) = (SwordPoses.Parting, Snare.Haste, null);
                _self.SwordDrawn = _c.Player.KeepsSword = true;
            }
            if (t < Snare.Flies + .32f) return;
            (_part, _settled) = (Part.Settles, 0f);
        }

        private void Drops(float dt)
        {
            _sinceDrop += dt;
            _angle = Snare.Falls(_dropped, _sinceDrop);
            if (_landed || _sinceDrop < Snare.Lands(_dropped)) return;
            _landed = true;
            Sound(_c.Thuds, _c.At(0f, -Edge), 1f, .8f);
            Sound(_c.Knocks, _c.At(0f, -Edge), 1f, .55f);
            _c.Rig.Kick(.35f);
        }

        private void Splits()
        {
            Sound(_c.Rings, _c.Arrow.Meets, .9f);
            Sound(_c.Knocks, _c.Arrow.Meets, .8f, 1.7f);
            _c.Rig.Kick(.12f);
        }

        private void Grazes()
        {
            _c.Cut();
            Sound(_c.Grazes, _head.position, .7f, 1.3f);
        }

        // ------------------------------------------------ afterwards
        private void Settles(float dt)
        {
            Drops(dt);
            _settled += dt;
            _self.Motor.Move(Vector3.zero);
            _self.Motor.Face(_comes);
            _shot = _settled < 1.7f ? "bleeds" : "leader";
            if (_settled > .8f) _body.DrawsInto = null; // the arm sinks, the sword stays in the hand
            Combatant leader = _c.Leader.Self;
            Vector3 left = Vector3.ProjectOnPlane(Leader(TalksAt) - leader.transform.position, Vector3.up);
            leader.Motor.Move(_settled > .9f ? Vector3.ClampMagnitude(left * 2f, 1.7f) : Vector3.zero);
            leader.Motor.Face(-_comes);
            if (_settled > 1.7f && !_skipped)
            {
                _c.Bleeds();
                _skipped = true; // he has come some steps while the picture showed the face
                if (left.magnitude > 3.2f) leader.Motor.Teleport(Leader(TalksAt + 3.0f) + Vector3.up * .02f, Quaternion.LookRotation(-_comes));
            }
            if (_settled > 4.1f) Finish();
        }

        /// <summary>Everything as it is when it is over, whenever that comes.</summary>
        private void Finish()
        {
            if (_over) return;
            _over = true;
            _c.Bow.Mark = null;
            _c.Bow.Instead = null;
            _angle = 0f;
            _c.Cart.rotation = _c.Way;
            _c.Says("", "");
            foreach ((Bandit one, Vector2 stands) in new[] { (_c.Old, OldStands), (_c.Young, YoungStands) })
            {
                if (one.Body.Seated > 0f || Vector3.Distance(one.transform.position, _c.At(stands.x, stands.y)) > .6f) one.Lays(default, 0f, _c.At(stands.x, stands.y), Quaternion.LookRotation(Stand - _c.At(stands.x, stands.y)));
                one.Body.Hidden = false;
                one.Self.Motor.Move(Vector3.zero);
                one.Self.SwordDrawn = true;
            }
            if (Vector3.Distance(_c.Leader.transform.position, Leader(TalksAt)) > .8f) _c.Leader.Lays(default, 0f, Leader(TalksAt), Quaternion.LookRotation(-_comes));
            _c.Leader.Self.Motor.Move(Vector3.zero);
            if (_part < Part.Settles)
            {
                _c.Cut();
                _c.Bleeds();
                Vector3 back = -_comes, side = Vector3.Cross(Vector3.up, _comes);
                _c.Arrow.LieAt(Stand + back * 1.1f - side * .8f + Vector3.up * .01f, Stand + back * .7f + side * .9f + Vector3.up * .01f, Quaternion.LookRotation(back).eulerAngles.y);
                _self.Motor.Teleport(Stand + Vector3.up * .02f, Quaternion.LookRotation(_comes));
            }
            (_body.Bends, _body.Seated, _body.DrawsInto, _body.Haste, _body.LooksAt) = (null, 0f, null, 1f, null);
            _self.SwordDrawn = _c.Player.KeepsSword = true;
            _c.Hud.Film = false;
            _c.Hud.Skips = 0f;
            _c.Rig.Director = null;
            _c.Rig.LookAlong(Quaternion.LookRotation(_comes).eulerAngles.y);
            _c.Arrow.Splits -= Splits;
            _c.Arrow.Grazes -= Grazes;
            Over?.Invoke();
        }

        // ------------------------------------------------ the camera
        private void Film(Camera view)
        {
            Transform him = _self.transform;
            Vector3 left = Vector3.Cross(_comes, Vector3.up), eye, at;
            float angle, near = .06f;
            switch (_shot)
            {
                case "lifts": // low beside the man on the ground, up to who has come to help him
                    eye = _c.At(-2.15f, -3.35f + .12f * _time, .42f);
                    (at, angle) = (_c.At(-.25f, -1.65f, .72f), 48f);
                    break;
                case "strains":
                {
                    float t = Mathf.InverseLerp(2.3f, Snare.Old, _time);
                    eye = _c.At(1.62f, -Mathf.Lerp(.62f, .85f, t), 1.32f);
                    (at, angle) = (_head.position + Vector3.down * .16f, 40f);
                    break;
                }
                case "come out": // between his heels, along the ground
                {
                    float t = Mathf.InverseLerp(Snare.Old, Snare.Stand - .6f, _time);
                    eye = _c.At(Mathf.Lerp(-.55f, .15f, t), Mathf.Lerp(-4.75f, -5.5f, t), Mathf.Lerp(.30f, .75f, t));
                    (at, angle) = (_c.At(-.1f, -1.9f, Mathf.Lerp(.42f, .85f, t)), 50f);
                    break;
                }
                case "surrounded": // from over the cart: he holds it, and one stands on each side behind him
                {
                    float t = Mathf.InverseLerp(Snare.Stand - .6f, Snare.Draws + .55f, _time);
                    eye = _c.At(Mathf.Lerp(.75f, .35f, t), 1.75f, 2.05f);
                    (at, angle) = (_c.At(-.15f, -2.3f, 1.02f), 46f);
                    break;
                }
                case "listens":
                    eye = _head.position + _c.Way * new Vector3(-.62f, .02f, .78f);
                    (at, angle) = (_head.position + Vector3.up * .05f, 30f);
                    break;
                case "loosed": // over the shoulder of the archer
                    eye = _c.Leader.transform.position + _comes * 1.75f - left * .80f + Vector3.up * 1.70f;
                    (at, angle) = (Stand + left * .9f + Vector3.up * 1.10f, 34f);
                    break;
                case "turns":
                    eye = Stand + _comes * 2.15f + left * 1.15f + Vector3.up * 1.12f;
                    (at, angle) = (Stand + Vector3.up * 1.18f, 52f);
                    break;
                case "split": // beside his left cheek, across the edge
                {
                    float t = Mathf.InverseLerp(Snare.Flies - .13f, Snare.Flies + .1f, _c.Arrow.Flown);
                    Vector3 face = _head.position + Vector3.up * .03f, middle = Vector3.Lerp(_c.Arrow.Meets, face, .5f);
                    eye = middle + left * Mathf.Lerp(.86f, .74f, t) + _comes * Mathf.Lerp(.62f, .44f, t) + Vector3.up * .10f;
                    (at, angle, near) = (middle, 40f, .03f);
                    break;
                }
                case "bleeds":
                    eye = _head.position + _comes * Mathf.Lerp(.98f, .84f, _settled / 1.7f) + left * .52f + Vector3.up * .01f;
                    (at, angle, near) = (_head.position + Vector3.up * .035f, 30f, .03f);
                    break;
                default: // over his shoulder to the trees
                    eye = him.position - _comes * 1.55f + left * .62f + Vector3.up * 1.66f;
                    (at, angle) = (_c.Leader.transform.position + Vector3.up * 1.32f, 34f);
                    break;
            }
            if (Physics.Raycast(eye + Vector3.up * .8f, Vector3.down, out RaycastHit ground, 2f, Layers.Scenery, QueryTriggerInteraction.Ignore)) eye.y = Mathf.Max(eye.y, ground.point.y + .12f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            view.fieldOfView = angle;
            if (_near <= 0f) _near = view.nearClipPlane;
            view.nearClipPlane = near;
            _view = view;
        }

        private float _near;
        private Camera _view;

        /// <summary>The camera as it was before.</summary>
        public void GivesBack() { if (_view != null) _view.nearClipPlane = _near; }
    }
}
