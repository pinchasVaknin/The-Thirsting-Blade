using System;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Lets a body do one movement, exactly as the game does it, and films it for the motion editor.</summary>
    public sealed class MovementStage
    {
        private readonly Combatant _body, _other;
        private readonly SwordAnimator _sword;
        private readonly Animator _animator;
        private readonly List<MonoBehaviour> _parts = new List<MonoBehaviour>();
        private readonly WaitForEndOfFrame _endOfFrame = new WaitForEndOfFrame();

        public MovementStage(Combatant body, Combatant other)
        {
            _body = body;
            _other = other;
            _sword = body.GetComponent<SwordAnimator>();
            _animator = body.GetComponentInChildren<Animator>();
            foreach (MonoBehaviour part in body.GetComponentsInChildren<MonoBehaviour>()) if (part.enabled) _parts.Add(part);
        }

        /// <param name="corrected">Film it with the corrections, as it will look in the game.</param>
        public IEnumerator Film(Movement movement, bool corrected, Action<MovementFilm> done)
        {
            bool loops = Movements.Loops(movement), armed = movement != Movement.Stand && movement != Movement.Walk && movement != Movement.Run && movement != Movement.Draw;
            bool duel = movement >= Movement.Ready || movement == Movement.BackToOneHand;
            Wake(true);
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = 1f / MovementTracker.Rate;
            MovementTracker tracker = _sword.Movements;
            tracker.Ignore = true;

            if (_body.Fighter.IsDead) { _sword.Recover(); _body.Motor.SetSolid(true); }
            _body.Fighter.Revive();
            _body.Target = null;
            _body.Motor.Teleport(new Vector3(0f, 0f, -20f), Quaternion.identity);
            _other.Motor.Teleport(new Vector3(0f, 0f, 25f), Quaternion.Euler(0f, 180f, 0f));
            _body.SwordDrawn = armed;
            yield return Wait(112);
            if (duel) { _body.Target = _other; yield return Wait(50); }
            tracker.Ignore = !corrected;

            var film = new MovementFilm(_body.transform, _sword.Sword, loops);
            Begin(movement);
            float length = MovementTracker.LengthOf(movement, _body.Definition.weapon.ToSpec()), last = -1f;
            MotionEdit edit = corrected ? MotionLibrary.Find(movement) : null;
            bool rolling = false;
            int patience = 400;
            // Walking first gets up to speed; the film is one whole round after that.
            if (loops) for (int i = 0; i < 90; i++) { Keep(movement); yield return null; }
            while (patience-- > 0)
            {
                Keep(movement);
                yield return _endOfFrame;
                bool now = tracker.WeightOf(movement) > .5f;
                if (!now) { if (rolling) break; continue; }
                float frame = tracker.FrameOf(movement);
                if (loops)
                {
                    if (edit != null) frame /= edit.length;
                    bool round = last >= 0f && frame < last - .6f;
                    bool still = Mathf.Approximately(frame, last);
                    last = frame;
                    if (round) { if (rolling) { film.Add(1f + frame, _sword.Holding); break; } rolling = true; }
                    if (!rolling || still && !corrected) continue;
                }
                rolling = true;
                film.Add(frame, _sword.Holding);
                if (!loops && length > 0f && frame >= length - 1.01f) break;
            }
            if (loops) film.Close();
            film.Length = loops || length <= 0f ? film.Count : length;
            if (loops) film.Stretch(film.Length);

            _body.Motor.Move(Vector3.zero);
            if (_body.Fighter.IsDead) { _sword.Recover(); _body.Motor.SetSolid(true); _body.Fighter.Revive(); yield return null; }
            tracker.Ignore = true;
            Time.captureDeltaTime = 0f;
            QualitySettings.vSyncCount = 1;
            Wake(false);
            done(film);
        }

        private void Begin(Movement movement)
        {
            switch (movement)
            {
                case Movement.Draw: _body.SwordDrawn = true; break;
                case Movement.Sheathe: _body.SwordDrawn = false; break;
                case Movement.TakeBothHands: _body.Target = _other; break;
                case Movement.BackToOneHand: _body.Target = null; break;
                case Movement.Thrust: _body.Fighter.TryStrike(BladeLine.Thrust); break;
                case Movement.Hit: Struck(1f, 1f); break;
                case Movement.BalanceLost: Struck(1f, 10000f); break;
                case Movement.Fall: Struck(100000f, 1f); break;
                default:
                    if (movement >= Movement.CutAbove && movement <= Movement.CutUpperLeft) _body.Fighter.TryStrike(BladeLine.At((movement - Movement.CutAbove) * 45f));
                    break;
            }
        }

        private void Struck(float damage, float pressure) => _body.Fighter.Receive(new StrikeContact(BladeLine.Overhead, damage, pressure, BodyZone.Torso, true));

        /// <summary>What has to be asked for again on every frame.</summary>
        private void Keep(Movement movement)
        {
            CharacterDefinition can = _body.Definition;
            switch (movement)
            {
                case Movement.Walk: case Movement.WalkArmed: Go(Vector3.forward * can.walkSpeed); break;
                case Movement.Run: Go(Vector3.forward * can.runSpeed); break;
                case Movement.StepForward: Go(Vector3.forward * can.duelSpeed); break;
                case Movement.StepBack: Go(Vector3.back * can.duelSpeed); break;
                case Movement.StepLeft: Go(Vector3.left * can.duelSpeed); break;
                case Movement.StepRight: Go(Vector3.right * can.duelSpeed); break;
                default:
                    if (movement >= Movement.GuardAbove && movement <= Movement.GuardUpperLeft) _body.Fighter.RaiseGuard(BladeLine.At((movement - Movement.GuardAbove) * 45f));
                    break;
            }
            void Go(Vector3 velocity) { _body.Motor.Move(velocity); _body.Motor.Face(Vector3.forward); }
        }

        private static IEnumerator Wait(int frames) { while (frames-- > 0) yield return null; }

        /// <summary>A sleeping body moves only where the editor puts it.</summary>
        private void Wake(bool awake)
        {
            foreach (MonoBehaviour part in _parts) part.enabled = awake;
            _animator.enabled = awake;
        }
    }
}
