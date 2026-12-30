// The cloth of Ren's bag: one square cloth, simulated from the knotted bundle until it lies open round what was in it.
// It is tied here first, laid against the user's model (form.txt, from make_bag.py), and then untied by two hands. What the hands do is written with it, so that in the game they are where the cloth is held.
// x to Ren's right, y up, z away from him; metres; the bundle stands on the ground at 0.
// Usage: dotnet run bag_cloth.cs -- <form.txt> <out.bin>
using System.Globalization;
using System.Numerics;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var watch = System.Diagnostics.Stopwatch.StartNew();
string[] lines = File.ReadAllLines(args[0]);
Bag.Read(lines);
var bag = new Bag();
Console.WriteLine("cloth from the middle to the neck: " + string.Join(" ", Enumerable.Range(0, 8).Select(i => Bag.ToNeck(new Vector2(MathF.Cos(i * MathF.PI / 4f), MathF.Sin(i * MathF.PI / 4f))).ToString("0.000"))));
// For trying out how it is untied: with a third argument the tied bundle is kept there, and taken from there the next time.
if (args.Length > 2 && File.Exists(args[2])) bag.Tied(args[2]); else { bag.Tie(); if (args.Length > 2) bag.Keeps(args[2]); }
Console.WriteLine($"tied {watch.Elapsed.TotalSeconds:0.0} s");
bag.Untie();
bag.Write(args[1]);
Console.WriteLine($"done {watch.Elapsed.TotalSeconds:0.0} s");

sealed class Bag
{
    // The cloth.
    const int N = 85, Count = N * N;
    const float Half = .42f, Cell = 2f * Half / (N - 1), Hollow = .055f, Dt = 1f / 720f, Ground = .003f;
    // The user's bundle: how far it reaches from its middle in every direction, up to the neck.
    const int Around = 72, Rows = 36;
    static readonly float[] Reach = new float[Around * Rows];
    static readonly Vector3 Heart = new(0f, .085f, 0f);
    const float Neck = .180f, Core = .206f;   // heights of the neck and of the middle of the knot

    // What is seen, in seconds: the knot is undone, both ears drawn aside, the hands go over to the two other corners and draw those, all comes to rest.
    const float Undone = 2.0f, Aside = 3.3f, Over = 3.85f, Drawn = 5.1f, Rests = 5.6f;
    const int Rate = 12;

    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    static float Mix(float a, float b, float t) => a + (b - a) * t;
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    public static void Read(string[] lines)
    {
        for (int i = 0; i < Reach.Length; i++) Reach[i] = F(lines[i]);
    }

    static float ReachOf(Vector3 d)
    {
        float a = (MathF.Atan2(d.Z, d.X) / (2f * MathF.PI) + 1f) % 1f * Around, b = Math.Clamp(MathF.Acos(Math.Clamp(d.Y, -1f, 1f)) / MathF.PI * Rows - .5f, 0f, Rows - 1.001f);
        int i = (int)a % Around, k = (int)b, j = (i + 1) % Around; float f = a - (int)a, g = b - k;
        return Mix(Mix(Reach[k * Around + i], Reach[k * Around + j], f), Mix(Reach[(k + 1) * Around + i], Reach[(k + 1) * Around + j], f), g);
    }

    readonly Vector3[] p = new Vector3[Count], was = new Vector3[Count], v = new Vector3[Count];
    readonly float[] mx = new float[Count], mz = new float[Count], rho = new float[Count], neckAt = new float[Count], free = new float[Count];
    readonly int[] corner = new int[Count]; // 0 right, 1 far, 2 left, 3 near
    readonly List<(int A, int B, float Long, float Soft)> links = new();
    (int A, int B, float Long, float Soft)[] held = null!;
    readonly Random dice = new(7);

