using System;
using static Game.Core.BeastPart;
using Moment = Game.Core.BeastAct.Moment;

namespace Game.Core
{
    public enum BeastDeed { Sniff, Listen, Howl, Roar, Rear, Strike, Snap, Leap, Hit, Die }

    /// <summary>
    /// Everything a bear and a wolf do besides going, written as moments. What has a side is written for the right one (the paw that strikes, the side that is hit, the side it falls on).
    /// Lengths are metres of these two animals as they stand in the game.
    /// </summary>
    public static class BeastActs
    {
        public static BeastAct Of(BeastKind kind, BeastDeed deed) => (kind == BeastKind.Bear ? Bear : Wolf)[(int)deed];
        public static bool Can(BeastKind kind, BeastDeed deed) => Of(kind, deed) != null;

        private static Moment At(float time, params (BeastPart, float)[] changes) => new Moment(time, false, changes);
        private static Moment Rest(float time) => new Moment(time, true);

        private static readonly BeastAct[] SmallBear =
        {
            new BeastAct("sniffs the ground", true, false, -1f, Rest(0f),
                At(1.1f, (Pitch, 11f), (Up, -.085f), (Ahead, .02f), (ChestDown, 9f), (Neck, 54f), (Nose, 4f), (Ears, 6f)),
                At(1.5f, (Pitch, 12f), (Neck, 60f), (Nose, 13f), (NeckYaw, 5f), (Sniffs, 1f)),
                At(2.7f, (NeckYaw, 17f), (Neck, 57f), (Tilt, 5f), (Aside, .015f)),
                At(3.3f, (Sniffs, .2f), (Neck, 51f)),
                At(4.5f, (NeckYaw, -15f), (Neck, 61f), (Tilt, -5f), (Sniffs, 1f), (Aside, -.015f)),
                At(5.5f, (NeckYaw, -6f), (Neck, 56f), (Tilt, 0f), (Sniffs, 1f)), Rest(6.9f)),
            null, null,
            new BeastAct("roars", true, false, 1.0f, Rest(0f),
                At(.45f, (Neck, -13f), (Nose, -6f), (Up, .018f), (Ahead, -.03f), (Jaw, 3f), (Ears, 20f)),
                At(.95f, (Neck, 3f), (Nose, 21f), (Up, -.02f), (Ahead, .055f), (Pitch, 2.5f), (Jaw, 33f), (Snarl, 1f), (Ears, 46f), (Shakes, .8f), (NeckYaw, -5f)),
                At(1.6f, (NeckYaw, 9f), (Nose, 24f), (Tilt, 6f), (Jaw, 36f), (Shakes, 1f)),
                At(2.3f, (NeckYaw, -8f), (Tilt, -5f), (Nose, 19f), (Jaw, 31f), (Shakes, .8f)),
                At(2.8f, (NeckYaw, 0f), (Tilt, 0f), (Jaw, 12f), (Nose, 5f), (Shakes, .1f), (Snarl, .7f)), Rest(3.6f)),
            // It gathers, throws itself up over its hind feet, stands there, roars and comes down on both paws.
            new BeastAct("rears up", true, false, 5.45f, new Moment(0f, true, (Hips, 1f)),
                At(.40f, (Pitch, 5f), (Up, -.07f), (Ahead, -.05f), (Neck, 9f), (Ears, 10f)),
                At(.62f, (Pitch, -8f), (Up, -.05f), (Ahead, -.07f), (Tuck, 5f), (Neck, 2f)).Leg(ForeLeft, .0f).Leg(ForeRight, 0f),
                At(1.05f, (Pitch, -40f), (Up, -.01f), (Ahead, -.06f), (Tuck, 8f), (Neck, 12f), (Nose, -10f)).Leg(ForeLeft, 1f, -.14f, .20f, .02f, 58f).Leg(ForeRight, 1f, -.17f, .23f, .02f, 62f),
                At(1.60f, (Pitch, -67f), (Up, .035f), (Ahead, -.03f), (Tuck, 6f), (Neck, 32f), (Nose, -24f)).Leg(ForeLeft, 1f, -.27f, .24f, .0f, 74f).Leg(ForeRight, 1f, -.30f, .27f, .0f, 80f),
                At(2.10f, (Pitch, -64f), (Up, .03f), (Neck, 36f), (Nose, -27f), (NeckYaw, 6f), (Yaw, 2f)),
                At(2.55f, (Pitch, -70f), (Neck, 24f), (Nose, -16f), (NeckYaw, 0f), (Jaw, 5f), (Ears, 22f)),
                At(2.95f, (Pitch, -66f), (Neck, 26f), (Nose, 12f), (Jaw, 35f), (Snarl, 1f), (Ears, 46f), (Shakes, .8f), (NeckYaw, -7f)).Leg(ForeLeft, 1f, -.16f, .22f, .09f, 52f).Leg(ForeRight, 1f, -.18f, .24f, .09f, 56f),
                At(3.55f, (NeckYaw, 9f), (Nose, 15f), (Tilt, 6f), (Jaw, 37f), (Shakes, 1f), (Yaw, -3f)),
                At(4.15f, (NeckYaw, -4f), (Tilt, -3f), (Nose, 8f), (Jaw, 28f), (Shakes, .5f), (Yaw, 0f)),
                At(4.60f, (Pitch, -68f), (NeckYaw, 0f), (Tilt, 0f), (Nose, -18f), (Neck, 34f), (Jaw, 8f), (Shakes, 0f), (Snarl, .6f)).Leg(ForeLeft, 1f, -.25f, .24f, .02f, 72f).Leg(ForeRight, 1f, -.28f, .26f, .02f, 76f),
                At(5.15f, (Pitch, -34f), (Up, .0f), (Ahead, .02f), (Neck, 16f), (Nose, -8f), (Tuck, 2f)).Leg(ForeLeft, 1f, .10f, .24f, .02f, 26f).Leg(ForeRight, 1f, .06f, .26f, .02f, 28f),
                At(5.45f, (Pitch, -1f), (Up, -.04f), (Ahead, .03f), (Neck, 8f), (Tuck, 0f)).Leg(ForeLeft, .3f, .06f, .12f, .0f, 8f).Leg(ForeRight, .35f, .04f, .13f, .0f, 8f),
                At(5.54f, (Pitch, 3f), (Up, -.065f)).Leg(ForeLeft, 0f).Leg(ForeRight, 0f),
                At(5.62f, (Pitch, 5f), (Up, -.085f), (Neck, 15f), (Nose, 2f), (Jaw, 9f), (Ahead, .02f)),
                At(6.05f, (Pitch, -1f), (Up, -.01f), (Neck, 2f), (Jaw, 2f), (Snarl, .1f)), Rest(6.6f)),
            // The weight goes over to the left, the right paw comes up, and shoulder, arm and head throw it across.
            new BeastAct("strikes with a paw", true, false, .60f, new Moment(0f, true, (Hips, 1f)),
                At(.20f, (Aside, -.045f), (Roll, -3f), (Up, -.03f), (Ears, 25f), (Snarl, .5f), (Neck, 6f)).Leg(ForeRight, 0f),
                At(.42f, (Aside, -.075f), (Roll, -7f), (Pitch, -5f), (Ahead, -.04f), (ChestYaw, 11f), (NeckYaw, 9f), (Neck, 9f), (Snarl, 1f), (Jaw, 10f), (Ears, 45f)).Leg(ForeRight, 1f, .02f, .36f, .24f, 44f),
                At(.60f, (Aside, -.06f), (Roll, 1f), (Pitch, -5f), (Ahead, .11f), (ChestYaw, -13f), (Yaw, -5f), (NeckYaw, -7f), (Jaw, 27f), (Nose, 5f)).Leg(ForeRight, 1f, .40f, .40f, -.10f, 8f),
                At(.74f, (Aside, -.03f), (Roll, 5f), (Pitch, -2f), (Ahead, .13f), (ChestYaw, -19f), (Yaw, -8f), (NeckYaw, -12f), (Jaw, 24f)).Leg(ForeRight, 1f, .26f, .20f, -.24f, 26f),
                At(.98f, (Aside, .0f), (Roll, 3f), (Pitch, 3f), (Up, -.05f), (Ahead, .08f), (ChestYaw, -9f), (Yaw, -4f), (NeckYaw, -5f), (Jaw, 10f)).Leg(ForeRight, 0f),
                At(1.30f, (Pitch, 0f), (Roll, 0f), (Up, -.01f), (Ahead, .02f), (ChestYaw, -2f), (Yaw, -1f), (NeckYaw, 0f), (Jaw, 5f), (Snarl, .5f), (Ears, 20f), (Neck, 4f), (Nose, 2f)), Rest(1.8f)),
            null, null,
            new BeastAct("is hit", false, false, .0f, Rest(0f),
                At(.10f, (Aside, -.05f), (Roll, -5f), (ChestYaw, -6f), (NeckYaw, -14f), (Tilt, -13f), (Jaw, 16f), (Ears, 32f), (Up, -.025f), (Neck, 5f)),
                At(.26f, (Aside, -.07f), (Roll, -3f), (ChestYaw, -4f), (NeckYaw, -6f), (Tilt, -7f), (Jaw, 24f), (Snarl, .9f), (Neck, -4f)).Leg(ForeLeft, 1f, .0f, .07f, .07f, 24f),
                At(.46f, (Aside, -.03f), (Roll, 1.5f), (ChestYaw, 1f), (NeckYaw, 12f), (Tilt, 3f), (Jaw, 14f), (Snarl, 1f), (Up, -.02f)).Leg(ForeLeft, 0f),
                At(.80f, (Aside, 0f), (Roll, 0f), (ChestYaw, 0f), (NeckYaw, 5f), (Tilt, 0f), (Jaw, 5f), (Up, 0f), (Neck, 2f)), Rest(1.35f)),
            // The knees give way in front, it leans, falls on its right side, and the head comes down last.
            new BeastAct("falls and lies dead", true, true, 1.42f, Rest(0f),
                At(.18f, (Up, -.03f), (Neck, -12f), (Nose, 10f), (Jaw, 24f), (Ears, 40f), (Roll, 2f)),
                At(.60f, (Up, -.16f), (Pitch, 11f), (Neck, 8f), (Nose, 4f), (Roll, 5f), (NeckYaw, 5f), (Jaw, 14f), (Aside, .04f), (Tuck, 5f)).Leg(ForeLeft, 0f, .10f, .16f, .0f, 0f).Leg(ForeRight, 0f, .10f, .16f, .0f, 0f),
                At(.88f, (Up, -.23f), (Pitch, 11f), (Roll, 17f), (Neck, -4f), (NeckYaw, 2f), (Aside, .13f), (CroupRoll, 5f)).Leg(ForeLeft, .6f, .17f, .24f, .0f, 8f).Leg(ForeRight, .6f, .19f, .26f, .0f, 8f),
                At(1.05f, (Up, -.29f), (Pitch, 8f), (Roll, 38f), (Neck, -8f), (Aside, .24f), (NeckYaw, -8f), (CroupRoll, 7f))
                    .Leg(ForeLeft, 1f, .20f, .27f, -.02f, 14f).Leg(HindLeft, .55f, .02f, .16f, .0f, 24f).Leg(ForeRight, 1f, .18f, .30f, .04f, 20f).Leg(HindRight, .7f, .06f, .22f, .02f, 24f),
                At(1.42f, (Up, -.434f), (Pitch, 2f), (Roll, 84f), (Aside, .38f), (NeckYaw, -10f), (Neck, 6f), (Jaw, 18f), (CroupRoll, 2f), (Tuck, 2f))
                    .Leg(ForeLeft, 1f, .10f, .15f, -.16f, 44f).Leg(HindLeft, 1f, .07f, .10f, -.16f, 26f).Leg(ForeRight, 1f, .06f, .19f, .0f, 52f).Leg(HindRight, 1f, .10f, .12f, .05f, 28f),
                At(1.60f, (Up, -.414f), (Roll, 80f), (NeckYaw, 10f), (Neck, 8f), (Jaw, 10f), (CroupRoll, 5f)).Leg(ForeLeft, 1f, .13f, .12f, -.08f, 40f).Leg(HindLeft, 1f, .09f, .08f, -.09f, 24f),
                At(1.86f, (Up, -.436f), (Roll, 86f), (NeckYaw, 13f), (Tilt, 3f), (Jaw, 14f), (CroupRoll, 1f)).Leg(ForeLeft, 1f, .10f, .12f, -.31f, 46f).Leg(HindLeft, 1f, .07f, .09f, -.29f, 28f),
                At(2.60f, (Jaw, 9f), (Snarl, 0f), (Ears, 14f), (Neck, 4f)), At(3.60f, (Breathless, .3f), (Jaw, 11f)), At(4.80f, (Breathless, 1f), (Jaw, 10f), (Ears, 8f)))
        };
        private static readonly BeastAct[] Bear = Array.ConvertAll(SmallBear, act => act?.Grown(BeastNature.Grown));

