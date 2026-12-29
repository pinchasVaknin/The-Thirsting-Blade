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
            Sandal = new Find("sandal", "A child's sandal", "Straw, mended many times. It has come a long way from the Vale.");

        public static Find Coins(int count) => new Find("coins", $"{count} mon", "Copper coins on a string. They were somebody else's before.");
        public static Find Savings(int count) => new Find("coins", $"{count} mon", "Jubei's savings. Nobody will ask for them.");
        public static Find Kept(int count) => new Find("coins", $"{count} mon", "Seven coins on a red thread. Put aside for a day that did not come.");
        public static Find Offering(int count) => new Find("coins", $"{count} mon", "Under the leaves at the foot of the shrine, as if somebody had left them for you.");
        public static Find Arrows(int count) => new Find("arrows", $"{count} arrows", "Hawk feathers, iron points. Nobody out here makes new ones.");
    }
}
