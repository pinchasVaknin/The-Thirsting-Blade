using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One line of a menu: something to do, or something to set with left and right.</summary>
    public sealed class Choice
    {
        public Choice(string name, Action does) => (Name, Does) = (name, does);

        public Choice(string name, Func<string> value, Action<int> turns)
        {
            (Name, Value, Turns) = (name, value, turns);
            Does = () => Turns(1);
        }

        public string Name { get; }
        public Action Does { get; }
        public Func<string> Value { get; }
        public Action<int> Turns { get; }
    }

    /// <summary>The pages of a menu, one lying on the other, and the line that is chosen on the uppermost.</summary>
    public sealed class Choices
    {
        private readonly Stack<(string title, IReadOnlyList<Choice> lines, int chosen)> _below = new Stack<(string, IReadOnlyList<Choice>, int)>();

        public string Title { get; private set; } = "";
        public IReadOnlyList<Choice> Lines { get; private set; } = Array.Empty<Choice>();
        public int Chosen { get; private set; }
        public bool Open => Lines.Count > 0;
        /// <summary>Counts up whenever another page lies on top.</summary>
        public int Page { get; private set; }

        public void Lay(string title, params Choice[] lines)
        {
            if (Open) _below.Push((Title, Lines, Chosen));
            (Title, Lines, Chosen) = (title, lines, 0);
            Page++;
        }

        /// <summary>Back to the page below. False when this was the last one, which stays.</summary>
        public bool Back()
        {
            if (_below.Count == 0) return false;
            (Title, Lines, Chosen) = _below.Pop();
            Page++;
            return true;
        }

        public void Close()
        {
            _below.Clear();
            (Title, Lines, Chosen) = ("", Array.Empty<Choice>(), 0);
            Page++;
        }

        /// <summary>Up or down, and round at the ends.</summary>
        public void Step(int by)
        {
            if (Open) Chosen = ((Chosen + by) % Lines.Count + Lines.Count) % Lines.Count;
        }

        public void Choose(int line)
        {
            if (line >= 0 && line < Lines.Count) Chosen = line;
        }

        public void Turn(int by) { if (Open) Lines[Chosen].Turns?.Invoke(by); }
        public void Do() { if (Open) Lines[Chosen].Does(); }
    }
}
