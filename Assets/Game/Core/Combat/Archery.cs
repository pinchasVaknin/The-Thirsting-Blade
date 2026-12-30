using System;

namespace Game.Core
{
    /// <summary>
    /// One shot after the other: an arrow out of the quiver, onto the string, the bow drawn, held, let go. He holds it until the way is free, and lets it down when that takes too long.
    /// </summary>
    public sealed class Archery : IBowHands
    {
        public const float Takes = .75f, Nocks = .55f, Draws = 1.05f, Holds = .45f, Rests = .7f;
        /// <summary>Nobody holds a drawn bow longer.</summary>
        public const float Tires = 2.4f;
        private const float Round = Takes + Nocks + Draws + Holds;

        private float _time, _held, _rest;

        public Archery(int arrows) => Arrows = arrows;

        public int Arrows { get; private set; }
        /// <summary>The right hand has an arrow.</summary>
        public bool HasArrow => _rest <= 0f && _time > Takes * .55f;
        /// <summary>How far the hand is on its way to the quiver and back to the string: 0 at the string, 1 at the quiver.</summary>
        public float Reaches => _rest > 0f ? Smooth(1f - _rest / Rests * 1.6f) * (Arrows > 0 ? .35f : 0f) : _time < Takes ? .35f + .65f * Smooth(_time / (Takes * .5f)) - Smooth((_time - Takes * .55f) / (Takes * .45f)) : 0f;
        /// <summary>How far the bow is raised to the opponent.</summary>
        public float Raised => _rest > 0f ? 1f - Smooth(1f - _rest / Rests) : Smooth((_time - Takes) / (Nocks + Draws * .35f));
        /// <summary>How far the string is drawn.</summary>
        public float Drawn { get; private set; }
        public bool Aims => Drawn > .4f;

        /// <summary>The string is let go.</summary>
        public event Action Looses;
        /// <summary>The bow begins to bend: that is heard.</summary>
        public event Action Bends;

        /// <summary>Not now: the arrow goes back.</summary>
        public void Leave() => (_time, _held, _rest, Drawn) = (0f, 0f, 0f, 0f);

        /// <param name="free">Nobody of his own stands in the way, and he looks where he shoots.</param>
        public void Tick(float dt, bool free)
        {
            if (_rest > 0f)
            {
                Drawn = 0f;
                if ((_rest -= dt) <= 0f) _time = 0f;
                return;
            }
            if (Arrows <= 0) { Drawn = 0f; return; }
            float before = _time, begins = Takes + Nocks;
            _time = Math.Min(Round, _time + dt);
            if (before < begins && _time >= begins) Bends?.Invoke();
            Drawn = Smooth((_time - begins) / Draws);
            if (_time < Round) { _held = 0f; return; }
            if (free)
            {
                Arrows--;
                (_rest, _held, Drawn) = (Rests, 0f, 0f);
                Looses?.Invoke();
            }
            else if ((_held += dt) > Tires - Holds) (_time, _held) = (begins - .01f, 0f); // he lets it down and draws again
        }

        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }
    }

    /// <summary>The way of an arrow through the air. A little slower than a real one, so that a sword can meet it.</summary>
    public static class ArrowFlight
    {
        public const float Speed = 23f, Falls = 4f;

        /// <summary>So much faster upwards than straight at the mark it has to leave, to come down on it.</summary>
        public static float Lift(float distance) => .5f * Falls * distance / Speed;
    }
}
