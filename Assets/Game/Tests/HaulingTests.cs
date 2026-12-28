using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class HaulingTests
    {
        [Test]
        public void TheDraggedMan_KeepsHisDistance_AndEndsStraightBehind()
        {
            float hx = .8f, hz = 0f;
            for (float z = 0f; z > -3f; z -= .01f)
            {
                Hauling.Follow(0f, z, ref hx, ref hz);
                Assert.That(Math.Sqrt(hx * hx + (hz - z) * (hz - z)), Is.EqualTo(Hauling.Reach).Within(.001));
            }
            Assert.That(hx, Is.LessThan(.06f));
            Assert.That(hz, Is.GreaterThan(-3f + Hauling.Reach * .99f));
        }

        [Test]
        public void AFootOnTheGround_DoesNotSlide_AndNoFootLeaps([Values(0, 1)] int foot)
        {
            Hauling.Foot(foot, 0f, out float was, out float high);
            int stood = 0;
            for (float walked = .005f; walked < 2f; walked += .005f)
            {
                Hauling.Foot(foot, walked, out float ahead, out float lifted);
                // He goes backwards: what stands on the ground comes forward by as much, seen from him.
                if (lifted <= 0f && high <= 0f) { stood++; Assert.That(ahead - was, Is.EqualTo(.005f).Within(.0005f)); }
                Assert.That(Math.Abs(ahead - was), Is.LessThan(.02f));
                Assert.That(Math.Abs(lifted - high), Is.LessThan(.01f));
                (was, high) = (ahead, lifted);
            }
            Assert.That(stood, Is.GreaterThan(150));
        }

        [Test]
        public void OneFootIsAlwaysOnTheGround()
        {
            for (float walked = 0f; walked < 1.3f; walked += .01f)
            {
                Hauling.Foot(0, walked, out _, out float left);
                Hauling.Foot(1, walked, out _, out float right);
                Assert.That(Math.Min(left, right), Is.LessThan(.001f));
            }
        }

        [Test]
        public void TheSword_DrinksItAll_AndGrowsColdAgain()
        {
            Assert.That(Drinking.Head(0f), Is.Zero);
            for (float t = 0f; t <= Drinking.Length; t += .02f)
            {
                Assert.That(Drinking.Tail(t), Is.LessThanOrEqualTo(Drinking.Head(t)));
                Assert.That(Drinking.Drunk(t), Is.LessThanOrEqualTo(Drinking.Head(t)));
            }
            Assert.That(Drinking.Tail(Drinking.Length), Is.EqualTo(1f));
            Assert.That(Drinking.Drunk(Drinking.Length), Is.EqualTo(1f));
            Assert.That(Drinking.Drained(Drinking.Length), Is.EqualTo(1f));
            Assert.That(Drinking.Glow(Drinking.Beats + .07f), Is.GreaterThan(1f));
            Assert.That(Drinking.Glow(Drinking.Length), Is.LessThan(.02f));
        }
    }
}
