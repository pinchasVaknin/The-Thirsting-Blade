using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game
{
    /// <summary>Every joint of the filmed fighters on every frame. Kept in a file, so a frame number means the same moment to everyone who opens it.</summary>
    public sealed class MotionRecording
    {
        public const int Rate = 60;
        private const int Version = 2, Numbers = 10;

        private readonly int _joints;
        private readonly List<float[]> _frames = new List<float[]>();
        private readonly List<string> _notes = new List<string>();

        public MotionRecording(int joints) => _joints = joints;

        public int Length => _frames.Count;
        public List<(int start, string name)> Parts { get; } = new List<(int, string)>();
        public string Note(int frame) => _notes[frame];

        public void Begin(string part) => Parts.Add((Length, part));

        public int PartAt(int frame)
        {
            int at = 0;
            for (int i = 0; i < Parts.Count; i++) if (Parts[i].start <= frame) at = i;
            return at;
        }

        public void Add(Transform[] joints, string note)
        {
            var frame = new float[_joints * Numbers];
            for (int i = 0, k = 0; i < _joints; i++)
            {
                Vector3 p = joints[i].localPosition;
                Quaternion q = joints[i].localRotation;
                frame[k++] = p.x; frame[k++] = p.y; frame[k++] = p.z;
                frame[k++] = q.x; frame[k++] = q.y; frame[k++] = q.z; frame[k++] = q.w;
                Vector3 s = joints[i].localScale;
                frame[k++] = s.x; frame[k++] = s.y; frame[k++] = s.z;
            }
            _frames.Add(frame);
            _notes.Add(note);
        }

        public void Show(int index, Transform[] joints)
        {
            float[] f = _frames[index];
            for (int i = 0, k = 0; i < _joints; i++, k += Numbers)
            {
                joints[i].SetLocalPositionAndRotation(new Vector3(f[k], f[k + 1], f[k + 2]), new Quaternion(f[k + 3], f[k + 4], f[k + 5], f[k + 6]));
                joints[i].localScale = new Vector3(f[k + 7], f[k + 8], f[k + 9]);
            }
        }

        /// <summary>Any moment between two frames, mixed from both, so that playing never repeats or skips one. Two parts are never mixed.</summary>
        public void Show(float at, Transform[] joints)
        {
            int index = Mathf.Clamp((int)at, 0, Length - 1);
            float t = at - index;
            if (t < .001f || index + 1 >= Length || PartAt(index) != PartAt(index + 1)) { Show(index, joints); return; }
            float[] f = _frames[index], g = _frames[index + 1];
            for (int i = 0, k = 0; i < _joints; i++, k += Numbers)
            {
                joints[i].SetLocalPositionAndRotation(
                    Vector3.Lerp(new Vector3(f[k], f[k + 1], f[k + 2]), new Vector3(g[k], g[k + 1], g[k + 2]), t),
                    Quaternion.Slerp(new Quaternion(f[k + 3], f[k + 4], f[k + 5], f[k + 6]), new Quaternion(g[k + 3], g[k + 4], g[k + 5], g[k + 6]), t));
                joints[i].localScale = Vector3.Lerp(new Vector3(f[k + 7], f[k + 8], f[k + 9]), new Vector3(g[k + 7], g[k + 8], g[k + 9]), t);
            }
        }

        public void Save(string path)
        {
            using var file = new BinaryWriter(File.Create(path));
            file.Write(Version);
            file.Write(_joints);
            file.Write(Parts.Count);
            foreach ((int start, string name) in Parts) { file.Write(start); file.Write(name); }
            file.Write(Length);
            for (int i = 0; i < Length; i++)
            {
                file.Write(_notes[i]);
                foreach (float number in _frames[i]) file.Write(number);
            }
        }

        /// <summary>Null when there is no recording, or it was made with other bodies.</summary>
        public static MotionRecording Load(string path, int joints)
        {
            if (!File.Exists(path)) return null;
            using var file = new BinaryReader(File.OpenRead(path));
            if (file.ReadInt32() != Version || file.ReadInt32() != joints) return null;
            var recording = new MotionRecording(joints);
            for (int left = file.ReadInt32(); left > 0; left--) { int start = file.ReadInt32(); recording.Parts.Add((start, file.ReadString())); }
            for (int left = file.ReadInt32(); left > 0; left--)
            {
                recording._notes.Add(file.ReadString());
                var frame = new float[joints * Numbers];
                for (int k = 0; k < frame.Length; k++) frame[k] = file.ReadSingle();
                recording._frames.Add(frame);
            }
            return recording;
        }
    }
}
