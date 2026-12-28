using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// A sheet and a brush for the old map: strokes that swell, thin out and run dry, thin colour that lets the paper through, and a hand that writes.
    /// Places are in points, 1024 across the sheet whatever its size in pixels; up is up.
    /// </summary>
    internal sealed class Brush
    {
        public readonly int Wide, High;
        public readonly Color[] Page;
        private readonly float _each;
        private readonly float[] _wet;
        private System.Random _hand = new System.Random(7);

        /// <param name="points">How many points the sheet is wide.</param>
        public Brush(int wide, int high, float points)
        {
            (Wide, High, _each) = (wide, high, wide / points);
            Page = new Color[wide * high];
            _wet = new float[wide * high];
        }

        public static float Noise(float x, float y, float each) => Mathf.PerlinNoise(x / each + 131f, y / each + 57f) - .5f;
        public float Any(float from, float to) => Mathf.Lerp(from, to, (float)_hand.NextDouble());
        public void Again(int seed) => _hand = new System.Random(seed);

        /// <summary>Does something at every pixel; the first two numbers are its place in points.</summary>
        public void Everywhere(Func<float, float, Color, Color> change)
        {
            for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++) Page[y * Wide + x] = change((x + .5f) / _each, (y + .5f) / _each, Page[y * Wide + x]);
        }

        /// <summary>A stroke through these points. It is round and soft where it is wet, and shows the paper where the brush runs dry.</summary>
        /// <param name="wide">Half its breadth, asked with 0 at its beginning and 1 at its end.</param>
        /// <param name="dry">0 full of ink, 1 nearly empty at the end.</param>
        public void Stroke(IList<Vector2> through, Func<float, float> wide, Color ink, float strong = 1f, float dry = .3f)
        {
            List<Vector2> way = Curve(through);
            float long_ = 0f, been = 0f, most = 0f;
            Vector2 low = way[0], high = way[0];
            for (int i = 0; i < way.Count; i++) { if (i > 0) long_ += (way[i] - way[i - 1]).magnitude; (low, high) = (Vector2.Min(low, way[i]), Vector2.Max(high, way[i])); }
            for (int i = 0; i <= 10; i++) most = Mathf.Max(most, wide(i / 10f));
            int x0 = Pixel(low.x - most - 2f, Wide), x1 = Pixel(high.x + most + 2f, Wide), y0 = Pixel(low.y - most - 2f, High), y1 = Pixel(high.y + most + 2f, High);
            for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector2 a = way[i], d = way[i + 1] - a;
                float length = d.magnitude;
                if (length < 1e-4f) continue;
                float r0 = wide(been / long_), r1 = wide((been + length) / long_), r = Mathf.Max(r0, r1) + 1.5f / _each + r0 * .3f;
                for (int y = Pixel(Mathf.Min(a.y, a.y + d.y) - r, High); y <= Pixel(Mathf.Max(a.y, a.y + d.y) + r, High); y++)
                for (int x = Pixel(Mathf.Min(a.x, a.x + d.x) - r, Wide); x <= Pixel(Mathf.Max(a.x, a.x + d.x) + r, Wide); x++)
                {
                    var p = new Vector2((x + .5f) / _each, (y + .5f) / _each);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / (length * length)), breadth = Mathf.Lerp(r0, r1, t) * (1f + .55f * Noise(p.x, p.y, 2.6f));
                    float cover = Mathf.Clamp01(.5f + (breadth - (p - a - d * t).magnitude) * _each);
                    if (cover <= 0f) continue;
                    float along = (been + length * t) / long_, bristles = Noise(p.x * 3.1f, p.y * 3.1f, 2.1f) + .5f;
                    cover *= Mathf.Clamp01(1f - Mathf.Clamp01((dry * (.35f + .9f * along) - bristles * .75f) * 3f) * .85f);
                    int at = y * Wide + x;
                    _wet[at] = Mathf.Max(_wet[at], cover);
                }
                been += length;
            }
            Dry(x0, x1, y0, y1, ink, strong);
        }

        public void Stroke(Vector2 a, Vector2 b, float wide, Color ink, float strong = 1f, float dry = .3f)
        {
            Vector2 aside = new Vector2(a.y - b.y, b.x - a.x) * Any(-.05f, .05f);
            Stroke(new[] { a, (a + b) * .5f + aside, b }, t => wide * (.65f + .7f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * .8f + .15f))), ink, strong, dry);
        }

        public void Dab(Vector2 at, float rx, float ry, Color ink, float strong)
        {
            int x0 = Pixel(at.x - rx * 1.6f, Wide), x1 = Pixel(at.x + rx * 1.6f, Wide), y0 = Pixel(at.y - ry * 1.6f, High), y1 = Pixel(at.y + ry * 1.6f, High);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = (x + .5f) / _each, py = (y + .5f) / _each, off = new Vector2((px - at.x) / rx, (py - at.y) / ry).magnitude + Noise(px, py, 2.2f) * .9f;
                _wet[y * Wide + x] = Mathf.Clamp01((1f - off) * Mathf.Min(rx, ry) * _each * .8f + .5f);
            }
            Dry(x0, x1, y0, y1, ink, strong);
        }

        /// <summary>Thin colour inside a shape, uneven, darker at its rim as when water dries.</summary>
        /// <param name="fades">How strong it is at a place, 0..1.</param>
        public void Wash(IList<Vector2> corners, Color colour, float strong, Func<Vector2, float> fades = null)
        {
            Vector2 low = corners[0], high = corners[0];
            foreach (Vector2 c in corners) (low, high) = (Vector2.Min(low, c), Vector2.Max(high, c));
            int x0 = Pixel(low.x - 2f, Wide), x1 = Pixel(high.x + 2f, Wide), y0 = Pixel(low.y - 2f, High), y1 = Pixel(high.y + 2f, High);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2((x + .5f) / _each, (y + .5f) / _each);
                bool inside = false;
                float rim = float.MaxValue;
                for (int i = 0, j = corners.Count - 1; i < corners.Count; j = i++)
                {
                    Vector2 a = corners[i], b = corners[j], d = b - a;
                    if (a.y > p.y != b.y > p.y && p.x < d.x * (p.y - a.y) / d.y + a.x) inside = !inside;
                    rim = Mathf.Min(rim, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-5f, d.sqrMagnitude))).sqrMagnitude);
                }
                rim = Mathf.Sqrt(rim) * (inside ? 1f : -1f);
                _wet[y * Wide + x] = Mathf.Clamp01(.5f + rim * _each) * (.72f + .5f * Noise(p.x, p.y, 11f) + .3f * Noise(p.x, p.y, 3.5f) + .28f * Mathf.Exp(-Mathf.Max(0f, rim) * 1.1f)) * (fades?.Invoke(p) ?? 1f);
            }
            Dry(x0, x1, y0, y1, colour, strong);
        }

        /// <summary>Paint of the colour of paper: what lies behind is hidden, so that near things stand before far ones.</summary>
        public void Cover(IList<Vector2> corners, Color paper, float strong, Func<Vector2, float> fades = null)
        {
            _covers = true;
            Wash(corners, paper, strong, fades);
            _covers = false;
        }

        private bool _covers;

        /// <summary>The colour goes into the paper: it darkens it, as ink and water colour do.</summary>
        private void Dry(int x0, int x1, int y0, int y1, Color colour, float strong)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int at = y * Wide + x;
                float a = Mathf.Clamp01(_wet[at] * strong);
                _wet[at] = 0f;
                if (a <= 0f) continue;
                Color was = Page[at], to = _covers ? colour : new Color(was.r * colour.r, was.g * colour.g, was.b * colour.b);
                Page[at] = new Color(Mathf.Lerp(was.r, to.r, a), Mathf.Lerp(was.g, to.g, a), Mathf.Lerp(was.b, to.b, a), 1f);
            }
        }

        private int Pixel(float point, int end) => Mathf.Clamp(Mathf.FloorToInt(point * _each), 0, end - 1);

        private static List<Vector2> Curve(IList<Vector2> p)
        {
            var way = new List<Vector2>();
            for (int i = 0; i + 1 < p.Count; i++)
            {
                Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                int steps = Mathf.Clamp(Mathf.CeilToInt((c - b).magnitude / 1.2f), 2, 14);
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    way.Add(.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
                }
            }
            way.Add(p[p.Count - 1]);
            return way;
        }

        // ------------------------------------------------ the hand that writes
        /// <summary>How each letter is written: how far the hand moves on, then its strokes. The line is at 0, small letters are 10 high, tall ones 17.</summary>
        private static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
        {
            ['a'] = "11.5|9 9 5 10.5 1.5 7 1 3 3.5 0 7 2 9 7|9.5 10 8.7 4 9.6 .3 11.8 1.4", ['b'] = "10.5|2 17 1.5 8 1.6 1|1.6 6 5 10 9 8 9 3 5.5 0 1.8 1.4", ['c'] = "9.2|8.5 8.5 5.5 10.3 1.8 7.5 1 3.5 4 0 8.6 1.8",
            ['d'] = "12|9 8.5 5.5 10.2 1.8 7.5 1 3 4 0 7.5 2 9.2 7|10.6 17 9.4 8 9 2.5 10 .2 12 1.2", ['e'] = "9.4|1.5 5 6 6 8.4 8 6 10.5 2.6 8.5 1 4 3.8 0 8.8 2", ['f'] = "7.2|9.4 15.5 6.8 17.3 4.6 14 4 6 3.4 -2|1 9.4 4 9.8 8 10.4",
            ['g'] = "11|9 9 5.5 10.3 1.8 7.5 1 3.5 4 .8 7.5 3 9.2 8|9.7 10 9 0 7 -5.6 3 -6 1 -3.6", ['h'] = "11|2.4 17 1.8 8 1.5 0|1.7 5 5 10 8.5 9 8.6 4 9 .3 11 1", ['i'] = "5|2.2 10 1.7 4 2.3 .3 4.6 1.4|2.9 14 3.3 14.9",
            ['j'] = "5|2.6 10 2.4 0 .6 -5.6 -2 -5|3 14 3.4 14.9", ['k'] = "10|2.4 17 1.8 8 1.5 0|8.4 10 2.2 5 5 3.6 9.4 0", ['l'] = "5|2.8 17 2 8 2.2 1 4.8 1.2",
            ['m'] = "16.5|2 10 1.7 5 1.5 0|1.7 5 4.6 10 7.4 9 7.6 0|7.7 5 10.6 10 13.6 9 13.6 3 14.4 .3 16.4 1.2", ['n'] = "11|2 10 1.7 5 1.5 0|1.7 5 5 10 8.4 9 8.5 4 9 .3 11 1.1", ['o'] = "10.4|5.6 10.3 1.8 8 1 3.6 4.4 0 8.6 2.4 9 7 5.8 10.2 7 9.4",
            ['p'] = "10.6|2.2 10.4 1.8 2 1.2 -7|1.8 6 5 10.2 9 8 9 3 5.6 0 2 1.6", ['q'] = "11|9 9 5.5 10.3 1.8 7.5 1 3.5 4 .4 7.5 2.6 9.2 8|9.7 10 9.2 0 8.8 -7", ['r'] = "8|2 10 1.8 5 1.5 0|1.8 5 4 9 6 10.3 8 9.2",
            ['s'] = "8.4|7.6 9 4.8 10.4 2.2 8.4 4 6 7 4 6.6 .8 3.6 -.1 .8 1.6", ['t'] = "7.2|4.2 15.5 3.4 7 3.6 .8 6.8 1|.8 10 4 10.3 7.4 10.9", ['u'] = "11|2 10 1.4 4 3.2 .2 6.6 1.6 8.8 6.6|9.4 10 8.7 4 9.5 .3 11.4 1.2",
            ['v'] = "9.6|1.4 10 3 5 4.4 .2|4.4 .2 7 5 9 10.6", ['w'] = "14|1.4 10 2.6 4 4.2 .2|4.2 .2 7 8|7 8 7.8 3 9.4 .2|9.4 .2 12 5 13.4 10.6", ['x'] = "9.6|1.4 10 5 5 9 0|8.8 10.2 5 5.2 .8 0", ['y'] = "10.6|2 10 2 5 4.6 2.6 8 5 9.4 9|9.8 10.4 8.4 1 5.6 -5.4 1.6 -5.6", ['z'] = "9|1.4 9.8 8 10|8 10 4.6 5 1 .3|1 .3 8.6 .6",
            ['A'] = "14|.6 0 4.6 9 7.8 17|7.8 17 9.6 8 12.4 0|3 6 7 6.4 11 6.8", ['B'] = "12.4|2.6 17 2 8 1.8 .3|2.4 16.4 7 17 9.4 13.6 6 9.6 2.6 9|6 9.4 10.8 7.4 10.4 2 6 0 1.4 .6", ['C'] = "13|11.6 14 8 17.2 3 14 1.2 7.6 3.4 1.6 8 0 12.2 3", ['D'] = "14|2.8 17 2.2 8 2 .3|1.4 16.4 7.4 16.8 12.2 11.4 11.6 4 6.6 .2 1.2 .4",
            ['E'] = "11.4|2.8 17 2.2 8 2 .3|2.6 16.6 6 16.8 10.4 17.4|2.4 9 5.6 9.2 8.8 9.8|2 .4 6 .2 10.6 1.2", ['F'] = "10.8|2.8 17 2.2 8 1.8 -.4|2.6 16.6 6 16.8 10.8 17.6|2.4 9 5.6 9.2 9 9.8", ['G'] = "14.4|11.8 14 8 17.2 3 14 1.2 7.6 3.4 1.4 8 .2 11.6 3 12 7.6|8 7.4 12.2 7.8 13.8 8", ['H'] = "14.6|2.8 17 2.2 8 1.8 0|12.4 17.2 11.8 8 11.8 0|2.2 8.4 7 8.8 12 9.4",
            ['I'] = "6|3.6 17 3 8 2.6 0", ['J'] = "9|7.6 17 7.2 6 5 .4 1.2 1.8", ['K'] = "12.6|2.8 17 2.2 8 1.8 0|11 17 2.6 7.6|5 9.8 8 4 12.4 0", ['L'] = "11|2.8 17 2.2 8 2 .6|2 .6 6 .2 10.8 1.4", ['M'] = "18|1.4 0 2.6 9 3.4 17|3.4 17 6 9 8.8 3|8.8 3 12 10 14.6 17.2|14.6 17.2 15 8 16.2 0", ['N'] = "14.6|1.8 0 2.2 9 2.8 17|2.8 17 7 8.6 11.8 .4|11.8 .4 12 9 12.8 17.4",
            ['O'] = "14.6|7.8 17.2 3 14.6 1.2 8 3.6 1.4 8 0 12.4 3.6 13 10.6 8.4 17 9.6 16.4", ['P'] = "11.6|2.8 17 2.2 8 1.8 -.4|1.6 16.2 7 17.2 10.6 13.6 8 9 2.6 8", ['Q'] = "14.6|7.8 17.2 3 14.6 1.2 8 3.6 1.4 8 0 12.4 3.6 13 10.6 8.4 17|8.4 4.4 11 1 14.2 -1.4", ['R'] = "12.8|2.8 17 2.2 8 1.8 0|1.6 16.2 7 17.2 10.4 13.8 7.6 9.4 2.6 8.6|5.6 8.8 8.8 3.6 12.8 0",
            ['S'] = "11.6|10.2 14.6 6.8 17.2 3 14.6 4.4 10.4 8.8 7.2 8.8 2 4.8 -.2 1 2.6", ['T'] = "13|1 16.2 6 16.6 12.8 17.6|7 16.8 6.2 8 6 0", ['U'] = "14|2.4 17 1.6 7 3.8 .6 8 .4 11.4 5 12.4 17", ['V'] = "13|1.4 17 4 8 6.4 .2|6.4 .2 9.6 9 12.4 17.6", ['W'] = "18.6|1.4 17 3 8 5.2 .2|5.2 .2 9 13|9 13 10.4 6 12.8 .2|12.8 .2 15.8 9 17.8 17.6", ['X'] = "12.6|1.4 17 6.4 8.6 12 0|11.6 17.4 6.2 8.6 1 0", ['Y'] = "12|1.4 17 5.8 9.4|11.4 17.4 6 9.2 4.6 0", ['Z'] = "12|1.6 16.6 10.8 17|10.8 17 5.8 8 1 .4|1 .4 11.4 1",
            [' '] = "6.5", ['\''] = "4|2.6 17.4 1.8 13.6"
        };

        /// <summary>Writes as a hand does, no letter quite like the one before. Returns how long it became.</summary>
        /// <param name="at">Where the line begins.</param>
        /// <param name="size">How high a small letter is, in points.</param>
        public float Write(string words, Vector2 at, float size, Color ink, bool measures = false)
        {
            float k = size / 10f, x = at.x;
            foreach (char letter in words)
            {
                if (!Letters.TryGetValue(letter, out string how)) throw new ArgumentException($"The hand has not learned to write '{letter}'");
                string[] parts = how.Split('|');
                float rises = Any(-.35f, .35f), tall = Any(.95f, 1.06f), lean = .20f + Any(-.025f, .025f);
                for (int s = 1; s < parts.Length && !measures; s++)
                {
                    float[] n = Array.ConvertAll(parts[s].Split(' '), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
                    var points = new Vector2[n.Length / 2];
                    for (int i = 0; i < points.Length; i++)
                    {
                        float px = n[i * 2] + Any(-.22f, .22f), py = n[i * 2 + 1] * tall + rises + Any(-.18f, .18f);
                        points[i] = new Vector2(x + (px + py * lean) * k, at.y + py * k);
                    }
                    float down = Mathf.Clamp01((points[0].y - points[points.Length - 1].y) / (12f * k)), heavy = Any(.92f, 1.1f);
                    Stroke(points, t => k * heavy * (.62f + .42f * down + .45f * Mathf.Exp(-t * 7f)) * (1f - .55f * Mathf.InverseLerp(.7f, 1f, t)), ink, .95f, .18f);
                }
                x += (float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture) + Any(-.3f, .3f)) * k;
            }
            return x - at.x;
        }
    }
}
