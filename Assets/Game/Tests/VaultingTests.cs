using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class VaultingTests
    {
        [Test]
        public void OnlyWhatIsLowAndThinEnough_CanBeGotOver()
        {
            Assert.That(Vaulting.MayBeGotOver(.9f, .3f, 0f));
            Assert.That(Vaulting.MayBeGotOver(.3f, .3f, 0f), Is.False, "that is a step");
            Assert.That(Vaulting.MayBeGotOver(1.5f, .3f, 0f), Is.False);
            Assert.That(Vaulting.MayBeGotOver(.9f, 1.2f, 0f), Is.False);
            Assert.That(Vaulting.MayBeGotOver(.9f, .3f, 1.6f), Is.False, "too far down");
        }

        [Test]
        public void OneHand_OnlyWithSpeed_AndNotWhereItIsHigh()
        {
            Assert.That(new Vaulting(.8f, 4.4f).OneHand);
            Assert.That(new Vaulting(.8f, 1.5f).OneHand, Is.False);
            Assert.That(new Vaulting(1.2f, 4.4f).OneHand, Is.False);
        }

        [Test]
        public void TheWay_NeverGoesBack_AndEndsWhereHeComesDown([Values(0f, 1.2f, 2.4f)] float from, [Values(0f, 1.6f)] float to)
        {
            float was = 0f;
            for (float p = 0f; p <= 1f; p += .01f)
            {
                float now = Vaulting.Along(p, from, to);
                Assert.That(now, Is.GreaterThanOrEqualTo(was - 1e-4f));
                was = now;
            }
            Assert.That(Vaulting.Along(1f, from, to), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void AHandIsAlwaysOnIt_WhileHeIsInTheAir()
        {
            foreach (float speed in new[] { 0f, 4.4f })
            {
                var vault = new Vaulting(.9f, speed);
                while (!vault.IsOver)
                {
                    vault.Tick(1f / 60f);
                    if (vault.Progress > Vaulting.Leaves && vault.Progress < Vaulting.LeftGoes) Assert.That(vault.Left, Is.GreaterThan(.95f));
                    if (vault.Progress > .93f) Assert.That(vault.Left + vault.Right, Is.LessThan(.05f));
                }
                Assert.That(vault.Weight, Is.EqualTo(0f).Within(1e-4f));
            }
        }
    }
}
