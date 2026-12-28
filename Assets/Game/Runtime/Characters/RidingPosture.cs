using Game.Core;
using UnityEngine;
using Limb = Game.Posture.Limb;

namespace Game
{
    /// <summary>
    /// How Ren sits on a horse, gets on and off it, and holds up one of its hooves. Places are seen from where he will be when he sits: upright under the hips, as high as he would
    /// stand there, so that the saddle and the stirrups can lie wherever the horse has them.
    /// </summary>
    public static class RidingPosture
    {
        /// <summary>How high the hips are over the place he is seen from.</summary>
        public const float High = .95f;
        /// <summary>Degrees he stands turned to the horse before he gets on; metres from its middle.</summary>
        public const float Inwards = 55f, Beside = .70f;
        /// <summary>The ankle over the sole.</summary>
        public const float Ankle = .119f;

        private static Limb Foot(Vector3 at, Vector3 knee, float pitch, float yaw) => new Limb { At = at, Bend = knee, Turn = Quaternion.Euler(pitch, yaw, 0f) };
        /// <summary>A leg in the air: the foot follows the shin, its toes to where the knee looks.</summary>
        /// <param name="points">Degrees the toes are stretched away.</param>
        private static Limb Swings(Vector3 hip, Vector3 at, Vector3 knee, float points)
        {
            Vector3 shin = (at - hip).normalized, ahead = Vector3.ProjectOnPlane(knee, shin).normalized, across = Vector3.Cross(-shin, ahead);
            return new Limb { At = at, Bend = knee, Turn = Quaternion.AngleAxis(points, across) * Quaternion.LookRotation(ahead, -shin) };
        }
        private static Limb Hand(Vector3 at, Vector3 elbow, float palm = 0f) => new Limb { At = at, Bend = elbow, Turn = Quaternion.identity, Palm = palm };

        /// <param name="left">Where the left ankle is in its stirrup; the same for the right one.</param>
        /// <param name="trots">0..1, and <paramref name="gallops"/>: how far he goes with that pace.</param>
        /// <param name="gives">How far the hands go ahead with the mouth of the horse, metres.</param>
        public static Posture Astride(Vector3 left, Vector3 right, float trots, float gallops, float gives, float pulls)
        {
            float ahead = .33f + .15f * gallops + gives - .10f * pulls, up = High + .155f + .02f * gallops + .03f * pulls;
            return new Posture
            {
                Hips = new Vector3(0f, High, 0f), HipsPitch = -3f + 6f * trots + 19f * gallops - 5f * pulls, ChestPitch = 1f + 7f * trots + 36f * gallops - 8f * pulls, HeadPitch = 0f, LeftCurl = .95f, RightCurl = .95f,
                LeftFoot = Foot(left, new Vector3(-.33f, .35f, 1f), 4f, -5f), RightFoot = Foot(right, new Vector3(.33f, .35f, 1f), 4f, 5f),
                LeftHand = Hand(new Vector3(-.085f, up, ahead), new Vector3(-.75f, -.75f, -.35f)), RightHand = Hand(new Vector3(.085f, up, ahead - .015f), new Vector3(.75f, -.75f, -.35f))
            };
        }

        /// <summary>He draws his legs up to the ribs only when he is over the saddle; until then the stirrup hangs low.</summary>
        public static float Gathered(float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .98f, t));

        private const int Count = 10;
        private static readonly Posture[] Keys = new Posture[Count];

