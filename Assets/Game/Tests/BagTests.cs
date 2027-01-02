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
            Assert.That((all[1].Shown, all[4].Shown, all[4].All), Is.EqualTo((1, Baggage.MostArrows, pack.Arrows)));
            Assert.That(all[1].Looks.Name, Is.EqualTo("7 mon"));
            Hoard.Camp.GoesInto(pack);
            Assert.That(Baggage.Of(pack, false)[1].Shown, Is.EqualTo(3), "47 mon hang on three strings");
        }

        [Test]
        public void OneIsSeenAsOne_AndAboveTheMostOnlyTheNumberGrows()
        {
            foreach (var (goods, what, most) in new[] { (Goods.WolfPelt, Belongs.WolfPelts, 5), (Goods.BearPelt, Belongs.BearPelts, 5), (Goods.Fang, Belongs.Fangs, 3), (Goods.Meat, Belongs.Meat, 3) })
            {
                var pack = new Pack();
                for (int has = 1; has <= 12; has++)
                {
                    pack.Takes(goods);
                    Belonging one = Baggage.Of(pack, false).Single(b => b.What == what);
                    Assert.That((one.All, one.Shown), Is.EqualTo((has, System.Math.Min(most, has))), $"{has} {goods}");
                    Assert.That(one.Looks.Name, Does.StartWith(has == 1 ? "One " : has + " "));
                }
            }
        }

        [Test]
        public void WhatTheAnimalsLeave_IsKept_AndAnOlderDayIsStillRead()
        {
            var pack = new Pack();
            pack.Takes(Goods.WolfPelt, 7);
            pack.Takes(Goods.HunterKnife);
            pack.Gives(Goods.WolfPelt, 2);
            var again = new Pack();
            again.Remember(pack.Kept);
            Assert.That((again.Of(Goods.WolfPelt), again.Of(Goods.HunterKnife), again.Of(Goods.Meat), again.Kept), Is.EqualTo((5, 1, 0, pack.Kept)));
            again.Remember("7:1:12:map");
            Assert.That((again.Coins, again.Arrows, again.HasForestMap, again.Of(Goods.WolfPelt)), Is.EqualTo((7, 12, true, 0)));
        }

        /// <summary>Every kind has a place of its own, as if the bag were full of everything: nothing lies over anything else, and what lies on the mat is off the cloth.</summary>
        [Test]
        public void WithEverythingInIt_NothingLiesOverAnythingElse()
        {
            var all = BagPlaces.All.ToArray();
            Assert.That(all.Select(p => p.What).Distinct().Count(), Is.EqualTo(System.Enum.GetValues(typeof(Belongs)).Length));
            foreach (BagPlaces.Spot a in all)
            {
                Rect mat = new Rect(BagPosture.Begins.x, BagPosture.Begins.z - BagMat.Deep * .5f, BagMat.Long, BagMat.Deep);
                if (!a.InTheCloth && a.What != Belongs.Arrows) Assert.That(mat.Contains(a.On.min) && mat.Contains(a.On.max), $"{a.What} beside the mat: {a.On}");
                foreach (BagPlaces.Spot b in all) if (a.What < b.What) Assert.That(a.On.Overlaps(b.On), Is.False, $"{a.What} and {b.What}: {a.On} {b.On}");
            }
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
            Assert.That(Runs(work, 30f, () => !work.Going), Is.EqualTo(Unpacking.Length * .5f / 1.6f).Within(.1f));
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

        /// <summary>Lying low or high, near or a little far: the palm goes over the eye.</summary>
        [Test]
        public void TheHand_ReachesTheEye([Values(-.02f, .06f, .14f, .30f)] float high)
        {
            GameObject person = SittingTests.Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float size = animator.transform.lossyScale.y, nearest = 9f, worst = 0f;
                Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand), knuckle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                var eye = new Vector3(0f, high, EyesShut.Before / size);
                Vector3 off = default;
                string who = "";
                for (int i = 0; i <= 120; i++)
                {
                    float t = i / 120f;
                    animator.Update(1f / 60f);
                    sword.Joints.Worst = 0f;
                    sword.Show(Posture.ShuttingEyes(t, eye), Core.LastService.Weight(t));
                    if (sword.Joints.Worst > worst) (worst, who) = (sword.Joints.Worst, sword.Joints.WorstJoint.ToString());
                    Vector3 to = (hand.position + knuckle.position) * .5f - (person.transform.position + eye * size);
                    if (t > Core.LastService.Lays && t < Core.LastService.Leaves && to.magnitude < nearest) (nearest, off) = (to.magnitude, to);
                }
                Assert.That((nearest < .085f, worst < 14f), Is.EqualTo((true, true)), $"{nearest * 100f:0} cm {off * 100f}, joints {worst:0} {who}");
            }
            finally { SittingTests.Undress(person); }
        }

        /// <summary>Behind a wolf and behind a bear: no joint goes further than it can, and the hands are at the hide and at the pelt.</summary>
        [TestCase(.17f, .34f, .125f)]
        [TestCase(.44f, .40f, .165f)]
        public void Skinning_IsHumanlyPossible(float high, float ahead, float half)
        {
            GameObject person = SittingTests.Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float size = animator.transform.lossyScale.y;
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand), right = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var flank = new Vector3(0f, high, ahead);
                var worst = new System.Collections.Generic.SortedDictionary<string, (float Most, float From, float To)>();
                void Say(string what, float much, float t) => worst[what] = worst.TryGetValue(what, out var w) ? (Mathf.Max(w.Most, much), w.From, t) : (much, t, t);
                Vector3 before = default, beforeRight = default;
                const int frames = (int)(Core.Skinning.Length * 30f);
                for (int i = 0; i <= frames; i++)
                {
                    float t = i / (float)frames;
                    animator.Update(1f / 60f);
                    sword.Joints.Worst = 0f;
                    sword.Show(Posture.Skinning(t, flank, half), Core.Skinning.Weight(t));
                    if (sword.Joints.Worst > 14f) Say("joint " + sword.Joints.WorstJoint, sword.Joints.Worst, t);
                    Vector3 l = person.transform.InverseTransformPoint(left.position) / size, r = person.transform.InverseTransformPoint(right.position) / size;
                    if (t > Core.Skinning.Cuts && t < Core.Skinning.Darkens)
                    {
                        if (Vector3.Distance(l, flank) > .30f) Say("the left hand is off the animal", Vector3.Distance(l, flank), t);
                        if (Vector3.Distance(r, flank) > .34f) Say("the right hand is off the animal", Vector3.Distance(r, flank), t);
                    }
                    if (t > Core.Skinning.Done && t < Core.Skinning.Puts && Mathf.Abs(r.x - l.x - half * 2f) > .06f) Say("the pelt does not lie between the hands", r.x - l.x, t);
                    float fast = Mathf.Max(Vector3.Distance(left.position, before), Vector3.Distance(right.position, beforeRight)) * 30f;
                    if (i > 1 && fast > 2.6f && (t < Core.Skinning.Done - .01f || t > Core.Skinning.Done + .01f)) Say("a hand too fast", fast, t); // there it is dark
                    (before, beforeRight) = (left.position, right.position);
                }
                Assert.That(string.Join("\n", worst.Select(w => $"{w.Key}: {w.Value.Most:0.00}, {w.Value.From:0.00} to {w.Value.To:0.00}")), Is.Empty);
            }
            finally { SittingTests.Undress(person); }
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
                Transform[] pinches = new[] { HumanBodyBones.LeftThumbDistal, HumanBodyBones.LeftIndexDistal, HumanBodyBones.RightThumbDistal, HumanBodyBones.RightIndexDistal }.Select(animator.GetBoneTransform).ToArray();
                Vector3 before = left.position, beforeRight = right.position;
                const int frames = (int)(Unpacking.Length * 30f); // as fast as in the game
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
                        // Thumb and finger are at the cloth they hold. On the way from the two ears to the two other corners the hands are empty.
                        float seconds = Unpacking.Opened(t) * 5.6f;
                        for (int h = 0; h < 2 && (seconds < 3.35f || seconds > 3.9f); h++)
                        {
                            float off = Vector3.Distance((pinches[h * 2].position + pinches[h * 2 + 1].position) * .5f, person.transform.position + bag * size + BagModel.Grip(h * 2 - 1, Unpacking.Opened(t)));
                            if (off > .07f) Say(h == 0 ? "left fingers off the cloth" : "right fingers off the cloth", off, t);
                        }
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

        /// <summary>The hands hold the cloth itself, not the air beside it; and it never leaps from one moment to the next.</summary>
        [Test]
        public void TheCloth_IsHeld_AndMovesWithoutALeap()
        {
            byte[] file = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Art/Models/BagCloth.bytes").bytes;
            int side = System.BitConverter.ToInt32(file, 0), moments = System.BitConverter.ToInt32(file, 4), count = side * side;
            Vector3 At(int m, int k)
            {
                int from = 12 + moments * 24 + (m * count + k) * 6;
                return new Vector3(System.BitConverter.ToInt16(file, from), System.BitConverter.ToInt16(file, from + 2), System.BitConverter.ToInt16(file, from + 4)) / 40000f;
            }
            Assert.That(BagGrips.At.Length, Is.EqualTo(moments * 6), "cloth and hands were made together");
            const float seconds = 5.6f;
            for (int m = 0; m < moments; m++)
            {
                float t = m * seconds / (moments - 1);
                float low = 1f, wide = 0f, fast = 0f, left = 1f, right = 1f;
                for (int k = 0; k < count; k++)
                {
                    Vector3 at = At(m, k);
                    (low, wide) = (Mathf.Min(low, at.y), Mathf.Max(wide, new Vector2(at.x, at.z).magnitude));
                    left = Mathf.Min(left, Vector3.Distance(at, BagModel.Grip(-1f, m / (moments - 1f))));
                    right = Mathf.Min(right, Vector3.Distance(at, BagModel.Grip(1f, m / (moments - 1f))));
                    if (m > 0) fast = Mathf.Max(fast, Vector3.Distance(at, At(m - 1, k)));
                }
                Assert.That(low, Is.GreaterThan(-.001f), $"moment {m}: under the mat");
                Assert.That(wide, Is.LessThan(.50f), $"moment {m}: it lies too wide");
                Assert.That(fast, Is.LessThan(.16f), $"moment {m}: a leap");
                if (t > 3.3f && t < 3.9f) continue; // over to the other corners
                Assert.That(Mathf.Max(left, right), Is.LessThan(.035f), $"moment {m}: a hand holds nothing");
            }
        }

        [Test]
        public void TheRoll_GrowsThinner_AsTheMatIsRolledOut()
        {
            Assert.That(BagMat.Radius(0f), Is.EqualTo(.048f).Within(.004f), "as thick as the one on his back");
            Assert.That(BagMat.Radius(1f), Is.EqualTo(BagMat.Core).Within(1e-4f));
        }
    }
}
