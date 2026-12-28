using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class HorseTests
    {
        private const float Dt = 1f / 60f;

        private static HorseGait Going(float speed, float seconds = 6f, float turn = 0f)
        {
            var gait = new HorseGait(new HorsePaces());
            float now = 0f;
            for (float t = 0f; t < seconds; t += Dt) gait.Tick(now = Mathf.MoveTowards(now, speed, 3f * Dt), turn, false, Dt);
            return gait;
        }

        /// <summary>The order in which the hooves land in the strides that follow.</summary>
        private static List<int> Landings(HorseGait gait, float speed, int count)
        {
            var order = new List<int>();
            var down = Enumerable.Range(0, 4).Select(gait.Down).ToArray();
            for (int i = 0; i < 2000 && order.Count < count; i++)
            {
                gait.Tick(speed, 0f, false, .002f);
                for (int leg = 0; leg < 4; leg++) { if (gait.Down(leg) && !down[leg]) order.Add(leg); down[leg] = gait.Down(leg); }
            }
            return order;
        }

        private static (int most, int fewest) Carrying(HorseGait gait, float speed)
        {
            int most = 0, fewest = 4;
            for (int i = 0; i < 1000; i++) { gait.Tick(speed, 0f, false, .002f); int n = Enumerable.Range(0, 4).Count(gait.Down); most = Mathf.Max(most, n); fewest = Mathf.Min(fewest, n); }
            return (most, fewest);
        }

        [Test]
        public void Walk_HasFourBeats_HindThenForeOfTheSameSide()
        {
            HorseGait gait = Going(1.6f);
            Assert.That(gait.Pace, Is.EqualTo(HorsePace.Walk));
            List<int> order = Landings(gait, 1.6f, 9);
            for (int i = 0; i + 1 < order.Count; i++) Assert.That(order[i + 1], Is.EqualTo((order[i] + 1) % 4), string.Join(",", order));
            Assert.That(Carrying(gait, 1.6f).fewest, Is.GreaterThanOrEqualTo(2), "a walking horse is never in the air");
        }

        [Test]
        public void Trot_MovesDiagonalPairsTogether_AndLeavesTheGround()
        {
            HorseGait gait = Going(3.4f);
            Assert.That(gait.Pace, Is.EqualTo(HorsePace.Trot));
            float Apart(int a, int b) => Mathf.Abs(Mathf.DeltaAngle(gait.At(a) * 360f, gait.At(b) * 360f)) / 360f;
            Assert.That(Apart(HorseGait.HindLeft, HorseGait.ForeRight), Is.LessThan(.01f));
            Assert.That(Apart(HorseGait.HindRight, HorseGait.ForeLeft), Is.LessThan(.01f));
            Assert.That(Apart(HorseGait.HindLeft, HorseGait.HindRight), Is.EqualTo(.5f).Within(.01f));
            Assert.That(Carrying(gait, 3.4f), Is.EqualTo((2, 0)));
        }

        [TestCase(1f)] [TestCase(-1f)]
        public void Gallop_HindLegsThenForeLegs_InnerLegLast_ThenAMomentInTheAir(float side)
        {
            HorseGait gait = Going(9f, 8f, side * .3f);
            Assert.That(gait.Pace, Is.EqualTo(HorsePace.Gallop));
            List<int> order = Landings(gait, 9f, 9);
            int first = side > 0f ? HorseGait.HindLeft : HorseGait.HindRight, start = order.IndexOf(first);
            int[] wanted = side > 0f ? new[] { 0, 2, 1, 3 } : new[] { 2, 0, 3, 1 };
            Assert.That(order.Skip(start).Take(4), Is.EqualTo(wanted), string.Join(",", order));
            Assert.That(Carrying(gait, 9f).fewest, Is.EqualTo(0));
        }

        [Test]
        public void StridesGrowWithSpeed_AndNeverLeapBetweenPaces()
        {
            HorseGait gait = new HorseGait(new HorsePaces());
            float last = 0f, rate = 0f;
            for (float t = 0f, speed = 0f; speed < 9f; t += Dt, speed += 1.2f * Dt)
            {
                gait.Tick(speed, 0f, false, Dt);
                if (last > 0f) { Assert.That(gait.Stride - last, Is.InRange(-.02f, .05f), $"at {speed:0.0}"); Assert.That(Mathf.Abs(gait.Rate - rate), Is.LessThan(.05f), $"at {speed:0.0}"); }
                if (gait.Pace != HorsePace.Stand) (last, rate) = (gait.Stride, gait.Rate);
            }
            Assert.That(gait.Stride, Is.InRange(3.8f, 4.8f));
            Assert.That(gait.Rate, Is.InRange(1.8f, 2.4f));
        }

        /// <summary>Whatever the pace does, a leg goes on through its round: it never goes back and never leaps.</summary>
        [Test]
        public void ChangingPace_NoLegGoesBackOrLeaps()
        {
            var gait = new HorseGait(new HorsePaces());
            float speed = 0f;
            var was = new float[4];
            float[] wishes = { 1.6f, 9f, 3.4f, 1.6f, 0f, 9f, 0f };
            for (int i = 0; i < wishes.Length * 240; i++)
            {
                speed = Mathf.MoveTowards(speed, wishes[i / 240], 3f * Dt);
                bool stood = gait.Pace == HorsePace.Stand;
                gait.Tick(speed, i % 700 < 350 ? .3f : -.3f, false, Dt);
                for (int leg = 0; leg < 4; leg++)
                {
                    float went = Mathf.Repeat(gait.At(leg) - was[leg], 1f);
                    if (i > 0 && !stood) Assert.That(went, Is.LessThan(.09f), $"leg {leg}, moment {i}");
                    was[leg] = gait.At(leg);
                }
            }
        }

        [Test]
        public void PaceHolds_WhenTheSpeedTremblesAtTheBorder()
        {
            var paces = new HorsePaces();
            Assert.That(paces.For(paces.trotFrom - .1f, HorsePace.Walk), Is.EqualTo(HorsePace.Walk));
            Assert.That(paces.For(paces.trotFrom - .1f, HorsePace.Trot), Is.EqualTo(HorsePace.Trot));
            Assert.That(paces.For(paces.gallopFrom - .1f, HorsePace.Trot), Is.EqualTo(HorsePace.Trot));
            Assert.That(paces.For(paces.gallopFrom - .1f, HorsePace.Gallop), Is.EqualTo(HorsePace.Gallop));
        }

        /// <summary>The horse itself through every pace, turn and stop: planted hooves stay, nothing sinks, no joint goes where none goes.</summary>
        [TestCase(-60f, -150f, 0f, TestName = "RidingHorse_OnEvenGround_DoesNotSlideOrBreak")]
        [TestCase(-10f, 60f, 90f, TestName = "RidingHorse_OnUnevenGround_DoesNotSlideOrBreak")]
        public void RidingHorse(float x, float z, float yaw)
        {
            GameObject ground = HorseStudio.MakeGround(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            GameObject horse = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/RidingHorse.prefab"));
            try
            {
                var trial = new HorseTrial(horse.GetComponent<HorseBody>());
                string report = trial.Run(new Vector3(x, 0f, z), yaw, HorseTrial.Course);
                Assert.That(trial.WorstSlide, Is.LessThan(3f), report);
                Assert.That(trial.WorstSink, Is.LessThan(12f), report);
                Assert.That(trial.WorstBeyond, Is.LessThan(.5f), report);
                Assert.That(trial.WorstShort, Is.LessThan(4f), report);
            }
            finally { Object.DestroyImmediate(horse); Object.DestroyImmediate(ground); }
        }

        [Test]
        public void RidingHorse_MakesNoGarbage()
        {
            GameObject horse = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/RidingHorse.prefab"));
            try
            {
                var body = horse.GetComponent<HorseBody>();
                body.Ready();
                body.Motor.Place(Vector3.zero, 0f);
                body.Wake();
                void Goes(int moments) { for (int i = 0; i < moments; i++) { body.Motor.Want(i < moments / 2 ? 9f : 0f, 20f); body.Motor.Tick(Dt); body.Step(Dt); } }
                Goes(400); // whatever is made once is made now
                Assert.That(() => Goes(400), new NUnit.Framework.Constraints.NotConstraint(new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint()));
            }
            finally { Object.DestroyImmediate(horse); }
        }
    }
}
