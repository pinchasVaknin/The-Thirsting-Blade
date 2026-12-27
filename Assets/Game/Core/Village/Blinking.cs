namespace Game.Core
{
    /// <summary>When the eyes are shut for a moment: every few seconds, never evenly, now and then twice in a row.</summary>
    public sealed class Blinking
    {
        public const float Length = .13f, Shortest = 2f, Longest = 6f;

        private readonly System.Random _chance;
        private float _left;
        private bool _again;

        public Blinking(int seed)
        {
            _chance = new System.Random(seed);
            _left = (float)_chance.NextDouble() * Longest;
        }

        public bool Shut { get; private set; }

        public void Tick(float dt)
        {
            _left -= dt;
            if (_left > 0f) return;
            Shut = !Shut;
            if (Shut) { _left = Length; return; }
            _again = !_again && _chance.NextDouble() < .15;
            _left = _again ? .12f : Shortest + (float)_chance.NextDouble() * (Longest - Shortest);
        }
    }
}
