using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>What lies in the chests, and that it is there once.</summary>
    public sealed class HoardTests
    {
        [Test]
        public void EachHoard_IsTakenOnce_AndRemembered([Values("camp", "ruin", "bandits")] string place)
        {
            Hoard hoard = Hoard.Of(place);
            var pack = new Pack();
            Assert.That(hoard.GoesInto(pack), Is.True);
            Assert.That((pack.Coins, pack.Arrows, pack.Bow), Is.EqualTo((hoard.Coins, hoard.Arrows, false)));
            Assert.That(hoard.GoesInto(pack), Is.False, "it is empty");
            Assert.That((pack.Coins, pack.Arrows), Is.EqualTo((hoard.Coins, hoard.Arrows)));
            var again = new Pack();
            again.Remember(pack.Kept);
            Assert.That(again.HasEmptied(place), Is.True);
            Assert.That((again.Coins, again.Arrows, again.Bow), Is.EqualTo((hoard.Coins, hoard.Arrows, false)));
        }

        [Test]
        public void TheBandits_HaveArrowsAndNoMoney_TheRuinAFewCoins()
        {
            Assert.That((Hoard.Bandits.Coins, Hoard.Bandits.Arrows > 0), Is.EqualTo((0, true)));
            Assert.That((Hoard.Ruin.Coins, Hoard.Ruin.Arrows), Is.EqualTo((7, 0)));
            Assert.That(Hoard.All.Select(h => h.Place).Distinct().Count(), Is.EqualTo(Hoard.All.Count));
            Assert.Throws<System.ArgumentException>(() => Hoard.Of("nowhere"));
        }

        [Test]
        public void TheLid_MovesOnlyWhileBothHandsAreOnIt()
        {
            Assert.That(ChestOpening.Lid(ChestOpening.Grips), Is.Zero);
            Assert.That(ChestOpening.Lid(ChestOpening.Open), Is.EqualTo(1f).Within(1e-4f));
            var work = new ChestOpening();
            string course = "";
            work.Moves += () => course += $"moves{work.Progress >= ChestOpening.Grips} ";
            work.Taken += () => course += "taken ";
            work.PutAway += () => course += "away";
            work.Begin();
            for (float t = 0f; work.Going && t < 9f; t += 1f / 60f) work.Tick(1f / 60f, true);
            Assert.That(course, Is.EqualTo("movesTrue taken away"));
        }

        /// <summary>Down, lid, thing, up: for the chest and for the box, also when it stands lower than he.</summary>
        [TestCase("Coffer", 0f)]
        [TestCase("ArrowCoffer", 0f)]
        [TestCase("KeepsakeBox", 0f)]
        [TestCase("KeepsakeBox", -.24f)]
        public void OpeningIt_IsHumanlyPossible(string prefab, float lies)
        {
            GameObject person = SittingTests.Dressed("Player"), chest = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var coffer = chest.GetComponent<Coffer>();
                float size = animator.transform.lossyScale.y;
                chest.transform.SetPositionAndRotation(person.transform.position + new Vector3(0f, lies, Chests.Before + coffer.Front), Quaternion.Euler(0f, 180f, 0f));
                Vector3 Seen(Vector3 p) => (p - person.transform.position) / size;
                Vector3 thing = Seen(coffer.Inside.position);
                var report = new System.Text.StringBuilder();
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftHand), right = animator.GetBoneTransform(HumanBodyBones.RightHand), knee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                string when = "";
                float holds = 0f, takes = 0f, knees = -9f;
                const int frames = 88;
                for (int i = 0; i <= frames; i++)
                {
                    float t = i / (float)frames;
                    coffer.Turn(ChestOpening.Lid(t));
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(Posture.OpeningAChest(t, Seen(coffer.Edge), coffer.Half * .6f / size, thing), ChestOpening.Weight(t));
                    if (t > ChestOpening.Grips && t < ChestOpening.Has) holds = Mathf.Max(holds, Vector3.Distance(left.position, coffer.Edge));
                    if (t > ChestOpening.Grips && t < ChestOpening.Open) holds = Mathf.Max(holds, Vector3.Distance(right.position, coffer.Edge));
                    if (t > ChestOpening.In && t < ChestOpening.Has) takes = Mathf.Max(takes, Vector3.Distance(right.position, coffer.Inside.position));
                    if (t > ChestOpening.Down && t < ChestOpening.Has && Seen(knee.position).z * size > knees) (knees, when) = (Seen(knee.position).z * size, $"{t:0.00}, {Seen(knee.position).y * size:0.00} high");
                    if (sword.Joints.Worst > 14f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                }
                if (holds > (coffer.Half * .6f) + .16f) report.AppendLine($"a hand is {holds:0.00} m from the middle of the edge");
                if (takes > .17f) report.AppendLine($"the right one is {takes:0.00} m from the thing");
                if (knees > Chests.Before - .06f) report.AppendLine($"a knee is {knees:0.00} m ahead at {when}, in the chest");
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { SittingTests.Undress(person); Object.DestroyImmediate(chest); }
        }
    }
}
