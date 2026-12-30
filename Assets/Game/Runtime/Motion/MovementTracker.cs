using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Says which movements a body is in the middle of, and at which frame, so that corrections made to a movement find their moment in the game.
    /// Also keeps its pace: a movement with deleted frames runs through them at once, one with added frames takes longer.
    /// </summary>
    public sealed class MovementTracker
    {
        public const float Rate = 60f;
        public const int GuardFrames = 36, HandsFrames = 30, FallFrames = 90;
        private const float FadeIn = .06f, FadeOut = .12f;

        /// <summary>What the body is doing now.</summary>
        public struct Situation
        {
            public Fighter Fighter;
            public WeaponSpec Weapon;
            public bool HasTarget, SwordOut, BothHands;
            public float Drawn, Footing, Gait, StepCycle;
            public Vector3 Velocity; // seen from the body
        }

        private readonly float[] _wanted = new float[Movements.Count], _weight = new float[Movements.Count], _frame = new float[Movements.Count];
        private readonly float[] _values = new float[Movements.Channels];
        private CombatState _state;
        private bool _bothHands;
        private float _sinceHands = 10f;

        /// <summary>The motion editor films movements as they are without corrections.</summary>
        public bool Ignore { get; set; }
        /// <summary>The sum of all corrections of this moment; only meaningful when <see cref="Any"/>.</summary>
        public float[] Values => _values;
        public bool Any { get; private set; }
        /// <summary>How fast the clock of the fight, of the legs, of the draw and of the guard runs for this body.</summary>
        public float FightPace { get; private set; } = 1f;
        public float GaitPace { get; private set; } = 1f;
        public float DrawPace { get; private set; } = 1f;
        public float GuardPace { get; private set; } = 1f;

        public float WeightOf(Movement m) => _wanted[(int)m];
        public float FrameOf(Movement m) => _frame[(int)m];

        /// <summary>Original frames of the movement when they follow from the rules, 0 when they are measured.</summary>
        public static float LengthOf(Movement m, WeaponSpec weapon)
        {
            if (m >= Movement.CutAbove && m <= Movement.Thrust) return (weapon.Windup + weapon.Strike + weapon.Recovery) * Rate;
            if (m >= Movement.GuardAbove && m <= Movement.GuardUpperLeft) return GuardFrames;
            switch (m)
            {
                case Movement.Stand: case Movement.StandArmed: case Movement.Ready: return 1f;
                case Movement.Draw: return SwordDraw.DrawTime * Rate;
                case Movement.Sheathe: return SwordDraw.SheatheTime * Rate;
                case Movement.TakeBothHands: case Movement.BackToOneHand: return HandsFrames;
                case Movement.Fall: return FallFrames;
                default: return 0f;
            }
        }

        public void Track(in Situation now, float dt)
        {
            System.Array.Clear(_wanted, 0, _wanted.Length);
            FightPace = GaitPace = DrawPace = GuardPace = 1f;
            Fighter fighter = now.Fighter;
            bool entered = fighter.State != _state;
            _state = fighter.State;
            if (now.BothHands != _bothHands) { _bothHands = now.BothHands; _sinceHands = 0f; }
            float by = dt * Rate;

            if (fighter.IsDead) { Follow(Movement.Fall, 1f, entered, by); Finish(dt); return; }

            bool armed = now.SwordOut && now.Drawn >= 1f, handling = !armed && now.Drawn > 0f;
            float speed = new Vector2(now.Velocity.x, now.Velocity.z).magnitude, ground = 1f - now.Footing;
            float run = Mathf.InverseLerp(1.7f, 4f, speed), walk = Mathf.InverseLerp(.15f, 1f, speed) * (1f - run), stand = 1f - run - walk;
            Cycle(armed ? Movement.WalkArmed : Movement.Walk, walk * ground, now.Gait, dt);
            Cycle(Movement.Run, run * ground, now.Gait, dt);

            if (now.Footing > 0f)
            {
                // A diagonal step is a little of both.
                float moving = Mathf.InverseLerp(.15f, .6f, speed) * now.Footing;
                Vector3 way = speed > .01f ? now.Velocity / speed : Vector3.zero;
                Cycle(way.z >= 0f ? Movement.StepForward : Movement.StepBack, moving * way.z * way.z, now.StepCycle, dt);
                Cycle(way.x >= 0f ? Movement.StepRight : Movement.StepLeft, moving * way.x * way.x, now.StepCycle, dt);
            }

            if (handling) DrawPace = Clocked(now.SwordOut ? Movement.Draw : Movement.Sheathe, now.SwordOut ? now.Drawn : 1f - now.Drawn, dt);
            else if (!armed) Set(Movement.Stand, stand * ground, 0f);
            else if (_state == CombatState.Idle || _state == CombatState.Dodge || _state == CombatState.Kick) Rest(now.HasTarget, stand * ground, by);
            else if (_state == CombatState.Guard) Guard(fighter.Line, entered, by);
            else if (_state == CombatState.Stagger) Follow(fighter.IsOpen ? Movement.BalanceLost : Movement.Hit, 1f, entered, by);
            else Cut(fighter, now.Weapon, dt);
            Finish(dt);
        }

        private void Rest(bool hasTarget, float stand, float by)
        {
            _sinceHands += by;
            if (_sinceHands < HandsFrames)
            {
                Follow(_bothHands ? Movement.TakeBothHands : Movement.BackToOneHand, 1f, _sinceHands <= by, by);
                return;
            }
            if (hasTarget) Set(Movement.Ready, 1f, 0f); else Set(Movement.StandArmed, stand, 0f);
        }

        private void Guard(BladeLine line, bool entered, float by)
        {
            Movements.Between(line.Angle, Movement.GuardAbove, out Movement a, out Movement b, out float t);
            // One clock for all eight sides: the guard may wander while it is held.
            float was = entered ? 0f : _frame[(int)a], pace = 0f;
            for (int i = 0; i < 2; i++)
            {
                MotionEdit edit = Edit(i == 0 ? a : b);
                float next = edit != null ? edit.Advance(was, by, false) : was + by;
                pace += (i == 0 ? 1f - t : t) * (next - was);
            }
            if (by > 0f && was < GuardFrames - 1) GuardPace = pace / by;
            float frame = Mathf.Min(was + pace, GuardFrames - 1);
            for (Movement m = Movement.GuardAbove; m <= Movement.GuardUpperLeft; m++) _frame[(int)m] = frame;
            _wanted[(int)a] = 1f - t;
            _wanted[(int)b] = t;
        }

        private void Cut(Fighter fighter, WeaponSpec weapon, float dt)
        {
            float seconds = fighter.State == CombatState.Load ? weapon.Windup * Mathf.Min(1f, fighter.StateTime / Charging.Raised)
                : fighter.State == CombatState.Windup ? weapon.Windup * (fighter.Burns ? 1f : fighter.Progress)
                : fighter.State == CombatState.Strike ? weapon.Windup + weapon.Strike * fighter.Progress
                : weapon.Windup + weapon.Strike + weapon.Recovery * fighter.Progress;
            float frame = seconds * Rate;
            Movement a = Movement.Thrust, b = Movement.Thrust;
            float t = 0f;
            if (!fighter.Line.IsThrust) Movements.Between(fighter.Line.Angle, Movement.CutAbove, out a, out b, out t);
            FightPace = Mathf.Lerp(PaceOf(a, frame, dt, false), PaceOf(b, frame, dt, false), t);
            Set(a, 1f - t, frame);
            if (t > 0f) Set(b, t, frame);
        }

        /// <summary>A movement with a clock of its own that starts when it is entered.</summary>
        private void Follow(Movement m, float weight, bool entered, float by)
        {
            float was = entered ? 0f : _frame[(int)m];
            MotionEdit edit = Edit(m);
            Set(m, weight, entered ? 0f : edit != null ? edit.Advance(was, by, false) : was + by);
            if (m == Movement.Hit || m == Movement.BalanceLost) FightPace = PaceOf(m, was, by / Rate, false);
        }

        /// <summary>A movement whose clock is somebody else's, given as 0..1.</summary>
        private float Clocked(Movement m, float share, float dt)
        {
            float frame = share * LengthOf(m, null);
            Set(m, 1f, frame);
            return PaceOf(m, frame, dt, false);
        }

        private void Cycle(Movement m, float weight, float share, float dt)
        {
            if (weight <= 0f) return;
            MotionEdit edit = Edit(m);
            float frame = Mathf.Repeat(share, 1f) * (edit != null ? edit.length : 1f);
            Set(m, weight, frame);
            if (m <= Movement.WalkArmed && weight > .5f) GaitPace = PaceOf(m, frame, dt, true);
        }

        private float PaceOf(Movement m, float frame, float dt, bool loops)
        {
            MotionEdit edit = Edit(m);
            float by = dt * Rate;
            if (edit == null || edit.order.Count == 0 || by <= 0f) return 1f;
            float gone = edit.Advance(frame, by, loops) - frame;
            if (gone < 0f) gone += edit.length;
            return gone / by;
        }

        private MotionEdit Edit(Movement m) => Ignore ? null : MotionLibrary.Find(m);

        private void Set(Movement m, float weight, float frame)
        {
            _wanted[(int)m] = weight;
            _frame[(int)m] = frame;
        }

        /// <summary>Corrections come in and leave softly, so passing from one movement to the next never jumps.</summary>
        private void Finish(float dt)
        {
            Any = false;
            for (int i = 0; i < _weight.Length; i++)
            {
                _weight[i] = Mathf.MoveTowards(_weight[i], _wanted[i], dt / (_wanted[i] > _weight[i] ? FadeIn : FadeOut));
                if (_weight[i] <= 0f) continue;
                MotionEdit edit = Edit((Movement)i);
                if (edit == null || edit.keys.Count == 0) continue;
                if (!Any) { System.Array.Clear(_values, 0, _values.Length); Any = true; }
                edit.AddTo(_values, _frame[i], Mathf.SmoothStep(0f, 1f, _weight[i]), Movements.Loops((Movement)i));
            }
        }
    }
}
