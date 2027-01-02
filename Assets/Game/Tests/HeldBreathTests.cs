using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class HeldBreathTests
    {
        [Test]
        public void OnlyWithTheStringFullyDrawn_AndOnlySoLong()
        {
            var breath = new HeldBreath();
            breath.Tick(.1f, true, .5f);
            Assert.IsFalse(breath.Holds);
            float held = 0f;
            for (float t = 0f; t < 20f; t += .05f) { breath.Tick(.05f, true, 1f); if (breath.Holds) held += .05f; }
            Assert.AreEqual(HeldBreath.Lasts, held, .15f, "once, as long as the key stays down");
            breath.Tick(.05f, false, 1f);
            breath.Tick(.05f, true, 1f);
            Assert.IsTrue(breath.Holds, "rested and begun anew");
        }

        [Test]
        public void TheHeartRunsFaster()
        {
            var breath = new HeldBreath();
            int beats = 0, early = 0;
            breath.Beats += () => beats++;
            for (float t = 0f; t < HeldBreath.Lasts; t += .02f) { breath.Tick(.02f, true, 1f); if (t < HeldBreath.Lasts * .5f) early = beats; }
            Assert.Greater(beats - early, early);
        }

        [Test]
        public void HeLearnsIt_ByThreeHitsWithHeldBreath_FromFarEnough()
        {
            var lesson = new BowLesson();
            lesson.IsPaid();
            Assert.AreEqual(LessonOfTheBow.Before, lesson.Stage, "nothing is paid before he has asked");
            lesson.Asks(); lesson.IsPaid(); lesson.HasExplained();
            Assert.IsNull(lesson.Tick(1f, true));
            Assert.IsNotNull(lesson.Tick(1f, true));
            lesson.IsShot(false, true, 20f);
            lesson.IsShot(true, false, 20f);
            lesson.IsShot(true, true, 5f);
            Assert.AreEqual(0, lesson.Hit);
            for (int i = 0; i < BowLesson.Hits; i++) Assert.IsNotNull(lesson.IsShot(true, true, 20f));
            Assert.AreEqual(LessonOfTheBow.Learned, lesson.Stage);
        }
    }
}
