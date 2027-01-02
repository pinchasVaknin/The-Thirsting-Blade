using System;

namespace Game.Core
{
    /// <summary>What the men of the fort do about Ren.</summary>
    public enum FortCall { None, LetsHimIn, PutItAway, Good, Attacks }

    /// <summary>
    /// The guards of Raizo's fort. He has told them: let him through, and do not touch what he carries. So whoever comes with the sword in its scabbard goes in as he likes, and is greeted once at the gate.
    /// A drawn sword that is seen is spoken of once; who keeps it in his hand, or strikes, has broken the word, and everybody who knows of it comes at him. He who was fled from or beaten wakes up and may come again in peace,
    /// as long as no post has fallen to him in an open fight. Who falls without knowing what it was tells nobody. It is remembered what became of every post.
    /// </summary>
    public sealed class Garrison
    {
        /// <summary>Two at the great gate, two and an archer before the first ramp, one who goes round outside the walls.</summary>
        public const int Gate = 0, Yard = 1, Round = 2, Posts = 3;
        private static readonly int[] Many = { 2, 3, 1 };
        /// <summary>Seconds he has to put the sword away.</summary>
        public const float Patience = 4f;
        /// <summary>Metres: so near to the gate he is greeted; so far a fight is heard, and who hears it comes.</summary>
        public const float Greets = 15f, Heard = 34f;

        private readonly Fates[] _fallen = new Fates[Posts];
        private float _patience;
        private bool _blood;

        public static int Men(int post) => Many[post];

        /// <summary>He has been greeted at the gate.</summary>
        public bool HasBeenLetIn { get; private set; }
        /// <summary>The word of Raizo does not hold any more.</summary>
        public bool Hostile { get; private set; }
        /// <summary>He has been told to put it away, and may still do it.</summary>
        public bool Warned { get; private set; }
        public bool BowTaken { get; private set; }

        public bool IsOver(int post) => _fallen[post] != null;
        /// <summary>Null as long as they stand.</summary>
        public Fates Of(int post) => _fallen[post];

        /// <param name="noticed">Somebody who still stands knows that he is there.</param>
        /// <param name="armed">His sword is drawn.</param>
        /// <param name="atGate">He stands before the gate, and somebody is there to greet him.</param>
        public FortCall Tick(float dt, bool noticed, bool armed, bool atGate)
        {
            if (Hostile) return noticed ? FortCall.Attacks : FortCall.None;
            if (Warned)
            {
                if (!armed) { Warned = false; return FortCall.Good; }
                if ((_patience -= dt) > 0f) return FortCall.None;
                return Broken();
            }
            if (!noticed) return FortCall.None;
            if (armed) { (Warned, _patience) = (true, Patience); return FortCall.PutItAway; }
            if (!atGate || HasBeenLetIn) return FortCall.None;
            HasBeenLetIn = true;
            return FortCall.LetsHimIn;
        }

        /// <summary>He has struck somebody who saw it, or somebody heard how a man fell.</summary>
        public FortCall Broken()
        {
            (Hostile, Warned) = (true, false);
            return FortCall.Attacks;
        }

        /// <summary>Everybody of a post is out.</summary>
        /// <param name="fought">They had seen who it was.</param>
        public void Falls(int post, bool fought)
        {
            _fallen[post] ??= new Fates(Many[post]);
            if (fought) _blood = Hostile = true;
        }

        /// <summary>He is gone, or was beaten and woke up on the road.</summary>
        public void Calms() => (Hostile, Warned) = (_blood, false);

        public bool Knows(int post, int man, Fate fate, bool searched) => _fallen[post].Knows(man, fate, searched);

        public bool Knows(bool bowTaken)
        {
            if (BowTaken == bowTaken) return false;
            BowTaken = bowTaken;
            return true;
        }

        /// <summary>All of it in one word, without a comma; empty before he has been there.</summary>
        public string Kept
        {
            get
            {
                string all = $"{(HasBeenLetIn ? 1 : 0)}{(_blood ? 1 : 0)}{(BowTaken ? 1 : 0)}";
                for (int i = 0; i < Posts; i++) all += ":" + _fallen[i]?.Kept;
                return all == "000:::" ? "" : all;
            }
        }

