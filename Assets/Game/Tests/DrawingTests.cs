using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class DrawingTests
    {
        private const float Dt = .01f;

        private static void Run(Drawing bow, float seconds, bool holds, bool lets = false, int arrows = 5, bool free = true)
        {
            for (float t = 0f; t < seconds; t += Dt) bow.Tick(Dt, holds, lets, arrows, free);
        }

        private static (Drawing, Func<float>) Make()
        {
            var bow = new Drawing();
            float shot = -1f;
            bow.Looses += power => shot = power;
            return (bow, () => shot);
        }

        [Test]
        public void KeptDown_ItIsDrawnFully_AndHeldAsLongAsHeLikes()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, Drawing.Nocks + Drawing.Draws + .05f, true);
            Assert.That(bow.Drawn, Is.EqualTo(1f).Within(1e-3f));
            Run(bow, 20f, true);
            Assert.That(shot(), Is.EqualTo(-1f));
            Run(bow, .03f, false);
            Assert.That(shot(), Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void AClick_IsAQuickWeakShot()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, .05f, true);
            Run(bow, 1.2f, false);
            Assert.That(shot(), Is.EqualTo(Drawing.QuickPower));
        }

        [Test]
        public void TheLongerHeDraws_TheHarder()
        {
            float last = 0f;
            for (int t = 0; t <= 10; t++) { Assert.That(Drawing.PowerOf(t * .1f), Is.GreaterThanOrEqualTo(last)); last = Drawing.PowerOf(t * .1f); }
            Assert.That(last, Is.EqualTo(1f).Within(.01f));
        }

        [Test]
        public void LetDown_NoArrowIsLost_AndTheSameButtonMustBeginAnew()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, Drawing.Nocks + Drawing.Draws, true);
            Run(bow, .02f, true, true);
            Run(bow, 1f, true);
            Assert.That(bow.Drawn, Is.Zero);
            Run(bow, .5f, false);
            Assert.That(shot(), Is.EqualTo(-1f));
            Assert.That(bow.Nocked, "it lies on the string still");
            Run(bow, Drawing.Draws + .02f, true);
            Assert.That(bow.Drawn, Is.EqualTo(1f).Within(1e-3f), "and he need not reach for another");
        }

        [Test]
        public void WhereHeMayNotShoot_NothingFlies()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, 2f, true, false, 5, false);
            Run(bow, 1f, false, false, 5, false);
            Assert.That(shot(), Is.EqualTo(-1f));
            Assert.That(bow.Drawn, Is.Zero);
        }

        [Test]
        public void WithoutArrows_NothingBegins()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, 3f, true, false, 0);
            Run(bow, 1f, false, false, 0);
            Assert.That(shot(), Is.EqualTo(-1f));
            Assert.That(bow.Aims, Is.False);
        }

        [Test]
        public void KeptDownAfterAShot_TheNextOneFollows()
        {
            (Drawing bow, Func<float> shot) = Make();
            Run(bow, 2f, true);
            Run(bow, .02f, false);
            Run(bow, Drawing.Rests + Drawing.Nocks + Drawing.Draws + .05f, true);
            Assert.That(bow.Drawn, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void HandsAndString_NeverJump()
        {
            (Drawing bow, _) = Make();
            float drawn = 0f, raised = 0f, reaches = 0f;
            for (int i = 0; i < 500; i++)
            {
                bow.Tick(Dt, i < 220 || i > 300, i > 150 && i < 153, 5);
                Assert.That(Math.Abs(bow.Drawn - drawn), Is.LessThan(.06f));
                Assert.That(Math.Abs(bow.Raised - raised), Is.LessThan(.06f));
                Assert.That(Math.Abs(bow.Reaches - reaches), Is.LessThan(.06f));
                (drawn, raised, reaches) = (bow.Drawn, bow.Raised, bow.Reaches);
            }
        }

        [Test]
        public void FullyDrawn_ItHitsWhereHeLooks_AndFarAwayHeAimsHigher()
        {
            for (float m = 4f; m <= 20f; m += 1f) Assert.That(Math.Abs(RenShot.Off(m, 1f)), Is.LessThan(.16f), $"{m} m");
            Assert.That(RenShot.Off(50f, 1f), Is.LessThan(-1.5f));
            Assert.That(RenShot.Off(20f, Drawing.QuickPower), Is.LessThan(-.5f), "a weak one falls soon");
        }

        [Test]
        public void ThePack_LosesArrowsAndGetsThemBack()
        {
            var pack = new Pack();
            pack.TakeBow(2);
            Assert.That(pack.ShootsOne() && pack.ShootsOne());
            Assert.That(pack.ShootsOne(), Is.False);
            pack.TakesOneBack();
            Assert.That(pack.Arrows, Is.EqualTo(1));
        }
    }
}
