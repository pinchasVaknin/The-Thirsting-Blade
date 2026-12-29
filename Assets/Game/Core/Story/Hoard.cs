using System;

namespace Game.Core
{
    /// <summary>What lies in a chest or box that Ren may open, once. A new one: a line here, and the thing itself put somewhere with the same name.</summary>
    public sealed class Hoard
    {
        private readonly string _call;

        private Hoard(string place, string call, int coins, int arrows, params Find[] finds) => (Place, _call, Coins, Arrows, Finds) = (place, call, coins, arrows, finds);

        /// <summary>The name of the place, by which it is remembered (<see cref="Pack.HasEmptied"/>).</summary>
        public string Place { get; }
        public int Coins { get; }
        public int Arrows { get; }
        public Find[] Finds { get; }
        public string Offer => $"E  Open the {_call}";

        public static readonly Hoard
            Camp = new Hoard("camp", "chest", Toll.InCamp, 0, Find.Savings(Toll.InCamp)),
            /// <summary>On the floor of the house nobody came back to.</summary>
            Ruin = new Hoard("ruin", "box", 7, 0, Find.Comb, Find.Kept(7)),
            /// <summary>In the camp of the bandits: what they shoot with, no money. Its chest is put there when the camp is built.</summary>
            Bandits = new Hoard("bandits", "chest", 0, 12, Find.Arrows(12));

        public static readonly System.Collections.Generic.IReadOnlyList<Hoard> All = new[] { Camp, Ruin, Bandits };

        public static Hoard Of(string place)
        {
            foreach (Hoard one in All) if (one.Place == place) return one;
            throw new ArgumentException($"Nobody has said what lies in '{place}'");
        }

        /// <returns>False when it was empty already.</returns>
        public bool GoesInto(Pack pack) => pack.Empties(Place, Coins, Arrows);
    }

    /// <summary>
    /// Opening a chest: down on one knee, both hands at the edge of the lid, it goes up; the left one holds it while the right one reaches in, and up again with what was there.
    /// </summary>
    public sealed class ChestOpening : Handwork
    {
        public const float Length = 4.4f;
        /// <summary>Parts of the whole: he is down, has the edge, the lid stands open, the hand is inside, it has the thing, the body is up again, the thing is put away.</summary>
        public const float Down = .17f, Grips = .23f, Open = .44f, In = .56f, Has = .62f, Up = .82f, Away = .91f;

        public ChestOpening() : base(Length, Grips, Has, Away) { }

        /// <summary>The lid begins to move.</summary>
        public event Action Moves;
        /// <summary>The hand has closed round what lies in it.</summary>
        public event Action Taken;
        /// <summary>It is out of sight.</summary>
        public event Action PutAway;

        protected override void Comes(int moment) => (moment == 0 ? Moves : moment == 1 ? Taken : PutAway)?.Invoke();

        public static float Weight(float progress) => Smooth(progress / Down) * (1f - Smooth(Away, 1f, progress));
        /// <summary>How far the lid is open, 0..1.</summary>
        public static float Lid(float progress) => Smooth(Grips, Open, progress);
    }
}
