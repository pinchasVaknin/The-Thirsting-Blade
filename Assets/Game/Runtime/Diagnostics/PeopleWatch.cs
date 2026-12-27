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

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-people");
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
            foreach (VillagerMind who in VillagerMind.All) _story.AppendLine($"{who.Name}: gave up {who.GaveUp}, was put in place {who.WasPut}, visits {who.Visits}");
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
                    if (!float.IsNaN(was) && Mathf.Abs(now - was) > .1f) own++;
                    was = now;
                    frames++;
                }
                leaps += own;
                _story.AppendLine($"edge of the picture: {who.Name}, {who.Day.Activity} ({state}): {own} leaps");
            }
            _story.AppendLine($"LEAPS {leaps} in {frames} frames");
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
            _story.AppendLine($"talk goes on: {seller.Talk.Going}");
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
