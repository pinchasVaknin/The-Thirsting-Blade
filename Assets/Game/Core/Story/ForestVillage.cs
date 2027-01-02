namespace Game.Core
{
    /// <summary>How the village in the cedars takes it that Ren is there.</summary>
    public enum VillageMood { AtWork, Wary, Hides }

    /// <summary>What changes in it just now.</summary>
    public enum VillageCall { None, Comes, Hides, ComesOut, Breathes }

    /// <summary>What they have heard of the camp of the bandits further down the road.</summary>
    public enum CampNews { Stands, Bound, Killed }

    /// <summary>
    /// The village in the forest lives under Raizo's protection and is not afraid of him; it is afraid of Ren's sword. When he comes the child is called in and the headman steps into his way.
    /// With the sword drawn nobody is to be seen but those who cannot run; put away for a while, they come out again.
    /// </summary>
    public sealed class ForestVillage
    {
        /// <summary>Metres from its middle: nearer than this he is there, further away than that he is gone.</summary>
        public const float Enters = 44f, Leaves = 62f;
        /// <summary>Seconds the sword must be away before anybody comes out.</summary>
        public const float Calms = 14f;

        private float _calm;

        public VillageMood Mood { get; private set; }

        /// <param name="distance">Metres between Ren and the middle of the village.</param>
        /// <param name="drawn">His sword is out of the scabbard.</param>
        public VillageCall Tick(float dt, float distance, bool drawn)
        {
            if (Mood == VillageMood.AtWork)
            {
                if (distance >= Enters) return VillageCall.None;
                Mood = VillageMood.Wary;
                return VillageCall.Comes;
            }
            if (distance > Leaves) { Mood = VillageMood.AtWork; return VillageCall.Breathes; }
            if (drawn)
            {
                _calm = 0f;
                if (Mood == VillageMood.Hides || distance >= Enters) return VillageCall.None;
                Mood = VillageMood.Hides;
                return VillageCall.Hides;
            }
            if (Mood != VillageMood.Hides || (_calm += dt) < Calms) return VillageCall.None;
            Mood = VillageMood.Wary;
            return VillageCall.ComesOut;
        }

        /// <summary>What has gone round about the camp.</summary>
        public static CampNews NewsOf(string camp)
        {
            Encampment told = Encampment.From(camp);
            if (!told.IsOver) return CampNews.Stands;
            for (int i = 0; i < Encampment.Men; i++) if (told.FateOf(i) == Fate.Dead) return CampNews.Killed;
            return CampNews.Bound;
        }
    }

    public enum GateCall { None, Shuts, Opens }

    /// <summary>
    /// The two gates of the village. By day they stand open. They are shut before a drawn sword, until it has been away for a while, and before somebody who has killed in the camp: he goes round, outside the fence.
    /// Never on somebody who stands in them, and never with him inside.
    /// </summary>
    public sealed class VillageGate
    {
        /// <summary>Metres from the middle of the village: so near they see what he has in his hand; so far away he is forgotten. And so far from a gate he must be.</summary>
        public const float Sees = 66f, Forgets = 84f, Clear = 6f;
        private float _calm;

        public bool IsShut { get; private set; }

        /// <param name="toMiddle">Metres to the middle of the village.</param>
        /// <param name="toGate">Metres to the nearer gate.</param>
        /// <param name="feared">They have heard whom he has killed.</param>
        public GateCall Tick(float dt, float toMiddle, float toGate, bool inside, bool drawn, bool feared)
        {
            bool shuts = !inside && (feared || drawn && toMiddle < Sees);
            if (!IsShut)
            {
                if (!shuts || toGate < Clear) return GateCall.None;
                (IsShut, _calm) = (true, 0f);
                return GateCall.Shuts;
            }
            _calm = shuts ? 0f : _calm + dt;
            if (shuts || !inside && toMiddle < Forgets && _calm < ForestVillage.Calms) return GateCall.None;
            IsShut = false;
            return GateCall.Opens;
        }

        /// <summary>Who has killed down there does not come in.</summary>
        public static bool Fears(CampNews news) => news == CampNews.Killed;
    }

    /// <summary>
    /// What is said in the village in the forest. A proposal of ours: Docs/Story.md only says that these people are not afraid of Raizo but of Ren's sword.
    /// Nobody here knows what the five students know; what they say about Raizo and the sword is only what they have seen and heard.
    /// </summary>
    public static class ForestWords
    {
        public const string Headman = "Tokubei", WellWoman = "Okiku", Girl = "Nao", Sawyer = "Yasuke", Blind = "Kiyo", Rider = "Shinpachi";
        public static readonly string[] Everybody = { Headman, WellWoman, Girl, Sawyer, Blind, Rider };

        public const string CallsHerIn = "Nao! Inside. Now.";
        public const string PutItAway = "Not here! Put it away, I beg you!";
        public const string ShutIt = "The gate! Shut the gate!";
        public const string GoRound = "Along the fence, on the right. Not through here.";
        public const string Thanks = "... Thank you.";

        public static bool Knows(string who) => System.Array.IndexOf(Everybody, who) >= 0;

        /// <summary>In passing, once everything has been said.</summary>
        public static string Remark(string who) => who switch
        {
            Headman => "The road goes on north. Please.",
            WellWoman => "The water is yours. Take it and go.",
            Girl => "Mother says I must not.",
            Sawyer => "Mind the splinters.",
            Blind => "There you both are again.",
            Rider => "Sit, if you want. The bench holds two.",
            _ => ""
        };

        /// <summary>A fresh conversation, or null.</summary>
        public static Dialogue Talk(string who, CampNews camp = CampNews.Stands, MenderStage daikichi = MenderStage.Mends)
        {
            string words = who switch { Headman => Tokubei(camp), WellWoman => Okiku, Girl => Nao, Sawyer => Yasuke, Blind => Kiyo, Rider => Shinpachi + OfDaikichi(daikichi), _ => null };
            return words == null ? null : Dialogue.Of(words);
        }

        private static string Tokubei(CampNews camp) => @"Tokubei: That is near enough. Please.
Ren: I only want to pass.
Tokubei: Then we want the same thing.
Tokubei: " + (camp == CampNews.Killed ? "We have heard about the camp. The one with the bow mended my roof in spring. Two of us have gone down to dig."
                : camp == CampNews.Bound ? "We have heard about the camp. They are tied up, and they are alive. That is the only reason I am standing here."
                : "Nobody has come running from the camp. So I take it nobody is dead.") + @"
Ren: This is Raizo's road. Are you not afraid of him?
Tokubei: Lord Kuga's men came for our rice four years in a row. The fifth year there was none, so they took the doors.
Tokubei: After that nobody came at all. That was worse. We buried eleven that winter.
Tokubei: Then Raizo came, with carts. Full ones. He put them down where you stand and asked for nothing until harvest.
Ren: Where did he get the rice?
Tokubei: ... I had eleven graves. I did not ask.
Ren: I came through the Vale. He takes it from people like you.
Tokubei: I know. I eat it all the same.
Ren: And yet it is me you stop on the road.
Tokubei: The birds went quiet before you came round the bend. They never did that for him.
Tokubei: The old fort is up ahead. He sent word: let him through, and do not touch what he carries.
Ren: He knows that I am coming.
Tokubei: They say he has set out a cup for you. I would not know what to do with that, in your place." + (VillageGate.Fears(camp) ? @"
Ren: Then open the gate.
Tokubei: No. He said to let you through. He did not say through what.
Tokubei: There is a way along the fence, on your right. It comes back to the road behind us." : "");

        private const string Okiku = @"Okiku: Stay on that side of the well.
Ren: I only want water.
Okiku: Then drink, and put the bucket down. I will scrub it afterwards.
Ren: What do you think I am?
Okiku: I do not think about you. I think about that thing on your hip.
Okiku: My daughter is nine. Yesterday she stopped in the middle of a game, and turned round to the south, and said: it is thirsty.
Ren: What is?
Okiku: She could not tell me. I was hoping you would not know either.";

        private const string Nao = @"Nao: Does it hurt?
Ren: Does what hurt?
Nao: When it drinks.
Ren: ... It does not drink from me.
Nao: Oh.
Nao: It says it does.";

        private const string Yasuke = @"Ren: You are the only one who has not stopped working.
Yasuke: I have missed the wedge three times since you came round the bend. I am only pretending.
Ren: Who are the shingles for?
Yasuke: Matahei, the hunter. A bear went over his roof. So he went after the bear.
Yasuke: He said he would be back before dark. That was yesterday.
Ren: Has nobody looked for him?
Yasuke: I went as far as his hut, east of the road, further up. The coals were still warm. He never leaves them alone that long.
Yasuke: Beyond the hut I turned round. I am good with wood. Bears are not wood.";

        private const string Kiyo = @"Kiyo: You walk like two people.
Ren: I am alone, grandmother.
Kiyo: I am blind, boy, not deaf. One of you breathes in when the other breathes out.
Ren: The others step back from me. You do not.
Kiyo: Where to? I am eighty-one. This is my bench.
Ren: What does it sound like?
Kiyo: Like a well with somebody in it.
Kiyo: Who carried it before you?
Ren: My teacher.
Kiyo: And at the end, did he breathe like that too?
Ren: ... I do not remember.
Kiyo: Yes, you do.";

        private const string Shinpachi = @"Shinpachi: Sit, if you want. I would run away like the rest, but look at the leg.
Ren: What happened to it?
Shinpachi: Seven years I rode with Raizo. Then a horse lay down on me. He gave me the horse. He said it owed me something.
Ren: What sort of man is he?
Shinpachi: Loud. He laughs before the joke is over. He eats last, when everybody has had some.
Ren: And with a sword?
Shinpachi: Heavy. He does not wait, and he hardly guards. Stand where he wants you, and there are two of you.
Ren: Does he ever speak of a school?
Shinpachi: Never. But on the first night of snow he drinks alone. He sets out seven cups, and fills the smallest one first.
Ren: Who are they for?
Shinpachi: I asked him once. He went out to see to the horses.";

        private static string OfDaikichi(MenderStage stage) => stage == MenderStage.Home ? @"
Shinpachi: And Daikichi went by this morning to say goodbye. South, with empty hands, grinning like a fool. Would you know about that?
Ren: He had somewhere to be."
            : stage == MenderStage.Dead ? @"
Shinpachi: There is a man called Daikichi who sits here of an evening. He has not come.
Ren: ... No."
            : "";
    }
}
