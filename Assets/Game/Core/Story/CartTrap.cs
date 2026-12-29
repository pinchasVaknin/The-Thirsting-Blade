using System;

namespace Game.Core
{
    /// <summary>How far the trap at the overturned cart has come.</summary>
    public enum TrapStage { Waits, Lifts, Talks, Fights, Over }

    /// <summary>What the man under the cart does now.</summary>
    public enum TrapCall { None, Shouts, Explains, CallsAfter, LetsGoPast }

    /// <summary>What has become of one of the band.</summary>
    public enum Fate { Stands, Lies, Tied, Dead }

    /// <summary>
    /// The trap on the high road: a rice cart lies there on its back, a man under it calls for help. Whoever lifts it has both hands full.
    /// It goes off for two reasons only: he lifts the cart, or he goes on along the road without helping. Whoever stands beside it, walks round it, draws or turns back is left alone.
    /// It is remembered when the game is closed.
    /// </summary>
    public sealed class CartTrap : IFates
    {
        /// <summary>Metres: so far he is heard, and so near he says what is the matter.</summary>
        public const float Heard = 40f, Explains = 9f;
        /// <summary>Metres along the road on the far side of the cart: so far on he is called after once more, and so far he has gone past, if he is no further from the road than <see cref="OnRoad"/>.</summary>
        public const float CallsAfter = 9f, Past = 24f, OnRoad = 14f;
        /// <summary>So far back on the side he came from he has gone away, and may come again from anywhere.</summary>
        public const float Gone = 60f;
        public const float ShoutsAgain = 8f;
        public const int Men = 3;

        private readonly Fate[] _fates = new Fate[Men];
        private readonly bool[] _searched = new bool[Men];
        private float _since = ShoutsAgain;
        private bool _explained, _calledAfter;
        /// <summary>From which side of the cart he came: -1 up the road, 1 down it, 0 not yet heard.</summary>
        private int _from;

        public TrapStage Stage { get; private set; }
        /// <summary>He knows by now that it is a trap: they do not hide a second time.</summary>
        public bool Sprung { get; private set; }
        public Fate FateOf(int man) => _fates[man];
        public bool IsSearched(int man) => _searched[man];
        public bool BowTaken { get; private set; }
        public int Coins { get; private set; }
        public int Arrows { get; private set; }

        /// <param name="distance">Metres between Ren and the cart.</param>
        /// <param name="beyond">So many metres he is further along the road than the cart; minus before it.</param>
        /// <param name="aside">Metres from the middle of the road.</param>
        public TrapCall Tick(float dt, float distance, float beyond, float aside)
        {
            if (Stage != TrapStage.Waits || Sprung) return TrapCall.None;
            _since += dt;
            if (_from == 0 && distance < Heard) _from = beyond < 0f ? -1 : 1;
            float past = -beyond * _from; // on the far side of it, seen from where he came
            if (past < -Gone) (_from, _calledAfter) = (0, false);
            if (past > Past && aside < OnRoad) { (Stage, Sprung) = (TrapStage.Talks, true); return TrapCall.LetsGoPast; }
            if (past > CallsAfter && !_calledAfter) { (_calledAfter, _since) = (true, 0f); return TrapCall.CallsAfter; }
            if (past < 0f) _calledAfter = false;
            if (distance > Heard) return TrapCall.None;
            if (distance < Explains && !_explained) { (_explained, _since) = (true, 0f); return TrapCall.Explains; }
            if (_since < ShoutsAgain) return TrapCall.None;
            _since = 0f;
            return TrapCall.Shouts;
        }

        public bool MayLift => Stage == TrapStage.Waits && !Sprung;
        public void Lifts() { if (MayLift) (Stage, Sprung) = (TrapStage.Lifts, true); }
        public void Talks() { if (Stage == TrapStage.Lifts) Stage = TrapStage.Talks; }
        public void Fights() { if (Stage < TrapStage.Fights) (Stage, Sprung) = (TrapStage.Fights, true); }
        /// <summary>Ren was beaten: they stand on the road, and nobody hides.</summary>
        public void BrokenOff() { if (Stage < TrapStage.Over) Stage = TrapStage.Waits; }

        /// <summary>None of them can fight any more.</summary>
        public void IsOver() => (Stage, Sprung) = (TrapStage.Over, true);

        /// <returns>True when that is new.</returns>
        public bool Knows(int man, Fate fate, bool searched)
        {
            if (_fates[man] == fate && _searched[man] == searched) return false;
            (_fates[man], _searched[man]) = (fate, searched);
            return true;
        }

        public bool Knows(int coins, bool bow, int arrows)
        {
            if (Coins == coins && BowTaken == bow && Arrows == arrows) return false;
            (Coins, BowTaken, Arrows) = (coins, bow, arrows);
            return true;
        }

        private const string Letters = "sltd";

