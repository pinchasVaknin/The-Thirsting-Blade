using System;

namespace Game.Core
{
    public enum BeastKind { Bear, Wolf }

    /// <summary>How far one joint goes from how the animal stands, degrees. Positive folds the leg.</summary>
    public readonly struct FoldRange
    {
        public readonly float Low, High;
        public FoldRange(float low, float high) => (Low, High) = (low, high);
        public float Clamp(float x) => HorseGait.Clamp(x, Low, High);
        public float Beyond(float x) => Math.Max(0f, Math.Max(Low - x, x - High));
    }

    /// <summary>How a leg goes in each pace: walk, trot, gallop.</summary>
    public sealed class LegStyle
    {
        /// <summary>How high the foot is carried, metres; how far its heel is up when it leaves the ground, and at most in the air, degrees.</summary>
        public float[] Lifts, Leaves, Folds;
        /// <summary>How near the feet come to one line, against how they stand; 1 as wide.</summary>
        public float[] Narrow;
        /// <summary>The toes hang down in the air, degrees against the foot.</summary>
        public float Curls;
        /// <summary>How much of the way of the whole leg the shoulder blade goes along.</summary>
        public float Blade;
        /// <summary>The heel sinks this much when the body crouches by a tenth of a metre, degrees.</summary>
        public float Sinks;
        /// <summary>Top joint (blade or hip), shoulder or knee, elbow or ankle, wrist (front only), toes.</summary>
        public FoldRange[] Joints;
    }

    /// <summary>How far the body swings in each pace, metres and degrees. What each means stands in <see cref="BeastCarriage"/>.</summary>
    public sealed class SwayStyle
    {
        /// <summary>How much lower the body is carried than it stands; its legs would be too short else.</summary>
        public float WalkSinks;
        public float WalkHeave, WalkSway, WalkPitch, WalkChestRoll, WalkCroupRoll, WalkCroupYaw, WalkHead, WalkNod;
        public float TrotSinks, TrotHeave, TrotRoll, TrotYaw;
        public float GallopSinks, GallopHeave, GallopTwice, GallopPitch, GallopTuck, GallopNeck, GallopNod;
        /// <summary>The neck in each pace, down, against how it stands; the nose goes out by as much of it.</summary>
        public float[] Neck;
        public float Nose;
    }

    /// <summary>What makes a bear a bear and a wolf a wolf: its gait, how its body swings, how far its joints go. How fast it is stands in its asset.</summary>
    public sealed class BeastNature
    {
        public BeastKind Kind;
        public GaitStyle Gait;
        public LegStyle Fore, Hind;
        public SwayStyle Sway;
        /// <summary>From the ball of the foot to the tip of the claws, metres.</summary>
        public float ForeToes, HindToes;
        /// <summary>Half as thick as the body is, lying on its side, metres.</summary>
        public float Thick;
        /// <summary>How much of a turn the back takes along: a wolf bends like a bow.</summary>
        public float Bends;

        /// <summary>The bear was drawn a metre high at the shoulders; the user took that for a cub. It is so much larger now, and so are all its metres.</summary>
        public const float Grown = 1.35f;

        public static BeastNature Of(BeastKind kind) => kind == BeastKind.Bear ? Bear : Wolf;

