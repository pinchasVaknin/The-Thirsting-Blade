using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ren goes to the side of the horse, gets on, rides and gets off again. While he is on it he does not stand on the ground: his place and his pose are taken from the saddle,
    /// after the horse has moved (<see cref="Sit"/>).
    /// </summary>
    public sealed class Ride : PlayerController.ILabour
    {
        /// <summary>The middle of the seat, on the standing horse: right, up, ahead.</summary>
        private static readonly Vector3 Seat = new Vector3(0f, 1.437f, -.065f);
        private const float OverSeat = .112f, Behind = -.02f, Patience = 7f, Stops = .12f;

        private enum Step { ToIt, Up, Rides, Stops, Down, Over }

        private readonly PlayerController _player;
        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly Steed _steed;
        private readonly HorseBody _horse;
        private readonly CameraRig _view;
        private readonly ReinCords _cords;
        private readonly Reins _reins = new Reins();
        private readonly float _size;
        private Step _step;
        private int _side;
        private float _time, _on, _trots, _gallops, _pulls, _gives, _headFar = float.NaN, _lifts, _slides, _seatWas = float.NaN, _slope, _tilt, _rocks, _rolls, _heave, _heaved, _rises, _leans, _looks;
        private Vector3 _stand;
        private float _standYaw;

        public Ride(PlayerController player, Steed steed, CameraRig view)
        {
            (_player, _steed, _view, _horse, _self, _body) = (player, steed, view, steed.Body, player.GetComponent<Combatant>(), player.GetComponent<SwordAnimator>());
            _cords = steed.GetComponentInChildren<ReinCords>();
            _size = _body.GetComponentInChildren<Animator>().transform.lossyScale.y;
            _side = _steed.transform.InverseTransformPoint(_self.transform.position).x < 0f ? -1 : 1;
            if (!Room(_side)) _side = -_side;
        }

        /// <summary>He has left the ground, or not yet come back to it.</summary>
        public bool Mounted => _step >= Step.Up && _step < Step.Over;
        public bool InSaddle => _step == Step.Rides;
        public bool IsOver => _step == Step.Over;
        /// <summary>0 beside the horse, 1 in the saddle.</summary>
        public float On => _on;
        /// <summary>The story stops him: he brings the horse to a stand and gets off, whatever is asked of him.</summary>
        public bool Halts { get; set; }
        public float Speed => _steed.Motor.Speed;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void StandAt(int side, out Vector3 at, out float yaw)
        {
            at = _steed.transform.TransformPoint(new Vector3(side * RidingPosture.Beside, 0f, Seat.z + Behind));
            HorseGround.At(at, out at, out _);
            yaw = _steed.transform.eulerAngles.y - side * RidingPosture.Inwards;
        }

        /// <summary>A man can stand on that side.</summary>
        private bool Room(int side)
        {
            StandAt(side, out Vector3 at, out _);
            return Mathf.Abs(at.y - _steed.transform.position.y) < .5f && !Physics.CheckCapsule(at + Vector3.up * .55f, at + Vector3.up * 1.5f, .24f, Layers.Scenery, QueryTriggerInteraction.Ignore);
        }

        public static bool HasRoom(PlayerController player, Steed steed, CameraRig view) { var ride = new Ride(player, steed, view); return ride.Room(ride._side); }

        private void Next(Step step) => (_step, _time) = (step, 0f);

        public bool Goes(float dt)
        {
            _time += dt;
            PlayerIntent intent = _player.Intent;
            _view.Turn(intent.Look);
            if (Halts && _step == Step.ToIt) { Throw(); return false; }
            if (Halts && _step == Step.Rides) Next(Step.Stops);
            switch (_step)
            {
                case Step.ToIt: return ToIt();
                case Step.Up:
                    _on = Mathf.Min(1f, _on + dt / Mounting.Up);
                    _steed.Ride(0f, 0f);
                    if (_on >= 1f) Next(Step.Rides);
                    return true;
                case Step.Rides:
                    HorsePaces paces = _steed.Motor.Definition.paces;
                    _reins.Tick(intent.Move.y, intent.Move.x, intent.Run, _steed.Motor.Speed, paces, dt);
                    _steed.Ride(_reins.Speed, _reins.Turn);
                    _steed.Motor.Firm = _reins.PullsUp;
                    if (intent.Talk) Next(Step.Stops);
                    return true;
                case Step.Stops:
                    // He asks it to stand, and gets off once it does.
                    _steed.Ride(0f, 0f);
                    _steed.Motor.Firm = true;
                    if (!Halts && intent.Move.y > .2f && _time > .3f) { Next(Step.Rides); return true; }
                    if (_steed.Motor.Speed > Stops) return true;
                    if (!Room(_side)) _side = -_side;
                    if (Halts && !Room(_side)) { Throw(); return false; }
                    if (!Room(_side)) { Next(Step.Rides); return true; } // between two walls there is no getting off
                    _steed.Motor.Firm = false;
                    StandAt(_side, out _stand, out _standYaw);
                    Next(Step.Down);
                    return true;
                case Step.Down:
                    _steed.Ride(0f, 0f);
                    _on = Mathf.Max(0f, _on - dt / Mounting.Down);
                    if (_on <= 0f) Land();
                    return _step != Step.Over;
                default: return false;
            }
        }

        private bool ToIt()
        {
            StandAt(_side, out _stand, out _standYaw);
            Vector3 at = _self.transform.position, to = Flat(_stand - at), local = _steed.transform.InverseTransformPoint(at);
            bool blocked = local.x * _side < .45f; // before its head or behind it: first out to the side
            if (blocked) to = Flat(_steed.transform.TransformPoint(new Vector3(_side * 1.1f, 0f, Mathf.Clamp(local.z, -1.5f, 1.7f))) - at);
            bool there = !blocked && to.magnitude < .05f;
            Vector3 way = Quaternion.Euler(0f, _standYaw, 0f) * Vector3.forward;
            _self.Motor.Move(there ? Vector3.zero : Vector3.ClampMagnitude(to * 4f, 1.6f));
            _self.Motor.Face(to.magnitude > .5f ? to : way);
            _steed.Mount(_self.transform); // it waits for him
            if (_time > Patience || _player.WantsAway && _time > .3f) { _steed.Dismount(); _step = Step.Over; return false; }
            if (!there || Vector3.Angle(_self.transform.forward, way) > 4f || !_body.Sheathed || _steed.Motor.Speed > 0f) return true;
            // From now on the saddle carries him.
            _self.Motor.Teleport(at, _self.transform.rotation);
            _self.Motor.SetSolid(false);
            (_stand, _standYaw) = (at, _self.transform.eulerAngles.y);
            (_view.Mount, _cords.Rider) = (_steed.transform, _body);
            Next(Step.Up);
            return true;
        }

        private void Land()
        {
            Leave(_stand, Quaternion.Euler(0f, _standYaw, 0f));
        }

        private void Leave(Vector3 at, Quaternion way)
        {
            _self.Motor.SetSolid(true);
            _self.Motor.Teleport(at, way);
            (_body.Bends, _body.Seated, _body.Astride, _body.LapLaid, _body.SkirtHangs, _horse.Gathered) = (null, 0f, false, 0f, 0f, 0f);
            (_view.Mount, _cords.Rider, _cords.Held, _steed.Motor.Firm) = (null, null, 0f, false);
            _steed.Dismount();
            _step = Step.Over;
        }

        /// <summary>He is off the horse at once: struck dead, or put somewhere else.</summary>
        public void Throw()
        {
            if (!Mounted) { if (_step == Step.ToIt) { _steed.Dismount(); _step = Step.Over; } return; }
            StandAt(Room(_side) ? _side : -_side, out Vector3 at, out float yaw);
            Leave(at, Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>What the back of the horse does to him: how it rocks, rolls and heaves about its middle, and how it leans in a turn.</summary>
        private void Follow(Quaternion level, Vector3 seat, float dt)
        {
            Vector3 way = (Quaternion.Inverse(level) * _horse.SaddleWay).eulerAngles;
            float pitch = Mathf.DeltaAngle(0f, way.x), roll = Mathf.DeltaAngle(0f, way.z), high = seat.y - _steed.transform.position.y, speed = _steed.Motor.Speed;
            if (float.IsNaN(_seatWas)) (_seatWas, _slope, _tilt) = (high, pitch, roll);
            float slowly = 1f - Mathf.Exp(-dt * 2.2f), quickly = 1f - Mathf.Exp(-dt * 24f);
            (_seatWas, _slope, _tilt) = (Mathf.Lerp(_seatWas, high, slowly), Mathf.Lerp(_slope, pitch, slowly), Mathf.Lerp(_tilt, roll, slowly));
            float heave = high - _seatWas, rises = (heave - _heaved) / dt;
            _heaved = heave;
            (_rocks, _rolls) = (Mathf.Lerp(_rocks, pitch - _slope, quickly), Mathf.Lerp(_rolls, roll - _tilt, quickly));
            _heave = Mathf.Lerp(_heave, Mathf.Clamp(heave, -.09f, .09f), quickly);
            _rises = Mathf.Lerp(_rises, Mathf.Clamp(rises, -.9f, .9f), 1f - Mathf.Exp(-dt * 16f));
            float turns = _steed.Motor.Turn * Mathf.Rad2Deg;
            _leans = Mathf.Lerp(_leans, Mathf.Clamp(-Mathf.Atan(speed * _steed.Motor.Turn / 9.81f) * Mathf.Rad2Deg * .6f, -11f, 11f), 1f - Mathf.Exp(-dt * 3f));
            _looks = Mathf.Lerp(_looks, Mathf.Clamp(turns * .22f, -13f, 13f), 1f - Mathf.Exp(-dt * 3f));
            _lifts = Mathf.Clamp(-_heave * .45f * (_trots + _gallops), -.012f, .05f) + .012f * (_trots + _gallops);
            _slides = Mathf.Clamp(_rises * (.055f * _gallops + .03f * _trots), -.035f, .035f);
        }

        /// <summary>The hips go with the saddle; the back closes when it comes up under him and opens when it falls away, and the shoulders stay behind the hips a little.</summary>
        private void RideAlong(ref Posture p)
        {
            float walks = _horse.Gait.Moving * (1f - Mathf.Clamp01(_trots + _gallops)), stride = Mathf.Sin(_horse.Gait.Phase * 2f * Mathf.PI), beat = 7f * _gallops + 6f * _trots;
            p.HipsPitch += _rocks * 1.15f - Mathf.Clamp(_rises / .5f, -1f, 1f) * beat;
            p.ChestPitch += -_rocks * .6f + Mathf.Clamp(_heave / .035f, -1f, 1f) * beat * .8f;
            p.HeadPitch -= Mathf.Clamp(_heave / .035f, -1f, 1f) * beat * .35f;
            (p.HipsRoll, p.ChestRoll) = (_rolls * 1.3f + 3.0f * stride * walks, -_rolls * .7f - 2.2f * stride * walks);
            (p.HipsYaw, p.ChestYaw) = (4f * stride * walks, _looks - 3f * stride * walks);
            // The hands stay with the mouth, not with the chest; the elbows open and close.
            Vector3 hands = new Vector3(0f, _heave * -.25f, 0f);
            (p.LeftHand.At, p.RightHand.At) = (p.LeftHand.At + hands, p.RightHand.At + hands);
        }

        /// <summary>After the horse has moved: where he is on it, and how he sits.</summary>
        public void Sit(float dt)
        {
            if (!Mounted || dt <= 0f) return; // in the frame in which map or pause is shut no time passes yet: a speed out of it is no number, and he would be nowhere for good
            HorseGait gait = _horse.Gait;
            float soft = 1f - Mathf.Exp(-dt * 5f), pulled = _reins.PullsUp || _step == Step.Stops && _steed.Motor.Speed > .4f ? 1f : 0f;
            _trots = Mathf.Lerp(_trots, gait.Trotting, soft);
            _gallops = Mathf.Lerp(_gallops, gait.Galloping, soft);
            _pulls = Mathf.Lerp(_pulls, pulled, soft);

            Vector3 up = Vector3.up, seat = _horse.OnSaddle(Seat);
            Quaternion level = Quaternion.Euler(0f, _steed.transform.eulerAngles.y, 0f);
            Follow(level, seat, dt);
            Quaternion way = level * Quaternion.Euler(_slope * .3f, 0f, _tilt * .5f + _leans);
            // The saddle rises and falls more than he does: knees and hips take a part of it.
            Vector3 hips = seat + up * (OverSeat * _size + _lifts) + level * new Vector3(0f, 0f, -.04f * _gallops - .02f + _slides), root = hips - way * up * (RidingPosture.High * _size);

            Vector3 Ankle(int side) => Quaternion.Inverse(way) * (_horse.StirrupSole(side, new Vector3(0f, RidingPosture.Ankle * _size, -.055f)) - root) / _size;
            float headFar = Vector3.Dot(_horse.Head.position - seat, level * Vector3.forward);
            _headFar = float.IsNaN(_headFar) ? headFar : Mathf.Lerp(_headFar, headFar, 1f - Mathf.Exp(-dt * 1.5f));
            _gives = Mathf.Lerp(_gives, Mathf.Clamp(headFar - _headFar, -.10f, .10f), 1f - Mathf.Exp(-dt * 20f));
            Posture astride = RidingPosture.Astride(Ankle(-1), Ankle(1), _trots, _gallops, _gives, _pulls);
            RideAlong(ref astride);

            float t = _on;
            if (t >= 1f) _self.transform.SetPositionAndRotation(root, way);
            else
            {
                astride = RidingPosture.OnTheWay(t, _side, astride, _stand, _standYaw, root, way, _size, out Vector3 now, out Quaternion turned);
                _self.transform.SetPositionAndRotation(now, turned);
            }
            _body.Bends = astride;
            _body.Seated = Mathf.Clamp01(t / Mounting.Bends);
            _body.Astride = true;
            // On the way down it stays laid until he nearly stands: let loose sooner, it is caught between the legs.
            _body.SkirtHangs = _step == Step.Down ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, .30f, t)) : 0f;
            _horse.Gathered = RidingPosture.Gathered(t);
            _body.LapLaid = _step == Step.Down ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .08f, t)) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.70f, .92f, t));
            _cords.Held = Mathf.InverseLerp(Mounting.Sits - .06f, Mounting.HasReins, t);
            _view.Gallops = _gallops;
        }
    }
}
