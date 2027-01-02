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
        public void TheGates_ShutBeforeADrawnSword_AndNeverOnHim()
        {
            var gate = new VillageGate();
            Assert.That(gate.Tick(.1f, 50f, 16f, false, false, false), Is.EqualTo(GateCall.None), "by day they are open");
            Assert.That(gate.Tick(.1f, 36f, 2f, false, true, false), Is.EqualTo(GateCall.None), "he stands in it");
            Assert.That(gate.Tick(.1f, 10f, 25f, true, true, true), Is.EqualTo(GateCall.None), "nobody is locked in");
            Assert.That(gate.Tick(.1f, 50f, 16f, false, true, false), Is.EqualTo(GateCall.Shuts));
            float calm = 0f;
            while (gate.Tick(.1f, 50f, 16f, false, false, false) == GateCall.None && calm < 60f) calm += .1f;
            Assert.That(calm, Is.EqualTo(ForestVillage.Calms).Within(.3f));
        }

        [Test]
        public void WhoHasKilledInTheCamp_GoesRound_AndTheWayIsOutsideTheFence()
        {
            var gate = new VillageGate();
            Assert.That(VillageGate.Fears(CampNews.Killed) && !VillageGate.Fears(CampNews.Bound));
            Assert.That(gate.Tick(.1f, 120f, 90f, false, false, true), Is.EqualTo(GateCall.Shuts));
            for (int i = 0; i < 600; i++) Assert.That(gate.Tick(.1f, 40f, 10f, false, false, true), Is.EqualTo(GateCall.None));
            Assert.That(gate.Tick(.1f, 20f, 15f, true, false, true), Is.EqualTo(GateCall.Opens), "however he got in, he gets out");
            (float X, float Z)[] way = CedarRoad.RoundVillage;
            for (int i = 0; i + 1 < way.Length; i++)
                for (float t = 0f; t <= 1f; t += .1f) Assert.That(CedarRoad.ToVillage(way[i].X + (way[i + 1].X - way[i].X) * t, way[i].Z + (way[i + 1].Z - way[i].Z) * t), Is.GreaterThan(1.1f), $"piece {i}");
            Assert.That(CedarRoad.Distance(way[0].X, way[0].Z), Is.LessThan(2f));
            Assert.That(CedarRoad.Distance(way[way.Length - 1].X, way[way.Length - 1].Z), Is.LessThan(2f));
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
