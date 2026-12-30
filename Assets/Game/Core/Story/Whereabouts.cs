using System;
using System.Globalization;

namespace Game.Core
{
    /// <summary>Where Ren was when the game was left, and where his horse stood: from there he goes on.</summary>
    public readonly struct Whereabouts
    {
        public readonly float X, Y, Z, Yaw, HorseX, HorseY, HorseZ, HorseYaw;

        public Whereabouts(float x, float y, float z, float yaw, float horseX, float horseY, float horseZ, float horseYaw)
            => (X, Y, Z, Yaw, HorseX, HorseY, HorseZ, HorseYaw) = (x, y, z, yaw, horseX, horseY, horseZ, horseYaw);

        public string Kept => string.Join(":", Array.ConvertAll(new[] { X, Y, Z, Yaw, HorseX, HorseY, HorseZ, HorseYaw }, n => n.ToString("0.00", CultureInfo.InvariantCulture)));

        /// <returns>False if nothing sensible is written there; then he begins where the scene begins.</returns>
        public static bool Read(string kept, out Whereabouts at)
        {
            at = default;
            string[] parts = (kept ?? "").Split(':');
            if (parts.Length != 8) return false;
            var n = new float[8];
            for (int i = 0; i < 8; i++)
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) || float.IsNaN(n[i]) || float.IsInfinity(n[i])) return false;
            at = new Whereabouts(n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]);
            return true;
        }
    }
}
