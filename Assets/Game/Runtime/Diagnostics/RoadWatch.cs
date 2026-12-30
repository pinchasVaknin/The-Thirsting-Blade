using System;
using System.Collections;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// "-roadcheck folder": lifts the overturned cart on the high road, sees the film of the arrow, says no, fights and ties, and photographs it. FAILED must be 0 in road.txt.
    /// With "-skips" the film is left out by the key, with "-afterwards" too and they are beaten at once, to see how they are tied, with "-lingers" he tries to spoil it: he looks for the leader in the wood, walks round the cart, cuts and kicks and goes away and comes back; with "-past" he goes past without helping, with "-gallops" on horseback, with "-rides" he comes on horseback and helps, with "-beaten" he loses the fight and comes again, with "-left" he comes back to it on another day: each alone, they can run at the same time.
    /// With "-asplayed" no pictures and the pace of the screen: it measures the frames instead.
    /// "-roadcheck" without a folder begins some way before it, with the horse, for whoever wants to play it.
    /// </summary>
    [DefaultExecutionOrder(400)] // after the bodies and the camera
    public sealed class RoadWatch : MonoBehaviour, IPlayerIntentSource
    {
        private const float Step = 1f / 60f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private RoadTrap trap;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;

        private readonly StringBuilder _log = new StringBuilder();
        private string _folder;
        private int _failed, _errors, _shots;
        private bool _asPlayed;
        private readonly System.Collections.Generic.List<float> _frames = new System.Collections.Generic.List<float>(20000);

        private bool _wasSetUp, _standsAbout;

        private void Update()
        {
            float took = Time.unscaledDeltaTime * 1000f;
            if (_asPlayed) _frames.Add(took);
            if (Asked("-asplayed") && streamer.Ready && (took > 30f || trap.Ready != _wasSetUp)) _log.AppendLine($"       {Time.unscaledTime:0.0} s: {took:0} ms, {trap.Trap?.Stage} {trap.Snare_?.Shot}, set up {trap.Ready}, at {player.transform.position}");
            _wasSetUp = trap.Ready;
            // From the moment they are made: two under the cart, and no third one.
            if (trap.Trap == null || !trap.Trap.MayLift || trap.Band.Men[0] == null) return;
            for (int i = 0; i < 3; i++) if (trap.Band.Men[i] != null && trap.Band.Men[i].gameObject.activeInHierarchy && (i == 2 || trap.Band.Men[i].Body.Seated < 1f)) _standsAbout = true;
        }

        private void Measured()
        {
            float sum = 0f;
            int late = 0;
            foreach (float one in _frames) { sum += one; if (one > 25f) late++; }
            _frames.Sort();
            Check(sum / _frames.Count < 17.2f, $"{_frames.Count} frames, {sum / _frames.Count:0.0} ms on average, 99 of 100 under {_frames[(int)(_frames.Count * .99f)]:0.0}, longest {_frames[_frames.Count - 1]:0.0}, {late} late");
        }
        private PlayerIntent _next;
        private Combatant _self;
        private SwordAnimator _body;
        private Animator _bones;

        public PlayerIntent Read() => _next;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-roadcheck");
            if (at < 0) { enabled = false; return; }
            (Vector3 from, Quaternion way) = RoadTrap.Before(Asked("-asplayed") || at + 1 >= args.Length || args[at + 1].StartsWith("-") ? 178f : 48f);
            player.transform.SetPositionAndRotation(from + Vector3.up * 40f, way);
            FindFirstObjectByType<GameSession>().WakeAt(from + Vector3.up * 40f, way); // it has looked already where he stands
            if (at + 1 >= args.Length || args[at + 1].StartsWith("-")) { StartCoroutine(HasHorse(174f, 2.2f)); return; }
            _folder = args[at + 1];
            Directory.CreateDirectory(_folder);
            Application.logMessageReceived += (message, stack, type) => { if (type != LogType.Log && type != LogType.Warning && ++_errors < 10) _log.AppendLine(message + "\n" + stack); if (type == LogType.Exception && !IsInvoking(nameof(End))) Invoke(nameof(End), 4f); }; // nobody waits for what is broken
            StartCoroutine(Watch());
        }

        private static bool Asked(string part) => Array.IndexOf(Environment.GetCommandLineArgs(), part) >= 0;

        private void Check(bool right, string what)
        {
            if (!right) _failed++;
            _log.AppendLine($"{(right ? "ok    " : "FAILED")} {what}");
        }

        private IEnumerator Watch()
        {
            float began = Time.realtimeSinceStartup;
            if (Asked("-asplayed"))
            {
                // From so far that it is not there yet, as in the game.
                while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
                _self = player.GetComponent<Combatant>();
                player.UseInput(this);
                hud.FadeIn();
                yield return new WaitForSeconds(4f);
                _log.AppendLine("       he runs");
                yield return Walks(true, () => trap.Ready, 25f);
                yield return Walks(true, () => false, 3f);
            }
            while ((!streamer.Ready || !player.isActiveAndEnabled || !trap.Ready) && Time.realtimeSinceStartup - began < 40f) yield return null;
            Check(trap.Ready, $"the cart lies there (land {streamer.Ready}, player {player.isActiveAndEnabled} at {player.transform.position}, {trap.State})");
            if (!trap.Ready) { End(); yield break; }
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _bones = player.GetComponentInChildren<Animator>();
            player.UseInput(this);
            hud.FadeIn();
            _asPlayed = Asked("-asplayed");
            if (!_asPlayed) { Time.captureDeltaTime = Step; QualitySettings.vSyncCount = 0; }
            yield return Pass(1f);
            Check(!trap.Band.Men[2].gameObject.activeInHierarchy && Bow.All.Count == 0 || Asked("-left"), "the leader is not there");
            if (Asked("-lingers")) yield return Lingers();
            else if (Asked("-gallops")) yield return Gallops();
            else if (Asked("-rides")) yield return Rides();
            else if (Asked("-past")) yield return GoesPast();
            else if (Asked("-beaten")) yield return Beaten();
            else if (Asked("-left")) yield return ComesBack();
            else
            {
                yield return Arrives();
                bool after = Asked("-afterwards"), skips = after || Asked("-skips");
                yield return Lifts(skips);
                yield return Talks(skips);
                yield return Fights(after ? .5f : 6f);
                if (after) yield return Afterwards();
            }
            End();
        }

        // ------------------------------------------------ he helps
        private IEnumerator Arrives()
        {
            CartSnare.Cast cast = trap.Cast;
            Put(RoadTrap.Before(22f).At, cast.Place);
            string heard = "";
            for (float t = 0f; t < 2f; t += Step) { if (hud.Speech.Length > 0) heard = hud.Speech; yield return null; }
            Check(heard.Length > 0, "he calls: " + heard);
            Shoot("arrives_far");
            Put(RoadTrap.Before(8f).At, cast.Place);
            yield return Pass(1.5f);
            Shoot("arrives");
            Snap("the_place", cast.At(-4.5f, -6.5f, 3.2f), cast.At(0f, -.6f, .3f), 50f);
            Snap("under_it", cast.At(-1.6f, -3.6f, .9f), cast.At(-.6f, -1.3f, .3f), 45f);
            Snap("the_wheel", cast.At(3.6f, -3.8f, 1.7f), cast.At(1.9f, -1.9f, .1f), 45f);
            Check(!Seen(trap.Band.Men[0]), "nothing of the younger one can be seen from where Ren stands");
            Put(cast.At(.2f, -CartSnare.StandsAt - .5f), cast.Place);
            yield return Pass(.6f);
            Check(talk.Aside.Contains("Lift"), "offered: " + talk.Aside);
            Shoot("offered");
        }

        /// <summary>From the eye of the picture to his head and chest nothing is in between.</summary>
        private static bool Seen(Bandit one)
        {
            var bones = one.GetComponentInChildren<Animator>();
            Vector3 head = bones.GetBoneTransform(HumanBodyBones.Head).position, eye = Camera.main.transform.position;
            return !Physics.Linecast(eye, head, Layers.Scenery, QueryTriggerInteraction.Ignore);
        }

        private IEnumerator Lifts(bool skips)
        {
            _next.Talk = true; yield return null; _next = default;
            yield return null;
            CartSnare snare = trap.Snare_;
            Check(snare != null && player.Labours, "he goes to lift it");
            if (snare == null) yield break;
            Check(snare.Hides, "there is a tree for the leader");
            bool hidden = true, stepped = false;
            float cutBefore = 0f, cutPace = 0f;
            snare.Arrow.Sticks += at => _log.AppendLine($"       the half sticks at {at - trap.Cast.Place}");
            float hands = 0f, cheek = 9f, room = 9f, edge = 9f, grazed = -1f, met = -1f;
            Vector3 roomAt = Vector3.zero;
            bool planted = true;
            snare.Arrow.Splits += () => { met = snare.Arrow.Flown; edge = Vector3.Distance(snare.Arrow.Meets, Near(_body.BladeBase, _body.BladeTip, snare.Arrow.Meets)); };
            snare.Arrow.Grazes += () => grazed = snare.Arrow.Flown;
            string shot = "";
            int frame = 0;
            for (float t = 0f; !snare.IsOver && t < 40f; t += Step, frame++)
            {
                if (skips && snare.Shot == "come out") _next.HoldsTalk = true;
                bool cut = snare.Shot != shot;
                shot = snare.Shot;
                int every = shot == "split" ? 5 : shot == "turns" ? 4 : shot == "loosed" || shot == "flies" ? 6 : 24;
                if (!skips && (cut || frame % every == 0) && shot.Length > 0) Shoot("film_" + shot.Replace(' ', '_'));
                if (snare.Clock > Snare.Moves && (shot == "strains" || shot == "come out" || shot == "surrounded"))
                    foreach (int side in new[] { -1, 1 })
                        hands = Mathf.Max(hands, Vector3.Distance(_bones.GetBoneTransform(side < 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal).position, trap.Cast.Cart.TransformPoint(new Vector3(side * CartSnare.Grip, 0f, -CartSnare.Edge))));
                if (met >= 0f && snare.Arrow.Flown < Snare.Flies + .12f)
                {
                    Transform head = _bones.GetBoneTransform(HumanBodyBones.Head);
                    cheek = Mathf.Min(cheek, snare.Arrow.Off(1, SplitArrow.Cheek(head, _self.transform)));
                    // The ring of sword, hand, arm and shoulder: its middle.
                    roomAt = (_body.RightFist + _bones.GetBoneTransform(HumanBodyBones.RightUpperArm).position + head.position + _body.BladeBase + _body.Sword.forward * .35f) / 4f;
                    room = Mathf.Min(room, snare.Arrow.Off(0, roomAt));
                }
                if (shot == "surrounded" && Mathf.Abs(snare.Clock - Snare.Draws) < .02f)
                    foreach (int i in new[] { 0, 1 }) planted &= Vector3.Distance(trap.Band.Men[i].transform.position, _self.transform.position) < 3.2f && Vector3.Dot(trap.Band.Men[i].transform.position - _self.transform.position, _self.transform.forward) < .5f;
                if (shot == "surrounded" && trap.Band.Men[2].gameObject.activeSelf) hidden &= !Seen(trap.Band.Men[2]);
                if (shot == "steps out" && Seen(trap.Band.Men[2])) stepped = true;
                Vector3 tip = _body.BladeTip;
                if (snare.Arrow.Flown > Snare.Flies - .02f && met < 0f && Time.deltaTime > 0f && cutBefore > 0f) cutPace = Vector3.Distance(tip, _tipWas) / Time.deltaTime;
                (_tipWas, cutBefore) = (tip, 1f);
                yield return null;
            }
            _next = default;
            Check(snare.IsOver, "the film is over");
            if (!skips)
            {
                Check(hands < .13f, $"both hands are at the edge while it is lifted: {hands * 100f:0} cm");
                Check(hidden && stepped, $"the leader is hidden ({hidden}) until he steps out ({stepped})");
                Check(cutPace > 1.5f, $"the point of the sword goes {cutPace:0.0} m/s when it meets the arrow");
                Check(planted, "both stand near him, beside and behind him");
                Check(met > 0f && edge < .03f, $"the arrow meets the blade after {met:0.00} s, {edge * 100f:0.0} cm from it");
                Check(_self.BladeReady, "the sword is drawn");
                Check(cheek < .035f, $"the left half passes {cheek * 100f:0.0} cm from the cheek");
                Check(room < .16f, $"the right half goes through between sword, arm and shoulder, {room * 100f:0.0} cm from the middle");
                Check(grazed > met, "the cheek is cut after it is split");
            }
            Check(trap.IsCut, "his cheek is cut");
            yield return null;
            Transform face = _bones.GetBoneTransform(HumanBodyBones.Head);
            Snap("cheek", face.position + _self.transform.rotation * new Vector3(-.42f, .02f, .42f), face.position + Vector3.up * .03f, 32f);
            Snap("where_they_stand", trap.Cast.At(3.5f, -7.5f, 4.2f), trap.Cast.At(-.4f, -2.4f, .5f), 58f);
            Check(Mathf.Abs(Camera.main.nearClipPlane - .06f) > .001f && Camera.main.nearClipPlane > .06f, $"the camera is as before ({Camera.main.nearClipPlane:0.00})");
        }

        private Vector3 _tipWas;
        private static Vector3 Near(Vector3 a, Vector3 b, Vector3 p) => a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);

        private IEnumerator Talks(bool skips, int wanted = 6)
        {
            Check(trap.Trap.Stage == TrapStage.Talks, "the leader begins to talk");
            string line = "";
            int lines = 0;
            bool both = false;
            for (float t = 0f; trap.Trap.Stage == TrapStage.Talks && t < 60f; t += Step)
            {
                if (hud.Speech != line && hud.Speech.Length > 0)
                {
                    line = hud.Speech;
                    lines++;
                    yield return Pass(1.1f);
                    t += 1.1f;
                    if (wanted == 6) Check(_self.SwordDrawn, "the sword stays in his hand: " + line);
                    if (line == RoadWords.No) { both = Vector3.Distance(_body.LeftFist, _body.RightFist) < .32f; Snap("both_hands", _self.transform.position + _self.transform.rotation * new Vector3(-1.1f, 1.4f, 1.9f), _self.transform.position + Vector3.up * 1.15f, 45f); }
                    Shoot("talk_" + lines);
                    if (!skips) { _next.Talk = true; yield return null; _next = default; }
                }
                if (skips && lines > 0) _next.HoldsTalk = true;
                yield return null;
            }
            _next = default;
            if (!skips) { Check(lines == wanted, $"{lines} lines"); Check(both, "when he says no both hands are at the handle"); }
            Check(trap.Trap.Stage == TrapStage.Fights, "then they fight");
        }

        // ------------------------------------------------ the fight and what follows
        private IEnumerator Fights(float each)
        {
            yield return Pass(2.5f);
            Shoot("fight");
            Bandit[] men = { trap.Band.Men[0], trap.Band.Men[1], trap.Band.Men[2] };
            Check(_self.Target != null && men[0].Self.Target == _self && men[1].Self.Target == _self, "both small ones attack");
            Check(trap.Band.Band.Leader == LeaderOrder.Watches, "the leader watches");
            var bot = new DuelBot(player, 5);
            for (int i = 0; i < 3; i++)
            {
                for (float t = 0f; t < each; t += Step)
                {
                    _self.Fighter.Health.Restore(200f);
                    _next = _self.Target != null ? bot.Fight() : default;
                    yield return null;
                }
                Shoot("fight_" + i);
                Combatant man = men[i].Self;
                for (int k = 0; k < 60 && !man.Fighter.IsOut; k++) man.Fighter.Pierce(12f, BodyZone.Torso);
                _next = default;
                for (float t = 0f; t < 1.2f; t += Step) { _self.Fighter.Health.Restore(200f); yield return null; }
                LeaderOrder wanted = i == 0 ? LeaderOrder.Shoots : i == 1 ? LeaderOrder.PutsBowAway : LeaderOrder.Out, is_ = trap.Band.Band.Leader;
                Check(is_ == wanted || i == 1 && is_ == LeaderOrder.Fights, $"{i + 1} out: the leader {is_}");
            }
            yield return Pass(4f);
            Check(trap.Trap.Stage == TrapStage.Over, "it is over");
        }

        private IEnumerator Offered(string what)
        {
            for (float t = 0f; !talk.Aside.Contains(what) && t < 5f; t += Step) yield return null;
            if (!talk.Aside.Contains(what)) _log.AppendLine($"       no '{what}': target {_self.Target}, works {player.Works}, labours {player.Labours}, picks up {player.PicksUp}, over {trap.Band.IsOver}, bow lies {trap.Band.Bow.Lies} {Vector3.Distance(trap.Band.Bow.Place, _self.transform.position):0.0} m, men {string.Join(" ", Array.ConvertAll(trap.Band.Men, m => $"{m.Lies}/{m.Sits}/{m.Self.Fighter.State} {Vector3.Distance(m.Place, _self.transform.position):0.0}"))}, he stands at {_self.transform.position - trap.Cast.Place}");
        }

        private IEnumerator Afterwards()
        {
            foreach (int i in new[] { 2, 0, 1 }) // the leader first: his bow lies under him
            {
                Bandit one = trap.Band.Men[i];
                if (i == 1 && Asked("-behind")) { one.WasLeft(Fate.Lies, false, RoadTrap.Feet(trap.Cast.At(-1.3f, .9f)), trap.Cast.Looks(90f) * Vector3.forward); yield return Pass(.5f); } // between the cart and the bales, where no way leads out with him
                Put(one.Place + Vector3.right * .7f, one.Place);
                yield return Offered("Tie him");
                Check(talk.Aside.Contains("Tie him to the cart"), $"{one.name}: {talk.Aside}");
                player.AskToTalk();
                yield return null;
                Check(player.Labours, "Ren drags him");
                Vector3 seat = one.SeatAt + one.SeatWay * Vector3.forward * .75f;
                float spent = 0f;
                for (; !one.Tied && spent < 60f; spent += Step)
                {
                    Vector3 to = Vector3.ProjectOnPlane(seat - _self.transform.position, Vector3.up), seen = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
                    _next = default;
                    if (spent > 20f && spent < 20f + Step) { _log.AppendLine($"       20 s: labours {player.Labours}, works {player.Works}, sits {one.Sits}, at {_self.transform.position - seat}, sheathed {_body.Sheathed}, target {_self.Target}"); Snap("stuck", trap.Cast.At(.5f, -5.5f, 2.6f), trap.Cast.At(.5f, -1.6f, .4f), 50f); }
                    if (player.Labours) _next.Move = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(to, Vector3.Cross(Vector3.up, seen)), Vector3.Dot(to, seen)) * 2f, 1f);
                    yield return null;
                }
                _next = default;
                Check(one.Tied, $"{one.name} is tied after {spent:0} s");
                Vector3 ahead = one.SeatWay * Vector3.forward;
                Snap($"{one.name}_tied", one.SeatAt + ahead * 2.1f + Vector3.Cross(Vector3.up, ahead) * .9f + Vector3.up * 1.2f, one.SeatAt + Vector3.up * .5f, 45f);
                yield return Offered("Search");
                Check(talk.Aside.Contains("Search"), "then: " + talk.Aside);
                if (i == 1) continue;
                player.AskToTalk();
                yield return Pass(5f);
                Check(one.Searched, $"{one.name} is searched");
                if (i != 2) continue;
                Put(trap.Band.Bow.Place + Vector3.right * .6f, trap.Band.Bow.Place);
                yield return Offered("Take the bow");
                player.AskToTalk();
                yield return Pass(5f);
                Check(trap.Band.BowTaken, "he takes the bow");
                yield return null;
                yield return null;
                Check(trap.Band.Bow.transform.parent == null && trap.Band.Bow.gameObject.scene == player.gameObject.scene, "the bow is his and does not fall asleep with the place");
            }
            Snap("tied", trap.Cast.At(-3.2f, -6f, 2.4f), trap.Cast.At(-.2f, -1f, .4f), 50f);
            string kept = trap.Trap.Kept;
            _log.AppendLine("       kept: " + kept);
            CartTrap again = CartTrap.From(kept);
            Check(again.Stage == TrapStage.Over && again.FateOf(0) == Fate.Tied && again.IsSearched(0) && !again.IsSearched(1), "and it is remembered");
        }

        // ------------------------------------------------ he does not help
        /// <summary>Everything that could spring it too soon, or spoil it.</summary>
        private IEnumerator Lingers()
        {
            Bandit young = trap.Band.Men[0], old = trap.Band.Men[1];
            float health = old.Self.Fighter.Health.Current + young.Self.Fighter.Health.Current;
            int tried = 0;
            bool found = false, drew = false;
            foreach (float far in new[] { 21f, 14f, 9f, 5f, 2.6f })
                for (int i = 0; i < 10; i++)
                {
                    Vector3 at = trap.Cast.Place + Quaternion.Euler(0f, i * 36f + far * 7f, 0f) * Vector3.forward * far;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(RoadTrap.Feet(at), out UnityEngine.AI.NavMeshHit free, 2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    Put(free.position, trap.Cast.Place);
                    tried++;
                    for (int k = 0; k < 24; k++)
                    {
                        _next = new PlayerIntent { Move = Vector2.up, ToggleSword = k == 0 && !_self.SwordDrawn, Thrust = k == 12, Kick = k == 18 };
                        yield return null;
                        foreach (Combatant one in Combatant.All) found |= one.IsEnemyOf(_self) && one.DistanceTo(_self) < 60f;
                        drew |= far < 6f && _body.Sword != null && _self.BladeReady && k > 20 && Vector3.Distance(_self.transform.position, trap.Cast.Place) < 4f && _self.SwordDrawn;
                    }
                    _next = default;
                }
            Check(tried > 35, $"he looked from {tried} places");
            Check(!found, "nobody to fight was found anywhere");
            Check(!drew, "beside the cart the sword stays in its scabbard");
            Shoot("lingers");
            yield return Pass(20f);
            Check(trap.Trap.Stage == TrapStage.Waits && !trap.Trap.Sprung, "nobody has come out");
            Check(Mathf.Abs(old.Self.Fighter.Health.Current + young.Self.Fighter.Health.Current - health) < .01f, "nobody is hurt");
            Put(RoadTrap.Before(75f).At, RoadTrap.Before(60f).At);
            yield return Pass(1f);
            Put(RoadTrap.Before(-20f).At, trap.Cast.Place);
            yield return Pass(1f);
            Put(RoadTrap.Before(14f).At, trap.Cast.Place);
            _next.ToggleSword = true; yield return null; _next = default;
            yield return Pass(2f);
            Check(_self.SwordDrawn, "some way off he may draw");
            Check(trap.Trap.MayLift, "he went away and came back: it still waits");
            Put(trap.Cast.At(.2f, -CartSnare.StandsAt - .5f), trap.Cast.Place);
            yield return Pass(1f);
            Check(talk.Aside.Contains("Lift") && !_self.SwordDrawn, "and he can help: " + talk.Aside);
            yield return Lifts(true);
        }

        private IEnumerator GoesPast()
        {
            Put(RoadTrap.Before(14f).At, RoadTrap.Before(0f).At);
            yield return Pass(.5f);
            string called = "";
            yield return Walks(true, () => { if (hud.Speech.StartsWith("Wait")) called = hud.Speech; return trap.Trap.Sprung; }, 20f);
            Check(called.Length > 0, "he calls after him: " + called);
            yield return Stopped(false);
        }

        /// <summary>The film on the road, the talk and the beginning of the fight.</summary>
        private IEnumerator Stopped(bool rides)
        {
            Check(trap.Trap.Sprung && trap.Block != null, $"they do not let him go, {Vector3.Distance(_self.transform.position, trap.Cast.Place):0} m past the cart");
            RoadBlock film = trap.Block;
            if (film == null) yield break;
            Check(film.Hides, "there is a tree for the leader");
            bool seen = !Physics.Linecast(_self.transform.position + Vector3.up * 1.5f, film.Tree.Behind + Vector3.up * 1.3f, Layers.Scenery, QueryTriggerInteraction.Ignore);
            Check(!seen, "from where Ren is he is hidden by it");
            int frame = 0;
            string shot = "";
            for (float t = 0f; !film.IsOver && t < 25f; t += Step, frame++)
            {
                if (shot != film.Shot || frame % 24 == 0) Shoot("stop_" + film.Shot.Replace(' ', '_'));
                shot = film.Shot;
                yield return null;
            }
            Check(film.IsOver, "the film is over");
            Bandit[] men = trap.Band.Men;
            Vector3 him = _self.transform.position, ahead = _self.transform.forward;
            float far = Vector3.Distance(men[2].transform.position, him);
            Check(Mathf.Abs(far - CartSnare.TalksAt) < 1.2f && Vector3.Dot(men[2].transform.position - him, ahead) > 6f, $"the leader stands {far:0.0} m before him");
            foreach (int i in new[] { 0, 1 }) Check(Vector3.Distance(men[i].transform.position, him) < 3.6f && Vector3.Dot(men[i].transform.position - him, ahead) < -.8f, $"{men[i].name} stands {Vector3.Distance(men[i].transform.position, him):0.0} m behind him");
            Snap("they_close_it", him - ahead * 7f + Vector3.up * 3.6f + _self.transform.right * 3f, him + ahead * 2f, 58f);
            if (rides) Check(!player.Rides && !player.Labours && Vector3.Distance(Steed.Here.transform.position, him) > 4f, $"he is off the horse, which stands {Vector3.Distance(Steed.Here.transform.position, him):0} m away");
            yield return Talks(false, 5);
            yield return Pass(1.5f);
            Shoot("past_fight");
            Check(!trap.IsCut, "his cheek is whole");
            yield return Fights(.5f);
        }

        // ------------------------------------------------ with the horse
        private IEnumerator HasHorse(float before, float aside)
        {
            while (!streamer.Ready || !player.isActiveAndEnabled) yield return null;
            yield return null;
            if (FindFirstObjectByType<Steed>(FindObjectsInactive.Include) == null) yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Region_Vale", UnityEngine.SceneManagement.LoadSceneMode.Additive); // it is still at the camp
            (Vector3 at, Quaternion way) = RoadTrap.Before(before);
            FindFirstObjectByType<Horsemanship>().HasHorse(RoadTrap.Feet(at + way * Vector3.right * aside), way.eulerAngles.y);
        }

        private IEnumerator Mounts(float before)
        {
            yield return HasHorse(before, 0f);
            Transform horse = Steed.Here.transform;
            Put(horse.TransformPoint(new Vector3(-1f, 0f, 0f)), horse.position);
            yield return Pass(.5f);
            player.AskToTalk();
            Horsemanship rider = FindFirstObjectByType<Horsemanship>();
            for (float t = 0f; t < 12f && !(rider.Riding != null && rider.Riding.InSaddle); t += Step) yield return null;
            Check(rider.Riding != null && rider.Riding.InSaddle, "he sits on the horse");
        }

        /// <summary>On horseback along the road, on the free half of it.</summary>
        private IEnumerator RidesAlong(bool runs, Func<bool> until, float most)
        {
            for (float t = 0f; t < most && !until(); t += Step)
            {
                Transform horse = Steed.Here.transform;
                CedarRoad.Distance(horse.position.x, horse.position.z, out float along);
                (float x, float z) = CedarRoad.At(along + 9f);
                (float nx, float nz) = CedarRoad.At(along + 10f);
                Vector3 way = new Vector3(nx - x, 0f, nz - z).normalized, to = new Vector3(x, 0f, z) - Vector3.Cross(Vector3.up, way) * 1.6f - horse.position;
                _next = new PlayerIntent { Run = runs, Move = new Vector2(Mathf.Clamp(Vector3.SignedAngle(horse.forward, Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up) / 14f, -1f, 1f), 1f) };
                yield return null;
            }
            _next = default;
        }

        private IEnumerator Gallops()
        {
            yield return Mounts(62f);
            float fastest = 0f;
            yield return RidesAlong(true, () => { fastest = Mathf.Max(fastest, Steed.Here.Motor.Speed); return trap.Trap.Sprung; }, 40f);
            _log.AppendLine($"       at {Steed.Here.Motor.Speed:0.0} m/s, fastest {fastest:0.0}");
            yield return Stopped(true);
        }

        private IEnumerator Rides()
        {
            yield return Mounts(45f);
            yield return RidesAlong(false, () => Vector3.Distance(_self.transform.position, trap.Cast.Place) < 9f, 40f);
            Shoot("rides_there");
            Check(trap.Trap.MayLift && player.Rides, "he comes on horseback");
            _next.Talk = true; yield return null; _next = default;
            for (float t = 0f; t < 10f && player.Labours; t += Step) yield return null;
            yield return Pass(.5f);
            Check(!player.Rides && !player.Labours, "he gets off");
            Vector3 stand = trap.Cast.At(0f, -CartSnare.StandsAt - .3f);
            Steed.Here.Place(RoadTrap.Feet(trap.Cast.At(-1.3f, -CartSnare.StandsAt - 1.9f)), trap.Cast.Looks(90f).eulerAngles.y);
            Put(stand, trap.Cast.Place);
            yield return Pass(.6f);
            Check(talk.Aside.Contains("Lift"), "beside the horse too it is the cart that is offered: " + talk.Aside);
            yield return Lifts(false);
            Check(Vector3.Distance(Steed.Here.transform.position, _self.transform.position) > 6f, "the horse is out of the way");
        }

        private IEnumerator Beaten()
        {
            yield return Arrives();
            yield return Lifts(true);
            yield return Talks(true);
            yield return Pass(1.5f);
            for (int i = 0; i < 60 && !_self.Fighter.IsDead; i++) _self.Fighter.Pierce(30f, BodyZone.Torso);
            Check(_self.Fighter.IsDead, "Ren is beaten");
            for (float t = 0f; _self.Fighter.IsDead && t < 25f; t += Step) yield return null;
            yield return Pass(2f);
            float far = Vector3.Distance(_self.transform.position, trap.Cast.Place);
            Check(!_self.Fighter.IsDead && far > 15f && far < 45f, $"he wakes up on the road, {far:0} m before the cart");
            Shoot("wakes");
            Check(trap.Trap.Stage == TrapStage.Waits && !trap.Trap.MayLift, "nobody hides again");
            foreach (Bandit one in trap.Band.Men) Check(one.Body.Seated <= 0f && !one.Self.Fighter.IsOut, $"{one.name} stands there");
            Snap("they_stand", trap.Cast.At(3.5f, -7.5f, 3.2f), trap.Cast.At(-.4f, -2.4f, .5f), 58f);
            yield return Walks(false, () => _self.Target != null, 25f);
            Check(_self.Target != null, "they attack when he comes");
            yield return Fights(.5f);
        }

        private IEnumerator ComesBack()
        {
            Put(RoadTrap.Before(9f).At, trap.Cast.Place);
            yield return Pass(2.5f);
            Shoot("left");
            Bandit[] men = trap.Band.Men;
            Snap("as_they_were_left", trap.Cast.At(-3.2f, -7f, 3f), trap.Cast.At(-.2f, -1.6f, .3f), 60f);
            Check(men[0].Tied && men[0].Sits && men[0].Searched, "one sits tied at the cart");
            Check(men[1].Lies && men[1].Self.Fighter.IsBeaten && !men[1].Tied, "one lies there");
            Check(men[2].Self.Fighter.IsDead, "the leader is dead");
            Check(trap.Band.Pack.Coins == 60 && trap.Band.BowTaken, $"he still has {trap.Band.Pack.Coins} coins and the bow");
            Check(trap.IsCut && _self.Target == null, "his cheek is cut, and nobody attacks");
            Check(trap.Trap.Kept == "TlD:60:1:12", "it is kept as it was: " + trap.Trap.Kept);
        }

        /// <summary>Along the road.</summary>
        private IEnumerator Walks(bool runs, Func<bool> until, float most)
        {
            for (float t = 0f; t < most && !until(); t += Step)
            {
                Vector3 me = _self.transform.position;
                CedarRoad.Distance(me.x, me.z, out float along);
                (float x, float z) = CedarRoad.At(along + 4f);
                Vector3 to = Vector3.ProjectOnPlane(new Vector3(x - me.x, 0f, z - me.z), Vector3.up).normalized, right = Vector3.Cross(Vector3.up, to);
                to = (to - right * (runs ? .30f : 0f)).normalized; // the free half of the road
                Vector3 seen = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
                _next = new PlayerIntent { Run = runs, Move = new Vector2(Vector3.Dot(to, Vector3.Cross(Vector3.up, seen)), Vector3.Dot(to, seen)) };
                yield return null;
            }
            _next = default;
        }

        // ------------------------------------------------ tools
        private void Snap(string name, Vector3 eye, Vector3 at, float angle)
        {
            if (_asPlayed) return;
            Camera view = Camera.main;
            (Vector3 place, Quaternion turn, float field) = (view.transform.position, view.transform.rotation, view.fieldOfView);
            if (Physics.Raycast(eye + Vector3.up * 6f, Vector3.down, out RaycastHit ground, 12f, Layers.Scenery, QueryTriggerInteraction.Ignore)) eye.y = Mathf.Max(eye.y - trap.Cast.Place.y, .3f) + trap.Cast.Place.y;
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

        private static IEnumerator Pass(float seconds) { for (float t = 0f; t < seconds; t += Step) yield return null; }

        private void Put(Vector3 at, Vector3 looksAt)
        {
            if (Physics.Raycast(at + Vector3.up * (at.y < 1f ? 95f : 2f), Vector3.down, out RaycastHit hit, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore)) at = hit.point;
            Quaternion way = Quaternion.LookRotation(Vector3.ProjectOnPlane(looksAt - at, Vector3.up));
            _self.Motor.Teleport(at + Vector3.up * .04f, way);
            cameraRig.LookAlong(way.eulerAngles.y);
        }

        private void Shoot(string name) { if (!_asPlayed) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:000}_{name}.png")); }

        private void End()
        {
            Check(!_standsAbout, "nobody was seen standing there before he helped or went on");
            if (_asPlayed && _frames.Count > 0) Measured();
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "road.txt"), _log.ToString());
            Application.Quit();
        }
    }
}
