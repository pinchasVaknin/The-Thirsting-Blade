using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-people folder [minutes]": lives through a while of the village faster than life, photographs everybody at everything they do,
    /// has a talk, and writes down who got where and who got stuck.
    /// </summary>
    public sealed class PeopleWatch : MonoBehaviour
    {
        private const float Step = 1f / 30f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private CameraRig cameraRig;

        private readonly StringBuilder _story = new StringBuilder();
        private string _folder;
        private float _minutes = 5f;
        private int _errors;
        private bool _seats;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-people"), seats = Array.IndexOf(args, "-seats");
            _seats = seats >= 0;
            if (_seats) at = seats;
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            if (at + 2 < args.Length && float.TryParse(args[at + 2], out float minutes)) _minutes = minutes;
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _story.AppendLine(message + "\n" + stack);
            };
            StartCoroutine(Watch());
        }

        private IEnumerator Watch()
        {
            float waited = Time.realtimeSinceStartup;
            while (!streamer.Ready || !player.isActiveAndEnabled || VillagerMind.All.Count == 0)
            {
                if (Time.realtimeSinceStartup - waited > 30f) { File.WriteAllText(Path.Combine(_folder, "people.txt"), "FAILED: nobody came\n" + _story); Application.Quit(1); yield break; }
                yield return null;
            }
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = Step;
            if (_seats) { yield return Seats(); yield break; }
            Put(new Vector3(-24f, 0f, 30f)); // out of everybody's way
            yield return new WaitForSeconds(1f);
            cameraRig.enabled = false;
            var known = new Dictionary<VillagerMind, (int Place, DayState State)>();
            var wanted = new Queue<(VillagerMind Who, string What)>();
            var taken = new HashSet<string>();
            float end = Time.time + _minutes * 60f;
            while (Time.time < end)
            {
                foreach (VillagerMind who in VillagerMind.All)
                {
                    (int, DayState) now = (who.Day.Index, who.Day.State);
                    if (known.TryGetValue(who, out (int, DayState) was) && was == now) continue;
                    known[who] = now;
                    _story.AppendLine($"{Time.time,6:0} {who.Name,-8} {who.Day.State,-9} {who.Day.Activity} at place {who.Day.Index}");
                    string what = $"{who.Name}_{who.Day.Activity}_{who.Day.Index}_{who.Day.State}";
                    bool telling = who.Day.State == DayState.Busy || who.Day.State == DayState.Walking || who.Day.State == DayState.Settling && who.Day.Activity == Activity.Sleep;
                    if (telling && taken.Add(what)) wanted.Enqueue((who, what));
                }
                if (wanted.Count > 0)
                {
                    (VillagerMind who, string what) = wanted.Dequeue();
                    for (float t = 0f; t < 1.6f; t += Step) { Look(who); yield return null; }
                    yield return Shoot(what);
                }
                else yield return null;
            }
            yield return Edges();
            yield return Talk();
            foreach (VillagerMind who in VillagerMind.All) _story.AppendLine($"{who.Name}: gave up {who.GaveUp} {who.Barred}, was put in place {who.WasPut}, visits {who.Visits}");
            _story.AppendLine($"people {VillagerMind.All.Count}  errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "people.txt"), _story.ToString());
            Application.Quit();
        }

        /// <summary>
        /// Moves everybody slowly in and out at the edge of the picture, from near and from behind walls: whoever sits or works must go on doing so.
        /// A head that leaps from one frame to the next is somebody who fell back into standing for a moment.
        /// </summary>
        private IEnumerator Edges()
        {
            Transform eye = Camera.main.transform;
            int leaps = 0, frames = 0;
            foreach (VillagerMind who in VillagerMind.All)
            {
                Transform head = who.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
                float was = float.NaN;
                int own = 0;
                DayState state = who.Day.State;
                for (float t = 0f; t < 9f; t += Step)
                {
                    float far = t < 3f ? 4f : t < 6f ? 9f : 16f, round = t < 4.5f ? 40f : 200f;
                    Vector3 middle = who.transform.position + Vector3.up * .8f, from = middle + Quaternion.Euler(0f, round, 0f) * Vector3.forward * far + Vector3.up * .8f;
                    eye.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from) * Quaternion.Euler(0f, 44f + 16f * Mathf.Sin(t * 2.6f), 0f));
                    yield return new WaitForEndOfFrame();
                    float now = head.position.y - who.transform.position.y;
                    if (!float.IsNaN(was) && Mathf.Abs(now - was) > .1f)
                    {
                        own++;
                        _story.AppendLine($"LEAP {who.Name} {who.Day.State} settled {who.Day.Settled:0.00} at second {t:0.00}: head {was:0.00} to {now:0.00}");
                    }
                    if (t > Step * 2.5f) was = now; // the eye has just jumped here, and whoever was out of sight is posed only from the second frame on
                    frames++;
                }
                leaps += own;
                _story.AppendLine($"edge of the picture: {who.Name}, {who.Day.Activity} ({state}): {own} leaps");
            }
            _story.AppendLine($"LEAPS {leaps} in {frames} frames");
        }

        /// <summary>"-seats folder": the player sits down on every seat and gets up again, photographed on the way.</summary>
        private IEnumerator Seats()
        {
            int number = 0, failed = 0;
            var body = player.GetComponent<SwordAnimator>();
            var skirt = player.GetComponent<HangingCloth>();
            foreach (Seat seat in FindObjectsByType<Seat>(FindObjectsSortMode.InstanceID))
            {
                Vector3 at = seat.transform.position, from = at + seat.transform.forward * .5f;
                player.GetComponent<CharacterMotor>().Teleport(from + Vector3.up * .05f, seat.transform.rotation);
                cameraRig.Turn(new Vector2(Mathf.DeltaAngle(cameraRig.Yaw, seat.transform.eulerAngles.y + 145f), 0f));
                yield return new WaitForSeconds(.6f);
                string name = $"{number++}_{seat.name}";
                bool found = Seat.Near(player.transform.position, out _) == seat;
                player.SitDown(seat);
                float time = 0f, worst = 0f;
                bool half = false;
                while (!player.Seated && player.Sits && time < 12f)
                {
                    float was = body.Seated;
                    yield return new WaitForEndOfFrame();
                    time += Step;
                    if (was > 0f) worst = Mathf.Max(worst, skirt.Escaped());
                    if (half || body.Seated < .55f) continue;
                    half = true;
                    yield return Shoot(name + "_down");
                }
                bool seated = player.Seated;
                yield return new WaitForSeconds(1.2f);
                yield return Shoot(name);
                Vector3 off = player.transform.position - at;
                player.GetUp();
                float up = 0f;
                while (player.Sits && up < 5f)
                {
                    yield return null;
                    up += Step;
                    if (up > .5f && up < .5f + Step * 1.5f) yield return Shoot(name + "_up");
                }
                if (!seated || player.Sits) failed++;
                _story.AppendLine($"{name} {seat.Kind}: found {found}, seated {seated} after {time:0.0} s, {new Vector2(off.x, off.z).magnitude * 100f:0} cm beside and {off.y * 100f:0} cm above the place, legs beside the skirt {worst}, up in {up:0.0} s");
            }
            _story.AppendLine($"seats {number}  FAILED {failed}  errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "seats.txt"), _story.ToString());
            Application.Quit();
        }

        private IEnumerator Talk()
        {
            VillagerMind seller = VillagerMind.All.Find(who => who.Day.Activity == Activity.Sell);
            if (seller == null) { _story.AppendLine("nobody sells"); yield break; }
            cameraRig.enabled = true;
            Put(seller.transform.position + seller.transform.forward * 1.9f + seller.transform.right * 1.1f, seller.transform.position);
            yield return new WaitForSeconds(1.4f);
            yield return Shoot("talk_greeting");
            player.AskToTalk();
            yield return new WaitForSeconds(1f);
            yield return Shoot("talk_line");
            _story.AppendLine($"talk goes on: {seller.Talk != null && seller.Talk.Going}");
        }

        private void Put(Vector3 at) => Put(at, at + Vector3.forward);

        private void Put(Vector3 at, Vector3 looksAt)
        {
            if (Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f, 1) && hit.collider is TerrainCollider) at = hit.point;
            Vector3 to = Vector3.ProjectOnPlane(looksAt - at, Vector3.up);
            player.GetComponent<CharacterMotor>().Teleport(at + Vector3.up * .05f, Quaternion.LookRotation(to));
            cameraRig.Turn(new Vector2(Mathf.DeltaAngle(cameraRig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), 0f));
        }

        /// <summary>From wherever nothing stands between.</summary>
        private void Look(VillagerMind who)
        {
            Transform eye = Camera.main.transform;
            Vector3 middle = who.Head - Vector3.up * .45f, best = middle + who.transform.forward * 2.6f;
            float far = 0f;
            foreach (float yaw in new[] { 35f, -35f, 80f, -80f, 0f, 130f, -130f })
            {
                Vector3 way = (who.transform.rotation * Quaternion.Euler(0f, yaw, 0f) * Vector3.forward + Vector3.up * .3f).normalized;
                float free = Physics.SphereCast(middle, .15f, way, out RaycastHit hit, 2.8f, 1) ? hit.distance : 2.8f;
                if (free <= far + .15f) continue;
                far = free;
                best = middle + way * free;
            }
            eye.SetPositionAndRotation(best, Quaternion.LookRotation(middle - best));
        }

        private IEnumerator Shoot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
            yield return null;
            yield return null;
        }
    }
}
