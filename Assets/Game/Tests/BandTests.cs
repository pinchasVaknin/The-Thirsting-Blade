using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Several against one: who fights when, who is out, who is turned to, and what an arrow does.</summary>
    public sealed class BandTests
    {
        private static readonly WeaponSpec Sword = new WeaponSpec();
        private static Fighter Bandit() => new Fighter(new FighterSpec { YieldsBelow = .3f }, Sword);
        private static StrikeContact Blow(float damage) => new StrikeContact(BladeLine.Right, damage, 10f, BodyZone.Torso, true);

        [Test]
        public void TheLeaderWatches_ShootsWhenOneIsOut_AndDrawsWhenAllAre()
        {
            var band = new Band(2);
            var orders = new List<LeaderOrder>();
            bool over = false;
            band.Ordered += orders.Add;
            band.Over += () => over = true;
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.Watches));
            band.ManOut();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.Shoots));
            band.ManOut();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.PutsBowAway));
            band.BowIsAway();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.Fights));
            Assert.That(over, Is.False);
            band.LeaderOut();
            Assert.That(over && band.IsOver);
            Assert.That(orders, Is.EqualTo(new[] { LeaderOrder.Shoots, LeaderOrder.PutsBowAway, LeaderOrder.Fights, LeaderOrder.Out }));
        }

        [Test]
        public void ALeaderWhoIsPressed_LeavesTheBow_AndTheFightIsOnlyOverWhenHisMenAreOutToo()
        {
            var band = new Band(2);
            band.LeaderPressed();
            Assert.That(band.Leader, Is.EqualTo(LeaderOrder.PutsBowAway));
            band.BowIsAway();
            band.LeaderOut();
            Assert.That(band.IsOver, Is.False);
            band.ManOut();
            band.ManOut();
            Assert.That(band.IsOver);
            band.Begin();
            Assert.That((band.Leader, band.Standing), Is.EqualTo((LeaderOrder.Watches, 2)));
        }

        [Test]
        public void WhoeverGivesUp_IsNeverKilledInTheFight_AndNoLongerActs()
        {
            foreach (float damage in new[] { 71f, 400f })
            {
                Fighter man = Bandit();
                bool beaten = false, died = false;
                man.WasBeaten += () => beaten = true;
                man.Died += () => died = true;
                man.Receive(Blow(damage));
                Assert.That(man.IsBeaten && beaten && !died && !man.Health.IsEmpty, $"{damage}");
                Assert.That(man.TryStrike(BladeLine.Left), Is.False);
                Assert.That(man.RaiseGuard(BladeLine.Left), Is.False);
                Assert.That(man.TryDodge(), Is.False);
                for (int i = 0; i < 3000; i++) man.Tick(.02f);
                Assert.That(man.IsBeaten, "he does not get up again");
            }
        }

        [Test]
        public void TheNextBlow_KillsABeatenMan()
        {
            Fighter man = Bandit();
            man.Receive(Blow(80f));
            bool died = false;
            man.Died += () => died = true;
            Assert.That(man.Receive(Blow(1f)), Is.EqualTo(StrikeOutcome.Hit));
            Assert.That(man.IsDead && died);
            man.Revive();
            Assert.That(man.CanAct);
        }

        [Test]
        public void WhoeverDoesNotGiveUp_FightsToTheDeath()
        {
            var man = new Fighter(new FighterSpec(), Sword);
            man.Receive(Blow(99f));
            Assert.That(man.IsOut, Is.False);
            man.Receive(Blow(20f));
            Assert.That(man.IsDead);
        }

        [Test]
        public void SomebodyThrownAgainstHim_SpoilsHisCut()
        {
            Fighter man = Bandit();
            man.TryStrike(BladeLine.Right);
            man.Jostle();
            Assert.That(man.State, Is.EqualTo(CombatState.Stagger));
            Assert.That(man.IsOpen, Is.False);
        }

        [Test]
        public void AnArrow_Wounds_ButNotWhoeverIsJustDodging_AndTurningItAsideCostsBreath()
        {
            Fighter man = Bandit();
            Assert.That(man.Pierce(16f, BodyZone.Torso), Is.EqualTo(StrikeOutcome.Hit));
            Assert.That(man.Health.Current, Is.EqualTo(84f).Within(.01f));
            var other = new Fighter(new FighterSpec(), Sword);
            other.TryDodge();
            Assert.That(other.Pierce(16f, BodyZone.Torso), Is.EqualTo(StrikeOutcome.Evaded));
            var third = new Fighter(new FighterSpec(), Sword);
            third.TurnAside();
            Assert.That(third.Stamina.Current, Is.EqualTo(88f).Within(.01f));
            Assert.That(third.Balance.Fraction, Is.EqualTo(1f));
            for (int i = 0; i < 9; i++) third.TurnAside();
            Assert.That(third.Balance.Fraction, Is.LessThan(1f), "out of breath he staggers");
        }

        // ------------------------------------------------ among several
        [Test]
        public void AComradeInTheWay_HoldsBackTheBlade()
        {
            var sight = new Crowd(0f, 0f, 0f, 3f, 180f);
            sight.Comrade(.1f, 1.5f);
            Assert.That(sight.See().Blocked);
            var clear = new Crowd(0f, 0f, 0f, 3f, 180f);
            clear.Comrade(0f, 6f); // on the other side of him
            Assert.That(clear.See().Blocked, Is.False);
            Assert.That(clear.See().WayRound, Is.Zero, "they stand well");
        }

        [Test]
        public void TwoBesideEachOther_GoRoundDifferentWays()
        {
            // The opponent stands at 0,3 and looks at them. One a little to the right of the other.
            var right = new Crowd(.8f, 0f, 0f, 3f, 180f);
            right.Comrade(-.8f, 0f);
            var left = new Crowd(-.8f, 0f, 0f, 3f, 180f);
            left.Comrade(.8f, 0f);
            Assert.That(right.See().WayRound, Is.EqualTo(1f));
            Assert.That(left.See().WayRound, Is.EqualTo(-1f));
        }

        [Test]
        public void ABack_IsSeen()
        {
            Assert.That(new Crowd(0f, 0f, 0f, 3f, 180f).See().Faced);
            Assert.That(new Crowd(0f, 0f, 0f, 3f, 0f).See().Faced, Is.False);
        }

        [Test]
        public void ABack_IsStruckAtSooner_AndNobodyCutsThroughAComrade()
        {
            float First(DuelSight sight)
            {
                float sum = 0f;
                for (int seed = 0; seed < 20; seed++)
                {
                    var brain = new DuelBrain(new DuelStyle { MinPause = 2f, MaxPause = 3f, Opportunism = 5f }, seed);
                    Fighter self = Bandit(), foe = new Fighter(new FighterSpec(), Sword);
                    float t = 0f;
                    while (t < 6f && !brain.Tick(.02f, self, foe, sight).Strike.HasValue) t += .02f;
                    sum += t;
                }
                return sum / 20f;
            }
            float front = First(new DuelSight { Distance = 2f, Faced = true, Room = 4f }), back = First(new DuelSight { Distance = 2f, Faced = false, Room = 4f });
            Assert.That(back, Is.LessThan(front * .5f), $"{back:0.0} s, {front:0.0} s");
            Assert.That(First(new DuelSight { Distance = 2f, Faced = true, Blocked = true, Room = 1f }), Is.GreaterThan(5.9f));
        }

        // ------------------------------------------------ to whom he turns
        [Test]
        public void HeTurnsToWhoeverStrikes_AndOtherwiseStaysWithTheOneHeHas()
        {
            var attention = new Attention();
            int Choose(bool secondStrikes) 
            {
                attention.Hand(.02f, 0f, false);
                attention.Begin();
                attention.Consider(0, 2.6f, 0f, true, false, false);
                attention.Consider(1, 2.4f, 80f, false, secondStrikes, false);
                return attention.Decide(0);
            }
            Assert.That(Choose(false), Is.Zero);
            Assert.That(Choose(true), Is.EqualTo(1));
        }

        [Test]
        public void AHardPull_TurnsHimToWhoeverStandsThere_AndMovingTheGuardDoesNot()
        {
            int After(float perFrame, int frames)
            {
                var attention = new Attention();
                int current = 0;
                for (int i = 0; i < frames; i++)
                {
                    attention.Hand(.0166f, perFrame, false);
                    attention.Begin();
                    attention.Consider(0, 2.5f, current == 0 ? 0f : -70f, current == 0, false, false);
                    attention.Consider(1, 5f, current == 0 ? 70f : 0f, current == 1, false, true);
                    current = attention.Decide(current);
                }
                return current;
            }
            Assert.That(After(2.1f, 9), Is.EqualTo(1), "pulled to the right");
            Assert.That(After(-2.1f, 9), Is.Zero, "nobody stands there");
            Assert.That(After(.55f, 15), Is.Zero, "the guard carried over");
        }

        // ------------------------------------------------ the bow
        [Test]
        public void HeShootsOnlyWhenTheWayIsFree_AndOnlyAsManyAsHeHas()
        {
            var bow = new Archery(3);
            int shots = 0, creaks = 0;
            bow.Looses += () => shots++;
            bow.Bends += () => creaks++;
            for (float t = 0f; t < 12f; t += .02f) bow.Tick(.02f, false);
            Assert.That(shots, Is.Zero);
            Assert.That(creaks, Is.GreaterThan(1), "he lets it down and draws again");
            for (float t = 0f; t < 30f; t += .02f) bow.Tick(.02f, true);
            Assert.That(shots, Is.EqualTo(3));
            Assert.That(bow.Drawn, Is.Zero);
        }

        [Test]
        public void TheBowMovesWithoutLeaps()
        {
            var bow = new Archery(5);
            float reach = bow.Reaches, raised = bow.Raised;
            for (float t = 0f; t < 14f; t += .01f)
            {
                bow.Tick(.01f, true);
                Assert.That(System.Math.Abs(bow.Reaches - reach), Is.LessThan(.06f), $"the hand at {t:0.00} s");
                Assert.That(System.Math.Abs(bow.Raised - raised), Is.LessThan(.06f), $"the bow at {t:0.00} s");
                (reach, raised) = (bow.Reaches, bow.Raised);
            }
        }

        [Test]
        public void AnArrow_ComesDownOnItsMark()
        {
            const float far = 12f;
            float time = far / ArrowFlight.Speed, high = ArrowFlight.Lift(far) * time - .5f * ArrowFlight.Falls * time * time;
            Assert.That(high, Is.EqualTo(0f).Within(.01f));
        }

        [Test]
        public void TheRope_GoesRoundThreeTimes_BeforeTheKnot()
        {
            var work = new Tying();
            var said = new List<string>();
            work.Round += n => said.Add($"{n}");
            work.Tight += () => said.Add("tight");
            work.Begin();
            for (int i = 0; i < 400; i++) work.Tick(.02f, true);
            Assert.That(said, Is.EqualTo(new[] { "1", "2", "3", "tight" }));
            Assert.That(Tying.Weight(0f), Is.Zero);
            Assert.That(Tying.Weight(1f), Is.Zero);
        }

        [Test]
        public void ThePack_HoldsWhatFitsIn()
        {
            var pack = new Pack();
            pack.TakeBow(12);
            pack.TakeBow(20);
            pack.TakeCoins(30);
            Assert.That((pack.Bow, pack.Arrows, pack.Coins), Is.EqualTo((true, Pack.Quiver, 30)));
        }
    }
}
