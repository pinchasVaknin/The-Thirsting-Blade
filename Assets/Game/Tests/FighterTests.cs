using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class FighterTests
    {
        private const float Up = 0f, L = -90f, R = 90f, Low = 180f, Point = float.NaN;
        private static BladeLine Line(float angle) => float.IsNaN(angle) ? BladeLine.Thrust : BladeLine.At(angle);

        private static readonly WeaponSpec Katana = new WeaponSpec();
        private static float IntoStrike => Katana.Windup + .03f;

        private static Fighter Make() => new Fighter(new FighterSpec(), new WeaponSpec());

        private static void Advance(Fighter fighter, float seconds)
        {
            for (float t = 0f; t < seconds; t += .01f) fighter.Tick(.01f);
        }

        private static Fighter Striking(BladeLine line)
        {
            Fighter fighter = Make();
            fighter.TryStrike(line);
            Advance(fighter, IntoStrike);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Strike));
            return fighter;
        }

        private static StrikeContact Contact(BladeLine line, BodyZone zone = BodyZone.Torso, bool front = true) =>
            new StrikeContact(line, 34f, 22f, zone, front);

        [Test]
        public void TryStrike_RunsThroughEveryPhaseAndReturnsToIdle()
        {
            Fighter fighter = Make();
            Assert.That(fighter.TryStrike(BladeLine.Right));
            Assert.That(fighter.State, Is.EqualTo(CombatState.Windup));
            Advance(fighter, IntoStrike);
            Assert.That(fighter.BladeIsLive);
            Advance(fighter, Katana.Strike);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Recovery));
            Advance(fighter, .45f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Idle));
        }

        [Test]
        public void TryStrike_WithoutStamina_IsRefused()
        {
            Fighter fighter = Make();
            fighter.Stamina.Drain(1000f);
            Assert.That(fighter.TryStrike(BladeLine.Left), Is.False);
        }

        [Test]
        public void TryStrike_LateInRecovery_ChainsIntoNextStrike()
        {
            Fighter fighter = Striking(BladeLine.Right);
            Advance(fighter, .45f);
            fighter.TryStrike(BladeLine.Left);
            Advance(fighter, .2f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Windup));
            Assert.That(fighter.Line, Is.EqualTo(BladeLine.Left));
        }

        [TestCase(R, L, true)]
        [TestCase(L, R, true)]
        [TestCase(Up, Up, true)]
        [TestCase(Low, Low, true)]
        [TestCase(45f, -45f, true)]
        [TestCase(45f, -80f, true)]
        [TestCase(45f, 45f, false)]
        [TestCase(R, R, false)]
        [TestCase(Point, Up, false)]
        [TestCase(Point, L, true)]
        public void Covers_MatchesTheSideTheBladeArrivesOn(float strike, float guard, bool expected)
        {
            Assert.That(BladeLines.Covers(Line(guard), Line(strike)), Is.EqualTo(expected));
        }

        [Test]
        public void Receive_WithoutGuard_WoundsAndStaggers()
        {
            Fighter fighter = Make();
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Hit));
            Assert.That(fighter.Health.Current, Is.EqualTo(66f));
            Assert.That(fighter.State, Is.EqualTo(CombatState.Stagger));
        }

        [Test]
        public void Receive_OnFreshGuard_IsParriedAndCostsNothing()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            fighter.Tick(.1f);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Parried));
            Assert.That(fighter.Health.Fraction, Is.EqualTo(1f));
            Assert.That(fighter.Stamina.Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void Receive_OnHeldGuard_IsBlockedAndCostsBalance()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            Advance(fighter, .5f);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Blocked));
            Assert.That(fighter.Balance.Current, Is.EqualTo(78f));
        }

        [Test]
        public void Receive_AfterGuardSpam_IsOnlyBlocked()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            fighter.LowerGuard();
            fighter.Tick(.05f);
            fighter.RaiseGuard(BladeLine.Left);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Blocked));
        }

        [Test]
        public void Receive_FromBehind_IgnoresGuard()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            Assert.That(fighter.Receive(Contact(BladeLine.Right, front: false)), Is.EqualTo(StrikeOutcome.Hit));
        }

        [Test]
        public void Receive_WhenBalanceRunsOut_BreaksGuardAndLeavesOpen()
        {
            Fighter fighter = Make();
            fighter.Balance.Drain(90f);
            fighter.RaiseGuard(BladeLine.Left);
            Advance(fighter, .3f);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.GuardBroken));
            Assert.That(fighter.IsOpen);
        }

        [TestCase(L, R)]
        [TestCase(R, L)]
        [TestCase(45f, -135f)]
        [TestCase(Up, Low)]
        [TestCase(Up, Point)]
        [TestCase(Point, Up)]
        public void TryStrike_WhereTheBladeEnded_FlowsAtOnceAndHitsHarder(float from, float onward)
        {
            BladeLine first = Line(from), next = Line(onward);
            Fighter fighter = Striking(first);
            float plain = fighter.MakeContact(BodyZone.Torso, true).GuardPressure;
            Advance(fighter, .22f);
            Assert.That(fighter.TryStrike(next));
            Assert.That(fighter.Flow, Is.EqualTo(1));
            Advance(fighter, .32f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Strike), "a flowing cut has a shorter windup");
            Assert.That(fighter.MakeContact(BodyZone.Torso, true).GuardPressure, Is.GreaterThan(plain));
        }

        [Test]
        public void TryStrike_OnTheWrongLineInRecovery_DoesNotFlow()
        {
            Fighter fighter = Striking(BladeLine.Left);
            Advance(fighter, .22f);
            Assert.That(fighter.TryStrike(BladeLine.Left), Is.False);
            Assert.That(fighter.Flow, Is.Zero);
        }

        [Test]
        public void Flow_IsLost_WhenTheFighterPauses()
        {
            Fighter fighter = Striking(BladeLine.Left);
            Advance(fighter, .22f);
            fighter.TryStrike(BladeLine.Right);
            Advance(fighter, 1.2f);
            fighter.TryStrike(BladeLine.Left);
            Assert.That(fighter.Flow, Is.Zero);
        }

        [Test]
        public void Receive_WhileOpen_IsDecisive_AndRestoresBalance()
        {
            Fighter fighter = Make();
            fighter.Balance.Drain(95f);
            fighter.Receive(Contact(BladeLine.Right));
            Assert.That(fighter.IsOpen);
            float before = fighter.Health.Current;
            Assert.That(fighter.Receive(new StrikeContact(BladeLine.Left, 10f, 20f, BodyZone.Torso, true)), Is.EqualTo(StrikeOutcome.Decisive));
            Assert.That(before - fighter.Health.Current, Is.EqualTo(20f).Within(.01f));
            Assert.That(fighter.IsOpen, Is.False);
            Assert.That(fighter.Balance.Fraction, Is.EqualTo(1f));
        }

        [Test]
        public void Receive_WhileCuttingIntoTheSameSpace_Clashes()
        {
            Fighter fighter = Striking(BladeLine.Left);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Clashed));
            Assert.That(fighter.Health.Fraction, Is.EqualTo(1f));
            Assert.That(fighter.FlowLine, Is.EqualTo(BladeLine.Right));
        }

        [Test]
        public void Parry_GivesAnInstantAnswerFromAnyLine()
        {
            Fighter fighter = Make();
            fighter.RaiseGuard(BladeLine.Left);
            fighter.Receive(Contact(BladeLine.Right));
            Assert.That(fighter.RiposteReady);
            fighter.TryStrike(BladeLine.Overhead);
            Assert.That(fighter.Flow, Is.EqualTo(1));
        }

        [TestCase(true, StrikeOutcome.Parried)]
        [TestCase(false, StrikeOutcome.Blocked)]
        public void ShiftingARaisedGuardInTime_ParriesOnlyForTheTrained(bool trained, StrikeOutcome expected)
        {
            var fighter = new Fighter(new FighterSpec { ShiftParry = trained }, new WeaponSpec());
            fighter.RaiseGuard(BladeLine.Left);
            Advance(fighter, .6f);
            fighter.RaiseGuard(BladeLine.Right);
            fighter.Tick(.1f);
            Assert.That(fighter.Receive(Contact(BladeLine.Left)), Is.EqualTo(expected));
        }

        [Test]
        public void TryStrike_WithALoadedBlade_IsFaster()
        {
            Fighter fighter = Make();
            fighter.TryStrike(BladeLine.Right, 1f);
            Assert.That(Katana.LoadedWindup, Is.LessThan(Katana.Windup));
            Advance(fighter, Katana.LoadedWindup + .03f);
            Assert.That(fighter.State, Is.EqualTo(CombatState.Strike));
        }

        [Test]
        public void WavingTheGuard_NeverParries()
        {
            var fighter = new Fighter(new FighterSpec { ShiftParry = true }, new WeaponSpec());
            for (int i = 0; i < 30; i++) { fighter.RaiseGuard(i % 2 == 0 ? BladeLine.Left : BladeLine.Overhead); Advance(fighter, .1f); }
            fighter.RaiseGuard(BladeLine.Left);
            Assert.That(fighter.Receive(Contact(BladeLine.Right)), Is.EqualTo(StrikeOutcome.Blocked));
        }

        [Test]
        public void Receive_EarlyInDodge_Misses()
        {
            Fighter fighter = Make();
            fighter.TryDodge();
            fighter.Tick(.1f);
            Assert.That(fighter.Receive(Contact(BladeLine.Overhead)), Is.EqualTo(StrikeOutcome.Evaded));
        }

        [Test]
        public void Receive_LethalBlow_KillsOnceAndIgnoresTheRest()
        {
            Fighter fighter = Make();
            int deaths = 0;
            fighter.Died += () => deaths++;
            for (int i = 0; i < 4; i++) fighter.Receive(Contact(BladeLine.Overhead, BodyZone.Head));
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(fighter.TryStrike(BladeLine.Left), Is.False);
        }

        [Test]
        public void OnStrikeLanded_Parried_OpensTheAttacker()
        {
            Fighter attacker = Striking(BladeLine.Right);
            attacker.OnStrikeLanded(StrikeOutcome.Parried);
            Assert.That(attacker.State, Is.EqualTo(CombatState.Stagger));
            Assert.That(attacker.BladeIsLive, Is.False);
        }

        [Test]
        public void RaiseGuard_EarlyInWindup_IsAFeint_ButNotLate()
        {
            Fighter early = Make();
            early.TryStrike(BladeLine.Right);
            Advance(early, .1f);
            Assert.That(early.RaiseGuard(BladeLine.Left));

            Fighter late = Make();
            late.TryStrike(BladeLine.Right);
            Advance(late, .38f);
            Assert.That(late.RaiseGuard(BladeLine.Left), Is.False);
        }
    }
}