        /// <summary>Heavy and rolling. Its shoulders swing from side to side over the front paws, the head low between them, and it sets down the whole sole behind.</summary>
        public static readonly BeastNature Bear = new BeastNature
        {
            Kind = BeastKind.Bear, Gait = GaitStyle.Bear, ForeToes = .108f, HindToes = .0891f, Thick = .3713f, Bends = .75f,
            Fore = new LegStyle
            {
                Lifts = new[] { .1148f, .162f, .2565f }, Leaves = new[] { 30f, 34f, 38f }, Folds = new[] { 62f, 74f, 84f }, Narrow = new[] { .92f, .84f, .72f }, Curls = 22f, Blade = .36f, Sinks = 0f,
                Joints = new[] { new FoldRange(-26f, 30f), new FoldRange(-68f, 70f), new FoldRange(-36f, 110f), new FoldRange(-38f, 122f), new FoldRange(-60f, 85f) }
            },
            Hind = new LegStyle
            {
                Lifts = new[] { .081f, .1148f, .189f }, Leaves = new[] { 32f, 35f, 38f }, Folds = new[] { 44f, 54f, 64f }, Narrow = new[] { .92f, .84f, .72f }, Curls = 14f, Blade = 0f, Sinks = 0f,
                Joints = new[] { new FoldRange(-88f, 95f), new FoldRange(-44f, 104f), new FoldRange(-66f, 42f), new FoldRange(-50f, 85f) }
            },
            Sway = new SwayStyle
            {
                WalkSinks = .0473f, WalkHeave = .0162f, WalkSway = .0459f, WalkPitch = 1.1f, WalkChestRoll = 4.4f, WalkCroupRoll = 4.6f, WalkCroupYaw = 4.6f, WalkHead = 5.5f, WalkNod = 3.2f,
                TrotSinks = .0607f, TrotHeave = .027f, TrotRoll = 3.6f, TrotYaw = 4.2f,
                GallopSinks = .0675f, GallopHeave = .081f, GallopTwice = 0f, GallopPitch = 8.5f, GallopTuck = 11f, GallopNeck = 5f, GallopNod = 7f,
                Neck = new[] { 11f, 12f, 8f }, Nose = .45f
            }
        };

        /// <summary>Light and long. The back lies still in a trot and folds and stretches like a bow in a gallop.</summary>
        public static readonly BeastNature Wolf = new BeastNature
        {
            Kind = BeastKind.Wolf, Gait = GaitStyle.Wolf, ForeToes = .062f, HindToes = .054f, Thick = .118f, Bends = 1.35f,
            Fore = new LegStyle
            {
                Lifts = new[] { .070f, .11f, .19f }, Leaves = new[] { 38f, 42f, 42f }, Folds = new[] { 74f, 96f, 112f }, Narrow = new[] { .70f, .50f, .52f }, Curls = 30f, Blade = .40f, Sinks = 0f,
                Joints = new[] { new FoldRange(-30f, 30f), new FoldRange(-70f, 82f), new FoldRange(-40f, 114f), new FoldRange(-34f, 130f), new FoldRange(-62f, 92f) }
            },
            Hind = new LegStyle
            {
                Lifts = new[] { .060f, .085f, .15f }, Leaves = new[] { 34f, 38f, 40f }, Folds = new[] { 48f, 62f, 76f }, Narrow = new[] { .66f, .50f, .56f }, Curls = 26f, Blade = 0f, Sinks = 14f,
                Joints = new[] { new FoldRange(-78f, 95f), new FoldRange(-38f, 106f), new FoldRange(-46f, 88f), new FoldRange(-70f, 92f) }
            },
            Sway = new SwayStyle
            {
                WalkSinks = .022f, WalkHeave = .008f, WalkSway = .013f, WalkPitch = 1f, WalkChestRoll = 1.8f, WalkCroupRoll = 3f, WalkCroupYaw = 3.6f, WalkHead = 1.2f, WalkNod = 2.2f,
                TrotSinks = .034f, TrotHeave = .016f, TrotRoll = 1.1f, TrotYaw = 2.2f,
                GallopSinks = .042f, GallopHeave = .040f, GallopTwice = .022f, GallopPitch = 5.5f, GallopTuck = 19f, GallopNeck = 5f, GallopNod = 5f,
                Neck = new[] { 9f, 13f, 22f }, Nose = .75f
            }
        };
    }

    /// <summary>
    /// How the body of a bear or a wolf goes with its legs, metres and degrees. Walking it swings over the leg that carries, the shoulders after the hips; trotting it sinks into every
    /// pair and rises between; in a gallop it rocks once a stride and folds its loin to bring the hind legs under. The same thought as <see cref="HorseCarriage"/>.
    /// </summary>
    public struct BeastCarriage
    {
        /// <summary>Up; to the right.</summary>
        public float Heave, Sway;
        /// <summary>Forehand down.</summary>
        public float Pitch;
        /// <summary>The shoulders and the hips, right side down; the hips tucked under, right hip ahead.</summary>
        public float ChestRoll, CroupRoll, Tuck, CroupYaw;
        /// <summary>The neck against the ribs, down and to the right; the head against the neck, nose out.</summary>
        public float Neck, NeckYaw, Nose;

