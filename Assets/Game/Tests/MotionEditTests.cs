using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class MotionEditTests
    {
        private static float At(MotionEdit edit, float frame, bool loops = false)
        {
            var total = new float[Movements.Channels];
            edit.AddTo(total, frame, 1f, loops);
            return total[0];
        }

        private static MotionEdit With(params (float frame, float value, int spread)[] keys)
        {
            var edit = new MotionEdit { length = 30f };
            foreach ((float frame, float value, int spread) in keys)
            {
                MotionKey key = edit.MakeKey(frame, false);
                key.values[0] = value;
                key.spread = spread;
            }
            return edit;
        }

        [Test]
        public void Correction_IsWholeAtItsFrame_AndFadesToBothSides()
        {
            MotionEdit edit = With((10f, 20f, 4));
            Assert.That(At(edit, 10f), Is.EqualTo(20f));
            Assert.That(At(edit, 12f), Is.InRange(5f, 19f));
            Assert.That(At(edit, 12f), Is.EqualTo(At(edit, 8f)).Within(.001f));
            Assert.That(At(edit, 15f), Is.EqualTo(0f));
        }

        [Test]
        public void NeighbouringCorrections_RunIntoEachOther()
        {
            MotionEdit edit = With((10f, 20f, 6), (16f, 10f, 6));
            Assert.That(At(edit, 13f), Is.EqualTo(15f).Within(.001f));
            Assert.That(At(edit, 16f), Is.EqualTo(10f));
        }

        [Test]
        public void Correction_NeverJumps([Values(false, true)] bool loops)
        {
            MotionEdit edit = With((3f, 30f, 6), (9f, -20f, 2), (25f, 10f, 5));
            for (float f = 0f; f < 29.9f; f += .1f) Assert.That(System.Math.Abs(At(edit, f + .1f, loops) - At(edit, f, loops)), Is.LessThan(2.2f), $"frame {f}");
            if (loops) Assert.That(At(edit, 29.99f, true), Is.EqualTo(At(edit, 0f, true)).Within(.2f));
        }

        [Test]
        public void Everywhere_HoldsForTheWholeMovement()
        {
            MotionEdit edit = With((10f, 20f, MotionEdit.Everywhere));
            Assert.That(At(edit, 0f), Is.EqualTo(20f));
            Assert.That(At(edit, 29f), Is.EqualTo(20f));
        }

        [Test]
        public void NewKey_ChangesNothingByItself()
        {
            MotionEdit edit = With((10f, 20f, 6));
            float before = At(edit, 13f);
            edit.MakeKey(13f, false);
            Assert.That(At(edit, 13f), Is.EqualTo(before));
        }

        [Test]
        public void DeletedFrames_AreSkipped()
        {
            var edit = new MotionEdit { length = 10f };
            edit.Delete(4);
            edit.Delete(4); // original frames 4 and 5 are gone
            Assert.That(edit.PlayedFrames, Is.EqualTo(8));
            Assert.That(edit.Advance(3f, 1f, false), Is.EqualTo(6f).Within(.001f));
            Assert.That(edit.Advance(6f, 1f, false), Is.EqualTo(7f).Within(.001f));
        }

        [Test]
        public void AddedFrame_LiesHalfWay_AndTakesTime()
        {
            var edit = new MotionEdit { length = 10f };
            edit.Insert(2, false);
            Assert.That(edit.PlayedFrames, Is.EqualTo(11));
            Assert.That(edit.SourceOf(3), Is.EqualTo(2.5f));
            float at = 0f;
            for (int i = 0; i < 11; i++) at = edit.Advance(at, 1f, false);
            Assert.That(at, Is.EqualTo(10f).Within(.001f));
        }

        [Test]
        public void Loop_ComesRound_WithItsFirstFrameDeleted()
        {
            var edit = new MotionEdit { length = 10f };
            edit.Delete(0);
            float at = 1f;
            for (int i = 0; i < 9; i++) at = edit.Advance(at, 1f, true);
            Assert.That(at, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void TheLastFrame_CannotBeDeleted()
        {
            var edit = new MotionEdit { length = 1f };
            Assert.That(edit.Delete(0), Is.False);
        }

        [TestCase(0f, Movement.GuardAbove, Movement.GuardUpperRight, 0f)]
        [TestCase(67.5f, Movement.GuardUpperRight, Movement.GuardRight, .5f)]
        [TestCase(-22.5f, Movement.GuardUpperLeft, Movement.GuardAbove, .5f)]
        public void AnyAngle_LiesBetweenTwoKnownSides(float angle, Movement a, Movement b, float t)
        {
            Movements.Between(angle, Movement.GuardAbove, out Movement first, out Movement second, out float share);
            Assert.That((first, second), Is.EqualTo((a, b)));
            Assert.That(share, Is.EqualTo(t).Within(.001f));
        }
    }
}
