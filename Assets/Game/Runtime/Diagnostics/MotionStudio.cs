using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// Started with "-viewer": plays recorded movement like a film that can be stopped, slowed and stepped frame by frame.
    /// "-editor" opens the <see cref="MotionEditor"/> instead, where movements are corrected by hand.
    /// "-record" films it anew. "-sheet &lt;file.png&gt; &lt;from&gt; &lt;to&gt; &lt;step&gt; [side] [hands|legs|arms|left|right]" writes pictures of those frames and quits,
    /// To try things quickly: "-film &lt;file&gt;" keeps the recording elsewhere, "-until &lt;part&gt;" stops before that part, "-fabric calm=6,fall=2" changes what the skirts are made of.
    /// "-covered &lt;file.csv&gt;" how far the skirt stands out over the scabbard of the blue fighter. "-measure &lt;file.csv&gt;" the path of the main joints and the sword of the blue fighter,
    /// and next to it a list of everything that looks wrong (<see cref="MotionAudit"/>).
    /// </summary>
    public sealed class MotionStudio : MonoBehaviour
    {
        public const string SceneName = "MotionStudio";
        private static readonly float[] Speeds = { .1f, .25f, .5f, 1f };
        private static readonly Color Dark = new Color(0f, 0f, 0f, .55f), Pale = new Color(1f, 1f, 1f, .35f), Accent = new Color(1f, .72f, .25f);

        [SerializeField] private GameObject blue;
        [SerializeField] private GameObject red;
        [SerializeField] private GameObject bareBlue;
        [SerializeField] private GameObject bareRed;
        [SerializeField] private Camera view;

        private Transform[] _joints;
        private Transform _blueHips, _redHips;
        private MotionRecording _film;
        private bool _ready, _playing = true, _scrubbing;
        private float _at, _heldFor;
        private int _speed = 3;
        private float _yaw = 70f, _pitch = 8f, _distance = 4.2f;
        private bool _followBoth = true;
        private Transform _closeUp;
        private GUIStyle _big, _small;

        private static bool Asked(string flag) => Array.IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;
        private static string Given(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, flag);
            return at < 0 ? null : args[at + 1];
        }
        private static string FilmPath => Given("-film") ?? Path.Combine(Application.dataPath, "..", Asked("-bare") ? "Motion.bare.film" : "Motion.film");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OpenIfAsked()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.FindIndex(args, a => a == "-viewer" || a == "-record" || a == "-sheet" || a == "-measure" || a == "-covered" || a == "-editor" || a == "-editorcheck") < 0) return;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects()) root.SetActive(false); // the world must not start loading
            SceneManager.LoadScene(SceneName);
        }

        private IEnumerator Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            string[] args = Environment.GetCommandLineArgs();
            int check = Array.IndexOf(args, "-editorcheck");
            bool bare = Asked("-bare") || Asked("-editor") || check >= 0; // joints are judged on the bare body
            Combatant a = Enter(bare ? bareBlue : blue), b = Enter(bare ? bareRed : red);
            if (check >= 0 || Array.IndexOf(args, "-editor") >= 0)
            {
                gameObject.AddComponent<MotionEditor>().Open(a, b, view, check >= 0 ? args[check + 1] : null);
                enabled = false;
                yield break;
            }
            var joints = new List<Transform>();
            joints.AddRange(a.GetComponentsInChildren<Transform>(true));
            joints.AddRange(b.GetComponentsInChildren<Transform>(true));
            _joints = joints.ToArray();
            _blueHips = a.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            _redHips = b.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);

            bool record = Array.IndexOf(args, "-record") >= 0;
            _film = record ? null : MotionRecording.Load(FilmPath, _joints.Length);
            if (_film == null) yield return Record(a, b);
            foreach (Combatant c in new[] { a, b })
            {
                foreach (MonoBehaviour part in c.GetComponentsInChildren<MonoBehaviour>()) part.enabled = false;
                c.GetComponentInChildren<Animator>().enabled = false;
            }
            int measure = Array.IndexOf(args, "-measure");
            if (measure >= 0) { Measure(args[measure + 1], a); File.WriteAllText(args[measure + 1] + ".audit.txt", MotionAudit.Run(_film, _joints, a, b)); Application.Quit(); yield break; }
            if (Given("-covered") != null) { MeasureCovered(Given("-covered"), a); Application.Quit(); yield break; }
            int sheet = Array.IndexOf(args, "-sheet");
            if (sheet >= 0) yield return WriteSheet(args, sheet);
            if (sheet >= 0 || record) Application.Quit();
            _ready = true;
        }

        /// <summary>A fighter without a mind of its own; the script tells it what to do.</summary>
        private static Combatant Enter(GameObject prefab)
        {
            GameObject person = Instantiate(prefab);
            foreach (Type mind in new[] { typeof(PlayerController), typeof(EnemyController), typeof(BladeTrail) })
                if (person.TryGetComponent(mind, out Component part)) ((MonoBehaviour)part).enabled = false;
            return person.GetComponent<Combatant>();
        }

        private IEnumerator Record(Combatant a, Combatant b)
        {
            _film = new MotionRecording(_joints.Length);
            foreach (Combatant c in new[] { a, b }) foreach (ICloth cloth in c.GetComponents<ICloth>()) cloth.NeverRests = true;
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = 1f / MotionRecording.Rate;
            bool rolling = false;
            string outcome = "";
            Combatant.BladeContact += (striker, victim, result, point) => outcome = $"   {result}";
            string until = Given("-until");
            bool done = false;
            var script = new MotionScript(a, b, part => { if (part != null && part == until) { done = true; return; } rolling = part != null; outcome = ""; if (rolling) _film.Begin(part); });
            StartCoroutine(WhenOver(StartCoroutine(script.Play()), () => done = true));
            var endOfFrame = new WaitForEndOfFrame();
            var clothes = new List<GarmentCloth>();
            var skirts = new List<(HangingCloth cloth, Transform hips, Vector3[] at, Vector3[] speed)>();
            foreach (Combatant c in new[] { a, b })
                if (c.TryGetComponent(out HangingCloth skirt)) { TryFabric(skirt); skirts.Add((skirt, c.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips), new Vector3[skirt.Rows * skirt.Columns], new Vector3[skirt.Rows * skirt.Columns])); }
            var report = new System.Text.StringBuilder("frame,who,escaped,stretched,jolt,where\n");
            foreach (Combatant c in new[] { a, b }) if (c.TryGetComponent(out GarmentCloth worn)) clothes.Add(worn);
            int slipped = 0;
            float stretched = 0f;
            string where = "", worst = "";
            var pulls = new List<string>();
            while (!done)
            {
                yield return endOfFrame;
                foreach (GarmentCloth cloth in clothes)
                {
                    if (!rolling) continue;
                    float now = cloth.Stretched(out string thread);
                    if (now > .25f) pulls.Add(thread);
                    if (now > stretched) { stretched = now; worst = $"{thread}, frame {_film.Length}"; }
                    for (int p = 0; p < cloth.Pieces; p++)
                    {
                        if (cloth.Slipped(p) > 0 && slipped++ % 100 == 0) where += $" {_film.Length}";
                        for (int r = 0; r < cloth.Rows(p); r++) if (cloth.Slipped(p, r)) pulls.Add($"off: {cloth.name} {cloth.PieceName(p)} {r}");
                    }
                }
                if (rolling) foreach (var skirt in skirts) report.AppendLine($"{_film.Length},{skirt.cloth.name},{skirt.cloth.Escaped()},{skirt.cloth.Stretched(out string tight):0.000},{Jolt(skirt.cloth, skirt.hips, skirt.at, skirt.speed):0.000},{tight}");
                if (rolling) _film.Add(_joints, $"Blue: {Describe(a.Fighter)}     Red: {Describe(b.Fighter)}{outcome}");
            }
            Time.captureDeltaTime = 0f;
            QualitySettings.vSyncCount = 1;
            _film.Save(FilmPath);
            File.WriteAllText(FilmPath + ".skirt.csv", report.ToString());
            Debug.Log($"CLOTH slipped off an arm in {slipped} frames:{where}; stretched at most {stretched:P1} at {worst}; by more than a quarter in {pulls.Count(p => p[0] == 'C')} frames");
            foreach (IGrouping<string, string> g in pulls.GroupBy(p => p).OrderByDescending(g => g.Count()).Take(20)) Debug.Log($"CLOTH {g.Key} {g.Count()}");
        }

        private static void TryFabric(HangingCloth skirt)
        {
            if (Given("-fabric") == null) return;
            skirt.Fabric = Instantiate(skirt.Fabric);
            foreach (string change in Given("-fabric").Split(','))
                typeof(FabricDefinition).GetField(change.Split('=')[0]).SetValue(skirt.Fabric, float.Parse(change.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>How suddenly the cloth changes its speed, seen from the hips: metres per second within one frame, for the liveliest twentieth of it. Cloth that jumps shows here.</summary>
        private static float Jolt(HangingCloth cloth, Transform hips, Vector3[] at, Vector3[] speed)
        {
            var jolts = new float[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 now = hips.InverseTransformPoint(cloth.Point(i / cloth.Columns, i % cloth.Columns)), v = (now - at[i]) * MotionRecording.Rate;
                jolts[i] = (v - speed[i]).magnitude;
                at[i] = now;
                speed[i] = v;
            }
            Array.Sort(jolts);
            return jolts[jolts.Length * 19 / 20];
        }

        private static IEnumerator WhenOver(Coroutine play, Action then) { yield return play; then(); }

        private static string Describe(Fighter f) => f.State == CombatState.Idle || f.State == CombatState.Dead || f.State == CombatState.Dodge ? f.State.ToString() : $"{f.State} {f.Line}";

        private void Update()
        {
            if (!_ready || Keyboard.current == null) return;
            Keyboard keys = Keyboard.current;
            if (keys.escapeKey.wasPressedThisFrame) Application.Quit();
            if (keys.spaceKey.wasPressedThisFrame) _playing = !_playing;
            if (keys.upArrowKey.wasPressedThisFrame) _speed = Mathf.Min(_speed + 1, Speeds.Length - 1);
            if (keys.downArrowKey.wasPressedThisFrame) _speed = Mathf.Max(_speed - 1, 0);
            if (keys.fKey.wasPressedThisFrame) _followBoth = !_followBoth;
            if (keys.digit1Key.wasPressedThisFrame) Look(180f, 6f);
            if (keys.digit2Key.wasPressedThisFrame) Look(90f, 6f);
            if (keys.digit3Key.wasPressedThisFrame) Look(0f, 6f);
            if (keys.digit4Key.wasPressedThisFrame) Look(90f, 85f);
            if (keys.pageDownKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame) JumpPart(1);
            if (keys.pageUpKey.wasPressedThisFrame || keys.qKey.wasPressedThisFrame) JumpPart(-1);
            StepWith(keys.rightArrowKey, 1);
            StepWith(keys.leftArrowKey, -1);

            if (_playing) _at += Time.unscaledDeltaTime * MotionRecording.Rate * Speeds[_speed];
            UseMouse();
            if (_at >= _film.Length) _at = _playing ? 0f : _film.Length - 1;
            _at = Mathf.Max(0f, _at);
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            ShowFrame(_playing ? _at : Mathf.Floor(_at));
        }

        private void ShowFrame(float frame)
        {
            _film.Show(frame, _joints);
            float gap = (_blueHips.position - _redHips.position).magnitude, distance = _distance;
            Vector3 middle = _blueHips.position;
            if (_followBoth && gap < 5f) { middle = (_blueHips.position + _redHips.position) * .5f; distance += gap * .5f; }
            middle.y = .95f;
            if (_closeUp != null) middle = _closeUp.position;
            Quaternion turn = Quaternion.Euler(_pitch, _yaw, 0f);
            view.transform.SetPositionAndRotation(middle - turn * Vector3.forward * distance, turn);
        }

        private void Look(float yaw, float pitch) { _yaw = yaw; _pitch = pitch; }

        private void JumpPart(int step)
        {
            int part = _film.PartAt((int)_at);
            if (step < 0 && _at - _film.Parts[part].start > 20f) step = 0; // first back to the start of this one
            _at = _film.Parts[Mathf.Clamp(part + step, 0, _film.Parts.Count - 1)].start;
        }

        /// <summary>One press is one frame; holding the key keeps stepping.</summary>
        private void StepWith(KeyControl key, int step)
        {
            if (key.wasPressedThisFrame) { _playing = false; _heldFor = -.35f; _at = Mathf.Floor(_at) + step; }
            else if (key.isPressed && (_heldFor += Time.unscaledDeltaTime) > .06f) { _heldFor = 0f; _at += step; }
        }

        private void UseMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            Rect bar = Bar();
            if (mouse.leftButton.wasPressedThisFrame) _scrubbing = at.y < Screen.height - bar.yMin + 14f;
            if (mouse.leftButton.isPressed)
            {
                if (_scrubbing) { _playing = false; _at = Mathf.Clamp01((at.x - bar.x) / bar.width) * (_film.Length - 1); }
                else
                {
                    Vector2 drag = mouse.delta.ReadValue();
                    _yaw += drag.x * .3f;
                    _pitch = Mathf.Clamp(_pitch - drag.y * .3f, -5f, 88f);
                }
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel != 0f) _distance = Mathf.Clamp(_distance * (wheel > 0f ? .9f : 1.11f), 1.2f, 12f);
        }

        private static Rect Bar()
        {
            float margin = Screen.width * .03f;
            return new Rect(margin, Screen.height * .93f, Screen.width - margin * 2f, Screen.height * .022f);
        }

        private void OnGUI()
        {
            if (_big == null)
            {
                _big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                _small = new GUIStyle(GUI.skin.label);
                _big.normal.textColor = _small.normal.textColor = Color.white;
            }
            float h = Screen.height;
            _big.fontSize = (int)(h * .045f);
            _small.fontSize = (int)(h * .022f);
            if (!_ready) { GUI.Label(new Rect(h * .04f, h * .03f, h, h * .1f), "Recording the movements...", _big); return; }

            int frame = (int)_at, part = _film.PartAt(frame);
            Fill(new Rect(0f, 0f, Screen.width, h * .115f), Dark);
            GUI.Label(new Rect(h * .04f, h * .012f, h * .6f, h * .07f), $"FRAME {frame}", _big);
            GUI.Label(new Rect(h * .48f, h * .012f, h * .9f, h * .07f), _film.Parts[part].name, _big);
            GUI.Label(new Rect(h * .04f, h * .072f, Screen.width, h * .04f), _film.Note(frame), _small);
            Fill(new Rect(0f, h * .865f, Screen.width, h * .135f), Dark);
            GUI.Label(new Rect(h * .04f, h * .875f, Screen.width, h * .04f), $"{(_playing ? "Playing" : "Stopped")}  x{Speeds[_speed]}     Space stop/play   Left/Right one frame   Up/Down speed   Q/E movement   1-4 view   Drag turn   Wheel zoom   F follow {(_followBoth ? "both" : "blue")}   Esc close", _small);
            Rect bar = Bar();
            Fill(bar, Pale);
            foreach ((int start, string _) in _film.Parts) Fill(new Rect(bar.x + bar.width * start / _film.Length, bar.y - 4f, 2f, bar.height + 8f), Color.white);
            Fill(new Rect(bar.x + bar.width * frame / _film.Length - 3f, bar.y - 8f, 6f, bar.height + 16f), Accent);
        }

        private static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void Measure(string file, Combatant who)
        {
            var animator = who.GetComponentInChildren<Animator>();
            Transform sword = who.GetComponent<SwordAnimator>().Sword, root = who.transform;
            HumanBodyBones[] bones = { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.RightHand, HumanBodyBones.LeftHand, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightFoot, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperArm };
            var text = new System.Text.StringBuilder("frame,part");
            foreach (HumanBodyBones bone in bones) text.Append($",{bone}.x,{bone}.y,{bone}.z");
            text.AppendLine(",hips.right.x,hips.right.y,hips.right.z,sword.x,sword.y,sword.z,blade.x,blade.y,blade.z,root.x,root.z");
            for (int i = 0; i < _film.Length; i++)
            {
                _film.Show(i, _joints);
                text.Append($"{i},{_film.Parts[_film.PartAt(i)].name.Replace(",", "")}");
                foreach (HumanBodyBones bone in bones) Write(root.InverseTransformPoint(animator.GetBoneTransform(bone).position));
                Write(root.InverseTransformDirection(animator.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position).normalized);
                Write(root.InverseTransformPoint(sword.position));
                Write(root.InverseTransformDirection(sword.forward));
                text.AppendLine($",{root.position.x:0.0000},{root.position.z:0.0000}");
            }
            File.WriteAllText(file, text.ToString());

            void Write(Vector3 v) => text.Append($",{v.x:0.0000},{v.y:0.0000},{v.z:0.0000}");
        }

        /// <summary>
        /// The scabbard is worn over the skirt. For places along it, every few frames: how many millimetres of cloth lie farther out than its outer face (0: it is seen),
        /// and how much room there is between its axis and the leg.
        /// </summary>
        private void MeasureCovered(string file, Combatant who)
        {
            const int places = 14, every = 4;
            var animator = who.GetComponentInChildren<Animator>();
            var sword = who.GetComponent<SwordAnimator>();
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips), hip = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), knee = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            SkinnedMeshRenderer skin = who.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.sharedMaterials.Any(m => m.name.Contains("akama")));
            int[] triangles = ReadTriangles(skin.sharedMesh, Array.FindIndex(skin.sharedMaterials, m => m.name.Contains("akama")));
            var mesh = new Mesh();
            var points = new List<Vector3>();
            var text = new System.Text.StringBuilder("frame,part");
            for (int k = 0; k < places; k++) text.Append($",over{k}");
            for (int k = 0; k < places; k++) text.Append($",room{k}");
            text.AppendLine();
            var over = new float[places];
            var room = new float[places];
            for (int f = 0; f < _film.Length; f += every)
            {
                _film.Show(f, _joints);
                skin.BakeMesh(mesh, true);
                mesh.GetVertices(points);
                Matrix4x4 place = skin.transform.localToWorldMatrix;
                for (int i = 0; i < points.Count; i++) points[i] = place.MultiplyPoint3x4(points[i]);
                for (int k = 0; k < places; k++)
                {
                    Vector3 at = sword.ScabbardPoint(sword.ScabbardLength * (k + 1f) / places), way = Vector3.ProjectOnPlane(at - hips.position, Vector3.up).normalized, thigh = knee.position - hip.position;
                    way = Vector3.ProjectOnPlane(way, sword.Scabbard.forward).normalized;
                    over[k] = 0f;
                    for (int t = 0; t < triangles.Length; t += 3)
                    {
                        Vector3 a = points[triangles[t]];
                        if ((a - at).sqrMagnitude > .04f) continue;
                        if (Hit(at, way, a, points[triangles[t + 1]], points[triangles[t + 2]], out float far)) over[k] = Mathf.Max(over[k], far - .0125f);
                    }
                    room[k] = Vector3.Distance(at, hip.position + thigh * Mathf.Clamp01(Vector3.Dot(at - hip.position, thigh) / thigh.sqrMagnitude));
                }
                text.Append($"{f},{_film.Parts[_film.PartAt(f)].name.Replace(",", "")}");
                foreach (float x in over) text.Append($",{x * 1000f:0}");
                foreach (float x in room) text.Append($",{x * 1000f:0}");
                text.AppendLine();
            }
            File.WriteAllText(file, text.ToString());
        }

        /// <summary>The models are not readable in the game, which saves memory; the graphics card still has them.</summary>
        private static int[] ReadTriangles(Mesh mesh, int part)
        {
            using GraphicsBuffer buffer = mesh.GetIndexBuffer();
            UnityEngine.Rendering.SubMeshDescriptor of = mesh.GetSubMesh(part);
            var triangles = new int[of.indexCount];
            if (buffer.stride == 4) buffer.GetData(triangles, 0, of.indexStart, of.indexCount);
            else
            {
                var all = new ushort[buffer.count];
                buffer.GetData(all);
                for (int i = 0; i < triangles.Length; i++) triangles[i] = all[of.indexStart + i];
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] += of.baseVertex;
            return triangles;
        }

        private static bool Hit(Vector3 from, Vector3 way, Vector3 a, Vector3 b, Vector3 c, out float far)
        {
            Vector3 ab = b - a, ac = c - a, p = Vector3.Cross(way, ac), s = from - a, q = Vector3.Cross(s, ab);
            float det = Vector3.Dot(ab, p);
            far = 0f;
            if (Mathf.Abs(det) < 1e-12f) return false;
            float u = Vector3.Dot(s, p) / det, v = Vector3.Dot(way, q) / det;
            far = Vector3.Dot(ac, q) / det;
            return u >= 0f && v >= 0f && u + v <= 1f && far > 0f && far < .2f;
        }

        private IEnumerator WriteSheet(string[] args, int at)
        {
            const int width = 400, height = 440, columns = 6;
            int from = int.Parse(args[at + 2]), to = Mathf.Min(int.Parse(args[at + 3]), _film.Length - 1), step = int.Parse(args[at + 4]);
            if (at + 5 < args.Length && float.TryParse(args[at + 5], out float side)) _yaw = side;
            int count = (to - from) / step + 1, rows = (count + columns - 1) / columns;
            var target = new RenderTexture(width, height, 24);
            var sheet = new Texture2D(width * columns, height * rows, TextureFormat.RGB24, false);
            view.targetTexture = target;
            _distance = 3.1f;
            if (at + 6 < args.Length && args[at + 6] == "hands") { _closeUp = _blueHips.GetComponentInParent<SwordAnimator>().Sword; _distance = .9f; _followBoth = false; }
            if (at + 6 < args.Length && args[at + 6] == "legs") { _closeUp = _blueHips.GetComponentInParent<Animator>().GetBoneTransform(HumanBodyBones.LeftLowerLeg); _distance = 1.7f; _followBoth = false; }
            if (at + 6 < args.Length && args[at + 6] == "waist") { _closeUp = _blueHips.transform; _distance = 1.05f; _followBoth = false; }
            if (at + 6 < args.Length && args[at + 6] == "arms") { _closeUp = _blueHips.GetComponentInParent<Animator>().GetBoneTransform(HumanBodyBones.UpperChest); _distance = 1.25f; _followBoth = false; }
            if (at + 6 < args.Length && (args[at + 6] == "left" || args[at + 6] == "right"))
            {
                Animator body = _blueHips.GetComponentInParent<SwordAnimator>().GetComponentInChildren<Animator>();
                _closeUp = body.GetBoneTransform(args[at + 6] == "left" ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                _distance = .5f;
                _followBoth = false;
                view.nearClipPlane = .02f;
            }
            for (int i = 0; i < count; i++)
            {
                ShowFrame(from + i * step);
                yield return new WaitForEndOfFrame(); // the skin follows the joints once per frame
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, width, height), i % columns * width, (rows - 1 - i / columns) * height);
            }
            File.WriteAllBytes(args[at + 1], sheet.EncodeToPNG());
            var list = new System.Text.StringBuilder();
            foreach ((int start, string name) in _film.Parts) list.AppendLine($"{start} {name}");
            for (int i = from; i <= to; i += step) list.AppendLine($"  frame {i}: {_film.Note(i)}");
            File.WriteAllText(args[at + 1] + ".txt", list.ToString());
        }
    }
}
