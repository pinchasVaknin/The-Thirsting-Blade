using System;

namespace Game.Core
{
    /// <summary>How it stands between Ren and the man who mends a sandal beside the road.</summary>
    public enum MenderStage
    {
        /// <summary>He sits on the trunk and works.</summary>
        Mends,
        /// <summary>He has drawn, his hand trembles, and he waits. He never strikes first.</summary>
        Armed,
        /// <summary>He has seen nobody. He stays what he is.</summary>
        Parted,
        Fights,
        /// <summary>Beaten, on his knees.</summary>
        Kneels,
        /// <summary>Spared: he sits by the road and holds the wound.</summary>
        Hurt,
        /// <summary>He has gone home to the Vale.</summary>
        Home,
        Dead
    }

    /// <summary>What Ren has just decided, without a word.</summary>
    public enum MenderCall { None, Sheathed, LeftHim }

    /// <summary>
    /// Daikichi, the father of Sota. What becomes of him is decided by what Ren does with his sword, never by choosing an answer: he puts it away, he strikes, or he walks off.
    /// </summary>
    public sealed class Mender
    {
        /// <summary>So long the sword must be away before it counts, seconds; so far off he has left him, metres.</summary>
        public const float Settles = .35f, Away = 17f;

        private float _away;

        public MenderStage Stage { get; private set; }
        /// <summary>They have spoken before. He does not begin from the beginning.</summary>
        public bool Met { get; private set; }
        public bool SandalTaken { get; private set; }
        /// <summary>Gohei has seen the sandal.</summary>
        public bool Told { get; private set; }

        /// <summary>E opens the talk that may send him home.</summary>
        public bool MayBeSentHome => Stage == MenderStage.Parted || Stage == MenderStage.Hurt;
        /// <summary>A blow at him begins the fight; before the talk is over no sword is drawn here.</summary>
        public bool MayBeAttacked => Stage == MenderStage.Armed || Stage == MenderStage.Parted;
        /// <summary>He is beaten and still lives: he can be killed, but only when it is meant.</summary>
        public bool MayBeKilled => Stage == MenderStage.Kneels || Stage == MenderStage.Hurt;

        /// <summary>He has seen the sword without its cloth.</summary>
        public void Draws()
        {
            if (Stage != MenderStage.Mends) return;
            (Stage, Met, _away) = (MenderStage.Armed, true, 0f);
        }

        /// <param name="drawn">Ren holds the sword in his hand.</param>
        /// <param name="distance">Metres between the two.</param>
        public MenderCall Tick(float dt, bool drawn, float distance)
        {
            if (Stage != MenderStage.Armed && Stage != MenderStage.Kneels) return MenderCall.None;
            bool far = distance > Away;
            _away = drawn ? 0f : _away + dt;
            if (!far && _away < Settles) return MenderCall.None;
            Stage = Stage == MenderStage.Armed ? MenderStage.Parted : MenderStage.Hurt;
            return far ? MenderCall.LeftHim : MenderCall.Sheathed;
        }

        /// <returns>True when that began the fight.</returns>
        public bool Strikes()
        {
            if (!MayBeAttacked) return false;
            Stage = MenderStage.Fights;
            return true;
        }

        public void IsBeaten()
        {
            if (Stage == MenderStage.Fights || MayBeAttacked) (Stage, _away) = (MenderStage.Kneels, 0f);
        }

        /// <summary>Ren ran from the fight.</summary>
        public void Flees() { if (Stage == MenderStage.Fights) Stage = MenderStage.Parted; }

        public void Dies() { if (Stage != MenderStage.Home) Stage = MenderStage.Dead; }

        public void GoesHome() { if (MayBeSentHome) Stage = MenderStage.Home; }

        /// <summary>Ren lost and wakes up on the road: he sits there again, but they know each other.</summary>
        public void BrokenOff() { if (Stage == MenderStage.Fights || Stage == MenderStage.Armed) Stage = MenderStage.Mends; }

        public void TakesSandal() => SandalTaken |= Stage == MenderStage.Dead;
        public void Tells() => Told |= SandalTaken;

        // In the order of the stages; what is not finished is not kept.
        private const string Letters = "m-p--uhd";

        /// <summary>All of it in one word, without a comma; empty before they have met.</summary>
        public string Kept
        {
            get
            {
                char stage = Letters[(int)Stage];
                if (stage == '-') stage = Stage == MenderStage.Kneels ? 'u' : 'm';
                return stage == 'm' && !Met ? "" : $"{stage}{(SandalTaken ? 1 : 0)}{(Told ? 1 : 0)}";
            }
        }

