using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class ArrowWarningTests
    {
        [Test]
        public void TheMark_GoesWhiteYellowRed_AndLeavesTimeToAct()
        {
            var bow = new Archery(1);
            var said = new List<Threat>();
            float white = -1f, red = -1f, shot = -1f;
            float t = 0f;
            bow.Looses += () => shot = t;
            for (; t < 6f; t += .01f)
            {
                bow.Tick(.01f, true);
                Threat now = ArrowWarning.Of(bow.Drawn);
                if (said.Count == 0 || said[said.Count - 1] != now) said.Add(now);
                if (now == Threat.Drawing && white < 0f) white = t;
                if (now == Threat.Full && red < 0f) red = t;
            }
            Assert.That(said, Is.EqualTo(new[] { Threat.None, Threat.Drawing, Threat.Half, Threat.Full, Threat.None }));
            Assert.That(shot - white, Is.EqualTo(1.5f).Within(.1f));
            Assert.That(shot - red, Is.InRange(.4f, .7f));
        }

        [TestCase(90f, 1f)]
        [TestCase(-90f, -1f)]
        public void ABowAtHisSide_IsShownAtThatSide(float degrees, float side)
        {
            (float x, float y) = ArrowWarning.Edge(degrees);
            Assert.That(x * side, Is.GreaterThan(.9f));
            Assert.That(y, Is.InRange(-.4f, 0f));
        }

        [Test]
        public void ABowBehindHim_IsShownBelow_AndTheMarkNeverLeaps()
        {
            Assert.That(ArrowWarning.Edge(180f).Y, Is.EqualTo(-1f).Within(.001f));
            (float X, float Y) before = ArrowWarning.Edge(1f);
            for (float d = 2f; d < 359f; d++)
            {
                (float X, float Y) now = ArrowWarning.Edge(d > 180f ? d - 360f : d);
                Assert.That(System.Math.Abs(now.X - before.X) + System.Math.Abs(now.Y - before.Y), Is.LessThan(.05f), $"{d} degrees");
                before = now;
            }
        }

        [Test]
        public void TimeRunsSlowly_OnlyForAnArrowThatHits_FromNear_AndIsSeen()
        {
            Assert.That(new LastMoment().Begins(0f, 5f, .1f, 20f), Is.True);
            Assert.That(new LastMoment().Begins(0f, 9f, .1f, 20f), Is.False, "far away");
            Assert.That(new LastMoment().Begins(0f, 5f, .6f, 20f), Is.False, "it goes past");
            Assert.That(new LastMoment().Begins(0f, 5f, .1f, 100f), Is.True, "from the side");
            Assert.That(new LastMoment().Begins(0f, 5f, .1f, 130f), Is.False, "from behind");
        }

        [Test]
        public void AfterOneSuchMoment_ThereIsNoneForAWhile()
        {
            var moment = new LastMoment();
            Assert.That(moment.Begins(5f, 5f, .1f, 0f), Is.True);
            moment.Ends(5.3f);
            Assert.That(moment.Begins(5.2f + LastMoment.Cooldown, 5f, .1f, 0f), Is.False);
            Assert.That(moment.Begins(5.4f + LastMoment.Cooldown, 5f, .1f, 0f), Is.True);
        }

        [Test]
        public void TheMoment_IsLongEnoughToAct_AndShort() =>
            Assert.That(LastMoment.Near / ArrowFlight.Speed / LastMoment.Pace, Is.InRange(.6f, .9f));
    }
}
