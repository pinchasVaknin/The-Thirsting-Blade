using System;

namespace Game.Core
{
    /// <summary>How much of a piece of land has been seen: a square of small fields, each known or not. It is what the map shows.</summary>
    public sealed class Explored
    {
        public const int Fields = 96;

        private readonly bool[] _known = new bool[Fields * Fields];
        private readonly float _x, _z, _wide;

        /// <param name="x">The western edge, metres.</param>
        /// <param name="z">The southern edge.</param>
        /// <param name="wide">How long a side is.</param>
        public Explored(float x, float z, float wide, string kept = "")
        {
            (_x, _z, _wide) = (x, z, wide);
            byte[] bits;
            try { bits = Convert.FromBase64String(kept ?? ""); }
            catch (FormatException) { return; }
            if (bits.Length != Fields * Fields / 8) return;
            for (int i = 0; i < _known.Length; i++) _known[i] = (bits[i >> 3] >> (i & 7) & 1) != 0;
        }

        /// <summary>To go on from another day.</summary>
        public string Kept
        {
            get
            {
                var bits = new byte[Fields * Fields / 8];
                for (int i = 0; i < _known.Length; i++) if (_known[i]) bits[i >> 3] |= (byte)(1 << (i & 7));
                return Convert.ToBase64String(bits);
            }
        }

        public bool this[int column, int row] => _known[row * Fields + column];

        public bool Knows(float x, float z)
        {
            int column = (int)Math.Floor((x - _x) / _wide * Fields), row = (int)Math.Floor((z - _z) / _wide * Fields);
            return column >= 0 && row >= 0 && column < Fields && row < Fields && this[column, row];
        }

        public void Forget() => Array.Clear(_known, 0, _known.Length);

        /// <summary>Somebody stands there and looks round.</summary>
        /// <returns>True when he sees something new.</returns>
        public bool Sees(float x, float z, float far)
        {
            float field = _wide / Fields, column = (x - _x) / field - .5f, row = (z - _z) / field - .5f, reach = far / field;
            bool news = false;
            for (int j = Math.Max(0, (int)Math.Ceiling(row - reach)); j < Fields && j <= row + reach; j++)
            for (int i = Math.Max(0, (int)Math.Ceiling(column - reach)); i < Fields && i <= column + reach; i++)
            {
                if ((i - column) * (i - column) + (j - row) * (j - row) > reach * reach || _known[j * Fields + i]) continue;
                _known[j * Fields + i] = news = true;
            }
            return news;
        }
    }
}
