using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The body on its way over a fence: the course of <see cref="Vaulting"/>. He pushes himself up with the hands, the right leg swings past at the side and the left one is drawn up under him.</summary>
    public static class VaultPosture
    {
        private static Posture.Limb Foot(float x, float y, float z, Vector3 knee, float pitch) => new Posture.Limb { At = new Vector3(x, y, z), Bend = knee, Turn = Quaternion.Euler(pitch, 0f, 0f) };
        private static Posture.Limb Hand(float x, float y, float z) => new Posture.Limb { At = new Vector3(x, y, z), Bend = new Vector3(x < 0f ? -.8f : .8f, -.2f, -.6f), Turn = Quaternion.identity };

        private static readonly Posture[] Keys = new Posture[8];

        /// <param name="top">Height of the top over the line from the ground before it to the ground beyond.</param>
        /// <param name="left">Where the hands are put, seen from him.</param>
        public static Posture Of(Vaulting vault, float top, Vector3 left, Vector3 right)
        {
            float p = vault.Progress, over = top + (vault.OneHand ? .17f : .15f);
            Vector3 ahead = new Vector3(.15f, .1f, 1f), up = new Vector3(.40f, .50f, .75f);
            // The arms are short: over the top the shoulders are no further from the hands than they reach, so the hips are low, and the legs are drawn up beside them.
            Keys[0] = Key(.92f, 0f, 4f, 6f, 0f, 0f, Foot(-.11f, .119f, .10f, ahead, 0f), Foot(.11f, .119f, -.12f, ahead, 8f));
            Keys[1] = Key(.82f, -.10f, 16f, 40f, 0f, 0f, Foot(-.12f, .119f, .10f, ahead, 0f), Foot(.13f, .15f, -.30f, ahead, 24f));
            Keys[2] = Key(Mathf.Max(.9f, over), -.20f, 30f, 54f, -4f, 18f, Foot(.20f, top + .06f, -.54f, ahead, 34f), Foot(.48f, top + .16f, -.56f, ahead, 34f));
            Keys[3] = Key(over + .25f, -.14f, 14f, 46f, -16f, 27f, Foot(.30f, top + .20f, -.22f, ahead, 8f), Foot(.78f, top + .44f, -.14f, up, -4f));
            Keys[4] = Key(over + .24f, -.05f, -10f, 26f, -16f, 27f, Foot(.46f, top + .38f, .54f, up, -18f), Foot(.62f, top + .43f, .62f, up, -20f));
            Keys[5] = Key(Mathf.Max(.88f, top * .4f + .62f), -.02f, -6f, 16f, -6f, 14f, Foot(.04f, .40f, .40f, ahead, 0f), Foot(.24f, .38f, .36f, ahead, 0f));
            Keys[6] = Key(.74f, 0f, 10f, 26f, 0f, 0f, Foot(-.11f, .119f, .16f, ahead, 0f), Foot(.13f, .119f, -.04f, ahead, 0f));
            Keys[7] = Key(.90f, 0f, 4f, 8f, 0f, 0f, Foot(-.11f, .119f, .12f, ahead, 0f), Foot(.11f, .119f, -.12f, ahead, 8f));
            Posture pose = Through(p * (Keys.Length - 2));
            Hold(ref pose.LeftHand, left, vault.Left);
            Hold(ref pose.RightHand, right, vault.Right);
            (pose.LeftCurl, pose.RightCurl) = (Mathf.Lerp(.35f, .12f, vault.Left), Mathf.Lerp(.35f, .12f, vault.Right));
            return pose;
        }

        private static void Hold(ref Posture.Limb hand, Vector3 at, float held)
        {
            hand.At = Vector3.Lerp(hand.At, at, held);
            hand.Bend = Vector3.Slerp(hand.Bend, new Vector3(hand.Bend.x, .1f, -.7f), held);
            (hand.Flat, hand.Pressed) = (held, 1f);
        }

        private static Posture Key(float hips, float back, float pitch, float chest, float roll, float yaw, Posture.Limb leftFoot, Posture.Limb rightFoot)
        {
            float shoulders = hips + .42f * Mathf.Cos(chest * Mathf.Deg2Rad), ahead = back + .42f * Mathf.Sin(chest * Mathf.Deg2Rad);
            return new Posture
            {
                Hips = new Vector3(0f, hips, back), HipsPitch = pitch, ChestPitch = chest, HeadPitch = 4f, HipsRoll = roll, HipsYaw = yaw, ChestRoll = roll * .7f,
                LeftFoot = leftFoot, RightFoot = rightFoot, LeftHand = Hand(-.30f, shoulders - .30f, ahead + .20f), RightHand = Hand(.42f, shoulders - .22f, ahead + .12f)
            };
        }

        /// <summary>A curve that passes near every key without a corner anywhere.</summary>
        private static Posture Through(float t)
        {
            int i = Mathf.Clamp((int)t, 0, Keys.Length - 3);
            t = Mathf.Clamp01(t - i);
            Posture from = i == 0 ? Posture.Lerp(Keys[0], Keys[1], t) : Posture.Lerp(Keys[i], Keys[i + 1], (t + 1f) * .5f);
            Posture to = i == Keys.Length - 3 ? Posture.Lerp(Keys[i + 1], Keys[i + 2], t) : Posture.Lerp(Keys[i + 1], Keys[i + 2], t * .5f);
            return Posture.Lerp(from, to, t);
        }
    }
}
