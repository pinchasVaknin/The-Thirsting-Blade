using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ForestVillageTests
    {
        [Test]
        public void WhenRenComes_TheyKnowIt_AndForgetItOnceHeIsGone()
        {
            var village = new ForestVillage();
            Assert.That(village.Tick(.1f, 100f, false), Is.EqualTo(VillageCall.None));
            Assert.That(village.Tick(.1f, 40f, false), Is.EqualTo(VillageCall.Comes));
            Assert.That(village.Tick(.1f, 5f, false), Is.EqualTo(VillageCall.None));
            Assert.That(village.Tick(.1f, 50f, false), Is.EqualTo(VillageCall.None), "at the edge nothing goes to and fro");
            Assert.That(village.Tick(.1f, 63f, false), Is.EqualTo(VillageCall.Breathes));
            Assert.That(village.Mood, Is.EqualTo(VillageMood.AtWork));
        }

        [Test]
        public void ADrawnSword_EmptiesTheVillage_UntilItHasBeenAwayForAWhile()
        {
            var village = new ForestVillage();
            village.Tick(.1f, 40f, true);
            Assert.That(village.Tick(.1f, 40f, true), Is.EqualTo(VillageCall.Hides));
            for (float t = 0f; t < ForestVillage.Calms - .5f; t += .1f) Assert.That(village.Tick(.1f, 10f, false), Is.EqualTo(VillageCall.None));
            village.Tick(.1f, 10f, true); // out again: they wait from the beginning
            for (float t = 0f; t < ForestVillage.Calms - .5f; t += .1f) Assert.That(village.Tick(.1f, 10f, false), Is.EqualTo(VillageCall.None));
            bool out_ = false;
            for (int i = 0; i < 10; i++) out_ |= village.Tick(.1f, 10f, false) == VillageCall.ComesOut;
            Assert.That(out_, "they come out");
            village.Tick(.1f, 10f, true);
            Assert.That(village.Tick(.1f, 70f, true), Is.EqualTo(VillageCall.Breathes), "gone with the sword drawn is gone too");
        }

        [Test]
        public void WhatTheyHaveHeardOfTheCamp()
        {
            Assert.That(ForestVillage.NewsOf(null), Is.EqualTo(CampNews.Stands));
            Assert.That(ForestVillage.NewsOf("tlT:0"), Is.EqualTo(CampNews.Bound));
            Assert.That(ForestVillage.NewsOf("TlD:1"), Is.EqualTo(CampNews.Killed));
        }

        [Test]
        public void EverybodyHasSomethingToSay_WhateverHasHappened()
        {
            foreach (string who in ForestWords.Everybody)
            {
                Assert.That(CedarWords.Knows(who), who);
                Assert.That(CedarWords.Remark(who), Is.Not.Empty, who);
                foreach (CampNews news in Enum.GetValues(typeof(CampNews)))
                foreach (MenderStage stage in Enum.GetValues(typeof(MenderStage)))
                    foreach (Line line in ForestWords.Talk(who, news, stage).Lines)
                    {
                        Assert.That(line.Who, Is.EqualTo(who).Or.EqualTo("Ren"));
                        Assert.That(line.Words.Length, Is.LessThan(150), line.Words + ": too long to be read");
                    }
            }
            Assert.That(ForestWords.Talk("Ume"), Is.Null);
        }
    }
}
