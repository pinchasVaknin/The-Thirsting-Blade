namespace Game.Core
{
    /// <summary>A thing Ren has found, and what he sees when he looks at it.</summary>
    public sealed class Find
    {
        public Find(string picture, string name, string words) => (Picture, Name, Words) = (picture, name, words);

        /// <summary>What its picture is called.</summary>
        public string Picture { get; }
        public string Name { get; }
        public string Words { get; }

        public static readonly Find
            Key = new Find("key", "Key to the cage", "Iron, on a loop of rope. It hung on Jubei's belt."),
            Token = new Find("token", "Wooden token", "A wheel is burned into it, like a mark of ownership. Tetsuzo may know whose."),
            Bow = new Find("bow", "Bow and quiver", "A short bow, black with lacquer, well kept. It has hunted men."),
            Comb = new Find("comb", "Wooden comb", "Two names are cut into it. Somebody left it here, and meant to come back."),
            Sandal = new Find("sandal", "A child's sandal", "Straw, mended many times. It has come a long way from the Vale."),
            Map = new Find("map", "Map of the cedar road", "From the Vale up to the old fort. M opens it."),
            OldKnife = new Find("old_knife", "Old knife", "Rust to the handle. It takes a pelt off an animal, and spoils half of it."),
            HunterKnife = new Find("hunter_knife", "The hunter's knife", "Matahei's own. It takes a pelt off whole."),
            Scroll = new Find("scroll", "The master's scroll", "The ways of the sword, painted by his own hand. More than half of it is bare.");

        public static Find OneArrow => new Find("arrows", "1 arrow", "Yours. The point is still good.");

        /// <summary>He has put it to what he had: how much came, and how much it is now.</summary>
        public Find Of(int all) => new Find(Picture, $"+{Name}     {all} in all", Words);
        /// <summary>The same for whatever it is: only what is counted has a number.</summary>
        public Find In(Pack pack) => Picture == "coins" ? Of(pack.Coins) : Picture == "arrows" ? Of(pack.Arrows) : this;

        /// <summary>All the money he has.</summary>
        public static Find Purse(int count) => new Find("coins", $"{count} mon", "Copper, worn smooth. It weighs more than it buys.");
        public static Find Quiver(int count, bool bow) => new Find("arrows", count == 1 ? "One arrow" : $"{count} arrows", bow ? "Hawk feathers, iron points. They belong to the bow on your back." : "Hawk feathers, iron points, and no bow to shoot them with.");

        private static string Counted(int count, string one, string many) => count == 1 ? "One " + one : $"{count} {many}";
        /// <summary>What a rusty knife has done to them.</summary>
        private static string Pelts(int count, int torn, string whole) => torn <= 0 ? whole : torn >= count ? (count == 1 ? "Torn" : "All of them torn") + " where the rust caught. Worth half of what it could be." : whole + $" {torn} of them torn.";
        public static Find WolfPelts(int count, int torn = 0) => new Find("wolf_pelt", Counted(count, "wolf pelt", "wolf pelts"), Pelts(count, torn, "Grey, thick at the neck. Warm on a winter road, and worth money to whoever sews."));
        public static Find BearPelts(int count, int torn = 0) => new Find("bear_pelt", Counted(count, "bear pelt", "bear pelts"), Pelts(count, torn, "Heavy, and black as wet earth. A man could sleep on it in the snow."));
        public static Find Fangs(int count) => new Find("fang", Counted(count, "fang", "fangs"), "As long as a finger. Hunters wear them, others pay for them.");
        public static Find Meat(int count) => new Find("meat", Counted(count, "piece of meat", "pieces of meat"), "Wrapped in a sheath of bamboo. It wants a fire.");

        public static Find Coins(int count) => new Find("coins", $"{count} mon", "Copper coins on a string. They were somebody else's before.");
        public static Find Savings(int count) => new Find("coins", $"{count} mon", "Jubei's savings. Nobody will ask for them.");
        public static Find Kept(int count) => new Find("coins", $"{count} mon", "Seven coins on a red thread. Put aside for a day that did not come.");
        public static Find Offering(int count) => new Find("coins", $"{count} mon", "Under the leaves at the foot of the shrine, as if somebody had left them for you.");
        public static Find Arrows(int count) => new Find("arrows", $"{count} arrows", "Hawk feathers, iron points. Nobody out here makes new ones.");
    }
}
