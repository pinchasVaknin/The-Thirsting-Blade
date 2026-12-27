using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class HumanJointsTests
    {
        // An elbow of the right arm: the upper arm runs along x, folding brings the forearm forward.
        private static readonly JointRange Elbow = new JointRange(0, -88f, 88f, -150f, 0f, -4f, 4f);

        [TestCase(-90f, -90f)]
        [TestCase(-149f, -149f)]
        [TestCase(-170f, -150f)]
        [TestCase(0f, 0f)]
        [TestCase(25f, 0f)]
        public void Elbow_StopsWhenFoldedAndNeverOpensPastStraight(float asked, float allowed)
        {
            Quaternion held = Elbow.Clamp(Quaternion.Euler(0f, asked, 0f), out float excess);
            Assert.That(Quaternion.Angle(held, Quaternion.Euler(0f, allowed, 0f)), Is.LessThan(.1f));
            Assert.That(excess, Is.EqualTo(Mathf.Abs(asked - allowed)).Within(.1f));
        }

        [Test]
        public void Forearm_TurnsOnlySoFar()
        {
            Quaternion held = Elbow.Clamp(Quaternion.Euler(0f, -60f, 0f) * Quaternion.Euler(130f, 0f, 0f), out _);
            Assert.That(Quaternion.Angle(held, Quaternion.Euler(0f, -60f, 0f) * Quaternion.Euler(88f, 0f, 0f)), Is.LessThan(.1f));
        }

        [Test]
        public void LeftSide_IsTheMirrorOfTheRight()
        {
            Elbow.Mirrored().Clamp(Quaternion.Euler(0f, 120f, 0f), out float folded);
            Elbow.Mirrored().Clamp(Quaternion.Euler(0f, -40f, 0f), out float broken);
            Assert.That(folded, Is.LessThan(.01f));
            Assert.That(broken, Is.GreaterThan(30f));
        }
    }
}
