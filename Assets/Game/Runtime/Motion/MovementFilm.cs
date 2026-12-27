using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>One movement of one body, frame by frame, with everything needed to lay corrections over it. The body stays where it started.</summary>
    public sealed class MovementFilm
    {
        private struct Sample
        {
            public float Frame;
            public Vector3 Root, SwordAt;
            public Quaternion SwordTurn;
            public Vector2 Holding;
            public Vector3[] Places;
            public Quaternion[] Turns;
        }

        private readonly Transform _root, _sword;
        private readonly Transform[] _joints;
        private readonly List<Sample> _samples = new List<Sample>();
        private readonly bool _loops;
        private Vector3 _start;

        public MovementFilm(Transform root, Transform sword, bool loops)
        {
            _root = root;
            _sword = sword;
            _loops = loops;
            _joints = System.Array.FindAll(root.GetComponentsInChildren<Transform>(true), t => t != root && !t.IsChildOf(sword));
        }

        /// <summary>Original frames, sixty a second.</summary>
        public float Length { get; set; }
        public int Count => _samples.Count;

        public void Add(float frame, Vector2 holding)
        {
            if (_samples.Count == 0) _start = _root.position;
            Quaternion inverse = Quaternion.Inverse(_root.rotation);
            _samples.Add(new Sample
            {
                Frame = frame, Holding = holding, Root = _loops ? Vector3.zero : inverse * (_root.position - _start),
                SwordAt = inverse * (_sword.position - _root.position), SwordTurn = inverse * _sword.rotation,
                Places = System.Array.ConvertAll(_joints, t => t.localPosition), Turns = System.Array.ConvertAll(_joints, t => t.localRotation)
            });
        }

        /// <summary>A loop is filmed in rounds, 0..1; this turns them into frames.</summary>
        public void Stretch(float frames)
        {
            for (int i = 0; i < _samples.Count; i++) { Sample s = _samples[i]; s.Frame *= frames; _samples[i] = s; }
        }

        /// <summary>
        /// The last frame added is the first of the next round, and never quite the same as the first of this one.
        /// The difference is spread over the whole round, so that the loop closes without a jump.
        /// </summary>
        public void Close()
        {
            int count = _samples.Count - 1;
            if (count < 2) return;
            Sample first = _samples[0], next = _samples[count];
            _samples.RemoveAt(count);
            for (int i = 0; i < count; i++)
            {
                Sample s = _samples[i];
                float share = i / (float)count;
                s.SwordAt += (first.SwordAt - next.SwordAt) * share;
                s.SwordTurn = s.SwordTurn * Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(next.SwordTurn) * first.SwordTurn, share);
                for (int j = 0; j < _joints.Length; j++)
                {
                    s.Places[j] += (first.Places[j] - next.Places[j]) * share;
                    s.Turns[j] = s.Turns[j] * Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(next.Turns[j]) * first.Turns[j], share);
                }
            }
        }

        /// <summary>The recorded frame at this place in the list, as it was, or on its way to the next.</summary>
        public Vector2 ShowSample(int i, float between = 0f) => Show(_samples[i], _samples[i + 1 < _samples.Count ? i + 1 : _loops ? 0 : i], between);

        /// <summary>The movement at any moment; between two recorded frames it is mixed from both. Returns how the hands hold the sword.</summary>
        public Vector2 Show(float frame)
        {
            int i = _samples.Count - 1;
            while (i > 0 && _samples[i].Frame > frame) i--;
            Sample a = _samples[i], b = i + 1 < _samples.Count ? _samples[i + 1] : _loops ? _samples[0] : a;
            float to = i + 1 < _samples.Count || !_loops ? b.Frame : b.Frame + Length;
            return Show(a, b, to > a.Frame ? Mathf.Clamp01((frame - a.Frame) / (to - a.Frame)) : 0f);
        }

        private Vector2 Show(in Sample a, in Sample b, float t)
        {
            _root.SetPositionAndRotation(Vector3.Lerp(a.Root, b.Root, t), Quaternion.identity);
            for (int i = 0; i < _joints.Length; i++)
                _joints[i].SetLocalPositionAndRotation(Vector3.Lerp(a.Places[i], b.Places[i], t), Quaternion.Slerp(a.Turns[i], b.Turns[i], t));
            _sword.SetPositionAndRotation(_root.position + Vector3.Lerp(a.SwordAt, b.SwordAt, t), Quaternion.Slerp(a.SwordTurn, b.SwordTurn, t));
            return Vector2.Lerp(a.Holding, b.Holding, t);
        }
    }
}
