using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class BagTests
    {
        [Test]
        public void OnlyWhatHeHas_LiesInTheBag()
        {
            var pack = new Pack();
            Assert.That(Baggage.Of(pack, false).Select(b => b.What), Is.EqualTo(new[] { Belongs.Scroll }));
            Hoard.Ruin.GoesInto(pack);
            Hoard.Bandits.GoesInto(pack);
            var all = Baggage.Of(pack, true);
            Assert.That(all.Select(b => b.What), Is.EqualTo(new[] { Belongs.Scroll, Belongs.Coins, Belongs.Comb, Belongs.Sandal, Belongs.Arrows }));
            Assert.That((all[1].Count, all[4].Count), Is.EqualTo((1, Baggage.MostArrows)));
            Assert.That(all[1].Looks.Name, Is.EqualTo("7 mon"));
            Hoard.Camp.GoesInto(pack);
            Assert.That(Baggage.Of(pack, false)[1].Count, Is.EqualTo(3), "47 mon hang on three strings");
        }

        [Test]
        public void ItStaysOpen_UntilHePacksUp()
        {
            var work = new Unpacking();
            work.LayOut();
            float opened = Runs(work, 30f, () => work.IsOpen);
            Assert.That(opened, Is.EqualTo(Unpacking.Length * .5f).Within(.1f));
            Runs(work, 60f, () => false);
            Assert.That(work.IsOpen && work.Laid == 1f, "a minute later he still looks");
            work.Pack();
            Assert.That(work.IsOpen, Is.False);
            Assert.That(work.Laid, Is.EqualTo(1f), "nothing leaps");
            Assert.That(Runs(work, 30f, () => !work.Going), Is.EqualTo(Unpacking.Length * .5f / 1.35f).Within(.1f));
            work.LayOut();
            Assert.That(work.Going && !work.Packs && work.Laid == 0f, "and once more");
        }

        [Test]
        public void SomebodyComes_HePacksUpFromWhereHeIs_AndFast([Values(.3f, 1.5f, 3f, 4.7f)] float after)
        {
            var work = new Unpacking();
            work.LayOut();
            Runs(work, after, () => false);
            float laid = work.Laid;
            work.Pack(true);
            Assert.That(work.Laid, Is.EqualTo(laid).Within(1e-4f));
            Assert.That(Runs(work, 9f, () => !work.Going), Is.LessThan(1.8f));
        }

        private static float Runs(Unpacking work, float most, System.Func<bool> until)
        {
            float t = 0f;
            for (; t < most && !until(); t += 1f / 60f) work.Tick(1f / 60f, true);
            return t;
        }

        [Test]
        public void TheScroll_KnowsWhatHeCan_AndLeavesTheRestOpen()
        {
            Assert.That(Skill.All.Count, Is.EqualTo(12));
            Assert.That(Skill.All.Count(s => s.State == Skilled.Has), Is.EqualTo(4));
            Assert.That(Skill.All.All(s => (s.State == Skilled.Unknown) == (s.Picture == null)));
            Assert.That(Skill.All.Where(s => s.Picture != null).Select(s => s.Picture).Distinct().Count(), Is.EqualTo(8));
        }

        /// <summary>From standing to the open bag: no joint goes further than it can, and the hands are at what they move.</summary>
        [TestCase(false, 0f)]
        [TestCase(true, 0f)]
        [TestCase(true, -.07f)]
        [TestCase(true, .07f)]
        public void LayingItOut_IsHumanlyPossible(bool arrows, float lies)
        {
            GameObject person = SittingTests.Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float size = animator.transform.lossyScale.y, ground = lies / size;
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand), right = animator.GetBoneTransform(HumanBodyBones.RightHand), knee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var worst = new System.Collections.Generic.SortedDictionary<string, (float Most, float From, float To)>();
                void Say(string what, float much, float t) => worst[what] = worst.TryGetValue(what, out var w) ? (Mathf.Max(w.Most, much), w.From, t) : (much, t, t);
                Vector3 before = left.position, beforeRight = right.position;
                const int frames = 312;
                for (int i = 0; i <= frames; i++)
                {
                    float t = i / (float)frames;
                    animator.Update(1f / 60f);
                    sword.Joints.Worst = 0f;
                    sword.Show(BagPosture.At(t, ground, 1f / size, arrows, BagPosture.Scroll(1f, ground)), Unpacking.Weight(t));
                    if (sword.Joints.Worst > 14f) Say("joint " + sword.Joints.WorstJoint, sword.Joints.Worst, t);
                    void At(Transform hand, Vector3 what, string name) { float off = Vector3.Distance(hand.position, person.transform.position + what * size); if (off > .26f) Say(name, off, t); }
                    Vector3 bag = BagPosture.Bag(t, ground);
                    if (t > Unpacking.Lies + .03f && BagMat.Long * Unpacking.Rolled(t) < BagPosture.Pushes) At(right, BagPosture.Begins + new Vector3(BagMat.Long * Unpacking.Rolled(t) / size, ground + .05f, -.12f), "right hand off the roll");
                    if (t > Unpacking.Out + .02f && t < Unpacking.Stands) At(left, bag + Vector3.up * BagModel.Knot / size, "left hand off the bag");
                    if (t > Unpacking.Knot && t < Unpacking.Wide)
                    {
                        At(left, bag + BagModel.Half(-1f, Unpacking.Untied(t), Unpacking.Mouth(t)) / size, "left hand off the knot");
                        if (t < Unpacking.Wide - .03f) At(right, bag + BagModel.Half(1f, Unpacking.Untied(t), Unpacking.Mouth(t)) / size, "right hand off the knot");
                    }
                    if (t > Unpacking.Takes && t < Unpacking.AllOut - .01f) { At(left, BagPosture.Scroll(t, ground), "left hand off the scroll"); if (arrows) At(right, BagPosture.Arrows(t, ground), "right hand off the arrows"); }
                    float fast = Mathf.Max(Vector3.Distance(left.position, before), Vector3.Distance(right.position, beforeRight)) * 60f;
                    if (i > 1 && fast > 3f) Say("a hand too fast", fast, t);
                    (before, beforeRight) = (left.position, right.position);
                    if (t > Unpacking.Out && knee.position.z - person.transform.position.z > BagPosture.Begins.z * size - BagMat.Deep * .5f + .03f) Say("knee on the mat", knee.position.z - person.transform.position.z, t);
                }
                Assert.That(string.Join("\n", worst.Select(w => $"{w.Key}: {w.Value.Most:0.00}, {w.Value.From:0.00} to {w.Value.To:0.00}")), Is.Empty);
            }
            finally { SittingTests.Undress(person); }
        }

        [Test]
        public void TheRoll_GrowsThinner_AsTheMatIsRolledOut()
        {
            Assert.That(BagMat.Radius(0f), Is.EqualTo(.048f).Within(.004f), "as thick as the one on his back");
            Assert.That(BagMat.Radius(1f), Is.EqualTo(BagMat.Core).Within(1e-4f));
        }
    }
}
