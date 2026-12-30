using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-ridecheck folder": bandages the leg of the horse, gets on, rides in every pace, straight at a house, a fence, a tree and the edge of the region, gets off, walks away, whistles, and photographs it.
    /// FAILED must be 0 in ride.txt. With "-bandage", "-paces", "-walls" or "-whistle" only that part (they can run at the same time). With "-asplayed" no pictures and the pace of the screen: it measures the frames of a ride instead.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class RideWatch : MonoBehaviour, IPlayerIntentSource
    {
        private const float Step = 1f / 60f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private Horsemanship horsemanship;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;

        private readonly StringBuilder _log = new StringBuilder();
        private string _folder;
        private int _failed, _errors, _shots;
        private bool _asPlayed;
        private PlayerIntent _next;
        private Combatant _self;
        private SwordAnimator _body;
        private Animator _bones;
        private Camera _eye;
        private Vector3 _hipsWere;
        private float _worstLeap;
        private bool _watchesLeaps;

        public PlayerIntent Read() => _next;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-ridecheck");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            _asPlayed = Array.IndexOf(args, "-asplayed") >= 0;
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) => { if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _log.AppendLine(message + "\n" + stack); };
            StartCoroutine(Watch());
        }

        /// <summary>What is looked at only when horse and rider both stand where they belong in this frame.</summary>
        private readonly System.Collections.Generic.List<Action> _atTheEnd = new System.Collections.Generic.List<Action>();

        private static bool Asked(string part) => Array.IndexOf(Environment.GetCommandLineArgs(), part) >= 0;

        private void Check(bool right, string what)
        {
            if (!right) _failed++;
            _log.AppendLine($"{(right ? "ok    " : "FAILED")} {what}");
        }

        private static Steed Horse => Steed.Here;

        private IEnumerator Watch()
        {
            float began = Time.realtimeSinceStartup;
            while ((!streamer.Ready || !player.isActiveAndEnabled) && Time.realtimeSinceStartup - began < 30f) yield return null;
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _bones = player.GetComponentInChildren<Animator>();
            player.UseInput(this);
            hud.FadeIn();
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            StoryPlace.Find("CampThings").Show(true);
            yield return null;
            Check(Horse != null, "the horse stands in the camp");
            if (Horse == null) { End(); yield break; }
            if (_asPlayed) { yield return Measure(); yield break; }
            Time.captureDeltaTime = Step;
            bool paces = Asked("-paces"), walls = Asked("-walls"), whistle = Asked("-whistle"), all = !paces && !walls && !whistle && !Asked("-bandage");
            if (all || Asked("-bandage")) yield return TheBandage();
            else horsemanship.HasHorse(Ground(new Vector3(0f, 0f, -40f)), 0f);
            yield return GetsOn(all || Asked("-bandage") ? "camp" : "vale");
            yield return Pauses();
            if (all || paces) yield return Rides();
            if (all || walls) yield return RunsAt();
            if (all || whistle) yield return GetsOffAndWhistles();
            End();
        }

        // ------------------------------------------------ the bandage
        private IEnumerator TheBandage()
        {
            Transform horse = Horse.transform;
            Check(Horse.Mood == HorseMood.Lame, "it is lame");
            horsemanship.MayHeal = true;
            Put(horse.TransformPoint(new Vector3(1.6f, 0f, -1.6f)), horse.position);
            yield return Pass(1.2f);
            Side("lame", 1f, .9f, 3.6f, 0f);
            Check(talk.Aside.Length > 0, "its leg can be seen to: " + talk.Aside);
            player.AskToTalk();
            float t = 0f, next = 0f;
            while (Horse.Mood == HorseMood.Lame && t < 18f)
            {
                if (horsemanship.Progress > next && horsemanship.Works)
                {
                    next += .085f;
                    Look($"bandage_{horsemanship.Progress * 100f:00}");
                    Vector3 leg = Horse.Bandage.Middle;
                    Snap($"bandage_near_{horsemanship.Progress * 100f:00}", leg - horse.right * .12f + horse.forward * .55f + Vector3.up * .12f, leg + Vector3.up * .02f, 45f);
                    if (horsemanship.Progress > Bandaging.Starts && horsemanship.Progress < Bandaging.Wound)
                    {
                        float off = Mathf.Max(Horse.Bandage.Off(_body.LeftFist), Horse.Bandage.Off(_body.RightFist));
                        Check(off < .17f, $"his hands are at the leg: {off * 100f:0} cm");
                    }
                }
                t += Step;
                yield return null;
            }
            Check(Horse.Mood == HorseMood.Waits && !Horse.Body.Lame, $"it is sound after {t:0.0} s and waits for him");
            Check(Horse.Bandage.IsOn, "the white cloth is on its leg");
            Snap("bandage_done", Horse.Bandage.Middle + horse.right * .1f + horse.forward * .6f + Vector3.up * .1f, Horse.Bandage.Middle, 40f);
            yield return Pass(1.5f);
            Snap("bandage_stays", Horse.Bandage.Middle + Horse.transform.right * 1.1f - Horse.transform.forward * .5f + Vector3.up * .3f, Horse.Bandage.Middle, 40f);
            Check(!player.Works && !player.StandsStill, "he is free again");
        }

        // ------------------------------------------------ on and off
        private IEnumerator GetsOn(string name)
        {
            Transform horse = Horse.transform;
            Put(horse.TransformPoint(new Vector3(-1.5f, 0f, .3f)), horse.position);
            yield return Pass(1f);
            Check(talk.Aside.Length > 0, "he can get on: " + talk.Aside);
            _next.Talk = true;
            yield return null;
            _next.Talk = false;
            float t = 0f, next = 0f, worst = 0f;
            _worstLeap = 0f;
            _body.Joints.Worst = 0f;
            while ((horsemanship.Riding == null || !horsemanship.Riding.InSaddle) && t < 14f)
            {
                Ride ride = horsemanship.Riding;
                _watchesLeaps = ride != null && ride.Mounted;
                if (ride == null || ride.On < Mounting.Bends) _body.Joints.Worst = 0f; // so far he still stands as he always does
                if (_body.Joints.Worst > worst + 2f) _log.AppendLine($"       at {(ride != null ? ride.On : -1f):0.00}: {_body.Joints.WorstJoint} {(worst = _body.Joints.Worst):0} too far, asked {_body.Joints.WorstTurn.eulerAngles:0}");
                if (ride != null && ride.On > next)
                {
                    next += .1f;
                    Side($"on_{name}_{ride.On * 100f:00}", -1f, 1.15f, 3.3f, -.25f);
                    if (name == "camp") Side($"on_{name}_{ride.On * 100f:00}_behind", -.35f, 1.6f, 3.5f, -1f);
                }
                t += Step;
                yield return null;
            }
            _watchesLeaps = false;
            Check(horsemanship.Riding != null && horsemanship.Riding.InSaddle, $"he sits after {t:0.0} s");
            Check(_worstLeap < 3.2f, $"no leap on the way up: hips at most {_worstLeap:0.0} m/s");
            Check(_body.Joints.Worst < 12f, $"his joints: {_body.Joints.Worst:0.0} degrees too far at {_body.Joints.WorstJoint}");
            yield return Pass(.8f);
            Snap("bandage_ridden", Horse.Bandage.Middle + Horse.transform.right * 1.2f + Horse.transform.forward * .8f + Vector3.up * .3f, Horse.Bandage.Middle, 40f);
            Sits("standing");
            Look("rider_standing");
        }

        /// <summary>He is no block on the horse: hips and shoulders move against each other, and the knees are at its sides.</summary>
        private IEnumerator Moves(string when, float least, float seconds = 1.5f)
        {
            float low = 999f, high = -999f, wide = 0f, leaps = 0f, was = float.NaN;
            for (float t = 0f; t < seconds; t += Step)
            {
                _atTheEnd.Add(() =>
                {
                    Transform hips = _bones.GetBoneTransform(HumanBodyBones.Hips), chest = _bones.GetBoneTransform(HumanBodyBones.UpperChest), left = _bones.GetBoneTransform(HumanBodyBones.LeftLowerLeg), right = _bones.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                    float bent = Vector3.SignedAngle(hips.up, chest.up, _self.transform.right);
                    (low, high, wide) = (Mathf.Min(low, bent), Mathf.Max(high, bent), Mathf.Max(wide, Vector3.Distance(left.position, right.position)));
                    if (!float.IsNaN(was)) leaps = Mathf.Max(leaps, Mathf.Abs(bent - was));
                    was = bent;
                });
                yield return null;
            }
            yield return null;
            Check(high - low > least && leaps < 6f, $"{when}: his back moves {high - low:0.0} degrees, at most {leaps:0.0} in a frame");
            Check(wide < .64f, $"{when}: his knees are {wide * 100f:0} cm apart");
        }

        private void Snap3(string name)
        {
            Side(name + "_front", .25f, 1.35f, 3.6f, 1f);
            Side(name + "_side", 1f, 1.2f, 3.0f, .25f);
        }

        /// <summary>How well he sits: seat on the saddle, feet in the stirrups, reins in the hands.</summary>
        private void Sits(string when) => _atTheEnd.Add(() => MeasureSeat(when));

        private void MeasureSeat(string when)
        {
            HorseBody horse = Horse.Body;
            Vector3 hips = _bones.GetBoneTransform(HumanBodyBones.Hips).position, seat = horse.OnSaddle(new Vector3(0f, 1.437f, -.065f));
            Vector3 left = _bones.GetBoneTransform(HumanBodyBones.LeftFoot).position, right = _bones.GetBoneTransform(HumanBodyBones.RightFoot).position;
            float wrongLeft = Vector3.Distance(left, horse.StirrupSole(-1, new Vector3(0f, .119f, -.055f))), wrongRight = Vector3.Distance(right, horse.StirrupSole(1, new Vector3(0f, .119f, -.055f)));
            Check(Mathf.Abs(hips.y - seat.y - .15f) < .14f && Vector3.ProjectOnPlane(hips - seat, Vector3.up).magnitude < .16f, $"{when}: hips {(hips - seat).y * 100f:0} cm over the seat, {Vector3.ProjectOnPlane(hips - seat, Vector3.up).magnitude * 100f:0} beside it");
            Check(Mathf.Max(wrongLeft, wrongRight) < .07f, $"{when}: feet {wrongLeft * 100f:0} and {wrongRight * 100f:0} cm from the stirrups");
        }

        private IEnumerator GetsOff()
        {
            _next = new PlayerIntent { Talk = true };
            yield return null;
            _next.Talk = false;
            float t = 0f, next = .9f;
            _worstLeap = 0f;
            while (horsemanship.Riding != null && t < 9f)
            {
                _watchesLeaps = horsemanship.Riding.Mounted;
                if (!horsemanship.Riding.InSaddle && horsemanship.Riding.On < next) { next -= .2f; Side($"off_{horsemanship.Riding.On * 100f:00}", -1f, 1.15f, 3.3f, -.25f); }
                t += Step;
                yield return null;
            }
            _watchesLeaps = false;
            Check(horsemanship.Riding == null, $"he is off after {t:0.0} s");
            Side("off_stands", -1f, 1.15f, 3.3f, -.25f);
            yield return Pass(.7f);
            Side("off_stood", -1f, 1.15f, 3.3f, -.25f);
            yield return null;
        }

        // ------------------------------------------------ riding
        private IEnumerator Rides()
        {
            Place(new Vector3(0f, 0f, -40f), new Vector3(0f, 0f, 60f));
            yield return Pass(.5f);
            _body.Joints.Worst = 0f;
            _next.Move = new Vector2(0f, 1f);
            yield return Pass(1.7f);
            Check(Horse.Body.Gait.Pace == HorsePace.Walk, $"W: it walks, {Horse.Motor.Speed:0.0} m/s");
            Look("walk");
            Sits("walk");
            yield return Moves("walk", 1.5f, 1f);
            yield return Pass(1.6f);
            Check(Horse.Body.Gait.Pace == HorsePace.Trot, $"W held: it trots, {Horse.Motor.Speed:0.0} m/s");
            for (int i = 0; i < 3; i++) { Side($"trot_{i}", 1f, 1.2f, 3.6f, .2f); yield return Pass(.12f); }
            yield return Moves("trot", 4f);
            Look("trot");
            Sits("trot");
            _next.Run = true;
            float fastest = 0f;
            for (float t = 0f; t < 4f; t += Step) { fastest = Mathf.Max(fastest, Horse.Motor.Speed); yield return null; }
            for (int i = 0; i < 6; i++) { Side($"gallop_{i}", 1f, 1.2f, 3.8f, .2f); yield return Pass(.08f); }
            Check(fastest > 7f, $"Shift: it gallops, at most {fastest:0.0} m/s");
            yield return Moves("gallop", 9f);
            for (int i = 0; i < 6; i++) { Snap3($"rides_{i}"); yield return Pass(.08f); }
            Look("gallop");
            Sits("gallop");
            Side("gallop_front", .45f, 1.5f, 4f, 1f);
            float yaw = Horse.transform.eulerAngles.y;
            _next.Move = new Vector2(1f, 1f);
            _next.Run = false;
            yield return Pass(1.5f);
            Look("turn");
            Check(Mathf.DeltaAngle(yaw, Horse.transform.eulerAngles.y) > 25f, $"D: it turned right by {Mathf.DeltaAngle(yaw, Horse.transform.eulerAngles.y):0}");
            _next.Move = new Vector2(0f, -1f);
            float stops = 0f;
            for (; Horse.Motor.Speed > .05f && stops < 6f; stops += Step) yield return null;
            Check(stops < 4f, $"S: it stands after {stops:0.0} s");
            Check(_body.Joints.Worst < 12f, $"his joints while riding: {_body.Joints.Worst:0.0} degrees too far at {_body.Joints.WorstJoint}");
            _next.Move = Vector2.zero;
            yield return Pass(.6f);
        }

        /// <summary>Map and pause in the saddle, standing and going: afterwards he is still somewhere, and is seen (once he was not, the screen stayed black).</summary>
        private IEnumerator Pauses()
        {
            var map = FindFirstObjectByType<MapView>();
            var menu = FindFirstObjectByType<Menu>();
            bool could = menu.MayPause;
            foreach (bool goes in new[] { false, true })
            foreach (bool chart in new[] { true, false })
            {
                _next = new PlayerIntent { Move = new Vector2(0f, goes ? 1f : 0f) };
                yield return Pass(1f);
                menu.MayPause = true;
                if (chart) map.Open(); else menu.Pause();
                bool opened = GameTime.Paused;
                for (int i = 0; i < 20; i++) yield return null;
                if (chart) map.Close(); else menu.Resume();
                for (int i = 0; i < 20; i++) yield return null;
                float far = (player.transform.position - Horse.transform.position).magnitude, eye = (_eye.transform.position - player.transform.position).magnitude;
                Check(opened && !GameTime.Paused && far < 3f && eye < 15f, $"{(chart ? "map" : "pause")} {(goes ? "riding" : "standing")}: opened {opened}, he is {far:0.0} m from the horse, the camera {eye:0.0} m from him");
            }
            _next = default;
            menu.MayPause = could;
            for (float t = 0f; Horse.Motor.Speed > .05f && t < 6f; t += Step) yield return null;
        }

        /// <summary>Straight at things with the reins loose: it must stop or go round, and never be inside them.</summary>
        private IEnumerator RunsAt()
        {
            yield return At("house", GameObject.Find("Minka"));
            yield return At("fence", GameObject.Find("BrushFence"));
            Transform tree = NearestTree(new Vector3(0f, 0f, -20f));
            yield return At("tree", tree != null ? tree.gameObject : null);
            // The edge of the region.
            Place(new Vector3(70f, 0f, 0f), new Vector3(120f, 0f, 0f));
            yield return Go(7f);
            Check(Mathf.Abs(Horse.transform.position.x) < 92f && Mathf.Abs(Horse.transform.position.z) < 92f, $"it stays inside the region: {Horse.transform.position.x:0}, {Horse.transform.position.z:0}");
            Look("edge");
        }

        private static Transform NearestTree(Vector3 to)
        {
            Transform best = null;
            foreach (LODGroup group in FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                if (!group.name.StartsWith("BlackPine") || group.GetComponentInChildren<Collider>() == null) continue;
                if (best == null || (group.transform.position - to).sqrMagnitude < (best.position - to).sqrMagnitude) best = group.transform;
            }
            return best;
        }

        private IEnumerator At(string name, GameObject what)
        {
            Check(what != null, "there is a " + name);
            if (what == null) yield break;
            Vector3 to = what.transform.position, from = default;
            bool found = false;
            for (int i = 0; i < 24 && !found; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
                from = to + way * 19f;
                if (!HorseGround.At(from + Vector3.up * .5f, out Vector3 ground, out _) || Physics.CheckSphere(ground + Vector3.up * 1.6f, 1.2f, Layers.Scenery, QueryTriggerInteraction.Ignore)) continue;
                from = ground;
                Vector3 here = from + Vector3.up;
                found = !Physics.SphereCast(here, .5f, (to + Vector3.up - here).normalized, out RaycastHit hit, 40f, Layers.Scenery, QueryTriggerInteraction.Ignore) || hit.distance > 9f && hit.transform.IsChildOf(what.transform);
            }
            Check(found, $"there is a free way to the {name}");
            Place(from, to);
            float inside = 0f, fastest = 0f;
            _next = new PlayerIntent { Move = new Vector2(0f, 1f), Run = true };
            for (float t = 0f; t < 5f; t += Step)
            {
                fastest = Mathf.Max(fastest, Horse.Motor.Speed);
                inside = Mathf.Max(inside, Horse.Sense.Out().magnitude);
                if (Mathf.Abs(t - 2.6f) < Step * .5f) Look("at_" + name);
                yield return null;
            }
            _next = default;
            Check(inside < .12f, $"{name}: it came {inside * 100f:0} cm into it, fastest {fastest:0.0} m/s, stopped by {(Horse.Sense.Seen != null ? Horse.Sense.Seen.name : "nothing")}, {Vector3.Distance(Horse.transform.position, to):0.0} m from its middle");
            Look("before_" + name);
        }

        private IEnumerator Go(float seconds)
        {
            _next = new PlayerIntent { Move = new Vector2(0f, 1f), Run = true };
            yield return Pass(seconds);
            _next = default;
        }

        // ------------------------------------------------ off, and the whistle
        private IEnumerator GetsOffAndWhistles()
        {
            Place(new Vector3(0f, 0f, -30f), new Vector3(0f, 0f, 60f));
            yield return Pass(.6f);
            yield return GetsOff();
            Vector3 place = _self.transform.position;
            Check(HorseGround.At(place, out Vector3 ground, out _) && Mathf.Abs(ground.y - place.y) < .15f, "he stands on the ground");
            _next = new PlayerIntent { Move = new Vector2(0f, 1f) };
            yield return Pass(1f);
            Check(Vector3.Distance(place, _self.transform.position) > .8f, "he walks again");
            _next = default;
            Look("off");
            // Far away: it comes when he whistles.
            Put(place + new Vector3(0f, 0f, 40f), Horse.transform.position);
            yield return Pass(.2f);
            Horse.Place(Ground(place + new Vector3(4f, 0f, -14f)), 0f);
            float far = Vector3.Distance(Horse.transform.position, _self.transform.position);
            Vector3 left = Horse.transform.position;
            yield return Pass(5f);
            Check(Vector3.Distance(left, Horse.transform.position) < .3f, "it stays where it was left, nobody has called it");
            _next.Whistle = true;
            yield return null;
            _next.Whistle = false;
            Check(Horse.Mood == HorseMood.Comes, "it heard the whistle");
            float t = 0f;
            for (; Vector3.Distance(Horse.transform.position, _self.transform.position) > 4.5f && t < 22f; t += Step) { if (Mathf.Abs(t - 5f) < Step * .5f) Look("comes"); yield return null; }
            Check(t < 22f, $"it came {far:0} m in {t:0.0} s");
            yield return Pass(2.5f);
            Look("has_come");
            yield return GetsOn("again");
            yield return GetsOff();
        }

        // ------------------------------------------------ frames
        private IEnumerator Measure()
        {
            horsemanship.HasHorse(Ground(new Vector3(0f, 0f, -40f)), 0f);
            Put(Horse.transform.TransformPoint(new Vector3(-1.5f, 0f, .3f)), Horse.transform.position);
            yield return new WaitForSeconds(1f);
            _next.Talk = true;
            yield return null;
            _next.Talk = false;
            yield return new WaitForSeconds(6f);
            Check(horsemanship.Riding != null && horsemanship.Riding.InSaddle, "he sits");
            _next = new PlayerIntent { Move = new Vector2(0f, 1f), Run = true };
            int frames = 0, late = 0;
            float worst = 0f, start = Time.realtimeSinceStartup, last = start;
            while (Time.realtimeSinceStartup - start < 25f)
            {
                _next.Move.x = Horse.Free < 9f ? 1f : 0f;
                yield return null;
                float now = Time.realtimeSinceStartup, took = now - last;
                last = now;
                frames++;
                worst = Mathf.Max(worst, took);
                if (took > .0205f) late++;
            }
            _log.AppendLine($"FRAMES {frames} in 25 s: {25000f / frames:0.0} ms a frame, {late} late, worst {worst * 1000f:0} ms, {Screen.width}x{Screen.height}");
            End();
        }

        private void End()
        {
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "ride.txt"), _log.ToString());
            Application.Quit(_failed + _errors > 0 ? 1 : 0);
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _atTheEnd.Count; i++) _atTheEnd[i]();
            _atTheEnd.Clear();
            if (!_watchesLeaps || _bones == null) { _hipsWere = Vector3.zero; return; }
            Vector3 hips = _bones.GetBoneTransform(HumanBodyBones.Hips).position;
            if (_hipsWere != Vector3.zero) _worstLeap = Mathf.Max(_worstLeap, Vector3.Distance(hips, _hipsWere) / Mathf.Max(Time.deltaTime, .001f));
            _hipsWere = hips;
        }

        private static IEnumerator Pass(float seconds) { for (float t = 0f; t < seconds; t += Step) yield return null; }

        private static Vector3 Ground(Vector3 at) => Physics.Raycast(new Vector3(at.x, 60f, at.z), Vector3.down, out RaycastHit hit, 120f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point : at;

        /// <summary>The horse with him on it.</summary>
        private void Place(Vector3 at, Vector3 looksAt)
        {
            Vector3 way = looksAt - at;
            Horse.Place(Ground(at), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            cameraRig.LookAlong(Horse.transform.eulerAngles.y);
        }

        private void Put(Vector3 at, Vector3 looksAt)
        {
            at = HorseGround.At(at, out Vector3 ground, out _) ? ground : Ground(at);
            Vector3 way = Vector3.ProjectOnPlane(looksAt - at, Vector3.up);
            _self.Motor.Teleport(at + Vector3.up * .04f, Quaternion.LookRotation(way));
            cameraRig.LookAlong(Quaternion.LookRotation(way).eulerAngles.y);
        }

        /// <summary>From beside the horse: right of it, up, how far, and how much from ahead.</summary>
        private void Side(string name, float right, float up, float far, float ahead) => _atTheEnd.Add(() =>
        {
            Transform horse = Horse.transform;
            Vector3 middle = horse.position + Vector3.up * 1.15f;
            Snap(name, middle + (horse.right * right + horse.forward * ahead).normalized * far + Vector3.up * (up - .9f), middle, 46f);
        });

        /// <summary>What the player sees.</summary>
        private void Look(string name) => _atTheEnd.Add(() => Snap("eye_" + name, Camera.main.transform.position, Camera.main.transform.position + Camera.main.transform.forward, Camera.main.fieldOfView));

        private void Snap(string name, Vector3 from, Vector3 to, float angle = 40f)
        {
            if (_eye == null) { _eye = new GameObject("Eye").AddComponent<Camera>(); _eye.CopyFrom(Camera.main); _eye.enabled = false; }
            _eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            (_eye.fieldOfView, _eye.nearClipPlane) = (angle, .05f);
            var film = new RenderTexture(960, 540, 24);
            _eye.targetTexture = film;
            _eye.Render();
            RenderTexture.active = film;
            var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0f, 0f, 960f, 540f), 0, 0);
            RenderTexture.active = null;
            _eye.targetTexture = null;
            File.WriteAllBytes(Path.Combine(_folder, $"{_shots++:000}_{name}.png"), picture.EncodeToPNG());
            Destroy(picture);
            Destroy(film);
        }
    }
}
