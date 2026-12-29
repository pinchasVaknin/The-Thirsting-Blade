using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The overturned cart on the high road.</summary>
    public sealed class CartTrapTests
    {
        private static TrapCall Comes(CartTrap trap, float distance, float beyond, float aside = 0f) => trap.Tick(.1f, distance, beyond, aside);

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
        public void WhoStaysNear_WalksRound_OrTurnsBack_IsLeftAlone()
        {
            var trap = new CartTrap();
            for (int round = 0; round < 40; round++)
                for (float a = 0f; a < 6.28f; a += .1f)
                {
                    float far = 2f + round % 20;
                    Comes(trap, far, -far * (float)System.Math.Cos(a), far * (float)System.Math.Abs(System.Math.Sin(a)));
                }
            for (float back = 0f; back < 100f; back += .5f) Comes(trap, back, -back);
            Assert.That(trap.Sprung, Is.False);
            Assert.That(trap.MayLift);
        }

        [Test]
        public void WhoGoesOnWithoutHelping_IsCalledOnce_ThenStopped_FromEitherSide([Values(-1f, 1f)] float from)
        {
            var trap = new CartTrap();
            int called = 0;
            TrapCall last = TrapCall.None;
            float at = 50f;
            for (; at > -80f && !trap.Sprung; at -= .2f)
            {
                last = Comes(trap, System.Math.Abs(at), at * from);
                if (last == TrapCall.CallsAfter) called++;
            }
            Assert.That(last, Is.EqualTo(TrapCall.LetsGoPast));
            Assert.That(at, Is.EqualTo(-CartTrap.Past).Within(.6f));
            Assert.That(called, Is.EqualTo(1));
            Assert.That(trap.Stage, Is.EqualTo(TrapStage.Talks));
        }

        [Test]
        public void WhoGoesRoundThroughTheWood_IsStoppedWhereHeComesBackToTheRoad()
        {
            var trap = new CartTrap();
            Comes(trap, 38f, -30f, 25f);
            for (float at = -30f; at < 70f; at += .5f) Assert.That(Comes(trap, 30f + System.Math.Abs(at), at, 30f), Is.Not.EqualTo(TrapCall.LetsGoPast));
            Assert.That(Comes(trap, 72f, 71f, 5f), Is.EqualTo(TrapCall.LetsGoPast));
        }

        [Test]
        public void WhoWentAway_MayComeFromTheOtherSide()
        {
            var trap = new CartTrap();
            Comes(trap, 30f, -30f);
            Comes(trap, 65f, -65f);
            Assert.That(Comes(trap, 35f, 35f), Is.Not.EqualTo(TrapCall.LetsGoPast));
            Assert.That(trap.Sprung, Is.False);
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
            Assert.That(Snare.Young + Snare.Creeps + Snare.Rises, Is.LessThanOrEqualTo(Snare.Stand + .01f).And.LessThan(Snare.Leader));

        [Test]
        public void TheCut_IsNeverStill_WhenTheArrowComes()
        {
            Assert.That(Snare.Cut(0f), Is.EqualTo(-1f));
            Assert.That(Snare.Cut(Snare.Flies), Is.EqualTo(0f).Within(.001f));
            float before = (Snare.Cut(Snare.Flies) - Snare.Cut(Snare.Flies - .004f)) / .004f, after = (Snare.Cut(Snare.Flies + .004f) - Snare.Cut(Snare.Flies)) / .004f;
            Assert.That(before, Is.GreaterThan(8f));
            Assert.That(after, Is.EqualTo(before).Within(1.2f), "no jump in speed");
        }

        [Test]
        public void TheDemand_IsAnsweredWithNo()
        {
            Dialogue talk = RoadWords.Demand();
            var said = new System.Collections.Generic.List<Line>();
            while (!talk.Over) said.Add(talk.Next());
            Assert.That(said.Count, Is.EqualTo(6));
            Dialogue stopped = RoadWords.Stopped();
            Assert.That(stopped.Next().Who, Is.EqualTo(RoadWords.Leader));
            Assert.That(said[4].Who, Is.EqualTo("Ren"));
            Assert.That(said[4].Words, Is.EqualTo(RoadWords.No));
        }
    }
}
