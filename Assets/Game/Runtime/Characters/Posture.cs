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

            public static Limb Lerp(in Limb a, in Limb b, float t) => new Limb
            {
                At = Vector3.Lerp(a.At, b.At, t), Bend = Vector3.Slerp(a.Bend, b.Bend, t), Turn = Quaternion.Slerp(a.Turn, b.Turn, t), Palm = Mathf.Lerp(a.Palm, b.Palm, t)
            };
        }

        public Vector3 Hips;
        /// <summary>Degrees each is bent forward from upright; minus is backwards.</summary>
        public float HipsPitch, ChestPitch, HeadPitch;
        public Limb LeftFoot, RightFoot, LeftHand, RightHand;
        /// <summary>How far the fingers close, 0..1.</summary>
        public float LeftCurl, RightCurl;

        public static Posture Lerp(in Posture a, in Posture b, float t) => new Posture
        {
            Hips = Vector3.Lerp(a.Hips, b.Hips, t), HipsPitch = Mathf.Lerp(a.HipsPitch, b.HipsPitch, t), ChestPitch = Mathf.Lerp(a.ChestPitch, b.ChestPitch, t), HeadPitch = Mathf.Lerp(a.HeadPitch, b.HeadPitch, t),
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

        private static Limb Foot(float x, float y, float z, Vector3 knee, float pitch, float yaw = 0f, float roll = 0f) => new Limb { At = new Vector3(x, y, z), Bend = knee, Turn = Quaternion.Euler(pitch, yaw, roll) };
        private static Limb Hand(float x, float y, float z, Vector3 elbow, float palm = 0f) => new Limb { At = new Vector3(x, y, z), Bend = elbow, Turn = Quaternion.identity, Palm = palm };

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

        private static readonly Posture Upright = new Posture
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
