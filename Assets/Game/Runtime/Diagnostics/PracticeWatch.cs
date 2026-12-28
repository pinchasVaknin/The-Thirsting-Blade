using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>"-practice folder": goes to the straw man, learns everything he teaches with the hand of a player, and photographs it. FAILED must be 0 in practice.txt.</summary>
    public sealed class PracticeWatch : MonoBehaviour, IPlayerIntentSource
    {
        private const float Step = 1f / 60f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private Practice practice;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;

        private readonly StringBuilder _log = new StringBuilder();
        private string _folder;
        private int _failed, _errors, _shots;
        private PlayerIntent _next;
        private Combatant _self;
        private Vector3 _front;

        public PlayerIntent Read() => _next;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-practice");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) => { if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _log.AppendLine(message + "\n" + stack); };
            StartCoroutine(Watch());
        }

        private void Check(bool right, string what)
        {
            if (!right) _failed++;
            _log.AppendLine($"{(right ? "ok    " : "FAILED")} {what}");
        }

        private IEnumerator Watch()
        {
            float began = Time.realtimeSinceStartup;
            while ((!streamer.Ready || !player.isActiveAndEnabled || StrawMan.Here == null) && Time.realtimeSinceStartup - began < 30f) yield return null;
            _self = player.GetComponent<Combatant>();
            player.UseInput(this);
            Time.captureDeltaTime = Step;
            Transform man = StrawMan.Here.transform;
            _front = man.forward;
            Put(man.position + man.forward * 13f - man.right * 3f, man.position);
            hud.FadeIn();
            yield return Pass(2.2f);
            Check(hud.Learns != null, "the book is over the house");
            Shoot("from_outside");
            yield return Pass(.2f);
            Put(man.position + man.forward * 1.3f, man.position);
            yield return Pass(1.6f);
            Check(talk.Aside == LessonWords.Begin, "the straw man can be asked");
            Shoot("before");
            yield return Pass(.1f);
            player.AskToTalk();
            float t = 0f;
            for (int n = 0; (practice.Lesson == null || practice.Changing) && t < 16f; t += Step, n++)
            {
                if (n % 27 == 5 && n < 420) { Beside(n / 27 % 2 == 0); Shoot("winds"); }
                yield return null;
                if (n % 27 == 5) FindFirstObjectByType<CameraRig>().enabled = true;
            }
            Check(StrawMan.Here.Winder.Drives, "the stone is up");
            Check(practice.Lesson != null, "the lesson began");
            yield return Pass(1.4f);
            int sweeps = 0;
            while (practice.Lesson != null && !practice.Lesson.IsOver)
            {
                LessonStep step = practice.Lesson.Step;
                // From another side each time: he must answer from everywhere alike.
                Transform straw = StrawMan.Here.transform;
                Vector3 side = Quaternion.Euler(0f, (int)step * 75f, 0f) * _front;
                Put(straw.position + side * 1.2f, straw.position);
                yield return Pass(2.4f);
                Check(Vector3.Angle(straw.forward, side) < 25f, "he looks at him");
                Shoot($"{step}");
                for (t = 0f; practice.Lesson.Step == step && t < 35f; t += .02f)
                {
                    if (practice.Lesson.Resting) { yield return Pass(.1f); t += .1f; continue; }
                    float before = Time.time;
                    yield return Do(step, sweeps++);
                    t += Time.time - before;
                }
                Check(practice.Lesson.Step != step, $"learned: {step}, {t:0.0} s");
                if (practice.Lesson.Step == step) break;
            }
            yield return Pass(1.5f);
            Shoot("learned");
            Check(Saved.Learned && hud.Learns == null, "the book is gone");
            Check(_self.Fighter.Health.Fraction > .999f, "nobody was hurt");
            player.AskToTalk();
            for (t = 0f; (practice.Lesson != null || practice.Changing) && t < 12f; t += Step) yield return null;
            yield return Pass(1.5f);
            Check(_self.Target == null && !_self.SwordDrawn && !player.StandsStill, "he has his own sword back");
            Shoot("after");
            yield return Pass(.3f);
            yield return Breaks(hud);
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "practice.txt"), _log.ToString());
            Application.Quit(_failed + _errors > 0 ? 1 : 0);
        }

        /// <summary>The sword of life breaks: three wounds, and one when the curse has it.</summary>
        private IEnumerator Breaks(Hud hud)
        {
            ResourcePool life = _self.Fighter.Health;
            foreach (float wound in new[] { .12f, .03f, .33f })
            {
                life.Drain(life.Max * wound);
                for (int i = 0; i < 4; i++) { yield return Pass(.12f); Shoot("life_breaks"); }
                yield return Pass(.8f);
                Shoot("life_broken");
            }
            life.Restore(life.Max * .3f);
            for (int i = 0; i < 6; i++) { yield return Pass(.12f); Shoot("life_returns"); }
            life.Restore(life.Max);
            hud.Corruption = 1f;
            yield return Pass(12f);
            Shoot("life_cursed");
            life.Drain(life.Max * .3f);
            for (int i = 0; i < 3; i++) { yield return Pass(.12f); Shoot("life_breaks"); }
            yield return Pass(.8f);
            Shoot("life_broken");
            life.Restore(life.Max);
        }

        private IEnumerator Do(LessonStep step, int turn)
        {
            float distance = _self.DistanceTo(StrawMan.Here.Body);
            _next.Move = new Vector2(0f, Mathf.Clamp((distance - 1.2f) * 3f, -1f, 1f));
            yield return null;
            _next.Move = Vector2.zero;
            Fighter man = StrawMan.Here.Body.Fighter;
            switch (step)
            {
                case LessonStep.Hold: yield return Lead(BladeLine.At(turn % 4 * 90f)); yield return Pass(.3f); break;
                case LessonStep.Above: yield return Cut(new Vector2(0f, -1f)); yield return Pass(1.2f); break;
                case LessonStep.Across: yield return Cut(new Vector2(turn % 2 == 0 ? 1f : -1f, 0f)); yield return Pass(1.2f); break;
                case LessonStep.Thrust: yield return Pass(.4f); _next.Thrust = true; yield return null; _next.Thrust = false; yield return Pass(.35f); Shoot("Thrust_lands"); yield return Pass(1f); break;
                case LessonStep.Flow:
                    yield return Cut(new Vector2(1f, 0f));
                    for (float t = 0f; _self.Fighter.State != CombatState.Strike && t < 1f; t += Step) yield return null;
                    yield return Cut(new Vector2(-1f, 0f));
                    yield return Pass(1.2f);
                    break;
                case LessonStep.PullBack: yield return Cut(new Vector2(0f, -1f)); _next.Feint = true; yield return null; yield return null; _next.Feint = false; yield return Pass(.6f); break;
                case LessonStep.Guard:
                    if (man.State == CombatState.Windup) { yield return Lead(BladeLines.GuardAgainst(man.Line)); if (man.State == CombatState.Windup && man.Progress > .6f) { Shoot("Guard_windup"); yield return Pass(.45f); Shoot("Guard_blow"); yield return Pass(.4f); } }
                    break;
                case LessonStep.Dodge:
                    if (man.State == CombatState.Strike) { _next.Move = new Vector2(0f, -1f); _next.Dodge = true; yield return null; _next = default; yield return Pass(.12f); Shoot("Dodge_now"); yield return Pass(.8f); }
                    break;
            }
        }

        private IEnumerator Lead(BladeLine line)
        {
            Vector3 way = Quaternion.Euler(0f, 0f, -line.Angle) * Vector3.up;
            for (int i = 0; i < 8; i++) { _next.Look = way * 1.6f; yield return null; }
            _next.Look = Vector2.zero;
        }

        private IEnumerator Cut(Vector2 way)
        {
            yield return Lead(BladeLine.Towards(-way.x, -way.y));
            yield return Pass(.16f);
            _next.Grip = true;
            for (int i = 0; i < 6; i++) { _next.Look = way * 1.4f; yield return null; }
            _next.Look = Vector2.zero;
            _next.Grip = false;
            yield return null;
        }

        /// <summary>The camera for one picture of his hands at the handle.</summary>
        private void Beside(bool near)
        {
            FindFirstObjectByType<CameraRig>().enabled = false;
            Transform works = StrawMan.Here.Winder.transform;
            Vector3 at = works.position + works.forward * .6f + Vector3.up * .85f, eye = at + (near ? works.right * 1.15f + works.forward * .35f + Vector3.up * .35f : works.right * 1.0f + works.forward * 2.7f + Vector3.up * .85f);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
        }

        private static IEnumerator Pass(float seconds) { for (float t = 0f; t < seconds; t += Step) yield return null; }

        private void Put(Vector3 at, Vector3 looksAt)
        {
            if (Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out RaycastHit hit, 9f, Layers.Scenery, QueryTriggerInteraction.Ignore)) at = hit.point;
            Vector3 way = Vector3.ProjectOnPlane(looksAt - at, Vector3.up);
            _self.Motor.Teleport(at + Vector3.up * .04f, Quaternion.LookRotation(way));
            FindFirstObjectByType<CameraRig>().LookAlong(Quaternion.LookRotation(way).eulerAngles.y);
        }

        private void Shoot(string name) { if (_shots < 60) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:00}_{name}.png")); }
    }
}
