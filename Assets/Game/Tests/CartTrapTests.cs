using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The overturned cart on the high road.</summary>
    public sealed class CartTrapTests
    {
        private static TrapCall Comes(CartTrap trap, float distance, float beyond, bool armed = false, bool rides = false) => trap.Tick(.1f, distance, beyond, armed, rides);

        [Test]
        public void HeCalls_ThenSaysWhatIsTheMatter_AndDoesNotRepeatItAllTheTime()
        {
            var trap = new CartTrap();
            Assert.That(Comes(trap, 60f, -60f), Is.EqualTo(TrapCall.None));
            Assert.That(Comes(trap, 35f, -35f), Is.EqualTo(TrapCall.Shouts));
            Assert.That(Comes(trap, 34f, -34f), Is.EqualTo(TrapCall.None));
            Assert.That(Comes(trap, 8f, -8f), Is.EqualTo(TrapCall.Explains));
            Assert.That(Comes(trap, 7f, -7f), Is.EqualTo(TrapCall.None));
        }

        [Test]
        public void WhoHelps_IsSurrounded_ThenAskedForTheSword_ThenAttacked()
        {
            var trap = new CartTrap();
            Assert.That(trap.MayLift);
            trap.Lifts();
            Assert.That(trap.MayLift, Is.False);
            trap.Talks();
            Assert.That(trap.Stage, Is.EqualTo(TrapStage.Talks));
            trap.Fights();
            Assert.That(trap.Stage, Is.EqualTo(TrapStage.Fights));
        }

        [Test]
        public void ADrawnSword_SpringsIt_ButNotFromAHorse()
        {
            var trap = new CartTrap();
            Comes(trap, 12f, -12f, true);
            Assert.That(trap.Sprung, Is.False);
            Comes(trap, 9f, -9f, true, true);
            Assert.That(trap.Sprung, Is.False);
            Assert.That(Comes(trap, 9f, -9f, true), Is.EqualTo(TrapCall.SeesSword));
            Assert.That(trap.Stage, Is.EqualTo(TrapStage.Fights));
        }

        [Test]
        public void WhoGoesPast_IsNotLetGo_ButWhoComesFromTheOtherSideIs()
        {
            var trap = new CartTrap();
            Assert.That(Comes(trap, 30f, 30f), Is.Not.EqualTo(TrapCall.LetsGoPast));
            Comes(trap, 4f, -2f);
            Assert.That(Comes(trap, 14f, 14f, false, true), Is.EqualTo(TrapCall.LetsGoPast));
        }

        [Test]
        public void AfterADefeat_NobodyHidesAgain()
        {
            var trap = new CartTrap();
            trap.Lifts();
            trap.Talks();
            trap.Fights();
            trap.BrokenOff();
            Assert.That(trap.Stage, Is.EqualTo(TrapStage.Waits));
            Assert.That(trap.MayLift, Is.False);
            Assert.That(Comes(trap, 5f, -5f), Is.EqualTo(TrapCall.None));
        }

        [Test]
        public void WhatBecameOfEverybody_IsKept()
        {
            var trap = new CartTrap();
            Assert.That(trap.Kept, Is.Empty);
            trap.Knows(0, Fate.Tied, true);
            trap.Knows(1, Fate.Dead, false);
            trap.Knows(2, Fate.Lies, true);
            Assert.That(trap.Knows(2, Fate.Lies, true), Is.False);
            trap.Knows(17, true, 9);
            trap.IsOver();
            CartTrap again = CartTrap.From(trap.Kept);
            Assert.That(again.Stage, Is.EqualTo(TrapStage.Over));
            Assert.That(Enumerable.Range(0, 3).Select(again.FateOf), Is.EqualTo(new[] { Fate.Tied, Fate.Dead, Fate.Lies }));
            Assert.That(Enumerable.Range(0, 3).Select(again.IsSearched), Is.EqualTo(new[] { true, false, true }));
            Assert.That((again.Coins, again.BowTaken, again.Arrows), Is.EqualTo((17, true, 9)));
            foreach (string broken in new[] { null, "", "x", "sss:1:0:0", "ttt:a:0:0" }) Assert.That(CartTrap.From(broken).Stage, Is.EqualTo(TrapStage.Waits), broken);
        }

        [Test]
        public void WhoWasLeftDead_IsDead_AndWhoWasLeftBeaten_Lives()
        {
            var one = new Fighter(new FighterSpec(), new WeaponSpec());
            int beaten = 0, died = 0;
            one.WasBeaten += () => beaten++;
            one.Died += () => died++;
            one.EndsAs(false);
            Assert.That(one.IsBeaten && one.Health.Current > 0f);
            one.EndsAs(true);
            Assert.That(one.IsDead);
            one.EndsAs(false);
            Assert.That((one.IsDead, beaten, died), Is.EqualTo((true, 1, 1)));
        }

        [Test]
        public void TheStory_KeepsItInItsSave()
        {
            var story = new BlackCloth(Scene.Morning);
            story.Cart = "tdL:17:1:9";
            story.Cart = "ttL:17:1:9";
            string kept = story.SoFar;
            Assert.That(story.Cart, Is.EqualTo("ttL:17:1:9"));
            Assert.That(kept, Does.Contain("ttL:17:1:9").And.Not.Contain("tdL"));
        }

        [Test]
        public void TheCart_GoesUpWithoutAJump_AndFallsWhenHeLetsGo()
        {
            float before = Snare.Angle(0f);
            Assert.That(before, Is.EqualTo(Snare.Pinned));
            for (float t = 0f; t < Snare.Draws; t += .02f)
            {
                float now = Snare.Angle(t);
                Assert.That(now - before, Is.InRange(-.001f, .6f), $"at {t:0.00}");
                before = now;
            }
            Assert.That(before, Is.EqualTo(Snare.Raised).Within(.01f));
            Assert.That(Snare.Falls(Snare.Raised, Snare.Lands(Snare.Raised) + .3f), Is.Zero);
            Assert.That(Snare.Lands(Snare.Raised), Is.LessThan(Snare.Flies - Snare.LetsGo), "it has fallen before the arrow is there");
        }

        [Test]
        public void BothStand_BeforeTheStringIsHeard() =>
            Assert.That(Snare.Young + Snare.Creeps + Snare.Rises, Is.LessThanOrEqualTo(Snare.Stand + .01f).And.LessThan(Snare.Draws));

        [Test]
        public void TheDemand_IsAnsweredWithNo()
        {
            Dialogue talk = RoadWords.Demand();
            var said = new System.Collections.Generic.List<Line>();
            while (!talk.Over) said.Add(talk.Next());
            Assert.That(said.Count, Is.EqualTo(6));
            Assert.That(said[4].Who, Is.EqualTo("Ren"));
            Assert.That(said[4].Words, Is.EqualTo(RoadWords.No));
        }
    }
}
