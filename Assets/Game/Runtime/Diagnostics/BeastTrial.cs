using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game
{
    /// <summary>
    /// Leads a bear or a wolf through everything it can do, 240 times a second whatever the computer manages, and measures what the eye would call wrong: feet that slide or sink,
    /// skin under the ground, joints that jump or go where no joint goes. With a camera it also takes pictures of every movement from the side, from ahead and from between.
    /// The same thought as <see cref="HorseTrial"/>.
    /// </summary>
    public sealed class BeastTrial
    {
        public readonly struct Part
        {
            public readonly string Name;
            public readonly float Seconds, Turn, From;
            public readonly HorsePace Pace;
            public readonly BeastDeed? Deed;
            public readonly bool Left, Stalks, Threatens;
            /// <param name="turn">Degrees a second to the right.</param>
            /// <param name="from">Seconds into the part when the pictures begin; negative takes none.</param>
            public Part(string name, float seconds, HorsePace pace, float turn = 0f, float from = -1f, BeastDeed? deed = null, bool left = false, bool stalks = false, bool threatens = false)
                => (Name, Seconds, Pace, Turn, From, Deed, Left, Stalks, Threatens) = (name, seconds, pace, turn, from, deed, left, stalks, threatens);
            /// <summary>One stride is photographed, and not the whole part.</summary>
            public bool OneStride => From >= 0f && Deed == null && Pace != HorsePace.Stand && !Name.StartsWith("to_") && Name != "start";
            public Part Unseen() => new Part(Name, Seconds, Pace, Turn, -1f, Deed, Left, Stalks, Threatens);
        }

        private const float Step = 1f / 240f; // so fine that what is only quick can be told from what jumps
        private const int Wide = 420, High = 320, Columns = 8, Views = 3;
        /// <summary>What still passes: millimetres a foot slides, sinks, the skin is under the ground, a leg is too short; degrees beyond a joint; how often what <see cref="Hardest"/> allows.</summary>
        public const float Slides = 3f, Sinks = 12f, Buried = 32f, Shorts = 4f, Beyonds = .6f, Jolts = 1f;
        /// <summary>What a joint may gain between two measurements, degrees a second: a leg that lands and pushes off at speed has to.</summary>
        private static float Hardest(float speed) => 900f + 640f * speed;

        private readonly BeastBody _beast;
        private readonly HorseMotor _motor;
        private readonly Transform[] _joints;
        private readonly Quaternion[] _turned;
        private readonly Vector3[] _speed, _planted = new Vector3[4];
        private readonly bool[] _air = new bool[4];
        private readonly Dictionary<string, (float size, string where)> _worst = new Dictionary<string, (float, string)>();
        private readonly System.Diagnostics.Stopwatch _work = new System.Diagnostics.Stopwatch();
        private readonly SkinnedMeshRenderer[] _skins;
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly Mesh _thin = new Mesh();
        private readonly Mesh _baked = new Mesh();
        private int _frame;
        private GameObject _statue;

        public float WorstSlide { get; private set; }
        public float WorstSink { get; private set; }
        public float WorstBuried { get; private set; }
        /// <summary>A body so much larger lies so much deeper in its own fur.</summary>
        private float _large = 1f;
        public float WorstShort { get; private set; }
        public float WorstBeyond { get; private set; }
        public float WorstJolt { get; private set; }
        public int Failed => (WorstSlide < Slides ? 0 : 1) + (WorstSink < Sinks ? 0 : 1) + (WorstBuried < Buried * _large ? 0 : 1) + (WorstShort < Shorts ? 0 : 1) + (WorstBeyond < Beyonds ? 0 : 1) + (WorstJolt < Jolts ? 0 : 1);

        public static Part[] Course(BeastKind kind)
        {
            bool bear = kind == BeastKind.Bear;
            var parts = new List<Part>
            {
                new Part("stand", 10f, HorsePace.Stand, 0f, 1f), new Part("sniff", 7.4f, HorsePace.Stand, 0f, .5f, BeastDeed.Sniff), new Part("start", 2.4f, HorsePace.Walk, 0f, .1f),
                new Part("walk", 5f, HorsePace.Walk, 0f, 2f), new Part("walk_turn", 4f, HorsePace.Walk, 45f, 1.5f), new Part("to_trot", 2f, HorsePace.Trot), new Part("trot", 4f, HorsePace.Trot, 0f, 1.5f),
                new Part("trot_turn", 3f, HorsePace.Trot, -45f, 1.2f), new Part("to_gallop", 3f, HorsePace.Gallop, 0f, 0f), new Part("gallop", 4f, HorsePace.Gallop, 0f, 1.5f),
                new Part("gallop_turn", 4f, HorsePace.Gallop, 32f, 1.5f), new Part("gallop_other", 3f, HorsePace.Gallop, -32f), new Part("hit_running", 2f, HorsePace.Gallop, 0f, .0f, BeastDeed.Hit), new Part("to_stop", 4f, HorsePace.Stand, 0f, 0f),
                new Part("turn_on_the_spot", 4f, HorsePace.Stand, 60f, 1f), new Part("threat", 4f, HorsePace.Stand, 0f, .3f, threatens: true), new Part("hit", 1.8f, HorsePace.Stand, 0f, .02f, BeastDeed.Hit), new Part("hit_left", 1.8f, HorsePace.Stand, 0f, -1f, BeastDeed.Hit, true)
            };
            if (bear)
            {
                parts.Add(new Part("roar", 4f, HorsePace.Stand, 0f, .2f, BeastDeed.Roar));
                parts.Add(new Part("rear", 7.2f, HorsePace.Stand, 0f, .3f, BeastDeed.Rear));
                parts.Add(new Part("strike", 2.1f, HorsePace.Stand, 0f, .1f, BeastDeed.Strike));
                parts.Add(new Part("strike_left", 2.1f, HorsePace.Stand, 0f, -1f, BeastDeed.Strike, true));
            }
            else
            {
                parts.Add(new Part("listen", 5.4f, HorsePace.Stand, 0f, .5f, BeastDeed.Listen));
                parts.Add(new Part("howl", 8.4f, HorsePace.Stand, 0f, .4f, BeastDeed.Howl));
                parts.Add(new Part("stalk", 6f, HorsePace.Walk, 0f, 3f, stalks: true));
                parts.Add(new Part("stalk_threat", 4f, HorsePace.Walk, 0f, 2f, stalks: true, threatens: true));
                parts.Add(new Part("stand_again", 1.5f, HorsePace.Stand)); // or the pictures of the bite are over before it bites
                parts.Add(new Part("snap", 2f, HorsePace.Stand, 0f, .05f, BeastDeed.Snap));
                parts.Add(new Part("leap", 2.6f, HorsePace.Stand, 0f, .15f, BeastDeed.Leap));
                parts.Add(new Part("leap_running", 2.4f, HorsePace.Gallop, 0f, -1f));
                parts.Add(new Part("leap_running", 1.6f, HorsePace.Gallop, 0f, .0f, BeastDeed.Leap));
                parts.Add(new Part("to_stop_again", 3.5f, HorsePace.Stand));
            }
            parts.Add(new Part("die", 5f, HorsePace.Stand, 0f, .05f, BeastDeed.Die));
            parts.Add(new Part("run_again", 4f, HorsePace.Gallop));
            parts.Add(new Part("die_running", 5f, HorsePace.Stand, 0f, .0f, BeastDeed.Die, true));
            return parts.ToArray();
        }

        public BeastTrial(BeastBody beast)
        {
            (_beast, _motor, _large) = (beast, beast.Motor, beast.Definition.kind == BeastKind.Bear ? BeastNature.Grown : 1f);
            beast.Ready();
            _joints = beast.GetComponentsInChildren<Transform>().Where(t => t != beast.transform && t.parent != beast.transform && t.name != "Root" && t.name != "Breath" && t.GetComponent<Renderer>() == null).ToArray();
            _turned = new Quaternion[_joints.Length];
            _speed = new Vector3[_joints.Length];
            _skins = beast.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(s => s.name).ToArray();
        }

        /// <param name="folder">Where pictures and the report go; null measures only.</param>
        /// <param name="only">Only these parts are photographed; null all.</param>
        public string Run(Vector3 from, float yaw, IEnumerable<Part> course, Camera view = null, string folder = null, string name = "", string[] only = null)
        {
            _motor.Place(from, yaw);
            _beast.Forget();
            for (int i = 0; i < 4; i++) _air[i] = true;
            _frame = 0;
            foreach (Part part in course)
            {
                if (_beast.IsDead) { _beast.Forget(); for (int i = 0; i < 4; i++) _air[i] = true; _frame = 0; } // it stands up for the next one: no jolt of its own
                float time = 0f, next = part.From, pace = part.Stalks ? _beast.Definition.stalks : _motor.Definition.paces.Speed(part.Pace);
                int shot = 0, frames = Mathf.RoundToInt(part.Seconds / Step);
                bool pictures = view != null && part.From >= 0f && (only == null || only.Contains(part.Name));
                (_beast.Stalks, _beast.Threatens) = (part.Stalks, part.Threatens);
                if (part.Deed != null) _beast.Do(part.Deed.Value, part.Left);
                Texture2D sheet = pictures ? new Texture2D(Wide * Columns, High * Views, TextureFormat.RGB24, false) : null;
                float middle = _beast.Act != null && _beast.Act.Strikes > 0f ? _beast.Act.Strikes : -1f, last = part.Deed != null && _beast.Act != null ? Mathf.Min(part.Seconds, _beast.Act.Stays ? _beast.Act.Strikes * 1.9f : _beast.Act.Seconds) : part.Seconds;
                for (int i = 0; i < frames; i++, _frame++, time += Step)
                {
                    _motor.Want(pace, part.Turn);
                    _work.Start();
                    _motor.Tick(Step);
                    _beast.Step(Step);
                    _work.Stop();
                    Measure(part, time);
                    if (!pictures || shot >= Columns || time < next) continue;
                    Cast();
                    for (int v = 0; v < Views; v++) Shoot(view, sheet, shot, v, part.Deed == BeastDeed.Rear || part.Deed == BeastDeed.Leap);
                    if (name == "" && (shot == 3 || shot == 5)) Save(view, $"{folder}/near_{part.Name}{(shot == 3 ? "" : "_2")}.png");
                    shot++;
                    next += part.OneStride ? 1f / _beast.Gait.Rate / Columns : (last - part.From) / Columns * (part.Deed == BeastDeed.Snap ? .6f : 1f);
                }
                if (!pictures) continue;
                sheet.Apply();
                Directory.CreateDirectory(folder);
                File.WriteAllBytes($"{folder}/{name}{part.Name}.png", sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            (_beast.Stalks, _beast.Threatens) = (false, false);
            if (_statue != null) { Object.DestroyImmediate(_statue); foreach (SkinnedMeshRenderer skin in _skins) skin.enabled = true; }
            return Report();
        }

        private void Note(string what, float size, Part part, float time)
        {
            if (!_worst.TryGetValue(what, out var known) || size > known.size) _worst[what] = (size, $"{part.Name} {time:0.00} s, frame {_frame}");
        }

        private static readonly string[] LegNames = { "left hind", "left fore", "right hind", "right fore" };
        private static readonly string[] ForeJoints = { "blade", "shoulder", "elbow", "wrist", "toes" }, HindJoints = { "hip", "knee", "ankle", "toes" };

        /// <summary>Set by whoever looks for the cause of something: every leg in every frame, as a table.</summary>
        public static StringBuilder Trace;

        private void Measure(Part part, float time)
        {
            if (Trace != null)
                for (int i = 0; i < 4; i++)
                {
                    BeastLeg leg = _beast.Legs[i];
                    Trace.AppendLine(FormattableString.Invariant($"{_beast.Definition.kind},{part.Name},{_frame},{time:0.000},{i},{(leg.InAir ? 1 : 0)},{(leg.Held ? 1 : 0)},{_beast.Gait.At(i):0.000},{_beast.Gait.Duty:0.000},{leg.Heel:0.0},{leg.Short:0.0000},{leg.Ball.y:0.0000},") + string.Join(",", leg.Angles.Select(a => a.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))));
                }
            for (int i = 0; i < 4; i++)
            {
                BeastLeg leg = _beast.Legs[i];
                Vector3 ball = leg.Ball;
                if (!leg.InAir)
                {
                    if (_air[i]) _planted[i] = ball;
                    Vector3 off = ball - _planted[i];
                    float slid = new Vector2(off.x, off.z).magnitude * 1000f;
                    WorstSlide = Mathf.Max(WorstSlide, slid);
                    Note("slides, mm: " + LegNames[i], slid, part, time);
                    WorstShort = Mathf.Max(WorstShort, leg.Short * 1000f);
                    Note("too short, mm: " + LegNames[i], leg.Short * 1000f, part, time);
                }
                _air[i] = leg.InAir;
                foreach (Vector3 p in new[] { ball, leg.Tip })
                {
                    if (leg.Held || !HorseGround.At(p, out Vector3 ground, out _)) continue; // what the body carries is measured with the skin
                    WorstSink = Mathf.Max(WorstSink, (ground.y - p.y) * 1000f);
                    Note("sinks, mm: " + LegNames[i], (ground.y - p.y) * 1000f, part, time);
                    if (!leg.InAir && p == ball) Note("floats, mm: " + LegNames[i], (p.y - ground.y) * 1000f, part, time);
                }
                string[] joints = leg.Fore ? ForeJoints : HindJoints;
                for (int a = 0; a < joints.Length; a++)
                {
                    float beyond = leg.Ranges[a].Beyond(leg.Angles[a]);
                    WorstBeyond = Mathf.Max(WorstBeyond, beyond);
                    Note($"beyond its range, degrees: {(leg.Fore ? "fore" : "hind")} {joints[a]}", beyond, part, time);
                    Note($"folds to: {(leg.Fore ? "fore" : "hind")} {joints[a]}", leg.Angles[a], part, time);
                    Note($"opens to: {(leg.Fore ? "fore" : "hind")} {joints[a]}", -leg.Angles[a], part, time);
                }
            }
            // Against the joint above it: what the whole body does is no jolt of the ear.
            for (int j = 0; j < _joints.Length; j++)
            {
                Quaternion now = _joints[j].name == "Trunk" ? Quaternion.Inverse(_beast.transform.rotation) * _joints[j].rotation : _joints[j].localRotation;
                (now * Quaternion.Inverse(_turned[j])).ToAngleAxis(out float angle, out Vector3 axis);
                if (angle > 180f) angle -= 360f;
                Vector3 speed = _frame == 0 || float.IsInfinity(axis.x) || float.IsNaN(axis.x) ? Vector3.zero : axis * (angle / Step);
                if (_frame > 1)
                {
                    float jolt = (speed - _speed[j]).magnitude;
                    float hard = jolt / Hardest(_motor.Speed);
                    WorstJolt = Mathf.Max(WorstJolt, hard);
                    Note($"harder than it may be: {part.Name}", hard, part, time);
                    Note($"jolt in {part.Name}, degrees a second: {_joints[j].name}", jolt, part, time);
                }
                (_turned[j], _speed[j]) = (now, speed);
            }
            if (_frame % 12 != 0 || part.Deed == null && part.Pace != HorsePace.Stand && !part.Stalks) return;
            SkinnedMeshRenderer thin = _skins[_skins.Length - 1];
            thin.BakeMesh(_thin, true);
            _thin.GetVertices(_points);
            Matrix4x4 to = thin.transform.localToWorldMatrix;
            float deepest = -1f;
            Vector3 there = Vector3.zero;
            foreach (Vector3 p in _points)
            {
                Vector3 at = to.MultiplyPoint3x4(p);
                float under = HorseStudio.Height(at.x, at.z) - at.y;
                if (under > deepest) (deepest, there) = (under, at);
            }
            WorstBuried = Mathf.Max(WorstBuried, deepest * 1000f);
            string what = "skin under the ground, mm: " + part.Name;
            if (_worst.TryGetValue(what, out var before) && before.size >= deepest * 1000f) return;
            Note(what, deepest * 1000f, part, time);
            _worst[what] = (deepest * 1000f, $"{part.Name} {time:0.00} s, frame {_frame}, " + _joints.OrderBy(j => (j.position - there).sqrMagnitude).First().name);
        }

        private string Report()
        {
            var text = new StringBuilder();
            text.AppendLine($"slides {WorstSlide:0.0} mm, sinks {WorstSink:0.0} mm, skin under the ground {WorstBuried:0} mm, leg too short {WorstShort:0.0} mm, beyond a joint {WorstBeyond:0.0} degrees, hardest jolt {WorstJolt:0.00} of what may be");
            text.AppendLine($"FAILED {Failed}");
            text.AppendLine($"moving and posing one: {_work.Elapsed.TotalMilliseconds / Mathf.Max(1, _frame):0.000} ms a frame");
            foreach (var one in _worst.Where(w => !w.Key.StartsWith("jolt")).OrderBy(w => w.Key)) text.AppendLine($"{one.Key,-46} {one.Value.size,8:0.00}   {one.Value.where}");
            foreach (var group in _worst.Where(w => w.Key.StartsWith("jolt")).GroupBy(w => w.Key.Substring(0, w.Key.IndexOf(','))))
                foreach (var one in group.OrderByDescending(w => w.Value.size).Take(3)) text.AppendLine($"{one.Key,-60} {one.Value.size,8:0}   {one.Value.where}");
            return text.ToString();
        }

        /// <summary>Skins follow their bones only once in a frame of the engine, and here many moments go by in one: so a statue is photographed.</summary>
        private void Cast()
        {
            SkinnedMeshRenderer skin = _skins[0];
            if (_statue == null)
            {
                foreach (SkinnedMeshRenderer s in _skins) s.enabled = false;
                _statue = new GameObject("Statue", typeof(MeshFilter), typeof(MeshRenderer));
                _statue.GetComponent<MeshFilter>().sharedMesh = _baked;
                _statue.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            }
            skin.BakeMesh(_baked, true);
            _statue.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            _statue.transform.localScale = skin.transform.lossyScale;
        }

        private float Tall => _beast.Definition.kind == BeastKind.Bear ? BeastNature.Grown : .84f;

        private void Shoot(Camera view, Texture2D sheet, int column, int row, bool high)
        {
            Transform t = _beast.transform;
            Vector3 middle = t.position + Vector3.up * Tall * (high ? 1.05f : .66f), to = row == 0 ? -t.right : row == 1 ? t.forward + t.right * .02f : (t.forward * .8f - t.right).normalized, eye = middle + to * 7f * Tall + Vector3.up * (row == 2 ? 1.1f : .2f);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
            view.fieldOfView = high ? 21f : row == 1 ? 15f : 17f;
            HorseTrial.Photograph(view, sheet, Wide, High, column * Wide, (Views - 1 - row) * High);
        }

        /// <summary>One moment large enough to judge skin and joints.</summary>
        private void Save(Camera view, string file)
        {
            Transform t = _beast.transform;
            Vector3 middle = t.position + Vector3.up * Tall * .72f, eye = middle + (t.forward * .75f - t.right).normalized * 5f * Tall + Vector3.up * .45f;
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
            view.fieldOfView = 27f;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var picture = new Texture2D(1200, 900, TextureFormat.RGB24, false);
            HorseTrial.Photograph(view, picture, 1200, 900, 0, 0);
            File.WriteAllBytes(file, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }
    }
}
