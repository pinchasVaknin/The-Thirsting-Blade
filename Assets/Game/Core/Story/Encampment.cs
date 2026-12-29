using System;

namespace Game.Core
{
    /// <summary>What the men in the camp do about somebody they have noticed.</summary>
    public enum CampCall { None, Warns, LetsGo, Attacks }

    /// <summary>
    /// The camp of the bandits beside the high road: two men with swords and an archer on the watch post. Who comes in sight is told once to go away; who comes nearer, stays or has his sword drawn is attacked.
    /// Whoever is not noticed at all can go about in it. What became of the three is remembered.
    /// </summary>
    public sealed class Encampment : IFates
    {
        public const int Men = 3;
        /// <summary>Metres from the middle of the camp: nearer than this nobody is warned any more; further away than this he is gone.</summary>
        public const float Inner = 15f, Outer = 27f;
        /// <summary>Seconds he has to turn round.</summary>
        public const float Patience = 6f;

        private readonly Fate[] _fates = new Fate[Men];
        private readonly bool[] _searched = new bool[Men];
        private float _patience, _nearest;

        /// <summary>He has been told to go away, and may still do it.</summary>
        public bool Warned { get; private set; }
        public bool IsOver { get; private set; }
        public bool BowTaken { get; private set; }
        public Fate FateOf(int man) => _fates[man];
        public bool IsSearched(int man) => _searched[man];

        /// <param name="distance">Metres between Ren and the middle of the camp.</param>
        /// <param name="noticed">Somebody knows that he is there.</param>
        /// <param name="armed">His sword is drawn.</param>
        public CampCall Tick(float dt, float distance, bool noticed, bool armed)
        {
            if (IsOver) return CampCall.None;
            if (Warned)
            {
                if (distance > Outer) { Warned = false; return CampCall.LetsGo; }
                if (distance > _nearest + 1f) (_nearest, _patience) = (distance, Math.Max(_patience, 2.5f)); // he is on his way
                _patience -= dt;
                if (distance >= Inner && !armed && _patience > 0f) return CampCall.None;
                Warned = false;
                return CampCall.Attacks;
            }
            if (!noticed || distance > Outer) return CampCall.None;
            if (armed || distance < Inner) return CampCall.Attacks;
            (Warned, _patience, _nearest) = (true, Patience, distance);
            return CampCall.Warns;
        }

        /// <summary>Everything is as it was before he came.</summary>
        public void Forgets() => Warned = false;

        /// <summary>None of them can fight any more.</summary>
        public void Falls() => (IsOver, Warned) = (true, false);

        /// <returns>True when that is new.</returns>
        public bool Knows(int man, Fate fate, bool searched)
        {
            if (_fates[man] == fate && _searched[man] == searched) return false;
            (_fates[man], _searched[man]) = (fate, searched);
            return true;
        }

        public bool Knows(bool bowTaken)
        {
            if (BowTaken == bowTaken) return false;
            BowTaken = bowTaken;
            return true;
        }

        private const string Letters = "sltd";

        /// <summary>All of it in one word, without a comma; empty while they still stand.</summary>
        public string Kept
        {
            get
            {
                if (!IsOver) return "";
                string men = "";
                for (int i = 0; i < Men; i++) men += _searched[i] ? char.ToUpperInvariant(Letters[(int)_fates[i]]) : Letters[(int)_fates[i]];
                return $"{men}:{(BowTaken ? 1 : 0)}";
            }
        }

        public static Encampment From(string kept)
        {
            var camp = new Encampment();
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != 2 || parts[0].Length != Men) return camp;
            for (int i = 0; i < Men; i++)
            {
                int fate = Letters.IndexOf(char.ToLowerInvariant(parts[0][i]));
                if (fate < 1) return new Encampment();
                camp.Knows(i, (Fate)fate, char.IsUpper(parts[0][i]));
            }
            camp.Knows(parts[1] == "1");
            camp.Falls();
            return camp;
        }
    }

    /// <summary>What is called out in the camp of the bandits. A proposal of ours, not from Docs/Story.md.</summary>
    public static class CampWords
    {
        public const string Archer = "Archer", Guard = "Bandit";

        public const string FarEnough = "That is far enough! Back to the road!";
        public const string GoesAway = "Keep walking.";
        public const string Inside = "Up! Somebody is in the camp!";
        public const string YouWereTold = "You were told!";
        public const string HeIsDown = "They have got one of us! There!";
    }
}
