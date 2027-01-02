using Game.Core;
using NUnit.Framework;
using UnityEditor;
using BodyPart = Game.Core.BodyPart;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Catches models whose skeleton is oriented differently: they import without errors but stand twisted.</summary>
    public sealed class CharacterModelTests
    {
        /// <summary>People made on the shared body must stay interchangeable: a movement tuned on one is right for all.</summary>
        [Test]
        public void PeopleOnTheSharedBody_HaveTheSameJoints([Values("Player", "Farmer", "Weaver", "Merchant", "Smith", "Grandmother", "Boy", "Burner", "GuardOld", "GuardYoung", "CampCook", "CampGuard", "CampArcher", "Daikichi", "Headman", "WellWoman", "Sawyer", "BlindWoman", "Girl", "OldRider", "Hunter", "FortSergeant", "FortLong", "FortHeavy", "FortSword", "FortArcher", "FortRounder", "FortKeeper", "FortGroom", "FortGambler", "FortWinner", "FortDrinker")] string prefab)
        {
            // Compared inside the models: each hangs in its prefab so that its own soles touch the ground.
            Transform body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Body.prefab").GetComponentInChildren<Animator>().transform;
            Transform model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab").GetComponentInChildren<Animator>().transform;
            var joints = model.GetComponentsInChildren<Transform>();
            int compared = 0;
            foreach (Transform bone in body.GetComponentsInChildren<Transform>())
            {
                if (!bone.name.StartsWith("mixamorig") || bone.name.Contains("Hand") && !bone.name.EndsWith("Hand")) continue;
                Transform other = System.Array.Find(joints, t => t.name == bone.name);
                Assert.That(other, Is.Not.Null, bone.name);
                Assert.That(Vector3.Distance(model.InverseTransformPoint(other.position), body.InverseTransformPoint(bone.position)), Is.LessThan(.002f), bone.name);
                compared++;
            }
            Assert.That(compared, Is.GreaterThanOrEqualTo(20));
        }

        /// <summary>The back bends along its whole length: no stretch of it is much longer than another.</summary>
        [Test]
        public void Back_IsDividedEvenly([Values("Body", "Player", "Dressed_Ronin")] string prefab)
        {
            var joints = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab").GetComponentsInChildren<Transform>();
            float At(string bone) => System.Array.Find(joints, t => t.name == "mixamorig:" + bone).position.y;
            float[] heights = { At("Spine"), At("Spine1"), At("Spine2"), At("Neck") };
            for (int i = 0; i < 3; i++) Assert.That((heights[i + 1] - heights[i]) / (heights[3] - heights[0]), Is.InRange(.25f, .45f), $"part {i}");
        }

        /// <summary>Nobody floats: the soles touch the ground on which the body stands.</summary>
        [Test]
        public void Soles_AreOnTheGround([Values("Player", "Ronin", "Body", "Dressed_Ronin", "Farmer", "Weaver", "Merchant", "Smith", "Grandmother", "Boy", "Burner", "GuardOld", "GuardYoung", "CampCook", "CampGuard", "CampArcher", "Daikichi", "Headman", "WellWoman", "Sawyer", "BlindWoman", "Girl", "OldRider", "Hunter", "FortSergeant", "FortLong", "FortHeavy", "FortSword", "FortArcher", "FortRounder", "FortKeeper", "FortGroom", "FortGambler", "FortWinner", "FortDrinker")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                float lowest = float.MaxValue;
                foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    foreach (Vector3 point in mesh.vertices) lowest = Mathf.Min(lowest, skin.transform.TransformPoint(point).y);
                    Object.DestroyImmediate(mesh);
                }
                Assert.That(lowest, Is.EqualTo(0f).Within(.003f));
                var capsule = person.GetComponent<CharacterController>();
                Assert.That(capsule.center.y - capsule.height * .5f - capsule.skinWidth, Is.EqualTo(0f).Within(.003f), "the capsule lifts the body");
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>Walking or running, the foot that carries the body stays where it was put down, and no foot goes into the ground.</summary>
        [Test]
        public void Gait_FeetDoNotSlide([Values(1f, 2f, 5f)] float speed, [Values(1f, .69f)] float size)
        {
            const float dt = 1f / 60f;
            float ankle = .1f * size;
            var gait = new Gait(ankle, .13f * size, .03f * size, size);
            for (int i = 0; i < 120; i++) gait.Tick(speed, dt);
            int stood = 0;
            for (int i = 0; i < 120; i++)
            {
                Vector3 before = gait.Foot(0, out float pitchBefore);
                gait.Tick(speed, dt);
                Vector3 now = gait.Foot(0, out float pitch);
                Assert.That(now.y, Is.GreaterThan(ankle * .8f));
                if (Mathf.Abs(pitch) > .5f || Mathf.Abs(pitchBefore) > .5f || now.y > ankle + .002f) continue;
                stood++;
                Assert.That(now.z - before.z, Is.EqualTo(-speed * dt).Within(.003f));
            }
            Assert.That(stood, Is.GreaterThan(4));
        }

        /// <summary>In a fight the feet take turns: a pair of steps is one of each.</summary>
        [Test]
        public void Feet_TakeTurns([Values(0f, 90f, 180f, -90f)] float way)
        {
            var feet = new Footwork();
            feet.Stand(Vector3.zero, 0f);
            Vector3 speed = Quaternion.Euler(0f, way, 0f) * Vector3.forward * 1.75f;
            string steps = "";
            float last = 1f;
            for (int i = 1; i < 240; i++)
            {
                feet.Tick(1f / 60f, speed * (i / 60f), 0f);
                float now = feet.Cycle;
                if (now < .5f && (last >= .5f || now < last)) steps += "R";
                if (now > .5f && now < 1f && (last <= .5f || now < last)) steps += "L";
                last = now;
            }
            Assert.That(steps.Length, Is.GreaterThan(8));
            Assert.That(steps.Substring(2), Does.Not.Contain("RR").And.Not.Contain("LL"), steps);
        }

        /// <summary>Turning the forearm over leaves its skin at the elbow in place and carries the wrist end all the way.</summary>
        [Test]
        public void TwistBones_SpreadTheTurnAlongTheLimb([Values("Body", "Player", "Dressed_Ronin")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                var animator = person.GetComponentInChildren<Animator>();
                var twist = new TwistBones(animator);
                Assert.That(twist.Limbs, Is.EqualTo(6));
                foreach (HumanBodyBones bone in new[] { HumanBodyBones.RightLowerArm, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftUpperLeg })
                {
                    Transform limb = animator.GetBoneTransform(bone), end = animator.GetBoneTransform(bone + 2);
                    Transform first = limb.Find($"Twist_{limb.name.Substring(limb.name.IndexOf(':') + 1)}_0");
                    twist.Apply();
                    Quaternion before = first.rotation, limbBefore = limb.rotation;
                    limb.rotation = Quaternion.AngleAxis(75f, end.position - limb.position) * limb.rotation;
                    twist.Apply();
                    Assert.That(Quaternion.Angle(before, first.rotation), Is.LessThan(1f), bone + " near end");
                    Assert.That(Quaternion.Angle(limbBefore, limb.rotation), Is.EqualTo(75f).Within(1f), bone + " far end");
                    Transform middle = limb.Find(first.name.Replace("_0", "_1"));
                    Assert.That(Quaternion.Angle(first.rotation, middle.rotation), Is.EqualTo(25f).Within(1f), bone + " one third");
                }
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>Every guard and every moment of every cut must be something a human body can do.</summary>
        [Test]
        public void EverySwordPose_IsHumanlyPossible([Values("Body", "Player", "BanditOld", "BanditBoss", "GuardOld", "GuardYoung", "CampCook", "CampGuard", "CampArcher", "Daikichi")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                WakeUp(person);
                var animator = person.GetComponentInChildren<Animator>();
                var sword = person.GetComponent<SwordAnimator>();
                animator.Rebind();
                animator.SetFloat("Duel", 1f);
                var report = new System.Text.StringBuilder();
                float worst = 0f;
                for (int angle = -180; angle <= 180; angle += 15)
                for (int step = -1; step <= 10; step++)
                {
                    BladeLine line = angle == 180 ? BladeLine.Thrust : BladeLine.At(angle);
                    if (step < 0 && line.IsThrust) continue;
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    sword.Show(step < 0 ? SwordPoses.Guard(line, 1f) : SwordPoses.Cut(line, step / 10f));
                    if (sword.Joints.Worst > 16f) report.AppendLine($"{line} {(step < 0 ? "guard" : "cut " + step * 10 + "%")}: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                for (int angle = -180; angle < 180; angle += 15)
                for (int step = 0; prefab is "Player" or "Body" && step <= 10; step++)
                {
                    BladeLine line = BladeLine.At(angle);
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    SwordPose great = SwordPoses.Cut(line, step / 10f, true);
                    Assert.That(great.Free, Is.EqualTo(angle == -180 ? 1f : 0f), "both hands, but for the cut straight from below");
                    sword.Show(great);
                    if (sword.Joints.Worst > 16f) report.AppendLine($"burning {line} {step * 10}%: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                animator.Update(.02f);
                sword.Joints.Worst = 0f;
                for (float cut = -1f; cut < 1.05f; cut += .25f)
                {
                    sword.Joints.Worst = 0f;
                    sword.Show(SwordPoses.Parts(cut));
                    if (sword.Joints.Worst > 16f) report.AppendLine($"parting {cut:0.00}: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                for (int step = 0; step <= 10; step++)
                {
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    SwordPose raised = SwordPose.Blend(SwordPoses.Lowered, SwordPoses.Beheld, step / 10f);
                    raised.Free = 1f; // nobody is there to fight: the left hand is not on the handle
                    sword.Show(raised);
                    if (sword.Joints.Worst > 16f) report.AppendLine($"beheld {step * 10}%: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                for (int step = 0; step <= 10; step++)
                {
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    SwordPose rests = SwordPose.Blend(SwordPoses.Ready, SwordPoses.Shouldered, step / 10f);
                    rests.Free = 1f;
                    sword.Show(rests);
                    if (sword.Joints.Worst > 16f) report.AppendLine($"to the shoulder {step * 10}%: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                // Into somebody who sits: drawn back beside the ribs, and forward and down.
                for (int step = 0; prefab == "Player" && step <= 20; step++)
                {
                    float back = step <= 10 ? step / 10f : 2f - step / 10f;
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    sword.Crouches = .08f * (1f - back);
                    SwordPose ahead = SwordPoses.StabAhead(new Vector3(0f, .46f, 1.02f), .1f, .72f, back);
                    sword.Show(step <= 10 ? SwordPose.Blend(SwordPoses.Ready, SwordPoses.StabAhead(new Vector3(0f, .46f, 1.02f), .1f, .72f, 1f), back) : ahead);
                    if (sword.Joints.Worst > 16f) report.AppendLine($"ahead {step}, drawn back {back:0.0}: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}");
                    worst = Mathf.Max(worst, sword.Joints.Worst);
                }
                // The last thrust: the hands turn, the sword goes up, and down into him.
                for (int step = 0; prefab == "Player" && step <= 30; step++)
                {
                    float turns = Mathf.Clamp01(step / 10f), over = Mathf.Clamp01(step / 10f - 1f), raised = 1f - Mathf.Clamp01(step / 10f - 2f);
                    animator.Update(.02f);
                    sword.Joints.Worst = 0f;
                    sword.Crouches = .08f * (1f - raised);
                    sword.Knife = turns;
                    SwordPose stab = SwordPose.Blend(SwordPoses.Changing, SwordPoses.Stab(new Vector3(0f, .13f, .70f), .13f, .72f, raised), over);
                    sword.Show(stab);
                    float off = Vector3.Distance(sword.Sword.position, person.transform.TransformPoint(stab.Guard));
                    if (sword.Joints.Worst > 16f || off > .05f) report.AppendLine($"turned {turns:0.0} over {over:0.0} raised {raised:0.0}: {sword.Joints.WorstJoint} {sword.Joints.Worst:0} {sword.Joints.WorstTurn.eulerAngles:0}, the guard {off * 100f:0} cm off");
                    worst = Mathf.Max(worst, Mathf.Max(sword.Joints.Worst, off * 320f));
                }
                Assert.That(worst, Is.LessThanOrEqualTo(16f), report.ToString());
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>Cloth is cloth in any pose of the sword: it does not stretch and the arms stay inside the sleeves.</summary>
        [Test]
        public void Clothes_DoNotStretch_AndStayAroundTheBody([Values("Player", "Ronin")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            var cloth = person.GetComponent<GarmentCloth>();
            try
            {
                WakeUp(person);
                Assert.That(cloth, Is.Not.Null);
                Invoke(cloth, "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                foreach (float angle in new[] { 0f, 90f, -90f, 180f })
                {
                    person.GetComponent<SwordAnimator>().Show(SwordPoses.Cut(BladeLine.At(angle), 1f));
                    cloth.Settle();
                    Assert.That(cloth.Stretched(out string thread), Is.LessThan(.05f), $"{thread} stretched at {angle}");
                    for (int piece = 0; piece < cloth.Pieces; piece++)
                    {
                        Assert.That(cloth.Slipped(piece), Is.Zero, $"rings of {cloth.PieceName(piece)} beside the limb at {angle}");
                        Vector3 elbow = animator.GetBoneTransform(cloth.PieceName(piece).EndsWith("Left") ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
                        float near = float.MaxValue;
                        for (int r = 0; r < cloth.Rows(piece); r++) for (int c = 0; c < cloth.Columns(piece); c++) near = Mathf.Min(near, Vector3.Distance(cloth.Point(piece, r, c), elbow));
                        Assert.That(near, Is.InRange(.04f, .12f), $"cloth at the elbow, {cloth.PieceName(piece)}, {angle}");
                    }
                }
            }
            finally { if (cloth != null) Invoke(cloth, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(target, null);

        /// <summary>The skirt hangs round both legs in every stride, does not stretch, and its pleats open for the leg and close again.</summary>
        [Test]
        public void Hakama_HangsRoundTheLegs_AndItsPleatsOpen([Values("Player", "Ronin", "Dressed_Ronin")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            var cloth = person.GetComponent<HangingCloth>();
            try
            {
                WakeUp(person);
                Assert.That(cloth, Is.Not.Null);
                Invoke(cloth, "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                Quaternion leftStands = left.rotation, rightStands = right.rotation;
                for (int i = 0; i < 60; i++) cloth.Advance(1f / 60f); // put on in a few steps, it comes to rest by itself
                float rested = Hem(cloth);
                cloth.Settle();
                float standing = Hem(cloth);
                Assert.That(rested, Is.EqualTo(standing).Within(standing * .05f), "at rest after a second");
                foreach (float stride in new[] { 15f, 28f, 0f })
                {
                    left.rotation = Quaternion.AngleAxis(-stride, person.transform.right) * leftStands;
                    right.rotation = Quaternion.AngleAxis(stride, person.transform.right) * rightStands;
                    cloth.Settle();
                    Assert.That(cloth.Escaped(), Is.Zero, $"legs beside the cloth, stride {stride}");
                    Assert.That(cloth.Stretched(), Is.LessThan(.05f), $"stride {stride}");
                    if (stride == 28f) Assert.That(Hem(cloth), Is.GreaterThan(standing * 1.03f), "pleats open");
                }
                Assert.That(Hem(cloth), Is.EqualTo(standing).Within(standing * .03f), "pleats close again");
            }
            finally { if (cloth != null) Invoke(cloth, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        /// <summary>Somebody who was not seen for a while comes back into view elsewhere, turned round and in another pose: the few steps of waking are enough for the clothes.</summary>
        [Test]
        public void Clothes_FitAtOnce_WhenSomebodyComesBackIntoView([Values("Player", "Ronin")] string prefab)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            var sleeves = person.GetComponent<GarmentCloth>();
            var skirt = person.GetComponent<HangingCloth>();
            try
            {
                WakeUp(person);
                Invoke(sleeves, "Awake");
                Invoke(skirt, "Awake");
                var animator = person.GetComponentInChildren<Animator>();
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                foreach (float angle in new[] { 0f, 90f, -90f })
                {
                    person.transform.SetPositionAndRotation(person.transform.position + new Vector3(20f, 0f, 7f), Quaternion.Euler(0f, 130f, 0f) * person.transform.rotation);
                    person.GetComponent<SwordAnimator>().Show(SwordPoses.Cut(BladeLine.At(angle), 1f));
                    left.rotation = Quaternion.AngleAxis(-25f, person.transform.right) * left.rotation;
                    right.rotation = Quaternion.AngleAxis(25f, person.transform.right) * right.rotation;
                    Invoke(sleeves, "Wake");
                    Invoke(skirt, "Wake");
                    float sleeve = sleeves.Stretched(out string thread), cloth = skirt.Stretched(out string where);
                    Debug.Log($"WAKE {prefab} {angle}: sleeves {sleeve:0.000} {thread}, skirt {cloth:0.000} {where}, legs out {skirt.Escaped()}");
                    Assert.That(sleeve, Is.LessThan(.25f), $"{thread} at {angle}");
                    Assert.That(cloth, Is.LessThan(.1f), $"{where} at {angle}");
                    Assert.That(skirt.Escaped(), Is.Zero, $"legs beside the cloth at {angle}");
                    for (int piece = 0; piece < sleeves.Pieces; piece++) Assert.That(sleeves.Slipped(piece), Is.Zero, $"{sleeves.PieceName(piece)} beside the arm at {angle}");
                }
            }
            finally { Invoke(sleeves, "OnDestroy"); Invoke(skirt, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        private static float Hem(HangingCloth cloth)
        {
            float round = 0f;
            for (int c = 0; c < cloth.Columns; c++) round += Vector3.Distance(cloth.Point(cloth.Rows - 1, c), cloth.Point(cloth.Rows - 1, c + 2)) * .5f;
            return round;
        }

        /// <summary>The same swing of the body moves light cloth more than heavy cloth.</summary>
        [Test]
        public void HeavyCloth_IsCalmerThanSilk()
        {
            float cotton = Flight("HeavyCotton"), silk = Flight("Silk");
            Debug.Log($"FABRIC hem lags {cotton * 100f:0.0} cm in cotton, {silk * 100f:0.0} cm in silk");
            Assert.That(silk, Is.GreaterThan(cotton * 1.5f));
        }

        /// <summary>How far the hem stays behind when the body is carried forward at a run.</summary>
        private static float Flight(string fabric)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Player.prefab"));
            var cloth = person.GetComponent<HangingCloth>();
            try
            {
                WakeUp(person);
                cloth.Fabric = AssetDatabase.LoadAssetAtPath<FabricDefinition>($"Assets/Game/Data/{fabric}.asset");
                Invoke(cloth, "Awake");
                float Behind()
                {
                    float z = 0f;
                    for (int c = 0; c < cloth.Columns; c++) z += person.transform.InverseTransformPoint(cloth.Point(cloth.Rows - 1, c)).z / cloth.Columns;
                    return z;
                }
                float before = Behind();
                for (int i = 0; i < 90; i++) { person.transform.position += person.transform.forward * (4.4f / 60f); cloth.Advance(1f / 60f); }
                return before - Behind();
            }
            finally { Invoke(cloth, "OnDestroy"); Object.DestroyImmediate(person); }
        }

        /// <summary>The recordings were made with the body turned sideways to a rifle; the steps must still go straight ahead.</summary>
        [Test]
        public void Steps_GoStraightAhead([Values(0f, 1f)] float duel, [Values(1.6f, 4.4f)] float speed)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Body.prefab"));
            try
            {
                var animator = person.GetComponentInChildren<Animator>();
                animator.Rebind();
                animator.SetFloat("Duel", duel);
                animator.SetFloat("Speed", speed);
                animator.SetFloat("PlayRate", 1f);
                Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips), left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                var stride = new Vector3[60];
                Vector3 mean = Vector3.zero;
                for (int i = 0; i < stride.Length; i++)
                {
                    animator.Update(.04f);
                    stride[i] = left.position - right.position;
                    mean += stride[i] / stride.Length;
                }
                float xx = 0f, zz = 0f, xz = 0f;
                foreach (Vector3 s in stride) { Vector3 d = s - mean; xx += d.x * d.x; zz += d.z * d.z; xz += d.x * d.z; }
                float angle = .5f * Mathf.Atan2(2f * xz, zz - xx) * Mathf.Rad2Deg;
                Debug.Log($"STEPS duel {duel} speed {speed}: {angle:0.0} degrees off, feet {-mean.x:0.00} m apart");
                Assert.That(angle, Is.EqualTo(0f).Within(6f));
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>Components do not start by themselves outside play mode.</summary>
        /// <summary>
        /// In one hand the sword goes where the wrist lets it. Swung through as in a fight, from any guard, the wrist must never come to its
        /// stop and turn the blade away from its cut.
        /// </summary>
        [Test]
        public void CutsWithOneHand_FlowWithoutTwistingTheWrist([Values(0, 1, 2)] int which, [Values(float.NaN, 0f, 90f, -90f, 180f)] float guard)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Body.prefab"));
            try
            {
                WakeUp(person);
                person.GetComponentInChildren<Animator>().Rebind();
                var body = person.GetComponent<SwordAnimator>();
                bool thrust = which == 1, great = which == 2;
                BladeLine line = thrust ? BladeLine.Thrust : BladeLine.Low;
                SwordPose from = float.IsNaN(guard) ? SwordPoses.Ready : SwordPoses.Guard(BladeLine.At(guard), 1f);
                body.Show(from);
                const float dt = 1f / 60f, windup = .46f, strike = .22f;
                float worst = 0f, when = 0f;
                for (float time = dt; time < windup + strike; time += dt)
                {
                    SwordPose pose = time < windup ? SwordPoses.Windup(from, line, Mathf.SmoothStep(0f, 1f, time / windup), great) : SwordPoses.Cut(line, (time - windup) / strike, great);
                    body.Show(pose, dt);
                    float off = Quaternion.Angle(person.transform.rotation * pose.Rotation, body.Sword.rotation);
                    if (time > windup && off > worst) { worst = off; when = (time - windup) / strike; }
                }
                Assert.That(worst, Is.LessThan(20f), $"at {when:P0} of the cut");
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>However the left arm is corrected by hand, the fist stays closed around the sword.</summary>
        [Test]
        public void Corrections_NeverPullTheLeftFistOff([Values(-60f, -20f, 20f, 60f)] float degrees, [Values(0, 1, 2)] int axis, [Values(BodyPart.LeftUpperArm, BodyPart.LeftLowerArm, BodyPart.LeftHand)] BodyPart part)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Body.prefab"));
            try
            {
                WakeUp(person);
                var animator = person.GetComponentInChildren<Animator>();
                var body = person.GetComponent<SwordAnimator>();
                animator.Rebind();
                body.Show(SwordPoses.Ready);
                Transform hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var blade = (Transform)typeof(SwordAnimator).GetField("_sword", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(body);
                Vector3 held = blade.position - blade.forward * .208f;
                Vector3 inHand = hand.InverseTransformPoint(held);
                var values = new float[Movements.Channels];
                values[Movements.Channel(part) + axis] = degrees;
                body.Lay(values, new Vector2(1f, 1f));
                Assert.That(Vector3.Distance(hand.TransformPoint(inHand), held), Is.LessThan(.006f));
            }
            finally { Object.DestroyImmediate(person); }
        }

        /// <summary>Every joint has only the movements a human one has, and stops at the end of each of them.</summary>
        [Test]
        public void EveryJoint_StopsAtTheEndOfItsRange()
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Body.prefab"));
            try
            {
                var animator = person.GetComponentInChildren<Animator>();
                animator.Rebind();
                var joints = new HumanJoints(animator);
                Assert.That(JointControl.Of(BodyPart.LeftLowerArm).Length, Is.EqualTo(1), "an elbow only opens and closes");
                Assert.That(JointControl.Of(BodyPart.RightLowerLeg).Length, Is.EqualTo(1), "a knee only opens and closes");
                Assert.That(JointControl.Of(BodyPart.RightIndex2).Length, Is.EqualTo(1), "a finger only bends");
                var wrong = new System.Text.StringBuilder();
                for (BodyPart part = BodyPart.Hips + 1; (int)part < Movements.AllParts; part++)
                    foreach (JointControl control in JointControl.Of(part))
                    {
                        HumanBodyBones bone = BodyEdit.BoneOf(control.Part);
                        if (animator.GetBoneTransform(bone) == null) continue;
                        joints.Range(bone, control.Axis, out float min, out float max);
                        foreach (float asked in new[] { -400f, 400f })
                        {
                            Vector3 angles = Vector3.zero;
                            angles[control.Axis] = asked;
                            joints.Turn(bone, angles);
                            float end = asked < 0f ? min : max, now = joints.Angles(bone)[control.Axis];
                            if (Mathf.Abs(now - end) > 1.5f) wrong.AppendLine($"{part} {control.Name}: asked {asked}, stopped at {now:0}, its end is {end:0}");
                        }
                        joints.Turn(bone, Vector3.zero);
                    }
                Assert.That(wrong.ToString(), Is.Empty);
            }
            finally { Object.DestroyImmediate(person); }
        }

        private static void WakeUp(GameObject person)
        {
            foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(Combatant), typeof(BodyAnimator), typeof(SwordAnimator) })
                part.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(person.GetComponent(part), null);
        }

        [Test]
        public void Character_InEveryStance_FacesForward([Values("Body", "Player", "Dressed_Ronin")] string prefab, [Values(0f, 1f)] float duel, [Values(0f, 1.6f, 4.4f)] float speed)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{prefab}.prefab"));
            try
            {
                var animator = person.GetComponentInChildren<Animator>();
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                Quaternion rest = Quaternion.Inverse(head.rotation);
                WakeUp(person);
                var body = person.GetComponent<SwordAnimator>();
                animator.Rebind();
                animator.SetFloat("Duel", duel);
                animator.SetFloat("Speed", speed);
                animator.SetFloat("PlayRate", 1f);
                Vector3 look = Vector3.zero, right = Vector3.zero;
                for (int i = 0; i < 20; i++)
                {
                    animator.Update(.1f);
                    body.Show(SwordPoses.Ready);
                    look += head.rotation * rest * Vector3.forward;
                    right += animator.GetBoneTransform(HumanBodyBones.RightUpperArm).position - animator.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
                }
                Assert.That(Vector3.Angle(look, Vector3.forward), Is.LessThan(35f), "head");
                Assert.That(Vector3.Angle(right, Vector3.right), Is.LessThan(25f), "shoulders");
            }
            finally { Object.DestroyImmediate(person); }
        }
    }
}