        public static BeastCarriage Of(BeastNature nature, HorseGait gait, float speed)
        {
            SwayStyle s = nature.Sway;
            GaitStyle style = nature.Gait;
            float gallop = HorseGait.Smooth(gait.Galloping), trot = HorseGait.Smooth(gait.Trotting), walk = Math.Max(0f, 1f - gallop - trot) * gait.Moving, at = gait.Phase, bound = gait.Bound;
            float fast = HorseGait.Clamp((speed - style.StretchesFrom) / style.StretchesOver, 0f, 1f), half = gait.Duty * .5f;
            float hips = style.WalkLands[HorseGait.HindLeft] + half, shoulders = style.WalkLands[HorseGait.ForeLeft] + half; // the left one carries most then
            float pairs = style.TrotLands[HorseGait.ForeLeft] < .3f ? style.TrotLands[HorseGait.ForeLeft] * .5f + half : half;
            float under = HorseGait.Mix(.55f, 1f, fast);
            return new BeastCarriage
            {
                Heave = walk * (-s.WalkSinks + s.WalkHeave * (-1f + Wave(2f * (at - shoulders)))) - trot * (s.TrotSinks + s.TrotHeave * Wave(2f * (at - pairs)))
                      + gallop * (-s.GallopSinks + s.GallopHeave * Wave(bound - .90f) + fast * s.GallopTwice * Wave(2f * (bound - .40f))),
                Sway = -walk * s.WalkSway * Wave(at - (hips + shoulders) * .5f) - trot * s.WalkSway * .35f * Wave(at - pairs),
                Pitch = -walk * s.WalkPitch * Wave(2f * (at - hips)) - gallop * s.GallopPitch * Wave(bound - .19f),
                ChestRoll = walk * s.WalkChestRoll * Wave(at - shoulders) + trot * s.TrotRoll * Wave(at - pairs),
                CroupRoll = walk * s.WalkCroupRoll * Wave(at - hips) + trot * s.TrotRoll * Wave(at - pairs),
                Tuck = gallop * under * s.GallopTuck * (.12f + Wave(bound - .95f)),
                CroupYaw = -walk * s.WalkCroupYaw * Wave(at) - trot * s.TrotYaw * Wave(at),
                Neck = walk * (s.Neck[0] + s.WalkNod * Wave(2f * (at - shoulders))) + trot * (s.Neck[1] + s.WalkNod * .35f * Wave(2f * (at - pairs)))
                     + gallop * (s.Neck[2] * HorseGait.Mix(.7f, 1f, fast) + s.GallopNeck * Wave(bound - .66f)),
                NeckYaw = walk * s.WalkHead * Wave(at - shoulders + .06f) + trot * s.WalkHead * .3f * Wave(at - pairs),
                Nose = s.Nose * (walk * s.Neck[0] + trot * s.Neck[1] + gallop * s.Neck[2]) + walk * s.WalkNod * .5f * Wave(2f * (at - shoulders) - .1f) - gallop * s.GallopNod * Wave(bound - .24f)
            };
        }

        /// <summary>What is left of it when the life goes out of the body.</summary>
        public BeastCarriage Fading(float left) => new BeastCarriage
        {
            Heave = Heave * left, Sway = Sway * left, Pitch = Pitch * left, ChestRoll = ChestRoll * left, CroupRoll = CroupRoll * left, Tuck = Tuck * left, CroupYaw = CroupYaw * left,
            Neck = Neck * left, NeckYaw = NeckYaw * left, Nose = Nose * left
        };

        private static float Wave(float turns) => (float)Math.Cos(turns * 2.0 * Math.PI);
    }
}
