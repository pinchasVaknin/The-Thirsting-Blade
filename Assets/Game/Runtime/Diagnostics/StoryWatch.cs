using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// "-chapter folder": plays the first chapter from the black screen to the morning after as a player would, loses the duel once, photographs what matters and writes down
    /// what was said and what never came. With "-scene BoyGone" it begins there, with "-firsthalf" it ends there: two halves at the same time. "FAILED 0" at the end is what counts.
    /// </summary>
    public sealed class StoryWatch : MonoBehaviour, IPlayerIntentSource
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private StoryDirector story;
        [SerializeField] private TalkDirector talk;

        private readonly StringBuilder _log = new StringBuilder();
        private readonly Vector3[] _corners = new Vector3[64];
        private NavMeshPath _path;
        private string _folder;
        private Combatant _self;
        private DuelBot _bot;
        private int _errors, _failed, _shots;
        private Vector3? _goal;
        private float _near = .5f, _sincePath = 9f;
        private int _count;
        private bool _runs, _fights = true;
        private Vector3? _looksAt;
        private float _pitch;
        private Camera _eye;

        private BlackCloth Story => story.Story;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-chapter");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.runInBackground = true;
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _log.AppendLine(message + "\n" + stack);
                if (type == LogType.Exception && stack.Contains(nameof(StoryWatch))) { _failed++; End(); }
            };
            _path = new NavMeshPath();
            _self = player.GetComponent<Combatant>();
            talk.Said += line => Note($"    {line.Who}: {line.Words}");
            talk.Finished += who => Note($"finished with {who}");
            StartCoroutine(Play());
        }

        public PlayerIntent Read()
        {
            var intent = new PlayerIntent();
            if (_self.Target != null) return _fights ? _bot.Fight() : intent;
            Vector3? looks = _looksAt;
            if (_goal.HasValue && !Arrived)
            {
                Vector3 to = Next() - _self.transform.position;
                looks = _self.transform.position + to;
                float yaw = Mathf.DeltaAngle(cameraRig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                intent.Move = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
                intent.Run = _runs && Flat(_goal.Value).magnitude > 4f && Mathf.Abs(yaw) < 50f;
            }
            if (looks.HasValue)
            {
                Vector3 to = Flat(looks.Value);
                float turn = Mathf.DeltaAngle(cameraRig.Yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                intent.Look = new Vector2(Mathf.Clamp(turn, -70f, 70f) * Mathf.Min(1f, Time.deltaTime * 3.5f), _pitch);
            }
            _pitch = 0f;
            return intent;
        }

        private Vector3 Flat(Vector3 to) { to -= _self.transform.position; to.y = 0f; return to; }

        private bool Arrived => _goal.HasValue && Flat(_goal.Value).magnitude < _near;

        private Vector3 Next()
        {
            if ((_sincePath += Time.deltaTime) > .4f)
            {
                _sincePath = 0f;
                Vector3 from = _self.transform.position, to = _goal.Value;
                if (NavMesh.SamplePosition(from, out NavMeshHit a, 2f, NavMesh.AllAreas)) from = a.position;
                if (NavMesh.SamplePosition(to, out NavMeshHit b, 2f, NavMesh.AllAreas)) to = b.position;
                _count = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, _path) ? _path.GetCornersNonAlloc(_corners) : 0;
            }
            for (int i = 1; i < _count; i++) if (Flat(_corners[i]).magnitude > .35f) return _corners[i];
            return _goal.Value;
        }

        // ------------------------------------------------ the chapter
        private IEnumerator Play()
        {
            while (Story == null) yield return null;
            _bot = new DuelBot(player, 5);
            player.UseInput(this);
            Story.Began += scene => Note($"== {scene}");
            Story.StandoffChanged += how => Note($"-- Jubei {how}");
            Scene first = Story.Scene;
            if (first == Scene.Path) yield return ThePath();
            if (first <= Scene.Village) yield return TheVillage();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-firsthalf") >= 0) { End(); yield break; }
            if (first <= Scene.BoyGone) yield return TheClearing();
            if (first <= Scene.After) yield return Afterwards();
            yield return new WaitForSecondsRealtime(3f);
            yield return Shoot("morning");
            _looksAt = Person("Sota").transform.position;
            yield return Go(Before(Person("Sota"), 2.2f), 1.2f, 12f, "Sota in the morning");
            _looksAt = Person("Sota").transform.position;
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shoot("morning_sota");
            Around("stick", Person("Sota").transform, .9f, 1.3f, .9f, .35f);
            Check(Story.Scene == Scene.Morning, "the morning came");
            End();
        }

        private IEnumerator ThePath()
        {
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Shoot("black_screen");
            yield return new WaitForSecondsRealtime(4.5f);
            yield return Shoot("the_path");
            foreach (string place in new[] { "FirstTorii", "Bamboo", "EmptyClearing", "Village" })
            {
                StoryPlace at = StoryPlace.Find(place);
                yield return Go(at.transform.position, 2f, 40f, place);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Shoot("at_" + place);
                if (place != "Village") Check(talk.Busy, "something is said at " + place);
            }
            Check(!_self.SwordDrawn && player.MayDraw == false, "the sword stays wrapped");
        }

        private IEnumerator TheVillage()
        {
            foreach (string who in new[] { "Gohei", "Oyuki", "Jinbei", "Sota", "Ume", "Tetsuzo" })
            {
                yield return Converse(who);
                if (who != "Jinbei") continue;
                yield return Go(StoryPlace.Find("Square").transform.position, 1f, 20f, "away from the stall");
                _looksAt = StoryPlace.Find("RedCloth").transform.position;
                yield return new WaitForSecondsRealtime(1.5f);
                Check(StoryPlace.Find("RedCloth").Shown, "the red cloth hangs");
                yield return Shoot("red_cloth");
            }
            float t = 0f;
            StartCoroutine(Go(StoryPlace.Find("Village").transform.position, 1f, 29f, "the gate, on the way out"));
            while (Story.Scene == Scene.Village && (t += Time.deltaTime) < 30f) yield return null;
            Check(Story.Scene == Scene.BoyGone, "the boy is gone");
        }

        private IEnumerator TheClearing()
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return Converse("Ume", true);
            yield return Converse("Jinbei");
            _runs = true;
            Vector3 middle = StoryPlace.Find("EmptyClearing").transform.position, edge = StoryPlace.Find("ClearingEdge").transform.position;
            yield return Go(edge, 2f, 60f, "the edge of the clearing");
            _runs = false;
            _looksAt = middle;
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shoot("clearing_from_afar");
            Around("boy_on_rock", Person("Sota").transform, 1.6f, 2.6f, 1.4f, .5f);
            Around("boy_on_rock_side", Person("Sota").transform, -2.6f, .3f, .9f, .4f);
            Transform jubei = FindFirstObjectByType<EnemyController>().transform;
            yield return Go(jubei.position, 7f, 20f, "Jubei");
            _looksAt = jubei.position;
            float t = 0f, said = 0f;
            int line = 0;
            while (Story.Standoff == Standoff.Speaks && (t += Time.deltaTime) < 80f)
            {
                said += Time.deltaTime;
                if (said > 2f) { said = 0f; yield return Shoot("jubei_speaks_" + line++); player.AskToTalk(); }
                yield return null;
            }
            Check(Story.Standoff == Standoff.Waits, "everything is said");
            yield return Shoot("the_boy_runs");
            Around("boy_runs", Person("Sota").transform, 2.5f, 1.5f, 1.4f, .6f);
            Check(Vector3.Distance(Person("Sota").transform.position, StoryPlace.Find("RedCloth").transform.position) < 40f, "the boy has run off the rock");
            Around("wrapped_sword", _self.transform, -1.1f, -.2f, 1.1f, .85f);
            yield return Go(edge, 1f, 20f, "back to the edge");
            _looksAt = jubei.position;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shoot("jubei_insists");
            _fights = false;
            yield return Go(jubei.position, 1.5f, 20f, "face to face", () => Story.Standoff == Standoff.Fights);
            Check(Story.Standoff == Standoff.Fights, "swords are drawn");
            for (int i = 0; i < 9; i++) { Around("cloth_falls_" + i, _self.transform, -2.2f, .9f, 1.2f, .55f); yield return new WaitForSecondsRealtime(.2f); }
            t = 0f;
            while (!_self.Fighter.IsDead && (t += Time.unscaledDeltaTime) < 70f) yield return null;
            Check(_self.Fighter.IsDead, "who does not fight falls");
            yield return new WaitForSecondsRealtime(6f);
            Check(!_self.Fighter.IsDead && Vector3.Distance(_self.transform.position, edge) < 3f, "awake at the edge of the clearing");
            yield return Shoot("awake_again");
            _fights = true;
            _goal = null;
            for (int tries = 0; tries < 6 && Story.Scene == Scene.Clearing; tries++)
            {
                yield return Go(jubei.position, 1.5f, 20f, "face to face again", () => Story.Standoff == Standoff.Fights);
                t = 0f;
                while (Story.Scene == Scene.Clearing && !_self.Fighter.IsDead && (t += Time.unscaledDeltaTime) < 120f) yield return null;
                if (_self.Fighter.IsDead) { Note("beaten"); yield return new WaitForSecondsRealtime(6f); }
            }
            Check(Story.Scene >= Scene.Awakening, "Jubei is dead");
            t = 0f;
            for (int i = 0; Story.Scene == Scene.Awakening && t < 40f; i++)
            {
                yield return Shoot($"sword_wakes_{i:00}");
                yield return new WaitForSecondsRealtime(.55f);
                t += .55f;
            }
            Check(Story.Scene == Scene.After, "the sword is quiet");
            Check(AudioListener.volume > .99f, "there is sound again");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Go(StoryPlace.Find("Token").transform.position, 1.2f, 12f, "the token");
            _looksAt = StoryPlace.Find("Token").transform.position;
            _pitch = -30f;
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shoot("token");
            Transform token = StoryPlace.Find("Token").transform;
            Snap("token_near", token.position + new Vector3(.3f, .45f, .3f), token.position);
            Around("eyes", _self.transform, .12f, .55f, 1.62f, 1.6f);
            player.AskToTalk();
            yield return null;
            Check(Story.HasToken, "he has the token");
        }

        private IEnumerator Afterwards()
        {
            _runs = true;
            yield return Go(StoryPlace.Find("Village").transform.position, 2f, 60f, "the village again");
            yield return Go(StoryPlace.Find("Square").transform.position, 2f, 30f, "the square");
            _runs = false;
            yield return Shoot("after_square");
            Check(!StoryPlace.Find("RedCloth").Shown, "the red cloth is gone");
            foreach (string who in new[] { "Jinbei", "Ume", "Tetsuzo" }) yield return Converse(who);
            Check(Story.MayRest, "he may rest");
            StoryPlace bed = StoryPlace.Find("Bed");
            Seat cushion = null;
            foreach (Seat seat in FindObjectsByType<Seat>(FindObjectsSortMode.None)) if (bed.Holds(seat.transform.position)) cushion = seat;
            _runs = true;
            yield return Go(cushion.transform.position, .8f, 70f, "the empty cottage");
            _runs = false;
            _looksAt = cushion.transform.position;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shoot("cottage");
            player.AskToTalk();
            float t = 0f;
            _looksAt = null;
            for (int i = 0; Story.Scene != Scene.Morning && t < 45f; i++)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                t += 1.5f;
                yield return Shoot($"night_{i:00}");
            }
        }

        // ------------------------------------------------ what a player does
        private IEnumerator Go(Vector3 where, float near, float seconds, string what, Func<bool> enough = null)
        {
            (_goal, _near, _sincePath, _looksAt) = (where, near, 9f, null);
            float t = 0f;
            while (!Arrived && (enough == null || !enough()) && (t += Time.deltaTime) < seconds) yield return null;
            if (!Arrived && (enough == null || !enough())) Check(false, $"reached {what}, still {Flat(where).magnitude:0.0} m, at {_self.transform.position}");
            _goal = null;
        }

        private static Vector3 Before(VillagerMind who, float far) => who.transform.position + who.transform.forward * far;

        private IEnumerator Converse(string name, bool comesByItself = false)
        {
            VillagerMind who = Person(name);
            float t = 0f, pressed = 0f;
            int line = 0;
            Dialogue all = who.Talk;
            if (all == null) Note($"{name} has only a remark: {who.Remark}");
            bool remarked = false;
            while ((t += Time.deltaTime) < 75f)
            {
                float far = Vector3.Distance(who.transform.position, _self.transform.position);
                if (far > 2.6f) { (_goal, _near, _looksAt) = (Before(who, 1.6f), .5f, null); if (Arrived) _goal = who.transform.position; _runs = who.Day.Activity == Activity.Play || far > 12f; }
                else { _goal = null; _looksAt = who.transform.position; }
                if (far < 3f && !remarked && talk.Busy) { remarked = true; yield return new WaitForSecondsRealtime(.7f); yield return Shoot($"{name}_{Story.Scene}_near"); }
                if (all == null) { if (remarked) break; yield return null; continue; }
                if (all.Over && !all.Going) break;
                pressed += Time.deltaTime;
                if (far < 3.2f && pressed > (all.Going || !comesByItself ? 1.3f : 6f)) { pressed = 0f; if (line++ == 2) yield return Shoot($"{name}_{Story.Scene}_talk"); player.AskToTalk(); }
                yield return null;
            }
            _goal = null;
            _runs = false;
            if (all != null) Check(all.Over, $"talked with {name} in {Story.Scene}");
        }

        private static VillagerMind Person(string name) => VillagerMind.All.Find(who => who.Name == name);

        private void Note(string what) => _log.AppendLine($"{Time.time,6:0.0} {what}");

        private void Check(bool holds, string what)
        {
            if (!holds) _failed++;
            Note((holds ? "ok      " : "FAILED  ") + what);
        }

        /// <summary>A picture from anywhere, whatever the player's camera does.</summary>
        private void Snap(string name, Vector3 from, Vector3 to, float angle = 40f)
        {
            if (_eye == null) { _eye = new GameObject("Eye").AddComponent<Camera>(); _eye.CopyFrom(Camera.main); _eye.enabled = false; }
            _eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            _eye.fieldOfView = angle;
            _eye.nearClipPlane = .02f;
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

        private void Around(string name, Transform what, float side, float ahead, float up, float look)
        {
            Snap(name, what.position + what.right * side + what.forward * ahead + Vector3.up * up, what.position + Vector3.up * look);
        }

        private void OnApplicationQuit() { if (_folder != null) File.WriteAllText(Path.Combine(_folder, "chapter.txt"), _log.ToString()); }

        private IEnumerator Shoot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:000}_{name}.png"));
            yield return null;
        }

        private void End()
        {
            _log.AppendLine($"FAILED {_failed}  errors {_errors}");
            Application.Quit();
        }
    }
}