    public Bag()
    {
        float r = MathF.Sqrt(.5f);
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
        {
            int k = j * N + i; float a = i * Cell - Half, b = j * Cell - Half;
            // It lies with its corners to the sides, not quite even.
            (mx[k], mz[k]) = ((a - b) * r, (a + b) * r);
            // Its edges are cut a little inwards: the corners are long enough for a knot, and open it does not cover the whole mat.
            float d2 = mx[k] * mx[k] + mz[k] * mz[k], turned = d2 < 1e-9f ? 0f : 2f * mx[k] * mz[k] / d2, cut = 1f - Hollow * turned * turned * Smooth(.12f, Half, MathF.Sqrt(d2)); (mx[k], mz[k]) = (mx[k] * cut, mz[k] * cut);
            rho[k] = MathF.Sqrt(mx[k] * mx[k] + mz[k] * mz[k]);
            corner[k] = MathF.Abs(mx[k]) >= MathF.Abs(mz[k]) ? mx[k] >= 0f ? 0 : 2 : mz[k] >= 0f ? 1 : 3;
            neckAt[k] = ToNeck(new Vector2(mx[k], mz[k]));
            p[k] = new Vector3(mx[k], Ground + .001f * (float)dice.NextDouble(), mz[k]);
        }
        void Link(int i, int j, int di, int dj, float soft)
        {
            int a = i + di, b = j + dj;
            if (a < 0 || b < 0 || a >= N || b >= N) return;
            int x = j * N + i, y = b * N + a;
            links.Add((x, y, new Vector2(mx[x] - mx[y], mz[x] - mz[y]).Length(), soft));
        }
        for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
        {
            Link(i, j, 1, 0, 0f); Link(i, j, 0, 1, 0f);
            Link(i, j, 1, 1, 2e-5f); Link(i, j, -1, 1, 2e-5f);
            Link(i, j, 2, 0, Bend); Link(i, j, 0, 2, Bend);
            Link(i, j, 4, 0, Bend * 5f); Link(i, j, 0, 4, Bend * 5f);
        }
        held = links.ToArray();
        // In any order but the same: a cloth worked through from one side would be drawn to it.
        for (int i = held.Length - 1; i > 0; i--) { int j = dice.Next(i + 1); (held[i], held[j]) = (held[j], held[i]); }
    }

    const float Bend = 1.6e-3f;

    /// <summary>How much cloth lies between the middle of the bottom and the neck, that way.</summary>
    public static float ToNeck(Vector2 way)
    {
        if (way.Length() < 1e-5f) return .35f;
        way = Vector2.Normalize(way);
        float sum = 0f; Vector3 before = new(0f, 0f, 0f);
        for (int i = 1; i <= 60; i++)
        {
            float a = i / 60f * 3.0f; var d = new Vector3(way.X * MathF.Sin(a), -MathF.Cos(a), way.Y * MathF.Sin(a));
            Vector3 at = Heart + d * ReachOf(d);
            if (at.Y > Neck - .004f && a > 1.6f) break;
            sum += Vector3.Distance(at, before); before = at;
        }
        return sum + MathF.Max(0f, new Vector2(before.X, before.Z).Length() - .02f);
    }

