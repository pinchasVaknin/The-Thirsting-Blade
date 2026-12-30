using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>"-banditcheck folder": fights the band at the overturned cart (<see cref="RoadTrap"/>) without the film before it, ties two, kills one, robs them, and photographs it. FAILED must be 0 in bandits.txt.</summary>
    public sealed class BanditWatch : MonoBehaviour, IPlayerIntentSource
    {
        private const float Step = 1f / 60f, LongestFight = 130f;

        [SerializeField] private PlayerController player;
        [SerializeField] private Ambush ambush;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;

        private readonly StringBuilder _log = new StringBuilder();
        private readonly List<string> _orders = new List<string>();
        private readonly HashSet<string> _seen = new HashSet<string>();
        private readonly SortedDictionary<string, int> _blows = new SortedDictionary<string, int>();
        private string _folder;
        private int _failed, _errors, _shots, _arrows, _turned, _hits, _comrades, _friendly, _kicks, _kicked, _fell;
        private readonly List<float> _slow = new List<float>();
        private Arrow _slowed;
        private bool _slowedHit;
        private float _slowest = 1f;
        private PlayerIntent _next;
        private Combatant _self;
        private CameraRig _rig;
        private SwordAnimator _body;

        public PlayerIntent Read() => _next;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-banditcheck");
            if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
            _folder = args[at + 1];
            (Vector3 from, Quaternion way) = RoadTrap.Before(48f);
            player.transform.SetPositionAndRotation(from + Vector3.up * 40f, way);
            FindFirstObjectByType<GameSession>().WakeAt(from + Vector3.up * 40f, way); // it has looked already where he stands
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
            var trap = FindFirstObjectByType<RoadTrap>();
            while (!trap.Ready && Time.realtimeSinceStartup - began < 40f) yield return null;
            if (!trap.Ready) { Check(false, "they are there"); End(); yield break; }
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _rig = FindFirstObjectByType<CameraRig>();
            player.UseInput(this);
            Time.captureDeltaTime = Step;
            QualitySettings.vSyncCount = 0;
            ambush.Band.Ordered += order => { _orders.Add(order.ToString()); _log.AppendLine($"       {Time.time:0.0} leader: {order}"); };
            FindFirstObjectByType<GameSession>().WokeUp += () => { _orders.Clear(); _log.AppendLine($"       {Time.time:0.0} Ren was killed: it begins again"); };
            Kicker.Landed += (who, into) => { if (into == null) _kicked++; else _fell++; };
            Arrow.Slowed += (one, aside) => { _slow.Add(Time.time); _slowed = one; _slowedHit = false; _log.AppendLine($"       {Time.time:0.0} time runs slowly for an arrow, {aside:0} degrees aside of where he looks"); if (aside > LastMoment.Sees) Check(false, "only for an arrow he sees"); };
            Arrow.Ended += (who, aside) => { if (who == _self) _log.AppendLine($"       {Time.time:0.0} an arrow {(aside ? "is turned aside" : "hits him")}, {Vector3.Angle(_self.transform.forward, Vector3.ProjectOnPlane(ambush.Men[2].transform.position - _self.transform.position, Vector3.up)):0} degrees aside, {(_slowed != null ? "slowly" : "no slow moment")}"); if (_slowed != null && !_slowed.Flies) { _slowedHit = who == _self && !aside; _slowed = null; } _arrows++; if (who == _self) { if (aside) _turned++; else _hits++; } else if (who != null) _comrades++; };
            Combatant.BladeContact += (from, to, outcome, point) => { string blow = $"{(from == _self ? "Ren" : "they")} {outcome}"; _blows.TryGetValue(blow, out int n); _blows[blow] = n + 1; if (from.Definition.faction == Faction.Bandit && to.Definition.faction == Faction.Bandit) _friendly++; };
            hud.FadeIn();
            Put(RoadTrap.Feet(RoadTrap.Before(15f).At), trap.Cast.Place);
            trap.StandReady();
            yield return Pass(2f);
            Check(Vector3.Distance(_self.transform.position, RoadTrap.Feet(_self.transform.position)) < .3f, "he stands on the road");
            Shoot("before");
            bool only = Array.IndexOf(Environment.GetCommandLineArgs(), "-fight") >= 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-afterwards") >= 0)
            {
                // Two halves can be watched at the same time: here the three are beaten at once.
                foreach (Bandit one in ambush.Men) { one.Attack(_self); yield return Pass(.8f); while (!one.Self.Fighter.IsOut) one.Self.Fighter.Pierce(20f, BodyZone.Torso); }
                yield return Settled();
                yield return After();
                End();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-turning") >= 0)
            {
                yield return SwingsBetweenTwo();
                End();
                yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-arrows") >= 0)
            {
                yield return UnderArrows();
                End();
                yield break;
            }
            yield return Fight();
            Paused();
            Check(ambush.Band.IsOver, "the band is beaten");
            Check(string.Join(" ", _orders) == "Shoots PutsBowAway Fights Out", "orders of the leader: " + string.Join(" ", _orders));
            _log.AppendLine($"       arrows {_arrows}, turned aside {_turned}, hit him {_hits}, hit comrades {_comrades}; swords in comrades {_friendly}");
            yield return Settled();
            if (!only) yield return After();
            End();
        }

        /// <summary>Two attack him while the mouse goes wildly from side to side: he must not turn with it.</summary>
        private IEnumerator SwingsBetweenTwo()
        {
            for (int i = 0; i < 3; i++) ambush.Men[i].Attack(_self);
            for (float t = 0f; t < 20f && !(ambush.Men[0].Self.DistanceTo(_self) < 3.5f && ambush.Men[1].Self.DistanceTo(_self) < 3.5f); t += Step) { _self.Fighter.Health.Restore(200f); yield return null; }
            foreach (bool grip in new[] { false, true })
            {
                Combatant faces = _self.Target;
                int turns = 0, wrong = 0;
                float turned = 0f, spun = 0f, yaw = _self.transform.eulerAngles.y, other = 0f, own = 0f;
                for (float t = 0f; t < 15f; t += Step)
                {
                    _self.Fighter.Health.Restore(200f);
                    _self.Fighter.Stamina.Restore(200f);
                    foreach (Bandit one in ambush.Men) one.Self.Fighter.Health.Restore(200f);
                    _next = default;
                    _next.Look = new Vector2(Mathf.Sin(t * 9f) * 2.4f, Mathf.Cos(t * 5f) * .5f);
                    _next.Grip = grip && t % .5f < .3f;
                    (own, other) = (faces != null ? _self.DistanceTo(faces) : 99f, 99f);
                    foreach (Bandit one in ambush.Men) if (one.Self != faces && !one.Self.Fighter.IsOut) other = Mathf.Min(other, one.Self.DistanceTo(_self));
                    yield return null;
                    float now = _self.transform.eulerAngles.y, by = Mathf.DeltaAngle(yaw, now);
                    (yaw, turned, spun) = (now, turned + Mathf.Abs(by), spun + by);
                    if (_self.Target == faces) continue;
                    turns++;
                    if (faces != null && !faces.Fighter.IsOut && other > own - 1f) wrong++;
                    faces = _self.Target;
                }
                Check(wrong == 0, $"{(grip ? "cutting" : "guarding")}, the mouse going from side to side: he turned to another {turns} times, {wrong} without that one being nearer");
                Check(Mathf.Abs(spun) < 360f, $"in 15 s he turned {turned:0} degrees, {Mathf.Abs(spun):0} of it one way round");
                Shoot(grip ? "two_cutting" : "two_guarding");
            }
            _next = default;
        }

        /// <summary>One is out, the leader has the bow. The sword rests in the middle, is held aside, or is carried into the way of every arrow.</summary>
        private IEnumerator UnderArrows()
        {
            for (int i = 0; i < 3; i++) ambush.Men[i].Attack(_self);
            while (!ambush.Men[0].Self.Fighter.IsOut) ambush.Men[0].Self.Fighter.Pierce(20f, BodyZone.Torso);
            ambush.Men[1].gameObject.SetActive(false); // nobody else is there to disturb
            yield return Pass(1f);
            string[] how = { "rests in the middle", "is held aside", "goes to meet them" };
            for (int k = 0; k < 3; k++)
            {
                (int arrows, int turned, int hits) = (_arrows, _turned, _hits);
                for (float t = 0f; t < 24f && _arrows < arrows + 4 && ambush.Band.Leader == LeaderOrder.Shoots; t += Step)
                {
                    _self.Fighter.Health.Restore(200f);
                    _self.Fighter.Stamina.Restore(200f);
                    _next = default;
                    Vector2 held = SwordHandAt(), wanted = k == 1 ? new Vector2(.95f, .1f) : k == 2 ? Comes(out Vector2 side) ? side : new Vector2(-.6f, .2f) : Vector2.zero;
                    if (k > 0) _next.Look = Vector2.ClampMagnitude((wanted - held) * 6f, 60f * Step);
                    if (_turned == 1) Once("arrow_aside");
                    Marks();
                    yield return null;
                }
                _log.AppendLine($"       the sword {how[k]}: arrows {_arrows - arrows}, turned aside {_turned - turned}, hit him {_hits - hits}");
                if (k == 2) Check(_turned - turned > 1, "arrows can be turned aside");
            }
            yield return StepsAside();
            foreach (string mark in new[] { "mark_Drawing", "mark_Half", "mark_Full" }) Check(_seen.Contains(mark), $"seen: {mark}");
            Check(_slow.Count > 2, $"time ran slowly {_slow.Count} times for {_arrows} arrows, slowest {_slowest:0.00}");
            Check(_slowest < LastMoment.Pace + .01f, "and it was slow");
            Paused();
            yield return LooksAway();
            yield return FromTheSide();
            Paused();
            _next = default;
        }

        /// <summary>Between two such moments there is a pause.</summary>
        private void Paused()
        {
            float least = float.MaxValue;
            for (int i = 1; i < _slow.Count; i++) least = Mathf.Min(least, _slow[i] - _slow[i - 1]);
            Check(least >= LastMoment.Cooldown, _slow.Count < 2 ? $"time ran slowly {_slow.Count} times" : $"between two slow moments at least {least:0.0} s");
        }

        /// <summary>The mark over the bow, in every colour, and at the edge of the picture.</summary>
        private void Marks()
        {
            if (Time.timeScale < _slowest && Time.timeScale > .1f) _slowest = Time.timeScale;
            foreach (ArrowMark one in hud.Arrows)
                if (one.Shows != Threat.None) Once((one.AtTheEdge ? "edge_" : "mark_") + one.Shows);
            if (_slowed != null) Once("slow");
        }

        /// <summary>The slow moment is long enough: he begins to move only when it begins.</summary>
        private IEnumerator StepsAside()
        {
            int moments = _slow.Count, missed = 0;
            for (int i = 0; i < 2; i++)
            {
                for (float t = 0f; t < 30f && _slow.Count == moments + i; t += Step) { _self.Fighter.Health.Restore(200f); _self.Fighter.Stamina.Restore(200f); _next = default; Marks(); yield return null; }
                if (_slow.Count == moments + i) break;
                bool first = true;
                for (float t = 0f; t < 1.2f; t += Step) { _next = new PlayerIntent { Move = new Vector2(1f, 0f), Dodge = first }; first = false; Marks(); yield return null; }
                if (!_slowedHit) missed++;
            }
            Check(missed == 2, $"he steps aside once time runs slowly: {missed} of 2 missed him");
        }

        /// <summary>He faces somebody else, who only stands there; the arrow comes from his side.</summary>
        private IEnumerator FromTheSide()
        {
            Bandit other = ambush.Men[1];
            other.gameObject.SetActive(true);
            other.enabled = false;
            Vector3 to = Vector3.ProjectOnPlane(ambush.Men[2].transform.position - _self.transform.position, Vector3.up).normalized;
            Vector3 at = _self.transform.position + Quaternion.Euler(0f, 90f, 0f) * to * 1.9f;
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 9f, Layers.Scenery, QueryTriggerInteraction.Ignore)) at = hit.point;
            other.Self.Motor.Teleport(at + Vector3.up * .04f, Quaternion.LookRotation(Vector3.ProjectOnPlane(_self.transform.position - at, Vector3.up)));
            int moments = _slow.Count;
            float aside = 0f;
            for (float t = 0f; t < 25f && _slow.Count == moments; t += Step)
            {
                _self.Fighter.Health.Restore(200f);
                _next = default;
                yield return null;
                aside = Vector3.Angle(_self.transform.forward, Vector3.ProjectOnPlane(ambush.Men[2].transform.position - _self.transform.position, Vector3.up));
            }
            Shoot("slow_from_the_side");
            Check(_slow.Count > moments && aside > 70f, $"time runs slowly also for an arrow from his side, {aside:0} degrees");
            yield return Pass(1f);
        }

        /// <summary>The picture looks elsewhere: the mark goes to the edge.</summary>
        private IEnumerator LooksAway()
        {
            _next = default;
            Transform view = Camera.main.transform;
            foreach (float yaw in new[] { 75f, -75f, 180f })
            {
                bool seen = false;
                float shown = 0f; // the mark needs a moment to get there
                for (float t = 0f; t < 9f && !seen; t += Step)
                {
                    _self.Fighter.Health.Restore(200f);
                    _rig.enabled = false;
                    Vector3 to = Vector3.ProjectOnPlane(ambush.Bow.Place - _self.transform.position, Vector3.up).normalized, looks = Quaternion.Euler(0f, yaw, 0f) * to;
                    view.SetPositionAndRotation(_self.transform.position + Vector3.up * 1.9f - looks * 3.2f, Quaternion.LookRotation(looks + Vector3.down * .08f));
                    bool full = false;
                    foreach (ArrowMark one in hud.Arrows) full |= one.AtTheEdge && one.Shows == Threat.Full;
                    seen = (shown = full ? shown + Step : 0f) > .3f;
                    if (seen) Shoot($"edge_{yaw:0}");
                    yield return null;
                }
                Check(seen, $"the mark is at the edge when the camera looks {yaw:0} degrees aside");
            }
            _rig.enabled = true;
        }

        private Vector2 SwordHandAt() { SwordHand hand = player.Hand; float a = hand.Held.Angle * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * hand.Extent; }

        /// <summary>Where the arrow in the air will pass, seen by him as a side of his chest.</summary>
        private bool Comes(out Vector2 side)
        {
            side = default;
            foreach (Arrow one in FindObjectsByType<Arrow>(FindObjectsSortMode.None))
            {
                if (!one.Flies) continue;
                Vector3 at = _self.transform.InverseTransformPoint(one.transform.position), way = _self.transform.InverseTransformDirection(one.transform.forward);
                if (at.z < .3f || way.z > -.2f) continue;
                Vector3 meets = at + way * ((at.z - .5f) / -way.z);
                side = Vector2.ClampMagnitude(new Vector2(meets.x, meets.y - 1.2f) * 4f, .9f);
                return true;
            }
            return false;
        }

        private IEnumerator Settled()
        {
            for (float t = 0f; t < 45f && Array.Exists(ambush.Men, m => !m.Lies && !m.Self.Fighter.IsDead); t += Step) yield return null;
            foreach (Bandit one in ambush.Men) Check(one.Lies, $"{one.name} lies where he was struck down, {Vector3.Distance(one.Place, one.SeatAt):0.0} m from the cart");
            yield return Pass(1f);
            foreach (Bandit one in ambush.Men) yield return Lying(one, "lies");
        }

        private void End()
        {
            _log.AppendLine($"FAILED {_failed} errors {_errors}");
            File.WriteAllText(Path.Combine(_folder, "bandits.txt"), _log.ToString());
            Application.Quit(_failed + _errors > 0 ? 1 : 0);
        }

        private IEnumerator Fight()
        {
            var bot = new DuelBot(player, 11);
            int both = 0, able = 0, helped = 0, near = 0, landed = 0;
            bool kicking = false;
            float close = 9f;
            float fought = 0f, again = 3f;
            foreach (Bandit one in ambush.Men) one.Self.Fighter.Health.Drain(one.Self.Fighter.Health.Max * .4f); // or it would take five minutes
            for (float t = 0f; t < LongestFight && !ambush.Band.IsOver; t += Step)
            {
                if (_self.Target == null) _next = Nearest(out Bandit to) ? Towards(to) : default;
                else { _next = bot.Fight(); fought += Step; }
                // Once the leader shoots he only defends himself for a while, or there would be nothing to see of the arrows.
                if (ambush.Band.Leader == LeaderOrder.Shoots && _arrows < 1) { _next.Grip = _next.Thrust = false; if (_next.Look.y != 0f && _self.Fighter.State == CombatState.Idle) _next.Look = Vector2.zero; }
                if ((near > 1 || _kicked == 0 && t > 8f) && _self.Target != null && _self.DistanceTo(_self.Target) < 1.35f && t > again && _self.Fighter.CanAct && _self.Fighter.Stamina.Fraction > .35f) { _next = new PlayerIntent { Kick = true }; _kicks++; again = t + 3.5f; }
                else if (_kicked == 0 && t > 8f && t > again && _self.Fighter.CanAct && Nearest(out Bandit man) && _self.DistanceTo(man.Self) < 3f) _next = Towards(man); // near enough to try it
                if (_self.Fighter.State == CombatState.Kick) kicking = true;
                if (kicking)
                {
                    if (_self.Fighter.State != CombatState.Kick) { kicking = false; _log.AppendLine($"       kick {_kicks}: {(_kicked > landed ? "landed" : "nothing")}, {close:0.00} m at the nearest, ended in {_self.Fighter.State}"); (landed, close) = (_kicked, 9f); }
                    else if (_self.Target != null) close = Mathf.Min(close, _self.DistanceTo(_self.Target));
                }
                if (_self.Fighter.State == CombatState.Kick)
                {
                    if (_self.Fighter.StateTime > .15f && _kicked == 0) yield return Beside("kick_knee");
                    if (_self.Fighter.StateTime > .29f) yield return Beside("kick_out");
                    if (_self.Fighter.StateTime > .5f) yield return Beside("kick_after");
                }
                if (_self.Fighter.Health.Fraction < .65f) { helped++; _self.Fighter.Health.Restore(_self.Fighter.Health.Max); }
                near = 0;
                int cutting = 0, stand = 0;
                foreach (Bandit one in ambush.Men)
                {
                    if (one.Self.Fighter.IsOut) continue;
                    if (!one.Self.AtRange && one.Self.SwordDrawn) stand++;
                    if (one.Self.DistanceTo(_self) < 3.2f) near++;
                    if (one.Self.Fighter.State == CombatState.Windup || one.Self.Fighter.State == CombatState.Strike) cutting++;
                }
                if (stand > 1) able++;
                if (near > 1) both++;
                if (cutting > 1) Once("both_strike");
                if (near > 1 && fought > 4f) Once("two_at_once");
                Bow bow = ambush.Bow;
                if (ambush.Band.Leader == LeaderOrder.Shoots)
                {
                    if (bow.Cycle.Reaches > .9f) yield return Side("bow_takes");
                    if (bow.Cycle.HasArrow && bow.Cycle.Drawn > .05f && bow.Cycle.Drawn < .4f) yield return Side("bow_raised");
                    if (bow.Cycle.Drawn > .97f) yield return Side("bow_drawn");
                }
                if (ambush.Band.Leader == LeaderOrder.PutsBowAway) for (int i = 0; i < 4; i++) { yield return Side("bow_slung_" + i); yield return Pass(.35f); }
                if (_turned > 0) Once("arrow_aside");
                Marks();
                foreach (Bandit one in ambush.Men)
                    if (one.Self.Fighter.IsBeaten && !one.Lies && _seen.Add("falls" + one.name)) StartCoroutine(Falls(one));
                yield return null;
            }
            _next = default;
            foreach (KeyValuePair<string, int> one in _blows) _log.AppendLine($"       {one.Key}: {one.Value}");
            Check(both > 0 && both * Step > Mathf.Min(3f, able * Step * .2f), $"two of them near him at once for {both * Step:0.0} s, of {able * Step:0.0} s in which two had their swords out, of {fought:0.0} s"); // he may be quick with the first
            Check(_kicked > 0, $"kicks {_kicks}, landed {_kicked}, thrown against a comrade {_fell}");
            _log.AppendLine($"       his health was given back {helped} times");
        }

        private bool Nearest(out Bandit best)
        {
            best = null;
            foreach (Bandit one in ambush.Men) if (!one.Self.Fighter.IsOut && (best == null || one.Self.DistanceTo(_self) < best.Self.DistanceTo(_self))) best = one;
            return best != null;
        }

        private PlayerIntent Towards(Bandit one)
        {
            Vector3 to = one.transform.position - _self.transform.position;
            _rig.LookAlong(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            return new PlayerIntent { Move = new Vector2(0f, 1f) };
        }

        private IEnumerator After()
        {
            Bandit young = ambush.Men[0], old = ambush.Men[1], boss = ambush.Men[2];
            foreach (Bandit one in new[] { boss, young })
            {
                Put(one.transform.position + one.transform.forward * .9f + one.transform.right * .6f, one.transform.position);
                yield return Pass(2.5f);
                Check(talk.Aside.Contains("Tie"), $"{one.name} can be tied: '{talk.Aside}'");
                player.AskToTalk();
                Check(player.Labours, $"he goes to drag {one.name}");
                float dragged = 0f, off = 0f, n = 0f;
                for (; player.Labours && dragged < 40f; dragged += Step)
                {
                    if (n < 6f && dragged > 1.8f + n * 1.6f) yield return Lying(one, "dragged_" + n++);
                    off = Mathf.Max(off, Mathf.Abs(one.transform.position.y - _self.transform.position.y));
                    yield return null;
                }
                yield return null;
                Check(one.Sits && player.Works, $"{one.name} sits at the cart after {dragged:0.0} s, {Vector3.Distance(one.transform.position, one.SeatAt):0.00} m from his seat; between the two at most {off:0.00} m of height");
                yield return Pass(2.4f);
                yield return Portrait(one, "is_tied");
                yield return Pass(1.8f);
                yield return Portrait(one, "knot");
                for (float t = 0f; player.Works && t < 8f; t += Step) yield return null;
                yield return Pass(.4f);
                Check(one.Tied, $"{one.name} is tied");
                yield return Portrait(one, "tied");
                yield return Search(one);
            }
            // The other one is killed where he lies.
            Vector3 beside = old.transform.right * .95f;
            Put(old.Place + beside, old.Place);
            yield return Pass(1f);
            _next.ToggleSword = true; yield return null; _next = default;
            yield return Pass(2.2f);
            yield return Finish(old);
            Shoot("sword_after");
            yield return Pass(1f);
            Check(ambush.Thirst.Drunk == 1 && !ambush.Thirst.Drinks, $"the sword has drunk {ambush.Thirst.Drunk}");
            yield return Search(old);
            // He changes his mind about the leader, who is tied already.
            Put(boss.SeatAt + boss.SeatWay * Vector3.forward * 1.3f, boss.SeatAt);
            yield return Pass(1f);
            Check(hud.Held == (_self.BladeReady ? "Hold left button  Execute him" : "R  Draw the sword to execute him"), $"who is tied and searched can still be killed: '{talk.Aside}'");
            yield return Finish(boss);
            yield return Pass(1.5f);
            Check(ambush.Thirst.Drunk == 2 && !ambush.Thirst.Drinks, $"the sword has drunk {ambush.Thirst.Drunk}");

            Vector3 lies = ambush.Bow.Place;
            Put(lies + Vector3.ProjectOnPlane(lies - ambush.Cart.position, Vector3.up).normalized * .9f, lies);
            yield return Pass(2.5f);
            Check(talk.Aside.Contains("bow"), $"the bow lies there: '{talk.Aside}'");
            Shoot("bow_lies");
            player.AskToTalk();
            for (float t = 0f; !ambush.Pack.Bow && t < 8f; t += Step) yield return null;
            for (float t = 0f; player.PicksUp && t < 5f; t += Step) yield return null;
            yield return Pass(.5f);
            Shoot("found_bow");
            Check(ambush.Pack.Bow && ambush.Pack.Arrows == 12, "he has the bow and 12 arrows");
            Check(ambush.Pack.Coins == 69, $"{ambush.Pack.Coins} coins");
            yield return From(_self.transform, _self.transform.position - _self.transform.forward * 2.4f + _self.transform.right * .8f + Vector3.up * 1.5f, 1.05f, "worn");
        }

        /// <summary>The last thrust into whoever lies or sits before him.</summary>
        private IEnumerator Finish(Bandit one)
        {
            bool sits = one.Sits;
            // By accident: a click with the sword away, a click with it drawn, a short hold, and the button still down from before he drew it.
            if (_self.SwordDrawn) { _next.ToggleSword = true; yield return null; _next = default; yield return Pass(2f); }
            _next.Thrust = true; yield return null; _next = default; yield return Pass(.5f);
            Check(!player.Labours && !_self.SwordDrawn, "a click with the sword in its scabbard does nothing");
            _next.Grip = true; yield return Pass(1.4f);
            Check(!player.Labours && !_self.SwordDrawn, "nor does holding the button");
            _next.ToggleSword = true; yield return null; _next.ToggleSword = false; yield return Pass(2.4f);
            Check(!player.Labours && _self.BladeReady, "nor when he draws it with the button down");
            _next = default; yield return Pass(.2f);
            _next.Thrust = true; yield return null; _next = default; yield return Pass(.6f);
            _next.Grip = true; _next.Look = new Vector2(30f, 0f); yield return Pass(.4f); _next = default; yield return Pass(.6f);
            Check(!player.Labours && one.Self.Fighter.IsBeaten, "a click and a short cut with the sword drawn do nothing to him");
            Check(hud.Held.Contains("Hold left button"), $"it says how: '{hud.Held}', beside '{talk.Aside}'");
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, "words.png"));
            yield return null;
            _next.Grip = true;
            for (float t = 0f; !player.Labours && t < 2f; t += Step) yield return null;
            _next = default;
            yield return null;
            Check(player.Labours, "the button kept down beside him is the last thrust");
            float nearest = 9f, spent = 0f, off = 90f, aside = 0f;
            bool both = false;
            Transform chest = one.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.UpperChest);
            for (int i = 0; player.Labours && spent < 14f; spent += Step)
            {
                if (spent > .4f * i && i < 18) Shoot($"{one.name}_finish_{i++}"); // as the player sees it
                if (one.Self.Fighter.IsDead && ambush.Thirst.InHim)
                {
                    Camera view = Camera.main;
                    Vector3 seen = view.WorldToViewportPoint(chest.position), head = view.WorldToViewportPoint(_self.transform.position + Vector3.up * 1.6f);
                    aside = Mathf.Max(aside, Mathf.Abs(Vector3.Dot(view.transform.right, Vector3.ProjectOnPlane(chest.position - _self.transform.position, Vector3.up).normalized)));
                    both |= seen.z > 0f && seen.x > .1f && seen.x < .9f && seen.y > .05f && seen.y < .9f && head.x > .05f && head.x < .95f && head.y < 1.02f;
                    off = Mathf.Min(off, Vector3.Angle(_body.Sword.forward, Vector3.down));
                    nearest = Mathf.Min(nearest, BladeGeometry.SegmentDistance(chest.position, chest.position + Vector3.up * .001f, _body.BladeBase, _body.BladeTip, out _));
                }
                yield return null;
            }
            Check(one.Self.Fighter.IsDead, $"{one.name} is dead after {spent:0.0} s");
            Check(nearest < .06f, $"the blade went {nearest * 100f:0} cm past the middle of his chest, {off:0} degrees from straight down");
            Check(aside > .9f && both, $"it is seen from the side, {aside:0.00}, both in the picture");
            yield return Pass(1f);
            Check(_rig.Director == null, "the camera is back behind him");
            Check(sits || off < 14f, "from above it goes straight down");
        }

        private IEnumerator Search(Bandit one)
        {
            for (float t = 0f; !talk.Aside.Contains("Search") && t < 5f; t += Step) yield return null;
            Check(talk.Aside.Contains("Search"), $"{one.name} can be searched: '{talk.Aside}'");
            player.AskToTalk();
            for (float t = 0f; !one.Searched && t < 7f; t += Step) yield return null;
            for (float t = 0f; player.PicksUp && t < 5f; t += Step) yield return null;
            Check(one.Searched, $"{one.name} is searched");
            yield return Pass(.6f);
            Once("coins");
            yield return Pass(2f);
        }

        // ------------------------------------------------ pictures
        private void Once(string name) { if (_seen.Add(name)) Shoot(name); }

        private IEnumerator Side(string name, Bandit of = null)
        {
            if (!_seen.Add(name)) yield break;
            Transform who = (of ?? ambush.Men[2]).transform;
            yield return From(who, who.position + who.forward * 2.3f - who.right * .7f + Vector3.up * 1.4f, 1.1f, name);
        }

        private IEnumerator Beside(string name)
        {
            if (!_seen.Add(name)) yield break;
            Transform me = _self.transform;
            yield return From(me, me.position + me.right * 2.7f + me.forward * .9f + Vector3.up * 1.2f, 1f, name);
        }

        private IEnumerator Falls(Bandit one)
        {
            for (int i = 0; i < 4; i++) { yield return Pass(.45f); yield return Lying(one, "falls_" + i); }
        }

        private IEnumerator Lying(Bandit one, string what, float side = 1f)
        {
            Transform him = one.transform;
            yield return From(him, him.position + him.right * (2.3f * side) + him.forward * .8f + Vector3.up * 1.35f, .35f, $"{one.name}_{what}");
        }

        /// <summary>Him and Ren over him, from his feet.</summary>
        private IEnumerator Over(Bandit one, string what)
        {
            Transform him = one.transform;
            if (one.Sits) { yield return From(him, him.position + him.forward * .7f + him.right * 2.4f + Vector3.up * 1.2f, .7f, $"{one.name}_{what}"); yield break; }
            yield return From(him, him.position + him.forward * 2.1f + (him.position - _self.transform.position).normalized * .9f + Vector3.up * 1.25f, .6f, $"{one.name}_{what}");
        }

        private IEnumerator Portrait(Bandit one, string what)
        {
            Vector3 ahead = one.SeatWay * Vector3.forward, right = one.SeatWay * Vector3.right;
            float side = one == ambush.Men[0] ? -1f : 1f; // two of them sit on the same side
            yield return From(one.transform, one.SeatAt + ahead * 1.5f + right * (1.5f * side) + Vector3.up * 1.15f, .5f, $"{one.name}_{what}");
        }

        /// <summary>The camera is taken away for one picture. What the player does goes on.</summary>
        private IEnumerator From(Transform who, Vector3 eye, float high, string name)
        {
            _rig.enabled = false;
            Vector3 at = who.position + Vector3.up * high;
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            Shoot(name);
            yield return null;
            _rig.enabled = true;
        }

        private static IEnumerator Pass(float seconds) { for (float t = 0f; t < seconds; t += Step) yield return null; }

        private void Put(Vector3 at, Vector3 looksAt)
        {
            if (Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out RaycastHit hit, 9f, Layers.Scenery, QueryTriggerInteraction.Ignore)) at = hit.point;
            Quaternion way = Quaternion.LookRotation(Vector3.ProjectOnPlane(looksAt - at, Vector3.up));
            _self.Motor.Teleport(at + Vector3.up * .04f, way);
            _rig.LookAlong(way.eulerAngles.y);
        }

        private void Shoot(string name) { if (_shots < 90) ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{_shots++:00}_{name}.png")); }
    }
}
