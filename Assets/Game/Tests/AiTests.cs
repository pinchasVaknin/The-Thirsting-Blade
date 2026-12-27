using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class AiTests
    {
        private static Fighter Make() => new Fighter(new FighterSpec(), new WeaponSpec());

        [Test]
        public void Awareness_WarnsFirst_AndCalmsDownWhenPlayerLeaves()
        {
            var awareness = new Awareness(new AwarenessSpec());
            awareness.Tick(.1f, 12f, true);
            Assert.That(awareness.Level, Is.EqualTo(AlertLevel.Warning));
            awareness.Tick(.1f, 25f, true);
            Assert.That(awareness.Level, Is.EqualTo(AlertLevel.Calm));
        }

        [Test]
        public void Awareness_LingeringTooClose_StartsAFight()
        {
            var awareness = new Awareness(new AwarenessSpec());
            for (int i = 0; i < 50; i++) awareness.Tick(.1f, 5f, true);
            Assert.That(awareness.Level, Is.EqualTo(AlertLevel.Hostile));
        }

        [Test]
        public void DuelBrain_PerfectReader_RaisesTheCorrectGuard()
        {
            var brain = new DuelBrain(new DuelStyle { GuardSkill = 1f, MinPause = 99f, MaxPause = 100f }, 1);
            Fighter self = Make(), opponent = Make();
            brain.Tick(.01f, self, opponent, 2f);
            opponent.TryStrike(BladeLine.Right);
            DuelIntent intent = default;
            for (int i = 0; i < 35; i++) { opponent.Tick(.01f); intent = brain.Tick(.01f, self, opponent, 2f); }
            Assert.That(intent.Guard, Is.EqualTo(BladeLine.Left));
        }

        [Test]
        public void DuelBrain_WhileCutting_PressesForward_AndWhileReading_HoldsGround()
        {
            var brain = new DuelBrain(new DuelStyle { MinPause = 99f, MaxPause = 100f }, 1);
            Fighter self = Make(), opponent = Make();
            self.TryStrike(BladeLine.Overhead);
            Assert.That(brain.Tick(.01f, self, opponent, 2f).Advance, Is.EqualTo(1f));

            Fighter defender = Make();
            opponent.TryStrike(BladeLine.Right);
            Assert.That(brain.Tick(.01f, defender, opponent, 2f).Advance, Is.Zero);
        }

        [Test]
        public void DuelBrain_FlowingStyle_ContinuesFromWhereTheBladeEnded()
        {
            var brain = new DuelBrain(new DuelStyle { FlowChance = 1f, FeintChance = 0f, ThrustChance = 0f, MinPause = 0f, MaxPause = 0f }, 3);
            Fighter self = Make(), opponent = Make();
            int best = 0;
            for (int i = 0; i < 240; i++)
            {
                DuelIntent intent = brain.Tick(1f / 60f, self, opponent, 2f);
                if (intent.Strike.HasValue) self.TryStrike(intent.Strike.Value);
                self.Tick(1f / 60f);
                best = System.Math.Max(best, self.Flow);
            }
            Assert.That(best, Is.EqualTo(Fighter.MaxFlow));
        }

        [Test]
        public void DuelBrain_TwoFighters_AlwaysFinishTheDuel([Range(1, 20)] int seed)
        {
            Fighter a = Make(), b = Make();
            var brainA = new DuelBrain(new DuelStyle(), seed);
            var brainB = new DuelBrain(new DuelStyle(), seed + 1000);
            float distance = 5f;
            for (int i = 0; i < 60 * 240 && !a.IsDead && !b.IsDead; i++)
            {
                distance -= Step(brainA, a, b, distance) + Step(brainB, b, a, distance);
                distance = System.Math.Max(1f, distance);
            }
            Assert.That(a.IsDead || b.IsDead, "neither fighter won within four minutes");
        }

        private static float Step(DuelBrain brain, Fighter self, Fighter opponent, float distance)
        {
            const float dt = 1f / 60f;
            DuelIntent intent = brain.Tick(dt, self, opponent, distance);
            if (intent.Guard.HasValue) self.RaiseGuard(intent.Guard.Value); else self.LowerGuard();
            if (intent.Strike.HasValue) self.TryStrike(intent.Strike.Value);
            self.Tick(dt);
            if (self.BladeIsLive && self.Progress > .5f && distance < 2.3f)
                self.OnStrikeLanded(opponent.Receive(self.MakeContact(BodyZone.Torso, true)));
            return intent.Advance * 1.6f * dt;
        }
    }
}