        public static Mender From(string kept)
        {
            var one = new Mender();
            if (string.IsNullOrEmpty(kept) || kept.Length != 3 || kept[0] == '-' || Letters.IndexOf(kept[0]) < 0) return one;
            (one.Stage, one.Met) = ((MenderStage)Letters.IndexOf(kept[0]), true);
            if (kept[1] == '1') one.TakesSandal();
            if (kept[2] == '1') one.Tells();
            return one;
        }
    }

    /// <summary>Ren gives a man on his knees his hand and pulls him up.</summary>
    public sealed class Lending : Handwork
    {
        public const float Length = 3.4f;
        /// <summary>Parts of the whole: the hands have found each other, he stands, they let go.</summary>
        public const float Holds = .30f, Stands = .74f, LetsGo = .84f;

        public Lending() : base(Length, Holds, LetsGo) { }

        public event Action Held, Released;

        protected override void Comes(int moment) => (moment == 0 ? Held : Released)?.Invoke();

        /// <summary>How far the hands are out to each other.</summary>
        public static float Reaches(float progress) => Smooth(.04f, Holds, progress) * (1f - Smooth(LetsGo, 1f, progress));
        /// <summary>How far he has come up from his knees.</summary>
        public static float Raised(float progress) => Smooth(Holds + .04f, Stands, progress);
    }

    /// <summary>What Daikichi and Ren say to each other, and what is said in the Vale afterwards. A proposal of ours that the user has approved: Docs/Daikichi.md.</summary>
    public static class MenderWords
    {
        public const string Daikichi = "Daikichi", Gohei = "Gohei", Sota = "Sota";

        /// <summary>From this line on he looks at Ren.</summary>
        public const string SeesTheSword = "That sword. Raizo has every man on this road looking for it.";
        public const string LastWords = "The sandal ... it was his.";
        public const string Beaten = "... Do it. There is nobody to tell.";

        public static Dialogue Meets() => Dialogue.Of(@"Daikichi: Straw. It never holds. You would think I had learned by now.
Daikichi: You come up from the south. Through the Vale?
Ren: Through the Vale.
Daikichi: Is there a boy there? About eight. Runs everywhere. Never looks where he is going.
Ren: Who asks?
Daikichi: Nobody. A man who mends sandals.
Ren: ... Sota.
Daikichi: You know his name.
Ren: I have met him. He is alive. He asks too many questions.
Daikichi: He always did. He asked me where the river sleeps.
Ren: That sandal is too small for him.
Daikichi: ... Is it?
Daikichi: " + SeesTheSword + @"
Ren: Then you have found it.
Daikichi: I eat his rice. I wish you had taken another road.");

        public static Dialogue Sheathes() => Dialogue.Of(@"Daikichi: What are you doing?
Ren: I did not come for you.
Daikichi: ... I was mending a sandal. I saw nobody. Go.");

        public static Dialogue Spares() => Dialogue.Of(@"Ren: There is a boy to tell.
Daikichi: ... Give me your arm.");

        public static Dialogue SendsHome() => Dialogue.Of(@"Ren: The Vale is at the end of this road.
Daikichi: You think I do not know how far it is? I have walked to the last trees. I have stood there.
Ren: And?
Daikichi: And I came back. What do I say to him? That the men who take his rice are my friends?
Ren: Your father has bent over that field for forty years.
Daikichi: He told the boy I am dead. He was right to.
Ren: Then go and make him wrong.");

        public static Dialogue Leaves() => Dialogue.Of(@"Daikichi: If he shuts the door?
Ren: Then you knock.");

        /// <summary>Gohei, once his son is back.</summary>
        public static Dialogue CameBack() => Dialogue.Of(@"Gohei: He came in at the back door. As if he had been out for firewood.
Ren: What did you say to him?
Gohei: That the soup was getting cold.");

        /// <summary>What is said in passing once he is back; empty for everybody else.</summary>
        public static string AtHome(string who) =>
            who == Sota ? "Grandfather said he was dead. I knew he was not. I saw him once, between the trees."
            : who == Daikichi ? "He runs faster than I do now. ... The door was not shut." : "";

        /// <summary>Gohei sees the sandal.</summary>
        public static Dialogue GoheiHears() => Dialogue.Of(@"Gohei: I made that one. The left one was always too loose.
Gohei: Did he say anything?
Ren: He asked about the boy.
Gohei: ... I told Sota his father was dead. All these years I told him.
Gohei: Now I do not have to lie any more.");
    }
}
