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
            Token = new Find("token", "Wooden token", "A wheel is burned into it, like a mark of ownership. Tetsuzo may know whose.");
    }
}
