using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Everything that can ever lie in the bag, in the order in which the keys go through it.</summary>
    public enum Belongs { Scroll, Coins, Comb, Sandal, Map, Fangs, Meat, WolfPelts, BearPelts, OldKnife, HunterKnife, Arrows }

    /// <summary>One kind of thing that Ren lays out before him, and what he thinks when he looks at it.</summary>
    public sealed class Belonging
    {
        public Belonging(Belongs what, int all, int shown, Find looks) => (What, All, Shown, Looks) = (what, all, shown, looks);

        public Belongs What { get; }
        /// <summary>How many he has.</summary>
        public int All { get; }
        /// <summary>How many of them are seen: strings of coins, arrows, pelts on a pile. One is one and two are two, up to the most; from there the pile stays as it is.</summary>
        public int Shown { get; }
        public Find Looks { get; }
    }

    /// <summary>What lies in the cloth that Ren carries on his back. No squares and no weights: the things themselves.</summary>
    public static class Baggage
    {
        /// <summary>Coins on one string, and the most of everything that is laid out.</summary>
        public const int OnAString = 20, MostStrings = 4, MostArrows = 9, MostPelts = 5, MostFangs = 3, MostMeat = 3;

        /// <param name="sandal">He carries the sandal of the boy, and has not given it away yet.</param>
        public static List<Belonging> Of(Pack pack, bool sandal)
        {
            var all = new List<Belonging>();
            void One(Belongs what, bool has, Find looks) { if (has) all.Add(new Belonging(what, 1, 1, looks)); }
            void Many(Belongs what, int count, int most, Find looks) { if (count > 0) all.Add(new Belonging(what, count, Math.Min(most, count), looks)); }
            One(Belongs.Scroll, true, Find.Scroll);
            if (pack.Coins > 0) all.Add(new Belonging(Belongs.Coins, pack.Coins, Math.Min(MostStrings, (pack.Coins + OnAString - 1) / OnAString), Find.Purse(pack.Coins)));
            One(Belongs.Comb, pack.HasEmptied(Hoard.Ruin.Place), Find.Comb);
            One(Belongs.Sandal, sandal, Find.Sandal);
            One(Belongs.Map, pack.HasForestMap, Find.Map);
            Many(Belongs.Fangs, pack.Of(Goods.Fang), MostFangs, Find.Fangs(pack.Of(Goods.Fang)));
            Many(Belongs.Meat, pack.Of(Goods.Meat), MostMeat, Find.Meat(pack.Of(Goods.Meat)));
            Many(Belongs.WolfPelts, pack.Of(Goods.WolfPelt), MostPelts, Find.WolfPelts(pack.Of(Goods.WolfPelt), pack.Of(Goods.TornWolfPelt)));
            Many(Belongs.BearPelts, pack.Of(Goods.BearPelt), MostPelts, Find.BearPelts(pack.Of(Goods.BearPelt), pack.Of(Goods.TornBearPelt)));
            One(Belongs.OldKnife, pack.Of(Goods.OldKnife) > 0, Find.OldKnife);
            One(Belongs.HunterKnife, pack.Of(Goods.HunterKnife) > 0, Find.HunterKnife);
            Many(Belongs.Arrows, pack.Arrows, MostArrows, Find.Quiver(pack.Arrows, pack.Bow));
            return all;
        }
    }

    /// <summary>
    /// Laying out the bag: down on both knees; the bundle and the rolled mat come from his back; the mat is rolled out, the bundle set on it, the knot undone and the cloth spread open round what is in it; what is too large for it is laid beside it.
    /// It stays open as long as he looks, and is packed the same way backwards.
    /// </summary>
    public sealed class Unpacking : Handwork
    {
        public const float Length = 18f;
        /// <summary>
        /// Parts of the way until all is open: he is down, it is off his back, the roll lies on the ground, it is rolled out, the bundle stands on it, he has the knot in both hands, it is undone,
        /// the cloth lies open, he has hold of the scroll and the arrows, they lie on the mat.
        /// </summary>
        public const float Down = .075f, Off = .058f, Lies = .144f, Out = .242f, Stands = .312f, Knot = .342f, Undone = .515f, Wide = .842f, Takes = .895f, AllOut = .968f;

        public Unpacking() : base(Length) { }

        protected override void Comes(int moment) { }

        /// <summary>He has looked enough.</summary>
        public bool Packs { get; private set; }
        /// <summary>Somebody comes: everything into the bag, and up.</summary>
        public bool Hurries { get; private set; }

        /// <summary>0 he stands, 1 everything lies before him.</summary>
        public float Laid => Going ? 1f - Math.Abs(2f * Progress - 1f) : 0f;
        public bool IsOpen => Going && Laid >= 1f && !Packs;

        protected override float Stops => Packs ? 1f : .5f;
        protected override float Pace => Hurries ? 5.6f : Packs ? 1.6f : 1f;

        public void LayOut() { (Packs, Hurries) = (false, false); Begin(); }

        /// <summary>Packs up. Before all is open he turns round where he is.</summary>
        public void Pack(bool hurries = false)
        {
            if (!Going) return;
            if (!Packs) TurnsRound();
            (Packs, Hurries) = (true, Hurries || hurries);
        }

        public static float Weight(float laid) => Smooth(laid / Down);
        /// <summary>How much of the mat lies flat, 0..1.</summary>
        public static float Rolled(float laid) => Smooth(Lies, Out, laid);
        /// <summary>How far the cloth has come from the tied knot to lying open, 0..1. The pace of the hands is in the cloth itself; only the moment in which the corners fall apart is held back, or the eye misses it.</summary>
        public static float Opened(float laid)
        {
            const double falls = .44, heldBack = .42, round = 2.0 * Math.PI;
            double t = Math.Min(1.0, Math.Max(0.0, (laid - Knot) / (Wide - Knot)));
            return (float)(t - heldBack / round * (Math.Sin(round * (t - falls)) + Math.Sin(round * falls)));
        }
    }
}
