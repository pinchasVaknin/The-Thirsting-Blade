using System;

namespace Game.Core
{
    /// <summary>How somebody sits: on the heels, with folded legs on the ground, or on a bench.</summary>
    public enum SeatKind { Kneeling, CrossLegged, Bench }

    /// <summary>
    /// The player sits down and gets up again: goes to the seat, waits until the sword is away, goes down. Danger brings them up much faster than comfort.
    /// </summary>
    public sealed class Sitting
    {
        public const float DownTime = 1.7f, UpTime = 1.1f, AlarmTime = .35f, Patience = 4f;

        private float _waited;
        private bool _wanted, _alarmed;

        /// <summary>0 on the feet, 1 seated.</summary>
        public float Down { get; private set; }
        /// <summary>On the way to a seat, on it, or on the way up: the feet do not obey.</summary>
        public bool Going => _wanted || Down > 0f;
        public bool Seated => _wanted && Down >= 1f;
        public bool Wanted => _wanted;

        public void Sit()
        {
            if (Going) return;
            _wanted = true;
            _alarmed = false;
            _waited = 0f;
        }

        public void Rise(bool alarmed = false)
        {
            _wanted = false;
            _alarmed |= alarmed;
        }

        /// <param name="ready">Stands before the seat, turned the right way, the sword away.</param>
        public void Tick(float dt, bool ready)
        {
            if (!_wanted) { Down = Math.Max(0f, Down - dt / (_alarmed ? AlarmTime : UpTime)); return; }
            if (Down <= 0f && !ready)
            {
                if ((_waited += dt) > Patience) _wanted = false; // something is in the way
                return;
            }
            Down = Math.Min(1f, Down + dt / DownTime);
        }
    }
}
