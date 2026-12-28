namespace Game.Core
{
    /// <summary>What is said at the overturned cart on the high road. The course is the user's; the words are a proposal of ours, not from Docs/Story.md.</summary>
    public static class RoadWords
    {
        public const string Old = "Man under the cart", Leader = "Leader";

        public static readonly string[] Shouts = { "Help! Is somebody there? Here, under the cart!", "I hear you! Do not go past, I beg you!", "My leg... Somebody!" };
        public const string Explains = "The wheel came off and she went over on me. The horse ran. Lift her, only a hand's breadth!";
        public const string Higher = "Yes... yes, she moves! A little higher!";
        public const string HoldIt = "Good. Now hold her there. With both hands.";
        public const string SeesSword = "He has seen it. Up, boy!";
        public const string LetsGoPast = "He is not stopping! Up, both of you!";

        public const string No = "No.";

        public static Dialogue Demand() => Dialogue.Of(@"Leader: That arrow was meant for your heart.
Leader: They told me a boy ran off with the sword. I did not expect whoever stole it to be so well trained.
Leader: Ten years, I thought, and nobody to teach him... No. You have not spent them sleeping.
Leader: Give me the sword, and everything else you carry, and you will not die. You come with us as a prisoner.
Ren: " + No + @"
Leader: I do not even have to step in. These two under me will deal with you alone.");
    }
}
