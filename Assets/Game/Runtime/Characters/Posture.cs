using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// How a body sits, kneels, lies or works: where hips, feet and wrists are, seen from the ground it is on. x right, y up, z ahead, in metres for
    /// the size of the shared skeleton. Written down as places, not as turns of joints, so that every size of person sits with the seat on the floor.
    /// </summary>
    public struct Posture
    {
        public struct Limb
        {
            /// <summary>The ankle or the wrist.</summary>
            public Vector3 At;
            /// <summary>Which way the knee or elbow points.</summary>
            public Vector3 Bend;
            /// <summary>How the foot is turned from standing flat.</summary>
            public Quaternion Turn;
            /// <summary>Degrees the forearm turns the palm over.</summary>
            public float Palm;
            /// <summary>How far the hand lies flat against something ahead: the wrist bent back, the palm to it, the fingers up. 0 as the arm hangs.</summary>
            public float Flat;
            /// <summary>Of a hand that lies flat: 0 against something ahead, 1 on top of something, the palm down and the fingers ahead.</summary>
            public float Pressed;
            /// <summary>Of a hand that lies flat: 0 against something ahead, 1 against the other hand.</summary>
            public float Inward;

            public static Limb Lerp(in Limb a, in Limb b, float t) => new Limb
            {
                At = Vector3.Lerp(a.At, b.At, t), Bend = Vector3.Slerp(a.Bend, b.Bend, t), Turn = Quaternion.Slerp(a.Turn, b.Turn, t), Palm = Mathf.Lerp(a.Palm, b.Palm, t), Flat = Mathf.Lerp(a.Flat, b.Flat, t), Pressed = Mathf.Lerp(a.Pressed, b.Pressed, t), Inward = Mathf.Lerp(a.Inward, b.Inward, t)
            };
        }

        public Vector3 Hips;
        /// <summary>Degrees each is bent forward from upright; minus is backwards.</summary>
        public float HipsPitch, ChestPitch, HeadPitch;
        /// <summary>Degrees: the hips to the left, turned to the right; the same for the shoulders. The back between them gives.</summary>
        public float HipsRoll, HipsYaw, ChestRoll, ChestYaw;
        public Limb LeftFoot, RightFoot, LeftHand, RightHand;
        /// <summary>How far the fingers close, 0..1.</summary>
        public float LeftCurl, RightCurl;

        public static Posture Lerp(in Posture a, in Posture b, float t) => new Posture
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t), HipsPitch = Mathf.Lerp(a.HipsPitch, b.HipsPitch, t), HipsRoll = Mathf.Lerp(a.HipsRoll, b.HipsRoll, t), HipsYaw = Mathf.Lerp(a.HipsYaw, b.HipsYaw, t), ChestRoll = Mathf.Lerp(a.ChestRoll, b.ChestRoll, t), ChestYaw = Mathf.Lerp(a.ChestYaw, b.ChestYaw, t), ChestPitch = Mathf.Lerp(a.ChestPitch, b.ChestPitch, t), HeadPitch = Mathf.Lerp(a.HeadPitch, b.HeadPitch, t),
            LeftFoot = Limb.Lerp(a.LeftFoot, b.LeftFoot, t), RightFoot = Limb.Lerp(a.RightFoot, b.RightFoot, t), LeftHand = Limb.Lerp(a.LeftHand, b.LeftHand, t), RightHand = Limb.Lerp(a.RightHand, b.RightHand, t),
            LeftCurl = Mathf.Lerp(a.LeftCurl, b.LeftCurl, t), RightCurl = Mathf.Lerp(a.RightCurl, b.RightCurl, t)
        };

        /// <summary>Everything higher by so much: a cushion, a mattress.</summary>
        public Posture Raised(float by)
        {
            Posture p = this;
            Vector3 up = Vector3.up * by;
            p.Hips += up; p.LeftFoot.At += up; p.RightFoot.At += up; p.LeftHand.At += up; p.RightHand.At += up;
            return p;
        }

        internal static Limb Foot(float x, float y, float z, Vector3 knee, float pitch, float yaw = 0f, float roll = 0f) => new Limb { At = new Vector3(x, y, z), Bend = knee, Turn = Quaternion.Euler(pitch, yaw, roll) };
        internal static Limb Hand(float x, float y, float z, Vector3 elbow, float palm = 0f) => new Limb { At = new Vector3(x, y, z), Bend = elbow, Turn = Quaternion.identity, Palm = palm };

        /// <summary>Seiza: on the knees, the seat on the heels, hands on the thighs.</summary>
        public static readonly Posture Kneeling = new Posture
        {
            Hips = new Vector3(0f, .30f, -.10f), HipsPitch = 4f, ChestPitch = 2f, HeadPitch = 3f, LeftCurl = .3f, RightCurl = .3f,
            LeftFoot = Foot(-.085f, .085f, -.17f, new Vector3(-.22f, .1f, 1f), 142f), RightFoot = Foot(.085f, .085f, -.17f, new Vector3(.22f, .1f, 1f), 142f),
            LeftHand = Hand(-.13f, .325f, .14f, new Vector3(-.45f, -.3f, -.9f), -65f), RightHand = Hand(.13f, .325f, .14f, new Vector3(.45f, -.3f, -.9f), -65f)
        };

        /// <summary>
        /// Agura: on the seat, legs folded inwards, the feet crossed before the body, hands on the knees. The feet are asked further in than a hip opens;
        /// <see cref="HumanJoints"/> stops the thigh, and where it stops is how it looks.
        /// </summary>
        public static readonly Posture CrossLegged = new Posture
        {
            Hips = new Vector3(0f, .135f, -.14f), HipsPitch = -12f, ChestPitch = 7f, HeadPitch = 4f, LeftCurl = .35f, RightCurl = .35f,
            LeftFoot = Foot(.10f, .085f, .20f, new Vector3(-1f, .42f, .35f), 20f, 50f, 40f), RightFoot = Foot(-.10f, .085f, .30f, new Vector3(1f, .42f, .35f), 20f, -50f, -40f),
            LeftHand = Hand(-.25f, .315f, .15f, new Vector3(-.6f, -.2f, -.8f), -65f), RightHand = Hand(.25f, .315f, .15f, new Vector3(.6f, -.2f, -.8f), -65f)
        };

        /// <summary>On a bench as high as a knee, whose edge is .37 m behind the body: nearer it cannot come while it stands.</summary>
        public static readonly Posture OnABench = new Posture
        {
            Hips = new Vector3(0f, .515f, -.58f), HipsPitch = -5f, ChestPitch = 5f, HeadPitch = 3f, LeftCurl = .3f, RightCurl = .3f,
            LeftFoot = Foot(-.13f, .119f, -.13f, new Vector3(-.16f, .2f, 1f), 0f, -9f), RightFoot = Foot(.14f, .119f, -.09f, new Vector3(.18f, .2f, 1f), 0f, 11f),
            LeftHand = Hand(-.14f, .625f, -.30f, new Vector3(-.5f, -.3f, -.9f), -65f), RightHand = Hand(.14f, .625f, -.30f, new Vector3(.5f, -.3f, -.9f), -65f)
        };

        public static Posture Of(SeatKind kind) => kind == SeatKind.Bench ? OnABench : kind == SeatKind.CrossLegged ? CrossLegged : Kneeling;

        /// <summary>On the back, the feet where the body looked while it sat, hands on the belly.</summary>
        public static readonly Posture Lying = new Posture
        {
            Hips = new Vector3(0f, .125f, -.02f), HipsPitch = -88f, ChestPitch = -88f, HeadPitch = -72f, LeftCurl = .3f, RightCurl = .3f,
            LeftFoot = Foot(-.12f, .10f, .82f, Vector3.up, -62f, -16f), RightFoot = Foot(.12f, .10f, .82f, Vector3.up, -62f, 16f),
            LeftHand = Hand(-.12f, .27f, -.14f, new Vector3(-1f, -.3f, .1f), -40f), RightHand = Hand(.10f, .27f, -.20f, new Vector3(1f, -.3f, .1f), -40f)
        };

        /// <summary>Bent over a row of plants, knees a little soft, both hands down between the leaves.</summary>
        public static readonly Posture BentOver = new Posture
        {
            Hips = new Vector3(0f, .76f, -.22f), HipsPitch = 42f, ChestPitch = 76f, HeadPitch = 48f, LeftCurl = .5f, RightCurl = .5f,
            LeftFoot = Foot(-.15f, .119f, .06f, new Vector3(-.2f, 0f, 1f), 0f, -8f), RightFoot = Foot(.16f, .119f, -.10f, new Vector3(.2f, 0f, 1f), 0f, 10f),
            LeftHand = Hand(-.13f, .40f, .42f, new Vector3(-.8f, .2f, -.5f)), RightHand = Hand(.13f, .40f, .42f, new Vector3(.8f, .2f, -.5f))
        };

        /// <summary>Down on the right knee, that foot on its toes, the right hand on the ground before him, the left one on the thigh.</summary>
        private static readonly Posture BentDown = new Posture
        {
            Hips = new Vector3(0f, .52f, 0f), HipsPitch = 18f, ChestPitch = 68f, HeadPitch = 36f, LeftCurl = .3f, RightCurl = .25f,
            LeftFoot = Foot(-.13f, .119f, .26f, new Vector3(-.25f, .1f, 1f), 0f, -8f), RightFoot = Foot(.12f, .23f, -.34f, new Vector3(.25f, 0f, 1f), 70f, 6f),
            LeftHand = Hand(-.17f, .53f, .22f, new Vector3(-.8f, .2f, -.6f), -65f), RightHand = Hand(.12f, .13f, .44f, new Vector3(.8f, .1f, -.5f))
        };

        internal static readonly Posture Upright = new Posture
        {
            Hips = new Vector3(0f, .925f, -.01f), HipsPitch = 0f, ChestPitch = 5f, HeadPitch = 17f, LeftCurl = .3f, RightCurl = .8f,
            LeftFoot = Foot(-.12f, .119f, .10f, new Vector3(-.15f, 0f, 1f), 0f, -8f), RightFoot = Foot(.12f, .119f, -.10f, new Vector3(.15f, 0f, 1f), 0f, 10f),
            LeftHand = Hand(-.23f, .84f, .10f, new Vector3(-.7f, 0f, -.8f)), RightHand = Hand(.10f, 1.10f, .30f, new Vector3(.8f, -.6f, -.3f), -30f)
        };

        /// <summary>Bends down, takes something from the ground, comes up with it and puts it into the fold of the kimono: the course of <see cref="Picking"/>.</summary>
        public static Posture PickingUp(float progress)
        {
            float holds = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Picking.Down * .85f, Picking.Has, progress)), up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Picking.Has + .03f, Picking.Up, progress));
            float pull = Between(progress, Picking.Has - .07f, Picking.Has - .01f, Picking.Has, Picking.Has + .06f), into = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Picking.Up - .04f, Picking.Away, progress));
            Posture p = Lerp(BentDown, Upright, up);
            p.RightCurl = Mathf.Lerp(p.RightCurl, .85f, holds);
            p.RightHand.At += new Vector3(.02f, .05f, -.05f) * pull + Vector3.forward * (.10f * Mathf.Sin(Mathf.PI * up));
            p.Hips.y += .025f * pull;
            p.RightHand.At = Vector3.Lerp(p.RightHand.At, new Vector3(-.01f, 1.17f, .185f), into);
            return p;
        }

        /// <summary>Down on both knees, thighs upright, toes on the ground, hands free: before something low that must not be touched by a knee.</summary>
        internal static readonly Posture OnBothKnees = new Posture
        {
            Hips = new Vector3(0f, .55f, -.08f), HipsPitch = 12f, ChestPitch = 34f, HeadPitch = 30f, LeftCurl = .3f, RightCurl = .25f,
            LeftFoot = Foot(-.12f, .21f, -.44f, new Vector3(-.22f, 0f, 1f), 70f, -6f), RightFoot = Foot(.12f, .21f, -.44f, new Vector3(.22f, 0f, 1f), 70f, 6f),
            LeftHand = Hand(-.15f, .50f, .16f, new Vector3(-.8f, .1f, -.6f), -65f), RightHand = Hand(.15f, .50f, .16f, new Vector3(.8f, .1f, -.6f), -65f)
        };

        /// <summary>On both knees beside the head of a dead animal: the right hand lies flat on its brow and is drawn down over the eye, the head stays bowed. The course of <see cref="LastService"/>.</summary>
        /// <param name="eye">Seen from him.</param>
        public static Posture ShuttingEyes(float progress, Vector3 eye)
        {
            float reaches = Rises(progress, LastService.Down * .7f, LastService.Lays), leaves = Rises(progress, LastService.Leaves, LastService.Rises + .04f), over = LastService.Strokes(progress), on = reaches * (1f - leaves);
            Posture p = OnBothKnees;
            float low = Mathf.InverseLerp(.50f, -.12f, eye.y) * on;
            p.HipsPitch += 40f * low;
            p.ChestPitch += 80f * low;
            p.ChestYaw -= 8f * on; // the shoulder goes with the hand
            p.HeadPitch += 62f * low + 10f * over * on;
            p.Hips += new Vector3(0f, -.06f, -.09f) * low;
            // From the brow, on his side of the eye, over it and off.
            Limb palm = Hand(eye.x + .02f, eye.y + Mathf.Lerp(.055f, -.015f, Mathf.Sin(Mathf.PI * over)), eye.z + Mathf.Lerp(-.16f, -.025f, over), new Vector3(.8f, .3f, -.5f));
            (palm.Flat, palm.Pressed) = (.72f, 1f); // a wrist bends back no further
            p.RightHand = Limb.Lerp(p.RightHand, palm, on);
            p.RightHand.At += Vector3.up * (.07f * Mathf.Sin(Mathf.PI * on));
            p.RightCurl = Mathf.Lerp(p.RightCurl, .12f, on);
            return p;
        }

        /// <summary>On both knees behind the back of a dead animal: the left hand lies on its flank, the right one draws the knife along it; later both hold the folded pelt and put it away at his side. The course of <see cref="Core.Skinning"/>.</summary>
        /// <param name="flank">The place he cuts, seen from him.</param>
        /// <param name="half">Half as wide as the folded pelt.</param>
        public static Posture Skinning(float progress, Vector3 flank, float half)
        {
            Core.Skinning.Knife(progress, out float along, out float lifted);
            bool done = progress >= Core.Skinning.Done;
            float on = done ? 0f : Rises(progress, Core.Skinning.Down * .6f, Core.Skinning.Cuts);
            Posture p = OnBothKnees;
            float low = Mathf.InverseLerp(.62f, .05f, flank.y) * on, leans = Mathf.Lerp(-2f, 2f, along) * on;
            p.HipsPitch += 38f * low + leans;
            p.ChestPitch += 46f * low + leans;
            p.HeadPitch += 22f * low;
            p.Hips += new Vector3(0f, -.05f, -.05f) * low;
            Limb rests = Hand(flank.x - .20f, flank.y + .055f, flank.z - .05f, new Vector3(-.8f, .3f, -.5f));
            (rests.Flat, rests.Pressed) = (Mathf.Lerp(.7f, 1f, Mathf.InverseLerp(.15f, .4f, flank.y)), 1f); // so low the wrist goes no further
            p.LeftHand = Limb.Lerp(p.LeftHand, rests, on);
            p.LeftCurl = Mathf.Lerp(p.LeftCurl, .15f, on);
            Limb cuts = Hand(flank.x + Mathf.Lerp(.24f, -.03f, along), flank.y + .085f + .07f * lifted, flank.z - Mathf.Lerp(.10f, .15f, along), new Vector3(.8f, .2f, -.5f), -20f);
            p.RightHand = Limb.Lerp(p.RightHand, cuts, on);
            p.RightCurl = Mathf.Lerp(p.RightCurl, .85f, done ? 0f : Rises(progress, 0f, Core.Skinning.Down));
            if (!done) return p;
            float puts = Rises(progress, Core.Skinning.Puts, Core.Skinning.Away), leaves = Rises(progress, Core.Skinning.Away, Core.Skinning.Rises);
            Vector3 held = Vector3.Lerp(new Vector3(0f, .66f, .34f), new Vector3(.10f, .50f, .20f), puts);
            p.ChestPitch += -14f * (1f - puts);
            Limb left = Hand(held.x - half, held.y, held.z - .05f, new Vector3(-.8f, -.2f, -.5f), 60f), right = Hand(held.x + half, held.y, held.z - .05f, new Vector3(.8f, -.2f, -.5f), 60f);
            (p.LeftHand, p.RightHand) = (Limb.Lerp(left, p.LeftHand, leaves), Limb.Lerp(right, p.RightHand, leaves));
            (p.LeftCurl, p.RightCurl) = (Mathf.Lerp(.45f, p.LeftCurl, leaves), Mathf.Lerp(.45f, p.RightCurl, leaves));
            return p;
        }

        /// <summary>
        /// Down on both knees before a chest, lifts its lid with both hands, holds it with the left one and takes something out with the right one: the course of <see cref="ChestOpening"/>.
        /// The lower it lies, the deeper he bends.
        /// </summary>
        /// <param name="edge">The middle of the edge of the lid, seen from him; it moves with the lid.</param>
        /// <param name="apart">How far to each side the hands take it.</param>
        /// <param name="thing">Where the thing lies, seen from him.</param>
        public static Posture OpeningAChest(float progress, Vector3 edge, float apart, Vector3 thing)
        {
            float down = Rises(progress, 0f, ChestOpening.Down), grips = Rises(progress, ChestOpening.Down * .6f, ChestOpening.Grips), over = Rises(progress, ChestOpening.Open - .02f, ChestOpening.In), up = Rises(progress, ChestOpening.Has + .03f, ChestOpening.Up), into = Rises(progress, ChestOpening.Up - .04f, ChestOpening.Away);
            float lid = ChestOpening.Lid(progress), leaves = Rises(progress, ChestOpening.Has, ChestOpening.Has + .10f);
            Posture p = OnBothKnees;
            float low = Mathf.InverseLerp(.42f, -.12f, Mathf.Lerp(edge.y, thing.y, over)) * grips;
            p.HipsPitch += 44f * low;
            p.ChestPitch += 66f * low;
            p.HeadPitch += 48f * low;
            p.Hips += new Vector3(0f, -.06f, -.09f) * low;
            // Shut he takes it from above, open from before.
            Vector3 wrist = edge + Vector3.Lerp(new Vector3(0f, .085f, -.085f), new Vector3(0f, -.02f, -.125f), lid);
            Limb left = Hand(wrist.x - apart, wrist.y, wrist.z, new Vector3(-.8f, .1f, -.5f)), right = Hand(wrist.x + apart, wrist.y, wrist.z, new Vector3(.8f, .1f, -.5f));
            p.LeftHand = Limb.Lerp(p.LeftHand, left, grips * (1f - leaves));
            p.LeftCurl = Mathf.Lerp(p.LeftCurl, .55f, grips * (1f - leaves));
            Limb inside = Hand(thing.x + .02f, thing.y + .115f, thing.z - .05f, new Vector3(.8f, .25f, -.4f));
            Limb reaches = Limb.Lerp(right, inside, over);
            reaches.At += Vector3.up * (.08f * Mathf.Sin(Mathf.PI * over)); // over the wall of the chest
            p.RightHand = Limb.Lerp(p.RightHand, reaches, grips);
            p = Lerp(p, Upright, Mathf.Max(up, 1f - down));
            p.RightHand.At += (Vector3.up * .06f + Vector3.forward * .06f) * Mathf.Sin(Mathf.PI * up);
            p.RightHand.At = Vector3.Lerp(p.RightHand.At, new Vector3(-.01f, 1.17f, .185f), into);
            p.RightCurl = Mathf.Lerp(Mathf.Lerp(.55f, .2f, Rises(progress, ChestOpening.Open, ChestOpening.Open + .05f)), .85f, Rises(progress, ChestOpening.In, ChestOpening.Has));
            return p;
        }

        /// <summary>
        /// Opens the lock of the cage and draws the door open: the course of <see cref="Game.Core.Unlocking"/>. The right hand has the key, the left one takes the door.
        /// </summary>
        /// <param name="hole">The keyhole, seen from him.</param>
        /// <param name="edge">Where the left hand takes the door, seen from him; it moves with the door.</param>
        public static Posture Unlocking(float progress, Vector3 hole, Vector3 edge)
        {
            Posture p = Upright;
            p.LeftCurl = .3f;
            float shown = Rises(progress, 0f, Core.Unlocking.Shows), near = Rises(progress, Core.Unlocking.Shows, Core.Unlocking.In - .06f), into = Rises(progress, Core.Unlocking.In - .06f, Core.Unlocking.In), turned = Core.Unlocking.Key(progress);
            float off = Rises(progress, Core.Unlocking.Turned + .02f, Core.Unlocking.Turned + .12f), takes = Between(progress, Core.Unlocking.Turned + .02f, Core.Unlocking.Grips, Core.Unlocking.LetsGo - .01f, Core.Unlocking.LetsGo + .10f), draws = Rises(progress, Core.Unlocking.Pulls, Core.Unlocking.LetsGo);
            Vector3 fold = new Vector3(-.01f, 1.17f, .185f), light = new Vector3(.10f, 1.22f, .32f), wrist = hole + new Vector3(.055f, -.035f, -.185f);
            Vector3 right = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(fold, light, shown), wrist + new Vector3(.015f, 0f, -.055f), near), wrist, into);
            Vector3 elbow = new Vector3(.75f, -.65f, -.35f);
            p.RightHand = Limb.Lerp(Hand(right.x, right.y, right.z, elbow, Mathf.Lerp(-35f, 38f, turned)), Hand(.24f, .86f, .12f, new Vector3(.7f, 0f, -.8f)), off);
            p.RightCurl = Mathf.Lerp(.85f, .3f, Rises(progress, Core.Unlocking.Turned, Core.Unlocking.Turned + .04f));
            p.LeftHand = Limb.Lerp(p.LeftHand, Hand(edge.x - .02f, edge.y - .02f, edge.z - .085f, new Vector3(-.7f, -.6f, -.4f), -12f), takes);
            p.LeftCurl = Mathf.Lerp(.3f, .8f, takes * Rises(progress, Core.Unlocking.Grips - .04f, Core.Unlocking.Grips));
            float bent = near * (1f - off);
            p.ChestPitch += 9f * bent - 3f * draws * takes;
            p.HeadPitch = Mathf.Lerp(26f, 8f, off);
            p.HipsPitch += 3f * bent;
            p.Hips += new Vector3(-.015f * takes, 0f, -.035f * draws * takes);
            return p;
        }

        private static float Rises(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>Stands before a gate, both hands under its bar, and lifts it: 0 the bar lies, 1 it is off.</summary>
        public static Posture LiftsABar(float up)
        {
            Posture p = Upright;
            (p.ChestPitch, p.HeadPitch, p.LeftCurl, p.RightCurl) = (Mathf.Lerp(12f, 2f, up), Mathf.Lerp(14f, 2f, up), .75f, .75f);
            float y = Mathf.Lerp(1.37f, 1.62f, up), z = Mathf.Lerp(.40f, .34f, up);
            p.LeftHand = Hand(-.27f, y, z, new Vector3(-.7f, -.8f, -.2f), 60f);
            p.RightHand = Hand(.27f, y, z, new Vector3(.7f, -.8f, -.2f), 60f);
            return p;
        }

        /// <summary>Lifts the edge of something heavy with both hands, out of the knees: the course of <see cref="Core.Snare"/>.</summary>
        /// <param name="bent">0 he stands, 1 he is down at it.</param>
        /// <param name="up">How far he has straightened with it.</param>
        /// <param name="left">Where the hands are under the edge, seen from him.</param>
        public static Posture Lifting(float bent, float up, float strains, float shakes, Vector3 left, Vector3 right)
        {
            Posture low = Upright, high = Upright;
            (low.Hips, low.HipsPitch, low.ChestPitch, low.HeadPitch) = (new Vector3(0f, .60f, -.24f), 24f, 50f, 26f);
            (high.Hips, high.HipsPitch, high.ChestPitch, high.HeadPitch) = (new Vector3(0f, .84f, .02f), 10f, 24f, 14f);
            foreach (int side in new[] { -1, 1 })
            {
                Limb foot = Foot(.19f * side, .119f, side < 0 ? .05f : -.10f, new Vector3(.38f * side, 0f, 1f), 0f, 16f * side);
                if (side < 0) low.LeftFoot = high.LeftFoot = foot; else low.RightFoot = high.RightFoot = foot;
            }
            Posture p = Lerp(Upright, Lerp(low, high, up), bent);
            p.Hips.y += .006f * shakes * strains;
            p.ChestPitch += 1.2f * shakes * strains;
            p.HeadPitch -= 5f * strains * bent;
            Vector3 hang = new Vector3(.24f, .84f, .12f);
            p.LeftHand = Limb.Lerp(Hand(-hang.x, hang.y, hang.z, new Vector3(-.6f, 0f, -.8f)), Hand(left.x, left.y, left.z, new Vector3(-.75f, .15f, -.6f), 55f), bent);
            p.RightHand = Limb.Lerp(Hand(hang.x, hang.y, hang.z, new Vector3(.6f, 0f, -.8f)), Hand(right.x, right.y, right.z, new Vector3(.75f, .15f, -.6f), 55f), bent);
            p.LeftCurl = p.RightCurl = Mathf.Lerp(.3f, .75f, bent);
            return p;
        }

        /// <summary>On his belly, something heavy on his back: propped on the left forearm, the other hand reaching for whoever comes.</summary>
        /// <param name="calls">0 his arm lies there, 1 it is stretched out.</param>
        public static Posture Pinned(float calls, float breath) => new Posture
        {
            Hips = new Vector3(0f, .15f, 0f), HipsPitch = 86f, ChestPitch = 66f - 2f * breath, HeadPitch = 34f - 8f * calls, LeftCurl = .35f, RightCurl = Mathf.Lerp(.35f, .1f, calls),
            LeftFoot = Foot(-.13f, .10f, -.88f, new Vector3(-.3f, -1f, .1f), 150f, -14f), RightFoot = Foot(.15f, .10f, -.87f, new Vector3(.3f, -1f, .1f), 150f, 14f),
            LeftHand = Hand(-.14f, .07f, .66f, new Vector3(-.9f, -.35f, -.2f), -40f), RightHand = Hand(.25f, Mathf.Lerp(.07f, .30f, calls) + .02f * breath, Mathf.Lerp(.70f, .84f, calls), new Vector3(.8f, -.5f, -.2f), -30f)
        };

        /// <summary>On hands and knees, going forward.</summary>
        /// <param name="walked">Metres.</param>
        public static Posture Creeping(float walked)
        {
            float a = Mathf.Sin(walked * 7.5f), b = Mathf.Cos(walked * 7.5f);
            return new Posture
            {
                Hips = new Vector3(.015f * b, .45f, -.06f), HipsPitch = 76f, ChestPitch = 80f, HeadPitch = 62f, ChestRoll = 3f * b, LeftCurl = .15f, RightCurl = .15f,
                LeftFoot = Foot(-.13f, .10f, -.50f + .11f * a, new Vector3(-.12f, -1f, .55f), 138f), RightFoot = Foot(.13f, .10f, -.50f - .11f * a, new Vector3(.12f, -1f, .55f), 138f),
                LeftHand = Hand(-.19f, .09f + .05f * Mathf.Max(0f, b), .38f - .10f * a, new Vector3(-.6f, .1f, -.8f), -30f), RightHand = Hand(.19f, .09f + .05f * Mathf.Max(0f, -b), .38f + .10f * a, new Vector3(.6f, .1f, -.8f), -30f)
            };
        }

        /// <summary>From under the thing to the feet: 0 he lies, 1 he creeps, 2 he stands.</summary>
        public static Posture ComesOut(float t, float walked)
        {
            if (t < 1f)
            {
                float up = Rises(t, 0f, .30f);
                Posture p = Lerp(Pinned(0f, 0f), Creeping(walked), up);
                p.Hips.y += .15f * Mathf.Sin(Mathf.PI * up); // the seat goes up first, then the knees find room under him
                return p;
            }
            return t < 1.5f ? Lerp(Creeping(walked), BentDown, Rises(t, 1f, 1.5f)) : Lerp(BentDown, Upright, Rises(t, 1.5f, 2f));
        }

        /// <summary>The right hand reaches for a place before him, on a table, and the body goes after it.</summary>
        /// <param name="wrist">Where the wrist is, seen from him.</param>
        public static Posture Reaching(Vector3 wrist, float curl)
        {
            Posture p = Upright;
            float far = Mathf.InverseLerp(.26f, .62f, wrist.z);
            p.RightHand = Hand(wrist.x, wrist.y, wrist.z, new Vector3(.8f, -.5f, -.45f), Mathf.Lerp(-30f, -60f, far));
            p.RightCurl = curl;
            (p.HipsPitch, p.ChestPitch, p.HeadPitch) = (9f * far, Mathf.Lerp(5f, 31f, far), Mathf.Lerp(17f, 20f, far));
            p.Hips += new Vector3(0f, -.012f, -.055f) * far;
            return p;
        }

        /// <summary>Before a shrine: the course of <see cref="Core.Praying"/>.</summary>
        /// <param name="bows">How deep he bows.</param>
        /// <param name="joins">How far the hands are up before his breast.</param>
        /// <param name="palms">How far the palms lie against each other.</param>
        public static Posture BeforeAShrine(float bows, float joins, float palms)
        {
            Posture p = Upright;
            p.RightCurl = p.LeftCurl = Mathf.Lerp(.15f, 0f, joins);
            Limb left = Hand(-.15f, .80f, .15f, new Vector3(-.7f, 0f, -.8f), -20f), right = Hand(.15f, .80f, .15f, new Vector3(.7f, 0f, -.8f), -20f);
            float apart = Mathf.Lerp(.10f, .027f, palms);
            Limb leftJoined = Hand(-apart, 1.14f, .235f, new Vector3(-.8f, -.9f, -.25f)), rightJoined = Hand(apart, 1.14f, .235f, new Vector3(.8f, -.9f, -.25f));
            (leftJoined.Flat, rightJoined.Flat, leftJoined.Inward, rightJoined.Inward) = (1f, 1f, 1f, 1f);
            left.Inward = right.Inward = 1f;
            p.LeftHand = Limb.Lerp(left, leftJoined, joins);
            p.RightHand = Limb.Lerp(right, rightJoined, joins);
            p.LeftHand.Flat = p.RightHand.Flat = palms; // the forearms come up first, then the palms meet
            p.HipsPitch = 26f * bows;
            p.ChestPitch = 3f + 40f * bows;
            p.HeadPitch = 8f + 26f * Mathf.Max(bows, joins * .5f);
            p.Hips += new Vector3(0f, -.02f, -.13f) * bows;
            return p;
        }

        /// <summary>Both hands flat against a door before him, the weight behind them.</summary>
        public static Posture Pushing
        {
            get
            {
                Posture p = Upright;
                (p.ChestPitch, p.HeadPitch, p.LeftCurl, p.RightCurl) = (20f, 8f, .05f, .05f);
                p.LeftHand = Hand(-.17f, 1.22f, .47f, new Vector3(-.6f, -.9f, -.2f));
                p.RightHand = Hand(.17f, 1.22f, .47f, new Vector3(.6f, -.9f, -.2f));
                p.LeftHand.Flat = p.RightHand.Flat = 1f;
                return p;
            }
        }

        /// <summary>Winds something up with a handle before him: the course of <see cref="Game.Core.Winding"/>. The right hand goes round with the handle, and the body helps.</summary>
        /// <param name="handle">Where it is held, seen from him.</param>
        public static Posture Winding(float progress, Vector3 handle)
        {
            Posture p = Upright;
            float takes = Between(progress, .02f, Core.Winding.Grips, Core.Winding.Turned, Core.Winding.Turned + .09f), low = Mathf.InverseLerp(1.16f, .84f, handle.y);
            p.RightHand = Limb.Lerp(p.RightHand, Hand(handle.x + .045f, handle.y + .045f, handle.z - .075f, new Vector3(.9f, -.35f, -.35f), 60f), takes);
            p.RightCurl = Mathf.Lerp(.25f, .85f, Rises(progress, Core.Winding.Grips - .05f, Core.Winding.Grips)) * takes;
            p.ChestPitch += takes * Mathf.Lerp(9f, 21f, low);
            p.HeadPitch += takes * 14f;
            p.HipsPitch += takes * Mathf.Lerp(2f, 7f, low);
            p.Hips += takes * new Vector3((handle.x - .02f) * .14f, -.035f * low, -.03f * low);
            return p;
        }

        // ------------------------------------------------ the band on the road
        /// <summary>Only the arms: the left hand pressed on a wound in the side, the right one hanging, the back bent over it.</summary>
        public static readonly Posture Wounded = new Posture
        {
            ChestPitch = 19f, HeadPitch = 12f, LeftCurl = .35f, RightCurl = .4f,
            LeftHand = Hand(.06f, 1.04f, .20f, new Vector3(-.8f, -.5f, -.1f), -50f), RightHand = Hand(.27f, .80f, .17f, new Vector3(.6f, 0f, -.8f))
        };

        // ------------------------------------------------ the man with the sandal
        /// <summary>On a trunk beside the road, bent over a small sandal: it lies on the fingers of the left hand under the thumb, the right one draws the straw through and pulls.</summary>
        public static Posture Mending(float time)
        {
            Posture p = OnABench;
            float t = Mathf.Repeat(time, 3.4f), pulls = Between(t, 1.0f, 2.1f, 2.5f, 3.3f), looks = Between(Mathf.Repeat(time, 19f), 13f, 14.2f, 16f, 17.4f);
            (p.ChestPitch, p.HeadPitch) = (Mathf.Lerp(23f, 15f, looks), Mathf.Lerp(44f, 20f, looks));
            p.LeftHand = Hand(-.125f, .745f, -.225f, new Vector3(-.9f, -.35f, -.3f), 85f);
            p.RightHand = Hand(.178f + .08f * pulls + .006f * Mathf.Sin(time * 7f) * (1f - pulls), .815f + .09f * pulls, -.200f - .03f * pulls, new Vector3(.9f, -.35f, -.3f), -20f);
            (p.LeftCurl, p.RightCurl) = (.55f, .75f);
            return p;
        }

        /// <summary>He sits there wounded, the left hand on his side.</summary>
        public static Posture HurtOnABench(float breath)
        {
            Posture p = OnABench;
            (p.ChestPitch, p.HeadPitch) = (21f + 1.8f * breath, 27f + breath);
            p.LeftHand = Hand(.03f, .765f + .005f * breath, -.395f, new Vector3(-.9f, -.4f, .1f), -50f);
            p.LeftCurl = .35f;
            return p;
        }

        /// <summary>Beaten, on his knees: the seat sinks on the heels, one hand on the wound, the other lies open on the thigh. Dead only the back still holds him.</summary>
        public static Posture OnHisKnees(float breath, float dead)
        {
            Posture p = Kneeling;
            (p.ChestPitch, p.HeadPitch) = (Mathf.Lerp(17f, 27f, dead) + 2f * breath * (1f - dead), Mathf.Lerp(26f, 52f, dead));
            p.LeftHand = Limb.Lerp(Hand(.05f, .51f + .006f * breath, .095f, new Vector3(-.9f, -.4f, .1f), -50f), p.LeftHand, dead);
            (p.LeftCurl, p.RightCurl) = (.35f, .12f);
            return p;
        }

        /// <summary>On his knees he bends to something before him, and brings it to the fold of his kimono.</summary>
        /// <param name="lies">Where it lies, seen from him.</param>
        public static Posture TakesUp(Posture knees, Vector3 lies, float down, float up)
        {
            knees.ChestPitch += 26f * down; knees.HipsPitch += 9f * down; knees.HeadPitch += 10f * down;
            Limb rests = knees.RightHand, low = Hand(lies.x + .02f, lies.y + .13f, lies.z - .10f, new Vector3(.9f, .1f, -.5f), 10f), fold = Hand(.03f, .74f, .17f, new Vector3(.9f, -.4f, -.2f), -30f);
            knees.RightHand = Limb.Lerp(Limb.Lerp(rests, low, down), fold, up);
            knees.RightCurl = Mathf.Lerp(knees.RightCurl, .6f, Mathf.Max(down, up));
            return knees;
        }

        /// <summary>The right hand goes out to somebody lower, or higher, and the back with it.</summary>
        /// <param name="wrist">Where the wrist is, seen from him.</param>
        public static Posture Lending(Vector3 wrist)
        {
            Posture p = Reaching(wrist, .45f);
            float low = Mathf.InverseLerp(1.05f, .60f, wrist.y);
            p.HipsPitch += 11f * low; p.ChestPitch += 20f * low; p.HeadPitch += 6f * low;
            p.Hips += new Vector3(0f, -.05f, -.07f) * low;
            return p;
        }

        /// <summary>In the field with a hoe: it is lifted slowly, falls, and is drawn back through the earth.</summary>
        public static Posture Hoeing(float time)
        {
            float t = Mathf.Repeat(time, HoeStroke) / HoeStroke, up = t < .55f ? Mathf.SmoothStep(0f, 1f, t / .55f) : 1f - Mathf.Pow(Mathf.InverseLerp(.55f, .70f, t), 2f), drawn = Between(t, .74f, .98f, .99f, 1f) * (1f - up);
            Posture p = BentOver;
            (p.Hips, p.HipsPitch, p.ChestPitch, p.HeadPitch) = (new Vector3(0f, .83f, -.13f), 21f, Mathf.Lerp(45f, 23f, up), Mathf.Lerp(40f, 30f, up));
            p.LeftFoot = Foot(-.13f, .119f, .16f, new Vector3(-.2f, 0f, 1f), 0f, -8f);
            p.RightFoot = Foot(.15f, .119f, -.16f, new Vector3(.2f, 0f, 1f), 0f, 14f);
            p.RightHand = Limb.Lerp(Hand(.11f, .80f, .17f, new Vector3(.9f, .1f, -.5f)), Hand(.13f, .93f, .22f, new Vector3(.9f, -.2f, -.4f)), up);
            p.LeftHand = Limb.Lerp(Hand(-.03f, .60f, .42f, new Vector3(-.8f, .1f, -.4f)), Hand(-.02f, 1.00f, .53f, new Vector3(-.8f, -.5f, -.2f)), up);
            Vector3 back = new Vector3(0f, .015f, -.09f) * drawn;
            p.RightHand.At += back; p.LeftHand.At += back;
            p.LeftCurl = p.RightCurl = .85f;
            return p;
        }
        /// <summary>Seconds from one blow of the hoe to the next.</summary>
        public const float HoeStroke = 3.1f;

        /// <summary>From standing with the hoe to laying it on the ground before him, and the same backwards.</summary>
        public static Posture LayingTheHoe(float down)
        {
            Posture low = BentOver;
            (low.Hips, low.HipsPitch, low.ChestPitch, low.HeadPitch) = (new Vector3(0f, .70f, -.24f), 42f, 78f, 50f);
            low.RightHand = Hand(.15f, .24f, .30f, new Vector3(.8f, .2f, -.5f));
            low.LeftHand = Hand(-.12f, .22f, .52f, new Vector3(-.8f, .2f, -.5f));
            low.LeftCurl = low.RightCurl = .8f;
            return Lerp(Hoeing(0f), low, Mathf.SmoothStep(0f, 1f, down));
        }

        private static readonly Posture Dropped = new Posture
        {
            Hips = new Vector3(0f, .15f, 0f), HipsPitch = -16f, ChestPitch = 8f, HeadPitch = 20f, LeftCurl = .35f, RightCurl = .1f,
            LeftFoot = Foot(-.13f, .125f, .62f, new Vector3(-.25f, 1f, .5f), 0f, -10f), RightFoot = Foot(.15f, .125f, .66f, new Vector3(.3f, 1f, .5f), 0f, 14f),
            LeftHand = Hand(.05f, .36f, .15f, new Vector3(-.9f, -.4f, .1f), -50f), RightHand = Hand(.33f, .10f, -.16f, new Vector3(.6f, 0f, -.8f), -50f)
        };

        /// <summary>Struck down: he drops on his seat, one hand on the wound, the other behind him, sinks back and lies there, one knee drawn up.</summary>
        /// <param name="fallen">0 he sits, 1 he lies.</param>
        /// <param name="breath">-1..1, heavy; the drawn-up leg does not lie still either.</param>
        public static Posture StruckDown(float fallen, float dead, float breath, float writhes)
        {
            var hurt = new Posture
            {
                Hips = new Vector3(0f, .125f, 0f), HipsPitch = -87f, ChestPitch = -84f, HeadPitch = -66f, LeftCurl = .35f, RightCurl = .3f,
                LeftFoot = Foot(-.13f, .115f, .47f, new Vector3(-.35f, 1f, .3f), -4f, -12f), RightFoot = Foot(.15f, .09f, .80f, new Vector3(.4f, 1f, 0f), -58f, 26f),
                LeftHand = Hand(.02f, .285f, -.20f, new Vector3(-.8f, -.3f, .4f), -45f), RightHand = Hand(.38f, .10f, -.10f, new Vector3(1f, .1f, 0f), -20f)
            };
            hurt.ChestPitch += 2f * breath + 4f * writhes; hurt.HeadPitch += 6f * writhes;
            hurt.LeftHand.At.y += .008f * breath; hurt.LeftFoot.At.z += .05f * writhes;
            Posture gone = hurt;
            (gone.HipsPitch, gone.ChestPitch, gone.HeadPitch, gone.LeftCurl) = (-88f, -88f, -76f, .25f);
            gone.LeftFoot = Foot(-.14f, .09f, .80f, new Vector3(-.4f, 1f, 0f), -58f, -30f);
            gone.LeftHand = Hand(-.38f, .10f, -.12f, new Vector3(-1f, .1f, 0f), -20f);
            return Lerp(Dropped, Lerp(hurt, gone, dead), fallen);
        }

        /// <summary>Held up under the arms and pulled: he half sits, the heels drag, the head rolls.</summary>
        public static Posture Dragged(float rolls) => new Posture
        {
            Hips = new Vector3(0f, .135f, 0f), HipsPitch = -52f, ChestPitch = -46f + 2f * rolls, HeadPitch = -8f + 9f * rolls, LeftCurl = .35f, RightCurl = .3f,
            LeftFoot = Foot(-.11f, .09f, .78f, new Vector3(-.3f, 1f, .2f), -48f, -14f), RightFoot = Foot(.13f, .09f, .80f, new Vector3(.3f, 1f, .2f), -52f, 20f),
            LeftHand = Hand(.03f, .33f, -.03f, new Vector3(-.8f, -.42f, .3f), -45f), RightHand = Hand(.36f, .11f, -.06f, new Vector3(.9f, -.1f, -.4f), -20f)
        };

        /// <summary>From being dragged to sitting against something: the knees come up first, then the legs fold.</summary>
        public static Posture SetAgainst(in Posture dragged, in Posture against, float t)
        {
            Posture middle = Dropped;
            (middle.LeftHand, middle.RightHand) = (against.LeftHand, against.RightHand);
            return t < .5f ? Lerp(dragged, middle, Rises(t, 0f, .5f)) : Lerp(middle, against, Rises(t, .5f, 1f));
        }

        /// <summary>Bent low over somebody, both hands under his arms, going backwards: <see cref="Core.Hauling"/>.</summary>
        /// <param name="left">Where the hands take hold, seen from him.</param>
        /// <param name="holds">0 the hands are only on their way there.</param>
        public static Posture Hauling(float walked, Vector3 left, Vector3 right, float holds)
        {
            Posture p = BentOver;
            (p.Hips, p.HipsPitch, p.ChestPitch, p.HeadPitch) = (new Vector3(0f, .74f, -.20f), 38f, 66f, 40f);
            for (int i = 0; i < 2; i++)
            {
                Core.Hauling.Foot(i, walked, out float ahead, out float lifted);
                float side = i == 0 ? -1f : 1f;
                Limb foot = Foot(.17f * side, .119f + lifted, ahead, new Vector3(.3f * side, 0f, 1f), lifted * 200f, 12f * side);
                if (i == 0) p.LeftFoot = foot; else p.RightFoot = foot;
            }
            p.LeftHand = Limb.Lerp(Hand(-.20f, .52f, .34f, new Vector3(-.9f, .1f, -.5f)), Hand(left.x, left.y, left.z, new Vector3(-.9f, .1f, -.5f)), holds);
            p.RightHand = Limb.Lerp(Hand(.20f, .52f, .34f, new Vector3(.9f, .1f, -.5f)), Hand(right.x, right.y, right.z, new Vector3(.9f, .1f, -.5f)), holds);
            p.LeftCurl = p.RightCurl = Mathf.Lerp(.35f, .8f, holds);
            return p;
        }

        /// <summary>On the ground with the back against something, the legs folded. Beaten he holds his side; bound both arms are behind him; dead the head is on the chest.</summary>
        public static Posture Against(float bound, float dead, float breath)
        {
            Posture p = CrossLegged;
            p.HipsPitch = -14f;
            p.ChestPitch = Mathf.Lerp(Mathf.Lerp(-3f, 2f, bound), 24f, dead) + 1.6f * breath * (1f - dead);
            p.HeadPitch = Mathf.Lerp(Mathf.Lerp(17f, 26f, bound), 48f, dead);
            Limb side = Hand(.03f, .30f, .10f, new Vector3(-.9f, -.4f, .1f), -50f), ground = Hand(.33f, .10f, .02f, new Vector3(.7f, .1f, -.7f), -50f), fallen = Hand(-.31f, .085f, .10f, new Vector3(-.9f, -.1f, -.3f), -30f);
            p.LeftHand = Limb.Lerp(Limb.Lerp(side, fallen, dead), Hand(-.10f, .27f, -.31f, new Vector3(-.9f, .1f, -.4f)), bound);
            p.RightHand = Limb.Lerp(ground, Hand(.10f, .27f, -.31f, new Vector3(.9f, .1f, -.4f)), bound);
            p.LeftHand.At.y += .006f * breath * (1f - dead);
            p.LeftCurl = Mathf.Lerp(.35f, .5f, bound);
            return p;
        }

        /// <summary>Only the arms: the bow carried in the left hand at his side.</summary>
        public static readonly Posture CarryingABow = new Posture { LeftCurl = .95f, RightCurl = .3f, LeftHand = Hand(-.29f, .84f, .16f, new Vector3(-.6f, 0f, -.8f)), RightHand = Hand(.25f, .80f, .08f, new Vector3(.6f, 0f, -.8f)) };

        /// <summary>
        /// Only the arms: he stands with the left side to what he shoots at, <see cref="Bow.Aside"/> degrees turned away from it. Course: <see cref="Archery"/>.
        /// </summary>
        /// <param name="raised">0 the bow low before him, 1 held out to the mark.</param>
        /// <param name="reaches">0 the right hand at the string, 1 at the quiver on his hip.</param>
        public static Posture Shooting(float raised, float drawn, float reaches, float pitch = 0f)
        {
            Vector3 way = Quaternion.Euler(0f, -Bow.Aside, 0f) * Vector3.forward, held = new Vector3(-.475f, 1.445f, .455f);
            float turn = Mathf.Clamp01(reaches);
            Vector3 low = new Vector3(-.03f, 1.02f, .29f), rest = held - way * .19f, back = new Vector3(.155f, 1.535f, .105f); // the string at the cheek
            Vector3 atString = Vector3.Lerp(Vector3.Lerp(low, rest, raised), back, drawn);
            Limb hand = Hand(atString.x, atString.y, atString.z, Vector3.Slerp(new Vector3(.8f, -.7f, -.2f), new Vector3(.75f, -.08f, -.65f), Mathf.Max(raised * .6f, drawn)));
            hand = Limb.Lerp(hand, Hand(.34f, 1.24f, -.05f, new Vector3(.7f, .1f, -.8f)), turn);
            hand.At += new Vector3(.12f, .10f, .06f) * Mathf.Sin(Mathf.PI * turn); // round the elbow of the other side, not through the chest
            Limb bow = Limb.Lerp(Hand(-.21f, 1.03f, .35f, new Vector3(-.8f, -.6f, -.1f)), Hand(held.x, held.y, held.z, new Vector3(-.5f, -.8f, -.2f)), raised);
            if (pitch != 0f)
            {
                // Up or down he goes with both arms, round the shoulders.
                Vector3 round = new Vector3(0f, 1.42f, 0f);
                Quaternion tips = Quaternion.AngleAxis(pitch * raised * (1f - turn), Vector3.Cross(Vector3.up, way));
                (bow.At, hand.At) = (round + tips * (bow.At - round), round + tips * (hand.At - round));
            }
            return new Posture { ChestPitch = -2f * raised, LeftCurl = .95f, RightCurl = .85f, LeftHand = bow, RightHand = hand };
        }

        /// <summary>An arrow is pulled out of what it stands in, at the height of the hand: the course of <see cref="Core.Plucking"/>.</summary>
        /// <param name="shaft">Where the hand takes hold of it, seen from him.</param>
        public static Posture PluckingAnArrow(float t, Vector3 shaft)
        {
            Posture p = Upright;
            float goes = Rises(t, 0f, Core.Plucking.Grips), pulls = Rises(t, Core.Plucking.Grips + .06f, Core.Plucking.Out), away = Rises(t, Core.Plucking.Out, Core.Plucking.Stowed);
            Vector3 elbow = new Vector3(.75f, -.65f, -.35f), hip = new Vector3(.30f, 1.0f, -.02f), out_ = new Vector3(.22f, Mathf.Lerp(shaft.y, 1.15f, .5f), .28f);
            Limb rests = Hand(.24f, .86f, .12f, new Vector3(.7f, 0f, -.8f));
            Limb takes = Limb.Lerp(Hand(shaft.x, shaft.y, shaft.z, elbow), Hand(out_.x, out_.y, out_.z, elbow), pulls);
            p.RightHand = Limb.Lerp(Limb.Lerp(rests, Limb.Lerp(takes, Hand(hip.x, hip.y, hip.z, elbow), away), goes), rests, Rises(t, Core.Plucking.Stowed, 1f));
            p.RightCurl = Mathf.Lerp(.25f, .9f, Rises(t, Core.Plucking.Grips - .06f, Core.Plucking.Grips));
            p.ChestPitch += 6f * goes * (1f - pulls);
            p.HeadPitch = Mathf.Lerp(0f, Mathf.Clamp((1.45f - shaft.y) * 40f, -20f, 26f), goes * (1f - away));
            return p;
        }

        /// <summary>Only the arms: the bow is lifted over the head and let down on the back.</summary>
        public static Posture Slinging(float t)
        {
            Posture p = CarryingABow;
            float up = Between(t, 0f, .38f, .70f, 1f), over = Rises(t, .34f, .62f), helps = Between(t, .12f, .40f, .62f, .9f);
            p.LeftHand = Limb.Lerp(p.LeftHand, Hand(Mathf.Lerp(-.16f, -.02f, over), Mathf.Lerp(1.66f, 1.74f, over), Mathf.Lerp(.30f, .06f, over), new Vector3(-.9f, .2f, .3f)), up);
            p.RightHand = Limb.Lerp(p.RightHand, Hand(.20f, 1.60f, Mathf.Lerp(.28f, .08f, over), new Vector3(.9f, .1f, .3f)), helps);
            (p.ChestPitch, p.HeadPitch) = (6f * over * up, 10f * up);
            return p;
        }

        /// <summary>On one knee before a man who sits, the arms round him with a rope, then the knot: the course of <see cref="Core.Tying"/>.</summary>
        /// <param name="chest">The middle of his chest, seen from the one who ties.</param>
        public static Posture Tying(float progress, Vector3 chest)
        {
            Posture p = BentDown;
            float winds = Core.Tying.Winds(progress), pulls = Core.Tying.Pulls(progress), knots = Rises(progress, Core.Tying.Wound - .03f, Core.Tying.Wound + .04f), a = winds * 2f * Mathf.PI;
            p.ChestPitch = 42f + 4f * Mathf.Sin(a); p.HipsPitch = 14f; p.HeadPitch = 20f;
            Vector3 front = chest + new Vector3(0f, -.02f, -.20f);
            // One hand hands the rope to the other round his back.
            Vector3 left = front + new Vector3(-.17f - .09f * Mathf.Cos(a), .02f * Mathf.Sin(a), .07f + .09f * Mathf.Cos(a)), right = front + new Vector3(.17f + .09f * Mathf.Cos(a), .02f * Mathf.Cos(a), .07f + .09f * Mathf.Cos(a));
            left = Vector3.Lerp(left, front + new Vector3(-.045f - .12f * pulls, 0f, -.03f - .06f * pulls), knots);
            right = Vector3.Lerp(right, front + new Vector3(.045f + .12f * pulls, 0f, -.03f - .06f * pulls), knots);
            p.LeftHand = Hand(left.x, left.y, left.z, new Vector3(-.8f, -.5f, -.2f));
            p.RightHand = Hand(right.x, right.y, right.z, new Vector3(.8f, -.5f, -.2f));
            p.LeftCurl = p.RightCurl = .85f;
            return p;
        }

        /// <summary>At the anvil: the left hand holds the hot steel, the right one the hammer.</summary>
        public static readonly Posture AtTheAnvil = new Posture
        {
            Hips = new Vector3(0f, .93f, -.05f), HipsPitch = 8f, ChestPitch = 24f, HeadPitch = 34f, LeftCurl = .85f, RightCurl = .9f,
            LeftFoot = Foot(-.16f, .119f, .13f, new Vector3(-.15f, 0f, 1f), 0f, -10f), RightFoot = Foot(.15f, .119f, -.12f, new Vector3(.2f, 0f, 1f), 0f, 18f),
            LeftHand = Hand(-.24f, .84f, .33f, new Vector3(-.7f, -.5f, -.5f)), RightHand = Hand(.17f, .80f, .36f, new Vector3(.7f, -.5f, -.6f))
        };

        /// <summary>Where the hem of the quilt is while somebody lies down, metres from the hips towards the feet: folded, over the lap, at the chest.</summary>
        public static float Hem(float down) =>
            Mathf.Lerp(Mathf.Lerp(.44f, .24f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.50f, .72f, down))), -.42f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.66f, .97f, down)));

        /// <summary>What a person does at an activity after so many seconds of it.</summary>
        /// <param name="down">0..1 on the way from standing to it. Whoever goes to bed sits down first.</param>
        /// <param name="talks">0..1, how much the hands speak along.</param>
        /// <param name="seated">How much of standing is gone.</param>
        /// <param name="attends">0..1, how much the work rests because somebody is listened to.</param>
        public static Posture At(Activity activity, float down, float time, float talks, out float seated, float attends = 0f)
        {
            seated = Mathf.SmoothStep(0f, 1f, down);
            switch (activity)
            {
                case Activity.Sleep:
                {
                    seated = Mathf.SmoothStep(0f, 1f, down * 2.2f);
                    Posture p = Lerp(CrossLegged, Lying, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.46f, 1f, down)));
                    // Both hands take the hem of the quilt and draw it up; then they go under it.
                    float holds = Between(down, .47f, .56f, .90f, .985f), hem = Hem(down), high = Mathf.Lerp(.30f, .40f, Mathf.InverseLerp(.5f, .8f, down));
                    p.LeftHand = Limb.Lerp(p.LeftHand, Hand(-.19f, high, hem - .03f, new Vector3(-.8f, -.4f, -.4f), -30f), holds);
                    p.RightHand = Limb.Lerp(p.RightHand, Hand(.19f, high, hem - .03f, new Vector3(.8f, -.4f, -.4f), -30f), holds);
                    p.LeftCurl = Mathf.Lerp(p.LeftCurl, .8f, holds); p.RightCurl = Mathf.Lerp(p.RightCurl, .8f, holds);
                    float breath = Mathf.Sin(time * 1.25f) * down;
                    p.LeftHand.At.y += .006f * breath; p.RightHand.At.y += .006f * breath;
                    return p;
                }
                case Activity.Rest: return Speaking(CrossLegged, time, talks);
                case Activity.Captive: return Speaking(CrossLegged, time, talks);
                case Activity.Bench:
                {
                    Posture p = OnABench;
                    // Seen from the bench, the hand that shows is further back and higher than on the ground.
                    Vector3 shows = new Vector3(.24f + .04f * Mathf.Sin(time * 1.7f), .82f + .04f * Mathf.Sin(time * 2.6f), -.22f + .03f * Mathf.Sin(time * 2.1f));
                    p.RightHand.At = Vector3.Lerp(p.RightHand.At, shows, talks);
                    p.RightHand.Palm = Mathf.Lerp(p.RightHand.Palm, 45f, talks);
                    p.RightCurl = Mathf.Lerp(p.RightCurl, .12f, talks);
                    return p;
                }
                case Activity.Sell: return Speaking(Kneeling, time, talks);
                case Activity.Tea: return MakingTea(time, talks, attends);
                case Activity.Field: return Weeding(time);
                case Activity.Forge: return Hammering(time);
                default: seated = 0f; return Kneeling;
            }
        }

        /// <summary>The right hand opens and shows, as people do who praise their goods.</summary>
        private static Posture Speaking(Posture p, float time, float talks)
        {
            Vector3 shows = new Vector3(.24f + .05f * Mathf.Sin(time * 1.7f), .52f + .05f * Mathf.Sin(time * 2.6f), .24f + .03f * Mathf.Sin(time * 2.1f));
            p.RightHand.At = Vector3.Lerp(p.RightHand.At, shows, talks);
            p.RightHand.Palm = Mathf.Lerp(p.RightHand.Palm, 45f, talks);
            p.RightCurl = Mathf.Lerp(p.RightCurl, .12f, talks);
            return p;
        }

        private const float TeaRound = 22f;

        /// <summary>1 while the bowl is at the mouth.</summary>
        private static float Drinking(float time) => Between(Mathf.Repeat(time, TeaRound), 12f, 13.6f, 16.2f, 17.8f);

        /// <summary>Tends the fire under the kettle, waits, drinks. The bowl stands in the left hand all the time.</summary>
        private static Posture MakingTea(float time, float talks, float attends)
        {
            Posture p = Speaking(Kneeling, time, talks * .5f);
            float busy = 1f - Mathf.Max(talks, attends), t = Mathf.Repeat(time, TeaRound), tends = Between(t, 2f, 3.6f, 8f, 9.6f) * busy, drinks = Drinking(time) * busy;
            p.LeftHand = Hand(-.06f, .375f, .15f, new Vector3(-.9f, -.4f, -.4f), -60f);
            p.LeftCurl = .35f;
            p.ChestPitch += 19f * tends - 3f * drinks;
            p.HipsPitch += 7f * tends;
            p.HeadPitch += 16f * tends - 7f * drinks;
            Vector3 fire = new Vector3(.14f + .03f * Mathf.Sin(time * 2.4f), .47f + .02f * Mathf.Sin(time * 4.1f), .46f + .03f * Mathf.Cos(time * 2.4f));
            p.RightHand = Limb.Lerp(p.RightHand, Hand(fire.x, fire.y, fire.z, new Vector3(.8f, -.5f, -.3f)), tends);
            p.RightCurl = Mathf.Lerp(p.RightCurl, .8f, tends);
            p.LeftHand = Limb.Lerp(p.LeftHand, Hand(-.075f, .755f, .155f, new Vector3(-.8f, -.6f, .1f), -60f), drinks);
            p.RightHand = Limb.Lerp(p.RightHand, Hand(.075f, .755f, .155f, new Vector3(.8f, -.6f, .1f), -60f), drinks);
            return p;
        }

        /// <summary>One hand after the other goes in between the leaves and pulls; now and then the back is stretched for a moment.</summary>
        private static Posture Weeding(float time)
        {
            Posture p = BentOver;
            float right = Mathf.Sin(time * 2.1f), left = Mathf.Sin(time * 2.1f + 2.6f), along = Mathf.Sin(time * .5f) * .09f, rests = Between(Mathf.Repeat(time, 13f), 9.5f, 10.7f, 11.8f, 13f);
            p.RightHand.At += new Vector3(along + .03f * right, .075f * Mathf.Max(0f, right), -.07f * Mathf.Max(0f, right));
            p.LeftHand.At += new Vector3(along - .03f * left, .075f * Mathf.Max(0f, left), -.07f * Mathf.Max(0f, left));
            p.ChestPitch += 2.5f * right;
            p.Hips.x += along * .25f;
            p.Hips = Vector3.Lerp(p.Hips, new Vector3(0f, .90f, -.05f), rests);
            p.HipsPitch = Mathf.Lerp(p.HipsPitch, 9f, rests);
            p.ChestPitch = Mathf.Lerp(p.ChestPitch, 18f, rests);
            p.HeadPitch = Mathf.Lerp(p.HeadPitch, 10f, rests);
            p.RightHand = Limb.Lerp(p.RightHand, Hand(.22f, .82f, .20f, new Vector3(.8f, 0f, -.7f)), rests);
            p.LeftHand = Limb.Lerp(p.LeftHand, Hand(-.22f, .82f, .20f, new Vector3(-.8f, 0f, -.7f)), rests);
            return p;
        }

        private const float Blow = 1.15f;

        /// <summary>Six blows, then a look at the steel. The hammer is lifted slowly and falls fast.</summary>
        private static Posture Hammering(float time)
        {
            Posture p = AtTheAnvil;
            float beat = time / Blow, inRound = Mathf.Repeat(beat, 9f), t = Mathf.Repeat(beat, 1f);
            float up = inRound > 6f ? .12f : t < .68f ? Mathf.SmoothStep(0f, 1f, t / .68f) : 1f - Mathf.Pow((t - .68f) / .32f, 2f);
            p.RightHand.At = Vector3.Lerp(p.RightHand.At, new Vector3(.27f, 1.36f, .16f), up);
            p.ChestPitch -= 9f * up;
            p.HeadPitch -= 5f * up;
            return p;
        }

        private static float Between(float t, float a, float b, float c, float d) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(c, d, t)));
    }
}
