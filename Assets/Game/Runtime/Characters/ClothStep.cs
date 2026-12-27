using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Game
{
    /// <summary>
    /// One frame in the life of sleeves. The frame is cut into short steps; in each one the knots fall, swing on, are held together by the weave
    /// and are pushed out of the body. Compiled by Burst, so hundreds of knots cost a fraction of a millisecond.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Fast)]
    internal struct ClothStep : IJob
    {
        /// <summary>A thread between two knots. It never gets longer than Longest; pushed together below Shortest it resists a little.</summary>
        public struct Thread { public int A, B; public float Longest, Shortest, Pull, Push; }

        /// <summary>A tube of cloth around one arm.</summary>
        public struct Piece
        {
            public int First, Rows, Columns, Arm; // Arm: the first of the two capsules inside
            public float4x4 Was, Now;             // the bone that carries it, at the beginning and at the end of the frame
            public float4x4 EndWas, EndNow;       // the forearm
            public int Knots => Rows * Columns;
        }

        /// <summary>A part of the body, at the beginning and at the end of the frame. Touches: one bit for every piece it can meet.</summary>
        public struct Limb { public float3 A0, B0, A1, B1; public float RadiusA, RadiusB; public int Touches; }

        private const float Weight = 20f;  // gravity, and more of it: the body carries the cloth along (Calm), which would also slow its fall
        private const float Drag = .5f, Fastest = 9f, Friction = .35f;
        private const float Calm = 5f;     // heavy woven cotton goes along with the body and soon comes to rest; without this it flies about like silk
        private const float Skin = .70f;   // of an arm: closer than this to the bone no cloth of its sleeve may lie
        private const float MostTurn = 1.6f;
        private const int Agree = 5;
        private const float GroundFriction = .5f;
        private const float Rub = 40f;     // threads rub against each other: neighbours move alike, small waves die
        private const float DeadPush = .8f; // how much of a push by a limb only moves the cloth aside, without throwing it

        public float Time, Clock, Floor;
        public int Steps;
        public bool Lying;                                // the body has fallen: up and down, front and back mean nothing any more, the cloth only lies on it
        [ReadOnly] public NativeArray<Thread> Threads;
        [ReadOnly] public NativeArray<Piece> Pieces;
        [ReadOnly] public NativeArray<Limb> Limbs;
        [ReadOnly] public NativeArray<float3> Cut;        // every knot as the garment was sewn, seen from the bone that carries it
        [ReadOnly] public NativeArray<float3> CutEnd;     // the same, seen from the forearm
        [ReadOnly] public NativeArray<float> Bend;        // how much a knot belongs to the forearm
        [ReadOnly] public NativeArray<float> Hold;        // 1: sewn to the body
        [ReadOnly] public NativeArray<float> Shape;       // how strongly a knot returns to the cut (per second squared)
        [ReadOnly] public NativeArray<int> Anchor;        // the nearest sewn knot ...
        [ReadOnly] public NativeArray<float> Reach;       // ... and how much cloth lies between
        [ReadOnly] public NativeArray<float> Wander;      // the cosine of how far a knot may wander round the arm ...
        [ReadOnly] public NativeArray<float> Slide;       // ... and how far it may slide along it
        [ReadOnly] public NativeArray<float3> Axis, AxisEnd; // the place inside the arm this knot goes round, seen from both halves
        [ReadOnly] public NativeArray<quaternion> FromLook;
        [ReadOnly] public NativeArray<float> Fitted;      // 1: this part is cut to the shoulder and keeps its shape; 0: it hangs freely
        [ReadOnly] public NativeArray<quaternion> CutTurn; // how a sewn knot is turned, seen from the bone that carries it
        public NativeArray<float3> At, Speed, Before;
        public NativeArray<quaternion> Turn;
        public NativeArray<int> Slipped;                  // for each piece, the rings that are off the arm at the end: one bit for every row

        public void Execute()
        {
            float h = Time / math.max(1, Steps);
            for (int step = 1; step <= Steps; step++)
            {
                float t = step / (float)Steps;
                Move(h, t);
                for (int i = 0; i < Threads.Length; i++) Tie(Threads[i]);
                for (int p = 0; p < Pieces.Length; p++) { Enclose(Pieces[p], t); KeepOnBody(p, t); }
                for (int again = 0; again < 2; again++)
                {
                    for (int i = Threads.Length - 1; i >= 0; i--) if (Threads[i].Pull >= 1f) Tie(Threads[i]);
                    if (again == 0) for (int i = 0; i < Threads.Length; i++) if (Threads[i].Pull >= 1f) Tie(Threads[i]);
                }
                for (int i = 0; i < Threads.Length; i++) if (Threads[i].Pull >= 1f) Tie(Threads[i]); // the last word: cloth does not stretch, whatever pushed it
                // There are two last words, in turn until both are kept: the cloth does not stretch, and the arm is inside it.
                for (int again = 0; again < Agree; again++)
                {
                    for (int i = Threads.Length - 1; i >= 0; i--) if (Threads[i].Pull >= 1f && Slide[Threads[i].A] > 0f) Tie(Threads[i]);
                    for (int i = 0; i < Threads.Length; i++) if (Threads[i].Pull >= 1f && Slide[Threads[i].A] > 0f) Tie(Threads[i]);
                    for (int p = 0; p < Pieces.Length; p++) Enclose(Pieces[p], t);
                }
                for (int i = 0; i < At.Length; i++)
                {
                    float3 v = (At[i] - Before[i]) / h;
                    float fast = math.length(v);
                    Speed[i] = fast > Fastest ? v * (Fastest / fast) : v;
                }
                for (int i = 0; i < Threads.Length; i++) if (Threads[i].Pull >= 1f) RubTogether(Threads[i], h);
            }
            for (int p = 0; p < Pieces.Length; p++) { TurnKnots(Pieces[p]); Slipped[p] = Outside(Pieces[p]); }
        }

        private void Move(float h, float t)
        {
            float3 breeze = new float3(math.sin(Clock * .7f) + .5f * math.sin(Clock * 1.9f), 0f, math.cos(Clock * .53f)) * (Lying ? 0f : .35f);
            float shape = Lying ? .05f : 1f;
            for (int p = 0; p < Pieces.Length; p++)
            {
                Piece piece = Pieces[p];
                for (int i = piece.First; i < piece.First + piece.Knots; i++)
                {
                    float3 sewn = Sewn(piece, i, t);
                    Before[i] = At[i];
                    if (Hold[i] > 0f) { At[i] = sewn; continue; }
                    float3 v = Speed[i], carried = (Sewn(piece, i, 1f) - Sewn(piece, i, 0f)) / Time;
                    float3 back = sewn - At[i];
                    // A sleeve hangs freely round the arm; the weave only keeps it from sliding along.
                    float3 along = Along(piece, i, t);
                    back = math.lerp(along * math.dot(back, along), back, Fitted[i]);
                    v += (Shape[i] * shape * back + new float3(0f, -Weight, 0f) - Drag * (v - breeze) - Calm * (v - carried)) * h;
                    At[i] += v * h;
                }
            }
        }

        /// <summary>Where the knot would be if the garment were as stiff as a board.</summary>
        private float3 Sewn(in Piece piece, int i, float t)
        {
            float3 sewn = math.lerp(math.transform(piece.Was, Cut[i]), math.transform(piece.Now, Cut[i]), t);
            return Bend[i] <= 0f ? sewn : math.lerp(sewn, math.lerp(math.transform(piece.EndWas, CutEnd[i]), math.transform(piece.EndNow, CutEnd[i]), t), Bend[i]);
        }

        /// <summary>The way the limb goes where this knot is; at the joint, between both halves.</summary>
        private float3 Along(in Piece piece, int i, float t)
        {
            Limb upper = Limbs[piece.Arm], lower = Limbs[piece.Arm + 1];
            float3 a = math.normalizesafe(math.lerp(upper.B0 - upper.A0, upper.B1 - upper.A1, t)), b = math.normalizesafe(math.lerp(lower.B0 - lower.A0, lower.B1 - lower.A1, t));
            return math.normalizesafe(math.lerp(a, b, Bend[i]));
        }

        /// <summary>How far a whole ring has turned round its limb. A sleeve does: whichever side of the arm is up, the cloth hangs down.</summary>
        private float TurnOfRing(in Piece piece, int first, float3 middle, float3 along, float t)
        {
            float2 sum = float2.zero;
            for (int i = first; i < first + piece.Columns; i++)
            {
                float3 place = math.normalizesafe(Across(OnArm(piece, i, Cut[i], CutEnd[i], t) - middle, along)), now = math.normalizesafe(Across(At[i] - middle, along));
                sum += new float2(math.dot(place, now), math.dot(math.cross(place, now), along));
            }
            return math.lengthsq(sum) > 1e-6f ? math.atan2(sum.y, sum.x) : 0f;
        }

        /// <summary>
        /// A limb is always inside its cloth. Cloth that is only pushed away from the body can end up on the wrong side of it when an arm is faster than the sleeve is wide;
        /// then it is pushed out on that side and the arm stands beside its sleeve. So every knot has its place round the limb: it may hang, slide and wander,
        /// but never so far that the ring no longer goes round.
        /// </summary>
        private void Enclose(in Piece piece, float t)
        {
            float3 middle = float3.zero, along = float3.zero;
            quaternion hang = quaternion.identity;
            for (int i = piece.First; i < piece.First + piece.Knots; i++)
            {
                if ((i - piece.First) % piece.Columns == 0)
                {
                    middle = OnArm(piece, i, Axis[i], AxisEnd[i], t);
                    along = Along(piece, i, t);
                    hang = quaternion.AxisAngle(along, math.clamp(TurnOfRing(piece, i, middle, along, t), -MostTurn, MostTurn));
                }
                if (Hold[i] > 0f) continue;
                float3 place = math.rotate(hang, math.normalizesafe(Across(OnArm(piece, i, Cut[i], CutEnd[i], t) - middle, along)));
                float3 gap = At[i] - middle;
                float slid = math.dot(gap, along);
                float3 outward = gap - along * slid;
                float away = math.length(outward);
                float3 way = away > 1e-5f ? outward / away : place;
                float turned = math.dot(way, place);
                if (turned < Wander[i])
                {
                    float3 aside = way - place * turned;
                    float far = math.length(aside);
                    way = far > 1e-4f ? place * Wander[i] + aside * (math.sqrt(1f - Wander[i] * Wander[i]) / far) : place;
                    away = math.max(away * .5f, 0f);
                }
                Nearest(middle, Limbs[piece.Arm + (Bend[i] > .5f ? 1 : 0)], t, out float radius);
                float3 at = middle + along * math.clamp(slid, -Slide[i], Slide[i]) + way * math.max(away, radius * Skin);
                Before[i] += (at - At[i]) * .5f;
                At[i] = at;
            }
        }

        private float3 OnArm(in Piece piece, int i, float3 upper, float3 lower, float t)
        {
            float3 p = math.lerp(math.transform(piece.Was, upper), math.transform(piece.Now, upper), t);
            return Bend[i] <= 0f ? p : math.lerp(p, math.lerp(math.transform(piece.EndWas, lower), math.transform(piece.EndNow, lower), t), Bend[i]);
        }

        private void RubTogether(in Thread thread, float h)
        {
            float3 fix = (Speed[thread.B] - Speed[thread.A]) * math.min(.25f, Rub * h);
            Speed[thread.A] += fix * (1f - Hold[thread.A]);
            Speed[thread.B] -= fix * (1f - Hold[thread.B]);
        }

        private void Tie(in Thread thread)
        {
            float3 line = At[thread.B] - At[thread.A];
            float now = math.length(line), give;
            if (now < 1e-5f) return;
            if (now > thread.Longest) give = (now - thread.Longest) * thread.Pull;
            else if (now < thread.Shortest) give = (now - thread.Shortest) * thread.Push;
            else return;
            float a = 1f - Hold[thread.A], b = 1f - Hold[thread.B];
            if (a + b <= 0f) return;
            float3 fix = line * (give / (now * (a + b)));
            At[thread.A] += fix * a;
            At[thread.B] -= fix * b;
        }

        private void KeepOnBody(int p, float t)
        {
            Piece piece = Pieces[p];
            for (int i = piece.First; i < piece.First + piece.Knots; i++)
            {
                if (Hold[i] > 0f) continue;
                float3 at = At[i];
                for (int k = Limbs.Length - 1; k >= 0; k--) // the arms come first in the list and so have the last word: squeezed between arm and chest, a sleeve stays on the arm
                {
                    if ((Limbs[k].Touches >> p & 1) == 0) continue;
                    float3 axis = Nearest(at, Limbs[k], t, out float radius);
                    float3 gap = at - axis;
                    if (k != piece.Arm && k != piece.Arm + 1)
                    {
                        // A sleeve meets the chest or a thigh from the side of its arm, and leaves on that side; never through to the other.
                        float3 towards = math.normalizesafe(Nearest(at, Limbs[piece.Arm + (Bend[i] > .5f ? 1 : 0)], t, out _) - axis);
                        float ahead = math.dot(gap, towards), aside = math.lengthsq(gap) - ahead * ahead;
                        if (aside < radius * radius) at += towards * math.max(0f, math.sqrt(radius * radius - aside) - ahead);
                        continue;
                    }
                    float away = math.length(gap);
                    if (away >= radius || away < 1e-4f) continue;
                    float3 normal = gap / away;
                    at += normal * (radius - away);
                    float3 slide = at - Before[i] - Carried(axis, Limbs[k]) / Steps;
                    at -= (slide - normal * math.dot(slide, normal)) * Friction;
                }
                Before[i] += (at - At[i]) * DeadPush;
                float3 anchor = At[Anchor[i]], line = at - anchor;
                float length = math.length(line);
                if (length > Reach[i]) at = anchor + line * (Reach[i] / length);
                if (at.y <= Floor)
                {
                    at.y = Floor;
                    Before[i] = math.lerp(Before[i], at, GroundFriction); // what lies on the ground stays there
                }
                At[i] = at;
            }
            // The cloth between the knots must not let the body through either.
            for (int r = 1; r < piece.Rows; r++)
            for (int c = 0; c < piece.Columns; c++)
            {
                int i = piece.First + r * piece.Columns + c, beside = piece.First + r * piece.Columns + (c + 1) % piece.Columns, above = i - piece.Columns, across = beside - piece.Columns;
                Cover(p, i, beside, t);
                Cover(p, i, above, t);
                Cover(p, i, across, t);
                Cover(p, beside, above, t);
            }
        }

        private void Cover(int p, int a, int b, float t)
        {
            int arm = Pieces[p].Arm;
            float3 middle = (At[a] + At[b]) * .5f;
            for (int k = Limbs.Length - 1; k >= 0; k--)
            {
                if ((Limbs[k].Touches >> p & 1) == 0 || k != arm && k != arm + 1) continue;
                float3 gap = middle - Nearest(middle, Limbs[k], t, out float radius);
                float away = math.length(gap);
                radius -= .008f; // the knots themselves keep a little more room
                if (away >= radius || away < 1e-4f) continue;
                float3 push = gap * ((radius - away) / away);
                middle += push;
                if (Hold[a] <= 0f) { At[a] += push; Before[a] += push * DeadPush; }
                if (Hold[b] <= 0f) { At[b] += push; Before[b] += push * DeadPush; }
            }
        }

        /// <summary>Counts how often every ring goes round its limb; once is right. One bit for each ring that does not.</summary>
        private int Outside(in Piece piece)
        {
            int off = 0;
            for (int r = 1; r < piece.Rows; r++)
            {
                int first = piece.First + r * piece.Columns;
                float3 along = Along(piece, first, 1f), middle = OnArm(piece, first, Axis[first], AxisEnd[first], 1f), from = Across(At[first + piece.Columns - 1] - middle, along);
                float turned = 0f;
                for (int c = 0; c < piece.Columns; c++)
                {
                    float3 to = Across(At[first + c] - middle, along);
                    turned += math.atan2(math.dot(math.cross(from, to), along), math.dot(from, to));
                    from = to;
                }
                if (math.abs(turned) < math.PI) off |= 1 << r;
            }
            return off;
        }

        private static float3 Across(float3 v, float3 axis) => v - axis * math.dot(v, axis);

        private static float3 Nearest(float3 p, in Limb limb, float t, out float radius)
        {
            float3 a = math.lerp(limb.A0, limb.A1, t), line = math.lerp(limb.B0, limb.B1, t) - a;
            float s = math.saturate(math.dot(p - a, line) / math.max(1e-6f, math.lengthsq(line)));
            radius = math.lerp(limb.RadiusA, limb.RadiusB, s);
            return a + line * s;
        }

        /// <summary>How far this place of the limb travels in the whole frame.</summary>
        private static float3 Carried(float3 p, in Limb limb)
        {
            float3 line = limb.B1 - limb.A1;
            float s = math.saturate(math.dot(p - limb.A1, line) / math.max(1e-6f, math.lengthsq(line)));
            return math.lerp(limb.A1 - limb.A0, limb.B1 - limb.B0, s);
        }

        /// <summary>A knot faces the way the cloth around it lies.</summary>
        private void TurnKnots(in Piece piece)
        {
            for (int r = 0; r < piece.Rows; r++)
            for (int c = 0; c < piece.Columns; c++)
            {
                int i = piece.First + r * piece.Columns + c;
                if (Hold[i] > 0f) Turn[i] = math.mul(new quaternion(math.orthonormalize(new float3x3(piece.Now))), CutTurn[i]); // the whole sewn ring moves as one
                else if (Look(At, piece, r, c, out quaternion look)) Turn[i] = math.mul(look, FromLook[i]);
            }
        }

        public static bool Look(in NativeArray<float3> at, in Piece piece, int r, int c, out quaternion look)
        {
            int n = piece.Columns, up = piece.First + math.max(0, r - 1) * n + c, down = piece.First + math.min(piece.Rows - 1, r + 1) * n + c, row = piece.First + r * n;
            float3 along = math.normalizesafe(at[down] - at[up]), face = math.cross(along, at[row + (c + 1) % n] - at[row + (c + n - 1) % n]);
            bool clear = math.lengthsq(face) > 1e-6f;
            look = clear ? quaternion.LookRotation(along, math.normalize(face)) : quaternion.identity;
            return clear;
        }
    }
}