    // ------------------------------------------------ the two ears
    /// <summary>The course of one ear from the neck to its tip, for the right one; the left one is the same turned half round. Two bows that hang in each other: that is a square knot.</summary>
    /// <param name="loose">The knot is given room.</param>
    /// <param name="slack">Metres of cloth drawn out of it as a loop at the side, until the tip has slipped through.</param>
    static Vector3[] Course(float loose, float slack, float side)
    {
        float h = Mix(.0105f, .019f, loose), bow = Mix(.015f, .026f, loose), up = .012f * loose, b = slack * .5f;
        Vector3[] c =
        {
            new(.010f, Neck - Core, .000f),
            new(.020f + b * .45f, -.012f + up + b * .10f, -.006f - b * .10f),
            new(.026f + b, -.010f + up + b * .16f, -.012f - b * .02f),
            new(.022f + b * .45f, -.009f + up + b * .22f, -.012f + b * .06f),
            new(.002f, -h + up, -h),
            new(-bow, up, 0f),
            new(.002f, h + up, h),
            new(.026f, h * 1.1f + up, h * .8f),
            new(.058f, h + .008f + up, .010f),
            new(.100f, h + .006f + up, .004f),
            new(.150f, h - .012f + up, -.004f),
            new(.260f, h - .050f + up, -.010f),
        };
        // Not a mirror: one hangs lower than the other.
        if (side < 0f) for (int i = 8; i < c.Length; i++) c[i] += new Vector3(-.004f * (i - 7), .006f * (i - 7), .008f * (i - 7));
        for (int i = 0; i < c.Length; i++) c[i] = new Vector3(c[i].X * side, c[i].Y + Core, c[i].Z * side);
        // Smooth, and even steps along it.
        var fine = new List<Vector3>();
        for (int i = 0; i + 1 < c.Length; i++) for (int k = 0; k < 10; k++)
        {
            Vector3 a = c[Math.Max(0, i - 1)], q = c[i], d = c[i + 1], e = c[Math.Min(c.Length - 1, i + 2)]; float t = k / 10f;
            fine.Add(.5f * (2f * q + (d - a) * t + (2f * a - 5f * q + 4f * d - e) * t * t + (3f * q - a - 3f * d + e) * t * t * t));
        }
        var even = new Vector3[Steps]; float gone = 0f; int n = 0;
        for (int i = 0; i + 1 < fine.Count && n < Steps; i++)
        {
            float l = Vector3.Distance(fine[i], fine[i + 1]);
            while (n < Steps && n * Step <= gone + l) even[n++] = Vector3.Lerp(fine[i], fine[i + 1], (n * Step - Step - gone + Step) / MathF.Max(l, 1e-6f));
            gone += l;
        }
        for (; n < Steps; n++) even[n] = even[n - 1] + new Vector3(side * Step, 0f, 0f);
        return even;
    }
    const int Steps = 90; const float Step = .0035f;

    readonly Vector3[][] course = new Vector3[2][];

    /// <summary>Where a piece of an ear belongs: gathered in the knot, a folded leaf behind it.</summary>
    Vector3 InEar(int k, float slack)
    {
        int which = corner[k] == 0 ? 0 : 1; float side = which == 0 ? 1f : -1f;
        float along = MathF.Abs(mx[k]) - neckAt[k] * .985f, across = mz[k] * side;
        float x = Math.Clamp(along / Step, 0f, Steps - 2.001f); int i = (int)x;
        Vector3[] c = course[which];
        Vector3 at = Vector3.Lerp(c[i], c[i + 1], x - i), t = Vector3.Normalize(c[Math.Min(Steps - 1, i + 3)] - c[Math.Max(0, i - 2)]);
        Vector3 flat = Vector3.Cross(t, Vector3.UnitY); if (flat.LengthSquared() < .02f) flat = new Vector3(0f, 0f, side); flat = Vector3.Normalize(flat); Vector3 thick = Vector3.Cross(flat, t);
        float wide = MathF.Max(.004f, Bag.Half * 1.41421f - MathF.Abs(mx[k])), w = across / wide; // -1..1 from one edge to the other
        float leaf = Smooth(.062f, .105f, along + slack * -.0f) * (1f - Smooth(0f, .10f, slack)); // out of the knot it opens like a leaf
        float size = MathF.Min(wide * .62f, Mix(.0095f, .034f, leaf)), folds = Mix(3.4f, 1.2f, leaf);
        float fold = MathF.Asin(MathF.Sin(w * folds * MathF.PI)) / (MathF.PI * .5f);
        return at + flat * (size * (leaf * .45f * fold + (1f - leaf * .45f) * w)) + thick * (Mix(.0085f, .0055f, leaf) * fold - leaf * .012f * w * w);
    }

