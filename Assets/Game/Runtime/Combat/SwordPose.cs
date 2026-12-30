using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Where the sword is, relative to the fighter's feet and facing: guard position, blade and edge directions, torso twist.</summary>
    public struct SwordPose
    {
        public Vector3 Guard;
        public Quaternion Rotation;
        public float Twist;
        public float Lean;
        /// <summary>1 when the left hand has let go of the handle.</summary>
        public float Free;
        /// <summary>Where the free arm is: 1 raised in front of the chest, -1 its elbow pulled back. It stays bent all the way.</summary>
        public float Arm;
        /// <summary>How far the hips go ahead of the feet, metres.</summary>
        public float Step;

        public SwordPose(Vector3 guard, Vector3 blade, Vector3 edge, float twist, float lean = 0f)
        {
            Guard = guard;
            Rotation = Quaternion.LookRotation(blade, -edge);
            Twist = twist;
            Lean = lean;
            Free = Arm = Step = 0f;
        }

        public static SwordPose Blend(in SwordPose a, in SwordPose b, float t) => new SwordPose
        {
            Guard = Vector3.LerpUnclamped(a.Guard, b.Guard, t),
            Rotation = Quaternion.SlerpUnclamped(a.Rotation, b.Rotation, t),
            Twist = Mathf.LerpUnclamped(a.Twist, b.Twist, t),
            Lean = Mathf.LerpUnclamped(a.Lean, b.Lean, t),
            Free = Mathf.LerpUnclamped(a.Free, b.Free, t), Arm = Mathf.LerpUnclamped(a.Arm, b.Arm, t), Step = Mathf.LerpUnclamped(a.Step, b.Step, t)
        };

        /// <summary>One smooth curve from a through b (at half time) to c, without a corner at b.</summary>
        public static SwordPose Through(in SwordPose a, in SwordPose b, in SwordPose c, float t) =>
            Blend(Blend(a, b, t * 2f), Blend(b, c, t * 2f - 1f), Mathf.SmoothStep(0f, 1f, (t - .25f) * 2f));
    }

    /// <summary>The kenjutsu vocabulary: every stance and cut as a few key poses. x = right, y = up, z = forward, metres.</summary>
    public static class SwordPoses
    {
        public static readonly SwordPose Ready = Pose(.02f, 1.08f, .42f, -.05f, .50f, .86f, 0f, -.86f, .5f, 8f);
        /// <summary>At ease, in the right hand alone: the arm hangs, the point looks at the ground in front.</summary>
        public static readonly SwordPose Lowered = Pose(.225f, .82f, .17f, .05f, -.56f, .82f, 0f, -.82f, -.56f, 5f);
        /// <summary>A heavy weapon at rest: the right hand before the chest, the weight on the shoulder.</summary>
        public static readonly SwordPose Shouldered = Pose(.235f, 1.25f, .27f, .02f, .60f, -.80f, 0f, .80f, .60f, 4f);
        /// <summary>Held up before the face with one hand, flat side to the eyes: somebody looks at his own blade.</summary>
        public static readonly SwordPose Beheld = Pose(.13f, 1.27f, .37f, -.30f, .94f, .08f, -.80f, -.25f, .5f, 3f);
        /// <summary>The end of a sword drawn upwards: the hand before the right shoulder, the steel upright before the face, its edge to whoever comes. An arrow that meets it there goes to both sides of it.</summary>
        public static readonly SwordPose Parting = OneHanded(Pose(.185f, 1.25f, .44f, -.32f, .93f, .16f, 0f, -.17f, .98f, -8f, -3f));
        /// <summary>The small cut that splits the arrow, all in the plane in which it flies: -1 drawn back before it, 0 where the steel meets it, 1 gone through.</summary>
        /// <param name="trembles">Degrees the steel is shaken.</param>
        public static SwordPose Parts(float cut, float trembles = 0f)
        {
            SwordPose pose = Parting;
            float back = Mathf.Max(0f, -cut), on = Mathf.Max(0f, cut);
            pose.Rotation = Quaternion.AngleAxis(-30f * back + 15f * on + trembles, new Vector3(.945f, .325f, 0f)) * pose.Rotation;
            pose.Guard += new Vector3(.01f, -.07f, -.06f) * back + new Vector3(0f, .005f, .045f) * on;
            (pose.Twist, pose.Lean) = (pose.Twist + 7f * back - 4f * on, pose.Lean - 2f * back + 4f * on);
            return pose;
        }
        public static readonly SwordPose Staggered = Pose(.34f, 1.16f, .22f, .72f, .62f, .30f, .3f, -.6f, .7f, 26f, -12f);

        /// <summary>Balance lost: the sword hangs away from the body and nothing covers the chest.</summary>
        public static readonly SwordPose Opened = Pose(.33f, .92f, .27f, .60f, -.55f, .58f, .5f, -.4f, -.7f, 34f, 16f);

        /// <summary>Key poses are given for the right side at these angles; the left side mirrors them and everything between is blended.</summary>
        private static readonly float[] Angles = { 0f, 90f, 135f, 180f };

        private static readonly SwordPose[] Guards =
        {
            // Across the line of a cut from above: a blade that points at the opponent lies in the same plane and lets it through.
            Pose(.16f, 1.66f, .40f, -.94f, .04f, .34f, .1f, .9f, .4f, 6f, -4f),
            Pose(.29f, 1.22f, .38f, .10f, .97f, .20f, .9f, 0f, .4f, 24f),
            Pose(.20f, 1.02f, .42f, .68f, .45f, .55f, .6f, -.75f, -.1f, 26f, 4f),
            Pose(.20f, .92f, .46f, .82f, -.34f, .46f, -.3f, -.94f, -.17f, 20f, 8f)
        };

        /// <summary>A cut from below is swept aside: the blade comes from the left, low, and carries it off to the right.</summary>
        private static readonly SwordPose SweepFrom = Mirror(Guards[3]);
        /// <summary>Where the sweep ends when it has steel to throw away.</summary>
        private static readonly SwordPose SweptAside = Pose(.27f, 1.10f, .42f, .90f, .06f, .42f, .1f, -.98f, -.1f, 40f, 0f);

        // each cut: raised, passing through the target, finished
        private static readonly SwordPose[][] Cuts =
        {
            new[]
            {
                Pose(.05f, 1.72f, .12f, .05f, .62f, -.78f, 0f, .78f, .62f, 12f, -11f),
                Pose(0f, 1.44f, .62f, 0f, .42f, .91f, 0f, -.91f, .42f, 0f, 6f),
                Pose(-.01f, .94f, .54f, -.02f, -.35f, .94f, 0f, -.94f, -.35f, -6f, 19f)
            },
            new[]
            {
                Pose(.32f, 1.35f, .22f, .55f, .62f, -.56f, .75f, -.1f, .6f, 50f, -5f),
                Pose(.02f, 1.28f, .61f, -.02f, .10f, .99f, -1f, -.15f, 0f, 0f, 5f),
                Pose(-.24f, .97f, .46f, -.76f, -.28f, .59f, -.50f, -.82f, -.28f, -50f, 13f)
            },
            new[]
            {
                Pose(.26f, .92f, .26f, .80f, -.42f, .42f, .2f, .3f, .9f, 50f, 10f),
                Pose(.02f, 1.18f, .60f, 0f, .04f, 1f, -.75f, .65f, 0f, 0f, 5f),
                Pose(-.26f, 1.46f, .38f, -.58f, .66f, .48f, -.80f, -.58f, -.17f, -42f, -4f)
            },
            new[]
            {
                Pose(.06f, .90f, .42f, .16f, -.50f, .85f, 0f, .72f, .62f, 24f, 14f),
                Pose(.02f, 1.16f, .60f, 0f, .06f, 1f, 0f, 1f, -.06f, 0f, 4f),
                Pose(-.02f, 1.54f, .44f, -.05f, .86f, .50f, 0f, .50f, -.86f, -12f, -9f)
            }
        };

        /// <summary>The burning cut is made with the whole body: both hands, drawn back as far as the hips turn, and carried by a step until the shoulders have gone all the way round.</summary>
        private static readonly SwordPose[][] Great =
        {
            new[]
            {
                Stepped(Pose(.05f, 1.74f, .06f, .05f, .44f, -.90f, 0f, .90f, .44f, 20f, -16f), -.07f),
                Stepped(Pose(0f, 1.42f, .62f, 0f, .36f, .93f, 0f, -.93f, .36f, 0f, 10f), .08f),
                Stepped(Pose(-.03f, .84f, .50f, -.05f, -.55f, .84f, 0f, -.84f, -.55f, -14f, 28f), .13f)
            },
            new[]
            {
                Stepped(Pose(.33f, 1.36f, .16f, .48f, .52f, -.71f, .75f, -.1f, .6f, 64f, -6f), -.07f),
                Stepped(Pose(.02f, 1.26f, .61f, -.02f, .08f, .99f, -1f, -.15f, 0f, 0f, 8f), .08f),
                Stepped(Pose(-.27f, .94f, .40f, -.86f, -.28f, .43f, -.42f, -.82f, -.28f, -62f, 17f), .13f)
            },
            new[]
            {
                Stepped(Pose(.29f, .88f, .20f, .82f, -.42f, .22f, .2f, .3f, .9f, 64f, 15f), -.07f),
                Stepped(Pose(.02f, 1.18f, .60f, 0f, .04f, 1f, -.75f, .65f, 0f, 0f, 7f), .08f),
                Stepped(Pose(-.27f, 1.52f, .34f, -.62f, .70f, .34f, -.80f, -.58f, -.17f, -54f, -9f), .12f)
            },
            new[]
            {
                Stepped(Pose(.10f, .86f, .36f, .30f, -.50f, .78f, 0f, .72f, .62f, 38f, 18f), -.06f),
                Stepped(Pose(.02f, 1.16f, .60f, 0f, .06f, 1f, 0f, 1f, -.06f, 0f, 6f), .08f),
                Stepped(Pose(-.03f, 1.60f, .42f, -.08f, .90f, .42f, 0f, .42f, -.90f, -22f, -13f), .12f)
            }
        };

        // One hand reaches further than two. The left arm is raised bent in front of the chest, and its elbow pulled back brings the right shoulder forward.

        /// <summary>The point goes back over the right shoulder and round behind, so the blade already flies when the cut begins.</summary>
        private static readonly SwordPose Swing = OneHand(Pose(.36f, 1.36f, .12f, .12f, .52f, -.85f, .47f, .72f, .51f, 30f, -4f), .5f, -.04f);

        /// <summary>From behind the right hip, close past the knee, up through the opponent; the body leans away from its own cut.</summary>
        private static readonly SwordPose[] Rising =
        {
            OneHand(Pose(.44f, .86f, -.15f, .41f, -.19f, -.89f, .61f, -.66f, .43f, 46f, 9f), 1f, -.05f),
            OneHand(Pose(.15f, 1.07f, .68f, .08f, -.31f, .95f, -.31f, .89f, .34f, 0f, 3f), .1f, .07f),
            OneHand(Pose(.01f, 1.63f, .49f, -.09f, .91f, .40f, -.86f, .13f, -.49f, -30f, -17f), -1f, .06f)
        };

        /// <summary>The same with everything he has: lower, further round, and up to the tips of his toes.</summary>
        private static readonly SwordPose[] GreatRising =
        {
            OneHand(Pose(.44f, .84f, -.17f, .41f, -.22f, -.89f, .61f, -.66f, .43f, 58f, 15f), 1f, -.09f),
            OneHand(Pose(.15f, 1.07f, .69f, .08f, -.31f, .95f, -.31f, .89f, .34f, 0f, 5f), .1f, .10f),
            OneHand(Pose(.00f, 1.69f, .46f, -.12f, .95f, .28f, -.86f, .13f, -.49f, -42f, -20f), -1f, .12f)
        };

        /// <summary>The sword is drawn back past the ribs while the chest goes forward, then the whole side of the body follows it in.</summary>
        private static readonly SwordPose[] Thrusts =
        {
            OneHand(Pose(.33f, 1.07f, .00f, -.10f, .08f, .99f, .1f, -1f, .08f, 46f, -3f), 1f, -.10f),
            OneHand(Pose(.20f, 1.12f, .60f, -.08f, .08f, 1f, 0f, -1f, .08f, 2f, 7f), .1f, .07f),
            OneHand(Pose(.08f, 1.15f, 1.02f, -.05f, .08f, 1f, 0f, -1f, .08f, -38f, 13f), -1f, .15f)
        };

        /// <summary>The sword before the belly, point to the ground: here the hands change to the grip of a knife.</summary>
        public static readonly SwordPose Changing = Pose(.05f, 1.00f, .42f, 0f, -.84f, .54f, 0f, -.54f, -.84f, 0f, 6f);

        /// <summary>Over somebody who lies before him, the sword held like a knife: both fists high, the point straight down, and from there driven in with the weight of the body.</summary>
        /// <param name="wound">What the blade goes through, seen from him.</param>
        /// <param name="deep">So far the point goes on behind it.</param>
        /// <param name="raised">1 above him, 0 in him.</param>
        public static SwordPose Stab(Vector3 wound, float deep, float length, float raised)
        {
            Vector3 blade = Quaternion.Euler(81f, 0f, 0f) * Vector3.forward;
            Vector3 guard = wound + blade * (deep - length) + new Vector3(0f, .66f, -.06f) * raised;
            var pose = new SwordPose(guard, blade, Vector3.Cross(blade, Vector3.left), 0f, Mathf.Lerp(30f, 0f, raised));
            pose.Step = Mathf.Lerp(.05f, 0f, raised);
            return pose;
        }

        /// <summary>Into somebody who sits before him: both hands draw the sword back beside the ribs and push it forward and down, a step of the hips behind it.</summary>
        /// <param name="back">1 drawn back, 0 in him.</param>
        public static SwordPose StabAhead(Vector3 wound, float deep, float length, float back)
        {
            Vector3 blade = Quaternion.Euler(Mathf.Lerp(28f, 20f, back), 0f, 0f) * Vector3.forward, into = Quaternion.Euler(28f, 0f, 0f) * Vector3.forward;
            Vector3 guard = wound + into * (deep - length - .32f * back) + new Vector3(.13f, .04f, 0f) * back;
            var pose = new SwordPose(guard, blade, Vector3.Cross(blade, Vector3.left), 22f * back, Mathf.Lerp(20f, 5f, back));
            pose.Step = Mathf.Lerp(.10f, -.04f, back);
            return pose;
        }

        /// <summary>The blade held to the given side; <paramref name="extent"/> 0 rests it in the middle, point to the opponent.</summary>
        public static SwordPose Guard(BladeLine line, float extent)
        {
            Find(line, out int i, out float t);
            SwordPose pose = SwordPose.Blend(Guards[i], Guards[i + 1], t);
            // Above, the blade lies across, so it cannot meet its mirror in the middle: straight up belongs to the left, where
            // both arms have it easy, and a little to the right of that the point is turned over.
            // Straight down it is the same, and belongs to the right, where the sweep ends.
            float left = i == 0 ? Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(8f, 26f, line.Angle))
                : line.Angle < 0f ? Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(154f, 172f, -line.Angle)) : 0f;
            return SwordPose.Blend(Ready, SwordPose.Blend(pose, Mirror(pose), left), extent);
        }

        /// <summary>How much a guard is one against a cut from below, which is swept aside and not just met.</summary>
        public static float Sweeps(BladeLine line) => line.IsThrust ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(145f, 165f, Mathf.Abs(line.Angle)));

        /// <summary>The low guard in motion.</summary>
        /// <param name="swept">0 when the blade is still on the left, 1 when it has arrived.</param>
        /// <param name="thrown">How far it goes on to the right with the steel it met.</param>
        public static SwordPose Sweep(in SwordPose guard, float swept, float thrown) => SwordPose.Blend(SwordPose.Blend(SweepFrom, guard, swept), SweptAside, thrown);

        /// <param name="great">The burning cut, with the whole body.</param>
        public static SwordPose Raised(BladeLine line, bool great = false) => Key(line, 0, great);

        /// <summary>A cut straight from below is swung with one hand; the burning one only if it is really straight.</summary>
        private static bool Rises(BladeLine line, bool great) => !line.IsThrust && Mathf.Abs(line.Angle) > (great ? 168f : 157.5f);

        /// <summary>From wherever the sword is to where the cut begins; <paramref name="t"/> 0..1, a little over when it coils.</summary>
        public static SwordPose Windup(in SwordPose from, BladeLine line, float t, bool great = false)
        {
            if (Rises(line, great)) return SwordPose.Through(from, Swing, Key(line, 0, great), t);
            SwordPose raised = Key(line, 0, great);
            // From high to low the sword comes down in front of the body: straight across the chest the left arm has no room.
            float room = line.IsThrust || Mathf.Abs(line.Angle) <= 112.5f ? 0f : Mathf.InverseLerp(1.2f, 1.5f, from.Guard.y);
            return room <= 0f ? SwordPose.Blend(from, raised, t) : SwordPose.Through(from, SwordPose.Blend(SwordPose.Blend(from, raised, .5f), Ready, room), raised, t);
        }

        /// <summary>The blade along its cut; <paramref name="t"/> 0..1 gathers speed, is fastest at the target, and runs out.</summary>
        public static SwordPose Cut(BladeLine line, float t, bool great = false)
        {
            t = .8f * Mathf.SmoothStep(0f, 1f, t) + .2f * t * t;
            return SwordPose.Through(Key(line, 0, great), Key(line, 1, great), Key(line, 2, great), t);
        }

        private static SwordPose Key(BladeLine line, int key, bool great)
        {
            if (line.IsThrust) return Thrusts[key];
            if (Rises(line, great)) return (great ? GreatRising : Rising)[key];
            Find(line, out int i, out float t);
            SwordPose[][] cuts = great ? Great : Cuts;
            return Side(SwordPose.Blend(cuts[i][key], cuts[i + 1][key], t), line);
        }

        private static void Find(BladeLine line, out int index, out float t)
        {
            float angle = Mathf.Abs(line.Angle);
            index = angle < Angles[1] ? 0 : angle < Angles[2] ? 1 : 2;
            t = Mathf.InverseLerp(Angles[index], Angles[index + 1], angle);
        }

        /// <summary>
        /// Mirrors a right-hand pose for the left. Near straight up and straight down the two sides meet in the middle,
        /// so that carrying the blade across never makes it jump.
        /// </summary>
        private static SwordPose Side(SwordPose pose, BladeLine line)
        {
            float angle = Mathf.Abs(line.Angle), edge = Mathf.Min(angle, 180f - angle) / 25f;
            if (line.Angle >= 0f && edge >= 1f) return pose;
            float left = edge >= 1f ? 1f : line.Angle < 0f ? .5f + .5f * edge : .5f - .5f * edge;
            return SwordPose.Blend(pose, Mirror(pose), left);
        }

        private static SwordPose Mirror(SwordPose pose)
        {
            pose.Guard.x = -pose.Guard.x;
            pose.Rotation = new Quaternion(pose.Rotation.x, -pose.Rotation.y, -pose.Rotation.z, pose.Rotation.w);
            pose.Twist = -pose.Twist;
            return pose;
        }

        private static SwordPose OneHand(SwordPose pose, float arm, float step)
        {
            pose.Free = 1f;
            pose.Arm = arm;
            pose.Step = step;
            return pose;
        }

        private static SwordPose Stepped(SwordPose pose, float step) { pose.Step = step; return pose; }

        private static SwordPose OneHanded(SwordPose pose) { pose.Free = 1f; return pose; }

        private static SwordPose Pose(float x, float y, float z, float bx, float by, float bz, float ex, float ey, float ez, float twist, float lean = 0f) =>
            new SwordPose(new Vector3(x, y, z), new Vector3(bx, by, bz), new Vector3(ex, ey, ez), twist, lean);
    }
}
