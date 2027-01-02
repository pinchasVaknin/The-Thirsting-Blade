using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class HorseHurtTests
    {
        [Test]
        public void TheThirdBite_BringsItDown_AndOnlyHeGetsItUp()
        {
            var horse = new HorseHurt();
            for (int i = 1; i < HorseHurt.Bears; i++) Assert.IsFalse(horse.IsBitten());
            Assert.IsTrue(horse.IsBitten());
            for (float t = 0f; t < 60f; t += .1f) horse.Tick(.1f);
            Assert.AreEqual(1f, horse.Down);
            Assert.IsFalse(horse.IsBitten(), "lying it is not bitten again");
            horse.IsHelped();
            horse.Tick(.1f);
            Assert.Less(horse.Down, 1f);
            for (float t = 0f; t < HorseHurt.Rises; t += .1f) horse.Tick(.1f);
            Assert.AreEqual(0f, horse.Down);
            Assert.AreEqual(0, horse.Bites);
        }

        [Test]
        public void LeftAlone_ItForgetsABite()
        {
            var horse = new HorseHurt();
            horse.IsBitten();
            for (float t = 0f; t < HorseHurt.Forgets + 1f; t += .1f) horse.Tick(.1f);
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
