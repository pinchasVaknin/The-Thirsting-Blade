using System;

namespace Game.Core
{
    /// <summary>What an animal leaves to whoever skins it, and with which knife.</summary>
    public readonly struct Spoils
    {
        public readonly int Fangs, Meat;
        public readonly bool Bear, Torn;

        private Spoils(bool bear, bool torn, int fangs, int meat) => (Bear, Torn, Fangs, Meat) = (bear, torn, fangs, meat);

        /// <summary>A rusty knife tears the pelt and spoils meat; the fangs are the same.</summary>
        public static Spoils Of(BeastKind kind, bool good) => kind == BeastKind.Bear ? new Spoils(true, !good, 2, good ? 3 : 2) : new Spoils(false, !good, 2, good ? 2 : 1);

        public void GoesInto(Pack pack)
        {
            pack.Takes(Bear ? Goods.BearPelt : Goods.WolfPelt);
            if (Torn) pack.Takes(Bear ? Goods.TornBearPelt : Goods.TornWolfPelt);
            pack.Takes(Goods.Fang, Fangs);
            pack.Takes(Goods.Meat, Meat);
        }

        public Find[] Finds => new[] { Bear ? Find.BearPelts(1, Torn ? 1 : 0) : Find.WolfPelts(1, Torn ? 1 : 0), Find.Fangs(Fangs), Find.Meat(Meat) };

        /// <summary>What he can do it with; the better one if he has both.</summary>
        public static bool HasKnife(Pack pack) => pack.Of(Goods.OldKnife) > 0 || pack.Of(Goods.HunterKnife) > 0;
        public static bool HasGoodKnife(Pack pack) => pack.Of(Goods.HunterKnife) > 0;
    }

    /// <summary>
    /// Ren takes the pelt of a dead animal whose eyes he has shut: on his knees behind its back, the left hand on its flank, long cuts with the right. It grows dark over the greater part of the work;
    /// then he has the folded pelt in both hands and puts it away.
    /// </summary>
    public sealed class Skinning : Handwork
    {
        public const float Length = 11f;
        public const int Strokes = 3;
        /// <summary>Parts of the whole: he is down, the knife touches, it grows dark, it is done, it grows light, he puts the pelt away, it is out of sight, he begins to rise.</summary>
        public const float Down = .12f, Cuts = .19f, Darkens = .46f, Done = .58f, Shows = .60f, Puts = .76f, Away = .85f, Rises = .88f;

        public Skinning() : base(Length, Darkens, Done, Away) { }

        public event Action GrowsDark, Taken, PutAway;

        protected override void Comes(int moment) => (moment == 0 ? GrowsDark : moment == 1 ? Taken : PutAway)?.Invoke();

        /// <summary>Until then he can leave it, and nothing has happened.</summary>
        public bool CanLeave => Progress < Darkens;

        public static float Weight(float progress) => Smooth(0f, Down, progress) * (1f - Smooth(Rises, 1f, progress));

        /// <param name="along">Where the knife is on its way: 0 where a cut begins, 1 where it ends.</param>
        /// <param name="lifted">How far it is off the animal, 0..1, on the way back.</param>
        public static void Knife(float progress, out float along, out float lifted)
        {
            float all = Math.Max(0f, Math.Min(Strokes - .001f, (progress - Cuts) / (Darkens + .04f - Cuts) * Strokes)), part = all - (float)Math.Floor(all);
            float back = Smooth(.70f, 1f, part);
            along = Smooth(0f, .66f, part) - back;
            lifted = progress < Cuts ? 1f - Smooth(Down, Cuts, progress) : (float)Math.Sin(Math.PI * back);
        }
    }
}
