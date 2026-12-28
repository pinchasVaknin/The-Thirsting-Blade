using System;

namespace Game.Core
{
    /// <summary>What Ren carries with him, beside his sword.</summary>
    public sealed class Pack
    {
        public const int Quiver = 24;

        public int Coins { get; private set; }
        public bool Bow { get; private set; }
        public int Arrows { get; private set; }

        public void TakeCoins(int coins) => Coins += Math.Max(0, coins);
        public void TakeBow(int arrows) => (Bow, Arrows) = (true, Math.Min(Quiver, Arrows + Math.Max(0, arrows)));
        public void Empty() => (Coins, Bow, Arrows) = (0, false, 0);
    }
}
