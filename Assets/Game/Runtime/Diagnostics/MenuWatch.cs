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
    /// "-menucheck folder": goes through title, settings, a new story, pause, back to the title, and photographs it. In every pause it looks at every bone of everybody:
    /// nobody may move. "FAILED 0" in menu.txt is what counts.
    /// </summary>
    public sealed class MenuWatch : MonoBehaviour, IPlayerIntentSource
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Menu menu;

        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failed, _shots, _round;
        private static bool _listens;
        private string _folder;
        private bool _holds;

        public PlayerIntent Read() => new PlayerIntent { HoldsTalk = _holds };

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-menucheck");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.runInBackground = true;
            if (!_listens)
            {
                _listens = true;
                Application.logMessageReceived += (message, stack, type) => { if (type != LogType.Log && type != LogType.Warning) { _failed++; Log.AppendLine($"{message}\n{stack}"); } };
            }
            StartCoroutine(_round++ == 0 ? First() : Second());
        }

        private IEnumerator First()
        {
            yield return Until(() => menu.IsOpen, "the title comes");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shoot("title");
            Check(menu.Choices.Lines[0].Name == "New story", "nothing to go on with yet");
            yield return Do("Settings");
            yield return Do("Help");
            yield return Shoot("help");
            yield return Do("Back");
            yield return Do("System");
            float sound = Saved.Sound;
            menu.Choices.Turn(-1);
            Check(Mathf.Abs(Saved.Sound - sound + .1f) < .01f && Mathf.Abs(AudioListener.volume - Saved.Sound) < .01f, "the sound can be turned down");
            yield return Shoot("settings");
            yield return Do("Back");
            yield return Do("Back");
            yield return Do("New story");
            yield return new WaitForSecondsRealtime(3f);
            yield return Stop("opening");
            yield return Until(() => FindFirstObjectByType<Prologue>() != null, "the night at the gate comes");
            yield return new WaitForSecondsRealtime(6f);
            yield return Stop("prologue");
            player.UseInput(this);
            _holds = true;
            yield return Until(() => !player.StandsStill, "who holds the key is soon through it, and can walk");
            _holds = false;
            Check(FindFirstObjectByType<Prologue>() == null, "nothing is left of that night");

            // The map: the world waits, and escape does not open the menu over it.
            var map = FindFirstObjectByType<MapView>();
            yield return new WaitForSecondsRealtime(6f);
            Check(map.Open() && GameTime.Paused && !menu.IsOpen, "the map opens");
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shoot("map");
            map.Close();
            yield return new WaitForSecondsRealtime(.3f);
            Check(!GameTime.Paused && !menu.IsOpen, "the map is closed, and the world goes on");

            // In the middle of the village, where everybody does something else.
            Combatant self = player.GetComponent<Combatant>();
            foreach (string place in new[] { "Square", "Bed" })
            {
                self.Motor.Teleport(StoryPlace.Find(place).transform.position + Vector3.up * .3f, Quaternion.identity);
                yield return new WaitForSecondsRealtime(3f);
                yield return Stop(place);
            }
            foreach (string name in new[] { "Ume", "Tetsuzo", "Gohei", "Jinbei" })
            {
                Transform who = VillagerMind.All.Find(one => one.Name == name).transform;
                self.Motor.Teleport(who.position + who.forward * 1.6f + Vector3.up * .1f, Quaternion.LookRotation(-who.forward));
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Stop(name);
            }
            menu.Pause();
            yield return null;
            yield return Do("Title screen");
            yield return Shoot("question");
            yield return Do("To the title screen");
        }

        private IEnumerator Second()
        {
            yield return Until(() => menu.IsOpen, "the title comes again");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shoot("title_again");
            Check(menu.Choices.Lines[0].Name == "Continue", "there is something to go on with");
            Check(!GameTime.Paused && Time.timeScale > 0f && !AudioListener.pause, "the world lives again");
            Saved.Story = Scene.BoyGone;
            menu.OpenTitle();
            yield return Do("Continue");
            yield return new WaitForSecondsRealtime(4f);
            Check(!menu.IsOpen && !player.StandsStill, "the story goes on");
            yield return Shoot("continued");

            // A duel, stopped in the middle of its cuts.
            EnemyController enemy = FindFirstObjectByType<EnemyController>();
            Combatant self = player.GetComponent<Combatant>();
            player.MayDraw = true;
            self.Motor.Teleport(enemy.transform.position + enemy.transform.forward * 2.2f + Vector3.up * .1f, Quaternion.LookRotation(-enemy.transform.forward));
            enemy.Challenge();
            for (int i = 0; i < 4; i++) { yield return new WaitForSecondsRealtime(1.7f); yield return Stop("duel"); }
            Log.AppendLine($"FAILED {_failed}");
            File.WriteAllText(Path.Combine(_folder, "menu.txt"), Log.ToString());
            Application.Quit();
        }

        private void OnApplicationQuit() { if (_folder != null) File.WriteAllText(Path.Combine(_folder, "menu.txt"), Log.ToString()); }

        /// <summary>Pauses, looks whether anybody moves while it lasts and in the first frame after it, and goes on.</summary>
        private IEnumerator Stop(string name)
        {
            var bones = new List<Transform>();
            foreach (Animator body in FindObjectsByType<Animator>(FindObjectsSortMode.None)) bones.AddRange(body.GetComponentsInChildren<Transform>());
            menu.Pause();
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame(); // the frame that had begun runs out
            List<Vector3> was = bones.ConvertAll(bone => bone.position);
            Vector3 eye = Camera.main.transform.position;
            float most = 0f;
            string which = "";
            for (int i = 0; i < 40; i++)
            {
                if (i == 20) { yield return Shoot("paused_" + name); }
                yield return new WaitForEndOfFrame();
                for (int b = 0; b < bones.Count; b++)
                {
                    float gone = Vector3.Distance(bones[b].position, was[b]);
                    if (gone > most) (most, which) = (gone, bones[b].root.name + "/" + bones[b].name);
                }
            }
            Check(menu.IsOpen && most < .0005f && eye == Camera.main.transform.position, $"pause at {name}: {bones.Count} bones, the furthest moved {most * 1000f:0.00} mm {which}");
            menu.Resume();
            float fastest = 0f;
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForEndOfFrame();
                for (int b = 0; b < bones.Count; b++)
                {
                    if (bones[b].name.StartsWith("Cloth_") && Vector3.Distance(bones[b].position, player.transform.position) > 7f) continue; // sleeves far away are put on when somebody comes near
                    float speed = Vector3.Distance(bones[b].position, was[b]) / Mathf.Max(Time.deltaTime, .008f);
                    if (speed > fastest) (fastest, which) = (speed, bones[b].GetComponentInParent<CharacterMotor>().name + "/" + bones[b].name);
                    was[b] = bones[b].position;
                }
            }
            // The foot of a boy who runs makes 8 m/s, a hand in a cut 18; whoever falls back into the pose of the Animator for a frame leaps with 30.
            Check(fastest < 24f, $"after it: at most {fastest:0.0} m/s {which}");
        }

        private IEnumerator Do(string name)
        {
            for (int i = 0; i < menu.Choices.Lines.Count; i++) if (menu.Choices.Lines[i].Name == name) { menu.Choices.Choose(i); yield return new WaitForSecondsRealtime(.3f); menu.Choices.Do(); yield return new WaitForSecondsRealtime(.4f); yield break; }
            Check(false, $"there is a line '{name}'");
        }

        private IEnumerator Until(Func<bool> holds, string what)
        {
            for (float t = 0f; t < 25f && !holds(); t += Time.unscaledDeltaTime) yield return null;
            Check(holds(), what);
        }

        private static void Check(bool holds, string what)
        {
            if (!holds) _failed++;
            Log.AppendLine((holds ? "ok      " : "FAILED  ") + what);
        }

        private IEnumerator Shoot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:000}_{name}.png"));
            yield return null;
        }
    }
}