        /// <summary>All of it in one word, without a comma; empty while nothing has been decided.</summary>
        public string Kept
        {
            get
            {
                if (Stage != TrapStage.Over) return "";
                var men = new char[Men];
                for (int i = 0; i < Men; i++) men[i] = _searched[i] ? char.ToUpperInvariant(Letters[(int)_fates[i]]) : Letters[(int)_fates[i]];
                return $"{new string(men)}:{Coins}:{(BowTaken ? 1 : 0)}:{Arrows}";
            }
        }

        public static CartTrap From(string kept)
        {
            var trap = new CartTrap();
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != 4 || parts[0].Length != Men || !int.TryParse(parts[1], out int coins) || !int.TryParse(parts[3], out int arrows)) return trap;
            for (int i = 0; i < Men; i++)
            {
                int fate = Letters.IndexOf(char.ToLowerInvariant(parts[0][i]));
                if (fate < 1) return new CartTrap();
                trap.Knows(i, (Fate)fate, char.IsUpper(parts[0][i]));
            }
            trap.Knows(coins, parts[2] == "1", arrows);
            trap.IsOver();
            return trap;
        }
    }

    /// <summary>
    /// The course of the trap once he has his hands under the cart, seconds. Until the arrow it runs by the clock; from there by the flight of the arrow.
    /// </summary>
    public static class Snare
    {
        /// <summary>He bends down and has the edge; it moves; it is as high as it goes; the two begin to come out; both stand; a third one steps out from behind a tree; he draws the bow.</summary>
        public const float Grips = .95f, Moves = 1.45f, High = 3.4f, Old = 4.5f, Young = 4.95f, Creeps = 2.0f, Rises = .95f, Stand = 7.9f, Leader = 9.0f, Draws = 11.3f;
        /// <summary>Degrees the cart is raised: it lies on the back of the man; he lifts it so far.</summary>
        public const float Pinned = 12f, Raised = 33f;
        /// <summary>The arrow: so long it is in the air, so soon he lets go, so soon the hand is at the sword. It is slower than those of a fight.</summary>
        public const float Flies = .80f, LetsGo = .10f, Hand = .17f, Speed = 19f;
        /// <summary>So many times faster than usual he draws.</summary>
        public const float Haste = 2.25f;

        /// <summary>How far the hands are under the edge.</summary>
        public static float Bends(float t) => Smooth(t / Grips);
        /// <summary>How far he has straightened with it.</summary>
        public static float Up(float t) => .10f * Smooth((t - Grips) / (Moves - Grips)) + .90f * Smooth((t - Moves) / (High - Moves));
        /// <summary>How hard it is for him, 0..1.</summary>
        public static float Strains(float t) => Smooth((t - Grips) / .3f) * (1f - .55f * Smooth((t - High) / .8f));
        public static float Angle(float t) => Pinned + (Raised - Pinned) * Up(t);
        /// <summary>The cart falls back, so many seconds after he has let go of it; it bounces once, a little.</summary>
        public static float Falls(float from, float t)
        {
            const float pulls = 330f;
            float down = (float)Math.Sqrt(2f * from / pulls), after = t - down;
            if (after < 0f) return from - .5f * pulls * t * t;
            return after < .16f ? 2.2f * (float)Math.Sin(Math.PI * after / .16f) : 0f;
        }

        public static float Lands(float from) => (float)Math.Sqrt(2f * from / 330f);

        /// <summary>One of them, from lying (0) over creeping (1) to standing (2).</summary>
        public static float Comes(float t, float begins) => t < begins + Creeps ? Clamp((t - begins) / Creeps) : 1f + Clamp((t - begins - Creeps) / Rises);

        /// <summary>How slowly time goes so long after the string was let go.</summary>
        public static float Pace(float flown) => flown < .16f ? .40f : flown < Flies - .09f ? .27f : flown < Flies - .012f ? .10f : flown < Flies + .075f ? .032f : flown < Flies + .12f ? .12f : 1f;

        /// <summary>The cut against the arrow: -1 drawn back, 0 when they meet, 1 gone through. It is fastest where they meet.</summary>
        public static float Cut(float flown)
        {
            const float takes = .17f;
            float before = Clamp((flown - Flies + takes) / takes);
            return flown < Flies ? before * before - 1f : 1f - (float)Math.Exp(-(flown - Flies) * 2f / takes);
        }

        /// <summary>Degrees the steel trembles from the blow.</summary>
        public static float Trembles(float flown) => flown < Flies ? 0f : 1.6f * (float)(Math.Sin((flown - Flies) * 260f) * Math.Exp(-(flown - Flies) * 26f));

        private static float Clamp(float t) => Math.Max(0f, Math.Min(1f, t));
        private static float Smooth(float t) { t = Clamp(t); return t * t * (3f - 2f * t); }
    }
}
