using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The first chapter goes on when it should, only then, and in the words of Docs/Story.md.</summary>
    public sealed class StoryTests
    {
        private static readonly string[] People = { "Jinbei", "Gohei", "Oyuki", "Sota", "Ume", "Tetsuzo" };

        private static BlackCloth At(Scene scene) => new BlackCloth(scene);

        private static BlackCloth AtTheClearing()
        {
            BlackCloth story = At(Scene.BoyGone);
            story.NearJubei(BlackCloth.JubeiSpeaks - .1f);
            return story;
        }

        [Test]
        public void EveryPlaceOnTheWay_IsSpokenOfOnce()
        {
            BlackCloth story = At(Scene.Path);
            Assert.That(story.Reaches("Bamboo"));
            Assert.That(story.Reaches("Bamboo"), Is.False);
            Assert.That(story.Reaches("Village"));
            Assert.That(story.Scene, Is.EqualTo(Scene.Village));
            Assert.That(story.Reaches("FirstTorii"), Is.False, "he does not think of it on the way back");
        }

        private static void RunTheErrand(BlackCloth story)
        {
            story.Talked("Ume");
            for (int i = 0; i < BlackCloth.Mugwort; i++) story.Gathers();
            story.Talked("Ume");
        }

        private static string[] ToDo(BlackCloth story)
        {
            var tasks = new List<Task>();
            Tasks.Of(story, tasks);
            return tasks.Select(task => task.Name).ToArray();
        }

        [Test]
        public void TheErrand_IsGiven_Run_AndBroughtHome()
        {
            BlackCloth story = At(Scene.Village);
            story.Gathers();
            Assert.That(story.Gathered, Is.Zero, "nobody has asked for it yet");
            story.Talked("Ume");
            for (int i = 0; i < BlackCloth.Mugwort; i++)
            {
                Assert.That(story.Errand, Is.EqualTo(Errand.Gathers));
                story.Gathers();
            }
            story.Gathers();
            Assert.That((story.Errand, story.Gathered), Is.EqualTo((Errand.Carries, BlackCloth.Mugwort)));
            story.Talked("Tetsuzo");
            story.Walks(50f, 50f);
            Assert.That(story.Scene, Is.EqualTo(Scene.Village), "she still waits for it");
            story.Talked("Ume");
            Assert.That(story.Errand, Is.EqualTo(Errand.Done));
        }

        [Test]
        public void WhoGoesToTheClearingByHimself_FindsJubei_ButNotBeforeTheErrandIsRun()
        {
            BlackCloth story = At(Scene.Village);
            story.NearJubei(3f);
            Assert.That(story.Scene, Is.EqualTo(Scene.Village));
            RunTheErrand(story);
            story.NearJubei(5f);
            Assert.That((story.Scene, story.Standoff), Is.EqualTo((Scene.Clearing, Standoff.Speaks)));
        }

        [Test]
        public void TheBoyRunsOff_WhileRenIsAwayForUme()
        {
            BlackCloth story = At(Scene.Village);
            story.Talked("Sota");
            Assert.That(story.BoyMayGo, Is.False);
            story.Talked("Ume");
            Assert.That(story.BoyMayGo);
            BlackCloth silent = At(Scene.Village);
            silent.Talked("Ume");
            Assert.That(silent.BoyMayGo, Is.False, "he has something to tell first");
            silent.Gathers();
            Assert.That(silent.BoyMayGo, "he has missed his chance");
        }

        [Test]
        public void WhatHasBeenDone_IsThereAgain_WhenTheGameGoesOn()
        {
            BlackCloth story = At(Scene.Village);
            void Leave() => story = new BlackCloth(Scene.Village, story.SoFar);
            Leave();
            Assert.That(story.Errand, Is.EqualTo(Errand.None));
            story.Talked("Jinbei"); story.Talked("Ume"); story.Gathers(); story.Gathers();
            Leave();
            Assert.That((story.Errand, story.Gathered, story.RedCloth), Is.EqualTo((Errand.Gathers, 2, true)));
            for (int i = 0; i < 3; i++) story.Gathers();
            Leave();
            Assert.That(story.Errand, Is.EqualTo(Errand.Carries));
            story.Talked("Ume");
            Leave();
            Assert.That((story.Errand, story.HasTalkedWith("Tetsuzo")), Is.EqualTo((Errand.Done, false)));
            Assert.That(new BlackCloth(Scene.Path, story.SoFar).HasTalkedWith("Ume"), Is.False, "a new story knows nothing of it");
            foreach (string broken in new[] { null, "", "x", "Village|x|Ume", "|||" }) Assert.That(new BlackCloth(Scene.Village, broken).Errand, Is.EqualTo(Errand.None));
        }

        [Test]
        public void ThereIsAlwaysSomethingToDo_AndTheRightThing()
        {
            BlackCloth story = At(Scene.Path);
            Assert.That(ToDo(story), Is.Empty);
            story.Reaches("Village");
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Ume" }));
            story.Talked("Ume");
            var tasks = new List<Task>();
            for (int i = 0; i < BlackCloth.Mugwort; i++)
            {
                Tasks.Of(story, tasks);
                Assert.That(tasks.Single().Words, Does.EndWith($"{i}/{BlackCloth.Mugwort}"));
                story.Gathers();
            }
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Bring" }));
            story.Talked("Ume");
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Tetsuzo" }));
            story.Talked("Tetsuzo");
            story.Walks(50f, 50f);
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Sota" }));
            string Place() { Tasks.Of(story, tasks); return tasks.Single().At; }
            Assert.That(Place(), Is.EqualTo("Square"), "Ume knows more");
            story.Talked("Ume");
            Assert.That(Place(), Is.EqualTo("EmptyClearing"));
            Assert.That(story.FindsTracks() && !story.FindsTracks(), "found once");
            Assert.That(Place(), Is.EqualTo("Camp"));
            Assert.That(new BlackCloth(Scene.BoyGone, story.SoFar).OnTheTrack, "found is found");
            story.NearJubei(5f);
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Jubei" }));
            story.Fight(); story.JubeiDied(); story.SwordIsQuiet();
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Free" }));
            story.FreesTheBoy();
            Assert.That(story.Scene, Is.EqualTo(Scene.Freeing), "not without the key");
            story.TakesToken(); story.FreesTheBoy();
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Ume after", "Tetsuzo after" }));
            story.Talked("Ume"); story.Talked("Tetsuzo");
            Assert.That(ToDo(story), Is.EqualTo(new[] { "Rest" }));
            BlackCloth morning = At(Scene.Morning);
            Tasks.Of(morning, tasks);
            Assert.That(tasks.Select(t => t.At), Is.EqualTo(new[] { "Camp", "RoadNorth" }), "the horse waits, but nobody has to ride");
            morning.HealsHorse();
            Tasks.Of(morning, tasks);
            Assert.That(tasks.Single().At, Is.EqualTo("RoadNorth"));
            morning.GoesNorth();
            Tasks.Of(morning, tasks);
            Assert.That(tasks.Single().At, Is.EqualTo(CedarRoad.TollGate.Name));
        }

        [TestCase("Ume", "Tetsuzo")]
        [TestCase("Tetsuzo", "Ume")]
        public void TheBoyIsGone_AfterUmeAndTetsuzo_OutOfTheirSight(string first, string second)
        {
            BlackCloth story = At(Scene.Village);
            void Meet(string who) { if (who == "Ume") RunTheErrand(story); else story.Talked(who); }
            foreach (string who in new[] { "Jinbei", "Gohei", "Oyuki", "Sota", first }) Meet(who);
            story.Walks(50f, 50f);
            Assert.That(story.Scene, Is.EqualTo(Scene.Village));
            Meet(second);
            story.Walks(2f, 50f);
            Assert.That(story.Scene, Is.EqualTo(Scene.Village), "she cannot vanish before his eyes");
            story.Walks(30f, 30f);
            Assert.That(story.Scene, Is.EqualTo(Scene.BoyGone));
            Assert.That(story.HasTalkedWith("Ume"), Is.False, "she has something new to say");
        }

        [Test]
        public void TheRedCloth_HangsFromTheTalkWithJinbei_UntilJubeiIsDead()
        {
            BlackCloth story = At(Scene.Village);
            story.Talked("Gohei");
            Assert.That(story.RedCloth, Is.False);
            foreach (string who in new[] { "Jinbei", "Tetsuzo" }) story.Talked(who);
            RunTheErrand(story);
            story.Walks(30f, 30f);
            Assert.That(story.RedCloth);
            story.NearJubei(5f);
            story.Fight();
            Assert.That(story.RedCloth);
            story.JubeiDied();
            Assert.That(story.RedCloth, Is.False);
        }

        [Test]
        public void Jubei_SpeaksFirst_AndFightsOnlyWhoComesClose()
        {
            BlackCloth story = AtTheClearing();
            Assert.That((story.Scene, story.Standoff), Is.EqualTo((Scene.Clearing, Standoff.Speaks)));
            story.NearJubei(1f);
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Speaks), "not before he has spoken");
            story.JubeiHasSpoken();
            story.NearJubei(6f);
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Waits));
            Assert.That(story.ClothOn);
            story.NearJubei(BlackCloth.JubeiDraws - .1f);
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Fights));
            Assert.That(story.ClothOn, Is.False);
        }

        [Test]
        public void WhoWalksAway_IsToldOnceMore_EachTime()
        {
            BlackCloth story = AtTheClearing();
            story.JubeiHasSpoken();
            Assert.That(story.NearJubei(12f));
            Assert.That(story.NearJubei(13f), Is.False);
            Assert.That(story.NearJubei(6f), Is.False);
            Assert.That(story.NearJubei(12f));
        }

        [Test]
        public void ACutBeforeTheTalkIsOver_IsAnAnswerToo()
        {
            BlackCloth story = AtTheClearing();
            story.Fight();
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Fights));
            story.JubeiHasSpoken();
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Fights));
        }

        [Test]
        public void WhoFalls_FindsHimWaiting_AndTheClothStaysOff()
        {
            BlackCloth story = AtTheClearing();
            story.Fight();
            story.FightBrokenOff();
            Assert.That((story.Standoff, story.ClothOn), Is.EqualTo((Standoff.Waits, false)));
            Assert.That(story.NearJubei(13f), Is.False, "he has just woken up there and turned no back on anybody");
            story.NearJubei(2f);
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Fights));
        }

        [Test]
        public void JubeiDiesOnce_AndStaysDead()
        {
            BlackCloth story = AtTheClearing();
            story.Fight();
            var scenes = new List<Scene>();
            story.Began += scenes.Add;
            story.JubeiDied();
            story.JubeiDied();
            story.FightBrokenOff();
            story.Fight();
            Assert.That(story.Standoff, Is.EqualTo(Standoff.Dead));
            story.SwordIsQuiet();
            Assert.That(scenes, Is.EqualTo(new[] { Scene.Awakening, Scene.Freeing }));
        }

        [Test]
        public void TheToken_IsTaken_OrGoesWithHim()
        {
            BlackCloth story = AtTheClearing();
            story.Fight();
            story.JubeiDied();
            story.SwordIsQuiet();
            story.FromToken(3f);
            Assert.That(story.HasToken, Is.False);
            story.FromToken(20f);
            Assert.That(story.HasToken);
        }

        [Test]
        public void HeRests_OnlyAfterUmeAndTetsuzo()
        {
            BlackCloth story = At(Scene.After);
            story.Talked("Ume");
            story.LiesDown();
            Assert.That(story.Scene, Is.EqualTo(Scene.After));
            story.Talked("Tetsuzo");
            story.LiesDown();
            Assert.That(story.Scene, Is.EqualTo(Scene.Night));
            story.WakesUp();
            Assert.That(story.Scene, Is.EqualTo(Scene.Morning));
        }

        [Test]
        public void WhoeverLeavesInTheMiddle_BeginsAgainWhereItMakesSense()
        {
            foreach (Scene scene in System.Enum.GetValues(typeof(Scene)))
            {
                Scene again = BlackCloth.Again(scene);
                Assert.That(again, Is.LessThanOrEqualTo(scene));
                Assert.That(new[] { Scene.Clearing, Scene.Awakening, Scene.Night }, Has.No.Member(again));
                Assert.That(BlackCloth.Again(again), Is.EqualTo(again));
            }
            Assert.That(At(Scene.BoyGone).RedCloth);
            Assert.That(At(Scene.After).RedCloth, Is.False);
        }

        [Test]
        public void AMenu_GoesRound_TurnsValues_AndComesBackToWhereItWas()
        {
            var menu = new Choices();
            int done = 0, value = 5;
            menu.Lay("One", new Choice("A", () => done++), new Choice("B", () => value.ToString(), by => value += by), new Choice("C", () => menu.Lay("Two", new Choice("Back", () => menu.Back()))));
            menu.Do();
            menu.Turn(1);
            Assert.That((done, value), Is.EqualTo((1, 5)), "what is only done cannot be turned");
            menu.Step(1);
            menu.Turn(-1);
            Assert.That(value, Is.EqualTo(4));
            menu.Step(-2);
            Assert.That(menu.Chosen, Is.EqualTo(2));
            menu.Do();
            Assert.That(menu.Title, Is.EqualTo("Two"));
            menu.Do();
            Assert.That((menu.Title, menu.Chosen), Is.EqualTo(("One", 2)));
            Assert.That(menu.Back(), Is.False);
            menu.Close();
            Assert.That(menu.Open, Is.False);
        }

        [Test]
        public void ADialogue_BrokenOff_GoesOnWhereItWasNotHeard()
        {
            Dialogue talk = Dialogue.Of("Ume: One\nRen: Two\nUme: Three");
            Assert.That(talk.Next().Words, Is.EqualTo("One"));
            Assert.That(talk.Next().Who, Is.EqualTo("Ren"));
            talk.BreakOff(heard: false);
            Assert.That(talk.Going, Is.False);
            Assert.That(talk.Next().Words, Is.EqualTo("Two"));
            talk.BreakOff();
            Assert.That(talk.Next().Words, Is.EqualTo("Three"));
            Assert.That(talk.Over);
            Dialogue skipped = Dialogue.Of("Ume: One\nRen: Two\nUme: Three");
            skipped.Next();
            skipped.Skip();
            Assert.That(skipped.Over);
        }

        [Test]
        public void AConversation_ShowsBothFirst_ThenWhoSpeaks_NearerWhenHeGoesOn()
        {
            var film = new Staging();
            Shot Of(string who, string words = "Words") => film.Next(new Line(who, words));
            Assert.That(new[] { Of("Ren"), Of("Ume"), Of("Ume"), Of("Ume"), Of("Ren"), Of("Ume", "... No.") },
                Is.EqualTo(new[] { Shot.Both, Shot.OverShoulder, Shot.Close, Shot.OverShoulder, Shot.OverShoulder, Shot.Close }));
        }

        [Test]
        public void WhoeverTheChapterNeeds_HasSomethingToSay()
        {
            foreach (string who in People)
            {
                Assert.That(BlackClothWords.Remark(Scene.Village, who), Is.Not.Empty, who);
                Assert.That(BlackClothWords.Talk(Scene.Village, who), Is.Not.Null, who);
            }
            foreach (Scene scene in new[] { Scene.BoyGone, Scene.After }) Assert.That(BlackClothWords.Talk(scene, "Ume"), Is.Not.Null);
            Assert.That(BlackClothWords.Talk(Scene.After, "Tetsuzo"), Is.Not.Null);
            Assert.That(BlackClothWords.Talk(Scene.After, "Jinbei"), Is.Null);
        }

        [Test]
        public void TheSwordHasHim_OnlySinceItWoke([Values] Scene scene)
        {
            Assert.That(new BlackCloth(scene).Corruption, scene > Scene.Awakening ? Is.InRange(.1f, .5f) : Is.Zero);
        }

        [Test]
        public void TheLand_IsKnownWhereHeHasBeen_AndStaysKnown()
        {
            var land = new Explored(-92f, -92f, 184f);
            Assert.That(land.Knows(0f, 0f), Is.False);
            Assert.That(land.Sees(0f, 0f, 20f));
            Assert.That(land.Sees(0f, 0f, 20f), Is.False, "nothing new here");
            Assert.That(land.Knows(18f, 0f) && land.Knows(-13f, 13f) && !land.Knows(22f, 0f) && !land.Knows(16f, 16f));
            Assert.That(land.Sees(-91f, 91f, 20f), "at the edge");
            Assert.That(land.Knows(-300f, 0f) || land.Knows(0f, 92f), Is.False);
            var again = new Explored(-92f, -92f, 184f, land.Kept);
            for (int j = 0; j < Explored.Fields; j++) for (int i = 0; i < Explored.Fields; i++) Assert.That(again[i, j], Is.EqualTo(land[i, j]));
            foreach (string broken in new[] { null, "", "???", "AAAA" }) Assert.That(new Explored(0f, 0f, 1f, broken).Knows(.5f, .5f), Is.False);
            again.Forget();
            Assert.That(again.Knows(0f, 0f), Is.False);
        }

        [Test]
        public void EveryWord_IsTheOneInTheStory()
        {
            string story = File.ReadAllText("Docs/Story.md");
            story = story.Substring(story.IndexOf("## 7. Chapter 1", System.StringComparison.Ordinal));
            var missing = new List<string>();
            void Look(string words) { if (!story.Contains(words)) missing.Add(words); }
            foreach (Scene scene in System.Enum.GetValues(typeof(Scene)))
            foreach (string who in People)
            {
                Look(BlackClothWords.Remark(scene, who));
                Dialogue talk = BlackClothWords.Talk(scene, who);
                if (talk != null) foreach (Line line in talk.Lines) Look($"**{line.Who}:** {line.Words}");
            }
            foreach (Dialogue talk in new[] { Dialogue.Of(BlackClothWords.JubeiSpeaks), Dialogue.Of(BlackClothWords.TheCageIsOpen), BlackClothWords.BringsMugwort() }) foreach (Line line in talk.Lines) Look($"**{line.Who}:** {line.Words}");
            foreach (string words in BlackClothWords.OnThePath.Values.Concat(BlackClothWords.Dream.Split('\n')).Concat(new[] { BlackClothWords.Opening, BlackClothWords.TenYearsLater, BlackClothWords.OpenTheGate, BlackClothWords.LeaveTheSword, BlackClothWords.Master, BlackClothWords.TheTracks, Find.Key.Name, Find.Key.Words, Find.Token.Name, Find.Token.Words, BlackClothWords.Title, BlackClothWords.TitleBelow, BlackClothWords.Voice, BlackClothWords.AnswerToVoice, BlackClothWords.JubeiInsists })) Look(words);
            Assert.That(missing, Is.Empty);
        }
    }
}
