using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class LessonTests
    {
        private static Lesson At(LessonStep step)
        {
            var lesson = new Lesson();
            while (lesson.Step != step) { Do(lesson); lesson.Tick(Lesson.Rests + .01f); }
            return lesson;
        }

        /// <summary>Does what is asked for until it is learned.</summary>
        private static void Do(Lesson lesson)
        {
            for (int i = 0; !lesson.Resting && i < 9; i++)
                switch (lesson.Step)
                {
                    case LessonStep.Hold: for (int k = 0; k < 9; k++) lesson.Held(BladeLine.At(i * 90f), 1f, .02f); break;
                    case LessonStep.Above: lesson.Landed(BladeLine.At(12f), 0); break;
                    case LessonStep.Across: lesson.Landed(BladeLine.At(i % 2 == 0 ? 80f : -100f), 0); break;
                    case LessonStep.Thrust: lesson.Landed(BladeLine.Thrust, 0); break;
                    case LessonStep.Flow: lesson.Landed(BladeLine.At(180f * i), 1); break;
                    case LessonStep.PullBack: lesson.PulledBack(); break;
                    case LessonStep.Guard: lesson.Stopped(); break;
                    case LessonStep.Dodge: lesson.Avoided(); break;
                }
        }

        [Test]
        public void WhoDoesWhatIsAsked_LearnsEverythingInOrder()
        {
            var lesson = new Lesson();
            foreach (LessonStep step in Enum.GetValues(typeof(LessonStep)))
            {
                Assert.That(lesson.Step, Is.EqualTo(step));
                Assert.That(LessonWords.Title(step), Is.Not.Empty);
                Assert.That(LessonWords.How(step), Is.Not.Empty);
                if (step == LessonStep.Learned) break;
                Do(lesson);
                Assert.That(lesson.Resting && lesson.Count == lesson.Needed, $"{step}");
                lesson.Tick(Lesson.Rests + .01f);
            }
            Assert.That(lesson.IsOver);
            lesson.Tick(9f);
            Assert.That(lesson.IsOver, "it stays there");
        }

        [Test]
        public void TheSword_MustBeHeldOnEverySide_AndABitStill()
        {
            var lesson = new Lesson();
            for (int i = 0; i < 50; i++) lesson.Held(BladeLine.Overhead, 1f, .02f);
            Assert.That(lesson.Count, Is.EqualTo(1), "one side counts once");
            for (int i = 0; i < 50; i++) lesson.Held(BladeLine.Right, .3f, .02f);
            Assert.That(lesson.Count, Is.EqualTo(1), "not far enough out");
            for (int i = 0; i < 50; i++) lesson.Held(BladeLine.At(i * 90f), 1f, .02f);
            Assert.That(lesson.Count, Is.EqualTo(1), "waving about is not holding");
        }

        [Test]
        public void ACut_CountsOnlyFromTheSideThatIsAskedFor()
        {
            Lesson lesson = At(LessonStep.Above);
            lesson.Landed(BladeLine.Right, 0);
            lesson.Landed(BladeLine.Thrust, 0);
            Assert.That(lesson.Count, Is.Zero);
            lesson = At(LessonStep.Across);
            lesson.Landed(BladeLine.Right, 0);
            lesson.Landed(BladeLine.Right, 0);
            Assert.That(lesson.Count, Is.EqualTo(1), "the other side is wanted too");
            lesson = At(LessonStep.Flow);
            lesson.Landed(BladeLine.Left, 0);
            Assert.That(lesson.Count, Is.Zero, "nothing flowed");
        }

        [Test]
        public void WhatIsDoneTooEarly_DoesNotCount()
        {
            Lesson lesson = At(LessonStep.Thrust);
            lesson.PulledBack();
            lesson.Stopped();
            lesson.Avoided();
            Assert.That(lesson.Count, Is.Zero);
            Do(lesson);
            lesson.Landed(BladeLine.Thrust, 0);
            Assert.That(lesson.Count, Is.EqualTo(lesson.Needed), "nothing is added while it rests");
        }

        [Test]
        public void TheStrawMan_StrikesOnlyWhenThatIsLearned()
        {
            foreach (LessonStep step in Enum.GetValues(typeof(LessonStep)))
                Assert.That(At(step).WantsBlows, Is.EqualTo(step >= LessonStep.Guard), $"{step}");
        }

        [Test]
        public void TheHandle_GoesRoundWithoutLeaping_AndNeverBack()
        {
            float was = 0f, speed = 0f;
            for (float t = 0f; t <= 1f; t += .002f)
            {
                float round = Winding.Round(t), now = (round - was) / .002f;
                Assert.That(round, Is.GreaterThanOrEqualTo(was - 1e-4f), $"back at {t:0.000}");
                Assert.That(Math.Abs(now - speed), Is.LessThan(.35f), $"a leap at {t:0.000}");
                (was, speed) = (round, now);
            }
            Assert.That(was, Is.EqualTo(Winding.Rounds).Within(.001f));
            Assert.That(Winding.Weight(Winding.Turns), Is.EqualTo(1f).Within(.001f), "the hand is on it before it turns");
            Assert.That(Winding.Round(Winding.Turned), Is.EqualTo(Winding.Rounds).Within(.001f), "and until it stands still");
        }
    }
}
