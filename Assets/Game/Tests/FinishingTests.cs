using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class FinishingTests
    {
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
