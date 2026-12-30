using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class WhereaboutsTests
    {
        [Test]
        public void WhatIsKept_IsReadAgain()
        {
            Assert.That(Whereabouts.Read(new Whereabouts(-78.25f, 3.5f, 1072f, 190f, 1f, 2f, 3f, 4f).Kept, out Whereabouts at));
            Assert.That((at.X, at.Y, at.Z, at.Yaw, at.HorseX, at.HorseYaw), Is.EqualTo((-78.25f, 3.5f, 1072f, 190f, 1f, 4f)));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("1:2:3")]
        [TestCase("NaN:2:3:4:5:6:7:8")]
        public void WhatMakesNoSense_IsNoPlace(string kept) => Assert.That(Whereabouts.Read(kept, out _), Is.False);
    }
}
