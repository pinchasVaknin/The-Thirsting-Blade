using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// One leg of a bear or a wolf. On the ground the ball of the foot stays at one spot of the world whatever the body does; at the end of its time the heel rises over it and the toes
    /// stay down; then it swings to the spot from which it will carry the body next. An act may take it from the ground, then the body carries it. The joints above follow the foot: in
    /// front the shoulder blade goes along and the elbow folds backwards, behind the knee folds ahead. Angles are degrees from how the animal stands, positive swings the lower end ahead.
    /// </summary>
    internal sealed class BeastLeg
    {
        private const float MostHeel = 78f, ToesBend = 56f;

        public readonly bool Fore;
        private readonly int _index;
        private readonly LegStyle _style;
        private readonly Transform[] _bones;
        private readonly Quaternion[] _rest;
        private readonly Vector2 _a, _b, _c; // blade (front only), upper and lower bone: ahead, up
        private readonly Vector3 _top, _foot, _ball, _hangs, _neutral; // the top joint; from ankle to ball; the ball over the ground; from the top joint to the ball; the ball on the ground
        private readonly float _across, _restAngle, _between, _reach, _toes;
        private readonly Vector3 _ballPoint, _tipPoint;

        private Vector3 _spot, _from, _left, _aim, _normal = Vector3.up, _normalFrom, _normalAim, _drop;
        private float _yaw, _yawFrom, _began, _heelFrom, _heelSpeed, _was, _lands, _bends, _bendsFrom, _free, _most, _freeHeel, _soft, _nearer;
        private bool _waits, _held, _along;
        private HorseCourseAhead _way;

        public bool InAir { get; private set; }
        /// <summary>The body carries it, not the ground.</summary>
        public bool Held => _held;
        /// <summary>How far the foot is from where it should be because the leg is too short, metres.</summary>
        public float Short { get; private set; }
        public float Heel { get; private set; }
        /// <summary>For tests and measuring, as <see cref="LegStyle.Joints"/>. Positive folds.</summary>
        public readonly float[] Angles;
        public FoldRange[] Ranges => _style.Joints;
        /// <summary>The point of the sole under the ball, and the tip of the claws, where they really are.</summary>
        public Vector3 Ball => _bones[_bones.Length - 1].TransformPoint(_ballPoint);
        public Vector3 Tip => _bones[_bones.Length - 1].TransformPoint(_tipPoint);

        public BeastLeg(int index, bool fore, LegStyle style, float toes, Transform root, Transform[] bones)
        {
            (_index, Fore, _style, _bones, _toes) = (index, fore, style, bones, toes);
            int n = bones.Length;
            _rest = new Quaternion[n];
            var at = new Vector3[n];
            for (int i = 0; i < n; i++) { at[i] = root.InverseTransformPoint(bones[i].position); _rest[i] = Quaternion.Inverse(root.rotation) * bones[i].rotation; }
            Vector2 Lie(int i) => new Vector2(at[i + 1].z - at[i].z, at[i + 1].y - at[i].y);
            (_a, _b, _c) = fore ? (Lie(0), Lie(1), Lie(2)) : (Vector2.zero, Lie(0), Lie(1));
            Vector3 ankle = at[n - 2], ball = at[n - 1];
            _top = at[0];
            _foot = ball - ankle;
            _ball = Vector3.up * ball.y;
            _hangs = ball - at[0];
            _neutral = new Vector3(ball.x, 0f, ball.z);
            _across = ankle.x - at[0].x;
            _restAngle = Angle(new Vector2(ankle.z - at[0].z, ankle.y - at[0].y));
            _between = Mathf.Abs(Mathf.DeltaAngle(Angle(-_b), Angle(_c)));
            _reach = at[0].y;
            Transform last = bones[n - 1];
            _ballPoint = last.InverseTransformPoint(root.TransformPoint(_neutral));
            _tipPoint = last.InverseTransformPoint(root.TransformPoint(_neutral + Vector3.forward * toes));
            Angles = new float[style.Joints.Length];
        }

        private static float Of(float[] style, HorseGait gait)
        {
            float trot = gait.Trotting, gallop = gait.Galloping;
            return style[0] * Mathf.Max(0f, 1f - trot - gallop) + style[1] * trot + style[2] * gallop;
        }

        /// <summary>Where the ball belongs under the standing body; in motion a little ahead and nearer to one line.</summary>
        private Vector3 Neutral(HorseGait gait) => new Vector3(_neutral.x * Mathf.Lerp(1f, Of(_style.Narrow, gait), gait.Moving), 0f, _neutral.z + .035f * _reach * gait.Moving);

        /// <summary>Puts the leg where the gait has it, without a way there.</summary>
        public void Set(in HorseCourseAhead way, HorseGait gait)
        {
            bool stands = gait.Pace == HorsePace.Stand;
            InAir = !gait.Down(_index);
            float into = stands || InAir ? 0f : (gait.Share(_index) - .5f) * gait.Duty / gait.Rate;
            HorseGround.At(way.At + Quaternion.Euler(0f, way.Yaw, 0f) * (Neutral(gait) + Vector3.back * (into * way.Speed)), out _spot, out _normal);
            (_from, _aim, _normalFrom, _normalAim, _drop) = (_spot, _spot, _normal, _normal, Vector3.zero);
            _yaw = _yawFrom = way.Yaw;
            _began = Heel = _heelFrom = _heelSpeed = _bends = _bendsFrom = _free = _most = 0f;
            _waits = _held = false;
        }

        /// <summary>How far the ball is from where it belongs when the animal stands.</summary>
        public float Untidy(in HorseCourseAhead way, HorseGait gait)
        {
            Vector3 off = _spot - (way.At + Quaternion.Euler(0f, way.Yaw, 0f) * Neutral(gait));
            return InAir ? 1f : new Vector2(off.x, off.z).magnitude;
        }

        /// <summary>Decides where the foot is now.</summary>
        /// <param name="free">0 it stands or steps by itself, 1 the body carries it.</param>
        /// <param name="heel">How its heel is raised then, degrees.</param>
        /// <param name="planted">An act stands on its feet: none steps.</param>
        /// <param name="crouch">How much lower the body is than it stands, metres.</param>
        public void Step(in HorseCourseAhead way, HorseGait gait, float free, float heel, bool planted, float crouch)
        {
            _way = way;
            _free = free * free * (3f - 2f * free);
            _freeHeel = heel;
            float down = -Mathf.Clamp(crouch * 10f * _style.Sinks, 0f, 34f);
            if (free > .002f)
            {
                if (!_held) { _along = InAir || way.Speed > 1f; _held = true; _most = 0f; _from = _along ? Quaternion.Euler(0f, -way.Yaw, 0f) * (_spot - way.At) : _spot; (_heelFrom, _bendsFrom) = (Heel, _bends); InAir = true; }
                _most = Mathf.Max(_most, _free);
                // It comes down where it belongs then, a little ahead of a body that moves.
                Quaternion facing = Quaternion.Euler(0f, way.Yaw, 0f);
                Vector3 goal = way.At + facing * Reached(Neutral(gait) + Vector3.forward * (way.Speed * .07f));
                HorseGround.At(goal, out _aim, out _normal);
                _spot = Vector3.Lerp(_along ? way.At + facing * _from : _from, _aim, _most);
                _yaw = Mathf.LerpAngle(_yaw, way.Yaw, _most);
                Heel = _most < 1f && _free >= _most ? _heelFrom * (1f - _most) : 0f;
                _bends = Mathf.Lerp(_bends, -_style.Curls * Mathf.Clamp01(heel / 50f) * _free, 1f - Mathf.Exp(-way.Moment * 30f));
                return;
            }
            bool handed = _held; // what the body carried goes on from where it is
            if (_held)
            {
                _held = InAir = false;
                HorseGround.At(new Vector3(_spot.x, way.At.y, _spot.z), out _spot, out _normal);
                _normalAim = _normal;
                (_heelSpeed, Heel, _waits) = (0f, 0f, false);
            }
            if (planted)
            {
                if (InAir) // it was in the middle of a step: it is set down where it is
                {
                    if (_drop == Vector3.zero) { Vector3 was = _spot; HorseGround.At(new Vector3(was.x, way.At.y, was.z), out _spot, out _normal); _normalAim = _normal; _drop = was - _spot; }
                    _drop *= Mathf.Exp(-way.Moment * 16f);
                    Heel *= Mathf.Exp(-way.Moment * 14f);
                    if (_drop.magnitude < .004f) { InAir = false; _drop = Vector3.zero; }
                }
                else Heel = Mathf.MoveTowards(Heel, down, way.Moment * 160f);
                _bends = Heel;
                _waits = false;
                return;
            }
            _drop = InAir ? Vector3.zero : _drop * Mathf.Exp(-way.Moment * 30f);
            bool swings = !gait.Down(_index);
            float share = gait.Share(_index);
            if (!swings) _waits = false;
            if (InAir && !swings && share < .4f && Ball.y - Under(Ball, way.At.y) > .004f)
            {
                // Its time in the air is over but the ground is lower than the leg is long: it comes down until it touches.
                Vector3 over = Ball;
                HorseGround.At(new Vector3(over.x, way.At.y, over.z), out _spot, out _);
                _drop = Vector3.up * ((over.y - _spot.y) * Mathf.Exp(-way.Moment * 30f));
                (_lands, Heel, _bends) = (1f, 0f, 0f);
                return;
            }
            if (InAir && !swings)
            {
                InAir = false;
                _yaw = way.Yaw;
                Vector3 real = Ball; // it stands where it came down, which is not always where it was sent
                HorseGround.At(new Vector3(real.x, way.At.y, real.z), out _spot, out _normalAim);
                _drop = Vector3.up * Mathf.Clamp(real.y - _spot.y, -.004f, .03f); // the last of the way down it settles, it does not drop
            }
            else if (!InAir && swings && !_waits)
            {
                if (way.Speed < .10f && Untidy(way, gait) < .03f) _waits = true; // it stands well already
                else Lift(way, gait, share, handed);
            }
            float size = Mathf.Lerp(.55f, 1f, gait.Moving) * (InAir ? Mathf.Clamp01((1f - _began) * 2.2f) : 1f); // a step that begins late is a small one
            if (!InAir)
            {
                _normal = Vector3.MoveTowards(_normal, _normalAim, way.Moment * 2.5f); // the sole settles on the slope
                float leaves = Of(_style.Leaves, gait) * gait.Moving, rolls = .56f - .16f * gait.Trotting - .26f * gait.Galloping; // when the heel begins to rise
                float late = _waits || gait.Pace == HorsePace.Stand ? 0f : Mathf.InverseLerp(rolls, 1f, share), carries = _waits || gait.Pace == HorsePace.Stand ? 1f : Mathf.Sin(Mathf.Clamp01(share) * Mathf.PI);
                float goal = leaves * late * late + down * carries * (1f - late);
                Heel = Mathf.MoveTowards(Heel, goal, way.Moment * (Heel < 0f || goal < 0f ? 160f : Mathf.Lerp(160f, 2400f, gait.Moving)));
                _heelSpeed = 2f * leaves * late / ((1f - rolls) * gait.Duty);
                _bends = Heel;
                _was = gait.At(_index);
                return;
            }
            float left = (1f - share) * (1f - gait.Duty) / gait.Rate;
            Vector3 landsAt = way.After(left, out Quaternion landing), then = way.After(left + gait.Duty * .49f / gait.Rate, out Quaternion facing_), target = then + facing_ * Neutral(gait);
            _aim = target;
            _aim.y = way.At.y;
            HorseGround.At(_aim, out _aim, out _normalAim);
            float s = Mathf.InverseLerp(_began, 1f, share), eased = s * s * (3f - 2f * s);
            _lands = s;
            // Seen from the body it leaves and lands with the speed of the ground, so on the ground it is at rest. It lands no further ahead than it reaches.
            Vector3 to = Quaternion.Inverse(landing) * (target - landsAt);
            float ground = -way.Speed * (1f - _began) * (1f - gait.Duty) / gait.Rate;
            Vector3 beyond = Vector3.back * (ground * Ends(ground) / 3f); // so far ahead of it the foot turns round
            to = Reached(to + beyond) - beyond;
            var along = new Vector3(Mathf.Lerp(_left.x, to.x, eased), 0f, Swing(_left.z, to.z, ground, s));
            float off = along.z - Neutral(gait).z, limit = .62f * _reach;
            along.z += Mathf.Sign(off) * (Mathf.Abs(off) < limit ? 0f : limit + .22f * _reach * (float)System.Math.Tanh((Mathf.Abs(off) - limit) / (.22f * _reach)) - Mathf.Abs(off));
            _spot = way.At + Quaternion.Euler(0f, way.Yaw, 0f) * along;
            _spot.y = Mathf.Lerp(_from.y, _aim.y, eased);
            HorseGround.At(new Vector3(_spot.x, way.At.y, _spot.z), out Vector3 below, out _); // over what lies between
            _spot.y = Mathf.Max(_spot.y, below.y);
            float early = Mathf.Pow(s, .85f);
            _spot.y += Of(_style.Lifts, gait) * size * 16f * early * early * (1f - early) * (1f - early);
            _normal = Vector3.Slerp(_normalFrom, _normalAim, eased);
            _yaw = Mathf.LerpAngle(_yawFrom, way.Yaw, eased);
            float folds = Of(_style.Folds, gait) * size;
            const float top = .36f;
            if (s < top) Heel = Curve(_heelFrom, Mathf.Min(_heelSpeed * top * (1f - gait.Duty), 3f * Mathf.Max(0f, folds - _heelFrom)), folds, 0f, s / top);
            else Heel = Mathf.SmoothStep(folds, 0f, Mathf.InverseLerp(top, .97f, s));
            float hangs = -_style.Curls * Mathf.Clamp01(Heel / 40f);
            _bends = s < .4f ? Mathf.SmoothStep(_bendsFrom, hangs, s / .4f) : Mathf.Lerp(hangs, Heel, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.66f, .95f, s)));
            _spot.y = Mathf.Max(_spot.y, below.y + _toes * Mathf.Sin(Mathf.Clamp(Heel - _bends, 0f, 90f) * Mathf.Deg2Rad) - .004f); // the claws hang down and must not drag
        }

        private static float Under(Vector3 at, float level) => HorseGround.At(new Vector3(at.x, level, at.z), out Vector3 ground, out _) ? ground.y : level;

        private void Lift(in HorseCourseAhead way, HorseGait gait, float share, bool early = false)
        {
            InAir = true;
            (_from, _normalFrom, _yawFrom, _heelFrom, _bendsFrom) = (_spot, _normal, _yaw, Heel, _bends);
            _left = Quaternion.Euler(0f, -way.Yaw, 0f) * (_spot - way.At);
            _began = share < .25f && !early ? 0f : share; // it left the ground between two pictures, and has been on its way since then
            _lands = _began;
            if (!early && _began <= 0f && !_waits && gait.Pace != HorsePace.Stand && _was < gait.Duty) // and its heel went on rising until then
            {
                _heelFrom += Mathf.Min(8f, _heelSpeed * (gait.Duty - _was));
                _bendsFrom = _heelFrom;
            }
            _left.z += way.Speed * (share - _began) * (1f - gait.Duty) / gait.Rate;
        }

        /// <summary>Bends the joints so that the foot is where it was decided to be.</summary>
        /// <param name="frame">How the part of the body that carries the leg is turned.</param>
        /// <param name="off">How far a free leg is from hanging down: right, up, ahead.</param>
        public void Pose(Quaternion frame, HorseGait gait, Vector3 off)
        {
            Vector3 top = _bones[0].position, spot = _spot + _drop;
            Quaternion ground = Quaternion.FromToRotation(Vector3.up, _normal) * Quaternion.Euler(0f, _yaw, 0f), back = Quaternion.Inverse(frame);
            Vector3 carried = top + frame * (_hangs + off), ball = Vector3.Lerp(spot + ground * _ball, carried, _free);
            float lies = Mathf.Abs((frame * Vector3.right).y) * _free, thick = _ball.y * (.8f + 1.1f * lies); // on its side a foot is as thick as it is wide
            float floor = _ball.y * Mathf.Lerp(1f, 1.15f, _free) + _ball.y * .9f * lies;
            Vector3 under = Vector3.zero;
            if (_free > 0f && HorseGround.At(new Vector3(ball.x, _way.At.y, ball.z), out under, out _)) { float above = ball.y - under.y - floor, give = .014f * _free; ball.y = under.y + floor + .5f * (above + Mathf.Sqrt(above * above + 4f * give * give)); }
            float heel = Heel, freeHeel = _freeHeel;
            Quaternion sole = default;
            Vector3 Ankle() { sole = Quaternion.Slerp(ground * Turned(-heel), frame * Turned(-freeHeel), _free); return back * (ball - sole * _foot - top); }
            if (!InAir && _free <= 0f && !_waits && gait.Pace != HorsePace.Stand && gait.Share(_index) > .22f && (Missing(Ankle(), 7f) > 0f || (Fore ? Angles[1] - _style.Joints[1].Low : Angles[0] - _style.Joints[0].Low) < 12f || Fore && _style.Joints[1].High - Angles[1] < 4f)) LetGo(gait); // before the joint stops hard
            bool loose = _free > 0f || InAir; // nothing holds the foot: it goes where the joints let it
            if (InAir && _free <= 0f && !_held && _lands > .5f)
            {
                // The body leans and dips: where the foot comes down is decided by how far the leg really reaches from it.
                const float bent = 9f;
                Vector3 wished = ball, home = new Vector3(top.x, ball.y, top.z), flat = ground * _foot;
                bool whole = true;
                bool Bad(float share)
                {
                    Vector3 down = Vector3.Lerp(wished, home, share);
                    Vector3 sits = back * (down - flat - top);
                    return whole ? Strains(sits, back * flat, bent) : Missing(sits, bent) > 0f;
                }
                whole = !Bad(1f); // in the flight of a gallop nothing is right yet: then only the length counts
                float high = 0f;
                if (Bad(0f))
                {
                    float low = 0f;
                    high = 1f;
                    for (int i = 0; i < 8; i++) { float half = (low + high) * .5f; if (Bad(half)) low = half; else high = half; }
                }
                _nearer = Mathf.MoveTowards(_nearer, high, _way.Moment * 22f);
                if (_nearer > 0f)
                {
                    ball = Vector3.Lerp(wished, home, _nearer * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, .85f, _lands)));
                    if (HorseGround.At(new Vector3(wished.x, _way.At.y, wished.z), out Vector3 there, out _) && HorseGround.At(new Vector3(ball.x, _way.At.y, ball.z), out Vector3 here, out _)) ball.y += here.y - there.y;
                }
            }
            else _nearer = 0f;
            Vector3 to = Ankle();
            if (_free > 0f && HorseGround.At(ball + sole * Vector3.forward * _toes, out Vector3 at, out _)) // the claws lie on the ground and not in it
            {
                float deep = at.y + thick - (ball + sole * Vector3.forward * _toes).y;
                if (deep > 0f) { freeHeel -= Mathf.Asin(Mathf.Clamp01(deep / _toes)) * Mathf.Rad2Deg; to = Ankle(); }
            }
            float missing = loose ? 0f : Missing(to);
            if (missing > 0f)
            {
                // A leg that is stretched out behind lifts its heel sooner; one that still reaches no further steps. Reaching ahead a heel that rises would only take it further away.
                float best = heel, least = missing, before = heel;
                bool behind = _waits || gait.Pace == HorsePace.Stand || gait.Share(_index) > .3f;
                for (int i = 1; behind && i <= 12 && least > 0f; i++)
                {
                    heel = Mathf.Lerp(Heel, MostHeel, i / 12f);
                    float now = Missing(Ankle());
                    if (now < least) (best, least) = (heel, now);
                    if (now <= 0f)
                    {
                        float low = before, high = heel;
                        for (int k = 0; k < 7; k++) { heel = (low + high) * .5f; if (Missing(Ankle()) > 0f) low = heel; else high = heel; }
                        best = high;
                    }
                    before = heel;
                }
                heel = Heel = _bends = best;
                to = Ankle();
                missing = Mathf.Max(0f, Missing(to));
                if (missing > .002f && gait.Share(_index) > .2f) LetGo(gait);
            }
            Short = Mathf.Max(0f, missing);
            FoldRange end = _style.Joints[_style.Joints.Length - 2];
            _soft = loose ? Mathf.MoveTowards(_soft, Mathf.Clamp01(Mathf.Max(_free * 4f, _held ? 0f : Mathf.Min(_lands, 1f - _lands) * 5f)), _way.Moment * 40f) : 0f;
            float soft = loose ? .04f * _reach * Mathf.Max(.0001f, _soft) : 0f;
            if (InAir && _free <= 0f) HorseGround.At(new Vector3(ball.x, _way.At.y, ball.z), out under, out _);
            Quaternion plane = default;
            for (int i = 0; i < 4; i++)
            {
                plane = Solve(frame, to, soft, out float lower);
                Vector3 hangs = Quaternion.Inverse(plane) * (sole * _foot);
                float foot = Mathf.DeltaAngle(Angle(new Vector2(_foot.z, _foot.y)), Angle(new Vector2(hangs.z, hangs.y))), bent = Mathf.DeltaAngle(0f, Fore ? lower - foot : foot - lower);
                float over = bent - (loose ? end.Clamp(Within(bent, end.Low, end.High, 9f * _soft)) : end.Clamp(bent));
                Angles[Angles.Length - 2] = bent - (loose ? over : 0f);
                if (loose)
                {
                    Quaternion wished = sole;
                    sole = plane * Turned(Fore ? over : -over) * Quaternion.Inverse(plane) * sole;
                    if (i == 3) break;
                    // What the body carries is lifted off the ground whole when the joints would press it in.
                    Vector3 sits = top + frame * to + sole * _foot, claws = sits + sole * Vector3.forward * _toes;
                    float deep = under.y + (_free > 0f ? thick : _ball.y * .8f - .008f) - Mathf.Min(sits.y, claws.y);
                    if (_free <= 0f) // a swinging foot that drags its claws is lifted gently and once
                    {
                        if (i > 0) break;
                        const float gently = .006f;
                        deep = .5f * (deep + Mathf.Sqrt(deep * deep + 4f * gently * gently)) * _soft;
                    }
                    if (deep < .0003f) break;
                    to += back * (Vector3.up * deep);
                    sole = wished;
                    continue;
                }
                if (Mathf.Abs(over) < .05f || i == 3) break;
                // Standing, wrist and ankle go only as far as they can: the heel gives way, not the joint.
                heel += over * (Fore ? -1.02f : 1.02f);
                to = Ankle();
            }
            int n = _bones.Length;
            _bones[n - 2].rotation = sole * _rest[n - 2];
            float bends = _style.Joints[_style.Joints.Length - 1].Clamp(loose ? _bends : Mathf.Min(heel, ToesBend));
            _bones[n - 1].rotation = sole * Turned(bends) * _rest[n - 1];
            Angles[Angles.Length - 1] = bends;
        }

        /// <summary>It reaches no further: it steps, whether or not it is its turn.</summary>
        private void LetGo(HorseGait gait)
        {
            if (gait.Pace == HorsePace.Stand || _waits || InAir) return;
            gait.Release(_index);
            Lift(_way, gait, 0f, true);
        }

        private Vector2 Flat(Vector3 to) => new Vector2(to.z, -Mathf.Sqrt(Mathf.Max(.0004f, to.x * to.x + to.y * to.y - _across * _across)));

        private float Blade(Vector2 to)
        {
            if (!Fore) return 0f;
            FoldRange range = _style.Joints[0];
            float x = _style.Blade * Mathf.DeltaAngle(_restAngle, Angle(to)), most = x > 0f ? range.High : -range.Low;
            return most * (float)System.Math.Tanh(x / most);
        }

        /// <summary>How long upper and lower bone are together when the joint between them is folded so far.</summary>
        private float Length(float folded) => Mathf.Sqrt(_b.sqrMagnitude + _c.sqrMagnitude - 2f * _b.magnitude * _c.magnitude * Mathf.Cos(Mathf.Clamp(_between - folded, 8f, 178f) * Mathf.Deg2Rad));
        private FoldRange Middle => _style.Joints[Fore ? 2 : 1];
        private float Missing(Vector3 to, float bent = 0f) { Vector2 flat = Flat(to); return (flat - Rotate(_a, Blade(flat))).magnitude - Length(Middle.Low + bent); }

        /// <summary>Whether a leg that stands there with its whole sole down is stretched out, or reaches further ahead than shoulder and hip let it, or bends its ankle too far.</summary>
        private bool Strains(Vector3 to, Vector3 foot, float bent)
        {
            if (Missing(to, bent) > 0f) return true;
            Vector2 flat = Flat(to);
            float blade = Blade(flat);
            Vector2 gap = flat - Rotate(_a, blade);
            float upper = _b.magnitude, under = _c.magnitude, far = gap.magnitude;
            float corner = Mathf.Acos(Mathf.Clamp((upper * upper + far * far - under * under) / (2f * upper * far), -1f, 1f)) * Mathf.Rad2Deg;
            float turned = Mathf.DeltaAngle(Angle(_b), Angle(gap) + (Fore ? -corner : corner));
            if (!Fore)
            {
                float lower = Mathf.DeltaAngle(Angle(_c), Angle(gap - Rotate(_b, turned))), ankle = Mathf.DeltaAngle(0f, Mathf.DeltaAngle(Angle(new Vector2(_foot.z, _foot.y)), Angle(new Vector2(foot.z, foot.y))) - lower);
                if (ankle < _style.Joints[2].Low + 3f) return true;
            }
            return Fore ? blade - turned < _style.Joints[1].Low + 4f : turned > _style.Joints[0].High - 4f;
        }

        /// <summary>Turns the bones down to wrist or ankle; <paramref name="lower"/> is how far the last of them is turned.</summary>
        /// <param name="soft">Nearing its longest and its shortest it comes to rest softly within so much, metres.</param>
        private Quaternion Solve(Quaternion frame, Vector3 to, float soft, out float lower)
        {
            Vector2 flat = Flat(to);
            float aside = Mathf.Atan2(to.y, to.x) - Mathf.Atan2(flat.y, _across);
            Quaternion plane = frame * Quaternion.AngleAxis(aside * Mathf.Rad2Deg, Vector3.forward);
            float blade = Blade(flat);
            Vector2 shoulder = Rotate(_a, blade), gap = flat - shoulder;
            float upper = _b.magnitude, under = _c.magnitude, far = Within(gap.magnitude, Length(Middle.High), Length(Middle.Low), soft);
            float corner = Mathf.Acos(Mathf.Clamp((upper * upper + far * far - under * under) / (2f * upper * far), -1f, 1f)) * Mathf.Rad2Deg;
            float turned = Mathf.DeltaAngle(Angle(_b), Angle(gap) + (Fore ? -corner : corner)); // the elbow lies behind, the knee ahead
            float before = turned;
            lower = Mathf.DeltaAngle(Angle(_c), Angle(gap.normalized * far - Rotate(_b, turned)));
            if (soft > 0f)
            {
                // A free leg folds and opens at shoulder and hip only as far as those go, and takes the rest of it along.
                FoldRange first = _style.Joints[Fore ? 1 : 0];
                float open = Fore ? blade - turned : turned, goes = Mathf.LerpAngle(open, Within(open, first.Low, first.High, 6f), Mathf.Clamp01(4f * soft / (.04f * _reach)));
                goes = first.Clamp(goes);
                turned = Fore ? blade - goes : goes;
                lower += turned - before;
            }
            int i = 0;
            if (Fore) { Turn(plane, i++, blade); Angles[0] = blade; }
            Turn(plane, i++, turned);
            Turn(plane, i, lower);
            if (Fore) (Angles[1], Angles[2]) = (blade - turned, lower - turned); else (Angles[0], Angles[1]) = (turned, turned - lower);
            return plane;
        }

        private static float Within(float x, float low, float high, float soft)
        {
            if (soft < .0005f) return Mathf.Clamp(x, low, high);
            if (x > high - soft) return high - soft + soft * (float)System.Math.Tanh((x - high + soft) / soft);
            return x < low + soft ? low + soft - soft * (float)System.Math.Tanh((low + soft - x) / soft) : x;
        }

        private void Turn(Quaternion plane, int bone, float ahead) => _bones[bone].rotation = plane * Turned(ahead) * _rest[bone];

        /// <summary>Swings what hangs down ahead.</summary>
        private static Quaternion Turned(float ahead) => Quaternion.AngleAxis(-ahead, Vector3.right);
        private static float Angle(Vector2 v) => Mathf.Atan2(v.x, -v.y) * Mathf.Rad2Deg;
        private static Vector2 Rotate(Vector2 v, float ahead)
        {
            float a = ahead * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
        /// <summary>The nearest place on the ground to the wanted one that the leg reaches with the whole sole down, the body a little lower than it stands. Seen from the body.</summary>
        private Vector3 Reached(Vector3 to)
        {
            const float bent = 22f; // it lands on a leg that can give way
            Vector3 lift = _ball - _foot - _top + Vector3.up * (.08f * _reach), home = new Vector3(_neutral.x, to.y, _neutral.z);
            if (Missing(to + lift, bent) <= 0f) return to;
            float low = 0f, high = 1f;
            for (int i = 0; i < 7; i++) { float half = (low + high) * .5f; if (Missing(Vector3.Lerp(home, to, half) + lift, bent) > 0f) high = half; else low = half; }
            return Vector3.Lerp(home, to, low);
        }

        private float Ends(float ground) => Mathf.Min(.34f, .28f * _reach / Mathf.Max(.01f, -ground));

        /// <summary>The way of a swinging foot: it is still carried back at first, comes ahead, and is on its way back again when it lands. The faster it goes the shorter are both ends.</summary>
        private float Swing(float from, float to, float ground, float s)
        {
            float ends = Ends(ground), way = ground * ends / 3f;
            if (s < ends) { float t = s / ends; return from + way * 3f * (t - t * t + t * t * t / 3f); }
            if (s > 1f - ends) { float t = (1f - s) / ends; return to - way * 3f * (t - t * t + t * t * t / 3f); }
            return Mathf.SmoothStep(from + way, to - way, (s - ends) / (1f - 2f * ends));
        }

        private static float Curve(float a, float fromA, float b, float toB, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + fromA * (t3 - 2f * t2 + t) + b * (3f * t2 - 2f * t3) + toB * (t3 - t2);
        }
    }
}
