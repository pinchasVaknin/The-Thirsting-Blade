using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game
{
    /// <summary>
    /// Started with "-selfplay &lt;folder&gt;": a bot walks to the enemy and duels while frame times and pictures are recorded.
    /// It presses the same buttons a player has, so it exercises the real game.
    /// With "-asplayed" it takes no pictures and keeps the pace of the screen: what is measured is what a player sees.
    /// With "-visit" it goes to the farmhouse instead: over the veranda, through every room, and out by the kitchen door.
    /// With "-village" it walks through the village: the gate, the streets, and in and out of the houses.
    /// </summary>
    public sealed class SelfPlay : MonoBehaviour, IPlayerIntentSource
    {
        private const float MaxSeconds = 55f, LongestTour = 100f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private CameraRig cameraRig;

        private readonly Dictionary<string, List<float>> _frames = new Dictionary<string, List<float>>();
        private readonly List<float> _gpu = new List<float>();
        private readonly Dictionary<StrikeOutcome, int> _outcomes = new Dictionary<StrikeOutcome, int>();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private readonly Dictionary<string, Unity.Profiling.ProfilerRecorder> _costs = new Dictionary<string, Unity.Profiling.ProfilerRecorder>();
        private readonly Dictionary<string, (double Sum, long Most, int Frames, double Late, int LateFrames)> _spent = new Dictionary<string, (double, long, int, double, int)>();
        private readonly StringBuilder _log = new StringBuilder(), _story = new StringBuilder();
        private string _folder;
        private Combatant _self;
        private DuelBrain _brain;
        private int _errors;
        private int _shotFrame = -10;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-selfplay");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            _asPlayed = Array.IndexOf(args, "-asplayed") >= 0;
            _filming = Array.IndexOf(args, "-film") >= 0;
            _touring = Array.IndexOf(args, "-village") >= 0;
            _visiting = _touring || Array.IndexOf(args, "-visit") >= 0;
            _self = player.GetComponent<Combatant>();
            _brain = new DuelBrain(new DuelStyle { GuardSkill = .8f }, 5);
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Log || type == LogType.Warning) return;
                if (++_errors > 20) return;
                _log.AppendLine(message + "\n" + stack);
            };
            _self.Fighter.StateChanged += state => Note($"player {state} {_self.Fighter.Line}, hand at {player.Hand.Held}");
            Combatant.BladeContact += (striker, victim, outcome, point) =>
            {
                Note($"{(striker == _self ? "player" : "enemy")} cuts from {striker.Fighter.Line}: {outcome}");
                _outcomes[outcome] = _outcomes.TryGetValue(outcome, out int n) ? n + 1 : 1;
                Shot($"contact_{outcome}_{_outcomes[outcome]}", _outcomes[outcome] <= 2);
            };
            if (Debug.isDebugBuild)
            {
                Measure(Unity.Profiling.ProfilerCategory.Internal, "Main Thread");
                Measure(Unity.Profiling.ProfilerCategory.Render, "CPU Render Thread Frame Time");
                Measure(Unity.Profiling.ProfilerCategory.Render, "CPU Main Thread Frame Time");
            }
            StartCoroutine(Run());
        }

        public PlayerIntent Read()
        {
            var intent = new PlayerIntent();
            if (_visiting) return Visit();
            Combatant enemy = NearestEnemy();
            if (enemy == null) return intent;
            if (_self.Target == null)
            {
                Vector3 to = enemy.transform.position - _self.transform.position;
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                intent.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(cameraRig.Yaw, yaw), -120f, 120f) * Time.deltaTime * 2f, 0f);
                intent.Move = Vector2.up;
                intent.Run = to.magnitude > 18f;
                return intent;
            }
            DuelIntent duel = _brain.Tick(Time.deltaTime, _self.Fighter, _self.Target.Fighter, _self.DistanceTo(_self.Target));
            intent.Move = new Vector2(duel.Sidestep, duel.Advance);
            intent.Thrust = duel.Strike.HasValue && duel.Strike.Value.IsThrust;
            if (duel.Strike.HasValue && !intent.Thrust) { _sweep = duel.Strike.Value; _sweepLeft = .11f; }
            intent.Grip = _sweepLeft > 0f;
            intent.Look = intent.Grip ? -Point(_sweep) * (55f * Time.unscaledDeltaTime) : duel.Guard.HasValue ? CarryTo(duel.Guard.Value) : Vector2.zero;
            _sweepLeft -= Time.unscaledDeltaTime;
            return intent;
        }

        // Places in the farmhouse: x along its front, y into it, as in make_house.py.
        private static readonly Vector2[] Rooms =
        {
            new Vector2(-5f, -9f), new Vector2(0f, -6f), new Vector2(0f, -2.2f), new Vector2(-1.2f, -.6f), new Vector2(-1f, .9f), new Vector2(1.2f, .9f), new Vector2(1.4f, .2f), new Vector2(2.5f, .2f), new Vector2(2.6f, 1.6f),
            new Vector2(4.2f, 1.2f), new Vector2(2.5f, .2f), new Vector2(1.4f, .2f), new Vector2(1.2f, .9f), new Vector2(-1.2f, .8f), new Vector2(-1.2f, -.3f), new Vector2(-2.7f, -.3f), new Vector2(-2.7f, -1.5f), new Vector2(-2.6f, -5f), new Vector2(3f, -8f)
        };
        // Through the village: whose door, and where in front of it or behind it, as in make_village.py.
        private static readonly (string House, Vector2 At)[] Tour =
        {
            ("VillageGate", new Vector2(0f, -5f)), ("VillageGate", new Vector2(0f, 4f)), ("Shop", new Vector2(-2.6f, -8f)), ("Shop", new Vector2(-2.6f, 0f)), ("Shop", new Vector2(-2.6f, 4.6f)), ("Shop", new Vector2(-2.6f, -6f)),
            ("Smithy", new Vector2(-1.8f, -6f)), ("Smithy", new Vector2(-1.8f, -1.2f)), ("Smithy", new Vector2(-1.8f, -7f)), ("Cottage0", new Vector2(-.75f, -8f)), ("Cottage0", new Vector2(-.75f, -.9f)), ("Cottage0", new Vector2(-.75f, -9f)),
            ("Cottage1", new Vector2(-1.65f, -8f)), ("Cottage1", new Vector2(-1.65f, -1f)), ("Cottage1", new Vector2(-1.65f, -8f)), ("Barn", new Vector2(0f, -7f)), ("VillageGate", new Vector2(0f, 9f)), ("Minka", new Vector2(-3f, -10f))
        };
        private bool _visiting, _touring;
        private int _room;
        private float _roomTime;
        private Vector3? _place;

        private int Places => _touring ? Tour.Length : Rooms.Length;

        private bool Visited => _visiting && _room >= Places;

        private Vector3 PlaceOf(int room) => _touring ? In(Tour[room].House, Tour[room].At) : In("Minka", Rooms[room]);

        /// <summary>Unity names a marker after every method it calls; it exists once the method ran.</summary>
        private void MeasureScripts()
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
            foreach (Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle handle in all)
            {
                var about = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(handle);
                if (about.Name.StartsWith("Game.") || about.Name.Contains("BehaviourUpdate") || about.Name.StartsWith("Physics.") || about.Name is "Animators.Update" or "Physics.Processing" or "MeshSkinning.Update" or "PostLateUpdate.UpdateAllSkinnedMeshes" or "Shadows.RenderShadowMap" or "Culling" or "WaitForTargetFPS" or "Gfx.WaitForPresentOnGfxThread") Measure(about.Category, about.Name);
            }
        }

        private void Measure(Unity.Profiling.ProfilerCategory category, string marker) =>
            _costs[marker] = Unity.Profiling.ProfilerRecorder.StartNew(category, marker, 1, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame);

        /// <summary>What the last frame spent, apart for frames that came late.</summary>
        private void Spend(bool late)
        {
            foreach (KeyValuePair<string, Unity.Profiling.ProfilerRecorder> cost in _costs)
            {
                if (!cost.Value.Valid) continue;
                long ns = cost.Value.LastValue;
                _spent.TryGetValue(cost.Key, out var s);
                _spent[cost.Key] = (s.Sum + ns, Math.Max(s.Most, ns), s.Frames + 1, s.Late + (late ? ns : 0), s.LateFrames + (late ? 1 : 0));
            }
        }

        private static Vector3 In(string house, Vector2 p) => GameObject.Find(house).transform.TransformPoint(new Vector3(-p.x, 0f, -p.y));

        private void GoToTheStart()
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = (_touring ? In("VillageGate", new Vector2(0f, -9f)) : In("Minka", new Vector2(-8f, -14f))) + Vector3.up * 1.5f;
            body.enabled = true;
        }

        private PlayerIntent Visit()
        {
            var intent = new PlayerIntent();
            if (Visited) return intent;
            _place ??= PlaceOf(_room);
            Vector3 to = _place.Value - _self.transform.position;
            to.y = 0f;
            _roomTime += Time.deltaTime;
            if (to.magnitude < .3f || _roomTime > (_touring ? 16f : 9f))
            {
                if (_roomTime > (_touring ? 16f : 9f)) Note($"never reached place {_room}, {to.magnitude:0.0} m away");
                _room++;
                _place = null;
                _roomTime = 0f;
                return intent;
            }
            float turn = Mathf.DeltaAngle(cameraRig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            intent.Look = new Vector2(Mathf.Clamp(turn, -70f, 70f) * Time.deltaTime * 3f, 0f);
            intent.Move = new Vector2(Mathf.Sin(turn * Mathf.Deg2Rad), Mathf.Cos(turn * Mathf.Deg2Rad));
            intent.Run = _touring && to.magnitude > 4f && Mathf.Abs(turn) < 40f;
            return intent;
        }

        private BladeLine _sweep;
        private float _sweepLeft;

        private static Vector2 Point(BladeLine line) => new Vector2(Mathf.Sin(line.Angle * Mathf.Deg2Rad), Mathf.Cos(line.Angle * Mathf.Deg2Rad));

        /// <summary>Mouse movement that brings the blade to a side at the speed of a quick human hand.</summary>
        private Vector2 CarryTo(BladeLine side)
        {
            SwordHand hand = player.Hand;
            return Vector2.ClampMagnitude((Point(side) * .9f - Point(hand.Held) * hand.Extent) * 6f, 60f * Time.unscaledDeltaTime);
        }

        private IEnumerator Run()
        {
            float waited = Time.realtimeSinceStartup;
            while (!streamer.Ready || !player.isActiveAndEnabled)
            {
                if (Time.realtimeSinceStartup - waited > 20f)
                {
                    File.WriteAllText(Path.Combine(_folder, "report.txt"), $"FAILED: the world never became ready, errors {_errors}\n{_log}");
                    Application.Quit(1);
                    yield break;
                }
                yield return null;
            }
            player.UseInput(this);
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-nobody") >= 0) foreach (VillagerMind who in VillagerMind.All.ToArray()) who.gameObject.SetActive(false); // what do the people cost?
            PopWatch.Trial();
            if (Debug.isDebugBuild) MeasureScripts();
            if (_visiting) GoToTheStart();
            yield return new WaitForSecondsRealtime(2.5f);
            if (!_asPlayed) QualitySettings.vSyncCount = 0;
            float begin = Time.realtimeSinceStartup, nextShot = 0f, ended = -1f;
            int shot = 0;
            while (Time.realtimeSinceStartup - begin < (_touring ? LongestTour : MaxSeconds))
            {
                yield return null;
                float now = Time.realtimeSinceStartup - begin;
                string phase = _touring ? "village" : _visiting ? "house" : cameraRig.InSnapshot ? "snapshot" : _self.Target != null ? "duel" : "travel";
                if (!_frames.TryGetValue(phase, out List<float> list)) _frames[phase] = list = new List<float>();
                // Saving a picture stalls the frames around it; those are the tool's cost, not the game's.
                if (Time.frameCount > _shotFrame + 4) list.Add(Time.unscaledDeltaTime * 1000f);
                if (_asPlayed && Time.unscaledDeltaTime > .03f) Note($"late frame, {Time.unscaledDeltaTime * 1000f:0} ms, {now:0.0} s after the start{(_visiting ? $", on the way to place {_room}" : "")}");
                if (phase == "snapshot" && _seen.Add(phase)) nextShot = now + .5f;
                Spend(Time.unscaledDeltaTime > .025f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0 && _timing[0].gpuFrameTime > 0) _gpu.Add((float)_timing[0].gpuFrameTime);
                if (now >= nextShot) { nextShot = now + (phase == "travel" ? 3f : _visiting ? 1.5f : phase == "snapshot" ? .6f : 1.6f); Shot($"{++shot:00}_{phase}", shot <= (_touring ? 50 : 26)); }
                if (_filming && phase == "duel") Film();
                else WatchStates(shot);
                bool over = Visited || _self.Fighter.IsDead || (NearestEnemy() == null);
                if (over && ended < 0f) { ended = now; }
                if (ended >= 0f && now - ended > 2.2f) break;
            }
            Shot("99_end", true);
            yield return new WaitForSecondsRealtime(.5f);
            Report();
            Application.Quit();
        }

        private readonly HashSet<string> _seen = new HashSet<string>();

        /// <summary>One picture of every line of attack and guard, from either fighter.</summary>
        private void WatchStates(int index)
        {
            if (_self.Target == null) return;
            foreach (Combatant c in new[] { _self, _self.Target })
            {
                Fighter f = c.Fighter;
                bool telling = f.State == CombatState.Windup && f.Progress > .85f || f.State == CombatState.Strike && f.Progress > .55f || f.IsOpen && f.StateTime > .5f || f.State == CombatState.Guard && f.StateTime > .15f;
                string key = $"pose_{(c == _self ? "player" : "ronin")}_{f.State}_{(f.Line.IsThrust ? "thrust" : (Mathf.Round(f.Line.Angle / 45f) * 45f).ToString("0"))}{(f.IsOpen ? "_open" : f.State == CombatState.Strike && f.Flow > 0 ? "_flow" : "")}";
                if (telling && _seen.Add(key)) Shot(key, true);
            }
        }

        private bool _filming, _asPlayed;
        private int _filmFrame;

        /// <summary>With "-film": steady 60 frames a second and every sixth of them kept, to judge movement rather than single poses.</summary>
        private void Film()
        {
            Time.captureDeltaTime = 1f / 60f;
            int frame = _filmFrame++ - 60;
            if (frame >= 0 && frame % 6 == 0 && frame < 240) Shot($"film_{frame / 6:00}", true);
            if (frame > 250) Application.Quit();
        }

        /// <summary>What happened in the duel, blow by blow; it ends up at the bottom of the report.</summary>
        private void Note(string what)
        {
            if (_self.Target == null) _story.AppendLine($"{Time.time:0.00} {what}");
            else _story.AppendLine($"{Time.time:0.00} {what}  [enemy {_self.Target.Fighter.State} {_self.Target.Fighter.Line}, {_self.DistanceTo(_self.Target):0.0} m]");
        }

        private void Shot(string label, bool wanted)
        {
            if (!wanted || _asPlayed) return;
            _shotFrame = Time.frameCount;
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, label + ".png"));
        }

        private Combatant NearestEnemy()
        {
            Combatant best = null;
            foreach (Combatant c in Combatant.All)
                if (_self.IsEnemyOf(c) && !c.Fighter.IsDead && (best == null || _self.DistanceTo(c) < _self.DistanceTo(best))) best = c;
            return best;
        }

        private void Report()
        {
            var text = new StringBuilder();
            text.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | {Screen.width}x{Screen.height} | render scale {UniversalRenderPipeline.asset.renderScale}");
            foreach (KeyValuePair<string, List<float>> phase in _frames)
            {
                List<float> f = phase.Value;
                float refresh = 1000f / (float)Screen.currentResolution.refreshRateRatio.value;
                int late = f.FindAll(ms => ms > refresh * 1.5f).Count;
                f.Sort();
                float sum = 0f;
                foreach (float ms in f) sum += ms;
                text.AppendLine($"{phase.Key,-9} frames {f.Count,5}  avg {sum / f.Count:0.0} ms ({1000f * f.Count / sum:0} fps)  p95 {f[(int)(f.Count * .95f)]:0.0}  p99 {f[(int)(f.Count * .99f)]:0.0}  max {f[f.Count - 1]:0.0}{(_asPlayed ? $"  late {late} of {f.Count}, screen {refresh:0.0} ms" : "")}");
            }
            _gpu.Sort();
            if (_gpu.Count > 0) text.AppendLine($"gpu median {_gpu[_gpu.Count / 2]:0.0} ms, p95 {_gpu[(int)(_gpu.Count * .95f)]:0.0} ms");
            foreach (var s in _spent) if (s.Value.Sum / s.Value.Frames > 5e4) text.AppendLine($"cost {s.Key}: avg {s.Value.Sum / s.Value.Frames * 1e-6:0.00} ms, most {s.Value.Most * 1e-6:0.0} ms, in late frames {s.Value.Late / Math.Max(1, s.Value.LateFrames) * 1e-6:0.00} ms");
            foreach (KeyValuePair<StrikeOutcome, int> o in _outcomes) text.AppendLine($"{o.Key}: {o.Value}");
            text.AppendLine($"player health {_self.Fighter.Health.Current:0}  dead {_self.Fighter.IsDead}  errors {_errors}");
            text.Append(_log);
            text.Append(_story);
            File.WriteAllText(Path.Combine(_folder, "report.txt"), text.ToString());
        }
    }
}
