using System;

namespace Game.Core
{
    /// <summary>What the hands of an archer are doing.</summary>
    public interface IBowHands
    {
        bool HasArrow { get; }
        /// <summary>How far the hand is on its way to the quiver and back to the string: 0 at the string, 1 at the quiver.</summary>
        float Reaches { get; }
        /// <summary>How far the bow is raised to what he aims at.</summary>
        float Raised { get; }
        /// <summary>How far the string is drawn.</summary>
        float Drawn { get; }
    }

    /// <summary>
    /// Ren shoots: the button kept down lays an arrow on the string and draws, and he holds it as long as he likes; let go, it flies, and the further it was drawn the harder it hits.
    /// A short click is a quick, weak shot. The other button lets the bow down, and the arrow stays his. The times and shares are those of Skyrim, as the user asked.
    /// </summary>
    public sealed class Drawing : IBowHands
    {
        /// <summary>Seconds: an arrow out of the quiver onto the string; the string drawn fully; after a shot.</summary>
        public const float Nocks = .72f, Draws = .75f, Rests = .4f;
        /// <summary>The part of the draw before which an arrow only drops off the string: a quick shot.</summary>
        public const float Quick = .2f;
        /// <summary>What a quick shot is worth, and one let go as soon as he really draws; full is 1.</summary>
        public const float QuickPower = .35f, LeastPower = .5f;
        /// <summary>He does not stand there with a raised bow for ever, and puts the arrow back later still.</summary>
        public const float Lowers = 1.6f, PutsBack = 6f;
        private const float LetsDown = .35f, Raises = .3f;

        private float _nock, _draw, _rest, _idle = 99f, _raised;
        private bool _wants, _spent;

        public bool HasArrow => _nock > Nocks * .5f;
        public bool Nocked => _nock >= Nocks;
        public float Reaches
        {
            get
            {
                if (_nock <= 0f || Nocked) return 0f;
                float t = _nock / Nocks;
                return t < .5f ? Smooth(t * 2f) : 1f - Smooth((t - .5f) * 2f);
            }
        }
        public float Raised => Smooth(_raised);
        public float Drawn => Smooth(_draw);
        /// <summary>He is at it: he looks where he shoots, and goes slowly.</summary>
        public bool Aims => _wants || _draw > 0f || _rest > 0f || _raised > .02f || _nock > 0f && !Nocked;
        /// <summary>What it would be worth if he let go now.</summary>
        public float Power => PowerOf(_draw);

        public event Action<float> Looses;
        public event Action Bends, LetDown;

        public static float PowerOf(float draw) => draw < Quick ? QuickPower : LeastPower + (1f - LeastPower) * Math.Min(1f, (draw - Quick) / (1f - Quick));

        /// <summary>He was struck, or does something else: the string goes back.</summary>
        public void Leave()
        {
            if (_wants && _draw > 0f) LetDown?.Invoke();
            (_wants, _spent) = (false, true);
        }

        /// <param name="holds">The button is down.</param>
        /// <param name="lets">He lets the bow down.</param>
        /// <param name="free">He may shoot there.</param>
        public void Tick(float dt, bool holds, bool lets, int arrows, bool free = true)
        {
            if (!holds) _spent = false;
            if (lets && _wants) { _wants = false; _spent = holds; if (_draw > 0f) LetDown?.Invoke(); }
            _rest = Math.Max(0f, _rest - dt);
            if (holds && !_spent && _rest <= 0f && arrows > 0) _wants = true;
            _idle = _wants ? 0f : _idle + dt;
            _raised = Clamp(_raised + ((_wants && _nock > Nocks * .5f || _draw > 0f || _rest > 0f || Nocked && _idle < Lowers) ? dt : -dt) / Raises);
            if (!_wants)
            {
                _draw = Clamp(_draw - dt / LetsDown);
                if (!Nocked || _idle > PutsBack) _nock = Math.Max(0f, _nock - dt * 2f);
                return;
            }
            if (!Nocked) { _nock = Math.Min(Nocks, _nock + dt); return; }
            float before = _draw;
            _draw = Clamp(_draw + dt / Draws);
            if (before <= 0f) Bends?.Invoke();
            if (holds || _draw < Quick * .8f) return;
            _wants = false;
            if (!free) { LetDown?.Invoke(); return; }
            float power = Power;
            (_nock, _draw, _rest) = (0f, 0f, Rests);
            Looses?.Invoke(power);
        }

        private static float Clamp(float t) => Math.Max(0f, Math.Min(1f, t));
        private static float Smooth(float t) { t = Clamp(t); return t * t * (3f - 2f * t); }
    }

    /// <summary>How the arrows of Ren fly and what they do. Faster than those of the bandits, whose arrows a sword has to be able to meet.</summary>
    public static class RenShot
    {
        public const float Slowest = 17f, Fastest = 44f, Falls = 4.5f, Damage = 34f;
        /// <summary>It leaves the bow a little above where he looks: near by it lands on the point he aims at, far away he has to aim higher.</summary>
        public const float Tilt = .9f;

        public static float Speed(float power) => Slowest + (Fastest - Slowest) * power;
        public static float Hurts(float power) => Damage * power;

        /// <summary>So far above or below the line of his eye it is after so many metres.</summary>
        public static float Off(float metres, float power)
        {
            float t = metres / Speed(power);
            return metres * (float)Math.Tan(Tilt * Math.PI / 180.0) - .5f * Falls * t * t;
        }
    }
}
