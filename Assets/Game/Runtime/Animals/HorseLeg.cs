using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What a leg has to know about the way the horse goes.</summary>
    internal struct HorseCourseAhead
    {
        public Vector3 At;
        public float Yaw, Speed, Gain, Turn, Slow, Moment;

        /// <summary>Where the horse will be after so many seconds.</summary>
        public Vector3 After(float seconds, out Quaternion facing)
        {
            float going = Gain < 0f ? Mathf.Min(seconds, Speed / -Gain) : seconds;
            float far = Speed * going + .5f * Gain * going * (Gain > 0f ? Mathf.Min(going, .9f) : going), turned = Turn * seconds * Mathf.Rad2Deg;
            facing = Quaternion.Euler(0f, Yaw + turned, 0f);
            return At + Quaternion.Euler(0f, Yaw + turned * .5f, 0f) * Vector3.forward * far;
        }
    }

    /// <summary>
    /// One leg of a horse. On the ground its hoof stays at one spot of the world, whatever the body does, and at the end rolls over the toe; then it swings to the spot from which
    /// it will carry the body next. The joints above follow: in front the knee locks and shoulder and elbow give, behind stifle and hock fold together, as sinews make them do.
    /// Angles are degrees from how the horse stands, positive swings the lower end ahead.
    /// </summary>
    internal sealed class HorseLeg
    {
        private const float MostHeel = 58f, Sole = .152f, Straight = 166f, OpensBy = 480f; // the angle of the elbow at its widest, and degrees a second it opens when the hoof has left the ground

        public readonly bool Fore;
        private readonly int _index;
        private readonly Transform[] _bones;
        private readonly Quaternion[] _rest;
        private readonly Vector2[] _lie; // the bones from the top joint down to the fetlock: ahead, up
        private readonly Vector3 _toe, _hoof, _pastern;
        private readonly float _across, _restAngle;
        private readonly Vector3 _neutral, _toePoint, _heelPoint;

        private Vector3 _spot, _from, _left, _aim, _normal = Vector3.up, _normalFrom, _normalAim;
        private float _yaw, _yawFrom, _began, _heelFrom, _heelSpeed;
        private float _heelWas, _rises; // where the heel was a moment ago, and how fast it rises: degrees a stride
        private float _open = Straight; // the angle of the elbow now
        private float _sinks, _sinksFrom; // how far the fetlock is down under the weight, degrees
        private bool _waits;
        private HorseCourseAhead _way;

        public bool InAir { get; private set; }
        /// <summary>0..1: a hind leg that rests on its toe.</summary>
        public float Rests;
        /// <summary>0..1: somebody holds the leg up, the sole turned up behind.</summary>
        public float Held;
        private const float HeldHigh = .30f, HeldBack = .20f, HeldTurned = 104f;
        /// <summary>How far the hoof is from where it should be because the leg is too short, metres.</summary>
        public float Short { get; private set; }
        /// <summary>The heel over the ground, degrees.</summary>
        public float Heel { get; private set; }
        /// <summary>For tests and measuring: blade, shoulder, elbow, knee, fetlock, hoof; or hip, stifle, hock, fetlock, hoof. Positive folds.</summary>
        public readonly float[] Angles;
        public Transform Hoof => _bones[_bones.Length - 1];
        /// <summary>The two ends of the sole, where they really are.</summary>
        public Vector3 Toe => Hoof.TransformPoint(_toePoint);
        public Vector3 HeelPoint => Hoof.TransformPoint(_heelPoint);

        public HorseLeg(int index, bool fore, Transform root, Transform[] bones)
        {
            (_index, Fore, _bones) = (index, fore, bones);
            int n = bones.Length;
            _rest = new Quaternion[n];
            var at = new Vector3[n];
            for (int i = 0; i < n; i++) { at[i] = root.InverseTransformPoint(bones[i].position); _rest[i] = Quaternion.Inverse(root.rotation) * bones[i].rotation; }
            _lie = new Vector2[n - 2];
            for (int i = 0; i < n - 2; i++) _lie[i] = new Vector2(at[i + 1].z - at[i].z, at[i + 1].y - at[i].y);
            _hoof = at[n - 1];
            _pastern = at[n - 2] - _hoof;
            _across = at[n - 2].x - at[0].x;
            _toe = new Vector3(0f, -_hoof.y, .082f);
            _neutral = _hoof + _toe;
            _toePoint = Hoof.InverseTransformPoint(root.TransformPoint(_neutral));
            _heelPoint = Hoof.InverseTransformPoint(root.TransformPoint(_neutral + Vector3.back * Sole));
            Vector3 down = at[n - 2] - at[0];
            _restAngle = Angle(new Vector2(down.z, down.y));
            Angles = new float[n];
        }

        /// <summary>Where the toe belongs under the standing body; in motion a little ahead, and the faster the nearer to one line.</summary>
        private Vector3 Neutral(HorseGait gait)
        {
            float quick = Mathf.Clamp01(gait.Trotting + gait.Galloping), narrow = Mathf.Lerp(Mathf.Lerp(1f, .80f, gait.Moving), Mathf.Lerp(.66f, .52f, gait.Galloping), quick);
            return new Vector3(_neutral.x * narrow, 0f, _neutral.z + (Fore ? .05f : .06f) * gait.Moving);
        }

        /// <summary>Puts the leg where the gait has it, without a way there: at the beginning, and when a horse that nobody saw is seen again.</summary>
        public void Set(in HorseCourseAhead way, HorseGait gait)
        {
            bool stands = gait.Pace == HorsePace.Stand;
            InAir = !gait.Down(_index);
            float into = stands || InAir ? 0f : (gait.Share(_index) - .5f) * gait.Duty / gait.Rate;
            Vector3 at = way.At + Quaternion.Euler(0f, way.Yaw, 0f) * (Neutral(gait) + Vector3.back * (into * way.Speed));
            HorseGround.At(at, out _spot, out _normal);
            (_from, _aim, _normalFrom, _normalAim) = (_spot, _spot, _normal, _normal);
            _yaw = _yawFrom = way.Yaw;
            _began = Heel = _heelFrom = _heelSpeed = _heelWas = _rises = _sinks = _sinksFrom = 0f;
            _waits = false;
        }

        /// <summary>How far the toe is from where it belongs when the horse stands.</summary>
        public float Untidy(in HorseCourseAhead way, HorseGait gait)
        {
            Vector3 off = _spot - (way.At + Quaternion.Euler(0f, way.Yaw, 0f) * Neutral(gait));
            return InAir ? 1f : new Vector2(off.x, off.z).magnitude;
        }

        /// <summary>Decides where the hoof is now.</summary>
        public void Step(in HorseCourseAhead way, HorseGait gait)
        {
            _way = way;
            _rises = way.Moment > 0f && gait.Rate > 0f ? Mathf.Max(0f, Heel - _heelWas) / (gait.Rate * way.Moment) : 0f;
            _heelWas = Heel;
            bool swings = !gait.Down(_index);
            float share = gait.Share(_index);
            if (!swings) _waits = false;
            if (InAir && !swings)
            {
                InAir = false;
                _yaw = way.Yaw;
                HorseGround.At(new Vector3(_spot.x, way.At.y, _spot.z), out _spot, out _normal);
            }
            else if (!InAir && swings && !_waits)
            {
                if (way.Speed < .12f && Untidy(way, gait) < .045f) _waits = true; // it stands well already
                else Lift(way, gait, share);
            }
            float trot = gait.Trotting, gallop = gait.Galloping, walk = Mathf.Max(0f, 1f - trot - gallop), size = Mathf.Lerp(.55f, 1f, gait.Moving);
            float leaves = (36f * walk + 40f * trot + 46f * gallop) * gait.Moving;
            if (!InAir)
            {
                float rolls = Mathf.Lerp(.70f, .45f, gallop); // when the heel begins to rise
                float late = _waits || gait.Pace == HorsePace.Stand ? 0f : Mathf.InverseLerp(rolls, 1f, share);
                Heel = Mathf.Max(leaves * late * late, Rests * 36f);
                _heelSpeed = 2f * leaves * late / ((1f - rolls) * gait.Duty);
                return;
            }
            float left = (1f - share) * (1f - gait.Duty) / gait.Rate;
            Vector3 landsAt = way.After(left, out Quaternion landing), then = way.After(left + gait.Duty * .49f / gait.Rate, out Quaternion facing), goal = then + facing * Neutral(gait);
            goal.y = way.At.y;
            HorseGround.At(goal, out _aim, out _normalAim);

            float s = Mathf.InverseLerp(_began, 1f, share), eased = s * s * (3f - 2f * s);
            // Seen from the body it leaves and lands with the speed of the ground, so on the ground it is at rest; and a leg that has to wait in the air is not left behind.
            Vector3 to = Quaternion.Inverse(landing) * (goal - landsAt), ground = Vector3.back * (way.Speed * (1f - _began) * (1f - gait.Duty) / gait.Rate);
            Vector3 along = new Vector3(Curve(_left.x, ground.x, to.x, ground.x, s), 0f, Curve(_left.z, ground.z, to.z, ground.z, s));
            float off = along.z - Neutral(gait).z;
            along.z += Mathf.Sign(off) * Bounded(Mathf.Abs(off)) - off;
            _spot = way.At + Quaternion.Euler(0f, way.Yaw, 0f) * along;
            _spot.y = Mathf.Lerp(_from.y, _aim.y, eased);
            // Over what lies between: a hoof is lifted over a hump, not drawn through it.
            HorseGround.At(new Vector3(_spot.x, way.At.y, _spot.z), out Vector3 below, out _);
            _spot.y = Mathf.Max(_spot.y, below.y);
            float high = Fore ? .10f * walk + .20f * trot + .33f * gallop : .075f * walk + .15f * trot + .25f * gallop, early = Mathf.Pow(s, .8f), bump = 16f * early * early * (1f - early) * (1f - early);
            _spot.y += high * size * bump;
            _normal = Vector3.Slerp(_normalFrom, _normalAim, eased);
            _yaw = Mathf.LerpAngle(_yawFrom, way.Yaw, eased);
            float most = (Fore ? 58f * walk + 84f * trot + 100f * gallop : 46f * walk + 62f * trot + 70f * gallop) * size;
            const float top = .34f, lands = .90f;
            if (s < top) Heel = Curve(_heelFrom, Mathf.Min(_heelSpeed * top * (1f - gait.Duty), 3f * Mathf.Max(0f, most - _heelFrom)), most, 0f, s / top);
            else if (s < lands) Heel = Mathf.SmoothStep(most, -4f * size, (s - top) / (lands - top));
            else Heel = Mathf.SmoothStep(-4f * size, 0f, (s - lands) / (1f - lands));
            if (Heel < 0f) _spot.y += Sole * Mathf.Sin(-Heel * Mathf.Deg2Rad); // it comes down heel first
        }

        private void Lift(in HorseCourseAhead way, HorseGait gait, float share)
        {
            InAir = true;
            (_from, _normalFrom, _yawFrom, _heelFrom, _sinksFrom) = (_spot, _normal, _yaw, Heel, _sinks);
            _heelSpeed = Mathf.Max(_heelSpeed, _rises); // a leg that was stretched out has lifted it faster than others do
            _left = Quaternion.Euler(0f, -way.Yaw, 0f) * (_spot - way.At);
            // It left the ground between two pictures, and has been on its way since then.
            _began = share < .25f ? 0f : share;
            _left.z += way.Speed * (share - _began) * (1f - gait.Duty) / gait.Rate;
        }

        /// <summary>A leg in the air swings only so far ahead and back; near the end it slows down.</summary>
        private static float Bounded(float far) => far < .54f ? far : .54f + .20f * (float)System.Math.Tanh((far - .54f) / .20f);

        /// <summary>Bends the joints so that the hoof is where it was decided to be.</summary>
        /// <param name="frame">How the part of the body that carries the leg is turned.</param>
        public void Pose(Quaternion frame, HorseGait gait)
        {
            float trot = gait.Trotting, gallop = gait.Galloping, walk = Mathf.Max(0f, 1f - trot - gallop), share = gait.Share(_index), folds = 0f, sinks = 0f;
            if (InAir)
            {
                float s = Mathf.InverseLerp(_began, 1f, share), early = Mathf.Pow(s, .72f);
                folds = 16f * early * early * (1f - early) * (1f - early) * Mathf.Lerp(.5f, 1f, gait.Moving) * (Fore ? 52f * walk + 80f * trot + 100f * gallop : 4f * walk + 10f * trot + 16f * gallop);
                float rises = Mathf.Clamp01(1f - s / .4f); // a leg let go early was still under the weight
                sinks = _sinksFrom * rises * rises * (3f - 2f * rises);
            }
            else if (gait.Pace != HorsePace.Stand && !_waits)
            {
                float carries = Mathf.Sin(share * Mathf.PI);
                sinks = carries * carries * gait.Moving * (7f * walk + 16f * trot + 23f * gallop);
            }
            _sinks = sinks;
            Vector3 spot = _spot;
            Quaternion ground = Quaternion.FromToRotation(Vector3.up, _normal) * Quaternion.Euler(0f, _yaw, 0f), back = Quaternion.Inverse(frame);
            Vector3 top = _bones[0].position;
            Vector3 Fetlock(float lifted) => back * (spot + ground * (Quaternion.AngleAxis(lifted, Vector3.right) * -_toe + Turned(Below(lifted, sinks)) * _pastern) - top);
            float heel = Heel;
            if (Held > 0f) { spot += ground * new Vector3(0f, HeldHigh + .12f * Mathf.Sin(Held * Mathf.PI), -HeldBack) * Held; heel = Mathf.Lerp(heel, HeldTurned, Held); }
            Vector3 to = Fetlock(heel);
            float missing = Missing(to);
            if (missing > 0f && !InAir && (share > .22f || Rests > 0f) && Held <= 0f) // a leg that is stretched out lifts its heel sooner
            {
                Vector3 best = Fetlock(MostHeel);
                if (Missing(best) > 0f) { heel = Mathf.Min(MostHeel, heel + 14f); to = Fetlock(heel); LetGo(gait); }
                else
                {
                    float low = heel, high = MostHeel;
                    for (int i = 0; i < 9; i++) { float mid = (low + high) * .5f; if (Missing(Fetlock(mid)) > 0f) low = mid; else high = mid; }
                    to = Fetlock(heel = high);
                    if (heel > 44f && Rests <= 0f) LetGo(gait);
                }
                missing = Missing(to);
                Heel = heel;
                if (InAir) _heelFrom = heel;
            }
            else if (Fore && InAir && Mathf.InverseLerp(_began, 1f, share) < .35f)
            {
                // Near its full length a little way opens the elbow wide at once: the heel comes up instead.
                float most = Mathf.Min(Straight, _open + OpensBy * _way.Moment);
                for (int i = 0; i < 16 && heel < MostHeel && Missing(to, most) > 0f; i++) to = Fetlock(heel += 1f);
            }
            Short = Mathf.Max(0f, missing);

            float down = Mathf.Sqrt(Mathf.Max(.0001f, to.x * to.x + to.y * to.y - _across * _across));
            float aside = Mathf.Atan2(to.y, to.x) - Mathf.Atan2(-down, _across);
            Quaternion plane = frame * Quaternion.AngleAxis(aside * Mathf.Rad2Deg, Vector3.forward);
            var target = new Vector2(to.z, -down);
            float pastern = Below(heel, sinks);
            if (Fore) SolveFore(plane, target, folds, pastern); else SolveHind(plane, target, folds, pastern);
            int n = _bones.Length;
            _bones[n - 2].rotation = ground * Turned(pastern) * _rest[n - 2];
            _bones[n - 1].rotation = ground * Turned(-heel) * _rest[n - 1];
            Angles[n - 1] = pastern + heel;
        }

        /// <summary>It reaches no further: it steps, whether or not it is its turn.</summary>
        private void LetGo(HorseGait gait)
        {
            if (gait.Pace == HorsePace.Stand) return;
            gait.Release(_index);
            Lift(_way, gait, 0f);
        }

        /// <summary>The pastern follows the hoof, and lies down when the fetlock sinks under the weight.</summary>
        private static float Below(float heel, float sinks) => sinks - .82f * heel;

        private float Blade(Vector2 to)
        {
            float x = .44f * Mathf.DeltaAngle(_restAngle, Angle(to));
            return 16f * (float)System.Math.Tanh(x / 16f);
        }

        private float Missing(Vector3 to, float widest = Straight)
        {
            var target = new Vector2(to.z, -Mathf.Sqrt(Mathf.Max(.0001f, to.x * to.x + to.y * to.y - _across * _across)));
            if (!Fore) return target.magnitude - HindReach(HorseJoints.Stifle.low, 0f);
            float upper = _lie[1].magnitude, lower = (_lie[2] + _lie[3]).magnitude;
            return (target - Rotate(_lie[0], Blade(target))).magnitude - Third(upper, lower, widest);
        }

        private void SolveFore(Quaternion plane, Vector2 target, float folds, float pastern)
        {
            float blade = Blade(target);
            Vector2 shoulder = Rotate(_lie[0], blade), gap = target - shoulder;
            float upper = _lie[1].magnitude, far = gap.magnitude;
            // The knee folds as it likes, but not more or less than leaves the elbow in its range.
            float longest = Longest(upper, far, Mathf.Lerp(62f, 108f, folds / 100f)), shortest = Shortest(upper, far, Straight);
            float knee = Mathf.Clamp(folds, FoldFor(longest), Mathf.Max(FoldFor(longest), FoldFor(shortest)));
            Vector2 lower = _lie[2] + Rotate(_lie[3], -knee);
            float length = lower.magnitude;
            far = Mathf.Min(far, upper + length - .0005f);
            float cos = (upper * upper + far * far - length * length) / (2f * upper * far);
            _open = Mathf.Acos(Mathf.Clamp((upper * upper + length * length - far * far) / (2f * upper * length), -1f, 1f)) * Mathf.Rad2Deg;
            float arm = Angle(gap) - Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg; // the elbow lies behind
            float turnArm = Mathf.DeltaAngle(Angle(_lie[1]), arm);
            float forearm = Mathf.DeltaAngle(Angle(lower), Angle(target - shoulder - Rotate(_lie[1], turnArm)));
            float cannon = forearm - knee;
            Turn(plane, 0, blade); Turn(plane, 1, turnArm); Turn(plane, 2, forearm); Turn(plane, 3, cannon);
            (Angles[0], Angles[1], Angles[2], Angles[3], Angles[4]) = (blade, blade - turnArm, forearm - turnArm, knee, cannon - pastern);
        }

        private void SolveHind(Quaternion plane, Vector2 target, float folds, float pastern)
        {
            float far = target.magnitude, low = HorseJoints.Stifle.low, high = HorseJoints.Stifle.high;
            for (int i = 0; i < 15; i++) { float mid = (low + high) * .5f; if (HindReach(mid, folds) > far) low = mid; else high = mid; }
            float stifle = (low + high) * .5f, hock = Hock(stifle, folds);
            Vector2 whole = _lie[0] + Rotate(_lie[1], -stifle) + Rotate(_lie[2], hock - stifle);
            float hip = Mathf.DeltaAngle(Angle(whole), Angle(target));
            Turn(plane, 0, hip); Turn(plane, 1, hip - stifle); Turn(plane, 2, hip - stifle + hock);
            (Angles[0], Angles[1], Angles[2], Angles[3]) = (hip, stifle, hock, hip - stifle + hock - pastern);
        }

        /// <summary>Stifle and hock are bound to each other: one cannot fold without the other.</summary>
        private static float Hock(float stifle, float folds) => .92f * stifle + folds;
        private float HindReach(float stifle, float folds) => (_lie[0] + Rotate(_lie[1], -stifle) + Rotate(_lie[2], Hock(stifle, folds) - stifle)).magnitude;

        /// <summary>How far the knee has to fold so that forearm and cannon are together only so long.</summary>
        private float FoldFor(float length)
        {
            float a = _lie[2].magnitude, b = _lie[3].magnitude, bent = Mathf.DeltaAngle(Angle(_lie[3]), Angle(_lie[2]));
            if (length >= (_lie[2] + _lie[3]).magnitude) return 0f;
            float between = Mathf.Acos(Mathf.Clamp((length * length - a * a - b * b) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            return Mathf.Clamp(between - bent, 0f, HorseJoints.Knee.high);
        }

        /// <summary>The third side of a triangle, from two sides and the angle between them; and the second side from the first, the third and that angle.</summary>
        private static float Third(float a, float b, float angle) => Mathf.Sqrt(a * a + b * b - 2f * a * b * Mathf.Cos(angle * Mathf.Deg2Rad));
        private static float Second(float a, float third, float angle)
        {
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad), sin = Mathf.Sin(angle * Mathf.Deg2Rad);
            return a * cos + Mathf.Sqrt(Mathf.Max(0f, third * third - a * a * sin * sin));
        }
        private static float Longest(float a, float third, float angle) => Second(a, third, angle);
        private static float Shortest(float a, float third, float angle) => Mathf.Max(.05f, Second(a, third, angle));

        private void Turn(Quaternion plane, int bone, float ahead) => _bones[bone].rotation = plane * Turned(ahead) * _rest[bone];

        /// <summary>Swings what hangs down ahead.</summary>
        private static Quaternion Turned(float ahead) => Quaternion.AngleAxis(-ahead, Vector3.right);
        private static float Angle(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
        private static Vector2 Rotate(Vector2 v, float ahead)
        {
            float a = ahead * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
        private static float Curve(float a, float fromA, float b, float toB, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + fromA * (t3 - 2f * t2 + t) + b * (3f * t2 - 2f * t3) + toB * (t3 - t2);
        }
    }
}
