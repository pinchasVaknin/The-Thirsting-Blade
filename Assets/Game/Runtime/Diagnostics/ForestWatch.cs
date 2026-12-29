using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-forest": begins on the high road through the cedars, without the story; "-from 650" so many metres along it.
    /// "-forest folder" goes the whole road faster than any horse, measures the frames and looks whether it is free; "-forest folder -pictures" photographs it, "-costs" says what is dear in the picture. FAILED must be 0 in forest.txt.
    /// </summary>
    [DefaultExecutionOrder(-100)] // he stands there before the session asks where he begins
    public sealed class ForestWatch : MonoBehaviour, IPlayerIntentSource
    {
        private const float Stride = .30f, Steepest = .24f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private CameraRig cameraRig;

        private readonly StringBuilder _log = new StringBuilder();
        private string _folder;
        private int _failed, _errors;
        private Combatant _self;

        /// <summary>It goes all of the road by itself: nobody shall stop it.</summary>
        public static bool Measures
        {
            get { string[] args = Environment.GetCommandLineArgs(); int at = Array.IndexOf(args, "-forest"); return at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("-"); }
        }

        public PlayerIntent Read() => default;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-forest"), from = Array.IndexOf(args, "-from");
            if (at < 0) { enabled = false; return; }
            float along = from >= 0 && from + 1 < args.Length && float.TryParse(args[from + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float asked) ? asked : 6f;
            player.transform.SetPositionAndRotation(On(along) + Vector3.up * 40f, Along(along));
            if (at + 1 >= args.Length || args[at + 1].StartsWith("-")) return;
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) => { if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _log.AppendLine(message + "\n" + stack); };
            StartCoroutine(Watch(Array.IndexOf(args, "-pictures") >= 0));
        }

        private static Vector3 On(float along)
        {
            (float x, float z) = CedarRoad.At(along);
            return new Vector3(x, 0f, z);
        }

        private static Quaternion Along(float along) => Quaternion.LookRotation(On(along + 3f) - On(along - 3f) + Vector3.forward * .001f);

        private void Check(bool right, string what)
        {
            if (!right) _failed++;
            _log.AppendLine($"{(right ? "ok    " : "FAILED")} {what}");
        }

        private static bool Ground(Vector3 at, out Vector3 point)
        {
            bool found = Physics.Raycast(new Vector3(at.x, 95f, at.z), Vector3.down, out RaycastHit hit, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore);
            Vector3 earth = TollGate.Earth(at);
            point = hit.point.y > earth.y + 3.2f ? earth : hit.point; // a bridge is walked over, the roof of the toll gate is not
            return found;
        }

        private IEnumerator Watch(bool pictures)
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            _self = player.GetComponent<Combatant>();
            player.UseInput(this);
            yield return new WaitForSecondsRealtime(1.5f);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-costs") >= 0) yield return Costs();
            else if (pictures) yield return Photograph();
            else yield return Ride();
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "forest.txt"), _log.ToString());
            Application.Quit();
        }

        private IEnumerator Ride()
        {
            var frames = new List<float>[CedarRoad.Pieces];
            for (int i = 0; i < frames.Length; i++) frames[i] = new List<float>();
            int missing = 0, blocked = 0, steep = 0, timed = 0;
            double gpu = 0, cpu = 0, wait = 0;
            var timing = new FrameTiming[1];
            float last = float.NaN, steepest = 0f, lastSteep = -99f, lastBlocked = -99f;
            // The way out of the village (Trails.North), before the high road begins.
            Vector3[] way = { new Vector3(-45f, 0f, 45.5f), new Vector3(-47.6f, 0f, 50f), new Vector3(-48.6f, 0f, 57f), new Vector3(-47.4f, 0f, 65f), new Vector3(-43f, 0f, 73f), new Vector3(-36.5f, 0f, 80.5f), new Vector3(-31.5f, 0f, 87f), new Vector3(-30f, 0f, 93f), new Vector3(-30f, 0f, 101f), On(6f) };
            int shut = 0;
            float before = float.NaN;
            for (int i = 0; i + 1 < way.Length; i++)
            for (float t = 0f; t < 1f; t += .5f / Vector3.Distance(way[i], way[i + 1]))
            {
                Vector3 at = Vector3.Lerp(way[i], way[i + 1], t);
                bool free = Ground(at, out Vector3 here) && (float.IsNaN(before) || Mathf.Abs(here.y - before) < .3f) && !Physics.CheckCapsule(here + Vector3.up * .75f, here + Vector3.up * 1.6f, .35f, Layers.Scenery, QueryTriggerInteraction.Ignore);
                before = here.y;
                if (!free && shut++ < 5) _log.AppendLine($"       shut at {at.x:0.0}, {at.z:0.0}, height {here.y:0.0}");
            }
            Check(shut == 0, "the way from the village to the high road is free");
            for (float s = 6f, checkedTo = 6f; s < CedarRoad.Length - 2f; s += Stride) // so much in every frame, however long it takes: whoever leaps more than a metre has his clothes put on anew, and that costs more than the forest
            {
                for (; checkedTo < s; checkedTo += 1f) // every metre, however long a frame takes
                {
                    if (!Ground(On(checkedTo), out Vector3 here)) { missing++; last = float.NaN; continue; }
                    float slope = float.IsNaN(last) ? 0f : Mathf.Abs(here.y - last);
                    (last, steepest) = (here.y, Mathf.Max(steepest, slope));
                    if (slope > Steepest) { steep++; if (checkedTo - lastSteep > 8f) _log.AppendLine($"       steep at {checkedTo:0} m: {slope:0.00}"); lastSteep = checkedTo; }
                    if (!Physics.CheckCapsule(here + Vector3.up * .95f, here + Vector3.up * 2f, .6f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                    blocked++;
                    if (checkedTo - lastBlocked > 8f) _log.AppendLine($"       something stands on the road at {checkedTo:0} m");
                    lastBlocked = checkedTo;
                }
                if (Ground(On(s), out Vector3 ground)) _self.Motor.Teleport(ground + Vector3.up * .05f, Along(s));
                cameraRig.LookAlong(Along(s).eulerAngles.y);
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000f;
                frames[Mathf.Clamp((int)((On(s).z - CedarRoad.South) / CedarRoad.Piece), 0, frames.Length - 1)].Add(ms);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) (gpu, cpu, wait, timed) = (gpu + timing[0].gpuFrameTime, cpu + timing[0].cpuMainThreadFrameTime, wait + timing[0].cpuRenderThreadFrameTime, timed + 1);
                if (ms > 45f) _log.AppendLine($"       a frame of {ms:0} ms at {s:0} m; gpu {timing[0].gpuFrameTime:0.0}, main thread {timing[0].cpuMainThreadFrameTime:0.0}, render thread {timing[0].cpuRenderThreadFrameTime:0.0}, {UnityEngine.SceneManagement.SceneManager.sceneCount} scenes");
            }
            Check(missing == 0, $"ground under the whole road, missing {missing} m");
            Check(blocked == 0, $"nothing stands on the road, blocked {blocked} m");
            Check(steep == 0, $"nowhere too steep for a cart, steepest {steepest:0.00}");
            _log.AppendLine($"       a frame takes gpu {gpu / Math.Max(1, timed):0.0} ms, main thread {cpu / Math.Max(1, timed):0.0}, render thread {wait / Math.Max(1, timed):0.0}");
            for (int i = 0; i < frames.Length; i++)
            {
                List<float> f = frames[i];
                float mean = f.Average();
                int late = f.Count(ms => ms > 25f);
                f.Sort();
                _log.AppendLine($"       piece {i}: {f.Count} frames, {mean:0.0} ms ({1000f / mean:0} fps), p95 {f[(int)(f.Count * .95f)]:0.0}, p99 {f[(int)(f.Count * .99f)]:0.0}, longest {f[f.Count - 1]:0}, late {late}");
            }
        }

        /// <summary>The same places with one thing after the other left out, without waiting for the screen.</summary>
        private IEnumerator Costs()
        {
            QualitySettings.vSyncCount = 0;
            var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            float bias = QualitySettings.lodBias, shadows = pipeline.shadowDistance;
            var timing = new FrameTiming[1];
            foreach (float s in new[] { 120f, 490f, 922f })
            {
                yield return Stand(On(s), Along(s));
                Renderer[] wood = FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Where(g => g.name.StartsWith("Cedar")).SelectMany(g => g.GetLODs()).SelectMany(l => l.renderers).Distinct().ToArray();
                var modes = wood.Select(r => r.shadowCastingMode).ToArray();
                (string, Action, Action)[] trials =
                {
                    ("as it is", () => { }, () => { }),
                    ("no shadows at all", () => pipeline.shadowDistance = 0f, () => pipeline.shadowDistance = shadows),
                    ("cedars without shadows", () => { foreach (Renderer r in wood) if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) r.enabled = false; else r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }, () => { for (int i = 0; i < wood.Length; i++) (wood[i].shadowCastingMode, wood[i].enabled) = (modes[i], true); }),
                    ("no grass", () => { foreach (Terrain t in Terrain.activeTerrains) t.detailObjectDistance = 0f; }, () => { foreach (Terrain t in Terrain.activeTerrains) t.detailObjectDistance = 45f; }),
                    ("versions change at .6 of the distance", () => QualitySettings.lodBias = bias * .6f, () => QualitySettings.lodBias = bias),
                    ("no cedars", () => { foreach (Renderer r in wood) r.enabled = false; }, () => { foreach (Renderer r in wood) r.enabled = true; }),
                    ("as it is, again", () => { }, () => { })
                };
                foreach ((string what, Action begin, Action end) in trials)
                {
                    begin();
                    yield return new WaitForSecondsRealtime(1.3f);
                    float sum = 0f, gpu = 0f, cpu = 0f, began = Time.realtimeSinceStartup;
                    int n = 0, timed = 0;
                    while (Time.realtimeSinceStartup - began < 1.2f)
                    {
                        yield return null;
                        (sum, n) = (sum + Time.unscaledDeltaTime * 1000f, n + 1);
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) (gpu, cpu, timed) = (gpu + (float)timing[0].gpuFrameTime, cpu + (float)timing[0].cpuMainThreadFrameTime + (float)timing[0].cpuRenderThreadFrameTime, timed + 1);
                    }
                    _log.AppendLine($"       at {s:0} m, {what}: {sum / n:0.0} ms, gpu {gpu / Mathf.Max(1, timed):0.0}, both cpu threads {cpu / Mathf.Max(1, timed):0.0}");
                    end();
                }
            }
        }

        private IEnumerator Photograph()
        {
            // Along the road from the eyes of a player, then the places beside it.
            float[] stops = { 15f, 120f, 215f, 338f, 490f, 625f, 720f, 818f, 842f, 922f, 1100f, 1262f };
            foreach (float s in stops)
            {
                yield return Stand(On(s), Along(s));
                Shoot($"road_{s:0000}");
                yield return null;
                if (s != 490f) continue;
                float bias = QualitySettings.lodBias; // the same once more with the finest trees everywhere, to compare
                QualitySettings.lodBias = 1000f;
                yield return new WaitForSecondsRealtime(1.5f);
                Shoot("finest_0490");
                yield return null;
                QualitySettings.lodBias = bias;
            }
            for (int piece = 0; piece < CedarRoad.Pieces; piece++) // where one piece of land ends and the next begins
            {
                float s = 1f;
                while (On(s).z < CedarRoad.South + piece * CedarRoad.Piece - 7f) s += 1f;
                yield return Stand(piece == 0 ? new Vector3(-30f, 0f, 93f) : On(s), Along(s + 6f));
                Shoot("seam_" + piece);
                yield return null;
            }
            foreach ((string name, Vector3 at, Vector3 to) in new[]
            {
                ("shrine", new Vector3(93.5f, 0f, 309f), new Vector3(98f, 0f, 324f)), ("burner_path", new Vector3(10f, 0f, 214.5f), new Vector3(-8f, 0f, 232f)), ("burner_yard", new Vector3(-3.5f, 0f, 224.5f), new Vector3(-9.5f, 0f, 233f)), ("burner", new Vector3(-6.2f, 0f, 227.2f), new Vector3(-9.6f, 0f, 230f)), ("ruin_inside", new Vector3(31.5f, 0f, 741.8f), new Vector3(26f, 0f, 738.5f)), ("ruin_road", new Vector3(57.5f, 0f, 757f), new Vector3(30f, 0f, 740f)), ("ruin", new Vector3(38f, 0f, 745.5f), new Vector3(29f, 0f, 739.5f)),
                ("hunter_path", new Vector3(61f, 0f, 1075f), new Vector3(80f, 0f, 1071.5f)), ("hunter", new Vector3(71f, 0f, 1070.5f), new Vector3(82f, 0f, 1073f)), ("shrine_gate", new Vector3(69f, 0f, 280f), new Vector3(83f, 0f, 292f)), ("view", new Vector3(-96.5f, 0f, 971f), new Vector3(-53f, 0f, 879f)),
                ("stream", new Vector3(28f, 0f, 803f), new Vector3(14f, 0f, 803f)), ("stream_up", new Vector3(20f, 0f, 795f), new Vector3(50f, 0f, 836f)), ("into_the_wood", new Vector3(60f, 0f, 460f), new Vector3(20f, 0f, 470f)), ("from_the_vale", new Vector3(-33f, 0f, 85f), new Vector3(-30f, 0f, 110f))
            })
            {
                yield return Stand(at, Quaternion.LookRotation(to - at));
                Shoot(name);
                yield return null;
            }
            Check(_errors == 0, "photographed");
        }

        private IEnumerator Stand(Vector3 at, Quaternion way)
        {
            // Far places are not loaded yet: he waits above them until there is ground.
            float waited = 0f;
            Vector3 ground;
            _self.Motor.SetSolid(false);
            _self.transform.position = at + Vector3.up * 60f;
            while (!Ground(at, out ground) && (waited += Time.unscaledDeltaTime) < 12f) { _self.transform.position = at + Vector3.up * 60f; yield return null; }
            Check(waited < 12f, $"ground at {at.x:0}, {at.z:0}");
            _self.Motor.SetSolid(true);
            _self.Motor.Teleport(ground + Vector3.up * .05f, way);
            cameraRig.LookAlong(way.eulerAngles.y);
            yield return new WaitForSecondsRealtime(1.6f);
        }

        private void Shoot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
    }
}
