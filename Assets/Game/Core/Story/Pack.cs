using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>What Ren carries with him, beside his sword, and where he has already taken what was there. It is kept when the game is closed.</summary>
    public sealed class Pack
    {
        public const int Quiver = 30;

        private readonly SortedSet<string> _emptied = new SortedSet<string>(StringComparer.Ordinal);

        public int Coins { get; private set; }
        public bool Bow { get; private set; }
        public int Arrows { get; private set; }
        /// <summary>It comes from another day: what the places say that lay in them is in it already.</summary>
        public bool FromBefore { get; private set; }

        public event Action Changed;

        public void TakeCoins(int coins) { Coins += Math.Max(0, coins); Changed?.Invoke(); }
        public void TakeBow(int arrows) { (Bow, Arrows) = (true, Math.Min(Quiver, Arrows + Math.Max(0, arrows))); Changed?.Invoke(); }
        /// <returns>False when the quiver is empty.</returns>
        public bool ShootsOne()
        {
            if (Arrows <= 0) return false;
            Arrows--;
            Changed?.Invoke();
            return true;
        }
        /// <summary>He picks up an arrow that he has shot.</summary>
        public void TakesOneBack() { Arrows = Math.Min(Quiver, Arrows + 1); Changed?.Invoke(); }
        public void Pays(int coins)
        {
            if (coins < 0 || coins > Coins) throw new ArgumentOutOfRangeException(nameof(coins));
            Coins -= coins;
            Changed?.Invoke();
        }

        /// <summary>He takes what lies at a place, once. Arrows are carried without a bow too.</summary>
        /// <returns>False when it is gone already.</returns>
        public bool Empties(string place, int coins, int arrows = 0)
        {
            if (!_emptied.Add(place)) return false;
            Arrows = Math.Min(Quiver, Arrows + Math.Max(0, arrows));
            TakeCoins(coins);
            return true;
        }

        /// <summary>From a day on which nothing but the cart was remembered.</summary>
        public void Inherits(CartTrap cart)
        {
            if (FromBefore) return;
            TakeCoins(cart.Coins);
            if (cart.BowTaken) TakeBow(cart.Arrows);
            FromBefore = true;
        }

        /// <summary>The map of the forest, which lay in the house of the charcoal burner.</summary>
        public bool HasForestMap => HasEmptied(ForestMap);
        public void TakesForestMap() => Empties(ForestMap, 0);
        private const string ForestMap = "map";

        public bool HasEmptied(string place) => _emptied.Contains(place);

        public void Empty() { (Coins, Bow, Arrows, FromBefore) = (0, false, 0, false); _emptied.Clear(); }

        public string Kept => $"{Coins}:{(Bow ? 1 : 0)}:{Arrows}:{string.Join(",", _emptied)}";

        /// <summary>Whatever cannot be read leaves it empty.</summary>
        public void Remember(string kept)
        {
            Empty();
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != 4 || !int.TryParse(parts[0], out int coins) || !int.TryParse(parts[2], out int arrows) || coins < 0) return;
            (Coins, Bow, Arrows, FromBefore) = (coins, parts[1] == "1", Math.Max(0, Math.Min(Quiver, arrows)), true);
            foreach (string place in parts[3].Split(',')) if (place.Length > 0) _emptied.Add(place);
        }
    }
}
