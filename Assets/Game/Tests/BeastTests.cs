using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class BeastTests
    {
        private const float Dt = 1f / 60f;
        private static readonly BeastKind[] Kinds = { BeastKind.Bear, BeastKind.Wolf };

        private static BeastDefinition Data(BeastKind kind) => AssetDatabase.LoadAssetAtPath<BeastDefinition>($"Assets/Game/Data/{kind}.asset");
        private static IEnumerable<BeastAct> Acts(BeastKind kind) => Enum.GetValues(typeof(BeastDeed)).Cast<BeastDeed>().Where(d => BeastActs.Can(kind, d)).Select(d => BeastActs.Of(kind, d));

        private static HorseGait Going(BeastKind kind, float speed, float turn = 0f)
        {
            var gait = new HorseGait(Data(kind).paces, BeastNature.Of(kind).Gait);
            float now = 0f;
            for (float t = 0f; t < 8f; t += Dt) gait.Tick(now = Mathf.MoveTowards(now, speed, 4f * Dt), turn, false, Dt);
            return gait;
        }

        private static List<int> Landings(HorseGait gait, float speed, int count)
        {
            var order = new List<int>();
            bool[] down = Enumerable.Range(0, 4).Select(gait.Down).ToArray();
            for (int i = 0; i < 4000 && order.Count < count; i++)
            {
                gait.Tick(speed, 0f, false, .002f);
                for (int leg = 0; leg < 4; leg++) { if (gait.Down(leg) && !down[leg]) order.Add(leg); down[leg] = gait.Down(leg); }
            }
            return order;
        }

        private static int[] Carrying(HorseGait gait, float speed) => Enumerable.Range(0, 1500).Select(_ => { gait.Tick(speed, 0f, false, .002f); return Enumerable.Range(0, 4).Count(gait.Down); }).ToArray();
        private static float Apart(HorseGait gait, int a, int b) => Mathf.Abs(Mathf.DeltaAngle(gait.At(a) * 360f, gait.At(b) * 360f)) / 360f;

        [TestCase(BeastKind.Bear)] [TestCase(BeastKind.Wolf)]
        public void Walk_HasFourBeats_AndIsNeverInTheAir(BeastKind kind)
        {
            float speed = Data(kind).paces.walk;
            HorseGait gait = Going(kind, speed);
            List<int> order = Landings(gait, speed, 9);
            for (int i = 0; i + 1 < order.Count; i++) Assert.That(order[i + 1], Is.EqualTo((order[i] + 1) % 4), string.Join(",", order));
            Assert.That(Carrying(gait, speed).Min(), Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Bear_MovesTheLegsOfASideTogether_TheWolfTrotsOnDiagonals()
        {
            HorseGait bear = Going(BeastKind.Bear, Data(BeastKind.Bear).paces.trot), wolf = Going(BeastKind.Wolf, Data(BeastKind.Wolf).paces.trot);
            Assert.That((bear.Pace, wolf.Pace), Is.EqualTo((HorsePace.Trot, HorsePace.Trot)));
            Assert.That(Apart(bear, HorseGait.HindLeft, HorseGait.ForeLeft), Is.LessThan(.2f));
            Assert.That(Apart(bear, HorseGait.HindLeft, HorseGait.ForeRight), Is.GreaterThan(.3f));
            Assert.That(Apart(wolf, HorseGait.HindLeft, HorseGait.ForeRight), Is.LessThan(.01f));
            Assert.That(Apart(wolf, HorseGait.HindLeft, HorseGait.ForeLeft), Is.EqualTo(.5f).Within(.01f));
        }

        [Test]
        public void Wolf_GallopsRoundItsFeet_TwiceInTheAir_TheBearOnce()
        {
            float fast = Data(BeastKind.Wolf).paces.gallop, heavy = Data(BeastKind.Bear).paces.gallop;
            int Flights(int[] carried) => carried.Zip(carried.Skip(1), (a, b) => a > 0 && b == 0 ? 1 : 0).Sum();
            HorseGait wolf = Going(BeastKind.Wolf, fast, .3f);
            List<int> order = Landings(wolf, fast, 9);
            Assert.That(order.Skip(order.IndexOf(HorseGait.HindLeft)).Take(4), Is.EqualTo(new[] { HorseGait.HindLeft, HorseGait.HindRight, HorseGait.ForeRight, HorseGait.ForeLeft }), string.Join(",", order));
            float strides = 1500 * .002f * wolf.Rate;
            Assert.That(Flights(Carrying(wolf, fast)) / strides, Is.EqualTo(2f).Within(.35f));
            HorseGait bear = Going(BeastKind.Bear, heavy, .3f);
            Assert.That(Flights(Carrying(bear, heavy)) / (1500 * .002f * bear.Rate), Is.EqualTo(1f).Within(.3f));
        }

        [TestCase(BeastKind.Bear)] [TestCase(BeastKind.Wolf)]
        public void StridesGrowWithSpeed_AndNeverLeapBetweenPaces(BeastKind kind)
        {
            var gait = new HorseGait(Data(kind).paces, BeastNature.Of(kind).Gait);
            float last = 0f, rate = 0f;
            for (float speed = 0f; speed < Data(kind).paces.gallop; speed += 1.2f * Dt)
            {
                gait.Tick(speed, 0f, false, Dt);
                if (last > 0f) { Assert.That(gait.Stride - last, Is.InRange(-.02f, .05f), $"at {speed:0.0}"); Assert.That(Mathf.Abs(gait.Rate - rate), Is.LessThan(.06f), $"at {speed:0.0}"); }
                if (gait.Pace != HorsePace.Stand) (last, rate) = (gait.Stride, gait.Rate);
            }
            Assert.That(gait.Rate, Is.InRange(1.8f, 3.4f));
        }

        [TestCase(BeastKind.Bear)] [TestCase(BeastKind.Wolf)]
        public void Carriage_SwingsSoftly_AndTheSameToBothSides(BeastKind kind)
        {
            foreach (float speed in new[] { Data(kind).paces.walk, Data(kind).paces.trot })
            {
                HorseGait gait = Going(kind, speed);
                float sway = 0f, roll = 0f, most = 0f;
                BeastCarriage was = BeastCarriage.Of(BeastNature.Of(kind), gait, speed);
                int moments = Mathf.RoundToInt(5f / gait.Rate / .002f);
                for (int i = 0; i < moments; i++)
                {
                    gait.Tick(speed, 0f, false, .002f);
                    BeastCarriage c = BeastCarriage.Of(BeastNature.Of(kind), gait, speed);
                    sway += c.Sway; roll += c.ChestRoll;
                    most = Mathf.Max(most, Mathf.Abs(c.Heave - was.Heave) / .002f);
                    was = c;
                }
                Assert.That(sway / moments, Is.EqualTo(0f).Within(.002f), $"it leans to one side at {speed}");
                Assert.That(roll / moments, Is.EqualTo(0f).Within(.1f));
                Assert.That(most, Is.LessThan(.6f), "the back goes up and down like a hammer");
            }
        }

        [Test]
        public void Bear_RollsMoreThanTheWolf()
        {
            Assert.That(BeastNature.Bear.Sway.WalkChestRoll, Is.GreaterThan(2f * BeastNature.Wolf.Sway.WalkChestRoll));
            Assert.That(BeastNature.Wolf.Sway.GallopTuck, Is.GreaterThan(BeastNature.Bear.Sway.GallopTuck));
        }

        [Test]
        public void EachCanDoWhatIsItsOwn()
        {
            Assert.That(BeastActs.Can(BeastKind.Bear, BeastDeed.Rear) && BeastActs.Can(BeastKind.Bear, BeastDeed.Roar) && BeastActs.Can(BeastKind.Bear, BeastDeed.Strike));
            Assert.That(BeastActs.Can(BeastKind.Wolf, BeastDeed.Howl) && BeastActs.Can(BeastKind.Wolf, BeastDeed.Leap) && BeastActs.Can(BeastKind.Wolf, BeastDeed.Listen));
            Assert.That(BeastActs.Can(BeastKind.Bear, BeastDeed.Howl) || BeastActs.Can(BeastKind.Wolf, BeastDeed.Rear), Is.False);
            foreach (BeastKind kind in Kinds) foreach (BeastDeed deed in new[] { BeastDeed.Sniff, BeastDeed.Hit, BeastDeed.Die }) Assert.That(BeastActs.Can(kind, deed));
        }

        [Test]
        public void Acts_BeginAndEndWithTheStandingBody_OnlyDeathStays()
        {
            var pose = new float[(int)BeastPart.Count];
            foreach (BeastKind kind in Kinds) foreach (BeastAct act in Acts(kind))
            {
                bool Stands() => pose.Where((v, i) => i != (int)BeastPart.Hips).All(v => Mathf.Abs(v) < .0001f);
                act.At(0f, pose);
                Assert.That(Stands(), $"{kind} {act.Name} begins");
                act.At(act.Seconds + 1f, pose);
                Assert.That(Stands(), Is.EqualTo(!act.Stays), $"{kind} {act.Name} ends");
                Assert.That(act.Stays, Is.EqualTo(act == BeastActs.Of(kind, BeastDeed.Die)));
                Assert.That(act.Strikes, Is.LessThan(act.Seconds));
            }
        }

        /// <summary>The way through the moments of an act is soft, and goes nowhere past them.</summary>
        [Test]
        public void Acts_NeverLeap_AndNeverSwingPastTheirMoments()
        {
            float[] pose = new float[(int)BeastPart.Count], was = new float[pose.Length], speed = new float[pose.Length];
            const float dt = 1f / 240f;
            foreach (BeastKind kind in Kinds) foreach (BeastAct act in Acts(kind))
            {
                Array.Clear(speed, 0, speed.Length);
                act.At(0f, was);
                for (float t = dt; t < act.Seconds; t += dt)
                {
                    act.At(t, pose);
                    for (int p = 0; p < pose.Length; p++)
                    {
                        float now = (pose[p] - was[p]) / dt, gain = Mathf.Abs(now - speed[p]);
                        bool metres = p <= (int)BeastPart.Aside;
                        Assert.That(gain, Is.LessThan(metres ? .9f : p == (int)BeastPart.Jaw ? 260f : 90f), $"{kind} {act.Name}: {(BeastPart)p} at {t:0.00}");
                        (was[p], speed[p]) = (pose[p], now);
                    }
                    for (int leg = 0; leg < 4; leg++) Assert.That(pose[BeastAct.Limb(leg, BeastLimb.Free)], Is.InRange(-.0001f, 1.0001f), $"{kind} {act.Name}");
                    Assert.That(pose[(int)BeastPart.Jaw], Is.InRange(-.001f, 40f));
                }
            }
        }

        [Test]
        public void Mirrored_TwiceIsTheSame_AndTheOtherPawStrikes()
        {
            float[] pose = new float[(int)BeastPart.Count];
            BeastAct strike = BeastActs.Of(BeastKind.Bear, BeastDeed.Strike);
            strike.At(strike.Strikes, pose);
            float[] first = pose.ToArray();
            Assert.That(pose[BeastAct.Limb(HorseGait.ForeRight, BeastLimb.Free)], Is.GreaterThan(.9f));
            BeastAct.Mirror(pose);
            Assert.That(pose[BeastAct.Limb(HorseGait.ForeRight, BeastLimb.Free)], Is.LessThan(.1f));
            Assert.That(pose[BeastAct.Limb(HorseGait.ForeLeft, BeastLimb.Free)], Is.GreaterThan(.9f));
            Assert.That(pose[(int)BeastPart.ChestYaw], Is.EqualTo(-first[(int)BeastPart.ChestYaw]));
            BeastAct.Mirror(pose);
            Assert.That(pose, Is.EqualTo(first));
        }

        /// <summary>The animals themselves through everything they can do: planted feet stay, nothing sinks, no joint goes where none goes and none jumps.</summary>
        [TestCase(BeastKind.Bear, false)] [TestCase(BeastKind.Bear, true)] [TestCase(BeastKind.Wolf, false)] [TestCase(BeastKind.Wolf, true)]
        public void Beast_DoesNotSlideSinkOrBreak(BeastKind kind, bool uneven)
        {
            GameObject ground = HorseStudio.MakeGround(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            GameObject beast = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{kind}.prefab"));
            try
            {
                var trial = new BeastTrial(beast.GetComponent<BeastBody>());
                string report = trial.Run(uneven ? new Vector3(-30f, 0f, 60f) : new Vector3(-60f, 0f, -150f), uneven ? 90f : 0f, BeastTrial.Course(kind));
                Assert.That(trial.Failed, Is.EqualTo(0), report);
            }
            finally { UnityEngine.Object.DestroyImmediate(beast); UnityEngine.Object.DestroyImmediate(ground); }
        }

        [TestCase(BeastKind.Bear)] [TestCase(BeastKind.Wolf)]
        public void Beast_MakesNoGarbage(BeastKind kind)
        {
            GameObject beast = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{kind}.prefab"));
            try
            {
                var body = beast.GetComponent<BeastBody>();
                body.Ready();
                body.Motor.Place(Vector3.zero, 0f);
                body.Wake();
                BeastDeed deed = kind == BeastKind.Bear ? BeastDeed.Strike : BeastDeed.Leap;
                void Goes(int moments) { for (int i = 0; i < moments; i++) { if (i == moments - 100) body.Do(deed); body.Motor.Want(i < moments / 2 ? 7f : 0f, 20f); body.Motor.Tick(Dt); body.Step(Dt); } }
                Goes(500); // whatever is made once is made now
                Assert.That(() => Goes(500), new NUnit.Framework.Constraints.NotConstraint(new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint()));
            }
            finally { UnityEngine.Object.DestroyImmediate(beast); }
        }
    }
}
