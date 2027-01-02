using System;

namespace Game.Core
{
    /// <summary>
    /// Something done with the hands from beginning to end: it waits until he stands right, runs its course, and says when its moments come.
    /// Once the first moment has come it cannot be undone: broken off after it, all the others come at once.
    /// </summary>
    public abstract class Handwork
    {
        public const float Patience = 3f;

        private readonly float _length;
        private readonly float[] _moments;
        private float _waited;
        private int _come;

        protected Handwork(float length, params float[] moments) => (_length, _moments) = (length, moments);

        public bool Going { get; private set; }
        /// <summary>0..1 through the movement; 0 while he still walks up to it.</summary>
        public float Progress { get; private set; }

        /// <summary>So far it goes for now: something may have to be waited for in the middle.</summary>
        protected virtual float Stops => 1f;
        /// <summary>So many times as fast as usual.</summary>
        protected virtual float Pace => 1f;
        /// <summary>From here on the second half, from the place in it that looks the same: for what ends as it began.</summary>
        protected void TurnsRound() { if (Going && Progress > 0f) Progress = Math.Max(Progress, 1f - Progress); else Leave(); }

        /// <summary>One of the moments has come, counted from 0.</summary>
        protected abstract void Comes(int moment);

        public void Begin()
        {
            if (Going) return;
            (Going, Progress, _waited, _come) = (true, 0f, 0f, 0);
        }

        /// <summary>Nothing of it has happened yet, and it is of a kind that may be left again (the right button).</summary>
        public bool MayRegret => Going && Regrets && _come == 0;
        protected virtual bool Regrets => false;

        /// <summary>Something more important came up, or it is done.</summary>
        public void Leave()
        {
            if (!Going) return;
            while (_come > 0 && _come < _moments.Length) Comes(_come++);
            (Going, Progress) = (false, 0f);
        }

        /// <summary>All that is left of it is done at once: nobody wants to watch any longer.</summary>
        public void Finish()
        {
            if (!Going) return;
            while (_come < _moments.Length) Comes(_come++);
            (Going, Progress) = (false, 0f);
        }

        /// <param name="ready">Stands before it, turned to it, both hands free.</param>
        public void Tick(float dt, bool ready)
        {
            if (!Going) return;
            if (Progress <= 0f && !ready)
            {
                if ((_waited += dt) > Patience) Leave(); // something is in the way
                return;
            }
            Progress = Math.Min(Math.Max(Progress, Stops), Progress + dt * Pace / _length);
            while (_come < _moments.Length && Progress >= _moments[_come]) Comes(_come++);
            if (Progress >= 1f) Leave();
        }

        protected static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }
        protected static float Smooth(float from, float to, float t) => Smooth((t - from) / (to - from));
    }
}
