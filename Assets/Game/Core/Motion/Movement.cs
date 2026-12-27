namespace Game.Core
{
    /// <summary>Every movement of a body that can be corrected by hand. Saved by name, so the order may change.</summary>
    public enum Movement
    {
        Stand, Walk, Run, StandArmed, WalkArmed,
        Draw, Sheathe, TakeBothHands, BackToOneHand,
        Ready, StepForward, StepBack, StepLeft, StepRight,
        GuardAbove, GuardUpperRight, GuardRight, GuardLowerRight, GuardBelow, GuardLowerLeft, GuardLeft, GuardUpperLeft,
        CutAbove, CutUpperRight, CutRight, CutLowerRight, CutBelow, CutLowerLeft, CutLeft, CutUpperLeft, Thrust,
        Hit, BalanceLost, Fall
    }

    /// <summary>The joints that can be turned. The order is the order they are applied in: from the hips outwards.</summary>
    public enum BodyPart
    {
        Hips, Spine, Chest, UpperChest, Neck, Head,
        RightShoulder, RightUpperArm, RightLowerArm, RightHand,
        LeftShoulder, LeftUpperArm, LeftLowerArm, LeftHand,
        RightUpperLeg, RightLowerLeg, RightFoot,
        LeftUpperLeg, LeftLowerLeg, LeftFoot,
        RightThumb1, RightThumb2, RightThumb3, RightIndex1, RightIndex2, RightIndex3, RightMiddle1, RightMiddle2, RightMiddle3, RightRing1, RightRing2, RightRing3, RightLittle1, RightLittle2, RightLittle3,
        LeftThumb1, LeftThumb2, LeftThumb3, LeftIndex1, LeftIndex2, LeftIndex3, LeftMiddle1, LeftMiddle2, LeftMiddle3, LeftRing1, LeftRing2, LeftRing3, LeftLittle1, LeftLittle2, LeftLittle3
    }

    public static class Movements
    {
        public const int Count = (int)Movement.Fall + 1;
        public const int Parts = (int)BodyPart.LeftFoot + 1;
        /// <summary>Three numbers a joint (degrees about its axes), three for the place of the hips (metres), then the fingers.</summary>
        public const int Channels = Parts * 3 + 3 + (AllParts - Parts) * 3;
        public const int HipsPlace = Parts * 3;
        /// <summary>The body and all the joints of the fingers.</summary>
        public const int AllParts = (int)BodyPart.LeftLittle3 + 1;

        /// <summary>Where the three numbers of a joint stand. The fingers came later, so they stand after the place of the hips.</summary>
        public static int Channel(BodyPart part) => (int)part * 3 + ((int)part >= Parts ? 3 : 0);

        public static bool IsLeft(BodyPart p) =>
            p >= BodyPart.LeftShoulder && p <= BodyPart.LeftHand || p >= BodyPart.LeftUpperLeg && p <= BodyPart.LeftFoot || p >= BodyPart.LeftThumb1;

        /// <summary>The end of the movement is its beginning.</summary>
        public static bool Loops(Movement m) => m == Movement.Walk || m == Movement.Run || m == Movement.WalkArmed || m >= Movement.StepForward && m <= Movement.StepRight;

        /// <summary>Guards and cuts come from any angle; this says between which two of the eight known sides it lies, and how near to the second.</summary>
        public static void Between(float angle, Movement first, out Movement a, out Movement b, out float t)
        {
            float side = (angle % 360f + 360f) % 360f / 45f;
            int i = (int)side;
            t = side - i;
            a = first + i % 8;
            b = first + (i + 1) % 8;
        }
    }
}
