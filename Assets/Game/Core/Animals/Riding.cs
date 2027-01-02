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

    public enum HorseMood { Lame, Waits, Goes, Comes, Ridden }

    /// <summary>
    /// What a horse without a rider does: it stays where it is left and comes when it is whistled for, goes out of the way of a fight and waits there until it is whistled for, waits too where it finds no way to him.
    /// A lame one stands where it is.
    /// </summary>
    public sealed class HorseWill
    {
        /// <summary>It stops when it is so near; so far from danger it goes; so long it looks for a way.</summary>
        public const float Near = 3.4f, Safe = 17f, Patience = 4f;
        /// <summary>Afraid it runs so far.</summary>
        public const float FarOff = 48f;

        private float _lost;
        private bool _walks;

        public HorseMood Mood { get; private set; }

        public HorseWill(bool lame) => Mood = lame ? HorseMood.Lame : HorseMood.Waits;

        public void Heals() { if (Mood == HorseMood.Lame) Mood = HorseMood.Waits; }
        public void Mounted() { if (Mood != HorseMood.Lame) Mood = HorseMood.Ridden; }
        public void Dismounted() { if (Mood == HorseMood.Ridden) Set(HorseMood.Waits); }
        /// <returns>False if it cannot come, or does not dare to.</returns>
        public bool Whistled(bool afraid = false)
        {
            if (afraid || Mood == HorseMood.Lame || Mood == HorseMood.Ridden) return false;
            Set(HorseMood.Comes);
            return true;
        }

        private void Set(HorseMood mood) => (Mood, _lost, _walks) = (mood, 0f, false);

        /// <summary>How fast it wants to go now, metres a second; where to says <see cref="Mood"/>: to him, or away from the danger.</summary>
        /// <param name="toHim">Metres to him; <paramref name="toDanger"/> to the nearest who fights him, infinite if nobody does.</param>
        /// <param name="hasWay">It knows how to get there.</param>
        public float Tick(float toHim, float toDanger, bool hasWay, HorsePaces paces, float dt, bool afraid = false)
        {
            if (Mood == HorseMood.Lame || Mood == HorseMood.Ridden) return 0f;
            bool danger = toDanger < float.MaxValue;
            if (danger && Mood != HorseMood.Goes && (afraid && toDanger < FarOff * .7f || Mood != HorseMood.Waits || toDanger < Safe * .6f)) Set(HorseMood.Goes);
            if (Mood == HorseMood.Goes)
            {
                if (!danger || toDanger > (afraid ? FarOff : Safe)) { Set(HorseMood.Waits); return 0f; }
                return afraid ? paces.gallop * .85f : paces.trot;
            }
            if (Mood == HorseMood.Waits) return 0f;
            _lost = hasWay ? 0f : _lost + dt;
            if (_lost > Patience) { Set(HorseMood.Waits); return 0f; }
            _walks = toHim > (_walks ? Near : Near + .3f);
            if (!_walks) { Set(HorseMood.Waits); return 0f; } // it stays where it is left; only the whistle fetches it (the user's decision)
            if (!hasWay) return 0f;
            return Pace(toHim, paces);
        }

        /// <summary>Near him it walks, further away it trots, and only from far away it comes at a gallop.</summary>
        public static float Pace(float far, HorsePaces paces) => far > 20f ? paces.gallop * .72f : far > 7f ? paces.trot : paces.walk;
    }

    /// <summary>
    /// The bleeding leg of a lame horse is bandaged: down on one knee beside it, a hand on the leg, a roll of white linen out of the kimono, its end laid on,
    /// round after round up the leg, the one hand giving the roll to the other behind it, and a knot.
    /// </summary>
    public sealed class Bandaging : Handwork
    {
        public const float Length = 12f;
        /// <summary>Parts of the whole.</summary>
        public const float Kneels = .11f, TakesOut = .20f, Starts = .29f, Wound = .79f, Tied = .90f;
        /// <summary>How often the roll goes round the leg.</summary>
        public const int Rounds = 5;

        public Bandaging() : base(Length, TakesOut, Starts, Starts + (Wound - Starts) / 3f, Starts + (Wound - Starts) * 2f / 3f, Wound, Tied) { }

        /// <summary>He has the roll; the cloth goes round; the knot is tight.</summary>
        public event Action Takes, Pulls, Ties;

        protected override void Comes(int moment) => (moment == 0 ? Takes : moment == 5 ? Ties : Pulls)?.Invoke();

        /// <summary>How much of standing at ease is gone.</summary>
        public static float Weight(float progress) => Smooth(progress / Kneels) * (1f - Smooth(Tied + .02f, 1f, progress));
        /// <summary>How much of it is on the leg, 0..1.</summary>
        public static float Winds(float progress)
        {
            float t = Math.Max(0f, Math.Min(1f, (progress - Starts) / (Wound - Starts)));
            return .8f * t + .2f * Smooth(t); // he begins and ends more slowly
        }
        /// <summary>Which hand has the roll, 0 the left one, 1 the right one. It goes from the near side round by his right, and behind the leg into the left hand.</summary>
        public static float InTheRight(float progress)
        {
            double a = Winds(progress) * Rounds * 2d * Math.PI;
            return Winds(progress) <= 0f ? 1f : Math.Max(0f, Math.Min(1f, .5f + 1.6f * (float)Math.Sin(a)));
        }
    }
}
