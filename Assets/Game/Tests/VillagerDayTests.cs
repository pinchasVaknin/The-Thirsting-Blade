using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class VillagerDayTests
    {
        [Test]
        public void WhoIsSentFor_GoesAtOnce_WhateverTheyWereAbout([Values(DayState.Walking, DayState.Settling, DayState.Busy, DayState.Rising)] DayState about)
        {
            Place[] places = { new Place(Activity.Tea), new Place(Activity.Rest), new Place(Activity.Stand) };
            var day = new VillagerDay(places, 3, 0, 2);
            for (int i = 0; i < 20000 && !(day.State == about && day.Index == 1); i++) day.Tick(.05f, day.State == DayState.Walking && about != DayState.Walking, false);
            Assert.That((day.State, day.Index), Is.EqualTo((about, 1)));
            day.Send(2);
            for (int i = 0; i < 60; i++) day.Tick(.05f, false, false); // three seconds: up from the seat, no more
            Assert.That((day.State, day.Index), Is.EqualTo((DayState.Walking, 2)));
            Assert.That(places[1].IsFreeFor(null), "nobody keeps the place they were on the way to");
        }

        [Test]
        public void WhoIsTalkedWith_LeavesTheWork_AndTakesItUpAgain_OnlyWhereItIs()
        {
            var day = new VillagerDay(new[] { new Place(Activity.Field), new Place(Activity.Tea) }, 3) { Attends = true };
            for (int i = 0; i < 40; i++) day.Tick(.05f, false, true);
            Assert.That((day.State, day.Settled), Is.EqualTo((DayState.Busy, 0f)));
            day.Attends = false;
            for (int i = 0; i < 20; i++) day.Tick(.05f, false, false);
            Assert.That(day.Settled, Is.Zero, "still turned to whoever talked");
            day.Tick(.05f, true, false);
            for (int i = 0; i < 30; i++) day.Tick(.05f, false, false);
            Assert.That((day.State, day.Settled), Is.EqualTo((DayState.Busy, 1f)));
        }

        [Test]
        public void WhoSits_StaysSeated_WhileTheyTalk()
        {
            var day = new VillagerDay(new[] { new Place(Activity.Tea) }, 3) { Attends = true };
            for (int i = 0; i < 40; i++) day.Tick(.05f, false, true);
            Assert.That(day.Settled, Is.EqualTo(1f));
        }

        private static Place[] Places(params Activity[] what) => what.Select(a => new Place(a)).ToArray();

        private static void Run(VillagerDay day, float seconds, bool arrived = true, bool held = false)
        {
            for (float t = 0f; t < seconds; t += .1f) day.Tick(.1f, arrived, held);
        }

        [Test]
        public void ADay_GoesRoundAllItsPlaces()
        {
            var day = new VillagerDay(Places(Activity.Field, Activity.Tea, Activity.Sleep), 3);
            var seen = new System.Collections.Generic.HashSet<Activity>();
            for (int i = 0; i < 6000; i++) { day.Tick(.1f, true, false); if (day.State == DayState.Busy) seen.Add(day.Activity); }
            Assert.That(seen, Is.EquivalentTo(new[] { Activity.Field, Activity.Tea, Activity.Sleep }));
        }

        [Test]
        public void NobodyWalksWhileStillSitting()
        {
            var day = new VillagerDay(Places(Activity.Tea, Activity.Field), 1);
            for (int i = 0; i < 3000; i++)
            {
                day.Tick(.1f, true, false);
                if (day.State == DayState.Walking) Assert.That(day.Settled, Is.Zero);
                if (day.State == DayState.Busy) Assert.That(day.Settled, Is.EqualTo(1f));
            }
        }

        [Test]
        public void TwoPeople_NeverShareAPlace()
        {
            Place[] places = Places(Activity.Sleep, Activity.Tea, Activity.Field);
            var a = new VillagerDay(places, 1);
            var b = new VillagerDay(places, 2);
            for (int i = 0; i < 9000; i++)
            {
                a.Tick(.1f, true, false);
                b.Tick(.1f, true, false);
                Assert.That(a.Index, Is.Not.EqualTo(b.Index));
            }
        }

        [Test]
        public void WhoIsTalkedTo_StaysWhereTheyAre()
        {
            var day = new VillagerDay(Places(Activity.Rest, Activity.Field), 1);
            Run(day, 500f, held: true);
            Assert.That(day.State, Is.EqualTo(DayState.Busy));
            Assert.That(day.Activity, Is.EqualTo(Activity.Rest));
        }

        [Test]
        public void ABarredWay_LeadsToAnotherPlace()
        {
            var day = new VillagerDay(Places(Activity.Rest, Activity.Field, Activity.Tea), 1);
            while (day.State != DayState.Walking) day.Tick(.1f, false, false);
            Assert.That(day.Activity, Is.EqualTo(Activity.Field));
            day.GiveUp();
            Assert.That(day.Activity, Is.EqualTo(Activity.Tea));
        }

        [Test]
        public void WithOnePlace_TheMerchantStays()
        {
            var day = new VillagerDay(Places(Activity.Sell), 1);
            Run(day, 1000f);
            Assert.That(day.State, Is.EqualTo(DayState.Busy));
        }

        [Test]
        public void AStranger_IsStoppedForOnce_UntilTheyComeAgain()
        {
            var mind = new Curiosity();
            mind.Tick(.1f, 5f);
            Assert.That(mind.Looks && !mind.Stops, "looks from afar, walks on");
            mind.Tick(.1f, 2f);
            Assert.That(mind.Stops && mind.JustMet);
            for (int i = 0; i < 40; i++) mind.Tick(.1f, 2f);
            Assert.That(mind.Stops, Is.False, "goes on");
            Assert.That(mind.Looks);
            mind.Tick(.1f, 20f);
            Assert.That(mind.Looks, Is.False);
            mind.Tick(.1f, 2f);
            Assert.That(mind.JustMet);
        }

        [Test]
        public void WhomTheStorySends_GoesThere_AndStaysUntilLetGo()
        {
            var day = new VillagerDay(Places(Activity.Rest, Activity.Field, Activity.Stand), 1, 0, 2);
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 6000; i++) { day.Tick(.1f, true, false); seen.Add(day.Index); }
            Assert.That(seen, Is.EquivalentTo(new[] { 0, 1 }), "nobody goes to a place of the story by himself");
            day.Send(2);
            Run(day, 30f);
            Assert.That(day.Index, Is.EqualTo(2));
            Run(day, 900f);
            Assert.That(day.Index, Is.EqualTo(2));
            day.LetGo();
            Run(day, 60f);
            Assert.That(day.Index, Is.LessThan(2));
        }

        [Test]
        public void WhoIsPutSomewhere_IsThereAtOnce_AndLeavesTheOldPlaceFree()
        {
            Place[] places = Places(Activity.Tea, Activity.Stand);
            var day = new VillagerDay(places, 1, 0, 1);
            day.PutAt(1);
            Assert.That((day.Index, day.State, day.Settled), Is.EqualTo((1, DayState.Busy, 1f)));
            Assert.That(places[0].IsFreeFor(this));
        }

        [Test]
        public void ARemark_WaitsUntilTheOthersAreSilent_ButNotForWhoHasGone()
        {
            var mind = new Curiosity();
            mind.Tick(.1f, 2f);
            mind.Tick(.1f, 2f);
            Assert.That(mind.WantsToRemark);
            mind.HasRemarked();
            mind.Tick(.1f, 2f);
            Assert.That(mind.WantsToRemark, Is.False);
            mind.Tick(.1f, 20f);
            mind.Tick(.1f, 2f);
            Assert.That(mind.WantsToRemark);
            mind.Tick(.1f, 9f);
            Assert.That(mind.WantsToRemark, Is.False);
        }

        [Test]
        public void TheWary_StopFurtherAway()
        {
            var mind = new Curiosity { Wary = true };
            mind.Tick(.1f, 4f);
            Assert.That(mind.JustMet);
        }
    }
}
