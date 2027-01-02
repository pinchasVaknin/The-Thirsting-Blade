using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class GarrisonTests
    {
        private static FortCall Next(Garrison fort, bool noticed = true, bool armed = false, bool atGate = false, float seconds = .1f)
        {
            for (float t = 0f; t < seconds; t += .05f) { FortCall call = fort.Tick(.05f, noticed, armed, atGate); if (call != FortCall.None) return call; }
            return FortCall.None;
        }

        [Test]
        public void WhoComesInPeace_IsGreetedOnce_AndLeftAlone()
        {
            var fort = new Garrison();
            Assert.That(Next(fort, false, false, true), Is.EqualTo(FortCall.None), "nobody has seen him");
            Assert.That(Next(fort, true, false, true), Is.EqualTo(FortCall.LetsHimIn));
            Assert.That(Next(fort, true, false, true, 30f), Is.EqualTo(FortCall.None));
            Assert.That(fort.Hostile, Is.False);
        }

        [Test]
        public void ADrawnSword_IsSpokenOfOnce()
        {
            var fort = new Garrison();
            Assert.That(Next(fort, false, true, false, 20f), Is.EqualTo(FortCall.None), "what nobody sees nobody minds");
            Assert.That(Next(fort, true, true), Is.EqualTo(FortCall.PutItAway));
            Assert.That(Next(fort), Is.EqualTo(FortCall.Good));
            Assert.That(Next(fort, true, true), Is.EqualTo(FortCall.PutItAway));
            Assert.That(Next(fort, true, true, false, Garrison.Patience - .3f), Is.EqualTo(FortCall.None));
            Assert.That(Next(fort, true, true, false, 1f), Is.EqualTo(FortCall.Attacks));
            Assert.That(Next(fort), Is.EqualTo(FortCall.Attacks), "putting it away is too late now");
        }

        [Test]
        public void OnlyBlood_IsNotForgotten()
        {
            var fort = new Garrison();
            fort.Broken();
            fort.Calms();
            Assert.That(fort.Hostile, Is.False);
            fort.Falls(Garrison.Round, false);
            fort.Calms();
            Assert.That(fort.Hostile, Is.False, "nobody knows who it was");
            fort.Falls(Garrison.Gate, true);
            fort.Calms();
            Assert.That(fort.Hostile, Is.True);
        }

        [Test]
        public void WhatBecameOfThem_IsRemembered()
        {
            var fort = new Garrison();
            Assert.That(fort.Kept, Is.Empty);
            Next(fort, true, false, true);
            fort.Falls(Garrison.Yard, true);
            fort.Knows(Garrison.Yard, 0, Fate.Tied, true);
            fort.Knows(Garrison.Yard, 1, Fate.Dead, false);
            fort.Knows(Garrison.Yard, 2, Fate.Lies, false);
            fort.Knows(true);
            Assert.That(fort.Kept, Is.EqualTo("111::Tdl:"));
            var story = new BlackCloth(Scene.Morning);
            story.Fort = fort.Kept;
            Garrison again = Garrison.From(new BlackCloth(Scene.Morning, story.SoFar).Fort);
            Assert.That((again.HasBeenLetIn, again.Hostile, again.BowTaken, again.IsOver(Garrison.Gate), again.IsOver(Garrison.Yard)), Is.EqualTo((true, true, true, false, true)));
            Assert.That((again.Of(Garrison.Yard).FateOf(1), again.Of(Garrison.Yard).IsSearched(0)), Is.EqualTo((Fate.Dead, true)));
            foreach (string broken in new[] { null, "", "1:::", "11x" }) Assert.That(Garrison.From(broken).Kept, Is.Empty);
        }

        [Test]
        public void EverybodyInTheFort_HasSomethingToSay()
        {
            foreach (string who in FortWords.Everybody)
            {
                Assert.That(CedarWords.Knows(who));
                Assert.That(CedarWords.Talk(who), Is.Not.Null);
                Assert.That(CedarWords.Remark(who), Is.Not.Empty);
            }
        }
    }
}
