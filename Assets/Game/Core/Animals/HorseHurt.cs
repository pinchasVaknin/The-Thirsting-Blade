using System;

namespace Game.Core
{
    /// <summary>
    /// What wolves do to the horse when Ren stays in the saddle (Docs/Later.md): every bite counts, and with the last one it goes down and he with it. Left alone for a while it forgets a bite.
    /// It gets up again by itself and bolts, and as long as anybody is after him it is too afraid to come, whistle or not (the user's wish).
    /// </summary>
    public sealed class HorseHurt
    {
        public const int Bears = 4;
        public const float Forgets = 25f;
        /// <summary>Seconds: it falls, it gets up.</summary>
        public const float Falls = .95f, Lies = 1.1f, Rises = 1.5f, Calms = 1.5f;

        private float _calm, _lies, _quiet;

        public int Bites { get; private set; }
        public bool IsDown { get; private set; }
        /// <summary>It has been down and has run; it comes to nobody.</summary>
        public bool IsAfraid { get; private set; }
        /// <summary>0 on its legs, 1 on its side.</summary>
        public float Down { get; private set; }

        /// <returns>True when this one brings it down.</returns>
        public bool IsBitten()
        {
            if (IsDown || Down > 0f) return false;
            (_calm, _lies) = (0f, 0f);
            return IsDown = ++Bites >= Bears;
        }

        /// <summary>It stands again as if nothing had been: Ren woke up elsewhere.</summary>
        public void Again() => (IsDown, IsAfraid, Bites, Down, _calm) = (false, false, 0, 0f, 0f);

        /// <param name="danger">Somebody is after its master.</param>
        public void Tick(float dt, bool danger)
        {
            if (IsDown && Down >= 1f && (_lies += dt) > Lies) (IsDown, IsAfraid, Bites, _quiet) = (false, true, 0, 0f);
            _quiet = danger ? 0f : _quiet + dt;
            if (IsAfraid && _quiet > Calms) IsAfraid = false;
            Down = IsDown ? Math.Min(1f, Down + dt / Falls) : Math.Max(0f, Down - dt / Rises);
            if (IsDown || Bites == 0 || (_calm += dt) < Forgets) return;
            (Bites, _calm) = (Bites - 1, 0f);
        }

        /// <summary>How far it lies over: a fall begins slowly and ends hard, getting up is a heave.</summary>
        public static float Over(float down, bool falls) => falls ? down * down * (1.6f - .6f * down) : down * down * (3f - 2f * down);
    }
}