    /// <summary>The two other corners are crumpled into the heart of the knot.</summary>
    Vector3 InHeart(int k)
    {
        float s = MathF.Abs(mz[k]) - neckAt[k] * .985f, side = MathF.Sign(mz[k]), w = mx[k] / MathF.Max(.004f, Bag.Half * 1.41421f - MathF.Abs(mz[k]));
        float zig = MathF.Asin(MathF.Sin(s / .030f * MathF.PI - MathF.PI * .5f)) / MathF.PI + .5f;
        return new Vector3(w * .011f, Neck + .002f + .034f * zig, side * (.004f + .012f * MathF.Min(1f, s / .16f)) + .004f * MathF.Sin(w * 9f));
    }

    // ------------------------------------------------ what holds and hinders it
    float full = 1f, ringWide = 9f, ringHigh, ringPull, tail, heart, onForm, drag = 4f, near = .0075f, gravity = 9.8f, rub = .4f, foot, spread, creeps;
    readonly Vector3[] form = new Vector3[Count]; readonly bool[] outside = new bool[Count];
    readonly float[] grip = new float[Count]; readonly Vector3[] gripAt = new Vector3[Count];
    float slackNow;

    void Tick()
    {
        for (int k = 0; k < Count; k++)
        {
            was[k] = p[k];
            v[k] *= 1f - drag * Dt; v[k].Y -= gravity * Dt;
            float fast = v[k].Length(); if (fast > 2f) v[k] *= 2f / fast;
            // Drawn open, the cloth beside the corners turns outwards with them.
            if (spread > 0f && p[k].Y > .014f)
            {
                float edge = Half - MathF.Max(MathF.Abs(k % N * Cell - Half), MathF.Abs(k / N * Cell - Half)), from = MathF.Sqrt(p[k].X * p[k].X + p[k].Z * p[k].Z), much = spread * (1f - Smooth(.03f, .14f, edge)) * (1f - Smooth(.23f, .29f, from)) * Dt;
                v[k] += new Vector3(mx[k] / rho[k] * much, much * .35f, mz[k] / rho[k] * much);
            }
            p[k] += v[k] * Dt;
            // Let go, heavy cloth creeps back a little and lies in folds.
            if (creeps > 0f) { float r = MathF.Sqrt(p[k].X * p[k].X + p[k].Z * p[k].Z), back = 1f - creeps * Dt * Smooth(.03f, .24f, r); p[k].X *= back; p[k].Z *= back; was[k].X *= back; was[k].Z *= back; }
        }
        Near();
        foreach (var l in held)
        {
            Vector3 d = p[l.B] - p[l.A]; float len = d.Length(); if (len < 1e-7f) continue;
            float off = len - l.Long;
            if (l.Soft > 0f && l.Soft < 1e-4f && off > 0f) off *= 1f;
            float much = off / (2f + l.Soft / (Dt * Dt) * .02f) / len;
            d *= much; p[l.A] += d; p[l.B] -= d;
        }
        Apart();
        for (int k = 0; k < Count; k++)
        {
            float beyond = rho[k] - neckAt[k];
            // The neck, held together.
            if (ringPull > 0f && beyond > -.030f)
            {
                float in_ = MathF.Max(0f, -beyond), most = ringWide + in_ * .9f, r = MathF.Sqrt(p[k].X * p[k].X + p[k].Z * p[k].Z);
                if (r > most && beyond < .03f) { float s = Mix(1f, most / r, ringPull); p[k].X *= s; p[k].Z *= s; }
                if (MathF.Abs(beyond) < .012f) p[k].Y += (ringHigh + beyond * .5f - p[k].Y) * .10f * ringPull;
            }
            if (tail > 0f && beyond > 0f && (corner[k] & 1) == 0) p[k] += (InEar(k, slackNow) - p[k]) * (tail * Smooth(0f, .02f, beyond));
            if (heart > 0f && beyond > 0f && (corner[k] & 1) == 1) p[k] += (InHeart(k) - p[k]) * (heart * Smooth(0f, .02f, beyond));
            if (onForm > 0f && outside[k]) p[k] += (form[k] - p[k]) * onForm;
            if (grip[k] > 0f) p[k] += (gripAt[k] - p[k]) * grip[k];
            Things(k);
            if (p[k].Y < Ground)
            {
                p[k].Y = Ground;
                // It sticks until it is drawn hard enough; the things in it weigh its bottom down.
                float dx = p[k].X - was[k].X, dz = p[k].Z - was[k].Z, off = MathF.Sqrt(dx * dx + dz * dz), stick = rho[k] < foot ? 1f : rub * 5e-4f, goes = off <= stick ? 0f : 1f - stick / off;
                p[k].X = was[k].X + dx * goes; p[k].Z = was[k].Z + dz * goes;
            }
        }
        for (int k = 0; k < Count; k++) v[k] = (p[k] - was[k]) / Dt;
    }

