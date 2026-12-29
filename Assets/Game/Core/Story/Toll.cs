using System;

namespace Game.Core
{
    /// <summary>How Ren got past the toll gate.</summary>
    public enum Passage { None, Paid, Sneaked, Fought }

    /// <summary>Somebody of whom it is remembered what became of him.</summary>
    public interface IFates
    {
        Fate FateOf(int man);
        bool IsSearched(int man);
    }

    /// <summary>
    /// The toll gate on the high road: what it costs, whether he has been told, how he got past, whether it stands open, and what became of the two guards. It is remembered when the game is closed.
    /// </summary>
    public sealed class Toll : IFates
    {
        /// <summary>Mon. As much as lies in the camp of Jubei and at the little shrine together.</summary>
        public const int Price = InCamp + AtShrine, InCamp = 40, AtShrine = 20;
        public const int Men = 2;

        private readonly Fate[] _fates = new Fate[Men];
        private readonly bool[] _searched = new bool[Men];

        /// <summary>He has heard what it costs.</summary>
        public bool Told { get; private set; }
        public Passage Passed { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>The guards were beaten.</summary>
        public bool IsOver { get; private set; }
        public Fate FateOf(int man) => _fates[man];
        public bool IsSearched(int man) => _searched[man];

        public void Tells() => Told = true;

        /// <summary>He lays down what he has.</summary>
        /// <returns>So much is missing. At 0 it is paid; otherwise he keeps all of it.</returns>
        public int Pays(Pack pack)
        {
            int missing = Math.Max(0, Price - pack.Coins);
            if (missing > 0 || Passed == Passage.Paid) return missing;
            pack.Pays(Price);
            Passed = Passage.Paid;
            return 0;
        }

        /// <summary>He is on the other side, and nobody has seen it.</summary>
        /// <returns>True when that is new.</returns>
        public bool SneaksPast()
        {
            if (Passed != Passage.None || IsOver) return false;
            Passed = Passage.Sneaked;
            return true;
        }

        public void Opens() => IsOpen = true;
        /// <summary>The bar lies in its hooks again: only as long as nothing has been decided.</summary>
        public void Shuts() { if (Passed != Passage.Paid && !IsOver) IsOpen = false; }

        /// <summary>He has drawn on them.</summary>
        public void ForcesHisWay() { if (Passed == Passage.None) Passed = Passage.Fought; }

        /// <summary>He was beaten, and stands before it again.</summary>
        public void BrokenOff() { if (Passed == Passage.Fought && !IsOver) Passed = Passage.None; Shuts(); }

        /// <summary>None of them can fight any more.</summary>
        public void Falls() { IsOver = true; if (Passed != Passage.Paid) Passed = Passage.Fought; }

        /// <returns>True when that is new.</returns>
        public bool Knows(int man, Fate fate, bool searched)
        {
            if (_fates[man] == fate && _searched[man] == searched) return false;
            (_fates[man], _searched[man]) = (fate, searched);
            return true;
        }

        private const string Ways = "npsf", Letters = "sltd";

        /// <summary>All of it in one word, without a comma.</summary>
        public string Kept
        {
            get
            {
                if (!Told && Passed == Passage.None && !IsOver && !IsOpen) return "";
                string men = "";
                for (int i = 0; IsOver && i < Men; i++) men += _searched[i] ? char.ToUpperInvariant(Letters[(int)_fates[i]]) : Letters[(int)_fates[i]];
                return $"{Ways[(int)Passed]}{(Told ? 1 : 0)}{(IsOpen ? 1 : 0)}:{men}";
            }
        }

        /// <summary>How he got past, from what was kept.</summary>
        public static Passage PassedIn(string kept) => string.IsNullOrEmpty(kept) ? Passage.None : (Passage)Math.Max(0, Ways.IndexOf(kept[0]));

        public static Toll From(string kept)
        {
            var toll = new Toll();
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != 2 || parts[0].Length != 3 || Ways.IndexOf(parts[0][0]) < 0 || parts[1].Length != 0 && parts[1].Length != Men) return toll;
            for (int i = 0; i < parts[1].Length; i++)
            {
                int fate = Letters.IndexOf(char.ToLowerInvariant(parts[1][i]));
                if (fate < 1) return new Toll();
                toll.Knows(i, (Fate)fate, char.IsUpper(parts[1][i]));
            }
            (toll.Passed, toll.Told, toll.IsOpen, toll.IsOver) = (PassedIn(kept), parts[0][1] == '1', parts[0][2] == '1', parts[1].Length > 0);
            return toll;
        }
    }

