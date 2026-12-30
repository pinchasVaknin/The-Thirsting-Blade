using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// How Ren lays out his bag, the course of <see cref="Unpacking"/>: where each of his things is, and where his hands are that carry it. All of it as he sees it, for a body of size 1; the ground before him may lie higher or lower.
    /// </summary>
    public static class BagPosture
    {
        /// <summary>Where the mat begins, at his left; where the bag stands on it; and the scroll and the arrows.</summary>
        public static readonly Vector3 Begins = new Vector3(-.40f, 0f, .55f), Stands = new Vector3(-.14f, 0f, .51f), ScrollLies = BagPlaces.Of(Core.Belongs.Scroll).At, ArrowsLie = BagPlaces.Of(Core.Belongs.Arrows).At + new Vector3(0f, 0f, -Held);

        /// <summary>He holds the arrows so far behind their middle: nearer to him.</summary>
        public const float Held = .315f;

        /// <summary>Where a hand rests at the edge of the open cloth, from the middle of the bag; the right one there mirrored.</summary>
        public static readonly Vector3 Rests = new Vector3(-.23f, .05f, -.15f);

        /// <summary>So far he pushes the roll, metres; from there it rolls on by itself.</summary>
        public const float Pushes = .74f;

        private static readonly Vector3 Elbow = new Vector3(.8f, .15f, -.5f);

        private static float Rises(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        private static Vector3 Goes(Vector3 a, Vector3 b, float share, float lift) => Vector3.Lerp(a, b, share) + Vector3.up * (lift * Mathf.Sin(Mathf.PI * share));

        /// <summary>The bag: from his back to his left side, and from there onto the mat. Its foot.</summary>
        public static Vector3 Bag(float laid, float ground)
        {
            Vector3 back = new Vector3(-.12f, .40f, -.24f), side = new Vector3(-.40f, Mathf.Max(.04f, ground), .13f), stands = Stands + Vector3.up * (ground + .008f);
            return laid < Unpacking.Out - .02f ? Goes(back, side, Rises(laid, Unpacking.Off, Unpacking.Lies - .04f), .05f) + Vector3.left * (.14f * Mathf.Sin(Mathf.PI * Rises(laid, Unpacking.Off, Unpacking.Lies - .04f)))
                : Goes(side, stands, Rises(laid, Unpacking.Out + .02f, Unpacking.Stands), .10f);
        }

        /// <summary>The middle of the end the roll begins with, and how far it is turned: it lies across his back and comes round his right side.</summary>
        public static Vector3 Roll(float laid, float ground, out float turned)
        {
            float comes = Rises(laid, Unpacking.Off, Unpacking.Lies - .08f), lays = Rises(laid, Unpacking.Lies - .08f, Unpacking.Lies);
            Vector3 back = new Vector3(.06f, .34f, -.22f), before = new Vector3(-.12f, .30f, .44f);
            turned = Mathf.Lerp(-90f, 0f, comes);
            return Vector3.Lerp(Goes(back, before, comes, .05f) + Vector3.right * (.30f * Mathf.Sin(Mathf.PI * comes)), Begins + Vector3.up * ground, lays);
        }

        /// <summary>How far the left hand has carried what it took out of the bag, 0..1. In the middle of the way it lets the sandal down.</summary>
        public static float Carried(float laid) => Rises(laid, Unpacking.Takes, Unpacking.AllOut);

        /// <summary>The scroll comes out of the bag, in a bow over the place of the sandal, the arrows from his side.</summary>
        public static Vector3 Scroll(float laid, float ground)
        {
            float t = Carried(laid);
            Vector3 from = Stands + Vector3.up * (ground + BagModel.Floor), to = ScrollLies + Vector3.up * (ground + .010f), by = BagPlaces.Of(Core.Belongs.Sandal).At * 2f - (Stands + ScrollLies) * .5f + Vector3.up * ground;
            return Vector3.Lerp(Vector3.Lerp(from, by, t), Vector3.Lerp(by, to, t), t) + Vector3.up * (.11f * Mathf.Sin(Mathf.PI * t));
        }
        public static Vector3 Arrows(float laid, float ground) => Goes(new Vector3(.36f, .38f, .12f), ArrowsLie + Vector3.up * (ground + .012f), Rises(laid, Unpacking.Takes, Unpacking.AllOut), .06f);

        /// <param name="ground">How high the ground lies before him.</param>
        /// <param name="scale">Metres for him are so many of ours.</param>
        /// <param name="arrows">He has some.</param>
        /// <param name="touches">Where the right hand is while all is open, and he looks.</param>
        public static Posture At(float laid, float ground, float scale, bool arrows, Vector3 touches)
        {
            float rests = Rises(laid, Unpacking.AllOut - .01f, 1f), opened = Unpacking.Opened(laid);
            Vector3 bag = Bag(laid, ground), roll = Roll(laid, ground, out _), begins = Begins + Vector3.up * ground;
            Vector3 Holds(float side) => bag + BagModel.Grip(side, opened) * scale;
            Vector3 knot = bag + new Vector3(0f, BagModel.Knot * scale, 0f), edge = bag + Rests * scale, deep = bag + new Vector3(.02f, BagModel.Floor + .04f, 0f) * scale;

            // The left hand: the bag, the end of the mat, the bag again, the knot, the scroll.
            Vector3 left = Vector3.Lerp(knot, begins + new Vector3(.05f, .02f, -.06f), Rises(laid, Unpacking.Lies - .05f, Unpacking.Lies + .02f) * (1f - Rises(laid, Unpacking.Out - .06f, Unpacking.Out + .02f)));
            left = Vector3.Lerp(left, Holds(-1f), Rises(laid, Unpacking.Stands, Unpacking.Knot));
            left = Vector3.Lerp(left, laid < Unpacking.Takes ? deep : Scroll(laid, ground) + Vector3.up * .02f, Rises(laid, Unpacking.Wide, Unpacking.Takes));
            left = Vector3.Lerp(left, edge, rests);
            // The right one: the roll, which it pushes before it, the knot, the arrows, and what he looks at.
            float rolled = Unpacking.Rolled(laid), thick = BagMat.Radius(rolled) * scale;
            Vector3 right = roll + new Vector3(Mathf.Min(BagMat.Long * rolled, Pushes) * scale + Mathf.Lerp(.05f, -.01f, rolled * 3f), thick * 1.8f, Mathf.Lerp(-.04f, -.12f, Mathf.InverseLerp(Unpacking.Lies - .08f, Unpacking.Lies, laid)));
            right = Goes(right, Holds(1f), Rises(laid, Unpacking.Out - .035f, Unpacking.Knot - .01f), .08f);
            if (arrows) right = Goes(right, Arrows(laid, ground) + Vector3.up * .01f, Rises(laid, Unpacking.Wide, Unpacking.Takes), .10f);
            right = Vector3.Lerp(right, touches, arrows ? rests : Rises(laid, Unpacking.Wide, Unpacking.AllOut));

            Posture p = Posture.OnBothKnees;
            float takes = Rises(laid, .02f, Unpacking.Off), away = Rises(laid, Unpacking.Off, Unpacking.Off + .10f), low = Rises(laid, Unpacking.Lies - .10f, Unpacking.Lies);
            // He bends as far as his hands have to go, and turns to where they are.
            float far = Mathf.Max(left.z, right.z), deepest = Mathf.Min(left.y, right.y);
            // Thumb and fingers have hold of the cloth.
            float holds = Rises(laid, Unpacking.Stands, Unpacking.Knot) * (1f - Rises(laid, Unpacking.Wide, Unpacking.Takes));
            float bends = low * Mathf.Clamp01(.55f + (far - .50f) * 1.6f + (.12f - deepest) * 1.8f + .45f * holds + .45f * Rises(laid, Unpacking.Takes, Unpacking.AllOut - .02f) * (1f - rests) - .30f * rests); // all is open: he sits up and looks down on it
            float turns = low * Mathf.Clamp((left.x + right.x) * .5f, -.4f, .4f);
            // The corner that lies away from him, and the one far at his left: he leans over the cloth, the shoulder of that hand ahead.
            float over = low * Mathf.SmoothStep(0f, 1f, Mathf.Max(Mathf.InverseLerp(.60f, .84f, left.z), Mathf.InverseLerp(.22f, .48f, -left.x) * .9f)) * holds, apart = Mathf.Clamp((left.z - right.z) * 1.6f, -1f, 1f) * holds;
            // He sits low on his heels and keeps his back: the picture is what his eyes see, and with his head over the bag one would look at it from its other side.
            float lower = Mathf.Clamp01(-ground * 14f); // only where the ground lies lower he must go down to it
            bends *= .42f + .25f * lower;
            over *= .58f + .32f * lower;
            p.Hips.y -= .18f * low * (1f - .45f * rests);
            p.LeftFoot = Posture.Limb.Lerp(p.LeftFoot, Posture.Foot(-.12f, .18f, -.44f, new Vector3(-.22f, 0f, 1f), 100f, -6f), low);
            p.RightFoot = Posture.Limb.Lerp(p.RightFoot, Posture.Foot(.12f, .18f, -.44f, new Vector3(.22f, 0f, 1f), 100f, 6f), low);
            p.ChestPitch -= 16f * rests;
            p.HipsPitch += 30f * bends + 24f * over;
            p.ChestPitch += 50f * bends;
            p.ChestYaw += 64f * turns + 26f * low * apart;
            p.HeadPitch += 28f * low + 12f * over;

            p.Hips += new Vector3(0f, -.05f, -.015f) * bends + new Vector3(0f, -.03f, .10f) * over;
            // The corner right before his knees: the back rounder, the deeper the lower the ground lies.
            float near = holds * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, .24f, right.z)) * (1f + Mathf.Clamp(-ground * 14f, -.2f, 1f));
            p.Hips.y -= .015f * near;
            p.ChestPitch += 13f * near;
            p.HeadPitch += 13f * near;
            Limb(ref p.LeftHand, new Vector3(-.17f, .50f, -.10f), new Vector3(-.9f, .1f, -.6f), 20f, takes * (1f - away));
            Limb(ref p.RightHand, new Vector3(.17f, .50f, -.10f), new Vector3(.9f, .1f, -.6f), -20f, takes * (1f - away));
            p.LeftHand = Posture.Limb.Lerp(p.LeftHand, Holding(left, new Vector3(-.02f, .105f, -.085f), Vector3.Lerp(new Vector3(-.075f, .08f, -.03f), new Vector3(-.01f, .105f, -.03f), Mathf.InverseLerp(.24f, .48f, -left.x)), holds, new Vector3(-Elbow.x, Elbow.y, Elbow.z)), away);
            p.RightHand = Posture.Limb.Lerp(p.RightHand, Holding(right, new Vector3(.02f, .105f, -.085f), Vector3.Lerp(new Vector3(.10f, .07f, -.015f), new Vector3(.07f, .10f, -.015f), Mathf.InverseLerp(0f, .2f, right.x)) + new Vector3(.015f, -.045f, 0f) * Mathf.Min(near, 1f), holds, Elbow), away);
            p.LeftCurl = Mathf.Lerp(.62f, .42f, rests);
            p.RightCurl = Mathf.Lerp(.62f, .34f, rests);
            return Posture.Lerp(Posture.Upright, p, Rises(laid, 0f, Unpacking.Down));
        }

        private static void Limb(ref Posture.Limb limb, Vector3 at, Vector3 elbow, float palm, float share) => limb = Posture.Limb.Lerp(limb, Posture.Hand(at.x, at.y, at.z, elbow, palm), share);

        /// <summary>The wrist of a hand at that place, coming from above: with the whole fist, or with thumb and finger only, as one holds cloth.</summary>
        private static Posture.Limb Holding(Vector3 at, Vector3 fist, Vector3 pinch, float holds, Vector3 elbow)
        {
            at += Vector3.Lerp(fist, pinch, holds);
            return Posture.Hand(at.x, at.y, at.z, elbow);
        }
    }
}