        /// <summary>On the way into the saddle, 0..1 (<see cref="Mounting"/>).</summary>
        /// <param name="side">From which side of the horse: -1 left, 1 right.</param>
        /// <param name="astride">How he will sit.</param>
        /// <param name="ground">How high the ground is, seen from the same place: below it.</param>
        /// <param name="inwards">Degrees he stands turned to the horse at first.</param>
        public static Posture GettingOn(float t, int side, in Posture astride, float ground, float inwards)
        {
            float s = side, yaw = -s * inwards;
            Limb stirrup = side < 0 ? astride.LeftFoot : astride.RightFoot, farStirrup = side < 0 ? astride.RightFoot : astride.LeftFoot;
            // The foot in the stirrup turns to the front together with him.
            Limb Turned(float share, float rises) { Limb foot = stirrup; (foot.Bend, foot.Turn) = (Quaternion.Euler(0f, yaw * share, 0f) * new Vector3(s * .25f, rises, 1f), Quaternion.Euler(-5f, yaw * share * .7f, 0f)); return foot; }
            Limb frontArch = Hand(new Vector3(s * .13f, High - .03f, .15f), Quaternion.Euler(0f, yaw * .8f, 0f) * new Vector3(s, -.5f, .2f)), frontToo = Hand(new Vector3(-s * .09f, High + .01f, .16f), new Vector3(-s * .9f, -.4f, -.2f));
            Limb rearArch = Hand(new Vector3(s * .13f, High - .02f, -.20f), new Vector3(s * .5f, -.6f, -.7f)), planted = Foot(new Vector3(s * .56f, ground + Ankle, -.20f), Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, 0f, yaw);

            Posture stand = Of(side, new Vector3(s * .67f, ground + .935f, -.12f), 2f, 5f, Foot(new Vector3(s * .77f, ground + Ankle, -.02f), Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, 0f, yaw), planted,
                Hand(new Vector3(s * .62f, ground + 1.05f, .16f), new Vector3(s * .6f, -.5f, -.7f)), Hand(new Vector3(s * .45f, ground + 1.0f, -.06f), new Vector3(s * .2f, -.6f, -.8f)), .4f);
            Posture hands = Of(side, new Vector3(s * .66f, ground + .925f, -.14f), 4f, 9f, stand.LeftFoot, planted, frontArch, rearArch, .7f);
            if (side > 0) hands.RightFoot = stand.RightFoot;
            float low = Mathf.Clamp01((-.60f - ground) / .12f); // on a slope he stands lower: on his toes, and leaning back
            Posture foot = Of(side, new Vector3(s * .76f, ground + .935f + .055f * low, -.29f - .04f * low), -19f - 17f * low, 13f, Turned(1f, .7f), planted, frontArch, rearArch, .8f);
            Limb pushes = planted;
            (pushes.At, pushes.Turn) = (planted.At + new Vector3(0f, .07f, .02f), Quaternion.Euler(38f, yaw, 0f));
            Posture spring = Of(side, new Vector3(s * .58f, ground + 1.06f + .08f * low, -.19f), 7f - 14f * low, 26f, Turned(.9f, .45f), pushes, frontArch, rearArch, .85f);
            Vector3 top = new Vector3(s * .30f, High + .045f, -.06f);
            Posture up = Of(side, top, 26f, 36f, Turned(.45f, .5f), Swings(top, top + new Vector3(s * .10f, -.76f, -.20f), new Vector3(-s * .1f, 0f, 1f), 25f), frontArch, frontToo, .85f);
            Posture over = Of(side, new Vector3(s * .12f, High + .10f, .02f), 40f, 45f, Turned(.15f, .5f), Swings(new Vector3(-s * .05f, High + .085f, -.02f), new Vector3(-s * .10f, High + .06f, -.70f), new Vector3(-s * 1f, -.8f, .4f), 25f), frontArch, frontToo, .85f);
            Posture down = Of(side, new Vector3(0f, High + .055f, -.01f), 14f, 22f, stirrup, Swings(new Vector3(-s * .09f, High + .055f, 0f), farStirrup.At + new Vector3(-s * .10f, .16f, -.20f), new Vector3(-s * .8f, .1f, 1f), 12f), frontArch, frontToo, .85f);
            (Keys[0], Keys[1], Keys[2], Keys[3], Keys[4], Keys[5], Keys[6], Keys[7], Keys[8], Keys[9]) = (stand, stand, hands, foot, spring, up, over, down, astride, astride);

            // Between the middles of neighbours: he never comes to a stop on the way.
            float x = Mathf.Clamp01(t) * (Count - 2);
            int i = Mathf.Min((int)x, Count - 3) + 1;
            float f = x - (i - 1);
            Posture a = Posture.Lerp(Keys[i - 1], Keys[i], .5f), b = Posture.Lerp(Keys[i], Keys[i + 1], .5f);
            return Posture.Lerp(Posture.Lerp(a, Keys[i], f), Posture.Lerp(Keys[i], b, f), f);
        }

