using System;

namespace Game.Core
{
    /// <summary>
    /// Life as a blade made of pieces, no two alike, lost from the point to the guard. Each stands for as much of life as it has steel,
    /// and falls when all of its part is gone: until then the blade looks whole.
    /// </summary>
    public sealed class Shards
    {
        private readonly float[] _left;

        /// <param name="left">For each piece from the guard on: how much life is left when it falls, 0..1, rising from 0.</param>
        public Shards(float[] left)
        {
            if (left.Length == 0 || left[0] != 0f) throw new ArgumentException("the first piece falls with the last of life", nameof(left));
            for (int i = 1; i < left.Length; i++) if (left[i] < left[i - 1]) throw new ArgumentException($"piece {i} would fall after the one before it", nameof(left));
            _left = left;
        }

        public int Count => _left.Length;

        /// <summary>How many pieces are still on the blade.</summary>
        public int Held(float life)
        {
            int held = Count;
            while (held > 0 && life <= _left[held - 1]) held--;
            return held;
        }
    }
}
