using System;

namespace Game.Core
{
    /// <summary>How soon an arrow comes, read from the string.</summary>
    public enum Threat { None, Drawing, Half, Full }

    /// <summary>What tells Ren of an arrow before it flies: white when the string is drawn, yellow half way, red when it is about to be let go.</summary>
    public static class ArrowWarning
    {
        public const float Yellow = .5f, Red = .97f;

        public static Threat Of(float drawn) => drawn <= 0f ? Threat.None : drawn < Yellow ? Threat.Drawing : drawn < Red ? Threat.Half : Threat.Full;

        /// <summary>
        /// Where at the edge of the picture a bow is shown that is not in it, from the middle: x to the right, y upwards, together 1.
        /// Whatever is at his side is at the side; the further behind him, the lower.
        /// </summary>
        /// <param name="degrees">From where the camera looks to the bow, to the right, -180..180.</param>
        public static (float X, float Y) Edge(float degrees)
        {
            float away = Math.Abs(degrees), down = Math.Max(0f, Math.Min(1f, (away - 70f) / 110f)) * (float)Math.PI * .5f;
            return ((degrees < 0f ? -1f : 1f) * (float)Math.Cos(down), -(float)Math.Sin(down));
        }
    }

    /// <summary>
    /// Just before an arrow lands time runs slowly, long enough to step aside or to bring the sword into its way. Only for one that will really hit him and that he
    /// can see coming; and not again for a while, or a fight against several would be cut to pieces.
    /// </summary>
    public sealed class LastMoment
    {
        /// <summary>Seconds after one such moment until there can be another.</summary>
        public const float Cooldown = 10f;
        /// <summary>It begins so near, metres, and time runs so fast meanwhile.</summary>
        public const float Near = 6f, Pace = .35f;
        /// <summary>An arrow that passes further from the middle of him goes past; and he notices what comes from so far to the side, degrees: also when he stands sideways to it, not from behind.</summary>
        public const float Body = .32f, Sees = 115f;

        private float _next = float.MinValue;

        /// <param name="now">Seconds.</param>
        /// <param name="distance">From the point of the arrow to him.</param>
        /// <param name="passes">How near to the middle of him it will come if he goes on as he does.</param>
        /// <param name="aside">Degrees between where he looks and where it comes from.</param>
        public bool Begins(float now, float distance, float passes, float aside)
        {
            if (now < _next || distance > Near || passes > Body || Math.Abs(aside) > Sees) return false;
            _next = now + Cooldown;
            return true;
        }

        /// <summary>It is over: from here on the pause is counted.</summary>
        public void Ends(float now) => _next = now + Cooldown;
    }
}
