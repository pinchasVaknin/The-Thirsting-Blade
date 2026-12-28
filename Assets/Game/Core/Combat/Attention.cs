using System;

namespace Game.Core
{
    /// <summary>
    /// To whom somebody turns who is attacked by several: the one near him, the one whose blade is already on its way, and rather the one he looks at already.
    /// A hard pull of the hand to one side turns him to whoever stands there.
    /// </summary>
    public sealed class Attention
    {
        private const float Keeps = 1.5f, Threat = 2.2f, ThreatReach = 3.4f, Archer = 2.5f;
        /// <summary>How far the hand goes to one side, in the units of the sword hand, within a moment; how far aside somebody must stand to be meant.</summary>
        private const float Pull = 9.5f, Fades = 7f, Aside = 28f;
        private const float HoldsTo = 1.6f; // seconds he stays with whom he chose himself

        private float _pull, _chosen, _best;
        private int _index;

        /// <summary>He has just pulled hard: -1 to the left, 1 to the right, else 0.</summary>
        public int Pulled { get; private set; }

        /// <summary>The hand has moved so far to the right.</summary>
        public void Hand(float dt, float x, bool grip)
        {
            _chosen = Math.Max(0f, _chosen - dt);
            Pulled = 0;
            _pull = grip ? 0f : _pull * (float)Math.Exp(-Fades * dt) + x;
            if (Math.Abs(_pull) < Pull) return;
            Pulled = Math.Sign(_pull);
            _pull = 0f;
        }

        public void Begin() => (_best, _index) = (float.MaxValue, -1);

        /// <param name="aside">How far to the right of where he looks this one stands, degrees.</param>
        /// <param name="current">He looks at this one now.</param>
        /// <param name="threatens">This one's blade is being raised.</param>
        /// <param name="shoots">This one stands far off with a bow.</param>
        public void Consider(int index, float distance, float aside, bool current, bool threatens, bool shoots)
        {
            float cost = distance;
            if (threatens && distance < ThreatReach) cost -= Threat;
            if (shoots) cost += Archer;
            if (current) cost -= _chosen > 0f ? 20f : Keeps;
            if (Pulled != 0) cost += current ? 0f : aside * Pulled > Aside && aside * Pulled < 170f ? -60f + Math.Abs(aside) * .1f : 0f;
            if (cost >= _best) return;
            (_best, _index) = (cost, index);
        }

        /// <summary>The one he turns to, or -1.</summary>
        public int Decide(int current)
        {
            if (Pulled != 0 && _index >= 0 && _index != current) _chosen = HoldsTo;
            return _index;
        }
    }
}
