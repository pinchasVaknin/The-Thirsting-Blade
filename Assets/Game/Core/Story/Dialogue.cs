using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One thing said by somebody.</summary>
    public readonly struct Line
    {
        public Line(string who, string words) => (Who, Words) = (who, words);

        public string Who { get; }
        public string Words { get; }

        /// <summary>Seconds a line stays to be read.</summary>
        public static float ReadingTime(string words) => 1.6f + words.Length * .055f;
    }

    /// <summary>
    /// A fixed conversation: line after line, whoever speaks, never a choice. Broken off it goes on later from the line that was not heard to its end.
    /// </summary>
    public sealed class Dialogue
    {
        /// <summary>How near one must be to talk.</summary>
        public const float Hears = 3.4f;

        private readonly Line[] _lines;
        private int _next;

        private Dialogue(Line[] lines) => _lines = lines;

        /// <param name="script">A line of the script for every line spoken: "Who: words".</param>
        public static Dialogue Of(string script)
        {
            var lines = new List<Line>();
            foreach (string row in script.Split('\n'))
            {
                string text = row.Trim();
                if (text.Length == 0) continue;
                int colon = text.IndexOf(": ", StringComparison.Ordinal);
                if (colon <= 0) throw new ArgumentException("Nobody says this: " + text);
                lines.Add(new Line(text.Substring(0, colon), text.Substring(colon + 2)));
            }
            if (lines.Count == 0) throw new ArgumentException("Nothing is said", nameof(script));
            return new Dialogue(lines.ToArray());
        }

        public IReadOnlyList<Line> Lines => _lines;
        /// <summary>Somebody has begun, and nobody has walked away.</summary>
        public bool Going { get; private set; }
        /// <summary>Something has been said already.</summary>
        public bool Begun => _next > 0;
        /// <summary>Every line has been said.</summary>
        public bool Over => _next >= _lines.Length;

        /// <summary>The next line; not to be asked when it is over.</summary>
        public Line Next()
        {
            if (Over) throw new InvalidOperationException("The conversation is over");
            Going = true;
            return _lines[_next++];
        }

        /// <summary>Nobody wants to hear the rest.</summary>
        public void Skip() => _next = _lines.Length;

        /// <summary>One of them walked away.</summary>
        /// <param name="heard">The last line had been read by then.</param>
        public void BreakOff(bool heard = true)
        {
            if (Going && !heard && _next > 0) _next--;
            Going = false;
        }

        /// <summary>After the last line both go their way.</summary>
        public void Close() => Going = false;
    }
}
