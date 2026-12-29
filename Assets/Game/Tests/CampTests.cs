using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The camp of the bandits: who is warned, who is attacked, and what is remembered.</summary>
    public sealed class CampTests
    {
        private static CampCall Next(Encampment camp, float distance, bool noticed = true, bool armed = false, float seconds = .1f)
        {
            for (float t = 0f; t < seconds; t += .05f) { CampCall call = camp.Tick(.05f, distance, noticed, armed); if (call != CampCall.None) return call; }
            return CampCall.None;
        }

        [Test]
        public void WhoIsNotNoticed_GoesWhereHeLikes()
        {
            var camp = new Encampment();
            foreach (float at in new[] { 25f, 16f, 8f, 1f }) Assert.That(Next(camp, at, false, true, 5f), Is.EqualTo(CampCall.None));
        }

        [Test]
        public void HeIsToldOnce_AndMayGo()
        {
            var camp = new Encampment();
            Assert.That(Next(camp, 22f), Is.EqualTo(CampCall.Warns));
            for (float at = 22f; at < Encampment.Outer; at += .06f) Assert.That(camp.Tick(.05f, at, true, false), Is.EqualTo(CampCall.None), "he is on his way");
            Assert.That(Next(camp, Encampment.Outer + 1f), Is.EqualTo(CampCall.LetsGo));
            Assert.That(Next(camp, 22f), Is.EqualTo(CampCall.Warns), "another time he is told again");
        }

        [Test]
        public void WhoStays_ComesNearer_OrDraws_IsAttacked()
        {
            foreach ((float to, bool armed) in new[] { (20f, false), (Encampment.Inner - 1f, false), (24f, true) })
            {
                var camp = new Encampment();
                Assert.That(Next(camp, 20f), Is.EqualTo(CampCall.Warns));
                Assert.That(Next(camp, to, true, armed, Encampment.Patience + 1f), Is.EqualTo(CampCall.Attacks));
            }
            Assert.That(Next(new Encampment(), 5f), Is.EqualTo(CampCall.Attacks), "nobody is warned who is in it already");
            Assert.That(Next(new Encampment(), 20f, true, true), Is.EqualTo(CampCall.Attacks), "nor who has drawn");
        }

        [Test]
        public void WhatBecameOfThem_IsRemembered()
        {
            var camp = new Encampment();
            Assert.That(camp.Kept, Is.Empty);
            camp.Falls();
            camp.Knows(0, Fate.Tied, true);
            camp.Knows(1, Fate.Lies, false);
            camp.Knows(2, Fate.Dead, false);
            camp.Knows(true);
            Assert.That(camp.Kept, Is.EqualTo("Tld:1"));
            Assert.That(camp.Kept, Does.Not.Contain(","));
            var story = new BlackCloth(Scene.Morning);
            story.Camp = camp.Kept;
            Encampment again = Encampment.From(new BlackCloth(Scene.Morning, story.SoFar).Camp);
            Assert.That((again.IsOver, again.BowTaken, again.FateOf(0), again.IsSearched(0), again.FateOf(2)), Is.EqualTo((true, true, Fate.Tied, true, Fate.Dead)));
            Assert.That(Next(again, 3f), Is.EqualTo(CampCall.None));
            foreach (string broken in new[] { null, "", "Tl:1", "Txd:0", "sld:1" }) Assert.That(Encampment.From(broken).IsOver, Is.False);
        }

        [Test]
        public void TheArcherOnThePost_ShootsAtOnce()
        {
            var band = new Band(2, true, true);
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.Watches));
            band.Attacks();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.Shoots));
            band.ManOut();
            band.ManOut();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.PutsBowAway));
            var quiet = new Band(2, true, true);
            quiet.LeaderOut();
            quiet.Attacks();
            Assert.That(quiet.Leader, Is.EqualTo(LeaderOrder.Out));
            var road = new Band(2);
            road.Attacks();
            Assert.That(road.Leader, Is.EqualTo(LeaderOrder.Watches));
        }

        [Test]
        public void TheCamp_LiesBesideTheRoad_OutOfSightOfTheMen()
        {
            (float x, float z) = CedarRoad.AtCamp(8.5f, 5f);
            Assert.That(CedarRoad.Distance(x, z), Is.GreaterThan(Watchfulness.Sees * Watchfulness.FromAbove), "the archer lets people pass");
            (float right, float ahead) = CedarRoad.FromCamp(x, z);
            Assert.That((Math.Round(right, 3), Math.Round(ahead, 3)), Is.EqualTo((8.5, 5.0)));
            (x, z) = CedarRoad.AtCamp(0f, 1f);
            Assert.That(CedarRoad.Distance(x, z), Is.LessThan(CedarRoad.Distance(CedarRoad.Camp.X, CedarRoad.Camp.Z)), "ahead is the road");
        }
    }
}
