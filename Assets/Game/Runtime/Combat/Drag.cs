using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Ren takes a beaten man under the arms and drags him backwards to where he shall sit: round to his head, down, up with him, to a place before the seat,
    /// about, straight back to it, and a last heave to the side against the wheel. A long way is not shown whole: it grows dark, and they are nearly there.
    /// </summary>
    public sealed class Drag : PlayerController.ILabour, PlayerController.IRegrets
    {
        private const float Takes = 1.15f, Downs = .8f, Heaves = 1.35f, Rises = .7f, Speed = .95f, Before = 1.55f, AtSeat = .22f, Turns = 75f, Patience = 25f, Long = 9f, Shown = 3.2f, Stuck = 13f, Again = 3.8f;

        private enum Step { ToHim, Takes, Pulls, Turns, Backs, Heaves, Rises, LetsGo }

        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly Bandit _man;
        private readonly Transform[] _arms;
        private readonly Walker _walker = new Walker();
        private readonly Action _there;
        private readonly Hud _hud;
        private readonly float _side, _size;
        private Step _step;
        private float _time, _walked;
        private bool _round, _dark, _spared;
        private Vector3 _hips, _was, _from;

        /// <param name="side">1 or -1: to which side of the man, seen from the man, Ren steps away at the seat.</param>
        /// <param name="there">He sits there.</param>
        public Drag(Combatant self, SwordAnimator body, Bandit man, Hud hud, float side, Action there)
        {
            (_self, _body, _man, _hud, _side, _there) = (self, body, man, hud, side, there);
            var bones = man.GetComponentInChildren<Animator>();
            _arms = new[] { bones.GetBoneTransform(HumanBodyBones.LeftUpperArm), bones.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            _size = body.GetComponentInChildren<Animator>().transform.lossyScale.y;
            (_hips, _was) = (man.transform.position, self.transform.position);
        }

        private Vector3 Out => _man.SeatWay * Vector3.forward;
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>He has changed his mind: he lays him down again where they are.</summary>
        public void Regret()
        {
            if (!MayRegret) return;
            _left = _step == Step.ToHim;
            _bent = _step == Step.Takes ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 1f, _time / Takes)) : 1f;
            Next(Step.LetsGo);
        }
        private bool MayRegret => !_dark && (_step == Step.ToHim || _step == Step.Takes || _step == Step.Pulls || _step == Step.Turns);
        private bool _left;
        private float _bent;
        public const string Hint = "Right button  Let go of him";

        private void Next(Step step) => (_step, _time) = (step, 0f);

        public bool Goes(float dt)
        {
            _time += dt;
            Vector3 at = _self.transform.position, moved = Flat(at - _was);
            _was = at;
            _hud.Hold(this, MayRegret ? Hint : "");
            switch (_step)
            {
                case Step.LetsGo:
                {
                    _self.Motor.Move(Vector3.zero);
                    if (_left) return false;
                    float down = Mathf.SmoothStep(0f, 1f, _time / Downs), up = 1f - Mathf.SmoothStep(0f, 1f, (_time - Downs) / Rises);
                    if (_time < Downs) _man.Haul(_hips, Flat(_hips - at).normalized, _bent * (1f - down)); else _man.LaidDown();
                    Pose(up, 1f - down);
                    return _time < Downs + Rises;
                }
                case Step.ToHim: ToHim(at); return true;
                case Step.Takes:
                {
                    float t = Mathf.Clamp01(_time / Takes), up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 1f, t));
                    _self.Motor.Move(Vector3.zero);
                    _man.Haul(_hips, Flat(_hips - at).normalized, up);
                    Pose(Mathf.SmoothStep(0f, 1f, t * 1.7f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .5f, t)));
                    if (t >= 1f) Next(Step.Pulls);
                    return true;
                }
                case Step.Pulls:
                {
                    _walked += moved.magnitude;
                    bool there = _walker.Go(_self, _man.SeatAt + Out * Before, Speed * Hauling.Heave(_walked), .15f) || _time > Patience;
                    Pull(at);
                    // Too far, or no way through with him: he may have fallen behind the cart.
                    if (!_dark && (_time > Shown && Flat(_man.SeatAt - at).magnitude > Long || _time > Stuck && !_spared)) { _dark = true; _hud.FadeOut(); }
                    if (_dark && _hud.IsDark) Arrive();
                    if (there) Next(Step.Turns);
                    return true;
                }
                case Step.Turns:
                {
                    // Round the man, until the way to the seat is straight behind him.
                    _walked += moved.magnitude;
                    Vector3 way = Flat(_hips - at).normalized;
                    float left = Vector3.SignedAngle(way, Out, Vector3.up);
                    Vector3 stand = _hips - Quaternion.AngleAxis(Mathf.Clamp(left, -14f, 14f), Vector3.up) * way * Hauling.Reach;
                    _self.Motor.Move(Vector3.ClampMagnitude(Flat(stand - at) * 9f, Turns * Mathf.Deg2Rad * Hauling.Reach));
                    Pull(at);
                    if (Mathf.Abs(left) < 5f || _time > 4f) { _self.Motor.Move(Vector3.zero); Next(Step.Backs); }
                    return true;
                }
                case Step.Backs:
                {
                    _walked += moved.magnitude;
                    Vector3 to = Flat(_man.SeatAt + Out * AtSeat - at);
                    _self.Motor.Move(Vector3.ClampMagnitude(to * 5f, Speed * Hauling.Heave(_walked)));
                    Pull(at);
                    if (to.magnitude > .07f && _time < 4f) return true;
                    _from = _hips;
                    Next(Step.Heaves);
                    return true;
                }
                case Step.Heaves:
                {
                    float t = Mathf.Clamp01(_time / Heaves);
                    Vector3 stand = _man.SeatAt + Out * .42f + _man.SeatWay * Vector3.right * (_side * .74f);
                    _walked += moved.magnitude;
                    _self.Motor.Move(Vector3.ClampMagnitude(Flat(stand - at) * 4f, 1.1f));
                    _hips = Vector3.Lerp(_from, _man.SeatAt, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .85f, t)));
                    _self.Motor.Face(Flat(_man.SeatAt + Out * .15f - at));
                    _man.SetAgainst(_hips, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1f, t)));
                    Pose(1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .6f, t)));
                    if (t >= 1f) Next(Step.Rises);
                    return true;
                }
                default:
                    _self.Motor.Move(Vector3.zero);
                    Pose(1f - Mathf.SmoothStep(0f, 1f, _time / Rises), 0f);
                    if (_time < Rises) return true;
                    _there();
                    return false;
            }
        }

        /// <summary>While nobody sees it: a few steps before the cart.</summary>
        private void Arrive()
        {
            Vector3 near = _man.SeatAt + Out * Again;
            if (SwordBlood.Ground(near + Vector3.up * 2f, out RaycastHit hit)) near = hit.point;
            _self.Motor.Teleport(near + Vector3.up * .04f, Quaternion.LookRotation(Out));
            _was = near;
            _hips = near + Out * Hauling.Reach;
            _man.Haul(_hips, Out, 1f);
            _hud.FadeIn();
            _dark = false;
            _spared = true;
            _time = 0f;
        }

        /// <summary>To the place behind his head, not over him.</summary>
        private void ToHim(Vector3 at)
        {
            Vector3 feet = Flat(_man.transform.forward).normalized, across = Vector3.Cross(Vector3.up, feet), from = Flat(at - _hips), goal = _hips - feet * Hauling.Reach * 1.02f;
            if (!_round && Vector3.Dot(from, feet) > -.55f && Flat(goal - at).magnitude > .3f)
            {
                Vector3 beside = _hips + across * (Vector3.Dot(from, across) < 0f ? -.85f : .85f) - feet * .75f;
                if (!_walker.Go(_self, beside, 1.5f, .25f) && _time < 9f) return;
            }
            _round = true;
            Vector3 to = Flat(goal - at);
            _self.Motor.Move(Vector3.ClampMagnitude(to * 4f, 1.3f));
            _self.Motor.Face(to.magnitude > .5f ? to : feet);
            if (to.magnitude < .06f && Vector3.Angle(_self.transform.forward, feet) < 6f && _body.Sheathed || _time > 13f) { _self.Motor.Move(Vector3.zero); Next(Step.Takes); }
        }

        private void Pull(Vector3 at)
        {
            Hauling.Follow(at.x, at.z, ref _hips.x, ref _hips.z);
            Vector3 way = Flat(_hips - at).normalized;
            _self.Motor.Face(way);
            _man.Haul(_hips, way, 1f);
            Pose(1f, 1f);
        }

        private void Pose(float bent, float holds)
        {
            _body.Bends = Posture.Hauling(_walked, Hold(0), Hold(1), holds);
            _body.Seated = bent;
        }

        /// <summary>The wrist lies under the shoulder, seen from Ren.</summary>
        private Vector3 Hold(int arm)
        {
            Vector3 place = _self.transform.InverseTransformPoint(_arms[arm].position) / _size;
            return place + new Vector3(arm == 0 ? -.035f : .035f, -.02f, -.09f);
        }
    }
}
