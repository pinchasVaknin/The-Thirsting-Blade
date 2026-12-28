using System;

namespace Game.Core
{
    /// <summary>
    /// Bending down for something on the ground: down to it, the hand closes, a pull, up again with it, and it goes into the fold of the kimono.
    /// </summary>
    public sealed class Picking
    {
        public const float Length = 2.5f, Patience = 3f;
        /// <summary>Parts of the whole: the hand is there, it has the thing, the body is up again, the thing is put away.</summary>
        public const float Down = .30f, Has = .44f, Up = .74f, Away = .86f;

        private float _waited;
        private bool _has, _away;

        public bool Going { get; private set; }
        /// <summary>0..1 through the movement; 0 while he still walks up to it.</summary>
        public float Progress { get; private set; }
        /// <summary>The hand has closed round it.</summary>
        public event Action Taken;
        /// <summary>It is out of sight.</summary>
        public event Action PutAway;

        public void Begin()
        {
            if (Going) return;
            (Going, Progress, _waited, _has, _away) = (true, 0f, 0f, false, false);
        }

        /// <summary>How much of standing at ease is gone.</summary>
        public static float Weight(float progress) => Smooth(progress / Down) * (1f - Smooth((progress - Away) / (1f - Away)));

        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }

        /// <summary>Something more important came up. What the hand has is his.</summary>
        public void Leave()
        {
            if (Going && _has) Arrive(ref _away, PutAway);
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
            Progress = Math.Min(1f, Progress + dt / Length);
            if (Progress >= Has) Arrive(ref _has, Taken);
            if (Progress >= Away) Arrive(ref _away, PutAway);
            if (Progress >= 1f) Leave();
        }

        private static void Arrive(ref bool done, Action what)
        {
            if (done) return;
            done = true;
            what?.Invoke();
        }
    }
}
