using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ChargingTests
    {
        private static readonly WeaponSpec Katana = new WeaponSpec();

        private static Fighter Make(float yieldsBelow = 0f) => new Fighter(new FighterSpec { YieldsBelow = yieldsBelow }, new WeaponSpec()) { MayLoad = true };

        private static void Advance(Fighter fighter, float seconds) { for (float t = 0f; t < seconds; t += .01f) fighter.Tick(.01f); }

        private static Fighter Loaded(BladeLine line)
        {
            Fighter fighter = Make();
            Assert.That(fighter.HoldBack(line));
            Advance(fighter, Charging.Full + .02f);
            Assert.That(fighter.IsLoaded);
            return fighter;
        }

        private static StrikeContact Burning(float damage, float pressure = 20f) => new StrikeContact(BladeLine.Right, damage, pressure, BodyZone.Torso, true, true);

        [Test]
        public void ASwordThatSleeps_HoldsNothingBack()
        {
            Fighter fighter = Make();
            fighter.MayLoad = false;
            Assert.That(fighter.HoldBack(BladeLine.Right), Is.False);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Idle));
        }

        [Test]
        public void LetGoHot_ItBurns_AndIsStrongerThanACommonCut()
        {
            Fighter fighter = Loaded(BladeLine.Left);
            fighter.LetGo();
            Assert.That(fighter.State, Is.EqualTo(CombatState.Windup));
            Advance(fighter, Katana.LoadedWindup + .03f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Strike));
            StrikeContact contact = fighter.MakeContact(BodyZone.Torso, true);
            Assert.That(contact.Burning);
            Assert.That(contact.Line, Is.EqualTo(BladeLine.Left));
            Assert.That(contact.Damage, Is.EqualTo(Katana.Damage * Charging.Damage).Within(.01f));
            Assert.That(contact.GuardPressure, Is.EqualTo(Katana.GuardPressure * Charging.Pressure).Within(.01f));
        }

        [Test]
        public void TheCutAfterIt_IsACommonOne()
        {
            Fighter fighter = Loaded(BladeLine.Left);
            fighter.LetGo();
            Advance(fighter, Katana.LoadedWindup + .25f);
            Assert.That(fighter.TryStrike(BladeLine.Right));
            Assert.That(fighter.Burns, Is.False);
        }

        [Test]
        public void LetGoTooEarly_NothingComes()
        {
            Fighter fighter = Make();
            fighter.HoldBack(BladeLine.Left);
            Advance(fighter, Charging.Meant * .6f);
            fighter.LetGo();
            Assert.That(fighter.State, Is.EqualTo(CombatState.Idle));
            Assert.That(fighter.Stamina.Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void ItHoldsBackACutThatHasNotFallen_ButNotOneThatHas()
        {
            Fighter early = Make(), late = Make();
            early.TryStrike(BladeLine.Right);
            Advance(early, .2f);
            Assert.That(early.HoldBack(early.Line));
            late.TryStrike(BladeLine.Right);
            Advance(late, Katana.Windup + .03f);
            Assert.That(late.HoldBack(late.Line), Is.False);
        }

        [Test]
        public void LetGoHalfWay_ItGoesOffByItself()
        {
            Fighter fighter = Make();
            fighter.HoldBack(BladeLine.Left);
            Advance(fighter, Charging.Full * .5f);
            fighter.LetGo();
            Assert.That(fighter.State, Is.EqualTo(CombatState.Load));
            Advance(fighter, Charging.Full * .5f + .03f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Windup));
            Assert.That(fighter.Burns);
        }

        [Test]
        public void HeStepsIn_ButNotFromAfar()
        {
            Assert.That(Charging.Step(1.2f), Is.Zero);
            Assert.That(Charging.Step(2f), Is.EqualTo(2f - Charging.Reaches).Within(1e-4f));
            Assert.That(Charging.Step(9f), Is.EqualTo(Charging.Steps));
        }

        [Test]
        public void StruckWhileHolding_HeLosesIt()
        {
            Fighter fighter = Loaded(BladeLine.Left);
            Assert.That(fighter.Receive(new StrikeContact(BladeLine.Right, 5f, 5f, BodyZone.Torso, true)), Is.EqualTo(StrikeOutcome.Hit));
            Assert.That(fighter.State, Is.EqualTo(CombatState.Stagger));
            Assert.That(fighter.IsLoaded, Is.False);
        }

        [Test]
        public void HeldForEver_BreathRunsOut()
        {
            Fighter fighter = Loaded(BladeLine.Left);
            Advance(fighter, fighter.Stamina.Max / Charging.Tires + .5f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Idle));
        }

        [Test]
        public void WithoutBreath_ItDoesNotBegin()
        {
            Fighter fighter = Make();
            fighter.Stamina.Drain(fighter.Stamina.Max - Charging.Costs + 1f);
            Assert.That(fighter.HoldBack(BladeLine.Left), Is.False);
        }

        [Test]
        public void StoppedByABlade_ItMakesHimReel()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            Advance(fighter, .5f);
            float life = fighter.Health.Current;
            Assert.That(fighter.Receive(Burning(40f)), Is.EqualTo(StrikeOutcome.Blocked));
            Assert.That(fighter.State, Is.EqualTo(CombatState.Stagger));
            Assert.That(fighter.Health.Current, Is.EqualTo(life));
        }

        [TestCase(0f)]
        [TestCase(.3f)]
        [TestCase(.4f)]
        public void WhoStillHasLife_IsNotEndedByItAlone(float yieldsBelow)
        {
            Fighter fighter = Make(yieldsBelow);
            fighter.Receive(Burning(1000f));
            Assert.That(fighter.IsOut, Is.False);
            Assert.That(fighter.Health.Fraction, Is.LessThan(yieldsBelow + .2f));
        }

        [TestCase(0f)]
        [TestCase(.3f)]
        public void NearHisEnd_ItIsHisEnd(float yieldsBelow)
        {
            Fighter fighter = Make(yieldsBelow);
            fighter.Health.Drain(fighter.Health.Max * .66f);
            fighter.Receive(Burning(60f));
            Assert.That(fighter.IsOut);
        }

        [Test]
        public void Heat_OnlyRises()
        {
            for (float t = .02f; t <= Charging.Full; t += .02f) Assert.That(Charging.Heat(t), Is.GreaterThan(Charging.Heat(t - .02f)));
            Assert.That(Charging.Heat(Charging.Full), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(Charging.Heat(9f), Is.EqualTo(1f));
        }
    }
}
