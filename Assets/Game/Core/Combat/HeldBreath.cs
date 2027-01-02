using System;

namespace Game.Core
{
    /// <summary>
    /// What the hunter teaches: with the string fully drawn Ren holds his breath. The mark comes nearer and time runs slowly, as long as the breath lasts. Then he has to breathe, and cannot do it again at once.
    /// </summary>
    public sealed class HeldBreath
    {
        /// <summary>Real seconds: one breath; until it is whole again. And how much of it he needs to begin anew.</summary>
        public const float Lasts = 4.5f, Returns = 6f, Begins = .4f;
        /// <summary>So slowly time runs; so many degrees narrower he sees.</summary>
        public const float Pace = .35f, Nearer = 20f;
        private const float Full = .98f, Comes = .35f;

        private bool _spent;
        private float _beat;

        /// <summary>What is left of it, 0..1.</summary>
        public float Left { get; private set; } = 1f;
        public bool Holds { get; private set; }
        /// <summary>How far the mark has come nearer, 0..1.</summary>
        public float Near { get; private set; }

        /// <summary>He hears his own heart, the faster the less is left.</summary>
        public event Action Beats;

        /// <param name="dt">Real seconds, or he would slow down his own breath.</param>
        /// <param name="wants">The key is down.</param>
        /// <param name="drawn">How far the string is drawn.</param>
        public void Tick(float dt, bool wants, float drawn)
        {
            if (!wants) _spent = false;
            bool was = Holds;
            Holds = wants && !_spent && drawn >= Full && (Holds ? Left > 0f : Left >= Begins);
            if (was && !Holds && wants) _spent = true; // out of breath: the key has to be let go first
            if (Holds)
            {
                Left = Math.Max(0f, Left - dt / Lasts);
                if (!was) _beat = 0f;
                if ((_beat -= dt) <= 0f) { _beat = .45f + .55f * Left; Beats?.Invoke(); }
            }
            else Left = Math.Min(1f, Left + dt / Returns);
            Near = Holds ? Math.Min(1f, Near + dt / Comes) : Math.Max(0f, Near - dt / Comes);
        }
    }
}
