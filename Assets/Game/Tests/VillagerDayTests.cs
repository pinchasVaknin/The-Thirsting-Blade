using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class VillagerDayTests
    {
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
        public void AConversation_SaysEverything_ThenGoodbye_AndCanStartAgain()
        {
            var talk = new Conversation("Hello", new[] { "One", "Two" }, "Bye");
            Assert.That(new[] { talk.Next(), talk.Next() }, Is.EqualTo(new[] { "One", "Two" }));
            Assert.That(talk.Going);
            Assert.That(talk.Next(), Is.EqualTo("Bye"));
            Assert.That(talk.Going, Is.False);
            Assert.That(talk.Next(), Is.EqualTo("One"));
        }

        [Test]
        public void WhoWalksAway_HearsTheNextThingLater()
        {
            var talk = new Conversation("Hello", new[] { "One", "Two" }, "Bye");
            talk.Next();
            talk.BreakOff();
            Assert.That(talk.Going, Is.False);
            Assert.That(talk.Next(), Is.EqualTo("Two"));
        }
    }
}
