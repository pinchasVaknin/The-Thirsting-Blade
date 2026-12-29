using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>What every tool needs that plays by itself, looks and writes down whether it was right: its folder, its report, its pictures, and a player it leads.</summary>
    public abstract class Watching : MonoBehaviour, IPlayerIntentSource
    {
        protected const float Step = 1f / 60f;

        [SerializeField] protected PlayerController player;
        [SerializeField] protected RegionStreamer streamer;
        [SerializeField] protected TalkDirector talk;
        [SerializeField] protected Hud hud;
        [SerializeField] protected CameraRig cameraRig;

        private readonly StringBuilder _log = new StringBuilder();
        private readonly System.Collections.Generic.List<float> _frames = new System.Collections.Generic.List<float>(20000);
        private string _folder;
        private int _failed, _errors, _shots;
        protected bool AsPlayed { get; private set; }
        protected Combatant Self { get; private set; }
        protected SwordAnimator Body { get; private set; }
        protected Animator Bones { get; private set; }
        protected PlayerIntent Next;

        public PlayerIntent Read() => Next;

        /// <summary>How it is called, and its report.</summary>
        protected abstract string Called { get; }
        protected abstract string Report { get; }
        protected abstract IEnumerator Watch();
        /// <summary>It was called without a folder: to be played.</summary>
        protected virtual void Played() { }
        /// <summary>Before anything is loaded: where he begins.</summary>
        protected virtual void Begins(bool played) { }

        protected static bool Asked(string part) => Array.IndexOf(Environment.GetCommandLineArgs(), part) >= 0;

        protected virtual void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Called);
            if (at < 0) { enabled = false; return; }
            bool played = at + 1 >= args.Length || args[at + 1].StartsWith("-");
            Begins(played);
            if (played) { Played(); return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) Say(message + "\n" + stack);
                if (type == LogType.Exception && !IsInvoking(nameof(End))) Invoke(nameof(End), 4f); // nobody waits for what is broken
            };
            StartCoroutine(Runs());
        }

        private IEnumerator Runs()
        {
            float began = Time.realtimeSinceStartup;
            while ((!streamer.Ready || !player.isActiveAndEnabled) && Time.realtimeSinceStartup - began < 40f) yield return null;
            (Self, Body, Bones) = (player.GetComponent<Combatant>(), player.GetComponent<SwordAnimator>(), player.GetComponentInChildren<Animator>());
            player.UseInput(this);
            hud.FadeIn();
            AsPlayed = Asked("-asplayed");
            if (!AsPlayed) { Time.captureDeltaTime = Step; QualitySettings.vSyncCount = 0; }
            yield return Watch();
            End();
        }

        protected virtual void Update() { if (AsPlayed) _frames.Add(Time.unscaledDeltaTime * 1000f); }

        protected void Say(string what) => _log.AppendLine("       " + what);

        protected bool Check(bool right, string what)
        {
            if (!right) _failed++;
            _log.AppendLine($"{(right ? "ok    " : "FAILED")} {what}");
            return right;
        }

        protected virtual void End()
        {
            if (AsPlayed && _frames.Count > 0) Measured();
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, Report), _log.ToString());
            Application.Quit();
        }

        private void Measured()
        {
            float sum = 0f;
            int late = 0;
            foreach (float one in _frames) { sum += one; if (one > 25f) late++; }
            _frames.Sort();
            Check(sum / _frames.Count < 17.2f, $"{_frames.Count} frames, {sum / _frames.Count:0.0} ms on average, 99 of 100 under {_frames[(int)(_frames.Count * .99f)]:0.0}, longest {_frames[_frames.Count - 1]:0.0}, {late} late");
        }

        // ------------------------------------------------ he is led
        protected static IEnumerator Pass(float seconds) { for (float t = 0f; t < seconds; t += AsStep) yield return null; }
        private static float AsStep => Time.captureDeltaTime > 0f ? Step : Time.deltaTime;

        /// <summary>One key for one frame.</summary>
        protected IEnumerator Press(PlayerIntent keys) { Next = keys; yield return null; Next = default; yield return null; }

        protected static Vector3 Ground(Vector3 at) => Physics.Raycast(at + Vector3.up * (at.y == 0f ? 95f : 3f), Vector3.down, out RaycastHit hit, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point : at;

        protected void Put(Vector3 at, Vector3 looksAt)
        {
            at = Ground(at);
            Quaternion way = Quaternion.LookRotation(Vector3.ProjectOnPlane(looksAt - at, Vector3.up));
            Self.Motor.Teleport(at + Vector3.up * .04f, way);
            cameraRig.LookAlong(way.eulerAngles.y);
        }

        /// <summary>The keys that lead him that way, as the camera sees it.</summary>
        protected static Vector2 Toward(Vector3 way)
        {
            Vector3 to = Vector3.ProjectOnPlane(way, Vector3.up).normalized, seen = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            return new Vector2(Vector3.Dot(to, Vector3.Cross(Vector3.up, seen)), Vector3.Dot(to, seen));
        }

        protected IEnumerator GoesTo(Vector3 goal, bool runs, Func<bool> until, float most, float near = .3f)
        {
            for (float t = 0f; t < most && !(until != null && until()); t += AsStep)
            {
                Vector3 to = Vector3.ProjectOnPlane(goal - Self.transform.position, Vector3.up);
                if (to.magnitude < near) break;
                Next = new PlayerIntent { Run = runs, Move = Toward(to) };
                yield return null;
            }
            Next = default;
        }

        // ------------------------------------------------ pictures
        protected void Shoot(string name) { if (!AsPlayed) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:000}_{name}.png")); }

        protected void Snap(string name, Vector3 eye, Vector3 at, float angle)
        {
            if (AsPlayed) return;
            Camera view = Camera.main;
            (Vector3 place, Quaternion turn, float field) = (view.transform.position, view.transform.rotation, view.fieldOfView);
            view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            view.fieldOfView = angle;
            var target = new RenderTexture(1280, 720, 24);
            view.targetTexture = target;
            view.Render();
            view.targetTexture = null;
            RenderTexture.active = target;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(_folder, $"{_shots++:000}_{name}.png"), picture.EncodeToPNG());
            Destroy(target);
            Destroy(picture);
            view.transform.SetPositionAndRotation(place, turn);
            view.fieldOfView = field;
        }
    }
}
