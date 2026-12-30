using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Leads a horse through everything it can do, sixty times a second whatever the computer manages, and measures what the eye would call wrong: hooves that slide or sink,
    /// joints that jump or go where no joint goes. With a camera it also takes pictures of every pace from both sides, the front and between.
    /// </summary>
    public sealed class HorseTrial
    {
        public readonly struct Part
        {
            public readonly string Name;
            public readonly float Seconds, Turn, From;
            public readonly HorsePace Pace;
            /// <param name="turn">Degrees a second to the right.</param>
            /// <param name="from">Seconds into the part when the pictures begin; negative takes none.</param>
            public Part(string name, float seconds, HorsePace pace, float turn, float from = -1f) => (Name, Seconds, Pace, Turn, From) = (name, seconds, pace, turn, from);
        }

        public static readonly Part[] Course =
        {
            new Part("stand", 12f, HorsePace.Stand, 0f, 1f), new Part("graze", 5f, HorsePace.Stand, 0f, .2f), new Part("start", 2.6f, HorsePace.Walk, 0f, .1f), new Part("walk", 5f, HorsePace.Walk, 0f, 2f), new Part("walk_turn", 4f, HorsePace.Walk, 45f, 1.5f),
            new Part("to_trot", 2f, HorsePace.Trot, 0f, 0f), new Part("trot", 4f, HorsePace.Trot, 0f, 1.5f), new Part("trot_turn", 4f, HorsePace.Trot, -40f, 1.5f),
            new Part("to_gallop", 3f, HorsePace.Gallop, 0f, 0f), new Part("gallop", 4f, HorsePace.Gallop, 0f, 1.5f), new Part("gallop_turn", 4f, HorsePace.Gallop, 30f, 1.5f), new Part("other_lead", 4f, HorsePace.Gallop, -30f),
            new Part("stop", 5f, HorsePace.Stand, 0f, 0f), new Part("turn_on_the_spot", 4f, HorsePace.Stand, 55f, 1f), new Part("straight_to_gallop", 5f, HorsePace.Gallop, 0f), new Part("to_walk", 5f, HorsePace.Walk, 0f), new Part("halt", 4f, HorsePace.Stand, 0f)
        };

        private const float Step = 1f / 60f;
        private const int Wide = 420, High = 330, Columns = 8, Views = 4;

        private readonly HorseBody _horse;
        private readonly HorseMotor _motor;
        private readonly Transform[] _joints;
        private readonly Quaternion[] _turned;
        private readonly Vector3[] _speed;
        private readonly Vector3[] _planted;
        private readonly bool[] _air;
        private readonly Dictionary<string, (float size, string where)> _worst = new Dictionary<string, (float, string)>();
        private readonly StringBuilder _path;
        private int _frame;
        private SkinnedMeshRenderer _skin;
        private Mesh _baked;
        private GameObject _statue;

        public float WorstSlide { get; private set; }
        public float WorstSink { get; private set; }
        public float WorstShort { get; private set; }
        public float WorstBeyond { get; private set; }
        public float WorstJump { get; private set; }

        public HorseTrial(HorseBody horse, bool writesPath = false)
        {
            _horse = horse;
            _motor = horse.Motor;
            _joints = horse.GetComponentsInChildren<Transform>().Where(t => t.childCount > 0 && t != horse.transform && t.name != "Root" && t.name != "RidingHorse" || t.name.StartsWith("Hoof")).ToArray();
            _turned = new Quaternion[_joints.Length];
            _speed = new Vector3[_joints.Length];
            _planted = new Vector3[4]; _air = new bool[4];
            horse.Ready();
            if (writesPath) _path = new StringBuilder("frame,part,speed,pace,phase," + string.Join(",", new[] { "HL", "FL", "HR", "FR" }.Select(l => $"{l}_air,{l}_heel,{l}_y,{l}_a0,{l}_a1,{l}_a2,{l}_a3,{l}_a4,{l}_a5")) + "\n");
        }

        private readonly System.Diagnostics.Stopwatch _work = new System.Diagnostics.Stopwatch();

        /// <param name="folder">Where pictures and the report go; null measures only.</param>
        public string Run(Vector3 from, float yaw, IEnumerable<Part> course, Camera view = null, string folder = null, string name = "")
        {
            _motor.Place(from, yaw);
            _horse.Wake();
            for (int i = 0; i < 4; i++) _air[i] = true;
            _frame = 0;
            bool first = true;
            foreach (Part part in course)
            {
                float speed = _motor.Definition.paces.Speed(part.Pace), time = 0f, next = part.From;
                int shot = 0, frames = Mathf.RoundToInt(part.Seconds / Step);
                bool pictures = view != null && part.From >= 0f;
                if (part.Name == "graze") _horse.Graze(4f);
                Texture2D sheet = pictures ? new Texture2D(Wide * Columns, High * Views, TextureFormat.RGB24, false) : null;
                for (int i = 0; i < frames; i++, _frame++, time += Step)
                {
                    _motor.Want(speed, part.Turn);
                    _work.Start();
                    _motor.Tick(Step);
                    _horse.Step(Step);
                    _work.Stop();
                    Measure(part.Name, time, first);
                    first = false;
                    if (!pictures || shot >= Columns || time < next) continue;
                    Cast();
                    for (int v = 0; v < Views; v++) Shoot(view, sheet, shot, v);
                    if (shot == 1 && name == "") Save(view, $"{folder}/near_{part.Name}.png");
                    shot++;
                    bool even = part.Name == "walk" || part.Name == "trot" || part.Name == "gallop" || part.Name.EndsWith("_turn");
                    next += even ? 1f / _horse.Gait.Rate / Columns : (part.Seconds - part.From) / Columns;
                }
                if (!pictures) continue;
                sheet.Apply();
                Directory.CreateDirectory(folder);
                File.WriteAllBytes($"{folder}/{name}{part.Name}.png", sheet.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(sheet);
            }
            if (_statue != null) { UnityEngine.Object.DestroyImmediate(_statue); UnityEngine.Object.DestroyImmediate(_baked); ShowSkins(true); }
            string report = Report();
            if (folder != null) { Directory.CreateDirectory(folder); File.WriteAllText($"{folder}/{name}report.txt", report); if (_path != null) File.WriteAllText($"{folder}/{name}path.csv", _path.ToString()); }
            return report;
        }

        private void Note(string what, float size, string part, float time)
        {
            if (!_worst.TryGetValue(what, out var known) || size > known.size) _worst[what] = (size, $"{part} {time:0.00} s, frame {_frame}");
        }

        private void Measure(string part, float time, bool first)
        {
            Quaternion back = Quaternion.Inverse(_horse.transform.rotation);
            for (int i = 0; i < 4; i++)
            {
                HorseLeg leg = _horse.Legs[i];
                string which = new[] { "left hind", "left fore", "right hind", "right fore" }[i];
                Vector3 toe = leg.Toe, heel = leg.HeelPoint;
                if (!leg.InAir)
                {
                    if (_air[i]) _planted[i] = toe;
                    Vector3 off = toe - _planted[i];
                    float slid = new Vector2(off.x, off.z).magnitude * 1000f;
                    WorstSlide = Mathf.Max(WorstSlide, slid);
                    Note("slides, mm: " + which, slid, part, time);
                }
                _air[i] = leg.InAir;
                foreach (Vector3 p in new[] { toe, heel })
                {
                    if (!HorseGround.At(p, out Vector3 ground, out _)) continue;
                    WorstSink = Mathf.Max(WorstSink, (ground.y - p.y) * 1000f);
                    Note("sinks, mm: " + which, (ground.y - p.y) * 1000f, part, time);
                    if (!leg.InAir && p == toe) Note("floats, mm: " + which, (p.y - ground.y) * 1000f, part, time);
                }
                if (!leg.InAir) { WorstShort = Mathf.Max(WorstShort, leg.Short * 1000f); Note("too short, mm: " + which, leg.Short * 1000f, part, time); }
                (string, (float, float))[] ranges = leg.Fore
                    ? new[] { ("blade", HorseJoints.Blade), ("shoulder", HorseJoints.Shoulder), ("elbow", HorseJoints.Elbow), ("knee", HorseJoints.Knee), ("fetlock", HorseJoints.Fetlock), ("hoof", HorseJoints.Hoof) }
                    : new[] { ("hip", HorseJoints.Hip), ("stifle", HorseJoints.Stifle), ("hock", HorseJoints.Hock), ("fetlock", HorseJoints.Fetlock), ("hoof", HorseJoints.Hoof) };
                for (int a = 0; a < ranges.Length; a++)
                {
                    float beyond = HorseJoints.Beyond(leg.Angles[a], ranges[a].Item2);
                    WorstBeyond = Mathf.Max(WorstBeyond, beyond);
                    Note($"beyond its range, degrees: {(leg.Fore ? "fore" : "hind")} {ranges[a].Item1}", beyond, part, time);
                    Note($"folds to: {(leg.Fore ? "fore" : "hind")} {ranges[a].Item1}", leg.Angles[a], part, time);
                    Note($"opens to: {(leg.Fore ? "fore" : "hind")} {ranges[a].Item1}", -leg.Angles[a], part, time);
                }
            }
            if (_path != null)
            {
                _path.Append($"{_frame},{part},{_motor.Speed:0.00},{_horse.Gait.Pace},{_horse.Gait.Phase:0.000}");
                foreach (HorseLeg leg in _horse.Legs)
                {
                    _path.Append($",{(leg.InAir ? 1 : 0)},{leg.Heel:0.0},{leg.Hoof.position.y:0.000}");
                    for (int a = 0; a < 6; a++) _path.Append(a < leg.Angles.Length ? $",{leg.Angles[a]:0.0}" : ",");
                }
                _path.Append('\n');
            }
            for (int j = 0; j < _joints.Length; j++)
            {
                Quaternion now = back * _joints[j].rotation;
                (now * Quaternion.Inverse(_turned[j])).ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180f) angle -= 360f;
                Vector3 speed = _frame == 0 || float.IsInfinity(axis.x) ? Vector3.zero : axis * (angle / Step);
                if (_frame > 1)
                {
                    float jump = (speed - _speed[j]).magnitude; // degrees a second gained within one frame
                    WorstJump = Mathf.Max(WorstJump, jump);
                    string bone = _joints[j].name;
                    Note($"jolt in {part}, degrees a second: " + (bone.EndsWith("L") || bone.EndsWith("R") ? bone.Substring(0, bone.Length - 1) : bone), jump, part, time);
                }
                (_turned[j], _speed[j]) = (now, speed);
            }
        }

        private string Report()
        {
            var text = new StringBuilder();
            bool good = WorstSlide < 3f && WorstSink < 12f && WorstBeyond < .5f && WorstShort < 4f;
            text.AppendLine($"slides {WorstSlide:0.0} mm, sinks {WorstSink:0.0} mm, leg too short {WorstShort:0.0} mm, beyond a joint {WorstBeyond:0.0} degrees, hardest jolt {WorstJump:0} degrees/s in a frame");
            text.AppendLine(good ? "FAILED 0" : "FAILED 1");
            text.AppendLine($"moving and posing one horse: {_work.Elapsed.TotalMilliseconds / _frame:0.000} ms a frame");
            foreach (var group in _worst.Where(w => !w.Key.StartsWith("jolt")).OrderBy(w => w.Key)) text.AppendLine($"{group.Key,-46} {group.Value.size,8:0.0}   {group.Value.where}");
            foreach (var group in _worst.Where(w => w.Key.StartsWith("jolt")).GroupBy(w => w.Key.Substring(0, w.Key.IndexOf(','))))
                foreach (var one in group.OrderByDescending(w => w.Value.size).Take(3)) text.AppendLine($"{one.Key,-60} {one.Value.size,8:0}   {one.Value.where}");
            return text.ToString();
        }

        private void ShowSkins(bool shown)
        {
            foreach (SkinnedMeshRenderer skin in _horse.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.enabled = shown;
        }

        /// <summary>Skins follow their bones only once in a frame of the engine, and here many moments go by in one: so a statue of the horse is photographed.</summary>
        private void Cast()
        {
            if (_statue == null)
            {
                _skin = _horse.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(s => s.name).First();
                ShowSkins(false);
                _statue = new GameObject("Statue", typeof(MeshFilter), typeof(MeshRenderer));
                _statue.GetComponent<MeshFilter>().sharedMesh = _baked = new Mesh();
                _statue.GetComponent<MeshRenderer>().sharedMaterial = _skin.sharedMaterial;
            }
            _skin.BakeMesh(_baked, true);
            _statue.transform.SetPositionAndRotation(_skin.transform.position, _skin.transform.rotation);
            _statue.transform.localScale = _skin.transform.lossyScale;
        }

        private void Shoot(Camera view, Texture2D sheet, int column, int row)
        {
            Transform t = _horse.transform;
            Vector3 middle = t.position + t.forward * -.02f + Vector3.up * .92f, to = row == 0 ? t.right * -1f : row == 1 ? t.forward + t.right * .02f : row == 2 ? (t.forward - t.right).normalized : (t.right - t.forward * .35f).normalized;
            Vector3 eye = middle + to * 8.4f + Vector3.up * (row >= 2 ? 1.1f : .25f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
            view.fieldOfView = row == 1 ? 17f : 19.5f;
            Photograph(view, sheet, Wide, High, column * Wide, (Views - 1 - row) * High);
        }

        /// <summary>One moment large enough to judge skin and joints.</summary>
        private void Save(Camera view, string file)
        {
            Transform t = _horse.transform;
            Vector3 middle = t.position + Vector3.up * .92f, eye = middle + (t.forward * .45f - t.right).normalized * 6f + Vector3.up * .5f;
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
            view.fieldOfView = 25f;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var picture = new Texture2D(1400, 1000, TextureFormat.RGB24, false);
            Photograph(view, picture, 1400, 1000, 0, 0);
            File.WriteAllBytes(file, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
        }

        internal static void Photograph(Camera view, Texture2D onto, int wide, int high, int x, int y)
        {
            RenderTexture target = RenderTexture.GetTemporary(wide, high, 24), was = RenderTexture.active;
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            onto.ReadPixels(new Rect(0, 0, wide, high), x, y);
            RenderTexture.active = was;
            view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
        }
    }
}
