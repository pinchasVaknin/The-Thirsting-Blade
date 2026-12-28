using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Every word of the first chapter, as it is written in Docs/Story.md; a test compares the two. A remark is said in passing, a conversation line by line.
    /// Whoever has no conversation in a scene has remarks only.
    /// </summary>
    public static class BlackClothWords
    {
        public const string Opening = "Ten years ago I opened a gate.";
        public const string Dream = "A gate. A boy's hands on the bar. Somebody says: wait here.\nI waited.";
        public const string Title = "THE BLACK CLOTH", TitleBelow = "End of the first chapter";
        public const string Voice = "At last.", AnswerToVoice = "... Who is there?";
        public const string TenYearsLater = "Ten years later";
        /// <summary>The night at the gate, before everything: whose voice it is Ren knows, the player does not yet.</summary>
        public const string OpenTheGate = "Open the gate. Then wait here.", LeaveTheSword = "Leave the sword!", Master = "Master?";
        public const string TheTracks = "Wheel tracks. A heavy cart. And small feet beside it, running.";
        public const string JubeiInsists = "On the grass. Then walk.";

        /// <summary>What Ren says to himself where the path passes something.</summary>
        public static readonly IReadOnlyDictionary<string, string> OnThePath = new Dictionary<string, string>
        {
            ["FirstTorii"] = "They say Raizo's men use this road. One name out of four.",
            ["Bamboo"] = "Four names. And one I never knew.",
            ["EmptyClearing"] = "The grass is flat. Somebody stood here for days, watching the road.",
        };

        /// <summary>Scene 2, as he passes.</summary>
        private static readonly Dictionary<string, string> FirstRemarks = new Dictionary<string, string>
        {
            ["Jinbei"] = "Welcome, traveller! Come closer, looking costs nothing.",
            ["Gohei"] = "Mind the rows. You step on a radish, you step on my supper.",
            ["Oyuki"] = "Oh! A stranger. Welcome.",
            ["Sota"] = "Is that a real sword?",
            ["Ume"] = "Come in, come in. Mind your head.",
            ["Tetsuzo"] = "Mind the sparks.",
        };

        /// <summary>Scene 2.</summary>
        private static readonly Dictionary<string, string> FirstTalks = new Dictionary<string, string>
        {
            ["Jinbei"] = @"Ren: What do you sell?
Jinbei: Radishes, persimmons, tea bowls. If this valley makes it, I sell it.
Ren: Do many people come through here?
Jinbei: Few. I remember every one. It is a gift.
Jinbei: That is a long thing you have there, all wrapped up. A flute?
Ren: No.
Jinbei: No. Well. A man may carry what he likes.
Ren: Who else came this week?
Jinbei: Nobody! Nobody at all. Safe roads to you.",
            ["Gohei"] = @"Ren: Is this all your field?
Gohei: Forty years I have bent over it. Now I stay bent without trying.
Ren: Do Raizo's men come here?
Gohei: At harvest. They take their share. Nobody gets hurt.
Ren: And if you say no?
Gohei: Better ask about the weather, stranger. The weather, I can talk about.
Ren: Do you work alone? No sons?
Gohei: ... It looks like rain.",
            ["Oyuki"] = @"Oyuki: Your hakama has seen some road. Good cloth, though. It falls well.
Ren: You know cloth.
Oyuki: I dye my own thread. The red took me three autumns.
Oyuki: I know that weave of yours. It was made for a school, far from here.
Ren: I bought it from a dead man's family.
Oyuki: ... Then he had good taste.
Ren: Where did you learn all this?
Oyuki: By the sea. A long time ago. I do not miss it.",
            ["Sota"] = @"Ren: It is a piece of wood.
Sota: Nobody wraps up a piece of wood.
Ren: Have you seen many swords?
Sota: One! There was a man at the clearing. He let me look at it. Would you?
Ren: No. What did he want, this man?
Sota: He asked if anybody came by with something long and black.
Ren: What did you tell him?
Sota: That nobody ever comes. But now you did! I have to tell him!
Ren: Sota. Stay in the village.
Sota: Bet you cannot catch me!",
            ["Ume"] = @"Ren: I am looking for a place to sleep. One night.
Ume: The cottage at the east end is empty. The roof is good. The mice are polite.
Ren: What do I owe you?
Ume: An answer. People who say one night are running, or chasing. Which is it?
Ren: I have not decided.
Ume: Hm. Drink your tea.
Ren: Have you always lived here?
Ume: I knew this path when it was only a deer track. People come over it hurt, and stay. It is that kind of valley.
Ume: But if you want to owe me nothing, bring me mugwort. Five plants. My back is older than this house.
Ren: Where does it grow?
Ume: In a glade in the woods. Past the field, then along the path east. Crush a leaf. If it smells bitter, that is it.",
            ["Tetsuzo"] = @"Ren: The grandmother says you could mend a scabbard.
Tetsuzo: Hoes and sickles, mostly. Nobody here needs a sword. I hope it stays that way.
Tetsuzo: Put it down there. No. Leave the cloth on.
Tetsuzo: Whose was it?
Ren: My teacher's.
Tetsuzo: And he gave it to you?
Ren: He was dead. People broke in, at night.
Tetsuzo: ... I am sorry. Truly.
Ren: Have you made swords yourself?
Tetsuzo: A few. When I was young and wanted to be known.
Ren: Why did you stop?
Tetsuzo: Somebody used one. Have you ever drawn this?
Ren: No.
Tetsuzo: Good. That is good. Do not.",
        };

        /// <summary>Scene 2: Ume, when he brings her what she asked for.</summary>
        private const string Mugwort = @"Ren: Five. They smell bitter.
Ume: Good. For tea, and for wounds. Somebody always needs one or the other.
Ume: Was Sota with you? He likes to carry the basket.
Ren: No. I was alone.
Ume: Hm. He will come when the kettle sings.
Ume: See the smith before dark. That scabbard is cracked.";

        public static Dialogue BringsMugwort() => Dialogue.Of(Mugwort);

        /// <summary>Scene 3.</summary>
        private static readonly Dictionary<string, string> TalksWithoutTheBoy = new Dictionary<string, string>
        {
            ["Ume"] = @"Ume: Have you seen Sota? He always comes when the kettle sings.
Ume: He talked of nothing but that man at the clearing.
Ren: Stay here. I will go.",
            ["Jinbei"] = @"Jinbei: The clearing? Nobody told him to go there. Nobody told me the boy would go there.",
            ["Gohei"] = @"Gohei: My knees are no good for running. Please.",
            ["Oyuki"] = @"Oyuki: He was by the gate. Then he was not.",
            ["Tetsuzo"] = @"Tetsuzo: Bring him back. And keep the cloth on it, if you can.",
        };

        /// <summary>Scene 5.</summary>
        private static readonly Dictionary<string, string> RemarksAfter = new Dictionary<string, string>
        {
            ["Jinbei"] = "He is dead? Dead. Well. Well. Persimmon? No. No, of course.",
            ["Gohei"] = "You brought him back. I will not forget it. ... Will others come?",
            ["Oyuki"] = "There is blood on your sleeve. Leave it with me. Cold water, not warm.",
            ["Sota"] = "You said it was wood.",
        };

        /// <summary>Scene 5.</summary>
        private static readonly Dictionary<string, string> TalksAfter = new Dictionary<string, string>
        {
            ["Ume"] = @"Ume: Sit. You do not have to talk.
Ume: Look at me. ... No, it is nothing. The fire is in your eyes, that is all.",
            ["Tetsuzo"] = @"Tetsuzo: So. You drew it.
Ren: He gave me no choice.
Tetsuzo: No. They never do.
Tetsuzo: Did you hear anything? Afterwards?
Ren: ... Nothing.
Tetsuzo: And the blade? Is it whole?
Ren: Why would it not be?
Tetsuzo: Old steel. Show it to me if that changes.
Ren: He carried this.
Tetsuzo: A wheel. That is Raizo's mark. He sits in the old fort, north, where the cedars begin.
Tetsuzo: Go and see him. Talk to him first. Will you promise me that?
Ren: Why do you care what I do to a bandit?
Tetsuzo: I have mended your scabbard. I do not like to see my work wasted.",
        };

        /// <summary>Scene 4: what is said between the two men.</summary>
        public const string JubeiSpeaks = @"Jubei: The boy is not hurt. I do not hurt children.
Jubei: He came to tell me about you. So I knew you would come after him.
Jubei: He stays in there until I have the sword.
Jubei: Black cloth. Long hilt. Eleven days I have watched this road for you.
Jubei: A trader with a lame horse. Nobody asks such a man what he is waiting for.
Jubei: Put it on the grass and walk on. I will say you never came.
Ren: Who pays you?
Jubei: Raizo. He pays well, and he is afraid of it. I never saw him afraid of anything else.
Jubei: I have a bad shoulder and a warm bed waiting. Do not make me do this.";

        /// <summary>Scene 4, when the cage is open.</summary>
        public const string TheCageIsOpen = @"Ren: Sota. Go home.
Sota: But...
Ren: Run. Count to twenty.";

        public static string Remark(Scene scene, string who)
        {
            if (scene == Scene.Morning && who == "Sota") return ""; // he has his stick
            Dictionary<string, string> remarks = scene <= Scene.Village ? FirstRemarks : scene >= Scene.After ? RemarksAfter : null;
            return remarks != null && remarks.TryGetValue(who, out string words) ? words : "";
        }

        /// <summary>A fresh conversation, or null for whoever has nothing more to say in this scene.</summary>
        public static Dialogue Talk(Scene scene, string who)
        {
            Dictionary<string, string> talks = scene <= Scene.Village ? FirstTalks : scene <= Scene.Freeing ? TalksWithoutTheBoy : scene == Scene.After ? TalksAfter : null;
            return talks != null && talks.TryGetValue(who, out string script) ? Dialogue.Of(script) : null;
        }
    }
}
