using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>A correction of the pose at one frame. It fades out over <see cref="spread"/> frames to both sides, or runs over into the next correction.</summary>
    [Serializable]
    public sealed class MotionKey
    {
        public float frame;
        public int spread = MotionEdit.UsualSpread;
        public float[] values = new float[Movements.Channels];
    }

    /// <summary>
    /// What was changed by hand in one movement: corrected poses, and which of its frames are played.
    /// Corrections are tied to the frames of the original movement, so deleting and adding frames never moves them.
    /// </summary>
    [Serializable]
    public sealed class MotionEdit
    {
        public const int UsualSpread = 6, Everywhere = 100000;

        public string movement;
        /// <summary>Frames of the original movement, sixty a second.</summary>
        public float length;
        public List<MotionKey> keys = new List<MotionKey>();
        /// <summary>The original frame shown at each played frame, always rising. Empty while no frame was deleted or added.</summary>
        public List<float> order = new List<float>();

        public bool IsEmpty => keys.Count == 0 && order.Count == 0;
        public int PlayedFrames => order.Count > 0 ? order.Count : Math.Max(1, (int)Math.Round(length));

        public float SourceOf(int played) => order.Count == 0 ? played : order[Math.Max(0, Math.Min(order.Count - 1, played))];

        public MotionKey KeyAt(float frame)
        {
            foreach (MotionKey key in keys) if (Math.Abs(key.frame - frame) < .01f) return key;
            return null;
        }

        /// <summary>The correction at this frame; made if there is none, and then equal to what the others give here, so nothing moves yet.</summary>
        public MotionKey MakeKey(float frame, bool loops)
        {
            MotionKey key = KeyAt(frame);
            if (key != null) return key;
            key = new MotionKey { frame = frame };
            AddTo(key.values, frame, 1f, loops);
            int at = keys.FindIndex(k => k.frame > frame);
            keys.Insert(at < 0 ? keys.Count : at, key);
            return key;
        }

        /// <summary>Adds the correction for this moment to <paramref name="total"/>.</summary>
        public void AddTo(float[] total, float frame, float weight, bool loops)
        {
            if (keys.Count == 0 || weight <= 0f) return;
            MotionKey before = null, after = null;
            foreach (MotionKey key in keys) // sorted by frame
            {
                if (key.frame <= frame) before = key;
                else { after = key; break; }
            }
            float since = before != null ? frame - before.frame : 0f, until = after != null ? after.frame - frame : 0f;
            if (loops && before == null) { before = keys[keys.Count - 1]; since = frame - before.frame + length; }
            if (loops && after == null) { after = keys[0]; until = after.frame - frame + length; }

            if (before != null && after != null && since + until <= before.spread + (float)after.spread + 1f)
            {
                float t = Smooth(since / Math.Max(.0001f, since + until));
                Add(total, before, weight * (1f - t));
                Add(total, after, weight * t);
                return;
            }
            if (before != null) Add(total, before, weight * Fade(since, before.spread));
            if (after != null) Add(total, after, weight * Fade(until, after.spread));
        }

        /// <summary>Takes one played frame out. The last one stays.</summary>
        public bool Delete(int played)
        {
            WriteOrder();
            if (order.Count < 2 || played < 0 || played >= order.Count) return false;
            order.RemoveAt(played);
            return true;
        }

        /// <summary>Puts a new frame after this one, half way to the next.</summary>
        public void Insert(int played, bool loops)
        {
            WriteOrder();
            played = Math.Max(0, Math.Min(order.Count - 1, played));
            order.Insert(played + 1, (order[played] + Point(played + 1, loops)) * .5f);
        }

        /// <summary>Where the movement is after <paramref name="by"/> played frames more, in original frames.</summary>
        public float Advance(float frame, float by, bool loops)
        {
            if (order.Count == 0) return Turn(frame + by, loops);
            float played = PlayedAt(frame, loops) + by;
            int last = order.Count;
            if (loops) played %= last;
            else if (played >= last) return length + played - last;
            int i = (int)played;
            float from = Point(i, loops), to = Point(i + 1, loops);
            return Turn(from + (to - from) * (played - i), loops);
        }

        private float PlayedAt(float frame, bool loops)
        {
            if (frame <= order[0]) return loops && frame < order[0] ? PlayedAt(frame + length, loops) : 0f;
            for (int i = 0; i < order.Count; i++)
            {
                float from = order[i], to = Point(i + 1, loops);
                if (frame < to) return i + (frame - from) / Math.Max(.0001f, to - from);
            }
            return order.Count + Math.Max(0f, frame - Point(order.Count, loops));
        }

        /// <summary>The original frame at a played one; after the last comes the end, or the beginning again.</summary>
        private float Point(int i, bool loops) => i < order.Count ? order[i] : loops ? length + order[0] : Math.Max(length, order[order.Count - 1] + .001f);

        private float Turn(float frame, bool loops) => loops && length > 0f && frame >= length ? frame % length : frame;

        private void WriteOrder()
        {
            if (order.Count > 0) return;
            for (int i = 0, n = PlayedFrames; i < n; i++) order.Add(i);
        }

        private static void Add(float[] total, MotionKey key, float weight)
        {
            if (weight <= 0f) return;
            for (int i = 0; i < total.Length && i < key.values.Length; i++) total[i] += key.values[i] * weight;
        }

        private static float Fade(float distance, int spread) => spread >= Everywhere ? 1f : 1f - Smooth(distance / (spread + 1f));
        private static float Smooth(float t) => t <= 0f ? 0f : t >= 1f ? 1f : t * t * (3f - 2f * t);
    }
}