    /// <summary>What is in it. Full it fills the user's bundle; when the cloth is opened it sinks down to a few small things in the middle.</summary>
    void Things(int k)
    {
        const float bottom = .125f;
        float r = MathF.Sqrt(p[k].X * p[k].X + p[k].Z * p[k].Z);
        if (rho[k] < bottom + .02f) { float lies = rho[k] < Mix(.085f, bottom, full) ? .5f : .1f * full; if (r < bottom + .02f && p[k].Y > .010f) p[k].Y = Mix(p[k].Y, .010f, lies); return; }
        Vector3 d = p[k] - Heart * Mix(.30f, 1f, full); float len = d.Length(); if (len < 1e-5f) return;
        Vector3 way = d / len; float far = ReachOf(way) - .007f;
        // An even heap when it is open.
        float a = .135f, b = .022f, heap = 1f / MathF.Sqrt((way.X * way.X + way.Z * way.Z) / (a * a) + way.Y * way.Y / (b * b));
        far = Mix(heap, far, full);
        if (len < far) p[k] += way * MathF.Min(far - len, .0012f);
    }

    // ------------------------------------------------ cloth on cloth
    readonly List<(int A, int B)> close = new(); int age = 99; readonly Dictionary<(int, int, int), int> first = new(); readonly int[] next = new int[Count];

