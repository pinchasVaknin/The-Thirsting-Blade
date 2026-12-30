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
    /// what was said and what never came. With "-scene BoyGone" it begins there, with "-firsthalf" it ends there: two halves at the same time. "-prologue" plays only the night at the gate. "FAILED 0" at the end is what counts.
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
        private bool _holds, _runs, _fights = true;
        private Vector3? _looksAt;
        private float _pitch;
        private Camera _eye;

        private Hud _screen;
        private Hud hud => _screen != null ? _screen : _screen = FindFirstObjectByType<Hud>();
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
            if (Array.IndexOf(args, "-forestmap") >= 0) (Saved.SoFar, Saved.Place) = ("Morning|0|the hoof,the bear SD", new Whereabouts(CedarRoad.Burner.X, 0f, CedarRoad.Burner.Z, 0f, CedarRoad.Burner.X - 8f, 0f, CedarRoad.Burner.Z, 0f).Kept);
            if (Array.IndexOf(args, "-returns") >= 0) (Saved.SoFar, Saved.Pack, Saved.Place) = ("Morning|0|the hoof", "10:1:5:", Left.Kept);
            _self = player.GetComponent<Combatant>();
            talk.Said += line => Note($"    {line.Who}: {line.Words}");
            talk.Finished += who => Note($"finished with {who}");
            StartCoroutine(Play());
        }

        public PlayerIntent Read()
        {
            var intent = new PlayerIntent { HoldsTalk = _holds };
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
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-returns") >= 0) { yield return GoesOnWhereHeWas(); End(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forestmap") >= 0) { yield return TheForestMap(); End(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-waking") >= 0) { yield return TheWaking(); End(); yield break; }
            if (first == Scene.Path) yield return ThePath();
            if (first <= Scene.Village) yield return TheVillage();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-firsthalf") >= 0) { End(); yield break; }
            if (first <= Scene.BoyGone) yield return TheClearing();
            if (first == Scene.Freeing || first == Scene.After) yield return HeLiesThere();
            if (first == Scene.Freeing) { yield return new WaitForSecondsRealtime(1f); yield return FreeSota(); }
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
            yield return TheCampAfterwards();
            End();
        }

        private static Whereabouts Left
        {
            get
            {
                (float x, float z) = CedarRoad.AtVillage(0f, -40f);
                return new Whereabouts(x, RoadTrap.Feet(new Vector3(x, 0f, z)).y, z, 0f, x + 3f, 0f, z, 90f);
            }
        }

        /// <summary>The game was left far up in the forest: there he stands again, with horse and bow, and what is kept follows him.</summary>
        private IEnumerator GoesOnWhereHeWas()
        {
            for (float t = 0f; t < 30f && (player.StandsStill || t < 1f); t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Vector3 was = new Vector3(Left.X, 0f, Left.Z);
            Check(Flat(was).magnitude < 2f, $"he is {Flat(was).magnitude:0.0} m from where he was, at {_self.transform.position}");
            Check(Steed.Here != null && Flat(Steed.Here.transform.position).magnitude < 5f, "his horse stands beside him");
            Check(Bow.All.Count > 0, "he has his bow");
            Check(Whereabouts.Read(Saved.Place, out Whereabouts now) && Flat(new Vector3(now.X, 0f, now.Z)).magnitude < 1f, "and this place is kept: " + Saved.Place);
            yield return Shoot("returns");
        }

        /// <summary>The burner tells of his map, Ren takes it out of his house and looks at it; then he sits down on the bench of the hunter, beside him and alone.</summary>
        private IEnumerator TheForestMap()
        {
            for (float t = 0f; t < 30f && (player.StandsStill || t < 1f); t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            Check(MapSheet.Here != null, "the map lies in the house");
            Transform sheet = MapSheet.Here.transform;
            Around("map_lies", sheet, .9f, -.9f, .9f, 0f);
            VillagerMind burner = Person(CedarWords.Burner);
            _looksAt = burner.transform.position;
            yield return Go(Before(burner, 1.4f), .8f, 12f, "the charcoal burner");
            for (int i = 0; i < 40 && !Story.HasTalkedWith(CedarWords.Burner); i++) { player.AskToTalk(); yield return new WaitForSecondsRealtime(.6f); }
            Check(Story.HasTalkedWith(CedarWords.Burner), "he has told him everything");
            yield return new WaitForSecondsRealtime(1f);
            _looksAt = null;
            yield return Go(sheet.position, 1.0f, 20f, "the map in his house");
            yield return new WaitForSecondsRealtime(.5f);
            Check(hud.Offered == "E  Take the map", "offered: " + hud.Offered);
            yield return Shoot("map_offered");
            player.AskToTalk();
            for (float t = 0f; !player.Pack.HasForestMap && t < 8f; t += Time.deltaTime) yield return null;
            Check(player.Pack.HasForestMap, "he has the map");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shoot("map_taken");
            var map = FindFirstObjectByType<MapView>();
            Check(map.Open() && map.ShowsForest, "M shows the forest");
            yield return new WaitForSecondsRealtime(.6f);
            yield return Shoot("map_forest");
            map.Turn(false);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Shoot("map_vale");
            map.Close();
            yield return new WaitForSecondsRealtime(.4f);

            _self.Motor.Teleport(RoadTrap.Feet(new Vector3(CedarRoad.Hunter.X, 0f, CedarRoad.Hunter.Z)) + Vector3.up * .05f, Quaternion.identity);
            for (float t = 0f; t < 20f && Array.Find(FindObjectsByType<Seat>(FindObjectsSortMode.None), s => s.name.StartsWith("Seat (Hunter")) == null; t += .3f) { _self.Motor.Teleport(RoadTrap.Feet(new Vector3(CedarRoad.Hunter.X, 0f, CedarRoad.Hunter.Z)) + Vector3.up * .05f, Quaternion.identity); yield return new WaitForSecondsRealtime(.3f); }
            Seat bench = Array.Find(FindObjectsByType<Seat>(FindObjectsSortMode.None), s => s.name.StartsWith("Seat (Hunter"));
            Check(bench != null, "the bench can be sat on");
            if (bench == null) yield break;
            yield return new WaitForSecondsRealtime(2f);
            VillagerMind hunter = Person(HuntWords.Hunter);
            yield return SitsOn(bench, "bench_beside");
            Check(Vector3.Distance(hunter.transform.position, _self.transform.position) > .7f, $"they sit {Vector3.Distance(hunter.transform.position, _self.transform.position):0.00} m apart");
            hunter.gameObject.SetActive(false);
            _goal = bench.transform.position + bench.transform.forward * 2f; // any step gets him up
            _near = .3f;
            for (float t = 0f; t < 6f && !Arrived; t += Time.unscaledDeltaTime) yield return null;
            _goal = null;
            Check(!player.Sits, "he gets up");
            yield return SitsOn(bench, "bench_alone");
        }

        private IEnumerator SitsOn(Seat bench, string name)
        {
            Vector3 before = bench.transform.position + bench.transform.forward * .5f;
            _self.Motor.Teleport(RoadTrap.Feet(before) + Vector3.up * .05f, bench.transform.rotation);
            for (float t = 0f; t < 3f && !hud.Offered.Contains("Sit down"); t += Time.unscaledDeltaTime) yield return null;
            Check(hud.Offered.Contains("Sit down"), "offered: " + hud.Offered);
            player.AskToTalk();
            for (float t = 0f; t < 8f && player.SeatTaken == null; t += Time.unscaledDeltaTime) yield return null;
            Check(player.SeatTaken == bench, "he sits on the bench");
            yield return new WaitForSecondsRealtime(.6f);
            Around(name, bench.transform, .9f, 2.3f, 1.3f, .7f);
            yield return null;
        }

        private IEnumerator ThePath()
        {
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Shoot("black_screen");
            yield return new WaitForSecondsRealtime(3f);
            var night = FindFirstObjectByType<Prologue>();
            Check(night != null, "the night at the gate");
            Transform boy = night == null ? null : Array.Find(night.GetComponentsInChildren<VillagerBody>(), who => who.name.StartsWith("YoungRen")).transform;
            for (int i = 0; night != null && i < 104; i++)
            {
                if (i % 3 == 0) yield return Shoot($"prologue_{i:000}");
                if (i > 30) Around($"boy_{i:000}", boy, i < 60 ? 1.7f : 1.2f, i < 60 ? .3f : 1.4f, 1.3f, i > 80 && i < 92 ? .7f : 1.05f); // his hands: at the gate from the side, with the sword from ahead
                yield return new WaitForSecondsRealtime(.48f);
            }
            yield return new WaitForSecondsRealtime(.6f);
            for (float t = 0f; player.StandsStill && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Check(!player.StandsStill && FindFirstObjectByType<Prologue>() == null && RenderSettings.fogDensity < .02f, "ten years later, and it is day");
            yield return new WaitForSecondsRealtime(2f);
            yield return Shoot("the_path");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-prologue") >= 0) { End(); yield return new WaitForSecondsRealtime(9f); }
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

        /// <summary>Opens the map, looks at it, closes it.</summary>
        private IEnumerator LookAtTheMap(string name)
        {
            var map = FindFirstObjectByType<MapView>();
            yield return new WaitForSecondsRealtime(.3f);
            Check(map.Open() && GameTime.Paused, "the map opens, and the world waits");
            yield return new WaitForSecondsRealtime(.5f);
            yield return Shoot("map_" + name);
            map.Close();
            yield return new WaitForSecondsRealtime(.4f);
            Check(!GameTime.Paused && FindFirstObjectByType<Menu>().MayPause, "the map is closed, and the game goes on");
        }

        /// <summary>Only the sword that wakes, without the way to it: "-scene BoyGone -waking".</summary>
        private IEnumerator TheWaking()
        {
            Transform jubei = FindFirstObjectByType<EnemyController>().transform;
            Vector3 before = jubei.position + jubei.forward * 8f;
            _self.Motor.Teleport(before, Quaternion.LookRotation(-jubei.forward));
            float t = 0f;
            while (!talk.Busy && (t += Time.deltaTime) < 9f) yield return null;
            yield return new WaitForSecondsRealtime(.5f);
            _holds = true;
            while (Story.Standoff != Standoff.Waits && (t += Time.deltaTime) < 20f) yield return null;
            _holds = false;
            yield return Go(jubei.position, 1.5f, 10f, "face to face", () => Story.Standoff == Standoff.Fights);
            _fights = false;
            for (t = 0f; t < 6f && (jubei.position - _self.transform.position).magnitude > 1.9f; t += Time.deltaTime) yield return null;
            jubei.GetComponent<Combatant>().Fighter.Receive(new StrikeContact(BladeLine.Low, 100000f, 1f, BodyZone.Torso, true));
            yield return WatchItWake(.42f);
            yield return Go(StoryPlace.Find("Token").transform.position, 1.2f, 12f, "the token");
            yield return new WaitForSecondsRealtime(1f);
            yield return TakeToken();
        }

        private IEnumerator WatchItWake(float pace)
        {
            float t = 0f;
            for (int i = 0; Story.Scene == Scene.Awakening && t < 60f; i++)
            {
                yield return Shoot($"sword_wakes_{i:00}");
                yield return new WaitForSecondsRealtime(pace);
                t += pace;
            }
            Check(Story.Scene == Scene.Freeing, "the sword is quiet");
            Check(AudioListener.volume > .99f, "there is sound again");
        }

        private IEnumerator TakeToken()
        {
            player.AskToTalk();
            yield return WatchThePicking("takes_token_", () => Story.HasToken);
            Check(Story.HasToken, "he has the token and the key");
        }

        /// <param name="pictures">What they are called; null for none.</param>
        private IEnumerator WatchThePicking(string pictures, Func<bool> done)
        {
            int count = 0;
            for (float t = 0f; (!done() || player.PicksUp) && t < 7f; t += Time.deltaTime)
            {
                if (pictures != null && t > .35f * count + .3f) Around(pictures + count++, _self.transform, 1.6f, 1.5f, 1.1f, .7f);
                yield return null;
            }
        }

        private IEnumerator TheVillage()
        {
            yield return Shoot("task_Ume");
            yield return LookAtTheMap("village");
            foreach (string who in new[] { "Gohei", "Oyuki", "Jinbei", "Ume" })
            {
                yield return Converse(who);
                if (who != "Jinbei") continue;
                // The key may have reached somebody who stood near: he is heard to the end.
                for (int i = 0; i < 40 && player.Partner != null; i++) { player.AskToTalk(); yield return new WaitForSecondsRealtime(1.3f); }
                yield return Go(StoryPlace.Find("Square").transform.position, 1f, 20f, "away from the stall");
                _looksAt = StoryPlace.Find("RedCloth").transform.position;
                yield return new WaitForSecondsRealtime(1.5f);
                Check(StoryPlace.Find("RedCloth").Shown, "the red cloth hangs");
                yield return Shoot("red_cloth");
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Check(Story.Errand == Errand.Gathers, "Ume has asked for mugwort");
            yield return Converse("Sota");
            yield return Shoot("sota_runs_off");
            _runs = true;
            yield return Go(StoryPlace.Find("Glade").transform.position, 32f, 60f, "the way to the glade");
            _looksAt = StoryPlace.Find("Glade").transform.position;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shoot("mark_from_afar");
            yield return LookAtTheMap("errand");
            yield return Go(StoryPlace.Find("Glade").transform.position, 6f, 60f, "the glade");
            _runs = false;
            _looksAt = StoryPlace.Find("Glade").transform.position;
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shoot("glade");
            for (int i = 0; i < BlackCloth.Mugwort; i++)
            {
                StoryPlace plant = null;
                for (int k = 0; k < StoryPlace.Plants; k++)
                {
                    StoryPlace one = StoryPlace.Find("Mugwort" + k);
                    if (one.Shown && (plant == null || Flat(one.transform.position).magnitude < Flat(plant.transform.position).magnitude)) plant = one;
                }
                if (i == 0) Around("mugwort", plant.transform, 1.2f, 1.8f, 1.3f, .4f);
                yield return Go(plant.transform.position, 1.1f, 45f, plant.Called);
                _looksAt = plant.transform.position;
                yield return new WaitForSecondsRealtime(.8f);
                if (i < 2) yield return Shoot("mugwort_" + i);
                player.AskToTalk();
                int wanted = i + 1;
                yield return WatchThePicking(i < 1 ? "picks_" : null, () => Story.Gathered == wanted);
                if (i < 2) yield return Shoot("gathered_" + i);
                Check(Story.Gathered == i + 1, $"{i + 1} gathered");
                yield return new WaitForSecondsRealtime(.6f);
            }
            yield return Shoot("task_bring");
            yield return Converse("Ume");
            Check(Story.Errand == Errand.Done, "Ume has her mugwort");
            Check(Vector3.Distance(Person("Sota").transform.position, _self.transform.position) > 28f, "the boy is gone from the village");
            yield return new WaitForSecondsRealtime(1f);
            yield return Shoot("task_done");
            yield return Converse("Tetsuzo");
            float t = 0f;
            StartCoroutine(Go(StoryPlace.Find("Village").transform.position, 1f, 29f, "the gate, on the way out"));
            while (Story.Scene == Scene.Village && (t += Time.deltaTime) < 30f) yield return null;
            Check(Story.Scene == Scene.BoyGone, "the boy is gone");
        }

        private IEnumerator TheClearing()
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return Converse("Ume", true);
            yield return SkipTalk("Jinbei");
            _runs = true;
            Vector3 middle = StoryPlace.Find("EmptyClearing").transform.position, edge = StoryPlace.Find("ClearingEdge").transform.position;
            yield return Go(middle, 3f, 90f, "the empty clearing");
            yield return new WaitForSecondsRealtime(1f);
            Check(Story.OnTheTrack && talk.Busy, "he finds the tracks");
            _looksAt = new Vector3(-15f, 0f, 2.5f);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shoot("tracks");
            Snap("tracks_near", _self.transform.position + new Vector3(-4f, 1.7f, -2f), _self.transform.position + new Vector3(-9f, -.3f, -2f));
            yield return LookAtTheMap("tracks");
            _runs = true;
            yield return Go(edge, 2f, 60f, "the edge of the camp");
            _runs = false;
            Transform camp = StoryPlace.Find("Camp").transform;
            _looksAt = camp.position;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shoot("camp_from_afar");
            Snap("camp_whole", camp.position + new Vector3(11f, 4.5f, 1f), camp.position + new Vector3(-1f, .5f, 0f), 58f);
            Snap("camp_goods", camp.position + new Vector3(2.5f, 1.7f, 1.8f), camp.position + new Vector3(1.2f, .5f, 6.6f));
            Snap("camp_fire", camp.position + new Vector3(.4f, 1.6f, -.8f), camp.position + new Vector3(-3f, .5f, -5f), 50f);
            Snap("camp_horse", camp.position + new Vector3(-2.6f, 1.7f, 1.4f), camp.position + new Vector3(-6.6f, .9f, -1f), 46f);
            Snap("camp_horse_side", camp.position + new Vector3(-5.6f, 1.4f, -4.6f), camp.position + new Vector3(-6.5f, .9f, -1f), 46f);
            Around("boy_in_cage", Person("Sota").transform, 1.4f, 2.9f, .9f, .35f);
            Around("boy_in_cage_side", Person("Sota").transform, -3.2f, 1.2f, 1.1f, .3f);
            Around("cage_near", Person("Sota").transform, .3f, 1.6f, .6f, .4f);
            Transform jubei = FindFirstObjectByType<EnemyController>().transform;
            yield return Go(jubei.position, 7f, 20f, "Jubei", () => Story.Standoff == Standoff.Speaks);
            _looksAt = jubei.position;
            float t = 0f, said = 0f;
            int line = 0;
            while (Story.Standoff == Standoff.Speaks && (t += Time.deltaTime) < 80f)
            {
                said += Time.deltaTime;
                if (said > 2f) { said = 0f; yield return Shoot("jubei_speaks_" + line++); player.AskToTalk(); yield return new WaitForSecondsRealtime(.3f); }
                yield return null;
            }
            Check(Story.Standoff == Standoff.Waits, "everything is said");
            Vector3 caged = Person("Sota").transform.position;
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
            Check(!_self.Fighter.IsDead && Vector3.Distance(_self.transform.position, edge) < 3f, "awake at the edge of the camp");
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
            yield return WatchItWake(.8f);
            Check(Vector3.Distance(Person("Sota").transform.position, caged) < .01f, "the boy sat in the cage all the time");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Go(StoryPlace.Find("Token").transform.position, 1.2f, 12f, "the token");
            _looksAt = StoryPlace.Find("Token").transform.position;
            _pitch = -30f;
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Shoot("token");
            Transform token = StoryPlace.Find("Token").transform;
            Snap("token_near", token.position + new Vector3(.3f, .45f, .3f), token.position);
            Around("eyes", _self.transform, .12f, .55f, 1.62f, 1.6f);
            yield return TakeToken();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shoot("found");
            yield return FreeSota();
        }

        private IEnumerator FreeSota()
        {
            _pitch = 30f;
            Transform cage = StoryPlace.Find("Cage").transform;
            yield return Go(cage.position + cage.forward * 1.9f, .5f, 25f, "the cage");
            _looksAt = cage.position;
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shoot("before_the_cage");
            player.AskToTalk();
            float t = 0f;
            for (; !player.Works && t < 1f; t += Time.deltaTime) yield return null;
            Check(player.Works, "he opens it himself");
            for (int i = 0; player.Works && i < 40; i++)
            {
                yield return Shoot($"unlocks_{i:00}");
                if (i % 3 == 0) Around($"unlocks_side_{i:00}", cage, 1.9f, 1.7f, 1.65f, 1.2f);
                yield return new WaitForSecondsRealtime(.22f);
            }
            Check(Quaternion.Angle(StoryPlace.Find("CageDoor").transform.GetChild(0).localRotation, Quaternion.identity) > 100f, "the door stands open");
            t = 0f;
            for (int i = 0; Story.Scene == Scene.Freeing && t < 25f; i++) { yield return Shoot("cage_talk_" + i); yield return new WaitForSecondsRealtime(1.5f); t += 1.5f; }
            Check(Story.Scene == Scene.After, "Sota is free");
            for (int i = 0; i < 6; i++) { Around("sota_hops_" + i, cage, 2.6f, 3f, 1.7f, .8f); yield return new WaitForSecondsRealtime(.35f); }
            yield return Shoot("task_after");
            yield return new WaitForSecondsRealtime(2f);
            Check(Vector3.Distance(Person("Sota").transform.position, cage.position) > 4f, "Sota runs home");
        }


        /// <summary>The game was left after the duel and is begun again: he still lies in his camp.</summary>
        private IEnumerator HeLiesThere()
        {
            yield return new WaitForSecondsRealtime(3f);
            var jubei = FindFirstObjectByType<EnemyController>();
            Check(jubei != null && jubei.GetComponent<Combatant>().Fighter.IsDead, "Jubei lies dead in his camp");
            if (jubei != null) yield return Look(jubei.transform.position, new Vector3(3.2f, 2.2f, -3.2f), "he_lies_there");
        }

        /// <summary>The camp has not vanished in the night: cart, goods and horse are there, and a grave instead of the dead man.</summary>
        private IEnumerator TheCampAfterwards()
        {
            foreach (string what in new[] { "Cage", "CageDoor", "CampThings", "Tracks", "Grave" }) Check(StoryPlace.Find(what).Shown, $"in the morning there is still: {what}");
            Check(FindFirstObjectByType<EnemyController>() == null, "the dead man is buried");
            Check(!StoryPlace.Find("NorthClosed").Shown, "the road north is open");
            StoryPlace grave = StoryPlace.Find("Grave"), camp = StoryPlace.Find("Camp");
            _self.Motor.Teleport(StoryPlace.Find("ClearingEdge").transform.position + Vector3.up * .05f, StoryPlace.Find("ClearingEdge").transform.rotation);
            yield return new WaitForSecondsRealtime(2f);
            yield return Look(camp.transform.position, new Vector3(9f, 3.4f, 3f), "camp_afterwards");
            yield return Look(grave.transform.position, new Vector3(-3.2f, 1.7f, .9f), "grave");
            yield return Look(StoryPlace.Find("Cage").transform.position, new Vector3(3.6f, 1.9f, -3f), "cart_afterwards");
            yield return TheHorse();
        }

        /// <summary>The lame horse of the dead man: he bandages its leg, and it goes with him.</summary>
        private IEnumerator TheHorse()
        {
            Steed horse = Steed.Here;
            Check(horse != null && horse.Mood == HorseMood.Lame && !Story.HorseIsSound, "the horse stands there lame");
            if (horse == null) yield break;
            yield return Shoot("task_horse");
            Transform at = horse.transform;
            _self.Motor.Teleport(at.TransformPoint(new Vector3(1.5f, .05f, -1.7f)), Quaternion.LookRotation(-at.right));
            yield return new WaitForSecondsRealtime(1.5f);
            Check(talk.Aside.Length > 0, "he can see to its leg: " + talk.Aside);
            player.AskToTalk();
            for (float t = 0f; !Story.HorseIsSound && t < 20f; t += Time.deltaTime) yield return null;
            Check(Story.HorseIsSound && horse.Mood == HorseMood.Waits, "the horse is sound and his");
            yield return new WaitForSecondsRealtime(2f);
            yield return Shoot("horse_is_his");
        }

        private IEnumerator Look(Vector3 at, Vector3 from, string name)
        {
            cameraRig.enabled = false;
            Vector3 eye = at + from;
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at + Vector3.up * .5f - eye));
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shoot(name);
            yield return null;
            cameraRig.enabled = true;
        }

        private IEnumerator Afterwards()
        {
            _runs = true;
            yield return Go(StoryPlace.Find("Village").transform.position, 2f, 110f, "the village again");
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
            bool remarked = false, faced = false;
            while ((t += Time.deltaTime) < 75f)
            {
                float far = Vector3.Distance(who.transform.position, _self.transform.position);
                if (player.Partner != null && player.Partner != who.transform) { Note($"{player.Partner.name} is spoken with first"); player.AskToTalk(); yield return new WaitForSecondsRealtime(1.3f); continue; } // stood nearer
                if (far > 2.6f) { (_goal, _near, _looksAt) = (Before(who, 1.6f), .5f, null); if (Arrived) _goal = who.transform.position; _runs = who.Day.Activity == Activity.Play || far > 12f; }
                else { _goal = null; _looksAt = who.transform.position; }
                if (far < 3f && !remarked && talk.Busy) { remarked = true; yield return new WaitForSecondsRealtime(.7f); yield return Shoot($"{name}_{Story.Scene}_near"); }
                if (all == null) { if (remarked) break; yield return null; continue; }
                if (all.Over && !all.Going) break;
                if (line == 4 && !faced) { faced = true; Check(Aside(who, _self.transform.position) < (VillagerDay.IsLeft(who.Day.Activity) || who.Day.Activity == Activity.Stand ? 8f : 100f) && (!VillagerDay.IsLeft(who.Day.Activity) || who.Day.Settled <= 0f), $"{name} has left the work and faces Ren"); }
                pressed += Time.deltaTime;
                if ((far < 3.2f || all.Going) && pressed > (all.Going || !comesByItself ? 1.3f : 6f)) { pressed = 0f; player.AskToTalk(); yield return new WaitForSecondsRealtime(.35f); if (line++ < 6 && talk.Busy) yield return Shoot($"{name}_{Story.Scene}_talk{line}"); }
                yield return null;
            }
            _goal = null;
            _runs = false;
            if (all == null) yield break;
            Check(all.Over, $"talked with {name} in {Story.Scene}");
            bool moved = false;
            for (int i = 0; i < 6; i++) { if (who.Talk == all) player.AskToTalk(); moved |= who.Talk == all && who.Held; yield return new WaitForSecondsRealtime(.15f); }
            Check(!moved, $"{name} does not answer the key any more");
            if (!VillagerDay.IsLeft(who.Day.Activity) || who.Day.State != DayState.Busy) yield break;
            yield return new WaitForSecondsRealtime(3f);
            Check(who.Day.State != DayState.Busy || who.Day.Settled >= 1f, $"{name} is back at work");
        }

        /// <summary>Begins to talk and holds the key: it must be over at once.</summary>
        private IEnumerator SkipTalk(string name)
        {
            VillagerMind who = Person(name);
            yield return Go(Before(who, 1.6f), .6f, 30f, name);
            player.AskToTalk();
            yield return new WaitForSecondsRealtime(.5f);
            _holds = true;
            yield return new WaitForSecondsRealtime(.45f);
            yield return Shoot("skips");
            yield return new WaitForSecondsRealtime(.6f);
            _holds = false;
            Check(who.Talk.Over && Story.HasTalkedWith(name) && player.Partner == null, $"the talk with {name} is skipped");
        }

        private static float Aside(VillagerMind who, Vector3 of) => Vector3.Angle(who.transform.forward, Vector3.ProjectOnPlane(of - who.transform.position, Vector3.up));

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