        private static readonly BeastAct[] Wolf =
        {
            new BeastAct("sniffs the ground", true, false, -1f, Rest(0f),
                At(.80f, (Pitch, 11f), (Up, -.07f), (ChestDown, 9f), (Neck, 70f), (Nose, 20f), (Ears, 4f), (Tail, 6f)),
                At(1.1f, (Pitch, 12f), (Neck, 78f), (Nose, 28f), (NeckYaw, 5f), (Sniffs, 1f)),
                At(2.1f, (NeckYaw, 20f), (Neck, 75f), (Tilt, 4f)),
                At(2.7f, (Sniffs, .2f), (Neck, 68f), (NeckYaw, 13f)),
                At(3.6f, (NeckYaw, -16f), (Neck, 79f), (Tilt, -4f), (Sniffs, 1f)),
                At(4.5f, (NeckYaw, -7f), (Neck, 74f), (Tilt, 0f)), Rest(5.6f)),
            new BeastAct("listens", true, false, -1f, Rest(0f),
                At(.35f, (Neck, -13f), (Nose, -7f), (Ears, -9f), (Up, .010f), (Tail, 5f)),
                At(1.0f, (HeadYaw, 20f), (NeckYaw, 9f)), At(1.6f, (Tilt, 15f), (HeadYaw, 18f)), At(2.4f, (Tilt, 13f), (Nose, -5f)),
                At(2.9f, (Tilt, 0f), (HeadYaw, -14f), (NeckYaw, -8f)), At(3.5f, (Tilt, -13f), (HeadYaw, -17f)), At(4.2f, (Tilt, -11f)), Rest(5.1f)),
            // The head goes back, the call swells, wavers and dies away; once more, shorter.
            new BeastAct("howls", true, false, 1.45f, Rest(0f),
                At(.60f, (Neck, 10f), (Nose, 4f), (Ears, 12f), (Up, -.012f)),
                At(1.30f, (Neck, -30f), (Nose, 38f), (Jaw, 5f), (Ears, 34f), (Up, .008f), (ChestDown, -4f), (Tail, -4f)),
                At(1.70f, (Neck, -36f), (Nose, 44f), (Jaw, 19f), (Ahead, .02f)),
                At(2.60f, (Neck, -38f), (Nose, 47f), (Jaw, 16f), (NeckYaw, 5f), (Shakes, .15f)),
                At(3.60f, (Neck, -35f), (Nose, 43f), (Jaw, 20f), (NeckYaw, -4f), (Shakes, .2f)),
                At(4.30f, (Neck, -29f), (Nose, 36f), (Jaw, 7f), (Shakes, 0f), (NeckYaw, 0f)),
                At(4.80f, (Neck, -22f), (Nose, 28f), (Jaw, 3f), (Ahead, 0f)),
                At(5.30f, (Neck, -35f), (Nose, 44f), (Jaw, 18f), (Ahead, .02f)),
                At(6.40f, (Neck, -33f), (Nose, 41f), (Jaw, 14f), (NeckYaw, 5f), (Shakes, .15f)),
                At(7.00f, (Neck, -20f), (Nose, 22f), (Jaw, 3f), (NeckYaw, 0f), (Shakes, 0f)), Rest(8.1f)),
            null, null, null,
            new BeastAct("snaps", true, false, .40f, Rest(0f),
                At(.18f, (Ahead, -.06f), (Up, -.035f), (Neck, 3f), (Snarl, 1f), (Jaw, 8f), (Ears, 45f), (Tuck, 5f)),
                At(.33f, (Ahead, .13f), (Up, -.02f), (Pitch, -3f), (Neck, 13f), (Nose, 17f), (Jaw, 35f), (Tuck, -4f)),
                At(.40f, (Ahead, .17f), (Neck, 16f), (Nose, 12f), (Jaw, 3f)),
                At(.52f, (Ahead, .13f), (HeadYaw, 12f), (Tilt, 10f), (Shakes, .8f)), At(.68f, (Ahead, .07f), (HeadYaw, -12f), (Tilt, -10f), (Jaw, 4f)),
                At(.90f, (Ahead, .0f), (HeadYaw, 0f), (Tilt, 0f), (Shakes, 0f), (Pitch, 0f), (Tuck, 0f), (Up, -.02f), (Neck, 6f), (Nose, 4f)), Rest(1.4f)),
            // Crouch, push off with both hind legs, jaws open in the air and shut on what is there; it lands on the front paws and runs on.
            new BeastAct("leaps and bites", true, false, .95f, new Moment(0f, true, (Hips, 1f)),
                At(.32f, (Up, -.15f), (Ahead, -.10f), (Pitch, 1f), (Tuck, 13f), (Neck, 17f), (Nose, 14f), (Tail, 34f), (Ears, 40f), (Snarl, .8f), (Goes, 0f)),
                At(.46f, (Up, -.12f), (Ahead, -.04f), (Pitch, -9f), (Tuck, 6f), (Neck, 12f), (Goes, 2.1f)).Leg(ForeLeft, .0f).Leg(ForeRight, .0f),
                At(.60f, (Up, .02f), (Ahead, .04f), (Pitch, -19f), (Tuck, -10f), (Neck, 6f), (Nose, 6f), (Goes, 5.2f), (Tail, 25f), (Snarl, 1f)).Leg(ForeLeft, 1f, .10f, .28f, .0f, 70f).Leg(ForeRight, 1f, .04f, .31f, .0f, 72f).Leg(HindLeft, 0f).Leg(HindRight, 0f),
                At(.74f, (Up, .27f), (Pitch, -13f), (Tuck, -12f), (Jaw, 16f), (Goes, 5.4f), (Ahead, 0f)).Leg(ForeLeft, 1f, .27f, .27f, .0f, 40f).Leg(ForeRight, 1f, .22f, .29f, .0f, 46f).Leg(HindLeft, 1f, -.30f, .10f, .0f, 62f).Leg(HindRight, 1f, -.26f, .12f, .0f, 60f),
                At(.88f, (Up, .36f), (Pitch, -3f), (Tuck, -3f), (Neck, 9f), (Nose, 18f), (Jaw, 36f)).Leg(ForeLeft, 1f, .34f, .22f, .0f, 14f).Leg(ForeRight, 1f, .30f, .24f, .0f, 18f).Leg(HindLeft, 1f, -.16f, .20f, .0f, 66f).Leg(HindRight, 1f, -.12f, .21f, .0f, 62f),
                At(.95f, (Up, .34f), (Pitch, 2f), (Neck, 16f), (Nose, 8f), (Jaw, 3f)),
                At(1.05f, (Up, .22f), (Pitch, 10f), (Tuck, 6f), (Neck, 12f), (HeadYaw, 8f), (Goes, 5.2f)).Leg(ForeLeft, .7f, .28f, .10f, .0f, 4f).Leg(ForeRight, .8f, .24f, .13f, .0f, 6f).Leg(HindLeft, 1f, .06f, .26f, .0f, 52f).Leg(HindRight, 1f, .09f, .26f, .0f, 48f),
                At(1.15f, (Up, .05f), (Pitch, 12f), (Tuck, 13f), (Neck, 4f), (HeadYaw, -6f), (Goes, 4.8f)).Leg(ForeLeft, 0f).Leg(ForeRight, .15f, .10f, .03f, .0f, 4f),
                At(1.27f, (Up, -.06f), (Pitch, 6f), (Tuck, 14f), (Neck, 1f), (HeadYaw, 0f), (Goes, 4.2f)).Leg(ForeRight, 0f).Leg(HindLeft, .0f).Leg(HindRight, .3f, .10f, .10f, .0f, 20f),
                At(1.40f, (Up, -.07f), (Pitch, 1f), (Tuck, 6f), (Goes, 3.6f), (Neck, 4f), (Nose, 2f), (Snarl, .8f), (Tail, 12f)).Leg(HindRight, 0f), Rest(1.95f)) { Thrown = (.32f, 1.30f) },
            new BeastAct("is hit", false, false, .0f, Rest(0f),
                At(.08f, (Aside, -.05f), (Roll, -8f), (ChestYaw, -8f), (NeckYaw, -18f), (Tilt, -18f), (Jaw, 18f), (Ears, 21f), (Up, -.04f), (Tuck, 6f), (Tail, -12f)),
                At(.22f, (Aside, -.09f), (Roll, -5f), (ChestYaw, -5f), (NeckYaw, 6f), (Tilt, -4f), (Jaw, 24f), (Ears, 50f), (Snarl, 1f), (Up, -.06f), (Tuck, 9f)).Leg(ForeLeft, 1f, .0f, .07f, .06f, 34f),
                At(.38f, (Aside, -.05f), (Roll, 2f), (ChestYaw, 0f), (NeckYaw, 18f), (Tilt, 5f), (Jaw, 10f), (Up, -.05f)).Leg(ForeLeft, 0f),
                At(.70f, (Aside, 0f), (Roll, 0f), (NeckYaw, 7f), (Tilt, 0f), (Jaw, 5f), (Up, -.02f), (Tuck, 3f), (Tail, -5f)), Rest(1.15f)),
            new BeastAct("falls and lies dead", true, true, .98f, Rest(0f),
                At(.12f, (Up, -.02f), (Neck, -14f), (Nose, 14f), (Jaw, 24f), (Ears, 45f), (Roll, 3f)),
                At(.42f, (Up, -.16f), (Pitch, 10f), (Neck, 6f), (Nose, 6f), (Roll, 7f), (NeckYaw, 5f), (Jaw, 12f), (Aside, .03f), (Tuck, 8f), (Tail, 16f)).Leg(ForeLeft, .35f, .13f, .16f, .0f, 0f).Leg(ForeRight, .4f, .13f, .16f, .0f, 0f),
                At(.62f, (Up, -.27f), (Pitch, 9f), (Roll, 22f), (Neck, -10f), (NeckYaw, -2f), (Aside, .09f), (CroupRoll, 6f))
                    .Leg(ForeLeft, .8f, .20f, .26f, .0f, 10f).Leg(HindLeft, .0f).Leg(ForeRight, .9f, .18f, .30f, .03f, 16f).Leg(HindRight, .3f, .08f, .20f, .02f, 26f),
                At(.98f, (Up, -.526f), (Pitch, 2f), (Roll, 83f), (Aside, .24f), (NeckYaw, -12f), (Neck, 6f), (Jaw, 16f), (CroupRoll, 3f), (Tuck, 4f), (Tail, 14f))
                    .Leg(ForeLeft, 1f, .12f, .13f, -.10f, 56f).Leg(HindLeft, 1f, .10f, .10f, -.10f, 30f).Leg(ForeRight, 1f, .05f, .17f, .0f, 66f).Leg(HindRight, 1f, .14f, .12f, .0f, 32f),
                At(1.12f, (Up, -.510f), (Roll, 79f), (NeckYaw, 10f), (Neck, 8f), (Jaw, 8f), (CroupRoll, 6f)).Leg(ForeLeft, 1f, .15f, .11f, -.04f, 50f).Leg(HindLeft, 1f, .12f, .08f, -.05f, 28f),
                At(1.34f, (Up, -.525f), (Roll, 86f), (NeckYaw, 11f), (Tilt, 2f), (Jaw, 12f), (CroupRoll, 1f), (Tail, 10f)).Leg(ForeLeft, 1f, .12f, .11f, -.19f, 58f).Leg(HindLeft, 1f, .10f, .09f, -.19f, 32f),
                At(2.1f, (Jaw, 7f), (Ears, 16f), (Neck, 4f)), At(3.0f, (Breathless, .3f), (Jaw, 9f)), At(4.0f, (Breathless, 1f), (Jaw, 8f), (Ears, 10f)))
        };
    }
}
