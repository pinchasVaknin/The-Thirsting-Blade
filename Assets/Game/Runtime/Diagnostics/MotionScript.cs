using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What the fighters do in front of the camera of the <see cref="MotionStudio"/>: each movement alone, then a whole fight. The same every time.</summary>
    public sealed class MotionScript
    {
        private static readonly string[] Sides = { "above", "upper right", "right", "lower right", "below", "lower left", "left", "upper left" };

        private readonly Combatant _blue, _red;
        private readonly Action<string> _begin;

        public MotionScript(Combatant blue, Combatant red, Action<string> begin)
        {
            _blue = blue;
            _red = red;
            _begin = begin;
        }

        public IEnumerator Play()
        {
            Place(_blue, new Vector3(0f, 0f, -9f), 0f);
            Place(_red, new Vector3(9f, 0f, 0f), 180f);
            yield return Hold(1f, null);
            _begin("Stand");
            yield return Hold(1.5f, null);
            _begin("Walk");
            yield return Hold(3f, () => _blue.Motor.Move(Vector3.forward * _blue.Definition.walkSpeed));
            _begin("Run");
            yield return Hold(2f, () => _blue.Motor.Move(Vector3.forward * _blue.Definition.runSpeed));
            _begin("Stop");
            yield return Hold(1f, () => _blue.Motor.Move(Vector3.zero));

            _begin("Draw the sword");
            _blue.SwordDrawn = true;
            yield return Hold(1.8f, null);
            _begin("Walk, sword in one hand");
            yield return Hold(2.5f, () => _blue.Motor.Move(Vector3.forward * _blue.Definition.walkSpeed));
            _begin("Stop");
            yield return Hold(.8f, () => _blue.Motor.Move(Vector3.zero));
            _begin("Take it in both hands");
            _red.Motor.Teleport(_blue.transform.position + Vector3.forward * 6f, Quaternion.Euler(0f, 180f, 0f));
            _blue.Target = _red;
            yield return Hold(1.2f, null);
            _begin("Back to one hand");
            _blue.Target = null;
            yield return Hold(1.2f, null);
            _begin("Put the sword away");
            _blue.SwordDrawn = false;
            yield return Hold(2.2f, null);

            yield return FaceOff(3.2f);
            foreach ((string name, Vector2 way) in new[] { ("Step forward", Vector2.up), ("Step back", Vector2.down), ("Circle left", Vector2.left), ("Circle right", Vector2.right) })
            {
                _begin(name);
                yield return Hold(way.x == 0f ? 1f : 1.8f, () => { Guard(_blue, 20f); Guard(_red, 20f); Step(_blue, _red, way.y, way.x); });
                yield return Hold(.5f, () => { Step(_blue, _red, 0f, 0f); });
            }

            yield return FaceOff(3.2f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                _begin("Guard " + Sides[i]);
                yield return Hold(.8f, () => { Guard(_blue, angle); Guard(_red, 0f); });
            }
            for (int i = 0; i <= 8; i++)
            {
                _begin(i == 8 ? "Thrust" : "Cut from " + Sides[i]);
                yield return Strike(i == 8 ? BladeLine.Thrust : BladeLine.At(i * 45f), () => Guard(_red, 0f));
            }

            foreach (float angle in new[] { 0f, 90f, -45f })
            {
                yield return FaceOff(1.45f);
                _begin($"Blocked cut, {angle:0}");
                yield return Strike(BladeLine.At(angle), () => Guard(_red, -angle));
            }
            foreach (float angle in new[] { 45f, -90f })
            {
                yield return FaceOff(1.45f);
                _begin($"Cut that hits, {angle:0}");
                yield return Strike(BladeLine.At(angle), () => Guard(_red, 180f - angle));
            }

            yield return FaceOff(1.45f);
            _begin("Cut from below, swept aside");
            // The guard goes down only when the cut is on its way, as in a fight.
            float since = 0f;
            yield return Strike(BladeLine.Low, () => { since += Time.deltaTime; Guard(_red, since < .22f ? 0f : 180f); });

            yield return FaceOff(3f);
            _begin("Fight");
            var blue = new DuelBrain(_blue.Definition.ToDuelStyle(), 5);
            var red = new DuelBrain(_red.Definition.ToDuelStyle(), 8);
            yield return Hold(14f, () => { Fight(_blue, _red, blue); Fight(_red, _blue, red); });

            yield return FaceOff(3f); // last, so that the frames before it keep their numbers
            _begin("Fall");
            Kill(_red);
            yield return Hold(.7f, null);
            Kill(_blue);
            yield return Hold(3.3f, null);
        }

        private static void Kill(Combatant who) => who.Fighter.Receive(new StrikeContact(BladeLine.Low, 100000f, 1f, BodyZone.Torso, true));

        private IEnumerator FaceOff(float distance)
        {
            _begin(null);
            foreach (Combatant c in new[] { _blue, _red }) { c.Fighter.Revive(); c.Target = null; c.Motor.Move(Vector3.zero); }
            Place(_blue, Vector3.back * distance * .5f, 0f);
            Place(_red, Vector3.forward * distance * .5f, 180f);
            yield return Hold(.3f, null);
            _blue.Target = _red;
            _red.Target = _blue;
            _blue.SwordDrawn = _red.SwordDrawn = true;
            yield return Hold(1.6f, null);
            yield return Hold(1f, () => { Guard(_blue, 0f); Guard(_red, 0f); });
        }

        private IEnumerator Strike(BladeLine line, Action meanwhile)
        {
            _blue.Fighter.TryStrike(line);
            for (int i = 0; i < 180 && !_blue.Fighter.CanAct; i++) { meanwhile(); yield return null; }
            yield return Hold(.35f, () => { meanwhile(); Guard(_blue, 0f); });
        }

        private static IEnumerator Hold(float seconds, Action each)
        {
            for (int i = Mathf.RoundToInt(seconds * MotionRecording.Rate); i > 0; i--) { each?.Invoke(); yield return null; }
        }

        private static void Place(Combatant who, Vector3 at, float yaw) => who.Motor.Teleport(at, Quaternion.Euler(0f, yaw, 0f));
        private static void Guard(Combatant who, float angle) => who.Fighter.RaiseGuard(BladeLine.At(angle));

        private static void Fight(Combatant self, Combatant other, DuelBrain brain)
        {
            Fighter fighter = self.Fighter;
            if (fighter.IsDead) { self.Motor.Move(Vector3.zero); return; }
            DuelIntent intent = brain.Tick(Time.deltaTime, fighter, other.Fighter, self.DistanceTo(other));
            if (intent.Guard.HasValue) fighter.RaiseGuard(intent.Guard.Value); else fighter.LowerGuard();
            if (intent.Strike.HasValue) fighter.TryStrike(intent.Strike.Value);
            bool rooted = !fighter.CanAct && fighter.State != CombatState.Windup;
            Step(self, other, rooted ? 0f : intent.Advance, rooted ? 0f : intent.Sidestep * .6f);
        }

        private static void Step(Combatant self, Combatant other, float advance, float aside)
        {
            Vector3 forward = other.transform.position - self.transform.position;
            forward.y = 0f;
            forward.Normalize();
            self.Motor.Move(Vector3.ClampMagnitude(forward * advance + Vector3.Cross(Vector3.up, forward) * aside, 1f) * self.Definition.duelSpeed);
            self.Motor.Face(forward);
        }
    }
}
