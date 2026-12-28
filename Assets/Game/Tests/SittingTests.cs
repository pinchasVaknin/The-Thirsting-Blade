using System.Reflection;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public sealed class SittingTests
    {
        private const float Dt = 1f / 60f;

        private static float Run(Sitting sitting, bool ready, System.Func<bool> until)
        {
            float time = 0f;
            while (!until() && time < 20f) { sitting.Tick(Dt, ready); time += Dt; }
            return time;
        }

        [Test]
        public void SitsDown_OnlyWhenReady_AndGetsUpAgain()
        {
            var sitting = new Sitting();
            sitting.Sit();
            sitting.Tick(1f, false);
            Assert.That(sitting.Down, Is.Zero);
            Assert.That(sitting.Going);
            Assert.That(Run(sitting, true, () => sitting.Seated), Is.EqualTo(Sitting.DownTime).Within(.05f));
            sitting.Rise();
            Assert.That(sitting.Going, "still on the way up");
            Assert.That(Run(sitting, true, () => !sitting.Going), Is.EqualTo(Sitting.UpTime).Within(.05f));
        }

        [Test]
        public void Danger_BringsThemUpAtOnce()
        {
            var sitting = new Sitting();
            sitting.Sit();
            Run(sitting, true, () => sitting.Seated);
            sitting.Rise(true);
            Assert.That(Run(sitting, true, () => !sitting.Going), Is.LessThan(.4f));
        }

        [Test]
        public void TheSeatedSamurai_IsHumanlyPossible_AndAboveTheGround([Values] SeatKind kind)
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                for (int i = 0; i <= 20; i++)
                {
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(kind, i / 20f);
                    // The stop of the hip shapes crossed legs (Posture.CrossLegged).
                    if (kind != SeatKind.CrossLegged) Assert.That(sword.Joints.Worst, Is.LessThanOrEqualTo(8f), $"{sword.Joints.WorstJoint} at step {i}");
                    foreach (HumanBodyBones bone in new[] { HumanBodyBones.Hips, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                        Assert.That(animator.GetBoneTransform(bone).position.y, Is.GreaterThan(.05f), $"{bone} under the ground at step {i}");
                }
            }
            finally { Undress(person); }
        }

        [Test]
        public void PickingUp_WaitsUntilReady_ThenTakes_AndPutsAway()
        {
            var picking = new Picking();
            string course = "";
            picking.Taken += () => course += "taken ";
            picking.PutAway += () => course += "away";
            picking.Begin();
            picking.Tick(1f, false);
            Assert.That(picking.Progress, Is.Zero);
            float time = 0f;
            for (; picking.Going && time < 9f; time += Dt) picking.Tick(Dt, true);
            Assert.That(course, Is.EqualTo("taken away"));
            Assert.That(time, Is.EqualTo(Picking.Length).Within(.05f));
            picking.Begin();
            for (time = 0f; picking.Going && time < 9f; time += Dt) picking.Tick(Dt, false);
            Assert.That(time, Is.EqualTo(Picking.Patience).Within(.05f), "given up when something is in the way");
            Assert.That(course, Is.EqualTo("taken away"), "nothing was taken");
        }

        [Test]
        public void BendingDown_IsHumanlyPossible_AndTheHandReachesTheGround()
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float lowest = 9f;
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 40; i++)
                {
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(Posture.PickingUp(i / 40f), Picking.Weight(i / 40f));
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at step {i}");
                    lowest = Mathf.Min(lowest, animator.GetBoneTransform(HumanBodyBones.RightHand).position.y);
                }
                Assert.That(report.ToString(), Is.Empty);
                Assert.That(lowest, Is.InRange(.08f, .30f));
            }
            finally { Undress(person); }
        }

        /// <summary>Lies down as in the game, in the same time and with the clothes in motion: laid on by hand they lie flatter than they really do.</summary>
        [Test]
        public void TheQuilt_CoversTheSleeper_ButNeverTheHead([Values("Farmer", "Weaver", "Smith", "Grandmother")] string who, [Values] bool outOfSight)
        {
            GameObject person = Dressed(who), bed = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Quilt.prefab"));
            var baked = new Mesh();
            try
            {
                var body = person.GetComponent<VillagerBody>();
                var quilt = bed.GetComponent<QuiltCover>();
                var solid = bed.AddComponent<MeshCollider>();
                var animator = person.GetComponentInChildren<Animator>();
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                body.Quilt = quilt;
                foreach (ICloth cloth in person.GetComponents<ICloth>()) cloth.Settle();
                const int frames = 150;
                for (int i = 0; i <= frames; i++)
                {
                    float down = i / (float)frames;
                    animator.Update(1f / 30f);
                    body.Softness = .10f * down;
                    quilt.Follow(down);
                    body.Show(Activity.Sleep, down, i / 30f);
                    // Out of sight the skirt stays as it was, and is taken along in a few steps when somebody looks again.
                    if (!outOfSight || i < 66) person.GetComponent<HangingCloth>().Advance(1f / 30f);
                    else if (i < frames) continue;
                    else Invoke(person.GetComponent<HangingCloth>(), "Wake");
                    if (i < 66 || i % 7 != 0 && i < frames) continue;
                    person.GetComponent<GarmentCloth>().Settle();
                    bed.GetComponent<SkinnedMeshRenderer>().BakeMesh(baked, true);
                    solid.sharedMesh = null;
                    solid.sharedMesh = baked;
                    Physics.SyncTransforms();
                    int swallowed = 0, bare = 0;
                    Vector3 where = Vector3.zero;
                    float highest = 0f, hem = Posture.Hem(down);
                    foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var mesh = new Mesh();
                        skin.BakeMesh(mesh, true);
                        foreach (Vector3 vertex in mesh.vertices)
                        {
                            Vector3 at = skin.transform.position + skin.transform.rotation * Vector3.Scale(vertex, skin.transform.lossyScale);
                            bool under = solid.Raycast(new Ray(new Vector3(at.x, 3f, at.z), Vector3.down), out RaycastHit cloth, 4f);
                            if (under && cloth.point.y > at.y && Vector3.Distance(at, head.position + head.up * .08f) < .13f) swallowed++;
                            // Hands hold the hem on the way; asleep nothing may show, except beside the drawn up corners of the hem.
                            if (down < 1f || at.z < hem + .15f || under && cloth.point.y >= at.y) continue;
                            bare++;
                            float above = under ? at.y - cloth.point.y : 1f;
                            if (above <= highest) continue;
                            highest = above;
                            where = at;
                        }
                        Object.DestroyImmediate(mesh);
                    }
                    Assert.That(swallowed, Is.Zero, $"points of the head under the quilt at {down:0.00}");
                    Assert.That(bare, Is.Zero, $"points of the body outside the quilt, up to {highest * 100f:0.0} cm at {where:F2}");
                }
            }
            finally { Undress(person); Object.DestroyImmediate(bed); Object.DestroyImmediate(baked); }
        }

        private static GameObject Dressed(string who)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{who}.prefab"));
            foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(Combatant), typeof(BodyAnimator), typeof(SwordAnimator), typeof(VillagerBody), typeof(GarmentCloth), typeof(HangingCloth) })
                if (person.GetComponent(part) != null) Invoke(person.GetComponent(part), "Awake");
            var animator = person.GetComponentInChildren<Animator>();
            animator.Rebind();
            for (int i = 0; i < 12; i++) animator.Update(.05f);
            return person;
        }

        private static void Undress(GameObject person)
        {
            foreach (System.Type part in new[] { typeof(GarmentCloth), typeof(HangingCloth) }) Invoke(person.GetComponent(part), "OnDestroy");
            Object.DestroyImmediate(person);
        }

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        [Test]
        public void Eyes_BlinkNowAndThen_AndOnlyForAMoment()
        {
            var eyes = new Blinking(7);
            int blinks = 0;
            float shut = 0f, longest = 0f;
            bool was = false;
            for (float t = 0f; t < 120f; t += Dt)
            {
                eyes.Tick(Dt);
                if (eyes.Shut && !was) blinks++;
                shut = eyes.Shut ? shut + Dt : 0f;
                longest = Mathf.Max(longest, shut);
                was = eyes.Shut;
            }
            Assert.That(blinks, Is.InRange(20, 50));
            Assert.That(longest, Is.LessThan(.2f));
        }

        [Test]
        public void ASeatThatCannotBeReached_IsGivenUp()
        {
            var sitting = new Sitting();
            sitting.Sit();
            Assert.That(Run(sitting, false, () => !sitting.Going), Is.EqualTo(Sitting.Patience).Within(.05f));
        }
    }
}
