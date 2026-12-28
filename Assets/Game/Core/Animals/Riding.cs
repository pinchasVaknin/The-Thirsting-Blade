using System;

namespace Game.Core
{
    /// <summary>Getting on a horse, 0..1; getting off is the same way back. First the hands, then one foot in the stirrup, up on it, the other leg over the croup, and down into the saddle.</summary>
    public static class Mounting
    {
        public const float Up = 2.9f, Down = 2.3f;
        /// <summary>Parts of the whole: he no longer stands at ease, he leaves the ground, he is in the saddle, he has the reins.</summary>
        public const float Bends = .16f, Leaves = .30f, Sits = .88f, HasReins = .97f;
    }

    /// <summary>What a rider asks of the horse: ahead it walks off and soon trots, with the run key it gallops, let go it comes to a stand, pulled back it stands sooner.</summary>
    public sealed class Reins
    {
        /// <summary>So long it only walks, seconds.</summary>
        public const float WalksFor = 2.2f;
        public const float TurnsStanding = 48f, Turns = 62f;

        private float _ahead;

        /// <summary>Metres a second.</summary>
        public float Speed { get; private set; }
        /// <summary>Degrees a second to the right.</summary>
        public float Turn { get; private set; }
        public bool PullsUp { get; private set; }

        /// <param name="ahead">-1..1, back and ahead.</param>
        /// <param name="aside">-1..1, to the right.</param>
        /// <param name="now">How fast it goes, metres a second.</param>
        public void Tick(float ahead, float aside, bool run, float now, HorsePaces paces, float dt)
        {
            PullsUp = ahead < -.2f;
            bool goes = ahead > .2f;
            _ahead = goes ? _ahead + dt : 0f;
            if (goes && now > paces.trotFrom) _ahead = Math.Max(_ahead, WalksFor); // it goes on from what it does
            Speed = !goes ? 0f : run ? paces.gallop : _ahead < WalksFor ? paces.walk : paces.trot;
            Turn = aside * (now < .3f && !goes ? TurnsStanding : Turns);
        }
    }

    /// <summary>A horse sees where it goes: how fast it may be with so much free way before it.</summary>
    public static class Caution
    {
        /// <summary>It stops so far from what stands there, metres from the breast; the head reaches further than the breast.</summary>
        public const float Keeps = 1.05f;

        public static float Speed(float free, float brakes) => (float)Math.Sqrt(2f * brakes * Math.Max(0f, free - Keeps));
        /// <summary>So far it has to look.</summary>
        public static float Looks(float speed, float brakes) => Keeps + 1.5f + speed * speed / (2f * brakes) + speed * .25f;
    }

    public enum HorseMood { Lame, Follows, Waits, Goes, Comes, Ridden }

    /// <summary>
    /// What a horse without a rider does: it walks after Ren, goes out of the way of a fight and waits there until it is whistled for, waits too where it finds no way to him.
    /// A lame one stands where it is.
    /// </summary>
    public sealed class HorseWill
    {
        /// <summary>It sets off when he is so far, and stops when it is so near; so far from danger it goes; so long it looks for a way.</summary>
        public const float SetsOff = 6.5f, Near = 3.4f, Safe = 17f, Patience = 4f;

        private float _lost;
        private bool _walks;

        public HorseMood Mood { get; private set; }

        public HorseWill(bool lame) => Mood = lame ? HorseMood.Lame : HorseMood.Follows;

        public void Heals() { if (Mood == HorseMood.Lame) Mood = HorseMood.Follows; }
        public void Mounted() { if (Mood != HorseMood.Lame) Mood = HorseMood.Ridden; }
        public void Dismounted() { if (Mood == HorseMood.Ridden) Set(HorseMood.Follows); }
        /// <returns>False if it cannot come.</returns>
        public bool Whistled()
        {
            if (Mood == HorseMood.Lame || Mood == HorseMood.Ridden) return false;
            Set(HorseMood.Comes);
            return true;
        }

        private void Set(HorseMood mood) => (Mood, _lost, _walks) = (mood, 0f, false);

        /// <summary>How fast it wants to go now, metres a second; where to says <see cref="Mood"/>: to him, or away from the danger.</summary>
        /// <param name="toHim">Metres to him; <paramref name="toDanger"/> to the nearest who fights him, infinite if nobody does.</param>
        /// <param name="hasWay">It knows how to get there.</param>
        public float Tick(float toHim, float toDanger, bool hasWay, HorsePaces paces, float dt)
        {
            if (Mood == HorseMood.Lame || Mood == HorseMood.Ridden) return 0f;
            bool danger = toDanger < float.MaxValue;
            if (danger && Mood != HorseMood.Goes && (Mood != HorseMood.Waits || toDanger < Safe * .6f)) Set(HorseMood.Goes);
            if (Mood == HorseMood.Goes)
            {
                if (!danger || toDanger > Safe) { Set(HorseMood.Waits); return 0f; }
                return paces.trot;
            }
            if (Mood == HorseMood.Waits) return 0f;
            _lost = hasWay ? 0f : _lost + dt;
            if (_lost > Patience) { Set(HorseMood.Waits); return 0f; }
            _walks = toHim > (_walks ? Near : Mood == HorseMood.Comes ? Near + .3f : SetsOff);
            if (!_walks) { if (Mood == HorseMood.Comes) Set(HorseMood.Follows); return 0f; }
            if (!hasWay) return 0f;
            return Pace(toHim, Mood == HorseMood.Comes, paces);
        }

        /// <summary>Near him it walks, further away it trots, and only from far away it comes at a gallop.</summary>
        public static float Pace(float far, bool called, HorsePaces paces) => far > (called ? 20f : 26f) ? paces.gallop * .72f : far > (called ? 7f : 10f) ? paces.trot : paces.walk;
    }

    /// <summary>
    /// A stone is taken out of the hoof of a lame horse: down on one knee beside it, the hand goes down the leg, the leg comes up, the hoof lies in the left hand,
    /// the fingers of the right work the stone loose, it comes out, the leg is set down.
    /// </summary>
    public sealed class HoofStone : Handwork
    {
        public const float Length = 9.5f;
        /// <summary>Parts of the whole.</summary>
        public const float Kneels = .13f, Holds = .20f, Lifted = .34f, Works = .42f, Out = .66f, Thrown = .76f, Lowers = .78f, Stands = .89f;

        public HoofStone() : base(Length, Holds, Out, Thrown, Stands) { }

        /// <summary>He has the leg; the stone is out; it lies on the ground; the horse stands on all four.</summary>
        public event Action TakesLeg, StoneOut, Throws, Sound;

        protected override void Comes(int moment) => (moment == 0 ? TakesLeg : moment == 1 ? StoneOut : moment == 2 ? Throws : Sound)?.Invoke();

        /// <summary>How much of standing at ease is gone.</summary>
        public static float Weight(float progress) => Smooth(progress / Kneels) * (1f - Smooth(Stands, 1f, progress));
        /// <summary>How high the hoof is, 0..1.</summary>
        public static float Lift(float progress) => Smooth(Holds, Lifted, progress) * (1f - Smooth(Lowers, Stands, progress));
        /// <summary>The fingers pull, three times and harder each time, -1..1.</summary>
        public static float Pulls(float progress)
        {
            float t = (progress - Works) / (Out - Works);
            return t <= 0f || t >= 1f ? 0f : (float)Math.Sin(t * 3f * 2f * Math.PI) * (.45f + .55f * t);
        }
    }
}
