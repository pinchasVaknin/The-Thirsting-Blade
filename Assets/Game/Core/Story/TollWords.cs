namespace Game.Core
{
    /// <summary>What is said at the toll gate. The course is the user's; the words are a proposal of ours, not from Docs/Story.md.</summary>
    public static class TollWords
    {
        public const string Old = "Old guard", Young = "Young guard";

        public static Dialogue Asks() => Dialogue.Of(@"Old guard: Stop there. This road has an owner.
Ren: It is the high road. It belongs to nobody.
Old guard: It did. Now it has a gate on it, and the gate has a wheel on it. Raizo's wheel.
Old guard: Sixty mon. You lay them on the table, I lift the bar, and nobody has to get up in a hurry.
Young guard: Or you do not pay. I would like that better.
Old guard: He is young. Sixty mon, or you turn round. It is all the same to me.");

        /// <summary>Counted from 0: this line of it is the younger one's.</summary>
        public const int YoungSpeaks = 4;

        public const string OffTheHorse = "Down from the horse! Nobody rides through here.";
        public const string Slowly = "Think it over. The table does not run away.";
        public const string PutItAway = "Leave that in its scabbard. I am too old for it, and he is not.";
        public const string Nothing = "An empty sleeve is no toll.";
        public const string Enough = "Sixty. It is all there. Wait, I lift the bar.";
        public const string GoOn = "Go on, then. The road is yours.";
        public static string Short(int missing) => $"That is not enough. You are {missing} mon short. Take it back.";
        public const string Pray = "There is a little shrine down the road, on the right. Go and pray. Maybe somebody pays for you!";

        public const string AwayFromWall = "Hey! Away from the wall! The gate is over here!";
        public const string Stop = "Stop! Somebody is over the wall!";
        public const string GoBack = "Good. And stay where I can see you.";
        /// <summary>To whoever was seen on the other side.</summary>
        public const string BackWithYou = "Back through the gate, and sixty mon on the table. One step further, and I come and fetch you.";
        public const string AsYouLike = "I was hoping you would do that.";
        public const string AfterBlow = "He has drawn on us! Get up, old man!";

        /// <summary>Of the leader at the cart, further up the road, to whoever passed in this way; null when he does not know.</summary>
        public static string AtTheCart(Passage passed) => passed switch
        {
            Passage.Paid => "Sixty mon at the gate, and you paid them like an honest man. Whoever pays at the gate has more.",
            Passage.Sneaked => "And nobody has paid at the gate today. So you came over the wall, like a thief.",
            Passage.Fought => "And the two at the gate do not answer any more. I can guess why.",
            _ => null
        };
    }
}
