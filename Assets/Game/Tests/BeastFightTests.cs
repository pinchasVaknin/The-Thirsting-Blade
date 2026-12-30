using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class BeastFightTests
    {
        private const float Dt = .02f;
        private static readonly BeastStyle Wolf = new BeastStyle { Reaches = 1.1f, Stops = .9f, LeapsFrom = 2.7f, LeapsTo = 3.9f, Circles = 3.4f, ShortestPause = 1f, LongestPause = 2f, Aims = 20f };

        private static int Attacks(BeastStyle style, float distance, float off, bool rides, float seconds = 60f)
        {
            var will = new BeastWill(style, 5);
            int n = 0;
            for (float t = 0f; t < seconds; t += Dt) if (will.Tick(Dt, distance, off, rides) is BeastWish.Strikes or BeastWish.Leaps) n++;
            return n;
        }

        [Test]
        public void ItBites_OnlyWhomItReachesAndLooksAt_AndPausesBetween()
        {
            Assert.That(Attacks(Wolf, 1f, 5f, false), Is.InRange(28, 62));
            Assert.That(Attacks(Wolf, 1f, 60f, false), Is.Zero, "it looks elsewhere");
            Assert.That(Attacks(Wolf, 6f, 0f, false), Is.Zero, "too far");
            Assert.That(Attacks(Wolf, 3.2f, 0f, false), Is.GreaterThan(0), "it leaps");
        }

        [Test]
        public void AWoundedWolf_DrawsBack_TakesARun_AndLeaps()
        {
            var will = new BeastWill(Wolf, 5);
            will.IsHurt();
            Assert.That(will.Tick(Dt, 1.2f, 0f, false), Is.EqualTo(BeastWish.Backs));
            will.Tick(Dt, BeastWill.BacksTo + .1f, 180f, false);
            Assert.That(will.Tick(Dt, 6f, 120f, false), Is.EqualTo(BeastWish.Charges));
            Assert.That(will.Tick(Dt, 3.5f, 5f, false), Is.EqualTo(BeastWish.Leaps));
            Assert.That(will.Tick(Dt, 3.5f, 5f, false), Is.EqualTo(BeastWish.Circles), "then it rests");
        }

        [Test]
        public void AWoundedBear_StaysWhereItIs()
        {
            BeastStyle bear = Wolf;
            (bear.LeapsFrom, bear.LeapsTo, bear.Circles) = (0f, 0f, 0f);
            var will = new BeastWill(bear, 5);
            will.IsHurt();
            Assert.That(will.Tick(Dt, 1.2f, 0f, false), Is.EqualTo(BeastWish.Waits));
        }

        [Test]
        public void TheEye_IsShut_OnlyUnderTheHand()
        {
            Assert.That(LastService.IsShut(LastService.Lays), Is.False);
            Assert.That(LastService.IsShut(LastService.Shut));
            Assert.That(LastService.Strokes(LastService.Lays), Is.Zero);
            Assert.That(LastService.Weight(0f) + LastService.Weight(1f), Is.Zero, "he begins and ends standing");
        }

        [Test]
        public void ARider_IsOutOfReach() => Assert.That(Attacks(Wolf, 1f, 0f, true), Is.Zero);

        [Test]
        public void ItComesNearer_WhenItsPauseIsOver()
        {
            var will = new BeastWill(Wolf, 5);
            Assert.That(will.Tick(Dt, 6f, 0f, false), Is.EqualTo(BeastWish.Circles));
            Assert.That(will.Tick(3f, 6f, 0f, false), Is.EqualTo(BeastWish.Closes));
        }

        [Test]
        public void TheHunter_DiesWhenNobodyHelps()
        {
            var hunt = new BearHunt();
            Assert.That(hunt.Tick(100f, 80f), Is.False, "nothing happens before Ren sees it");
            float t = 0f;
            while (!hunt.Tick(Dt, 25f)) { t += Dt; Assert.That(t, Is.LessThan(60f)); }
            Assert.That(t, Is.EqualTo(BearHunt.Lives).Within(.1f));
            Assert.That(hunt.Kept, Is.EqualTo("L"));
            hunt.BearDies();
            Assert.That(hunt.Kept, Is.EqualTo("LD"), "revenge does not bring him back");
        }

        [Test]
        public void WhoComesNear_OrShoots_SavesHim()
        {
            var hunt = new BearHunt();
            hunt.Tick(Dt, 30f);
            hunt.BearIsHurt();
            Assert.That(hunt.OnRen);
            Assert.That(hunt.Tick(60f, 20f), Is.False, "it is busy with Ren");
            hunt.Tick(Dt, BearHunt.LetsGo + 1f);
            Assert.That(hunt.OnRen, Is.False, "he ran away");
            hunt.Tick(Dt, 5f);
            Assert.That(hunt.OnRen);
            hunt.BearDies();
            Assert.That(hunt.Kept, Is.EqualTo("SD"));
            BearHunt again = BearHunt.From(hunt.Kept);
            Assert.That((again.Stage, again.BearIsDead), Is.EqualTo((HuntStage.Saved, true)));
        }

        [Test]
        public void BeatenByTheBear_RenMayTryAgain_ButTheDeadStayDead()
        {
            var hunt = new BearHunt();
            hunt.Tick(10f, 5f);
            hunt.Again();
            Assert.That((hunt.Stage, hunt.Left), Is.EqualTo((HuntStage.Before, BearHunt.Lives)));
            BearHunt lost = BearHunt.From("L");
            lost.Again();
            Assert.That(lost.Stage, Is.EqualTo(HuntStage.Lost));
        }

        [Test]
        public void Wolves_WarnFirst_ThenCome_AndBreakOff()
        {
            var pack = new WolfPack();
            pack.Tick(100f, 3, 3, false);
            Assert.That(pack.Mood, Is.EqualTo(PackMood.Rests));
            pack.Tick(50f, 3, 3, false);
            Assert.That(pack.Mood, Is.EqualTo(PackMood.Warns));
            pack.Tick(20f, 3, 3, false);
            Assert.That(pack.Mood, Is.EqualTo(PackMood.Hunts));
            pack.Tick(80f, 3, 3, false);
            Assert.That(pack.Mood, Is.EqualTo(PackMood.Rests), "he got away");
            pack.Tick(50f, 3, 3, true);
            Assert.That(pack.Mood, Is.EqualTo(PackMood.Hunts), "shot at from afar");
            pack.Tick(10f, 1, 3, false);
            Assert.That(pack.IsOver);
            Assert.That(WolfPack.From(pack.Kept).IsOver);
        }

        [Test]
        public void OnlyWhoFollowsTheTracks_FindsTheHunter()
        {
            RoadPlace bear = CedarRoad.Bear, hut = CedarRoad.Hunter;
            float Far(float x, float z) => (float)System.Math.Sqrt((x - bear.X) * (x - bear.X) + (z - bear.Z) * (z - bear.Z));
            Assert.That(CedarRoad.Distance(bear.X, bear.Z, out _), Is.GreaterThan(BearHunt.Seen + 15f), "neither seen nor heard from the road");
            Assert.That(Far(hut.X, hut.Z), Is.GreaterThan(BearHunt.Seen + 15f), "nor from his hut");
            foreach (RoadPlace other in CedarRoad.Places) Assert.That(Far(other.X, other.Z), Is.GreaterThan(BearHunt.Seen + other.Wide), other.Name);
            (float X, float Z) begin = CedarRoad.OnTracks(0f), end = CedarRoad.OnTracks(1f), joins = CedarRoad.OnTracks(CedarRoad.BearFollows);
            Assert.That(System.Math.Sqrt((begin.X - hut.X) * (begin.X - hut.X) + (begin.Z - hut.Z) * (begin.Z - hut.Z)), Is.LessThan(11.0), "they begin behind the hut");
            Assert.That(Far(end.X, end.Z), Is.LessThan(8f));
            Assert.That(Far(joins.X, joins.Z), Is.GreaterThan(BearHunt.Seen), "he sees the bear's tracks before the bear");
        }

        [Test]
        public void BearAndWolves_StandAloneOnTheRoad()
        {
            foreach (RoadPlace other in CedarRoad.Places) Assert.That(System.Math.Abs(CedarRoad.Wolves.Along - other.Along), Is.GreaterThan(90f), other.Name);
            Assert.That(CedarRoad.Wolves.Along - CedarRoad.Ruin.Along, Is.GreaterThan(WolfPack.Howls));
            Assert.That(System.Math.Abs(CedarRoad.Wolves.Along - CedarRoad.Bear.Along), Is.GreaterThan(200f), "two different fights");
        }
    }
}