    void Near()
    {
        if (++age < 6) return;
        age = 0; close.Clear(); first.Clear(); const float size = .0125f;
        (int, int, int) Of(Vector3 q) => ((int)MathF.Floor(q.X / size), (int)MathF.Floor(q.Y / size), (int)MathF.Floor(q.Z / size));
        for (int k = 0; k < Count; k++)
        {
            (int x, int y, int z) = Of(p[k]);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++)
            {
                if (!first.TryGetValue((x + a, y + b, z + c), out int o)) continue;
                for (; o >= 0; o = next[o])
                {
                    int di = Math.Abs(k % N - o % N), dj = Math.Abs(k / N - o / N);
                    if (di + dj > 1 && Vector3.DistanceSquared(p[k], p[o]) < size * size) close.Add((o, k));
                }
            }
            next[k] = first.TryGetValue((x, y, z), out int was_) ? was_ : -1; first[(x, y, z)] = k;
        }
    }

    void Apart()
    {
        foreach ((int a, int b) in close)
        {
            Vector3 d = p[b] - p[a]; float l = d.LengthSquared(), least = near * MathF.Min(free[a], free[b]);
            if (l >= least * least || l < 1e-12f) continue;
            l = MathF.Sqrt(l); d *= (least - l) * .5f / l * .8f; p[a] -= d; p[b] += d;
            // They rub on each other.
            Vector3 slides = (p[b] - was[b] - (p[a] - was[a])) * rub * .3f; p[a] += slides; p[b] -= slides;
        }
    }

    void Tight(float knot) { for (int k = 0; k < Count; k++) free[k] = Mix(1f, .42f, knot * Smooth(-.09f, -.01f, rho[k] - neckAt[k])); }

    // ------------------------------------------------ tying it
    public void Tie()
    {
        Tight(0f); drag = 8f;
        const float gather = 2.6f, knots = 1.2f, lays = 1.6f;
        for (float t = 0f; t < gather; t += Dt)
        {
            float s = Smooth(0f, gather * .9f, t);
            (ringPull, ringWide, ringHigh) = (Smooth(0f, .1f, t), Mix(.36f, .020f, s), Mix(.005f, Neck, MathF.Sin(s * MathF.PI * .5f)));
            Tight(s);
            // The corners are led up with it, or they would hang down outside.
            for (int k = 0; k < Count; k++)
            {
                float beyond = rho[k] - neckAt[k]; if (beyond < .01f) { grip[k] = 0f; continue; }
                float r = ringWide + .15f * beyond * (1f - s) + .010f; (grip[k], gripAt[k]) = (.02f, new Vector3(mx[k] / rho[k] * r, ringHigh + beyond * .95f, mz[k] / rho[k] * r));
            }
            Tick();
        }
        Array.Clear(grip);
        for (float t = 0f; t < knots; t += Dt)
        {
            slackNow = 0f; course[0] = Course(0f, 0f, 1f); course[1] = Course(0f, 0f, -1f); (tail, heart) = (.06f * Smooth(0f, knots, t), .06f * Smooth(0f, knots * .6f, t)); Tick();
        }
        // The outermost cloth lies where the user's bundle has its cloth, folds and all.
        for (float t = 0f; t < lays; t += Dt)
        {
            if ((int)(t / Dt) % 60 == 0) Outside();
            (tail, heart, onForm) = (.10f, .06f, .05f * Smooth(0f, .5f, t)); drag = 20f; Tick();
        }
    }

    public void Keeps(string file) { using var to = new BinaryWriter(File.Create(file)); foreach (Vector3 q in p) { to.Write(q.X); to.Write(q.Y); to.Write(q.Z); } }
    public void Tied(string file) { using var from = new BinaryReader(File.OpenRead(file)); for (int k = 0; k < Count; k++) p[k] = new Vector3(from.ReadSingle(), from.ReadSingle(), from.ReadSingle()); }

    void Outside()
    {
        // Seen from the middle: whatever has nothing further out in its direction.
        const int a = 90, b = 45; var most = new float[a * b]; var cell = new int[Count]; var far = new float[Count];
        for (int k = 0; k < Count; k++)
        {
            Vector3 d = p[k] - Heart; far[k] = d.Length(); d /= far[k];
            cell[k] = Math.Min(b - 1, (int)(MathF.Acos(Math.Clamp(d.Y, -1f, 1f)) / MathF.PI * b)) * a + (int)((MathF.Atan2(d.Z, d.X) / (2f * MathF.PI) + 1f) % 1f * a) % a;
            most[cell[k]] = MathF.Max(most[cell[k]], far[k]);
        }
        for (int k = 0; k < Count; k++)
        {
            outside[k] = far[k] > most[cell[k]] - .007f && rho[k] < neckAt[k] - .012f && p[k].Y > .012f;
            if (outside[k]) { Vector3 d = Vector3.Normalize(p[k] - Heart); form[k] = Heart + d * ReachOf(d); }
        }
    }

    // ------------------------------------------------ untying it
    readonly List<Vector3[]> frames = new(); readonly List<(Vector3 L, Vector3 R)> hands = new();

    int Material(float x, float z) { int best = 0; float least = 9f; for (int k = 0; k < Count; k++) { float d = (mx[k] - x) * (mx[k] - x) + (mz[k] - z) * (mz[k] - z); if (d < least) (best, least) = (k, d); } return best; }

    sealed class Hold { public int At; public Vector3 From; public Vector3[] Off = null!; public int[] All = null!; }
    Hold? left, right;

    Hold Takes(int at, float wide)
    {
        var all = Enumerable.Range(0, Count).Where(k => MathF.Abs(mx[k] - mx[at]) < wide && MathF.Abs(mz[k] - mz[at]) < wide).ToArray();
        return new Hold { At = at, From = p[at], All = all, Off = all.Select(k => p[k] - p[at]).ToArray() };
    }
    void Leads(Hold h, Vector3 to, float firm) { for (int i = 0; i < h.All.Length; i++) { grip[h.All[i]] = firm; gripAt[h.All[i]] = to + h.Off[i]; } }

    static Vector3 Goes(Vector3 a, Vector3 b, float t, float lift) => Vector3.Lerp(a, b, t) + new Vector3(0f, lift * MathF.Sin(MathF.PI * t), 0f);

    public void Untie()
    {
        (drag, ringHigh, age) = (5f, Neck, 99); Array.Clear(v); Outside();
        // It has been tied for a long time: part of the folds stays in the cloth.
        for (int i = 0; i < held.Length; i++) if (held[i].Soft >= Bend) (held[i].Long, held[i].Soft) = (Mix(held[i].Long, Vector3.Distance(p[held[i].A], p[held[i].B]), (held[i].Soft > Bend * 2f ? .1f : .35f) * (1f - .8f * Smooth(0f, .04f, rho[held[i].A] - neckAt[held[i].A]))), held[i].Soft);
        Vector3 L = default, R = default; float slack = .19f; int farTip = Material(.01f, .53f), nearTip = Material(-.015f, -.54f);
        int each = (int)MathF.Round(1f / Rate / Dt), n = 0; Vector3 restL = default, restR = default;
        for (float t = 0f; t <= Rests + .5f / Rate; t += Dt, n++)
        {
            float loose = Smooth(.15f, .95f, t); slackNow = slack * Smooth(.70f, Undone, t);
            // Pulled and pushed until it gives way.
            float works = MathF.Sin(t * 11f) * Smooth(0f, .2f, t) * (1f - Smooth(.8f, 1.1f, t));
            if (t < Undone + .1f) { course[0] = Course(loose + .10f * works, slackNow, 1f); course[1] = Course(loose - .10f * works, slackNow, -1f); }
            float goes = Smooth(Undone - .12f, Undone + .25f, t);
            tail = .10f * (1f - goes); heart = .06f * (1f - Smooth(.8f, 1.7f, t)); onForm = .05f * (1f - Smooth(.1f, .8f, t));
            Tight(1f - Smooth(.9f, Aside, t));
            (ringPull, ringWide) = (1f - Smooth(1.5f, Undone + .1f, t), .020f + .035f * Smooth(.5f, Undone, t));
            rub = Mix(.4f, .35f, Smooth(1.2f, Undone, t) * (1f - Smooth(Drawn, Rests, t))); foot = Mix(.15f, .05f, Smooth(Undone + .2f, Aside, t)); creeps = .15f * Smooth(Undone + .1f, Undone + .8f, t) * (1f - Smooth(Rests - .3f, Rests, t)); spread = 12f * Smooth(Undone - .1f, Undone + .5f, t) * Mix(1f, 1f, Smooth(Aside - .5f, Aside, t)) * (1f - Smooth(Drawn, Drawn + .3f, t));
            ringHigh = Mix(Neck, .05f, Smooth(1.5f, Undone, t)); // untied it sinks into itself
            full = 1f - Smooth(2.1f, 3.9f, t);

            if (t < Undone)
            {
                // First at the roots of the ears, then at the loops that come out of the knot.
                Vector3 Of(int side) { Vector3[] c = course[side]; int apex = 0; float far = 0f; for (int i = 2; i < 34; i++) if (MathF.Abs(c[i].X) > far) (apex, far) = (i, MathF.Abs(c[i].X)); return Vector3.Lerp(new Vector3((side == 0 ? 1f : -1f) * .046f, Core + .014f + .012f * loose, 0f), c[apex], Smooth(.55f, .95f, t)); }
                (L, R) = (Of(1), Of(0)); (restL, restR) = (L, R);
            }
            else if (t < Aside + .12f)
            {
                if (right == null)
                {
                    int Apex(int c) { int best = 0; float far = 0f; for (int k = 0; k < Count; k++) if (corner[k] == c && rho[k] > neckAt[k] + .02f && MathF.Abs(mz[k]) < .03f && MathF.Abs(p[k].X) > far) (best, far) = (k, MathF.Abs(p[k].X)); return best; }
                    (right, left) = (Takes(Apex(0), .026f), Takes(Apex(2), .026f));
                }
                float s = Smooth(Undone, Aside, t), firm = .25f * (1f - Smooth(Aside, Aside + .1f, t));
                R = Goes(right.From, new Vector3(.345f, .020f, -.055f), s, .035f); L = Goes(left!.From, new Vector3(-.355f, .020f, .045f), Smooth(Undone + .05f, Aside, t), .045f);
                Leads(right, R, firm); Leads(left, L, firm); (restL, restR) = (L, R);
            }
            else
            {
                if (left != null && left.At != farTip && t < Over) { Array.Clear(grip); left = right = null; }
                if (t < Over) { float s = Smooth(Aside + .12f, Over, t); (L, R) = (Goes(restL, p[farTip], s, .10f), Goes(restR, p[nearTip], s, .10f)); }
                else
                {
                    if (left == null) (left, right) = (Takes(farTip, .024f), Takes(nearTip, .024f));
                    float firm = .25f * (1f - Smooth(Drawn, Drawn + .12f, t));
                    L = Goes(left.From, new Vector3(.045f, .022f, .340f), Smooth(Over, Drawn, t), .055f); R = Goes(right!.From, new Vector3(-.040f, .022f, -.300f), Smooth(Over + .08f, Drawn, t), .045f);
                    Leads(left, L, firm); Leads(right, R, firm);
                }
            }
            if (n % each == 0) { frames.Add(Ironed()); hands.Add((L, R)); }
            Tick();
        }
        float worst = 0f; foreach (var l in held) if (l.Soft == 0f) worst = MathF.Max(worst, Vector3.Distance(p[l.A], p[l.B]) / l.Long);
        Console.WriteLine($"frames {frames.Count}, longest thread {worst:0.00}, wide {p.Max(q => q.X) - p.Min(q => q.X):0.00} deep {p.Max(q => q.Z) - p.Min(q => q.Z):0.00} high {p.Max(q => q.Y):0.000}");
    }

    /// <summary>What is seen of it: thick cloth has no creases as fine as the threads it is counted in.</summary>
    Vector3[] Ironed()
    {
        var q = (Vector3[])p.Clone(); var o = new Vector3[Count];
        for (int round = 0; round < 2; round++)
        {
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++)
            {
                int k = j * N + i; bool a = i > 0 && i < N - 1, b = j > 0 && j < N - 1; Vector3 sum = default; int n = 0;
                if (a) { sum += q[k - 1] + q[k + 1]; n += 2; }
                if (b) { sum += q[k - N] + q[k + N]; n += 2; }
                if (!a && b) { sum = q[k - N] + q[k + N]; n = 2; } else if (a && !b) { sum = q[k - 1] + q[k + 1]; n = 2; }
                o[k] = n == 0 ? q[k] : Vector3.Lerp(q[k], sum / n, .5f);
            }
            (q, o) = (o, q);
        }
        return q;
    }

    public void Write(string file)
    {
        using var to = new BinaryWriter(File.Create(file));
        to.Write(N); to.Write(frames.Count); to.Write((float)Rate);
        foreach (var (l, r) in hands) foreach (Vector3 h in new[] { l, r }) { to.Write(h.X); to.Write(h.Y); to.Write(h.Z); }
        foreach (Vector3[] f in frames) foreach (Vector3 q in f) foreach (float c in new[] { q.X, q.Y, q.Z }) to.Write((short)Math.Clamp(MathF.Round(c * 40000f), -32767f, 32767f));
    }
}
