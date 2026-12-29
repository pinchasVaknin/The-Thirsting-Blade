using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class MenderTests
    {
        private static Mender Armed() { var one = new Mender(); one.Draws(); return one; }
        private static Mender Kneeling() { Mender one = Armed(); one.Strikes(); one.IsBeaten(); return one; }

        private static MenderCall Wait(Mender one, bool drawn, float distance, float seconds)
        {
            for (float t = 0f; t < seconds; t += .05f) { MenderCall call = one.Tick(.05f, drawn, distance); if (call != MenderCall.None) return call; }
            return MenderCall.None;
        }

        [Test]
        public void WhileTheSwordIsDrawn_HeOnlyWaits()
        {
            Mender one = Armed();
            Assert.AreEqual(MenderCall.None, Wait(one, true, 3f, 120f));
            Assert.AreEqual(MenderStage.Armed, one.Stage);
        }

        [Test]
        public void SwordAway_HeHasSeenNobody()
        {
            Mender one = Armed();
            Assert.AreEqual(MenderCall.Sheathed, Wait(one, false, 3f, 2f));
            Assert.AreEqual(MenderStage.Parted, one.Stage);
            Assert.IsTrue(one.MayBeSentHome);
        }

        [Test]
        public void WhoWalksOffWithTheSwordInHisHand_HasLeftHim()
        {
            Assert.AreEqual(MenderCall.LeftHim, Wait(Armed(), true, Mender.Away + 1f, 1f));
            Mender beaten = Kneeling();
            Assert.AreEqual(MenderCall.LeftHim, Wait(beaten, true, Mender.Away + 1f, 1f));
            Assert.AreEqual(MenderStage.Hurt, beaten.Stage);
        }

        [Test]
        public void OnlyABlow_BeginsTheFight()
        {
            var one = new Mender();
            Assert.IsFalse(one.Strikes(), "before the talk is over nobody is struck");
            one.Draws();
            Assert.IsTrue(one.Strikes());
            Assert.IsFalse(one.Strikes());
            one.IsBeaten();
            Assert.AreEqual(MenderStage.Kneels, one.Stage);
            Assert.IsTrue(one.MayBeKilled);
        }

        [Test]
        public void Beaten_HeIsSparedByPuttingTheSwordAway()
        {
            Mender one = Kneeling();
            Assert.AreEqual(MenderCall.None, Wait(one, true, 2f, 60f), "nothing is decided for the player");
            Assert.AreEqual(MenderCall.Sheathed, Wait(one, false, 2f, 2f));
            Assert.AreEqual(MenderStage.Hurt, one.Stage);
            one.GoesHome();
            Assert.AreEqual(MenderStage.Home, one.Stage);
            one.Dies();
            Assert.AreEqual(MenderStage.Home, one.Stage, "at home nobody finds him with a sword");
        }

        [Test]
        public void ALostFight_BeginsAgainWithoutTheTalk()
        {
            Mender one = Armed();
            one.Strikes();
            one.BrokenOff();
            Assert.AreEqual(MenderStage.Mends, one.Stage);
            Assert.IsTrue(one.Met);
            one = Kneeling();
            one.BrokenOff();
            Assert.AreEqual(MenderStage.Kneels, one.Stage, "that is over for good");
        }

        [Test]
        public void GoheiHearsOnlyOfASandalThatWasTaken()
        {
            Mender one = Kneeling();
            one.TakesSandal();
            Assert.IsFalse(one.SandalTaken, "he still lives");
            one.Dies();
            one.Tells();
            Assert.IsFalse(one.Told);
            one.TakesSandal();
            one.Tells();
            Assert.IsTrue(one.Told);
        }

        [Test]
        public void WhatIsKept_ComesBack()
        {
            Assert.AreEqual("", new Mender().Kept);
            Mender parted = Armed(), hurt = Kneeling(), home = Kneeling(), dead = Kneeling();
            Wait(parted, false, 2f, 2f);
            Wait(hurt, false, 2f, 2f);
            Wait(home, false, 2f, 2f);
            home.GoesHome();
            dead.Dies();
            dead.TakesSandal();
            foreach (Mender one in new[] { parted, hurt, home, dead })
            {
                Mender again = Mender.From(one.Kept);
                Assert.AreEqual((one.Stage, one.SandalTaken, one.Told, true), (again.Stage, again.SandalTaken, again.Told, again.Met), one.Kept);
                Assert.IsFalse(one.Kept.Contains(","));
            }
            Assert.AreEqual(MenderStage.Hurt, Mender.From(Kneeling().Kept).Stage, "whoever leaves the game while he kneels has not killed him");
            foreach (string wrong in new[] { null, "", "x00", "-00", "p", "nonsense" }) Assert.AreEqual(MenderStage.Mends, Mender.From(wrong).Stage, wrong);
        }

        [Test]
        public void TheStoryKeepsIt()
        {
            var story = new BlackCloth(Scene.Morning, "");
            Mender one = Kneeling();
            one.Dies();
            story.Daikichi = one.Kept;
            Assert.AreEqual(one.Kept, new BlackCloth(Scene.Morning, story.SoFar).Daikichi);
        }

        [Test]
        public void TheWordsAreThoseTheUserApproved()
        {
            string approved = Plain(File.ReadAllText("Docs/Daikichi.md").Replace("**", "").Replace("> ", ""));
            Dialogue[] all = { MenderWords.Meets(), MenderWords.Sheathes(), MenderWords.Spares(), MenderWords.SendsHome(), MenderWords.Leaves(), MenderWords.CameBack(), MenderWords.GoheiHears() };
            foreach (Dialogue talk in all)
                while (!talk.Over) { Line line = talk.Next(); StringAssert.Contains(Plain($"{line.Who}: {line.Words}"), approved); }
            foreach (string who in new[] { MenderWords.Sota, MenderWords.Daikichi }) StringAssert.Contains(Plain($"{who}: {MenderWords.AtHome(who)}"), approved);
            StringAssert.Contains(MenderWords.LastWords, approved);
            StringAssert.Contains(MenderWords.Beaten, approved);
        }

        private static string Plain(string text) => string.Join(" ", text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries));

        [Test]
        public void HeSitsBesideTheRoad_BetweenTheCartAndTheCamp()
        {
            RoadPlace at = CedarRoad.Mender;
            Assert.That(CedarRoad.Distance(at.X, at.Z, out float along), Is.InRange(3.5f, 7f));
            Assert.That(along - CedarRoad.Overturned.Along, Is.GreaterThan(50f));
            float x = at.X - CedarRoad.Camp.X, z = at.Z - CedarRoad.Camp.Z;
            Assert.That(System.Math.Sqrt(x * x + z * z), Is.GreaterThan(60f), "nobody in the camp hears them");
            (float right, float ahead) = CedarRoad.FromMender(at.X, at.Z);
            Assert.That(System.Math.Abs(right) + System.Math.Abs(ahead), Is.LessThan(.001f));
        }

        [Test]
        public void TheHandsHoldBeforeHeRises()
        {
            Assert.AreEqual(0f, Lending.Raised(Lending.Holds));
            Assert.AreEqual(1f, Lending.Reaches(Lending.Holds), .001f);
            Assert.AreEqual(1f, Lending.Raised(Lending.Stands), .001f);
            Assert.AreEqual(1f, Lending.Reaches(Lending.LetsGo), .001f);
        }
    }
}
