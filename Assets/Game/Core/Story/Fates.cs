using System;

namespace Game.Core
{
    /// <summary>What became of some men who were beaten, and who of them has been searched; kept in one word, a letter for each.</summary>
    public sealed class Fates : IFates
    {
        private const string Letters = "sltd";

        private readonly Fate[] _fates;
        private readonly bool[] _searched;

        public Fates(int men) => (_fates, _searched) = (new Fate[men], new bool[men]);

        public int Men => _fates.Length;
        public Fate FateOf(int man) => _fates[man];
        public bool IsSearched(int man) => _searched[man];

        /// <returns>True when that is new.</returns>
        public bool Knows(int man, Fate fate, bool searched)
        {
            if (_fates[man] == fate && _searched[man] == searched) return false;
            (_fates[man], _searched[man]) = (fate, searched);
            return true;
        }

        public string Kept
        {
            get
            {
                string men = "";
                for (int i = 0; i < Men; i++) men += _searched[i] ? char.ToUpperInvariant(Letters[(int)_fates[i]]) : Letters[(int)_fates[i]];
                return men;
            }
        }

        /// <summary>Null when the word does not say of every one of them that he was beaten.</summary>
        public static Fates From(string kept, int men)
        {
            if (kept == null || kept.Length != men) return null;
            var all = new Fates(men);
            for (int i = 0; i < men; i++)
            {
                int fate = Letters.IndexOf(char.ToLowerInvariant(kept[i]));
                if (fate < 1) return null;
                all.Knows(i, (Fate)fate, char.IsUpper(kept[i]));
            }
            return all;
        }
    }
}
