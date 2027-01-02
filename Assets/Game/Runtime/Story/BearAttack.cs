using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The hunter and the bear in the wood behind his hut (<see cref="BearHunt"/>). Nothing calls Ren there but the empty hut and the tracks behind it. He lies before it, it rears up and strikes at him; Ren comes near or shoots, and it turns on him; or he goes by, and the hunter is dead.
    /// The hunter lives in land that comes and goes with the distance (LonelyPlaces) and is looked for each time it is there; the bear belongs to this.
    /// </summary>
    [DefaultExecutionOrder(-5)] // after the player has moved
    public sealed class BearAttack : MonoBehaviour
    {
        private const float Wakes = 130f, Sleeps = 165f, Apart = 2.3f, GetsUp = 2.6f;

        [SerializeField] private PlayerController player;
        [SerializeField] private RegionStreamer streamer;
        [SerializeField] private GameSession session;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private Hud hud;
        [SerializeField] private BeastFighter bear;

        private BearHunt _hunt;
        private Action<string> _keeps;
        private Func<string, bool> _hasTalked;
        private Combatant _self;
        private BeastFighter _bear;
        private VillagerMind _hunter;
        private VillagerBody _his;
        private float _look, _next, _fallen, _dead, _up;
        private int _noticed;
        private bool _gives, _called, _roared, _lies, _goesHome;

        public BearHunt Hunt => _hunt;
        public BeastFighter Bear => _bear;
        public VillagerMind Hunter => _hunter;
        public bool Ready => _bear != null && _bear.gameObject.activeSelf && _hunter != null;

        /// <summary>Where he lies, and how he lies: his feet to the bear.</summary>
        public static Vector3 Place => TollGate.Earth(new Vector3(CedarRoad.Bear.X, 0f, CedarRoad.Bear.Z));
        private static readonly Vector3 Way = new Vector3(-.35f, 0f, .94f).normalized;
        /// <summary>Which way he looks, degrees.</summary>
        public static float Turned => YawOf(Way);
        private static Vector3 Before => TollGate.Earth(Place + Way * Apart);
        private static float YawOf(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        private static bool Asked(string what) => Array.IndexOf(Environment.GetCommandLineArgs(), what) >= 0;

        /// <summary>On another day: Ren has come back already, wherever he begins.</summary>
        public bool ThankedBefore { get; private set; }

        private void Awake() => _self = player.GetComponent<Combatant>();
        /// <summary>He is well, has thanked Ren and given him all he wanted to give: now he could show him something.</summary>
        public bool MayTeach => _hunt != null && _hunt.Stage == HuntStage.Saved && _hunter != null && _hunter.isActiveAndEnabled && !_lies && !_goesHome && !_gives && (_hasTalked == null || _hasTalked(HuntWords.Hunter));

        private void Start() { if (Asked("-lessoncheck")) { player.Pack.Takes(Goods.HunterKnife); Open("SD", who => true, null); } else if (Asked("-bearcheck") || Asked("-forest") && !ForestWatch.Measures) Open(Asked("-left") ? "SD" : "", null, null); }

        /// <summary>From now on they are there.</summary>
        /// <param name="kept">What <see cref="BearHunt.Kept"/> said on another day.</param>
        public void Open(string kept, Func<string, bool> hasTalked, Action<string> keeps)
        {
            if (_hunt != null) return;
            (_hunt, _hasTalked, _keeps) = (BearHunt.From(kept), hasTalked, keeps);
            ThankedBefore = hasTalked != null && hasTalked(HuntWords.Hunter);
            session.WokeUp += Again;
        }

        private void Update()
        {
            if (_hunt == null || !streamer.Ready || !player.isActiveAndEnabled) return;
            Vector3 here = player.transform.position;
            float far = Flat(here - new Vector3(CedarRoad.Bear.X, 0f, CedarRoad.Bear.Z)), dt = Time.deltaTime;
            if (_hunter == null) { _his = null; if (far > Wakes || (_look -= dt) > 0f) return; _look = .3f; if (!Find()) return; Arrives(); }
            bool sleeps = far > (_bear.gameObject.activeSelf ? Sleeps : Wakes);
            if (_bear.gameObject.activeSelf == sleeps) _bear.gameObject.SetActive(!sleeps);
            if (sleeps || GameTime.Paused || dt <= 0f) return;

            if (_hunt.Stage == HuntStage.Before) Notices(here);
            HisBody(dt);
            if (_gives && _hunt.Stage == HuntStage.Saved && _hunter.Talk != null && !_hunter.HasMuchToSay && !talk.Busy) { _gives = false; player.Pack.Takes(Goods.HunterKnife); hud.Found(Core.Find.HunterKnife); }
            if (_bear.IsDead) return;
            bool ren = !_self.Fighter.IsDead;
            HuntStage was = _hunt.Stage;
            if (ren && _hunt.Tick(dt, _self.DistanceTo(_bear.Self))) Dies();
            if (_hunt.Stage == HuntStage.Fights && was == HuntStage.Before) _next = 0f;
            Leads(dt, here, ren);
        }

        /// <summary>What Ren says to himself at the hut and on the tracks: each once, in this order, and only while nothing has happened.</summary>
        private void Notices(Vector3 here)
        {
            if (_self.Target != null) return;
            for (int i = HuntWords.Traces.Length - 1; i >= _noticed; i--)
            {
                (float x, float z) = i == 0 ? (CedarRoad.Hunter.X, CedarRoad.Hunter.Z) : CedarRoad.OnTracks(i == 1 ? .03f : CedarRoad.BearFollows + .02f);
                if (Flat(here - new Vector3(x, 0f, z)) > (i == 0 ? 6.5f : 4f) || talk.Talks) continue;
                talk.Murmur(HuntWords.Traces[i]);
                _noticed = i + 1; // what he has passed by he does not say any more
                return;
            }
        }

        private bool Find()
        {
            if (Place.y == 0f) return false;
            foreach (VillagerMind who in VillagerMind.All) if (who.Name == HuntWords.Hunter) _hunter = who;
            return _hunter != null;
        }

        /// <summary>The land has just been loaded: everybody is put where the story has left him.</summary>
        private void Arrives()
        {
            _his = _hunter.GetComponent<VillagerBody>();
            if (_bear == null)
            {
                _bear = Instantiate(bear, Before, Quaternion.identity, transform);
                _bear.Self.Fighter.StrikeReceived += (outcome, contact) => { if (outcome != StrikeOutcome.Ignored) _hunt.BearIsHurt(); };
                _bear.Self.Fighter.Died += () => { _hunt.BearDies(); Keep(); };
                _bear.PutAt(Before, YawOf(-Way));
                if (_hunt.BearIsDead) { _bear.LiesDead(); if (player.Pack.HasEmptied(BearHunt.Pelt)) _bear.Flay(); }
                else if (_hunt.Stage == HuntStage.Lost) _bear.PutAt(TollGate.Earth(Place + Way * 9f), YawOf(Way));
            }
            (_lies, _goesHome) = (false, false);
            if (_hunt.Stage == HuntStage.Saved) { Greets(); return; }
            _hunter.Send("hunt", true);
            _hunter.Shuns = true; // no talk, no look
            (_lies, _fallen, _dead, _up) = (true, .35f, 0f, 0f);
            if (_hunt.Stage == HuntStage.Lost) (_fallen, _dead) = (1f, 1f);
        }

        /// <summary>He is as he was: he has thanked Ren already, or still wants to.</summary>
        private void Greets()
        {
            _hunter.Shuns = false;
            _hunter.Remark = HuntWords.Remark;
            bool thanked = _hasTalked != null && _hasTalked(HuntWords.Hunter);
            _gives = player.Pack.Of(Goods.HunterKnife) == 0;
            _hunter.Talk = !thanked ? HuntWords.Thanks : _gives ? HuntWords.Knife : null;
        }

        // ------------------------------------------------ the hunter
        private void HisBody(float dt)
        {
            if (_goesHome && (!_hunter.HasMuchToSay && !talk.Busy)) { _goesHome = false; _hunter.LetGo(); }
            if (!_lies) return;
            if (_hunt.Stage == HuntStage.Lost)
            {
                _fallen = Mathf.MoveTowards(_fallen, 1f, dt / .7f);
                _dead = Mathf.MoveTowards(_dead, 1f, dt / 1.6f);
            }
            else if (_hunt.Stage == HuntStage.Saved) _up = Mathf.MoveTowards(_up, 1f, dt / GetsUp);
            float breath = Mathf.Sin(Time.time * 3.4f) * (1f - _dead), writhes = Mathf.Sin(Time.time * 1.3f) * .6f * (1f - _dead);
            (_his.Does, _his.Given) = (Posture.StruckDown(Mathf.SmoothStep(0f, 1f, _fallen), _dead * _dead * (3f - 2f * _dead), breath, writhes), 1f - Mathf.SmoothStep(0f, 1f, _up));
            if (_up < 1f) return;
            (_lies, _his.Does, _goesHome) = (false, null, true);
            Greets();
        }

        private void Dies()
        {
            _bear.Attacks(BeastDeed.Strike);
            Keep();
        }

        // ------------------------------------------------ the bear
        private void Leads(float dt, Vector3 here, bool ren)
        {
            _bear.OutOfReach = player.Rides;
            if (_hunt.OnRen && ren)
            {
                if (!_roared) { (_roared, _bear.Prey) = (true, null); _bear.Faces = here; _bear.Shows(BeastDeed.Roar); _next = 2.2f; }
                _bear.Goal = null;
                _bear.Body.Threatens = true;
                _bear.Body.Stranger = player.transform;
                if ((_next -= dt) <= 0f) _bear.Prey = _self; else _bear.Faces = here;
                return;
            }
            if (_bear.Prey != null) { _bear.Prey = null; _next = 1.5f; }
            _roared = false;
            _bear.Body.Stranger = null;
            _next -= dt;
            if (_hunt.Stage == HuntStage.Lost)
            {
                // It has what it wanted, and trots off uphill; there it stays, and nobody should follow it.
                _bear.Body.Threatens = false;
                if (_next > -1.5f) return;
                Vector3 away = Place + Way * 26f;
                bool there = Flat(away - _bear.transform.position) < 3f;
                (_bear.Goal, _bear.Pace) = (there ? (Vector3?)null : away, 1.05f);
                if (there && _next < -9f) { _bear.Shows(BeastDeed.Sniff); _next = -1.5f; }
                return;
            }
            Vector3 before = Before;
            bool back = Flat(before - _bear.transform.position) < 1.2f;
            (_bear.Goal, _bear.Faces, _bear.Pace, _bear.Body.Threatens) = (back ? (Vector3?)null : before, Place, 2.2f, true);
            if (!back || _next > 0f) return;
            // Before Ren sees it, it only stands over him.
            if (_hunt.Stage == HuntStage.Before) { _next = 5f; return; }
            if (!_called) { _called = true; talk.Murmur(HuntWords.CallsOut, HuntWords.Hunter); }
            _bear.Shows(_hunt.Left > 12f ? BeastDeed.Rear : BeastDeed.Roar);
            _next = 8f;
        }

        private void Again()
        {
            if (_bear == null || _hunt.BearIsDead) return;
            _hunt.Again();
            _bear.Again();
            (_roared, _called, _next) = (false, false, 2f);
            _bear.PutAt(_hunt.Stage == HuntStage.Lost ? TollGate.Earth(Place + Way * 26f) : Before, YawOf(-Way));
        }

        private void Keep() => _keeps?.Invoke(_hunt.Kept);
    }
}
