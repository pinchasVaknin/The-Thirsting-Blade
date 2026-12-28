namespace Game.Core
{
    /// <summary>
    /// Whom somebody faces who is attacked by several: the one he has. He turns to another only when that one has been clearly nearer for a moment, or when the first is out.
    /// The hand with the sword never turns him: it cuts and guards all the time, and he would spin between them.
    /// </summary>
    public sealed class Attention
    {
        /// <summary>The other one has to be so much nearer, metres, for so long, seconds.</summary>
        public const float Nearer = 1.2f, After = .5f;
        /// <summary>Somebody with a bow, far off, matters as if he stood so much further away.</summary>
        private const float Archer = 2.5f;

        private float _best, _has, _since;
        private int _index, _current, _waits = -1;

        public void Begin() => (_best, _index, _has, _current) = (float.MaxValue, -1, float.MaxValue, -1);

        /// <param name="current">He faces this one now.</param>
        /// <param name="shoots">This one stands far off with a bow.</param>
        public void Consider(int index, float distance, bool current, bool shoots)
        {
            float far = distance + (shoots ? Archer : 0f);
            if (current) (_has, _current) = (far, index);
            else if (far < _best) (_best, _index) = (far, index);
        }

        /// <summary>The one he turns to, or -1.</summary>
        public int Decide(float dt)
        {
            if (_current < 0) { (_since, _waits) = (0f, -1); return _index; }
            if (_index < 0 || _best > _has - Nearer) { (_since, _waits) = (0f, -1); return _current; }
            _since = _index == _waits ? _since + dt : 0f;
            _waits = _index;
            if (_since < After) return _current;
            (_since, _waits) = (0f, -1);
            return _index;
        }
    }
}
