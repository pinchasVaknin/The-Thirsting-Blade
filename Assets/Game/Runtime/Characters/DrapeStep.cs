using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Game
{
    /// <summary>
    /// One frame in the life of cloth that hangs: a skirt, a cloak. Extended position-based dynamics in many small steps (Macklin et al., "Small Steps
    /// in Physics Simulation"): gravity, air and the body move the knots, the weave holds them together, and nothing is ever put anywhere by hand.
    /// Pleats are real. The net runs along their ridges and valleys; a leg that pushes takes the slack out of them, and their pressed shape draws them shut again.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Fast)]
    internal struct DrapeStep : IJob
    {
        /// <summary>A thread that never gets longer than Longest. Beyond Rest it only gives way softly.</summary>
        public struct Thread { public int A, B; public float Rest, Longest, Shortest; }

        /// <summary>A net of cloth. Ring: it closes round the body, otherwise it has two free edges.</summary>
        public struct Piece
        {
            public int First, Rows, Columns;
            public bool Ring;
            public float Side;        // 1 or -1: which side of the net is its outside
            public float4x4 Was, Now; // the bone that carries it, at the beginning and at the end of the frame
            public int Knots => Rows * Columns;
        }

        /// <summary>A part of the body the cloth lies on.</summary>
        public struct Limb { public float3 A0, B0, A1, B1; public float RadiusA, RadiusB; }

        private const float Gravity = 9.81f;
        private const float AirPush = .75f;     // half the density of air times the drag of a flat cloth
        private const float AirCarried = .7f;   // the air in and around the clothes goes along with the body
        private const float Thickness = .010f;
        private const float Fastest = 9f;
        private const float Left = -1f;         // Pressed: a limb has just let go of this knot
        private const float UnderScabbard = .0025f; // the most the scabbard moves cloth in one step
        private const float PressedFlat = .75f;     // under the scabbard the cloth lies on the leg itself, with no air between
        private const float StaysOn = 90f, FallenFriction = 1f; // per second squared: how strongly cloth stays on the legs of somebody who has fallen
        private const float WeaveGives = 60000f, OpenGives = 60f, SkewGives = 1500f; // per second squared: a thread, a pleat drawn open, cloth pulled askew

        public float Time, Clock, Floor;
        public int Steps;
        public bool Lying;                      // the body has fallen: what is stitched to stand below the belt only lies there now
        public float Fallen;                    // 0 standing, 1 lying: then the cloth stays on the legs it was worn on instead of pouring off them
        public float Weight, Stiffness, Pleats, Rub, Calm, Friction, Swallowed, Fall;
        public Piece Net;
        public Limb Scabbard;                   // worn over the cloth, holds it in. No radius: none

        [ReadOnly] public NativeArray<Thread> Along, Round, Askew;
        [ReadOnly] public NativeArray<Limb> Limbs;
        [ReadOnly] public NativeArray<float3> Cut;         // every knot as the garment was sewn, seen from the bone that carries it
        [ReadOnly] public NativeArray<quaternion> CutTurn;
        [ReadOnly] public NativeArray<quaternion> FromLook;
        [ReadOnly] public NativeArray<float> Free;         // 0: sewn to the body, 1: loose
        [ReadOnly] public NativeArray<float> Stitched;     // how strongly the stitching below the belt keeps it in place (per second squared)
        [ReadOnly] public NativeArray<float> Depth;        // how far it stands out between its two neighbours: a ridge, or below 0 a valley
        [ReadOnly] public NativeArray<float3> Worn;        // where the legs would carry every knot, as if it were sewn to them. Only read when Fallen
        [ReadOnly] public NativeArray<float3> WornAlong;   // the way the leg points there
        [ReadOnly] public NativeArray<float> Reach;        // cloth between this knot and the sewn one above it
        public NativeArray<float3> At, Speed, Before, Out, Contact, ContactSpeed;
        public NativeArray<float> Pressed;
        public NativeArray<quaternion> Turn;

        public void Execute()
        {
            float h = Time / math.max(1, Steps);
            for (int step = 1; step <= Steps; step++)
            {
                float t = step / (float)Steps;
                FaceOut(Net);
                Move(Net, h, t);
                float open = Soft(OpenGives, h), weave = Soft(WeaveGives, h), skew = Soft(SkewGives, h);
                for (int i = 0; i < Along.Length; i++) Hold(Along[i], 0f, 0f, weave);
                for (int i = 0; i < Round.Length; i++) Hold(Round[i], open, 0f, weave);
                for (int i = 0; i < Askew.Length; i++) Hold(Askew[i], skew, skew, 0f);
                KeepShape(Net, h);
                for (int i = Along.Length - 1; i >= 0; i--) Hold(Along[i], 0f, 0f, weave);
                // The weave and the body, in turn, until both are content: the cloth slides over a raised heel instead of being drawn out by it.
                for (int again = 0; again < 3; again++)
                {
                    if (again > 0) for (int i = 0; i < Along.Length; i++) Hold(Along[i], 0f, 0f, 1f);
                    HangFromTop(Net);
                    LieOnBody(Net, t);
                }
                // Below the belt the weave has the last word: a thigh that comes up high may press into the cloth there, but must not draw it out.
                for (int i = 0; i < Net.Columns * 2; i++) Hold(Along[i], 0f, 0f, 1f);
                FindSpeed(h);
            }
            TurnKnots(Net);
        }

        /// <summary>How much of an error a spring of this strength takes away in one step, for a pair of equal knots.</summary>
        private static float Soft(float strength, float h) => 1f / (1f + 1f / (2f * strength * h * h));

        private void Move(in Piece piece, float h, float t)
        {
            float3 breeze = new float3(math.sin(Clock * .7f) + .5f * math.sin(Clock * 1.9f), 0f, math.cos(Clock * .53f)) * (Lying ? 0f : .35f);
            float air = AirPush / Weight;
            for (int i = piece.First; i < piece.First + piece.Knots; i++)
            {
                float3 from = math.transform(piece.Was, Cut[i]), to = math.transform(piece.Now, Cut[i]), sewn = math.lerp(from, to, t);
                Before[i] = At[i];
                Pressed[i] = Pressed[i] > 0f ? Left : 0f;
                if (Free[i] <= 0f) { At[i] = sewn; continue; }
                float3 carried = (to - from) / Time, v = Speed[i];
                v.y -= Gravity * math.lerp(Fall, 1f, Fallen) * h;
                // The air pushes only against the flat of the cloth, and the lighter the cloth the more it gives way.
                float against = math.dot(breeze + carried * AirCarried - v, Out[i]), push = air * math.abs(against) * h;
                v += Out[i] * (against * push / (1f + push));
                // What is worn beneath and the other folds hold back whatever flies up or out, and hardly what falls.
                float3 held = carried - v;
                held.y *= held.y > 0f ? .25f : 2f;
                v += held * (Calm * h / (1f + Calm * h));
                if (!Lying) v += (sewn - At[i]) * (Stitched[i] * h);
                if (Fallen > 0f) v += WornAlong[i] * (math.dot(Worn[i] - At[i], WornAlong[i]) * StaysOn * Fallen * h); // only along the leg: how it lies there is left to its weight
                At[i] += v * h;
            }
        }

        private void Hold(in Thread thread, float gives, float resists, float atEnd)
        {
            float3 line = At[thread.B] - At[thread.A];
            float now = math.length(line), a = Free[thread.A], b = Free[thread.B];
            if (now < 1e-5f || a + b <= 0f) return;
            float fix = 0f;
            if (now > thread.Longest) fix = (now - thread.Longest) * math.max(atEnd, gives) + (thread.Longest - thread.Rest) * gives;
            else if (now > thread.Rest) fix = (now - thread.Rest) * gives;
            else if (now < thread.Shortest) fix = (now - thread.Shortest) * math.max(resists, .02f);
            else return;
            line *= fix / (now * (a + b));
            At[thread.A] += line * a;
            At[thread.B] -= line * b;
        }

        /// <summary>Pressed pleats draw together, and cloth does not like to bend. Both are weak against a leg and weaker the heavier the cloth.</summary>
        private void KeepShape(in Piece piece, float h)
        {
            float press = Pleats * math.lerp(1f, .15f, Fallen) / Weight * h * h, bend = Stiffness / Weight * h * h;
            press /= 1f + 1.5f * press;
            bend /= 1f + 1.5f * bend;
            int n = piece.Columns;
            for (int r = 1; r < piece.Rows; r++)
            for (int c = 0; c < n; c++)
            {
                int i = piece.First + r * n + c;
                if (piece.Ring || c > 0 && c < n - 1)
                {
                    int a = i - c + (c + n - 1) % n, b = i - c + (c + 1) % n;
                    float3 fix = Out[i] * ((math.dot(At[i] - (At[a] + At[b]) * .5f, Out[i]) - Depth[i]) * press);
                    At[i] -= fix;
                    At[a] += fix * .5f;
                    At[b] += fix * .5f;
                }
                if (r == piece.Rows - 1) continue;
                float3 off = (At[i] - (At[i - n] + At[i + n]) * .5f) * bend;
                At[i] -= off * Free[i];
                At[i - n] += off * (.5f * Free[i - n]);
                At[i + n] += off * .5f;
            }
        }

        /// <summary>No knot can be farther from where the cloth is sewn than there is cloth between.</summary>
        private void HangFromTop(in Piece piece)
        {
            for (int i = piece.First + piece.Columns; i < piece.First + piece.Knots; i++)
            {
                float3 top = At[piece.First + (i - piece.First) % piece.Columns], line = At[i] - top;
                float far = math.length(line);
                if (far > Reach[i]) At[i] = top + line * (Reach[i] / far);
            }
        }

        private void LieOnBody(in Piece piece, float t)
        {
            int n = piece.Columns;
            float3 middle = piece.Now.c3.xyz;
            // First the cloth between the knots, then the knots themselves.
            for (int r = 1; r < piece.Rows; r++)
            for (int c = 0; c < (piece.Ring ? n : n - 1); c++)
            {
                int a = piece.First + r * n + c, b = a - c + (c + 1) % n, d = a - n, e = b - n;
                float3 centre = (At[a] + At[b] + At[d] + At[e]) * .25f;
                for (int k = 0; k < Limbs.Length; k++)
                {
                    float3 gap = centre - Nearest(centre, Limbs[k], t, out float radius, out float3 speed);
                    float away = math.length(gap);
                    if (away >= radius || away < 1e-4f) continue;
                    float3 way = gap / away, push = way * (radius - away);
                    centre += push;
                    Push(a, push, way, speed); Push(b, push, way, speed); Push(d, push, way, speed); Push(e, push, way, speed);
                }
            }
            for (int i = piece.First + n; i < piece.First + piece.Knots; i++)
            {
                float room = 1f;
                if (Scabbard.RadiusA > 0f && !Lying)
                {
                    float3 inward = middle - At[i];
                    inward.y = 0f;
                    inward = math.normalizesafe(inward);
                    float3 gap = At[i] - Nearest(At[i], Scabbard, t, out float radius, out float3 speed);
                    float ahead = math.dot(gap, inward), aside = math.lengthsq(gap) - ahead * ahead;
                    if (aside < radius * radius && ahead > -.12f && ahead < radius)
                    {
                        float need = math.sqrt(radius * radius - aside) - ahead;
                        if (need > 0f) { Push(i, inward * math.min(need, UnderScabbard), inward, speed); room = PressedFlat; }
                    }
                }
                for (int k = 0; k < Limbs.Length; k++)
                {
                    float3 gap = At[i] - Nearest(At[i], Limbs[k], t, out float radius, out float3 speed);
                    float away = math.length(gap);
                    radius *= room;
                    if (away >= radius || away < 1e-4f) continue;
                    float3 way = gap / away;
                    Push(i, way * (radius - away), way, speed);
                }
                if (At[i].y < Floor) Push(i, new float3(0f, Floor - At[i].y, 0f), math.up(), float3.zero);
            }
        }

        private void Push(int i, float3 push, float3 way, float3 speed)
        {
            if (Free[i] <= 0f) return;
            At[i] += push;
            Pressed[i] = math.max(0f, Pressed[i]) + math.length(push);
            Contact[i] = way;
            ContactSpeed[i] = speed;
        }

        /// <summary>
        /// What the knots did is their speed. A limb takes the cloth along but never throws it: cloth leaves the body no faster than it came or than the limb itself moves.
        /// </summary>
        private void FindSpeed(float h)
        {
            float3 body = (Net.Now.c3.xyz - Net.Was.c3.xyz) / Time;
            for (int i = 0; i < At.Length; i++)
            {
                float3 v = (At[i] - Before[i]) / h;
                if (Pressed[i] == Left)
                {
                    float thrown = math.dot(v - body, Contact[i]);
                    if (thrown > 0f) v -= Contact[i] * (thrown * Swallowed); // the push of a limb dies in the folds
                }
                if (Pressed[i] > 0f)
                {
                    float3 past = v - ContactSpeed[i];
                    float leaving = math.dot(past, Contact[i]);
                    float3 slide = past - Contact[i] * leaving;
                    float slides = math.length(slide), grip = math.min(slides, math.lerp(Friction, FallenFriction, Fallen) * Pressed[i] / h);
                    if (slides > 1e-5f) slide *= 1f - grip / slides;
                    v = ContactSpeed[i] + slide + Contact[i] * math.min(leaving, math.max(0f, math.dot(Speed[i] - ContactSpeed[i], Contact[i])));
                }
                float fast = math.length(v);
                Speed[i] = fast > Fastest ? v * (Fastest / fast) : v;
            }
            float rub = math.min(.25f, Rub * h);
            for (int i = 0; i < Along.Length; i++) RubTogether(Along[i], rub);
            for (int i = 0; i < Round.Length; i++) RubTogether(Round[i], rub);
        }

        private void RubTogether(in Thread thread, float share)
        {
            float3 fix = (Speed[thread.B] - Speed[thread.A]) * share;
            Speed[thread.A] += fix * Free[thread.A];
            Speed[thread.B] -= fix * Free[thread.B];
        }

        private float3 Nearest(float3 p, in Limb limb, float t, out float radius, out float3 speed)
        {
            float3 a = math.lerp(limb.A0, limb.A1, t), line = math.lerp(limb.B0, limb.B1, t) - a;
            float s = math.saturate(math.dot(p - a, line) / math.max(1e-6f, math.lengthsq(line)));
            radius = math.lerp(limb.RadiusA, limb.RadiusB, s) + Thickness;
            speed = math.lerp(limb.A1 - limb.A0, limb.B1 - limb.B0, s) / Time;
            return a + line * s;
        }

        /// <summary>Which way is out of the cloth, at every knot.</summary>
        private void FaceOut(in Piece piece)
        {
            for (int r = 0; r < piece.Rows; r++)
            for (int c = 0; c < piece.Columns; c++)
                Out[piece.First + r * piece.Columns + c] = Look(At, piece, r, c, out float3 along, out float3 face) ? face : math.normalizesafe(math.rotate(piece.Now, Cut[piece.First + r * piece.Columns + c] * new float3(1f, 0f, 1f)));
        }

        /// <summary>A knot faces the way the cloth around it lies.</summary>
        private void TurnKnots(in Piece piece)
        {
            quaternion carrier = new quaternion(math.orthonormalize(new float3x3(piece.Now)));
            for (int r = 0; r < piece.Rows; r++)
            for (int c = 0; c < piece.Columns; c++)
            {
                int i = piece.First + r * piece.Columns + c;
                if (Free[i] <= 0f) Turn[i] = math.mul(carrier, CutTurn[i]); // the whole sewn ring moves as one
                else if (Look(At, piece, r, c, out float3 along, out float3 face)) Turn[i] = math.mul(quaternion.LookRotation(along, face), FromLook[i]);
            }
        }

        /// <summary>From one fold to the same place of the next, so that a pleat that opens does not swing its ridge about.</summary>
        public static bool Look(in NativeArray<float3> at, in Piece piece, int r, int c, out float3 along, out float3 face)
        {
            int n = piece.Columns, row = piece.First + r * n, a = piece.Ring ? (c + n - 2) % n : math.max(0, c - 2), b = piece.Ring ? (c + 2) % n : math.min(n - 1, c + 2);
            along = math.normalizesafe(at[piece.First + math.min(piece.Rows - 1, r + 1) * n + c] - at[piece.First + math.max(0, r - 1) * n + c]);
            face = math.cross(along, at[row + b] - at[row + a]);
            bool clear = math.lengthsq(face) > 1e-7f && math.lengthsq(along) > .5f;
            if (clear) face = math.normalize(face) * piece.Side;
            return clear;
        }
    }
}
