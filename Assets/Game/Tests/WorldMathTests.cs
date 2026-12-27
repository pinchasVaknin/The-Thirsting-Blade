using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class WorldMathTests
    {
        [Test]
        public void SegmentDistance_CrossingSegments_MeasuresTheGap()
        {
            float distance = BladeGeometry.SegmentDistance(new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, .5f, -1f), new Vector3(0f, .5f, 1f), out Vector3 point);
            Assert.That(distance, Is.EqualTo(.5f).Within(1e-4f));
            Assert.That(point.magnitude, Is.LessThan(1e-4f));
        }

        [Test]
        public void SegmentDistance_ToAPoint_ClampsToTheEnds()
        {
            float distance = BladeGeometry.SegmentDistance(Vector3.zero, Vector3.right, new Vector3(3f, 0f, 0f), new Vector3(3f, 0f, 0f), out Vector3 point);
            Assert.That(distance, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(point, Is.EqualTo(Vector3.right));
        }

        [TestCase(0f)] [TestCase(45f)] [TestCase(90f)] [TestCase(135f)] [TestCase(180f)]
        [TestCase(-45f)] [TestCase(-90f)] [TestCase(-135f)] [TestCase(float.NaN)]
        public void Cut_PassesThroughAnOpponentAtFightingDistance(float angle)
        {
            BladeLine line = float.IsNaN(angle) ? BladeLine.Thrust : BladeLine.At(angle);
            Vector3 low = new Vector3(0f, .95f, 1.45f), high = new Vector3(0f, 1.5f, 1.45f);
            float closest = float.MaxValue;
            for (float t = 0f; t <= 1f; t += .02f)
            {
                SwordPose pose = SwordPoses.Cut(line, t);
                Vector3 tip = pose.Guard + pose.Rotation * Vector3.forward * .72f;
                closest = Mathf.Min(closest, BladeGeometry.SegmentDistance(pose.Guard, tip, low, high, out _));
            }
            Assert.That(closest, Is.LessThan(.17f));
        }

        /// <summary>A guard stops a cut only when the blades cross: held in the plane of the cut it lets it through.</summary>
        [Test]
        public void Guard_LiesAcrossTheCutItStops([Values(0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f)] float angle)
        {
            BladeLine guard = BladeLine.At(angle);
            Vector3 blade = SwordPoses.Guard(guard, 1f).Rotation * Vector3.forward;
            var from = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
            Vector2 seen = new Vector2(blade.x, blade.y);
            Assert.That(seen.magnitude, Is.GreaterThan(.75f), "it points at the opponent");
            Assert.That(Mathf.Abs(Vector2.Dot(seen.normalized, from)), Is.LessThan(.5f), "it lies along the cut");
        }

        /// <summary>A cut from below is swept from the left to the right, in front of the body.</summary>
        [Test]
        public void LowGuard_SweepsFromLeftToRight()
        {
            SwordPose guard = SwordPoses.Guard(BladeLine.Low, 1f);
            float last = float.NegativeInfinity;
            for (int step = 0; step <= 15; step++)
            {
                SwordPose pose = SwordPoses.Sweep(guard, Mathf.Min(1f, step / 10f), Mathf.Max(0f, (step - 10) / 5f));
                Vector3 tip = pose.Guard + pose.Rotation * Vector3.forward * .72f;
                Assert.That(tip.x, Is.GreaterThan(last));
                Assert.That(tip.z, Is.GreaterThan(.4f));
                if (step == 0) Assert.That(tip.x, Is.LessThan(-.4f));
                last = tip.x;
            }
            Assert.That(last, Is.GreaterThan(.6f));
        }

        [Test]
        public void Cuts_FromTheRight_StartRightAndEndLeft()
        {
            Vector3 start = SwordPoses.Cut(BladeLine.Right, 0f).Rotation * Vector3.forward, end = SwordPoses.Cut(BladeLine.Right, 1f).Rotation * Vector3.forward;
            Assert.That(start.x, Is.GreaterThan(.3f));
            Assert.That(end.x, Is.LessThan(-.3f));
        }
    }
}
