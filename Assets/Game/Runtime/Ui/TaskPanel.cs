using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>What there is to do, small at the top left. What is done is struck through, fades, and only then the next comes.</summary>
    public sealed class TaskPanel
    {
        private const float Strikes = .45f, Leaves = 1.9f, Fades = 2.6f, High = 74f, Left = 40f, Top = -34f;

        private sealed class Row
        {
            public Text Words, Where;
            public Image Strike;
            public Task Task;
            /// <summary>Seconds since it was done; below zero while it is still to do.</summary>
            public float Done;
            public float Shown, At;
        }

        private readonly Row[] _rows = new Row[2];
        private readonly List<Task> _tasks = new List<Task>(2);
        private float _seen;

        public TaskPanel(Hud hud)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                var row = new Row
                {
                    Words = hud.Label("", 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(760f, 40f)),
                    Where = hud.Label("", 20, TextAnchor.UpperLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(760f, 30f)),
                    Strike = Hud.Picture(hud.transform, null, new Vector2(0f, 2f))
                };
                row.Strike.rectTransform.anchorMin = row.Strike.rectTransform.anchorMax = new Vector2(0f, 1f);
                row.Strike.rectTransform.pivot = new Vector2(0f, .5f);
                _rows[i] = row;
                Paint(row);
            }
        }

        /// <summary>What there is to do from now on. The list is copied.</summary>
        public void Set(List<Task> tasks)
        {
            _tasks.Clear();
            foreach (Task task in tasks) _tasks.Add(task);
        }

        /// <param name="hidden">People talk, swords are drawn: it waits.</param>
        public void Tick(float dt, bool hidden)
        {
            _seen = Mathf.MoveTowards(_seen, hidden ? 0f : 1f, dt * 2.5f);
            bool leaving = false;
            foreach (Row row in _rows)
            {
                if (row.Task == null) continue;
                Task now = Find(row.Task.Name);
                if (now == null && row.Done < 0f) (row.Done, row.Words.text) = (0f, row.Task.Done);
                if (now != null && now != row.Task) Write(row, now); // a step further on
                if (row.Done >= 0f && _seen >= 1f) row.Done += dt;
                if (row.Done > Fades) row.Task = null;
                leaving |= row.Done >= 0f && row.Task != null;
            }
            if (!leaving) foreach (Task task in _tasks) if (!Stands(task.Name)) Begin(task);
            foreach (Row row in _rows)
            {
                if (row.Task != null && row.Done < 0f) row.Shown = Mathf.MoveTowards(row.Shown, 1f, _seen >= 1f ? dt * 1.4f : 0f);
                float goal = leaving ? row.At : Place(row) * High;
                row.At = Mathf.MoveTowards(row.At, goal, dt * 160f);
                Paint(row);
            }
        }

        private Task Find(string name)
        {
            foreach (Task task in _tasks) if (task.Name == name) return task;
            return null;
        }

        private bool Stands(string name)
        {
            foreach (Row row in _rows) if (row.Task != null && row.Task.Name == name) return true;
            return false;
        }

        private int Place(Row row)
        {
            for (int i = 0; row.Task != null && i < _tasks.Count; i++) if (_tasks[i].Name == row.Task.Name) return i;
            return 0;
        }

        private void Begin(Task task)
        {
            foreach (Row row in _rows)
            {
                if (row.Task != null) continue;
                Write(row, task);
                (row.Done, row.Shown) = (-1f, 0f);
                row.At = Place(row) * High;
                return;
            }
        }

        private static void Write(Row row, Task task) => (row.Task, row.Words.text, row.Where.text) = (task, task.Words, task.Where);

        private void Paint(Row row)
        {
            float alpha = row.Task == null ? 0f : _seen * row.Shown * Mathf.InverseLerp(Fades, Leaves, row.Done);
            bool on = alpha > .002f;
            if (row.Words.enabled != on) row.Words.enabled = row.Where.enabled = on;
            row.Strike.enabled = on && row.Done > 0f;
            if (!on) return;
            float quiet = row.Done >= 0f ? .6f : 1f;
            row.Words.color = new Color(1f, .98f, .93f, .92f * alpha * quiet);
            row.Where.color = new Color(.96f, .84f, .64f, .85f * alpha * quiet);
            row.Words.rectTransform.anchoredPosition = new Vector2(Left, Top - row.At);
            row.Where.rectTransform.anchoredPosition = new Vector2(Left, Top - 37f - row.At);
            if (!row.Strike.enabled) return;
            row.Strike.color = new Color(1f, .98f, .93f, .85f * alpha);
            row.Strike.rectTransform.anchoredPosition = new Vector2(Left - 4f, Top - 18f - row.At);
            row.Strike.rectTransform.sizeDelta = new Vector2((row.Words.preferredWidth + 8f) * Mathf.SmoothStep(0f, 1f, row.Done / Strikes), 2f);
        }
    }
}
