using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What the trap on the road shows as a film, with the player's hands off: <see cref="CartSnare"/> or <see cref="RoadBlock"/>.</summary>
    public interface IRoadFilm
    {
        /// <summary>What is filmed now; empty before it begins.</summary>
        string Shot { get; }
        bool IsOver { get; }
        /// <summary>The camera as it was before.</summary>
        void GivesBack();
    }

    /// <summary>
    /// The other film of the trap: Ren has gone past the cart without helping. Ahead of him the leader steps out from behind a tree into the middle of the road; Ren stops and gets off his horse,
    /// and the two from under the cart run up behind him and close the way back. Left out by holding the key, everything is as it would be afterwards.
    /// </summary>
    public sealed class RoadBlock : IRoadFilm
    {
        private const float Ahead = 2.7f, Stops = 1.7f, Closes = 2.9f, Brakes = 3.2f, ComesFrom = 13f, Runs = 5.2f;

        private readonly CartSnare.Cast _c;
        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly Ride _ride;
        private readonly int _down;
        private readonly bool _hides;
        private Hideout _tree;
        private float _time, _held;
        private bool _passed, _isOut, _letGo;
        private int _part;

        public event Action Over;
        public string Shot { get; private set; } = "";
        public bool IsOver { get; private set; }
        /// <summary>For the tools: where he hid, and whether there was a tree.</summary>
        public Hideout Tree => _tree;
        public bool Hides => _hides;

        /// <param name="ride">The horse he sits on, or null.</param>
        /// <param name="down">1 when he goes on along the road, -1 when he comes back on it.</param>
        public RoadBlock(CartSnare.Cast cast, Ride ride, int down)
        {
            (_c, _ride, _down) = (cast, ride, down);
            _self = cast.Player.GetComponent<Combatant>();
            _body = cast.Player.GetComponent<SwordAnimator>();
            if (_ride != null) _ride.Halts = true;
            _self.SwordDrawn = false;
            _self.Fighter.LowerGuard();

            Vector3 stop = Road(Along + _down * Braking), goal = Goal;
            _hides = Hideout.Find(stop, goal - stop, 80f, 5f, 9f, 24f, goal, Vector3.zero, out _tree);
            if (!_hides)
            {
                Vector3 far = Road(Along + _down * (Braking + CartSnare.TalksAt + 6f));
                _tree = new Hideout { Trunk = far, Behind = far, Corner = far, Out = far, Side = Vector3.Cross(Vector3.up, (far - stop).normalized) };
            }
            _c.Appears(_tree.Behind, Quaternion.LookRotation(_tree.Side));
            _c.Hud.Film = true;
            _c.Rig.Director = Film;
            Shot = "steps out";
        }

        // ------------------------------------------------ along the road
        private float Along { get { Vector3 at = _self.transform.position; CedarRoad.Distance(at.x, at.z, out float along); return along; } }
        /// <summary>So far he still rolls on.</summary>
        private float Braking => _ride != null && _ride.Mounted ? _ride.Speed * _ride.Speed / (2f * Brakes) : 0f;
        private static Vector3 Road(float along) { (float x, float z) = CedarRoad.At(along); return RoadTrap.Feet(new Vector3(x, 0f, z)); }
        /// <summary>Where the leader stands when he talks.</summary>
        private Vector3 Goal => Road(Along + _down * (Braking + CartSnare.TalksAt));
        private Vector3 To => Flat(_c.Leader.transform.position - _self.transform.position).normalized;
        private Vector3 Stands(int side) { Vector3 to = To; return _self.transform.position - to * (side < 0 ? 2.5f : 2.1f) + Vector3.Cross(Vector3.up, to) * (side * 1.45f); }
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>One frame of it.</summary>
        public void Goes(float dt)
        {
            if (IsOver) return;
            _time += dt;
            if (!_c.Player.HoldsTalk) (_held, _letGo) = (0f, true);
            else if (_letGo) _held += GameTime.Step;
            _c.Hud.Skips = _held / CartSnare.SkipsAfter;
            if (_held >= CartSnare.SkipsAfter) { Finish(); return; }

            bool rides = _ride != null && !_ride.IsOver;
            if (!rides)
            {
                _c.Player.StandsStill = true;
                _self.Motor.Move(Vector3.zero);
                _self.Motor.Face(To);
                _body.LooksAt = _part == 2 && _time is > .9f and < 2.2f ? _c.Old.transform.position + Vector3.up * 1.5f : _c.Leader.transform.position + Vector3.up * 1.5f;
            }
            Leads();
            if (_part == 0 && _time > Ahead)
            {
                (_part, _time, Shot) = (1, 0f, "stops");
                // While the picture changes he has come some steps.
                Vector3 goal = Goal, left = Flat(goal - _c.Leader.transform.position);
                if (left.magnitude > 2.6f) _c.Leader.Self.Motor.Teleport(RoadTrap.Feet(goal - left.normalized * 2.4f) + Vector3.up * .02f, Quaternion.LookRotation(left));
                (_passed, _isOut) = (true, true);
                _c.Says(RoadWords.Leader, RoadWords.FarEnough);
            }
            else if (_part == 1 && _time > Stops && !rides)
            {
                (_part, _time, Shot) = (2, 0f, "closes");
                HorseAside();
                Vector3 to = To, side = Vector3.Cross(Vector3.up, to);
                Comes(_c.Old, _self.transform.position - to * ComesFrom - side * 1.1f, to);
                Comes(_c.Young, _self.transform.position - to * (ComesFrom + 1.8f) + side * 1.2f, to);
            }
            else if (_part == 2)
            {
                RunsTo(_c.Old, Stands(-1));
                RunsTo(_c.Young, Stands(1));
                if (_time > Closes) Finish();
            }
        }

        private void Leads()
        {
            CharacterMotor leader = _c.Leader.Self.Motor;
            if (!_isOut)
            {
                if (_part == 0 && _time < .55f) { leader.Move(Vector3.zero); leader.Face(_tree.Side); return; }
                leader.Face(_passed ? Flat(Goal - leader.transform.position) : _tree.Side);
                _isOut = _tree.StepOut(leader, 1.7f, ref _passed);
                return;
            }
            Vector3 left = Flat(Goal - leader.transform.position);
            leader.Move(left.magnitude < .1f ? Vector3.zero : Vector3.ClampMagnitude(left * 2.5f, 1.9f));
            leader.Face(left.magnitude > .8f ? left : -To);
        }

        private static void Comes(Bandit one, Vector3 at, Vector3 way)
        {
            one.Body.Hidden = false;
            one.Lays(default, 0f, RoadTrap.Feet(at), Quaternion.LookRotation(way));
            one.Self.SwordDrawn = true;
        }

        private void RunsTo(Bandit one, Vector3 goal)
        {
            Vector3 left = Flat(goal - one.transform.position);
            one.Self.Motor.Move(left.magnitude < .12f ? Vector3.zero : Vector3.ClampMagnitude(left * 3f, Runs));
            one.Self.Motor.Face(left.magnitude > 1.2f ? left : _self.transform.position - one.transform.position);
        }

        /// <summary>It has gone some steps away while nobody looked: out of the fight and of the pictures.</summary>
        private void HorseAside()
        {
            Steed horse = Steed.Here;
            if (horse == null || horse.Master == null || Flat(horse.transform.position - _self.transform.position).magnitude > 11f) return;
            Vector3 to = To, side = Vector3.Cross(Vector3.up, to);
            foreach (Vector3 off in new[] { side * 7f - to * 5f, side * -7f - to * 5f, side * 5f - to * 9f, side * -5f - to * 9f, to * -17f })
            {
                Vector3 at = RoadTrap.Feet(_self.transform.position + off);
                if (Mathf.Abs(at.y - _self.transform.position.y) > 1.6f || Physics.CheckCapsule(at + Vector3.up * 1.4f - to * .9f, at + Vector3.up * 1.4f + to * .9f, .8f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                horse.Place(at, Quaternion.LookRotation(to).eulerAngles.y);
                return;
            }
        }

        private void Finish()
        {
            if (IsOver) return;
            IsOver = true;
            if (_ride != null) _ride.Throw();
            Vector3 goal = Road(Along + _down * CartSnare.TalksAt);
            Vector3 to = Flat(goal - _self.transform.position).normalized;
            if (Flat(goal - _c.Leader.transform.position).magnitude > .8f) _c.Leader.Lays(default, 0f, goal, Quaternion.LookRotation(-to));
            _c.Leader.Self.Motor.Move(Vector3.zero);
            if (_part < 2) HorseAside();
            foreach ((Bandit one, int side) in new[] { (_c.Old, -1), (_c.Young, 1) })
            {
                Vector3 at = Stands(side);
                if (one.Body.Seated > 0f || Flat(at - one.transform.position).magnitude > .8f) Comes(one, at, to);
                one.Self.SwordDrawn = true;
                one.Self.Motor.Move(Vector3.zero);
                one.Self.Motor.Face(to);
            }
            _self.Motor.Teleport(_self.transform.position, Quaternion.LookRotation(to));
            _body.LooksAt = null;
            _c.Player.StandsStill = false;
            _c.Says("", "");
            _c.Hud.Film = false;
            _c.Hud.Skips = 0f;
            _c.Rig.Director = null;
            _c.Rig.LookAlong(Quaternion.LookRotation(to).eulerAngles.y);
            Over?.Invoke();
        }

        public void GivesBack()
        {
            _c.Player.StandsStill = false;
            _body.LooksAt = null;
            _c.Hud.Film = false;
            _c.Hud.Skips = 0f;
            _c.Rig.Director = null;
        }

        // ------------------------------------------------ the camera
        private Vector3 _eye;
        private string _filmed = "";

        private void Film(Camera view)
        {
            Vector3 him = _self.transform.position, leader = _c.Leader.transform.position, to = To, side = Vector3.Cross(Vector3.up, to), at;
            float angle;
            bool cut = _filmed != Shot;
            _filmed = Shot;
            switch (Shot)
            {
                case "steps out": // behind him and his tree: he waits, Ren comes along the road beyond
                {
                    if (cut) _eye = Behind(him);
                    at = Vector3.Lerp(_tree.Out + _tree.Side * .35f, Road(Along + _down * Braking), .12f) + Vector3.up * 1.35f;
                    angle = Mathf.Lerp(50f, 45f, _time / Ahead);
                    break;
                }
                case "stops": // over the shoulder of the leader
                    _eye = leader + to * 1.55f - side * .72f + Vector3.up * 1.72f;
                    at = him + Vector3.up * (_ride != null && !_ride.IsOver ? 1.45f : 1.2f);
                    angle = 36f;
                    break;
                default: // before Ren, past his shoulder to the road behind him
                    _eye = him + to * Mathf.Lerp(1.75f, 1.55f, _time / Closes) + side * 1.25f + Vector3.up * 1.55f;
                    at = him - to * 3.6f + side * .35f + Vector3.up * 1.15f;
                    angle = 48f;
                    break;
            }
            if (Physics.Raycast(_eye + Vector3.up * .8f, Vector3.down, out RaycastHit ground, 2f, Layers.Scenery, QueryTriggerInteraction.Ignore)) _eye.y = Mathf.Max(_eye.y, ground.point.y + .3f);
            view.transform.SetPositionAndRotation(_eye, Quaternion.LookRotation(at - _eye));
            view.fieldOfView = angle;
        }

        /// <summary>A place behind the tree from which nothing hides him or the road.</summary>
        private Vector3 Behind(Vector3 him)
        {
            Vector3 away = Flat(_tree.Trunk - him).normalized, chest = _tree.Behind + Vector3.up * 1.4f, open = _tree.Out + Vector3.up * 1.4f;
            foreach (float back in new[] { 3.0f, 2.4f, 3.8f })
                foreach (float aside in new[] { .9f, .3f, 1.6f, -.5f })
                {
                    Vector3 eye = RoadTrap.Feet(_tree.Behind + away * back + _tree.Side * aside) + Vector3.up * 1.6f;
                    if (!Physics.CheckSphere(eye, .3f, Layers.Scenery, QueryTriggerInteraction.Ignore) && !Physics.Linecast(eye, chest, Layers.Scenery, QueryTriggerInteraction.Ignore) && !Physics.Linecast(eye, open, Layers.Scenery, QueryTriggerInteraction.Ignore)) return eye;
                }
            return chest + away * 1.8f + _tree.Side * .6f + Vector3.up * .3f;
        }
    }
}
