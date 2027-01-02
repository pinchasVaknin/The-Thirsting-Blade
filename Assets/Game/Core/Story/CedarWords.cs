namespace Game.Core
{
    /// <summary>What the people say who live alone in the cedar forest. They know nothing of what happened in the Vale, so it is the same in every scene. A proposal: Docs/Story.md does not name them. The village there has its own: <see cref="ForestWords"/>.</summary>
    public static class CedarWords
    {
        public const string Burner = "Mosuke";

        public static bool Knows(string who) => who == Burner || who == HuntWords.Hunter || ForestWords.Knows(who) || FortWords.Knows(who);

        public static string Remark(string who) => who == Burner ? "Sit, if you like. The fire does not ask for names." : who == HuntWords.Hunter ? HuntWords.Remark : FortWords.Knows(who) ? FortWords.Remark(who) : ForestWords.Remark(who);

        /// <summary>A fresh conversation, or null.</summary>
        public static Dialogue Talk(string who) => FortWords.Knows(who) ? FortWords.Talk(who) : who != Burner ? ForestWords.Talk(who) : Dialogue.Of(@"Ren: You live out here alone?
Mosuke: With the kiln. She must not burn too fast, so I sit with her. Nine days, nine nights.
Ren: Where does this road go?
Mosuke: To the toll gate first. Raizo's men sit there and hold out a hand.
Ren: And whoever cannot pay?
Mosuke: Turns round. Or turns off among the trees, if he can walk quietly.
Ren: And you? Do you pay?
Mosuke: In charcoal. They get cold like everybody else.
Mosuke: ... That sword of yours. Would you sit a little further from the fire with it?
Ren: Why?
Mosuke: I could not say. The flames lean away from it.
Mosuke: If you mean to go on up there, a map lies in my house, on the boards by the bed. I know the road by heart. Take it.");
    }
}
