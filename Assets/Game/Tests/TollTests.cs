using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class TollTests
    {
        [Test]
        public void TheCampAndTheShrineTogether_AreJustEnough_AndOneOfThemIsNot()
        {
            var pack = new Pack();
            var toll = new Toll();
            Assert.That(pack.Empties("camp", Toll.InCamp));
            Assert.That(pack.Empties("camp", Toll.InCamp), Is.False, "only once");
            Assert.That(toll.Pays(pack), Is.EqualTo(Toll.AtShrine));
            Assert.That((pack.Coins, toll.Passed), Is.EqualTo((Toll.InCamp, Passage.None)), "what is not enough he keeps");
            pack.Empties("shrine", Toll.AtShrine);
            Assert.That(toll.Pays(pack), Is.Zero);
            Assert.That((pack.Coins, toll.Passed), Is.EqualTo((0, Passage.Paid)));
            toll.Pays(pack);
            Assert.That(toll.Passed, Is.EqualTo(Passage.Paid));
        }

        [Test]
        public void TheLineOfTheYounger_IsHis()
        {
            Dialogue talk = TollWords.Asks();
            for (int i = 0; i < TollWords.YoungSpeaks; i++) talk.Next();
            Assert.That(talk.Next().Who, Is.EqualTo(TollWords.Young));
        }

        [Test]
        public void ThePack_IsTheSameOnAnotherDay()
        {
            var pack = new Pack();
            pack.TakeCoins(17);
            pack.TakeBow(12);
            pack.Empties("shrine", 20);
            var again = new Pack();
            again.Remember(pack.Kept);
            Assert.That((again.Coins, again.Bow, again.Arrows, again.HasEmptied("shrine"), again.HasEmptied("camp"), again.FromBefore), Is.EqualTo((37, true, 12, true, false, true)));
            foreach (string broken in new[] { null, "", "a:b", "5:1:x:", "-4:0:0:" }) { again.Remember(broken); Assert.That((again.Coins, again.FromBefore), Is.EqualTo((0, false)), broken); }
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Pack().Pays(1));
        }

        [Test]
        public void HowHeGotPast_IsKept()
        {
            Assert.That(new Toll().Kept, Is.Empty);
            var told = new Toll();
            told.Tells();
            Assert.That((Toll.From(told.Kept).Told, Toll.From(told.Kept).Passed), Is.EqualTo((true, Passage.None)));

            var sneaked = new Toll();
            Assert.That(sneaked.SneaksPast());
            Assert.That(sneaked.SneaksPast(), Is.False);
            Assert.That((Toll.From(sneaked.Kept).Passed, Toll.From(sneaked.Kept).IsOpen), Is.EqualTo((Passage.Sneaked, false)));

            var fought = new Toll();
            fought.Tells();
            fought.Falls();
            fought.Knows(0, Fate.Dead, true);
            fought.Knows(1, Fate.Tied, false);
            fought.Opens();
            Toll again = Toll.From(fought.Kept);
            Assert.That((again.Passed, again.IsOver, again.IsOpen, again.FateOf(0), again.IsSearched(0), again.FateOf(1), again.IsSearched(1)), Is.EqualTo((Passage.Fought, true, true, Fate.Dead, true, Fate.Tied, false)));
            foreach (string broken in new[] { null, "x", "p1:", "f11:zz", "f11:t" }) Assert.That(Toll.From(broken).Kept, Is.Empty, broken);
        }

        [Test]
        public void WhoIsBeatenAtTheGate_StandsBeforeAShutGateAgain_ButWhatIsPaidStaysPaid()
        {
            var toll = new Toll();
            toll.ForcesHisWay();
            toll.Opens();
            toll.BrokenOff();
            Assert.That((toll.Passed, toll.IsOpen), Is.EqualTo((Passage.None, false)));
            var pack = new Pack();
            pack.TakeCoins(Toll.Price);
            toll.Pays(pack);
            toll.Opens();
            toll.BrokenOff();
            Assert.That((toll.Passed, toll.IsOpen), Is.EqualTo((Passage.Paid, true)));
            toll.Falls();
            Assert.That(toll.Passed, Is.EqualTo(Passage.Paid), "he has paid, whatever he did then");
        }

        [Test]
        public void StoopedHeComesNearer_AndBehindABackNobodySees()
        {
            Assert.That(Watchfulness.MaySee(15f, 10f, false));
            Assert.That(Watchfulness.MaySee(15f, 10f, true), Is.False);
            Assert.That(Watchfulness.MaySee(5f, 90f, false), Is.False);
            Assert.That(Watchfulness.Hears(4f, 1.8f, false));
            Assert.That(Watchfulness.Hears(4f, 1.2f, true), Is.False);
            Assert.That(Watchfulness.Hears(10f, 4.4f, false));
            Assert.That(Watchfulness.Hears(1f, 0f, false), Is.False, "who stands still is not heard");
        }

        [Test]
        public void HeIsNoticedSoonerFromNear_AndForgottenAgain()
        {
            float Takes(float distance) { var w = new Watchfulness(); float t = 0f; while (!w.Tick(.02f, distance, true, false)) t += .02f; return t; }
            Assert.That(Takes(2f), Is.LessThan(.6f));
            Assert.That(Takes(16f), Is.GreaterThan(1f).And.LessThan(2.5f));
            var watch = new Watchfulness();
            watch.Tick(.3f, 10f, true, false);
            for (int i = 0; i < 100; i++) watch.Tick(.05f, 10f, false, false);
            Assert.That(watch.Aware, Is.Zero);
        }

        [Test]
        public void TheTwoAtTheGate_FightWithoutALeader()
        {
            var band = new Band(2, false);
            int over = 0;
            band.Over += () => over++;
            band.ManOut();
            Assert.That((band.IsOver, band.Leader), Is.EqualTo((false, LeaderOrder.Watches)));
            band.ManOut();
            Assert.That((band.IsOver, over), Is.EqualTo((true, 1)));
        }

        [Test]
        public void TheLeaderAtTheCart_KnowsHowHePassed()
        {
            foreach (Passage passed in new[] { Passage.Paid, Passage.Sneaked, Passage.Fought })
                foreach (Dialogue talk in new[] { RoadWords.Demand(passed), RoadWords.Stopped(passed) })
                {
                    var lines = new List<string>();
                    while (!talk.Over) lines.Add(talk.Next().Words);
                    int knows = lines.IndexOf(TollWords.AtTheCart(passed));
                    Assert.That(knows, Is.GreaterThan(0));
                    Assert.That(lines[knows + 1], Does.StartWith("Give me the sword"));
                }
        }

        [Test]
        public void TheTasks_GoOnBehindTheGate()
        {
            var tasks = new List<Task>();
            var story = new BlackCloth(Scene.Morning);
            story.HealsHorse();
            story.GoesNorth();
            var toll = new Toll();
            toll.Tells();
            story.Toll = toll.Kept;
            Tasks.Of(story, tasks);
            Assert.That(tasks.Select(t => t.Name), Is.EqualTo(new[] { "Toll", "Fort" }));
            toll.SneaksPast();
            story.Toll = toll.Kept;
            story = new BlackCloth(Scene.Morning, story.SoFar);
            story.GoesNorth();
            Tasks.Of(story, tasks);
            Assert.That((tasks.Single().Name, tasks.Single().At, story.Passed), Is.EqualTo(("Fort", CedarRoad.Fort.Name, Passage.Sneaked)));
        }

        [Test]
        public void ThePlacesAtTheGate_AreSeenFromTheRoad()
        {
            (float x, float z) = CedarRoad.AtGate(0f, -20f);
            Assert.That(CedarRoad.Distance(x, z, out float along), Is.LessThan(1.5f));
            Assert.That(along, Is.EqualTo(330f).Within(1.5f));
            (x, z) = CedarRoad.AtGate(CedarRoad.Breach, 3f);
            (float right, float ahead) = CedarRoad.FromGate(x, z);
            Assert.That(right, Is.EqualTo(CedarRoad.Breach).Within(.001f));
            Assert.That(ahead, Is.EqualTo(3f).Within(.001f));
            Assert.That(CedarRoad.Distance(x, z), Is.GreaterThan(20f), "not beside the road");
        }

        [Test]
        public void HandsAtWork_BeginAndEndAtEase()
        {
            Assert.That((Paying.Weight(0f), Paying.Weight(1f), Paying.Reaches(Paying.Laid)), Is.EqualTo((0f, 0f, 1f)));
            Assert.That((Praying.Weight(0f), Praying.Weight(1f), Praying.Joins(.7f), Praying.Joins(1f)), Is.EqualTo((0f, 0f, 1f, 0f)));
            Assert.That((Unbarring.Weight(1f), Unbarring.Up(1f)), Is.EqualTo((0f, 1f)));
        }
    }
}
