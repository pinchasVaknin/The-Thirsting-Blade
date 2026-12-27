using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class SwordHandTests
    {
        private const float Frame = 1f / 60f;

        private static BladeLine? Sweep(SwordHand hand, float x, float y, int frames, bool grip, out float readiness, out int cuts)
        {
            BladeLine? first = null;
            readiness = 0f;
            cuts = 0;
            for (int i = 0; i < frames; i++)
            {
                BladeLine? strike = hand.Move(Frame, x, y, grip, out float ready);
                if (!strike.HasValue) continue;
                if (cuts++ == 0) { first = strike; readiness = ready; }
            }
            return first;
        }

        [TestCase(-1f, 0f, 90f)]
        [TestCase(1f, 0f, -90f)]
        [TestCase(0f, -1f, 0f)]
        [TestCase(0f, 1f, 180f)]
        [TestCase(-.7f, -.7f, 45f)]
        [TestCase(.7f, .7f, -135f)]
        public void SweepingWithTheGripClosed_CutsAlongTheSweep_Once(float x, float y, float expected)
        {
            BladeLine? cut = Sweep(new SwordHand(), x, y, 12, true, out _, out int cuts);
            Assert.That(cut.HasValue);
            Assert.That(BladeLine.Gap(cut.Value, BladeLine.At(expected)), Is.LessThan(2f));
            Assert.That(cuts, Is.EqualTo(1));
        }

        [Test]
        public void SweepingWithAnOpenGrip_OnlyMovesTheGuard()
        {
            var hand = new SwordHand();
            Assert.That(Sweep(hand, -1f, -.4f, 15, false, out _, out _), Is.Null);
            Assert.That(BladeLine.Gap(hand.Held, BladeLine.Left), Is.LessThan(40f));
        }

        [Test]
        public void SweepingBack_CutsAgain()
        {
            var hand = new SwordHand();
            Sweep(hand, 1f, 0f, 10, true, out _, out _);
            BladeLine? back = Sweep(hand, -1f, 0f, 10, true, out _, out int cuts);
            Assert.That(cuts, Is.EqualTo(1));
            Assert.That(BladeLine.Gap(back.Value, BladeLine.Right), Is.LessThan(2f));
        }

        [Test]
        public void ALoadedCut_IsReadierThanOneFromTheWrongSide()
        {
            SwordHand loaded = new SwordHand(), crossed = new SwordHand();
            Sweep(loaded, 1f, -.3f, 12, false, out _, out _);
            Sweep(crossed, -1f, -.3f, 12, false, out _, out _);
            Sweep(loaded, 0f, 0f, 40, false, out _, out _);
            Sweep(crossed, 0f, 0f, 40, false, out _, out _);
            Sweep(loaded, -1.5f, 0f, 6, true, out float ready, out _);
            Sweep(crossed, -1.5f, 0f, 6, true, out float unready, out _);
            Assert.That(ready, Is.GreaterThan(.7f));
            Assert.That(unready, Is.LessThan(.3f));
        }

        [Test]
        public void ShortSqueeze_IsAThrust()
        {
            var hand = new SwordHand();
            Sweep(hand, 0f, 0f, 5, true, out _, out _);
            Assert.That(hand.Move(Frame, 0f, 0f, false, out _), Is.EqualTo(BladeLine.Thrust));
        }
    }
}
