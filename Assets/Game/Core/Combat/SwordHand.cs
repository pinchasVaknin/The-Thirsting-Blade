using System;

namespace Game.Core
{
    /// <summary>
    /// Turns the movement of the player's hand into swordsmanship. The hand carries the blade around the body, which is the guard.
    /// A fast sweep with the grip closed is a cut along that very sweep; a short squeeze without a sweep is a thrust.
    /// </summary>
    public sealed class SwordHand
    {
        private const float Reach = 6f;
        private const float SweepLength = 2.6f;
        private const float SweepFade = 9f;
        private const float TurnToRepeat = 70f;
        private const float RestTime = .10f;
        private const float SqueezeTime = .22f;

        private float _x, _y = Reach * .6f;
        private float _sweepX, _sweepY;
        private float _gripTime, _stillTime;
        private bool _gripped, _swept, _rested;
        private BladeLine _lastCut, _loaded;
        private float _loadedExtent;

        /// <summary>Where the blade is held.</summary>
        public BladeLine Held { get; private set; }
        /// <summary>How far from the centre it is held, 0..1.</summary>
        public float Extent => (float)Math.Min(1d, Math.Sqrt(_x * _x + _y * _y) / Reach);

        /// <summary>
        /// Feeds one frame of hand movement, x to the right and y up. Returns the strike it began, if any,
        /// and how well the blade was already placed for it, 0..1: a loaded cut needs less windup.
        /// </summary>
        public BladeLine? Move(float deltaTime, float x, float y, bool grip, out float readiness)
        {
            readiness = 0f;
            if (_sweepX * _sweepX + _sweepY * _sweepY < .3f)
            {
                // Between sweeps the blade is at rest somewhere: that is where the next cut is loaded.
                _loaded = Held;
                _loadedExtent = Extent;
            }
            _x += x;
            _y += y;
            float length = (float)Math.Sqrt(_x * _x + _y * _y);
            if (length > Reach) { _x *= Reach / length; _y *= Reach / length; }
            if (length > Reach * .2f) Held = BladeLine.Towards(_x, _y);

            float fade = (float)Math.Exp(-SweepFade * deltaTime);
            _sweepX = _sweepX * fade + x;
            _sweepY = _sweepY * fade + y;
            _stillTime = Math.Abs(x) + Math.Abs(y) < .02f ? _stillTime + deltaTime : 0f;
            if (_stillTime >= RestTime) _rested = true;

            if (!grip)
            {
                bool squeezed = _gripped && !_swept && _gripTime < SqueezeTime;
                _gripped = _swept = false;
                _gripTime = 0f;
                if (!squeezed) return null;
                readiness = .5f;
                return BladeLine.Thrust;
            }
            if (!_gripped) { _gripped = true; _sweepX = x; _sweepY = y; }
            _gripTime += deltaTime;
            if (_sweepX * _sweepX + _sweepY * _sweepY < SweepLength * SweepLength) return null;

            BladeLine cut = BladeLine.Towards(-_sweepX, -_sweepY);
            // One long sweep is one cut. The next needs a turn of the wrist or a moment of rest.
            if (_swept && !_rested && BladeLine.Gap(cut, _lastCut) < TurnToRepeat) return null;
            _swept = true;
            _rested = false;
            _lastCut = cut;
            _sweepX = _sweepY = 0f;
            readiness = (1f - Math.Min(1f, BladeLine.Gap(_loaded, cut) / 120f)) * Math.Min(1f, _loadedExtent + .3f);
            return cut;
        }
    }
}
