using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class HorseHurtTests
    {
        [Test]
        public void TheThirdBite_BringsItDown_ItGetsUpAndIsAfraid_UntilNobodyIsAfterHim()
        {
            var horse = new HorseHurt();
            for (int i = 1; i < HorseHurt.Bears; i++) Assert.IsFalse(horse.IsBitten());
            Assert.IsTrue(horse.IsBitten());
            float most = 0f;
            for (float t = 0f; t < 20f; t += .1f) { horse.Tick(.1f, true); most = System.Math.Max(most, horse.Down); }
            Assert.AreEqual(1f, most, "it lay there");
            Assert.AreEqual(0f, horse.Down, "and is up again by itself");
            Assert.IsTrue(horse.IsAfraid);
            for (float t = 0f; t < HorseHurt.Calms + .3f; t += .1f) horse.Tick(.1f, false);
            Assert.IsFalse(horse.IsAfraid);
        }

        [Test]
        public void Afraid_ItRunsFar_AndDoesNotComeWhenWhistledFor()
        {
            var will = new HorseWill(false);
            var paces = new HorsePaces();
            Assert.Greater(will.Tick(3f, 5f, true, paces, .1f, true), paces.trot);
            Assert.IsFalse(will.Whistled(true));
            will.Tick(30f, 30f, true, paces, .1f, true);
            Assert.AreEqual(HorseMood.Goes, will.Mood);
            will.Tick(60f, HorseWill.FarOff + 1f, true, paces, .1f, true);
            Assert.AreEqual(HorseMood.Waits, will.Mood);
            Assert.IsTrue(will.Whistled());
        }

        [Test]
        public void LeftAlone_ItForgetsABite()
        {
            var horse = new HorseHurt();
            horse.IsBitten();
            for (float t = 0f; t < HorseHurt.Forgets + 1f; t += .1f) horse.Tick(.1f, false);
            Assert.AreEqual(0, horse.Bites);
        }

        [Test]
        public void ItFallsAndRises_WithoutAJump()
        {
            foreach (bool falls in new[] { true, false })
            {
                Assert.AreEqual(0f, HorseHurt.Over(0f, falls), 1e-5f);
                Assert.AreEqual(1f, HorseHurt.Over(1f, falls), 1e-5f);
                for (float d = 0f; d < 1f; d += .05f) Assert.GreaterOrEqual(HorseHurt.Over(d + .05f, falls), HorseHurt.Over(d, falls));
            }
        }
    }
}
