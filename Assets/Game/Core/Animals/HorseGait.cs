using System;

namespace Game.Core
{
    public enum HorsePace { Stand, Walk, Trot, Gallop }

    /// <summary>
    /// When each hoof of a horse is on the ground. Walk: four beats, left hind, left fore, right hind, right fore. Trot: diagonal pairs. Gallop: hind legs, then
    /// front legs, then a moment in the air; slow it has three beats (canter), fast four. The phase follows the distance, so a hoof on the ground never slides.
    /// When the pace changes, every leg hurries or waits until it is in its new place: none leaps.
    /// </summary>
    public sealed class HorseGait
    {
        public const int HindLeft = 0, ForeLeft = 1, HindRight = 2, ForeRight = 3, Legs = 4;
        private const float Still = .05f;

        private readonly HorsePaces _paces;
        private readonly GaitStyle _style;
        private readonly float[] _at = new float[Legs];
        private float _trot, _gallop, _left, _leadGoal, _wishesOther;

        /// <param name="style">How this animal goes; a horse if nothing is said.</param>
        public HorseGait(HorsePaces paces, GaitStyle style = null) => (_paces, _style) = (paces, style ?? GaitStyle.Horse);

        public HorsePace Pace { get; private set; }
        /// <summary>0..1 through a stride; at 0 the left hind leg lands.</summary>
        public float Phase { get; private set; }
        /// <summary>The same for a gallop: at 0 the hind leg lands that begins it, the right one on the left lead.</summary>
        public float Bound => Wrap(Phase - .5f * Smooth(_left));
        /// <summary>Strides a second.</summary>
        public float Rate { get; private set; }
        /// <summary>Metres from one landing of a hoof to its next.</summary>
        public float Stride { get; private set; } = 1f;
        /// <summary>The part of a stride a hoof spends on the ground.</summary>
        public float Duty { get; private set; } = .62f;
        /// <summary>How much of the movement is trot and gallop; the rest is walk.</summary>
        public float Trotting => _trot * (1f - _gallop);
        public float Galloping => _gallop;
        /// <summary>-1 leads with the right legs, 1 with the left.</summary>
        public float Lead => _left * 2f - 1f;
        /// <summary>0 when the horse stands, 1 from a slow walk on.</summary>
        public float Moving { get; private set; }

        /// <summary>Where a leg is in its own round: it lands at 0 and leaves the ground at <see cref="Duty"/>.</summary>
        public float At(int leg) => _at[leg];
        public bool Down(int leg) => Pace == HorsePace.Stand || _at[leg] < Duty;
        /// <summary>0..1 through its time on the ground, or through the air.</summary>
        public float Share(int leg) => _at[leg] < Duty ? _at[leg] / Duty : (_at[leg] - Duty) / (1f - Duty);

        /// <summary>A leg that reaches no further leaves the ground at once, out of its turn; it waits in the air until it is in order again.</summary>
        public void Release(int leg) { if (_at[leg] < Duty) _at[leg] = Duty; }

        /// <param name="speed">Metres a second, not negative.</param>
        /// <param name="turn">Radians a second, positive to the right: in a gallop the inner legs lead.</param>
        /// <param name="untidy">The feet are not yet where they belong: it goes on stepping though it does not move.</param>
        public void Tick(float speed, float turn, bool untidy, float dt)
        {
            HorsePace was = Pace;
            Pace = speed < Still && !untidy ? HorsePace.Stand : _paces.For(speed, was);
            if (Pace == HorsePace.Stand) { Rate = 0f; Moving = Ease(Moving, 0f, 5f, dt); _trot = _gallop = 0f; return; }

            _trot = Go(_trot, Pace >= HorsePace.Trot ? 1f : 0f, dt / .45f);
            _gallop = Go(_gallop, Pace == HorsePace.Gallop ? 1f : 0f, dt / .5f);
            ChooseLead(turn, dt);
            Moving = Ease(Moving, Math.Min(1f, speed / 1.1f), 5f, dt);
            Stride = _style.Stride(speed, Smooth(_trot), Smooth(_gallop));
            Duty = _style.Duty(speed, Smooth(_trot), Smooth(_gallop));
            Rate = Math.Max(speed / Stride, _style.Slowest);
            if (was == HorsePace.Stand) Begin();
            Phase = Wrap(Phase + Rate * dt);
            // A leg that carries cannot wait: the ground takes it along. It waits in the air.
            for (int i = 0; i < Legs; i++)
            {
                float late = Wrap(Phase - Lands(i, speed) - _at[i] + .5f) - .5f;
                _at[i] = Wrap(_at[i] + Rate * dt * Clamp(1f + 2.6f * late, _at[i] < Duty ? 1f : .5f, 1.7f));
            }
        }

