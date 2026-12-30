using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>One thing a body can do besides going: metres and degrees from how it stands. The four legs follow, <see cref="BeastLimb"/> for each.</summary>
    public enum BeastPart
    {
        /// <summary>The trunk: up, ahead, to the right.</summary>
        Up, Ahead, Aside,
        /// <summary>The trunk: forehand down, right side down, turned to the right.</summary>
        Pitch, Roll, Yaw,
        /// <summary>About what it pitches: 0 the middle of the ribs, 1 the hips.</summary>
        Hips,
        /// <summary>The shoulders against the ribs: down, to the right. The hips: tucked under, right hip ahead, right side down.</summary>
        ChestDown, ChestYaw, Tuck, CroupYaw, CroupRoll,
        /// <summary>The neck: down, to the right, right side down. The head against it: nose out, to the right, tilted with the right ear down.</summary>
        Neck, NeckYaw, NeckRoll, Nose, HeadYaw, Tilt,
        /// <summary>The jaw, degrees open; the lips drawn up, 0..1; the ears laid back, degrees; the tail up and to the right, degrees.</summary>
        Jaw, Snarl, Ears, Tail, TailYaw,
        /// <summary>Small quick movement: the nose drawing in air, the shaking of a body that strains, 0..1.</summary>
        Sniffs, Shakes,
        /// <summary>The breath is held or gone, 0..1.</summary>
        Breathless,
        /// <summary>It is thrown ahead, metres a second.</summary>
        Goes,
        HindLeft, ForeLeft = HindLeft + 5, HindRight = ForeLeft + 5, ForeRight = HindRight + 5, Count = ForeRight + 5
    }

    /// <summary>A leg that an act takes from the ground.</summary>
    public enum BeastLimb
    {
        /// <summary>0 the foot stands, 1 it is carried by the body.</summary>
        Free,
        /// <summary>Where it is then against how the leg hangs from the standing body, seen from the shoulders or the hips: ahead, up, away from the middle; metres.</summary>
        Ahead, Up, Out,
        /// <summary>The heel up (the foot hangs or is folded back), degrees.</summary>
        Heel
    }

    /// <summary>
    /// Something an animal does once: a row of moments, each saying only what changes, with a soft way through them that never swings past a moment. It begins and ends with the standing
    /// body, unless it <see cref="Stays"/> (it lies dead).
    /// </summary>
    public sealed class BeastAct
    {
        private readonly float[] _times;
        private readonly float[][] _at, _slope;

        public readonly string Name;
        public readonly bool Stays;
        /// <summary>It stands on its feet for it. If not, it may walk on meanwhile and the legs of the act are left out.</summary>
        public readonly bool Stands;
        public float Seconds => _times[_times.Length - 1];
        /// <summary>When it happens: the jaws close, the paw strikes, the body meets the ground; seconds. Negative if nothing does.</summary>
        public readonly float Strikes;

        /// <summary>Between these seconds it is thrown ahead as fast as <see cref="BeastPart.Goes"/> says; before and after it goes by its own legs.</summary>
        public (float From, float To) Thrown;

        /// <summary>The same for a body so many times as large: every metre grows, no angle and no time.</summary>
        internal BeastAct Grown(float times)
        {
            foreach (float[][] all in new[] { _at, _slope })
                foreach (float[] now in all)
                {
                    foreach (BeastPart part in new[] { BeastPart.Up, BeastPart.Ahead, BeastPart.Aside, BeastPart.Goes }) now[(int)part] *= times;
                    for (int leg = 0; leg < 4; leg++)
                        foreach (BeastLimb limb in new[] { BeastLimb.Ahead, BeastLimb.Up, BeastLimb.Out }) now[(int)BeastPart.HindLeft + leg * 5 + (int)limb] *= times;
                }
            return this;
        }

        public BeastAct(string name, bool stands, bool stays, float strikes, params Moment[] moments)
        {
            (Name, Stands, Stays, Strikes) = (name, stands, stays, strikes);
            int n = moments.Length, parts = (int)BeastPart.Count;
            _times = new float[n]; _at = new float[n][]; _slope = new float[n][];
            var now = new float[parts];
            for (int i = 0; i < n; i++)
            {
                _times[i] = moments[i].Time;
                if (i > 0 && _times[i] <= _times[i - 1]) throw new ArgumentException($"{name}: moment {i} is not later than the one before");
                if (moments[i].Rests) Array.Clear(now, 0, parts);
                foreach ((BeastPart part, float value) in moments[i].Changes) now[(int)part] = value;
                _at[i] = (float[])now.Clone();
            }
            for (int i = 0; i < n; i++)
            {
                _slope[i] = new float[parts];
                if (i == 0 || i == n - 1) continue;
                for (int p = 0; p < parts; p++)
                {
                    float before = (_at[i][p] - _at[i - 1][p]) / (_times[i] - _times[i - 1]), after = (_at[i + 1][p] - _at[i][p]) / (_times[i + 1] - _times[i]);
                    // Where it turns round it stands still for a moment, else the way goes through softly and nowhere past the next moment.
                    _slope[i][p] = before * after <= 0f ? 0f : 2f * before * after / (before + after);
                }
            }
        }

        /// <summary>Writes how the body is at a time into <paramref name="pose"/>.</summary>
        public void At(float time, float[] pose)
        {
            int last = _times.Length - 1, i = 0;
            if (time <= _times[0] || last == 0) { Array.Copy(_at[0], pose, pose.Length); return; }
            if (time >= _times[last]) { Array.Copy(_at[last], pose, pose.Length); return; }
            while (time > _times[i + 1]) i++;
            float span = _times[i + 1] - _times[i], t = (time - _times[i]) / span, t2 = t * t, t3 = t2 * t;
            float a = 2f * t3 - 3f * t2 + 1f, b = (t3 - 2f * t2 + t) * span, c = 3f * t2 - 2f * t3, d = (t3 - t2) * span;
            for (int p = 0; p < pose.Length; p++) pose[p] = a * _at[i][p] + b * _slope[i][p] + c * _at[i + 1][p] + d * _slope[i + 1][p];
        }

        /// <summary>The same with left and right exchanged.</summary>
        public static void Mirror(float[] pose)
        {
            foreach (BeastPart p in Sided) pose[(int)p] = -pose[(int)p];
            for (int k = 0; k < 5; k++)
            {
                Swap(pose, (int)BeastPart.HindLeft + k, (int)BeastPart.HindRight + k);
                Swap(pose, (int)BeastPart.ForeLeft + k, (int)BeastPart.ForeRight + k);
            }
        }

        private static readonly BeastPart[] Sided = { BeastPart.Aside, BeastPart.Roll, BeastPart.Yaw, BeastPart.ChestYaw, BeastPart.CroupYaw, BeastPart.CroupRoll, BeastPart.NeckYaw, BeastPart.NeckRoll, BeastPart.HeadYaw, BeastPart.Tilt, BeastPart.TailYaw };
        private static void Swap(float[] a, int i, int j) => (a[i], a[j]) = (a[j], a[i]);

        /// <summary>Where a leg stands in a pose. <paramref name="leg"/> as in <see cref="HorseGait"/>.</summary>
        public static int Limb(int leg, BeastLimb what) => (int)BeastPart.HindLeft + leg * 5 + (int)what;

        /// <summary>A moment of an act. What it does not name stays as it was.</summary>
        public sealed class Moment
        {
            public readonly float Time;
            public readonly bool Rests;
            public readonly List<(BeastPart, float)> Changes = new List<(BeastPart, float)>();
            public Moment(float time, bool rests, params (BeastPart, float)[] changes) { (Time, Rests) = (time, rests); Changes.AddRange(changes); }
            /// <summary>Takes a leg from the ground, or sets it down again with <paramref name="free"/> 0.</summary>
            public Moment Leg(BeastPart leg, float free, float ahead = 0f, float up = 0f, float outwards = 0f, float heel = 0f)
            {
                float[] values = { free, ahead, up, outwards, heel };
                for (int i = 0; i < 5; i++) Changes.Add((leg + i, values[i]));
                return this;
            }
        }
    }
}
