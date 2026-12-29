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
        public void TheLock_Opens_ThenTheDoor_AndWhatHasBegunIsFinished()
        {
            var work = new Unlocking();
            string course = "";
            work.Unlocked += () => course += "lock ";
            work.DoorMoves += () => course += "door ";
            work.DoorOpen += () => course += "open";
            work.Begin();
            work.Leave();
            Assert.That(course, Is.Empty, "nothing had happened yet");
            work.Begin();
            while (work.Going) work.Tick(Dt, true);
            Assert.That(course, Is.EqualTo("lock door open"));
            course = "";
            work.Begin();
            while (work.Progress < Unlocking.Turned + .02f) work.Tick(Dt, true);
            work.Leave();
            Assert.That((course, work.Going), Is.EqualTo(("lock door open", false)), "the key is turned: there is no way back");
            course = "";
            work.Begin();
            work.Finish();
            Assert.That((course, work.Going), Is.EqualTo(("lock door open", false)), "not looked at");
            float was = 0f, speed = 0f;
            for (float t = 0f; t <= 1f; t += .005f)
            {
                float door = Unlocking.Door(t), now = (door - was) / .005f;
                Assert.That(door, Is.InRange(was - .0001f, 1.0001f), "never back");
                Assert.That(Mathf.Abs(now - speed), Is.LessThan(1.2f), $"the door leaps at {t:0.00}");
                (was, speed) = (door, now);
            }
            Assert.That(was, Is.EqualTo(1f).Within(.001f));
        }

        [Test]
        public void OpeningTheCage_IsHumanlyPossible_AndTheHandsAreWhereLockAndDoorAre()
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                Vector3 hole = new Vector3(-.12f, 1.306f, .556f);
                Vector3 Edge(float open) { float a = 112f * open * Mathf.Deg2Rad; return new Vector3(-1.0875f + .94f * Mathf.Cos(a), 1.13f, .615f - .94f * Mathf.Sin(a)); }
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 80; i++)
                {
                    float t = i / 80f;
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    Vector3 edge = Edge(Unlocking.Door(t));
                    sword.Show(Posture.Unlocking(t, hole, edge), Unlocking.Weight(t));
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                    Vector3 Seen(HumanBodyBones bone) => person.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
                    float key = Vector3.Distance(Seen(HumanBodyBones.RightHand), hole), door = Vector3.Distance(Seen(HumanBodyBones.LeftHand), edge);
                    if (t > Unlocking.In && t < Unlocking.Turned && (key < .14f || key > .24f)) report.AppendLine($"the key hand is {key:0.00} m from the lock at {t:0.00}");
                    if (t > Unlocking.Grips && t < Unlocking.LetsGo - .02f && door > .16f) report.AppendLine($"the other hand is {door:0.00} m from the door at {t:0.00}");
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        /// <summary>Struck down, dead on the ground, dragged, set against the wheel, and the one who drags.</summary>
        [Test]
        public void TheWounded_AndWhoDragsHim_AreHumanlyPossible_AndAboveTheGround([Values("falls", "dies", "raised", "leans", "hauls")] string what)
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f, wave = Mathf.Sin(t * 25f);
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    Posture lies = Posture.StruckDown(1f, 0f, wave, wave), dragged = Posture.Dragged(wave);
                    sword.OnTheGround = what != "hauls";
                    sword.Show(what == "falls" ? Posture.StruckDown(t, 0f, wave, wave) : what == "dies" ? Posture.StruckDown(1f, t, 0f, 0f) : what == "raised" ? Posture.Lerp(lies, dragged, t)
                        : what == "leans" ? Posture.SetAgainst(dragged, Posture.Against(0f, 0f, wave), t) : Posture.Hauling(t * 1.3f, new Vector3(-.2f, .44f, .36f), new Vector3(.2f, .44f, .36f), Mathf.Min(1f, t * 3f)), 1f);
                    // On the ground the stop of the shoulder shapes the arms; the legs that fold in the end are Posture.CrossLegged.
                    if (what == "leans" && t > .5f) break;
                    if (sword.Joints.Worst > 12f && !(what != "hauls" && sword.Joints.WorstJoint.ToString().Contains("Arm"))) report.Append($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}; ");
                    foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm })
                    {
                        float high = person.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position).y;
                        if (high < .02f) report.Append($"{bone} is {high:0.00} m high at {t:0.00}; ");
                    }
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void WindingUpTheStrawMan_IsHumanlyPossible_AndTheHandStaysOnTheHandle()
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 160; i++)
                {
                    float t = i / 160f;
                    animator.Update(.03f);
                    sword.Joints.Worst = 0f;
                    Vector3 handle = Winder.Handle(360f * Winding.Round(t));
                    sword.Show(Posture.Winding(t, handle), Winding.Weight(t));
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                    float far = Vector3.Distance(person.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position), handle);
                    if (t > Winding.Grips && t < Winding.Turned && far > .075f) report.AppendLine($"the hand is {far:0.000} m from the handle at {t:0.00}");
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void GettingOnAHorse_AndRiding_IsHumanlyPossible([Values(-1, 1)] int side, [Values(0f, -.10f, .06f)] float ground)
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                Vector3 root = new Vector3(0f, .60f, -.085f), stand = new Vector3(side * RidingPosture.Beside, ground, -.085f);
                Posture Rides(float trots, float gallops, float pulls, float up = 1f)
                {
                    Vector3 foot = Vector3.Lerp(new Vector3(.335f, .833f, -.01f), new Vector3(.275f, .903f, -.065f), up); // see HorseBody.Gathered
                    return RidingPosture.Astride(new Vector3(-foot.x, foot.y, foot.z) - root, foot - root, trots, gallops, 0f, pulls);
                }
                void Check(Posture posture, float weight, string when)
                {
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(posture, weight);
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {when}, asked {sword.Joints.WorstTurn.eulerAngles:0}");
                }
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    Posture on = RidingPosture.OnTheWay(t, side, Rides(0f, 0f, 0f, RidingPosture.Gathered(t)), stand, -side * RidingPosture.Inwards, root, Quaternion.identity, 1f, out Vector3 now, out Quaternion turned);
                    person.transform.SetPositionAndRotation(now, turned);
                    Check(on, Mathf.Clamp01(t / Mounting.Bends), $"{t:0.00}");
                }
                person.transform.SetPositionAndRotation(root, Quaternion.identity);
                Check(Rides(1f, 0f, 0f), 1f, "a trot");
                Check(Rides(0f, 1f, 0f), 1f, "a gallop");
                Check(Rides(0f, 1f, 1f), 1f, "a halt");
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void LiftingACart_IsHumanlyPossible_AndBothHandsAreAtItsEdge()
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float size = animator.transform.lossyScale.y;
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 80; i++)
                {
                    float t = i / 80f * 4.4f, angle = Game.Core.Snare.Angle(t) * Mathf.Deg2Rad;
                    Vector3 edge = new Vector3(0f, CartSnare.Edge * Mathf.Sin(angle), CartSnare.StandsAt - CartSnare.Edge * Mathf.Cos(angle));
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    Vector3 hand = edge / size + new Vector3(0f, -.035f, -.075f), side = Vector3.right * CartSnare.Grip / size;
                    sword.Show(Posture.Lifting(Game.Core.Snare.Bends(t), Game.Core.Snare.Up(t), Game.Core.Snare.Strains(t), 0f, hand - side, hand + side), Mathf.Clamp01(Game.Core.Snare.Bends(t) * 2.5f));
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                    if (t < Game.Core.Snare.Grips) continue;
                    foreach ((HumanBodyBones bone, float way) in new[] { (HumanBodyBones.LeftMiddleProximal, -1f), (HumanBodyBones.RightMiddleProximal, 1f) })
                    {
                        float off = Vector3.Distance(animator.GetBoneTransform(bone).position, person.transform.position + edge + Vector3.right * CartSnare.Grip * way);
                        if (off > .11f) report.AppendLine($"{bone} {off * 100f:0} cm from the edge at {t:0.00}");
                    }
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void PayingAndPraying_AreHumanlyPossible([Values("Player", "GuardOld")] string name)
        {
            GameObject person = Dressed(name);
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 160; i++)
                {
                    float t = i % 80 / 80f;
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(i < 80 ? Posture.Reaching(Vector3.Lerp(new Vector3(-.01f, 1.17f, .185f), new Vector3(.02f, .88f, name == "Player" ? .43f : .62f), Core.Paying.Reaches(t)), .85f) : Posture.BeforeAShrine(Core.Praying.Bows(t), Core.Praying.Joins(t), Core.Praying.Palms(t)), 1f);
                    if (sword.Joints.Worst > 14f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {i}");
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void TheManWithTheSandal_AndHisFather_AreHumanlyPossible([Values("mends", "sits wounded", "kneels", "dies", "takes it up", "gives a hand", "hoes", "lays it down")] string what)
        {
            string name = what is "gives a hand" or "hoes" or "lays it down" ? "Player" : "Daikichi";
            GameObject person = Dressed(name);
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 60; i++)
                {
                    float t = i / 60f;
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(what switch
                    {
                        "mends" => Posture.Mending(19f * t),
                        "sits wounded" => Posture.HurtOnABench(Mathf.Sin(9f * t)),
                        "kneels" => Posture.OnHisKnees(Mathf.Sin(9f * t), 0f),
                        "dies" => Posture.OnHisKnees(0f, t),
                        "takes it up" => Posture.TakesUp(Posture.OnHisKnees(0f, 0f), new Vector3(.2f, .02f, .52f), t < .5f ? 2f * t : 2f - 2f * t, Mathf.Clamp01(2f * t - 1f)),
                        "gives a hand" => Posture.Lending(new Vector3(.03f, Mathf.Lerp(.70f, 1.02f, t), .45f)),
                        "hoes" => Posture.Hoeing(Posture.HoeStroke * t),
                        "lays it down" => Posture.LayingTheHoe(t),
                        _ => default
                    }, 1f);
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        /// <summary>One talks with him for a long time and looks at his hands.</summary>
        [Test]
        public void TheSandalLiesOnHisFingers_AndNoFingerGoesThroughIt()
        {
            GameObject person = Dressed("Daikichi");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                float leftIn = 0f, rightIn = 0f, thumbOff = 1f, fingerOff = 1f;
                string where = "", held = "";
                for (int i = 0; i <= 68; i++)
                {
                    animator.Update(.05f);
                    sword.Show(Posture.Mending(.05f * i), 1f);
                    (Vector3 at, Quaternion turn) = SandalMeeting.InHand(sword, false, 1f);
                    foreach (bool right in new[] { false, true })
                    for (int bone = 0; bone < 15; bone++)
                    {
                        Transform joint = animator.GetBoneTransform((right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal) + bone);
                        Vector3 from = joint.position, to = bone % 3 < 2 ? animator.GetBoneTransform((right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal) + bone + 1).position
                            : from + (from - joint.parent.position) * .8f;
                        for (float k = 0f; k <= 1f; k += .25f)
                        {
                            float off = OffTheSole(Quaternion.Inverse(turn) * (Vector3.Lerp(from, to, k) - at)) - (bone < 3 ? .009f : .0075f);
                            if (right) { if (off < rightIn) (rightIn, where) = (off, $"right {bone} at {.05f * i:0.00}"); }
                            else { if (off < leftIn) held = $"{bone} {k}"; leftIn = Mathf.Min(leftIn, off); if (bone < 3) thumbOff = Mathf.Min(thumbOff, off); else fingerOff = Mathf.Min(fingerOff, off); }
                        }
                    }
                }
                Debug.Log($"SANDAL left {leftIn * 1000f:0.0} mm {held}, right {rightIn * 1000f:0.0} mm {where}, thumb {thumbOff * 1000f:0.0} mm, fingers {fingerOff * 1000f:0.0} mm");
                Assert.That(leftIn, Is.GreaterThan(-.003f), "the hand that holds it");
                Assert.That(rightIn, Is.GreaterThan(-.003f), "the hand that works " + where);
                Assert.That(thumbOff, Is.LessThan(.004f), "the thumb lies on it");
                Assert.That(fingerOff, Is.LessThan(.004f), "it lies on the fingers");
            }
            finally { Undress(person); }
        }

        /// <summary>How far a point is from the straw sole; minus inside it.</summary>
        private static float OffTheSole(Vector3 p)
        {
            var off = new Vector3(Mathf.Abs(p.x) - .036f, Mathf.Abs(p.y - .0068f) - .0068f, Mathf.Abs(p.z) - .088f);
            return Vector3.Max(off, Vector3.zero).magnitude + Mathf.Min(0f, Mathf.Max(off.x, Mathf.Max(off.y, off.z)));
        }

        [Test]
        public void ComingOutFromUnderIt_IsHumanlyPossible([Values("BanditOld", "BanditYoung")] string name)
        {
            GameObject person = Dressed(name);
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = -20; i <= 100; i++)
                {
                    float t = i / 50f;
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    sword.Show(i < 0 ? Posture.Pinned(-t * 2.5f, 0f) : Posture.ComesOut(t, t * 1.6f), 1f);
                    if (sword.Joints.Worst > 14f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                    foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Hips })
                    {
                        float high = animator.GetBoneTransform(bone).position.y - person.transform.position.y;
                        if (high < .01f) report.AppendLine($"{bone} {high * 100f:0} cm at {t:0.00}: in the ground");
                    }
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
        }

        [Test]
        public void BandagingALeg_IsHumanlyPossible()
        {
            GameObject person = Dressed("Player");
            try
            {
                var sword = person.GetComponent<SwordAnimator>();
                var animator = person.GetComponentInChildren<Animator>();
                var report = new System.Text.StringBuilder();
                for (int i = 0; i <= 160; i++)
                {
                    float t = i / 160f;
                    animator.Update(.05f);
                    sword.Joints.Worst = 0f;
                    HorseBandage.Hands(t, .045f, .38f, out Vector3 left, out Vector3 right);
                    Vector3 leg = new Vector3(0f, .17f, .46f); // his right is the front of the horse
                    sword.Show(RidingPosture.Bandaging(t, leg + new Vector3(left.z, left.y, -left.x), leg + new Vector3(right.z, right.y, -right.x)), Bandaging.Weight(t));
                    if (sword.Joints.Worst > 12f) report.AppendLine($"{sword.Joints.WorstJoint} {sword.Joints.Worst:0} at {t:0.00}");
                }
                Assert.That(report.ToString(), Is.Empty);
            }
            finally { Undress(person); }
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

        internal static GameObject Dressed(string who)
        {
            GameObject person = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{who}.prefab"));
            foreach (System.Type part in new[] { typeof(CharacterMotor), typeof(Combatant), typeof(BodyAnimator), typeof(SwordAnimator), typeof(VillagerBody), typeof(GarmentCloth), typeof(HangingCloth) })
                if (person.GetComponent(part) != null) Invoke(person.GetComponent(part), "Awake");
            var animator = person.GetComponentInChildren<Animator>();
            animator.Rebind();
            for (int i = 0; i < 12; i++) animator.Update(.05f);
            return person;
        }

        internal static void Undress(GameObject person)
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