        /// <summary>Between the place where he stands beside the horse and the saddle: where he is at this moment, and his posture seen from there.</summary>
        /// <param name="stand">Where he stands, and <paramref name="standYaw"/> which way; <paramref name="root"/> and <paramref name="way"/>: from where he is seen when he sits.</param>
        public static Posture OnTheWay(float t, int side, in Posture astride, Vector3 stand, float standYaw, Vector3 root, Quaternion way, float size, out Vector3 now, out Quaternion turned)
        {
            float carried = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Mounting.Leaves, Mounting.Sits, t));
            (now, turned) = (Vector3.Lerp(stand, root, carried), Quaternion.Slerp(Quaternion.Euler(0f, standYaw, 0f), way, carried));
            return Seen(GettingOn(t, side, astride, (stand.y - root.y) / size, Inwards), root, way, now, turned, size);
        }

        /// <param name="near">The foot and hand on the side from which he gets on.</param>
        private static Posture Of(int side, Vector3 hips, float hipsPitch, float chestPitch, in Limb near, in Limb far, in Limb nearHand, in Limb farHand, float curl)
        {
            bool left = side < 0;
            return new Posture
            {
                Hips = hips, HipsPitch = hipsPitch, ChestPitch = chestPitch, HeadPitch = 6f, LeftCurl = curl, RightCurl = curl,
                LeftFoot = left ? near : far, RightFoot = left ? far : near, LeftHand = left ? nearHand : farHand, RightHand = left ? farHand : nearHand
            };
        }

        /// <summary>The same posture, seen from somewhere else.</summary>
        /// <param name="size">How large the body is, 1 as modelled.</param>
        public static Posture Seen(Posture p, Vector3 from, Quaternion way, Vector3 to, Quaternion toWay, float size)
        {
            Quaternion turn = Quaternion.Inverse(toWay) * way;
            Vector3 off = Quaternion.Inverse(toWay) * (from - to) / size;
            Vector3 Point(Vector3 at) => turn * at + off;
            Limb Moved(Limb limb) { (limb.At, limb.Bend, limb.Turn) = (Point(limb.At), turn * limb.Bend, turn * limb.Turn); return limb; }
            p.Hips = Point(p.Hips);
            (p.LeftFoot, p.RightFoot, p.LeftHand, p.RightHand) = (Moved(p.LeftFoot), Moved(p.RightFoot), Moved(p.LeftHand), Moved(p.RightHand));
            return p;
        }

        /// <summary>On one knee beside a horse: the course of <see cref="HoofStone"/>.</summary>
        /// <param name="pastern">Where he holds the leg, seen from him; <paramref name="sole"/> where the stone sits.</param>
        /// <param name="knee">Which side of him is the knee that goes to the ground: 1 right.</param>
        public static Posture TakingAStone(float progress, Vector3 pastern, Vector3 sole)
        {
            float t = progress, holds = Rises(t, HoofStone.Kneels * .7f, HoofStone.Holds) * (1f - Rises(t, HoofStone.Stands, HoofStone.Stands + .05f)), at = Rises(t, HoofStone.Lifted, HoofStone.Works), pulls = HoofStone.Pulls(t),
                looks = Rises(t, HoofStone.Out + .01f, HoofStone.Out + .05f) * (1f - Rises(t, HoofStone.Thrown - .02f, HoofStone.Thrown + .03f)), gone = Rises(t, HoofStone.Out, HoofStone.Out + .04f);
            var p = new Posture
            {
                Hips = new Vector3(0f, .50f, -.03f), HipsPitch = 10f, ChestPitch = 34f + 5f * at - 4f * pulls * (1f - gone) - 12f * looks, HeadPitch = 22f - 6f * looks, LeftCurl = Mathf.Lerp(.35f, .80f, holds), RightCurl = Mathf.Lerp(.35f, .72f, at),
                LeftFoot = Foot(new Vector3(-.16f, Ankle, .22f), new Vector3(-.35f, .1f, 1f), 0f, -14f), RightFoot = Foot(new Vector3(.13f, .23f, -.36f), new Vector3(.25f, 0f, 1f), 70f, 6f)
            };
            Limb onKnee = Hand(new Vector3(-.18f, .56f, .20f), new Vector3(-.8f, .2f, -.6f), -65f), beside = Hand(new Vector3(.17f, .50f, .22f), new Vector3(.8f, .1f, -.6f), -40f);
            p.LeftHand = Limb.Lerp(onKnee, Hand(pastern + new Vector3(-.045f, -.045f, -.055f), new Vector3(-.8f, -.5f, -.3f), 60f), holds);
            Vector3 work = sole + new Vector3(.055f, .015f, -.095f) + new Vector3(.012f, .006f, -.020f) * pulls;
            Limb right = Limb.Lerp(beside, Hand(work, new Vector3(.8f, -.35f, -.4f), 20f), at);
            right = Limb.Lerp(right, Hand(new Vector3(.14f, .84f, .30f), new Vector3(.8f, -.6f, -.2f), 45f), looks);
            p.RightHand = Limb.Lerp(right, beside, Rises(t, HoofStone.Thrown, HoofStone.Lowers + .05f));
            return p;
        }

        private static float Rises(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    }
}
