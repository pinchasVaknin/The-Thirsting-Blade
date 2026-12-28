using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class KickTests
    {
        private const float Dt = 1f / 60f;

        private static Fighter Man(FighterSpec spec = null) => new Fighter(spec ?? new FighterSpec(), new WeaponSpec());

        private static void Pass(Fighter fighter, float seconds) { for (float t = 0f; t < seconds; t += Dt) fighter.Tick(Dt); }

        [Test]
        public void CostsBreath_AndLandsOnlyWhileTheFootIsOut()
        {
            Fighter me = Man();
            float before = me.Stamina.Current;
            Assert.That(me.TryKick());
            Assert.That(me.Stamina.Current, Is.LessThan(before - 20f));
            Assert.That(me.FootIsLive, Is.False);
            Pass(me, .25f);
            Assert.That(me.FootIsLive);
            me.KickLanded();
            Assert.That(me.FootIsLive, Is.False, "once only");
        }

        [Test]
        public void MissedKick_LeavesHimOpenForLonger()
        {
            Fighter hit = Man(), missed = Man();
            hit.TryKick(); missed.TryKick();
            Pass(hit, .25f); hit.KickLanded();
            Pass(missed, .25f);
            Pass(hit, .6f); Pass(missed, .6f);
            Assert.That(hit.CanAct);
            Assert.That(missed.CanAct, Is.False);
            Pass(missed, .4f);
            Assert.That(missed.CanAct);
        }

        [Test]
        public void NoGuardStopsIt_AndACutBeingDrawnBackIsLost()
        {
            Fighter guards = Man(), cuts = Man();
            guards.RaiseGuard(BladeLine.Right);
            cuts.TryStrike(BladeLine.Right);
            foreach (Fighter one in new[] { guards, cuts })
            {
                float life = one.Health.Current;
                Assert.That(one.ReceiveKick(), Is.EqualTo(StrikeOutcome.Hit));
                Assert.That(one.State, Is.EqualTo(CombatState.Stagger));
                Assert.That(one.Health.Current, Is.EqualTo(life), "a kick is no wound");
                Pass(one, 1.4f);
                Assert.That(one.CanAct, Is.False, "time for the other one");
            }
        }

        [Test]
        public void DoesNothing_ToWhoDodges_OrIsOut_AndNobodyKicksInTheMiddleOfACut()
        {
            Fighter dodges = Man(), beaten = Man(new FighterSpec { YieldsBelow = .9f }), cuts = Man();
            dodges.TryDodge();
            Assert.That(dodges.ReceiveKick(), Is.EqualTo(StrikeOutcome.Evaded));
            beaten.Pierce(50f, BodyZone.Torso);
            Assert.That(beaten.IsBeaten);
            Assert.That(beaten.ReceiveKick(), Is.EqualTo(StrikeOutcome.Ignored));
            cuts.TryStrike(BladeLine.Right);
            Assert.That(cuts.TryKick(), Is.False);
        }

        [Test]
        public void WhoKicks_CanBeCut()
        {
            Fighter me = Man();
            me.RaiseGuard(BladeLine.Right);
            me.TryKick();
            Assert.That(me.Receive(new StrikeContact(BladeLine.Left, 10f, 10f, BodyZone.Torso, true)), Is.EqualTo(StrikeOutcome.Hit));
        }

        [Test]
        public void TheLegGoesUp_Out_AndDown_WithoutAJump()
        {
            float lift = 0f, reach = 0f, most = 0f, hop = 0f;
            for (float t = 0f; t <= Kicking.Length + Dt; t += Dt)
            {
                Assert.That(System.Math.Abs(Kicking.Lifted(t) - lift), Is.LessThan(.2f));
                Assert.That(System.Math.Abs(Kicking.Reaches(t) - reach), Is.LessThan(.27f));
                (lift, reach) = (Kicking.Lifted(t), Kicking.Reaches(t));
                Assert.That(System.Math.Abs(Kicking.Hop(t) - hop), Is.LessThan(.2f));
                hop = Kicking.Hop(t);
                most = System.Math.Max(most, reach);
            }
            Assert.That(most, Is.GreaterThan(.95f));
            Assert.That(lift + reach + hop, Is.LessThan(.01f));
            Assert.That(Kicking.Hop(Kicking.From + .06f), Is.GreaterThan(.8f), "it lands while he is in the air");
        }
    }
}
