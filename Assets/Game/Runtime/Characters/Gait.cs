using UnityEngine;

namespace Game
{
    /// <summary>
    /// Walking and running, made from how people do it: a foot lands on its heel, rolls over the sole and leaves from the ball, while the hips
    /// sink, sway and turn with it. A foot on the ground stays where it is, because the phase follows the distance travelled.
    /// All places are seen from the body: x right, y up from the ground, z forward.
    /// </summary>
    public sealed class Gait
    {
        private const float HeelBehind = .045f; // from the ankle to the back of the heel

        private readonly float _ankle, _ball, _ballHeight, _size, _quick;
        private float _pace, _running;

        /// <param name="ankle">Height of the ankle over the sole.</param>
        /// <param name="ball">From the ankle forward to the joint of the toes, and that joint's height.</param>
        /// <param name="size">1 for a grown body. A small one takes shorter steps, and more of them; it runs at a speed at which others still walk.</param>
        public Gait(float ankle, float ball, float ballHeight, float size = 1f)
        {
            // All below is worked out for a body of full size.
            _ankle = ankle / size;
            _ball = ball / size;
            _ballHeight = ballHeight / size;
            _size = size;
            _quick = Mathf.Sqrt(size);
        }

        /// <summary>0..1 through a pair of steps; at 0 the left heel lands, at one half the right.</summary>
        public float Phase { get; private set; }
        /// <summary>0 standing still, 1 when the legs belong to the gait.</summary>
        public float Weight { get; private set; }
        /// <summary>0 walking, 1 running.</summary>
        public float Running => _running;
        /// <summary>1 when the left leg is furthest in front, -1 for the right. Arms and shoulders go against it.</summary>
        public float Swing => Mathf.Cos((Phase - .03f) * Mathf.PI * 2f) * Mathf.Clamp01(_pace / 1.2f);

        /// <summary>Metres from one landing of a foot to its next.</summary>
        private float Stride => _pace < 1.8f ? .55f + .68f * _pace : 1.774f + .43f * (_pace - 1.8f);
        /// <summary>The part of the round a foot spends on the ground; below one half both feet are in the air for a moment.</summary>
        private float Down => Mathf.Lerp(.62f, .36f, _running);

        /// <param name="speed">Metres a second along the way the hips face; negative goes backwards.</param>
        public void Tick(float speed, float dt)
        {
            float fast = Mathf.Abs(speed) / _quick; // legs swing like pendulums: the shorter, the quicker
            // From standing, the first step is one foot in the air over the other that stays.
            if (Weight <= 0f) Phase = speed < 0f ? .81f : .31f;
            // Legs take a moment longer than the body to start and to come to rest; the last step is still stepped, not slid.
            _pace = Mathf.Lerp(_pace, fast, 1f - Mathf.Exp((fast > _pace ? -16f : -8f) * dt));
            _running = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 3.6f, _pace));
            Weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, .5f, _pace));
            Phase = Mathf.Repeat(Phase + Mathf.Sign(speed) * Mathf.Max(fast, _pace * .8f) * _quick / (Stride * _size) * dt, 1f);
        }

        /// <summary>How far the hips are from where they are when standing: metres, and turned by yaw and roll in degrees.</summary>
        public Vector3 Hips(out float yaw, out float roll, out float tilt)
        {
            float round = Phase * Mathf.PI * 2f, size = Mathf.Clamp01(_pace / 1.4f);
            // Walking lifts the body over the standing leg; running drops it into that leg and throws it up again.
            float walk = -.026f - .017f * Mathf.Cos(2f * round - .5f), run = -.075f - .034f * Mathf.Cos(2f * round - 4f * Mathf.PI * .17f);
            float overLeg = Mathf.Cos(round - Mathf.PI * 2f * Mathf.Lerp(.31f, .18f, _running)); // 1 when all the weight is on the left
            yaw = Mathf.Lerp(5f, 8f, _running) * Mathf.Cos(round) * size;
            roll = Mathf.Lerp(3f, 4f, _running) * overLeg * size;
            tilt = Mathf.Lerp(1f, 9f, _running);
            return new Vector3(-Mathf.Lerp(.022f, .012f, _running) * overLeg * size, Mathf.Lerp(walk, run, _running) * Mathf.Lerp(.5f, 1f, size), 0f) * _size;
        }

        /// <summary>Where an ankle is, and how far its toes point down, in degrees.</summary>
        public Vector3 Foot(int foot, out float pitch)
        {
            float at = Mathf.Repeat(Phase + (foot == 0 ? 0f : .5f), 1f), down = Down;
            Vector3 place;
            if (at < down) place = OnGround(at / down, out pitch);
            else
            {
                // Through the air on a curve that leaves and lands with the speed of the ground, so the foot never jerks.
                float s = (at - down) / (1f - down), share = (1f - down) / down;
                const float step = .01f;
                Vector3 from = OnGround(1f, out float pitchFrom), to = OnGround(0f, out float pitchTo);
                Vector3 leave = (from - OnGround(1f - step, out float before)) / step * share, land = (OnGround(step, out float after) - to) / step * share;
                // A walking foot swings out and is set down; reaching past the landing and pulling back would snap the knee straight.
                land *= Mathf.Lerp(.45f, 1f, _running);
                place = Curve(from, leave, to, land, s);
                pitch = Curve(new Vector3(pitchFrom, 0f), new Vector3((pitchFrom - before) / step * share * .4f, 0f), new Vector3(pitchTo, 0f), new Vector3((after - pitchTo) / step * share * .3f, 0f), s).x;
                float early = Mathf.Pow(s, .8f), bump = 16f * early * early * (1f - early) * (1f - early);
                place.y += Mathf.Lerp(.035f, .27f, _running) * Mathf.Clamp01(_pace / 1.2f) * bump;
            }
            place.x = (foot == 0 ? -1f : 1f) * Mathf.Lerp(.075f, .045f, _running);
            return place * _size;
        }

        /// <summary>The ankle of a foot that carries weight, from landing (0) to leaving (1): first over the heel, then flat, then over the ball.</summary>
        private Vector3 OnGround(float t, out float pitch)
        {
            float size = Mathf.Clamp01(_pace / 1.4f), length = Stride * Down, front = length * Mathf.Lerp(.47f, .36f, _running);
            float toesUp = Mathf.Lerp(17f, 5f, _running) * size, heelUp = Mathf.Lerp(48f, 52f, _running) * size;
            float land = Mathf.Clamp01(t / .16f), leave = Mathf.InverseLerp(Mathf.Lerp(.50f, .42f, _running), 1f, t);
            float falling = toesUp * (1f - land) * (1f - land), rising = heelUp * leave * leave;
            pitch = rising - falling;
            float flat = front - length * t; // where the ankle would be with the sole on the ground
            if (falling > rising)
            {
                float a = falling * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                return new Vector3(0f, _ankle * cos + HeelBehind * sin, flat - HeelBehind + HeelBehind * cos - _ankle * sin);
            }
            float up = rising * Mathf.Deg2Rad, height = _ankle - _ballHeight;
            return new Vector3(0f, _ballHeight + height * Mathf.Cos(up) + _ball * Mathf.Sin(up), flat + _ball - _ball * Mathf.Cos(up) + height * Mathf.Sin(up));
        }

        private static Vector3 Curve(Vector3 a, Vector3 fromA, Vector3 b, Vector3 toB, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + fromA * (t3 - 2f * t2 + t) + b * (3f * t2 - 2f * t3) + toB * (t3 - t2);
        }
    }
}
