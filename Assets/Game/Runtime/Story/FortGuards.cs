using System;
using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The guards of the ruined fort (<see cref="Garrison"/>): two at the great gate, two and an archer before the first ramp, one who goes round outside the walls. Each sees and hears for himself (<see cref="Watchfulness"/>).
    /// They let Ren in, and come at him once he breaks the word; then those who have no weapon run for cover. Every post is an <see cref="Ambush"/> of its own. Places as in <see cref="FortPlan"/>: metres to the right and ahead.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved, before the men think
    public sealed class FortGuards : MonoBehaviour
    {
        /// <summary>The watch post before the first ramp, looking to the gate; the stable, its back to the front wall.</summary>
        public static readonly Vector2 Post = new Vector2(-29f, 90f), Stable = new Vector2(-27f, 12.5f);
        private const float Wakes = 100f, Sleeps = 120f, Walk = 1.05f, HearsHimFall = 9f, Calm = 20f;

        private static readonly Vector2[] InTheYard = { new Vector2(-46f, 85f), new Vector2(-64f, 76f), new Vector2(-46f, 85f), new Vector2(-12f, 84f) };
        private static readonly Vector2[] Outside = { new Vector2(-26f, -20f), new Vector2(-64f, -19f), new Vector2(-108f, -16f), new Vector2(-110f, 48f), new Vector2(-108f, -16f), new Vector2(-64f, -19f) };

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField, Tooltip("At the gate, in the yard, round the walls.")] private Ambush[] posts;
        [SerializeField] private AudioClip knocks;

        /// <summary>One post: its men, what they have noticed, and where the one of them is who goes about.</summary>
        private sealed class Guard
        {
            public Ambush Men;
            public Transform All;
            public Vector3 Middle;
            public Watchfulness[] Aware;
            public bool[] Struck, Out;
            public bool Fights, Fought, IsSet;
            public readonly Walker Walks = new Walker();
            public Vector2[] Round;
            public int Walker, At;
            public float Stay;
            public bool IsUp => All != null && All.gameObject.activeSelf && Men.Ready;
        }

        private readonly Guard[] _guards = new Guard[Garrison.Posts];
        private readonly VillagerMind[] _folk = new VillagerMind[FortWords.Everybody.Length];
        private Garrison _fort;
        private Action<string> _keeps;
        private SwordThirst _thirst;
        private Combatant _self;
        private Horsemanship _horsemanship;
        private bool _setsUp, _hidden;
        private int _said = -1;
        private float _sayNext, _calm, _look, _time, _find;

        public Garrison Fort => _fort;
        public bool Ready(int post) => _guards[post] != null && _guards[post].IsUp;
        public bool Fights(int post) => _guards[post] != null && _guards[post].Fights;
        public Ambush Men(int post) => _guards[post].Men;
        public float Aware(int post, int man) => _guards[post].Aware[man].Aware;

        /// <summary>Tools that begin here, where no story opens it.</summary>
        public static bool ByItself => Asked("-fortcheck") || Asked("-forest") && !Asked("-costs") && !Asked("-pictures") && !ForestWatch.Measures;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        public static Vector3 At(float right, float ahead) => TollGate.Earth(new Vector3(right, 0f, FortPlan.South + ahead));
        public static Vector3 At(Vector2 place) => At(place.x, place.y);
        private static Vector3 AtPost(float right, float ahead) => At(Post.x - right, Post.y - ahead); // it looks to the south
        private static Vector3 OnThePost => AtPost(0f, 0f) + Vector3.up * BanditCamp.High;
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        /// <summary>Where he wakes up again: on the road before the gate.</summary>
        public static (Vector3 At, Quaternion Way) Back => (At(FortPlan.Gate, -50f), Quaternion.identity);

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _horsemanship = FindFirstObjectByType<Horsemanship>();
        }

        private void Start() { if (ByItself) Open(null, "", null); }

        /// <summary>From now on they are there.</summary>
        /// <param name="kept">What <see cref="Garrison.Kept"/> said on another day.</param>
        public void Open(SwordThirst thirst, string kept, Action<string> keeps)
        {
            if (_fort != null) return;
            (_thirst, _fort, _keeps) = (thirst, Garrison.From(kept), keeps);
            session.WokeUp += () => { if (_setsUp) StartCoroutine(Again()); };
        }

        // ------------------------------------------------ setting it up
        private IEnumerator SetUp()
        {
            _setsUp = true;
            if (_thirst == null) _thirst = player.TryGetComponent(out SwordThirst awake) ? awake : posts[0].WakesSword();
            Quaternion south = Quaternion.Euler(0f, 180f, 0f), west = Quaternion.Euler(0f, 270f, 0f);
            Vector3 left = At(FortPlan.Gate - 3.5f, 8.5f), right = At(FortPlan.Gate + 3.5f, 8.5f);
            yield return Set(Garrison.Gate, At(FortPlan.Gate, 6f), new[] { left, right }, new[] { south, south },
                new[] { At(Stable.x - 1.2f, Stable.y - 2.2f), At(Stable.x + 1.2f, Stable.y - 2.2f) }, new[] { south, south }, -1, null);
            yield return Set(Garrison.Yard, AtPost(6f, 4f), new[] { At(-39.4f, 87f), At(InTheYard[0]), OnThePost }, new[] { Quaternion.LookRotation(new Vector3(6f, 0f, -21f)), south, south },
                new[] { AtPost(-1.13f, 1.40f), AtPost(1.13f, 1.40f), AtPost(1.46f, -.98f) }, new[] { south, south, west }, 1, InTheYard);
            Vector3 begins = At(Outside[0]);
            yield return Set(Garrison.Round, At(Outside[1]), new[] { begins }, new[] { Quaternion.Euler(0f, 270f, 0f) }, new[] { begins }, new[] { south }, 0, Outside);
        }

        private IEnumerator Set(int post, Vector3 middle, Vector3[] stands, Quaternion[] ways, Vector3[] seats, Quaternion[] seatWays, int walks, Vector2[] round)
        {
            int men = Garrison.Men(post);
            var all = new GameObject("Guards of the fort " + post).transform;
            var guard = _guards[post] = new Guard { Men = posts[post], All = all, Middle = middle, Aware = new Watchfulness[men], Struck = new bool[men], Out = new bool[men], Walker = walks, Round = round };
            for (int i = 0; i < men; i++) guard.Aware[i] = new Watchfulness();
            guard.Men.Lurks = true;
            bool over = _fort.IsOver(post);
            var lie = new Vector3[men];
            var lieWays = new Vector3[men];
            for (int i = 0; i < men; i++) (lie[i], lieWays[i]) = (Ground(stands[i] + new Vector3(1.6f - 1.1f * i, 0f, -2.6f - .7f * i)), Quaternion.Euler(0f, 70f + 130f * i, 0f) * Vector3.forward);
            yield return guard.Men.Set(new Ambush.Site
            {
                Cart = all, Stands = stands, Ways = ways, Seats = seats, SeatWays = seatWays, Was = over ? _fort.Of(post) : null, BowTaken = _fort.BowTaken, Lie = lie, LieWays = lieWays,
                Placed = i =>
                {
                    Bandit one = guard.Men.Men[i];
                    if (post == Garrison.Yard && i == men - 1) one.Perches(OnThePost, AtPost(0f, -BanditCamp.Foot));
                    one.Self.Fighter.StrikeReceived += (outcome, contact) => { if (outcome != StrikeOutcome.Ignored) guard.Struck[i] = true; };
                    if (!over) one.Plays = true;
                }
            }, _thirst, all);
            guard.IsSet = true;
            Array.Clear(guard.Struck, 0, men);
            if (over) for (int i = 0; i < men; i++) guard.Out[i] = true;
        }

        private static Vector3 Ground(Vector3 at) => TollGate.Earth(new Vector3(at.x, 0f, at.z));

        // ------------------------------------------------ every moment
        private void Update()
        {
            if (_fort == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float dt = Time.deltaTime;
            if (!_setsUp) { if (Flat(here - new Vector3(FortPlan.Gate, 0f, FortPlan.South)) < Wakes && At(FortPlan.Gate, 8f).y != 0f) StartCoroutine(SetUp()); return; }
            bool close = false, fights = false;
            foreach (Guard guard in _guards)
            {
                if (guard == null || !guard.IsSet) continue;
                Bandit goes = guard.Walker >= 0 ? guard.Men.Men[guard.Walker] : null;
                float far = Flat(here - (goes != null && !guard.Fights ? goes.transform.position : guard.Middle));
                bool sleeps = far > (guard.All.gameObject.activeSelf ? Sleeps : Wakes);
                if (guard.All.gameObject.activeSelf == sleeps) { if (sleeps) Rest(guard); guard.All.gameObject.SetActive(!sleeps); }
                close |= !sleeps;
            }
            if (!close || GameTime.Paused || dt <= 0f || _self.Fighter.IsDead) return;
            _time += dt;
            Folk();
            bool noticed = false;
            for (int p = 0; p < Garrison.Posts; p++)
            {
                Guard guard = _guards[p];
                if (guard == null || !guard.IsSet || !guard.IsUp) continue;
                if (guard.Men.IsOver) { Over(p, guard); continue; }
                if (guard.Fights)
                {
                    if (guard.Men.Begun) { fights = true; continue; }
                    Rest(guard); // he is gone, and they go back
                }
                if (Watch(p, guard, dt, here)) { fights = true; continue; }
                noticed |= Knows(guard);
                if (guard.Walker >= 0) Patrols(guard, dt, here);
                Stands(guard, here);
            }
            if (fights || noticed) _calm = 0f;
            else if (_fort.Hostile && (_calm += dt) > Calm && !_self.SwordDrawn) { _fort.Calms(); if (!_fort.Hostile) ComeOut(); }
            if (!fights) Word(dt, here, noticed);
        }

        private static bool Knows(Guard guard)
        {
            for (int i = 0; i < guard.Aware.Length; i++) if (guard.Aware[i].Aware >= 1f && !guard.Men.Men[i].Self.Fighter.IsOut) return true;
            return false;
        }

        /// <summary>What is said to him, and what comes of it.</summary>
        private void Word(float dt, Vector3 here, bool noticed)
        {
            Guard gate = _guards[Garrison.Gate];
            bool atGate = gate.IsUp && !gate.Men.IsOver && !gate.Out[0] && Knows(gate) && Flat(here - gate.Middle) < Garrison.Greets;
            switch (_fort.Tick(dt, noticed, _self.SwordDrawn && player.Rides == false, atGate))
            {
                case FortCall.LetsHimIn: (_said, _sayNext) = (0, 0f); Keep(); break;
                case FortCall.PutItAway: _said = -1; Says(FortWords.PutItAway); session.WakeAt(Back.At, Back.Way); break;
                case FortCall.Good: Says(FortWords.Good); break;
                case FortCall.Attacks: Alarm(FortWords.ThereHeIs, null); break;
            }
            if (_said < 0 || (_sayNext -= dt) > 0f || talk.Busy) return;
            talk.Murmur(FortWords.LetHimIn[_said], FortWords.Sergeant);
            _sayNext = 4.2f;
            if (++_said >= FortWords.LetHimIn.Length) _said = -1;
        }

        /// <summary>What each of them sees and hears of him.</summary>
        /// <returns>True when they come at him.</returns>
        private bool Watch(int post, Guard guard, float dt, Vector3 here)
        {
            bool climbs = player.Vaults != null, stooped = player.Stoops && !climbs;
            float pace = climbs ? 2f : _self.Motor.Velocity.magnitude;
            Vector3 body = here + Vector3.up * (player.Rides ? 1.9f : stooped ? 1.1f : 1.45f);
            for (int i = 0; i < guard.Aware.Length; i++)
            {
                Bandit one = guard.Men.Men[i];
                Fighter fighter = one.Self.Fighter;
                Watchfulness aware = guard.Aware[i];
                if (guard.Struck[i])
                {
                    guard.Struck[i] = false;
                    if (aware.Aware >= 1f || _fort.Hostile) return Alarm(FortWords.Attacks, guard);
                    fighter.EndsAs(false); // he never knew what it was
                }
                if (fighter.IsOut)
                {
                    if (guard.Out[i]) continue;
                    guard.Out[i] = true;
                    if (HeardFalling(one)) return Alarm(FortWords.HeIsDown, guard);
                    continue;
                }
                Vector3 to = here - one.transform.position;
                float distance = Flat(to), angle = Vector3.Angle(one.transform.forward, Vector3.ProjectOnPlane(to, Vector3.up));
                bool above = post == Garrison.Yard && i == guard.Aware.Length - 1;
                bool sees = Watchfulness.MaySee(distance, angle, stooped, above) && !Physics.Linecast(one.transform.position + Vector3.up * 1.6f, body, Layers.Scenery, QueryTriggerInteraction.Ignore);
                aware.Tick(dt, distance, sees, Watchfulness.Hears(distance, pace, stooped));
            }
            return _fort.Hostile && Knows(guard) && Alarm(FortWords.ThereHeIs, guard);
        }

        private bool HeardFalling(Bandit fallen)
        {
            foreach (Guard guard in _guards)
                if (guard != null && guard.IsUp)
                    foreach (Bandit one in guard.Men.Men) if (one != fallen && !one.Self.Fighter.IsOut && Flat(one.transform.position - fallen.transform.position) < HearsHimFall) return true;
            return false;
        }

        private void Says(string words) => talk.Murmur(words, FortWords.Guard);

        /// <summary>Those who know of him and everybody who hears it come at him.</summary>
        private bool Alarm(string words, Guard first)
        {
            talk.Interrupt();
            _said = -1;
            Says(words);
            _fort.Broken();
            Vector3 here = player.transform.position;
            AudioSource.PlayClipAtPoint(knocks, OnThePost + Vector3.up, .8f);
            session.WakeAt(Back.At, Back.Way);
            Ride ride = _horsemanship.Riding;
            if (ride != null && !ride.IsOver) ride.Halts = true;
            bool any = false;
            foreach (Guard guard in _guards)
            {
                if (guard == null || !guard.IsUp || guard.Fights || guard.Men.IsOver || guard != first && !Knows(guard) && !Hears(guard, here)) continue;
                (guard.Fights, guard.Fought, any) = (true, true, true);
                if (guard.Walker == 0) SeatAtTree(guard.Men.Men[0]);
                guard.Men.Begin();
            }
            if (any) Hide();
            return any;
        }

        private static bool Hears(Guard guard, Vector3 here)
        {
            foreach (Bandit one in guard.Men.Men) if (!one.Self.Fighter.IsOut && Flat(one.transform.position - here) < Garrison.Heard) return true;
            return false;
        }

        private static readonly Collider[] Found = new Collider[128];

        /// <summary>Who goes round outside has no post to be tied to: the nearest tree will do.</summary>
        private static void SeatAtTree(Bandit one)
        {
            Vector3 at = one.transform.position;
            float least = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(at, 22f, Found, Layers.Scenery, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(Found[i] is CapsuleCollider trunk) || trunk.direction != 1) continue;
                float radius = trunk.radius * trunk.transform.lossyScale.x;
                Vector3 to = Vector3.ProjectOnPlane(at - trunk.transform.position, Vector3.up);
                if (radius < .2f || to.magnitude > least || to.magnitude < .5f) continue;
                least = to.magnitude;
                one.SitsAt(Ground(trunk.transform.position + to.normalized * (radius + .17f)), Quaternion.LookRotation(to));
            }
        }

        // ------------------------------------------------ what they do all day
        private void Patrols(Guard guard, float dt, Vector3 here)
        {
            Bandit one = guard.Men.Men[guard.Walker];
            if (one.Self.Fighter.IsOut || Attends(guard, guard.Walker, here)) return;
            if (guard.Stay <= 0f && !guard.Walks.Go(one.Self, At(guard.Round[guard.At]), Walk, .5f)) return;
            one.Self.Motor.Move(Vector3.zero);
            if ((guard.Stay += dt) < 5f) return;
            (guard.Stay, guard.At) = (0f, (guard.At + 1) % guard.Round.Length);
        }

        private void Stands(Guard guard, Vector3 here)
        {
            for (int i = 0; i < guard.Aware.Length; i++)
            {
                Bandit one = guard.Men.Men[i];
                if (i == guard.Walker || one.Self.Fighter.IsOut || Attends(guard, i, here)) continue;
                one.Self.Motor.Move(Vector3.zero);
                one.Self.Motor.Face(Quaternion.Euler(0f, 30f * Mathf.Clamp(1.6f * Mathf.Sin(_time * .3f + i * 2.1f), -1f, 1f), 0f) * (one.HomeWay * Vector3.forward));
            }
        }

        /// <summary>He knows of him, and looks at him as long as he is near.</summary>
        private bool Attends(Guard guard, int man, Vector3 here)
        {
            Bandit one = guard.Men.Men[man];
            Vector3 to = Vector3.ProjectOnPlane(here - one.transform.position, Vector3.up);
            if (guard.Aware[man].Aware < 1f || to.magnitude > (_fort.Warned ? 30f : 7f)) return false;
            one.Self.Motor.Move(Vector3.zero);
            one.Self.Motor.Face(to);
            return true;
        }

        /// <summary>They are where they belong, and know of nothing. Who was struck down lies there.</summary>
        private static void Rest(Guard guard)
        {
            guard.Fights = false;
            if (guard.Men.IsOver) return;
            guard.Fought = false;
            foreach (Watchfulness one in guard.Aware) one.Forgets();
            foreach (Bandit one in guard.Men.Men)
            {
                if (one.Self.Fighter.IsOut) continue;
                one.Plays = true;
                one.GoesHome();
            }
            (guard.At, guard.Stay) = (0, 0f);
        }

        /// <summary>He was beaten and wakes up on the road: whoever still stood stands there again.</summary>
        private IEnumerator Again()
        {
            yield return null; // after they have been set on their feet
            foreach (Guard guard in _guards)
            {
                if (guard == null || !guard.IsSet || guard.Men.IsOver) continue;
                Array.Clear(guard.Struck, 0, guard.Struck.Length);
                Array.Clear(guard.Out, 0, guard.Out.Length);
                Rest(guard);
            }
            _fort.Calms();
            if (!_fort.Hostile) ComeOut();
        }

        // ------------------------------------------------ those who live there
        private void Folk()
        {
            if (_folk[0] != null || (_find -= Time.deltaTime) > 0f) return;
            _find = .5f;
            foreach (VillagerMind who in VillagerMind.All)
            {
                int i = Array.IndexOf(FortWords.Everybody, who.Name);
                if (i >= 0) _folk[i] = who;
            }
            _hidden = false;
            if (_folk[0] != null && _fort.Hostile) Hide();
        }

        private void Hide()
        {
            if (_hidden) return;
            _hidden = true;
            foreach (VillagerMind who in _folk) if (who != null) { (who.Shuns, who.Runs) = (true, true); who.Send("inside"); }
        }

        private void ComeOut()
        {
            if (!_hidden) return;
            _hidden = false;
            foreach (VillagerMind who in _folk) if (who != null) { (who.Shuns, who.Runs) = (false, false); who.LetGo(); }
        }

        // ------------------------------------------------ afterwards
        private void Over(int post, Guard guard)
        {
            bool news = false;
            if (!_fort.IsOver(post)) { guard.Fights = false; _fort.Falls(post, guard.Fought); news = true; }
            else if ((_look += Time.deltaTime) < .4f) return;
            _look = 0f;
            for (int i = 0; i < guard.Aware.Length; i++)
            {
                Bandit one = guard.Men.Men[i];
                news |= _fort.Knows(post, i, one.Self.Fighter.IsDead ? Fate.Dead : one.Tied ? Fate.Tied : Fate.Lies, one.Searched);
            }
            if (post == Garrison.Yard) news |= _fort.Knows(guard.Men.BowTaken);
            if (news) Keep();
        }

        private void Keep() => _keeps?.Invoke(_fort.Kept);
    }
}
