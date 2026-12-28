using System;

namespace Game.Core
{
    /// <summary>
    /// How the body of a horse goes with its legs, metres and degrees. A walking horse rises over each front leg and then over each hind leg, and nods against it. In a trot
    /// it sinks into each pair and is thrown up. In a gallop it rocks once a stride, folds its loin to bring the hind legs under and stretches it to push off.
    /// </summary>
    public struct HorseCarriage
    {
        /// <summary>Up; to the right.</summary>
        public float Heave, Sway;
        /// <summary>Forehand down; right side down.</summary>
        public float Pitch, Roll;
        /// <summary>The croup against the ribs: tucked under, right side down, right hip ahead.</summary>
        public float Tuck, CroupRoll, CroupYaw;
        /// <summary>The neck against the ribs, down; the head against the neck, nose out.</summary>
        public float Neck, Nose;

        public static HorseCarriage Of(HorseGait gait, float speed)
        {
            float gallop = HorseGait.Smooth(gait.Galloping), trot = HorseGait.Smooth(gait.Trotting), walk = Math.Max(0f, 1f - gallop - trot), moving = gait.Moving;
            float fast = HorseGait.Clamp((speed - 5f) / 4f, 0f, 1f), at = gait.Phase, bound = gait.Bound, lead = gait.Lead;
            float steps = walk * moving; // a horse that hardly moves hardly rocks
            var c = new HorseCarriage
            {
                Heave = -.018f * steps + trot * (-.030f - .030f * Wave(2f * (at - .23f))) + gallop * (-.045f + .042f * Wave(bound - .92f)),
                Sway = -.016f * steps * Wave(at - .305f),
                Pitch = -1.3f * steps * Wave(2f * (at - .055f)) - gallop * HorseGait.Mix(5.2f, 3.6f, fast) * Wave(bound - HorseGait.Mix(.13f, .07f, fast)),
                Roll = -1.1f * steps * Wave(at - .305f) + gallop * lead * -1.2f * Wave(bound - .4f),
                Tuck = gallop * (1.5f + HorseGait.Mix(6f, 9f, fast) * Wave(bound - .93f)) + .9f * steps * Wave(2f * (at - .02f)),
                CroupRoll = 2.4f * steps * Wave(at - .305f) + 1.2f * trot * Wave(at - .22f),
                CroupYaw = -2.6f * steps * Wave(at) - 1.4f * trot * Wave(at) + 2.5f * gallop * lead,
                Neck = steps * (5f + 4.2f * Wave(2f * (at - .10f))) + trot * (-3f + 1.4f * Wave(2f * (at - .30f))) + gallop * (HorseGait.Mix(4f, 13f, fast) + 4.5f * Wave(bound - .62f)),
                Nose = steps * (2f - 1.6f * Wave(2f * (at - .13f))) - 3f * trot + gallop * (HorseGait.Mix(4f, 15f, fast) - 2.2f * Wave(bound - .66f))
            };
            return c;
        }

        private static float Wave(float turns) => (float)Math.Cos(turns * 2.0 * Math.PI);
    }

    /// <summary>
    /// How far the joints of a horse go from how it stands, degrees. Positive folds the leg. The model stands with a closely folded shoulder (95 degrees between blade and arm),
    /// so that one opens a long way before it is straight.
    /// </summary>
    public static class HorseJoints
    {
        /// <summary>The shoulder blade turns on the ribs (positive brings the leg ahead); the elbow; the knee, which never bends forward; the fetlock, which sinks under weight.</summary>
        public static readonly (float low, float high) Blade = (-16f, 16f), Shoulder = (-62f, 42f), Elbow = (-54f, 85f), Knee = (0f, 125f), Fetlock = (-55f, 95f), Hoof = (-32f, 45f),
            /* hip: positive brings the leg ahead */ Hip = (-44f, 50f), Stifle = (-26f, 85f), Hock = (-24f, 90f);

        public static float Clamp(float x, (float low, float high) range) => HorseGait.Clamp(x, range.low, range.high);
        public static float Beyond(float x, (float low, float high) range) => Math.Max(0f, Math.Max(range.low - x, x - range.high));
    }
}
