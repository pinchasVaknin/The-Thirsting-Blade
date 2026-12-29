using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum Belongs { Scroll, Coins, Comb, Sandal, Arrows }

    /// <summary>One thing that Ren lays out before him, and what he thinks when he looks at it.</summary>
    public sealed class Belonging
    {
        public Belonging(Belongs what, int count, Find looks) => (What, Count, Looks) = (what, count, looks);

        public Belongs What { get; }
        /// <summary>How many of them lie there: strings of coins, arrows.</summary>
        public int Count { get; }
        public Find Looks { get; }
    }

    /// <summary>What lies in the cloth that Ren carries on his back. No squares and no weights: the things themselves.</summary>
    public static class Baggage
    {
        /// <summary>Coins on one string, and the most strings and arrows that are laid out.</summary>
        public const int OnAString = 20, MostStrings = 4, MostArrows = 9;

        /// <param name="sandal">He carries the sandal of the boy, and has not given it away yet.</param>
        public static List<Belonging> Of(Pack pack, bool sandal)
        {
            var all = new List<Belonging> { new Belonging(Belongs.Scroll, 1, Find.Scroll) };
            if (pack.Coins > 0) all.Add(new Belonging(Belongs.Coins, Math.Min(MostStrings, (pack.Coins + OnAString - 1) / OnAString), Find.Purse(pack.Coins)));
            if (pack.HasEmptied(Hoard.Ruin.Place)) all.Add(new Belonging(Belongs.Comb, 1, Find.Comb));
            if (sandal) all.Add(new Belonging(Belongs.Sandal, 1, Find.Sandal));
            if (pack.Arrows > 0) all.Add(new Belonging(Belongs.Arrows, Math.Min(MostArrows, pack.Arrows), Find.Quiver(pack.Arrows, pack.Bow)));
            return all;
        }
    }

    /// <summary>
    /// Laying out the bag: down on both knees; the bundle and the rolled mat come from his back; the mat is rolled out, the bundle set on it, untied, and its mouth drawn wide; what is too large for it is laid beside it.
    /// It stays open as long as he looks, and is packed the same way backwards.
    /// </summary>
    public sealed class Unpacking : Handwork
    {
        public const float Length = 10.4f;
        /// <summary>
        /// Parts of the way until all is open: he is down, it is off his back, the roll lies on the ground, it is rolled out, the bundle stands on it, he has the knot in both hands, it is undone,
        /// the mouth is wide, he has hold of the scroll and the arrows, they lie on the mat.
        /// </summary>
        public const float Down = .13f, Off = .10f, Lies = .25f, Out = .42f, Stands = .54f, Knot = .60f, Undone = .69f, Wide = .80f, Takes = .87f, AllOut = .96f;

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
        protected override float Pace => Hurries ? 3.2f : Packs ? 1.35f : 1f;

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
        /// <summary>How far the knot has come apart, and how wide the mouth is, 0..1.</summary>
        public static float Untied(float laid) => Smooth(Knot, Undone, laid);
        public static float Mouth(float laid) => Smooth(Undone, Wide, laid);
    }
}