        /// <summary>When a leg lands within the stride.</summary>
        public float Lands(int leg, float speed)
        {
            float gallop = Smooth(_gallop);
            float slow = Mix(_style.WalkLands[leg], _style.TrotLands[leg], Smooth(_trot));
            if (gallop <= 0f) return slow;
            float fast = Clamp((speed - _style.StretchesFrom) / _style.StretchesOver, 0f, 1f), left = Smooth(_left);
            // On the other lead the same with left and right exchanged, half a stride later: so no leg has far to go from a trot or from the other lead.
            int mirrored = (leg + 2) % Legs;
            float right = Mix(_style.CanterLands[leg], _style.GallopLands[leg], fast), other = Mix(_style.CanterLands[mirrored], _style.GallopLands[mirrored], fast) + (leg < 2 ? -.5f : .5f);
            return Mix(slow, Mix(right, other, left), gallop);
        }

        private void ChooseLead(float turn, float dt)
        {
            float wish = turn < -.08f ? 1f : turn > .08f ? 0f : _leadGoal;
            // It changes legs in the middle of a gallop only when it goes on turning the other way.
            _wishesOther = wish != _leadGoal ? _wishesOther + dt : 0f;
            if (_gallop < .05f || _wishesOther > .5f) { _leadGoal = wish; _wishesOther = 0f; }
            if (_gallop < .05f) _left = _leadGoal; else _left = Go(_left, _leadGoal, dt / .6f);
        }

        /// <summary>From standing, the left hind leg goes first and all others still carry.</summary>
        private void Begin()
        {
            Phase = Duty - .03f;
            _at[HindLeft] = Phase;
            _at[ForeLeft] = Phase - _style.WalkLands[ForeLeft];
            _at[HindRight] = Phase - .5f;
            _at[ForeRight] = 0f; // it should be in the air by now, and catches up
        }

        internal static float Smooth(float t) => t * t * (3f - 2f * t);
        internal static float Mix(float a, float b, float t) => a + (b - a) * t;
        internal static float Clamp(float x, float low, float high) => x < low ? low : x > high ? high : x;
        internal static float Wrap(float x) => x - (float)Math.Floor(x);
        private static float Go(float from, float to, float step) => Math.Abs(to - from) <= step ? to : from + Math.Sign(to - from) * step;
        private static float Ease(float from, float to, float rate, float dt) => from + (to - from) * (1f - (float)Math.Exp(-rate * dt));
    }

    /// <summary>
    /// How an animal on four legs goes: when each leg lands within a stride (left hind, left fore, right hind, right fore), how long its strides are and how much of one a leg
    /// spends on the ground, each as a line over the speed: what it is at rest, what it gains with every metre a second, and between which numbers it stays.
    /// </summary>
    public sealed class GaitStyle
    {
        public readonly struct Line
        {
            private readonly float _base, _grows, _low, _high;
            public Line(float at0, float grows, float low = float.MinValue, float high = float.MaxValue) => (_base, _grows, _low, _high) = (at0, grows, low, high);
            public float At(float speed) => HorseGait.Clamp(_base + _grows * speed, _low, _high);
        }

        public float[] WalkLands, TrotLands, CanterLands, GallopLands;
        /// <summary>The fewest strides it takes: it sets off, stops and puts its feet in order with short steps, not slow ones, strides a second.</summary>
        public float Slowest;
        /// <summary>From which speed on, and over how many metres a second, the slow gallop becomes the stretched one.</summary>
        public float StretchesFrom, StretchesOver;
        public Line WalkStride, TrotStride, GallopStride, WalkDuty, TrotDuty, GallopDuty;