        public static Garrison From(string kept)
        {
            var fort = new Garrison();
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != Posts + 1 || parts[0].Length != 3) return fort;
            (fort.HasBeenLetIn, fort._blood, fort.BowTaken) = (parts[0][0] == '1', parts[0][1] == '1', parts[0][2] == '1');
            fort.Hostile = fort._blood;
            for (int i = 0; i < Posts; i++) fort._fallen[i] = Fates.From(parts[i + 1], Many[i]);
            return fort;
        }
    }

    /// <summary>What is said in the fort. A proposal of ours, not from Docs/Story.md: nobody here knows what the five know.</summary>
    public static class FortWords
    {
        public const string Sergeant = "Guard of the gate", Guard = "Guard", Keeper = "Otsuru", Groom = "Kyuzo", Player = "Senta", Winner = "Bunji", Drinker = "Gonta";
        public static readonly string[] Everybody = { Keeper, Groom, Player, Winner, Drinker };
        public static bool Knows(string who) => Array.IndexOf(Everybody, who) >= 0;

        /// <summary>One after the other, while he comes to the gate.</summary>
        public static readonly string[] LetHimIn =
        {
            "That is him. Lower it.",
            "He told us: let him through, and do not touch what he carries.",
            "So go through. He is right at the top. He always is."
        };
        public const string PutItAway = "Put that away. Here it stays in its scabbard.";
        public const string Good = "Better.";
        public const string Attacks = "He has drawn! Take him!";
        public const string HeIsDown = "Man down! In the yard, all of you!";
        public const string ThereHeIs = "There he is!";

        public static string Remark(string who) => who switch
        {
            Keeper => "Sit, or stand out of the light.",
            Groom => "Never from behind. They kick first and look later.",
            Player => "One more throw. My luck is turning.",
            Winner => "His luck is not turning.",
            Drinker => "To the twenty years. May they be over.",
            _ => ""
        };

        /// <summary>A fresh conversation, or null.</summary>
        public static Dialogue Talk(string who)
        {
            string words = who switch
            {
                Keeper => @"Otsuru: You are not one of ours. You look at the door when somebody laughs.
Ren: I am here to see Raizo.
Otsuru: Everybody is here to see Raizo. Then they stay for the rice.
Ren: And you?
Otsuru: I had an inn on this road. Soldiers drank it empty and lit a fire in it. He came by the day after and asked what I needed. Nobody had ever asked me that.
Otsuru: He takes from people who never did him any harm, and he feeds people who never did him any good. Make of that what you like.
Ren: Does he come down here?
Otsuru: Not any more. Since the autumn he sits up there and has two cups brought. Two. He drinks from one.",
                Groom => @"Kyuzo: Slowly. They do not know you, and that thing on your hip they do not like at all.
Ren: They are well kept.
Kyuzo: Better than the men. A man can say where it hurts.
Ren: Whose are they?
Kyuzo: This one pulled a magistrate. That one a plough. Here they all eat the same.
Kyuzo: There was a fifth. Shinpachi was on her when she fell. He still asks after her. I tell him she is well.",
                Player => @"Senta: Do not stand behind me. Nobody who stands behind me brings luck.
Ren: What do you play for?
Senta: Tonight's watch. I have stood every night since the new moon.
Senta: If you are going up there: he is in a good mood. Be careful. I like him better when he shouts.",
                Winner => @"Bunji: You want to play? No. You are one of those who count.
Ren: How many of you are there?
Bunji: See? Counting.
Bunji: It was sixty. Then the winter, then the others who went home. He let every one of them go and gave him rice for the way. Who is still here has no other way.",
                Drinker => @"Gonta: Drink with me. No? Then I drink with your sword. It looks thirsty.
Ren: What did you say?
Gonta: Nothing. I say that to everybody's sword. Yours is the first that ... never mind.
Gonta: I burnt this place, you know. Twenty years ago, from the outside. Now I sleep in it. In a tent! Under a roof I hear it crackle.",
                _ => null
            };
            return words == null ? null : Dialogue.Of(words);
        }
    }
}