    /// <summary>
    /// Whether somebody who keeps watch becomes aware of Ren: by what he sees before him and what he hears all round. It takes a moment, a shorter one from near.
    /// </summary>
    public sealed class Watchfulness
    {
        /// <summary>Metres: so far he sees a man who walks upright, and one who goes stooped.</summary>
        public const float Sees = 18f, SeesStooped = 11f;
        /// <summary>So much further sees who stands up on something.</summary>
        public const float FromAbove = 1.35f;
        /// <summary>Degrees to either side.</summary>
        public const float Wide = 58f;
        /// <summary>Metres: so far he hears one who runs, walks, or gets over a wall. Who goes stooped is heard only by whom he could touch.</summary>
        public const float HearsRunning = 13f, HearsWalking = 5f, HearsStooped = 1.3f;

        /// <summary>0 he has noticed nothing, 1 he knows.</summary>
        public float Aware { get; private set; }

        public static bool MaySee(float distance, float angle, bool stooped, bool above = false) => angle < Wide && distance < (stooped ? SeesStooped : Sees) * (above ? FromAbove : 1f);
        public static bool Hears(float distance, float speed, bool stooped) => speed > .3f && distance < (stooped ? HearsStooped : speed > 2.6f ? HearsRunning : HearsWalking);

        /// <returns>True in the moment in which he knows.</returns>
        public bool Tick(float dt, float distance, bool sees, bool hears)
        {
            bool knew = Aware >= 1f;
            float quick = sees ? 2.6f - 2.0f * Math.Min(1f, distance / Sees) : hears ? 1.1f : -.35f;
            Aware = Math.Max(0f, Math.Min(1f, Aware + quick * dt));
            return !knew && Aware >= 1f;
        }

        public void Forgets() => Aware = 0f;
    }

    /// <summary>Laying the coins down: out of the fold of the kimono, onto the table, and the hand back.</summary>
    public sealed class Paying : Handwork
    {
        public const float Length = 2.9f;
        /// <summary>Parts of the whole: the string is seen in his hand; it lies on the table.</summary>
        public const float Shown = .30f, Laid = .62f;

        public Paying() : base(Length, Shown, Laid) { }

        public event Action Shows;
        public event Action Lays;

        protected override void Comes(int moment) => (moment == 0 ? Shows : Lays)?.Invoke();
        public static float Weight(float progress) => Smooth(0f, .14f, progress) * (1f - Smooth(.84f, 1f, progress));
        /// <summary>How far the hand is from the fold to the table.</summary>
        public static float Reaches(float progress) => Smooth(Shown, Laid - .04f, progress) * (1f - Smooth(Laid + .05f, .92f, progress));
    }

    /// <summary>At the little shrine: he bows twice, lays his hands together, and stays so for a while.</summary>
    public sealed class Praying : Handwork
    {
        public const float Length = 6.6f;

        public Praying() : base(Length) { }

        protected override void Comes(int moment) { }
        public static float Weight(float progress) => Smooth(0f, .08f, progress) * (1f - Smooth(.92f, 1f, progress));
        /// <summary>How deep he bows.</summary>
        public static float Bows(float progress) => Once(progress, .07f, .24f) + Once(progress, .25f, .42f) + .45f * Smooth(.45f, .55f, progress) * (1f - Smooth(.84f, .92f, progress));
        /// <summary>How far the hands are together before his breast.</summary>
        public static float Joins(float progress) => Smooth(.40f, .51f, progress) * (1f - Smooth(.86f, .97f, progress));
        /// <summary>How far the palms lie against each other: they turn once the arms are up.</summary>
        public static float Palms(float progress) => Smooth(.46f, .61f, progress) * (1f - Smooth(.77f, .89f, progress));
        private static float Once(float t, float from, float to) { t = (t - from) / (to - from); return t <= 0f || t >= 1f ? 0f : (float)Math.Pow(Math.Sin(Math.PI * t), 1.5); }
    }

    /// <summary>Taking the bar off the gate.</summary>
    public sealed class Unbarring : Handwork
    {
        public const float Length = 2.8f;
        public const float Grips = .24f, Off = .56f;

        public Unbarring() : base(Length, Off) { }

        /// <summary>It is out of its hooks.</summary>
        public event Action Lifted;

        protected override void Comes(int moment) => Lifted?.Invoke();
        public static float Weight(float progress) => Smooth(0f, .18f, progress) * (1f - Smooth(.80f, 1f, progress));
        public static float Up(float progress) => Smooth(Grips, Off, progress);
    }
}
