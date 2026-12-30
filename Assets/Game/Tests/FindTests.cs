using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class FindTests
    {
        [Test]
        public void WhatIsCounted_TellsHowMuchCameAndHowMuchItIsNow()
        {
            var pack = new Pack();
            pack.TakeCoins(8);
            pack.TakeCoins(16);
            Assert.That(Find.Coins(16).In(pack).Name, Is.EqualTo("+16 mon     24 in all"));
            Assert.That(Find.Comb.In(pack).Name, Is.EqualTo(Find.Comb.Name), "of a comb there is only one");
        }
    }
}
