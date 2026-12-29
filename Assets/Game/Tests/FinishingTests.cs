using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class FinishingTests
    {
        /// <summary>The user killed beaten men by accident: a click was enough, also with the sword in its scabbard.</summary>
        [Test]
        public void NobodyIsKilledByAccident()
        {
            const float dt = 1f / 60f;
            bool Holds(Resolve resolve, float seconds, bool holds, bool may) { bool done = false; for (float t = 0f; t < seconds; t += dt) done |= resolve.Tick(dt, holds, may); return done; }
            var one = new Resolve();
            Assert.That(Holds(one, 2f, true, true), Is.False, "the button was down already when the fight ended");
            Holds(one, .1f, false, true);
            Assert.That(Holds(one, .1f, true, true), Is.False, "a click");
            Holds(one, .1f, false, true);
            Assert.That(Holds(one, Resolve.Needs * .8f, true, true), Is.False, "not long enough");
            Holds(one, .1f, false, true);
            Assert.That(Holds(one, 2f, true, false), Is.False, "the sword is in its scabbard");
            Assert.That(Holds(one, 2f, true, true), Is.False, "drawn while the button was down");
            Holds(one, .1f, false, true);
            Assert.That(Holds(one, Resolve.Needs + .05f, true, true), Is.True, "he means it");
            Assert.That(Holds(one, 2f, true, true), Is.False, "once");
        }

        [Test]
        public void TheSwordGoesUp_Waits_AndIsDrivenIn_Quickly()
        {
            Assert.That(Finishing.Raised(Finishing.Up), Is.EqualTo(1f));
            Assert.That(Finishing.Raised(Finishing.In), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Finishing.In - Finishing.Falls, Is.LessThan(.25f));
            Assert.That(Finishing.Drawn(0f), Is.Zero);
            Assert.That(Finishing.Drawn(Finishing.Out), Is.EqualTo(1f));
        }

        [Test]
        public void WhoIsBeaten_DiesOfTheThrust()
        {
            var man = new Fighter(new FighterSpec { YieldsBelow = .9f }, new WeaponSpec());
            man.Pierce(50f, BodyZone.Torso);
            Assert.That(man.IsBeaten);
            Assert.That(man.Receive(new StrikeContact(BladeLine.Thrust, 1f, 1f, BodyZone.Torso, false)), Is.EqualTo(StrikeOutcome.Hit));
            Assert.That(man.IsDead);
        }
    }
}
