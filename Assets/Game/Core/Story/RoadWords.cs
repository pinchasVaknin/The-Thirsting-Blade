namespace Game.Core
{
    /// <summary>What is said at the overturned cart on the high road. The course is the user's; the words are a proposal of ours, not from Docs/Story.md.</summary>
    public static class RoadWords
    {
        public const string Old = "Man under the cart", Leader = "Leader";

        public static readonly string[] Shouts = { "Help! Here, under the cart! I can pay!", "I have a purse on me, all of it is yours! Only lift her!", "Do not go past, I beg you! Name your price!" };
        public const string Explains = "The wheel came off and she went over on me. Lift her a hand's breadth, and my purse is yours!";
        public const string Higher = "Yes... yes, she moves! A little higher!";
        public const string HoldIt = "Good. Now hold her there. With both hands.";
        public const string CallsAfter = "Wait! Where are you going? I said I can pay!";

        /// <summary>To whoever goes past: the leader steps into his way.</summary>
        public const string FarEnough = "That is far enough.";

        public const string No = "No.";

        /// <summary>He has heard how Ren got past the toll gate, and says so before he makes his demand.</summary>
        private static Dialogue Knowing(Passage passed, string words)
        {
            const string demand = Leader + ": Give me the sword";
            string knows = TollWords.AtTheCart(passed);
            return Dialogue.Of(knows == null ? words : words.Replace(demand, Leader + ": " + knows + "\n" + demand));
        }

        /// <summary>After the arrow.</summary>
        public static Dialogue Demand(Passage passed = Passage.None) => Knowing(passed, @"Leader: I aimed that arrow at your head, and you split it in the air. Nicely done.
Leader: They told me a boy ran off with the sword. I did not expect whoever stole it to be so well trained.
Leader: Ten years, I thought, and nobody to teach him... No. You have not spent them sleeping.
Leader: Give me the sword, and everything else you carry, and you will not die. You come with us as a prisoner.
Ren: " + No + @"
Leader: I do not even have to step in. These two under me will deal with you alone.");

        /// <summary>On the road, to whoever did not help.</summary>
        public static Dialogue Stopped(Passage passed = Passage.None) => Knowing(passed, @"Leader: A man lies under a cart and begs, and you go past him. A hard heart. Or sharp eyes.
Leader: They told me a boy ran off with a sword. A boy would have stopped to help.
Leader: Give me the sword, and everything else you carry, and you will not die. You come with us as a prisoner.
Ren: " + No + @"
Leader: I do not even have to step in. These two under me will deal with you alone.");
    }
}