        /// <summary>Metres of a stride: it grows with the speed, and more than the number of strides does.</summary>
        public float Stride(float speed, float trot, float gallop) => HorseGait.Mix(HorseGait.Mix(WalkStride.At(speed), TrotStride.At(speed), trot), GallopStride.At(speed), gallop);
        public float Duty(float speed, float trot, float gallop) => HorseGait.Mix(HorseGait.Mix(WalkDuty.At(speed), TrotDuty.At(speed), trot), GallopDuty.At(speed), gallop);

        // On the right lead: the left hind leg begins, the right front leg is the last to leave the ground.
        public static readonly GaitStyle Horse = new GaitStyle
        {
            WalkLands = new[] { 0f, .25f, .5f, .75f }, TrotLands = new[] { 0f, .5f, .5f, 1f }, CanterLands = new[] { 0f, .31f, .28f, .56f }, GallopLands = new[] { 0f, .37f, .12f, .49f },
            Slowest = .92f, StretchesFrom = 5f, StretchesOver = 3.5f,
            WalkStride = new Line(.80f, .50f), TrotStride = new Line(1.25f, .33f), GallopStride = new Line(1.50f, .30f),
            WalkDuty = new Line(.66f, -.03f, .60f, .66f), TrotDuty = new Line(.52f, -.025f, .41f, .47f), GallopDuty = new Line(.445f, -.023f, .225f, .33f)
        };

        /// <summary>A wolf walks like a horse, trots on diagonal pairs as if on a wire, and gallops in a circle round its feet, twice in the air: stretched out and gathered.</summary>
        public static readonly GaitStyle Wolf = new GaitStyle
        {
            WalkLands = new[] { 0f, .23f, .5f, .73f }, TrotLands = new[] { 0f, .5f, .5f, 1f }, CanterLands = new[] { 0f, .44f, .16f, .34f }, GallopLands = new[] { 0f, .57f, .11f, .47f },
            Slowest = 1.15f, StretchesFrom = 5f, StretchesOver = 3f,
            WalkStride = new Line(.44f, .42f), TrotStride = new Line(.74f, .28f), GallopStride = new Line(1.15f, .245f),
            WalkDuty = new Line(.69f, -.05f, .58f, .68f), TrotDuty = new Line(.55f, -.035f, .38f, .48f), GallopDuty = new Line(.40f, -.022f, .185f, .31f)
        };

        /// <summary>A bear moves both legs of a side almost together, slowly as well as in its quick amble, and runs in a heavy, rocking gallop.</summary>
        public static readonly GaitStyle Bear = new GaitStyle
        {
            WalkLands = new[] { 0f, .17f, .5f, .67f }, TrotLands = new[] { 0f, .14f, .5f, .64f }, CanterLands = new[] { 0f, .38f, .17f, .53f }, GallopLands = new[] { 0f, .40f, .13f, .52f },
            Slowest = .82f, StretchesFrom = 4f, StretchesOver = 3f,
            WalkStride = new Line(.70f, .49f), TrotStride = new Line(1.0f, .36f), GallopStride = new Line(1.42f, .314f),
            WalkDuty = new Line(.71f, -.043f, .60f, .69f), TrotDuty = new Line(.62f, -.030f, .47f, .56f), GallopDuty = new Line(.44f, -.019f, .27f, .36f)
        };
    }

    /// <summary>How fast a horse goes in each pace, metres a second. The numbers are data, not a rule.</summary>
    [Serializable]
    public sealed class HorsePaces
    {
        public float walk = 1.6f, trot = 3.4f, gallop = 9f;
        /// <summary>The slowest trot and the slowest gallop. It falls back into the slower pace only a little below.</summary>
        public float trotFrom = 2.2f, gallopFrom = 4.7f;
        private const float Holds = .4f;

        public HorsePace For(float speed, HorsePace now)
        {
            if (speed > gallopFrom - (now == HorsePace.Gallop ? Holds : 0f)) return HorsePace.Gallop;
            return speed > trotFrom - (now >= HorsePace.Trot ? Holds : 0f) ? HorsePace.Trot : HorsePace.Walk;
        }

        public float Speed(HorsePace pace) => pace switch { HorsePace.Walk => walk, HorsePace.Trot => trot, HorsePace.Gallop => gallop, _ => 0f };
    }
}
