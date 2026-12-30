using System.Collections;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// The lesson at the straw man, for whoever wants it, whenever the story leaves him free: he lays his own sword on the rack, takes one of wood,
    /// and is taught one thing after the other (<see cref="Lesson"/>). The story neither waits for it nor knows of it.
    /// </summary>
    public sealed class Practice : MonoBehaviour
    {
        /// <summary>The places it needs (<see cref="StoryPlace"/>).</summary>
        public const string Man = "StrawMan", Stands = "PracticeFloor", Rack = "PracticeRack";
        /// <summary>So near he can begin, and so far he may go, metres.</summary>
        private const float Begins = 1.9f, Leaves = 4.3f;

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private GameObject wooden;
        [SerializeField] private AudioClip learned;

        private Combatant _self;
        private SwordAnimator _body;
        private AudioSource _voice;
        private Lesson _lesson, _unfinished;
        private CombatState _was;
        private bool _changing, _dodged, _mayDraw;
        private GameObject _laidDown;

        /// <summary>What is being taught, or null.</summary>
        public Lesson Lesson => _lesson;
        public bool Changing => _changing;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            _body = player.GetComponent<SwordAnimator>();
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            talk.AsideTaken += OnKey;
        }

        private void OnDestroy() => Combatant.BladeContact -= OnContact;

        private void OnKey()
        {
            if (!_changing && talk.IsAsideOf(this)) StartCoroutine(_lesson == null ? Begin() : End());
        }

        private void Update()
        {
            StrawMan man = StrawMan.Here;
            hud.Learns = man != null && !Saved.Learned ? StoryPlace.Find(Man) : null;
            if (_changing || man == null) { talk.OfferAside(this, ""); return; }
            if (_lesson == null)
            {
                bool free = player.isActiveAndEnabled && _self.Target == null && _self.Fighter.CanAct && !player.StandsStill && player.Partner == null && !player.Sits && !player.PicksUp && !player.Works && !talk.Busy && !hud.Film;
                talk.OfferAside(this, free && _self.DistanceTo(man.Body) < Begins ? LessonWords.Begin : "");
                return;
            }
            talk.OfferAside(this, " "); // the key ends it; the panel says so
            if (_self.DistanceTo(man.Body) > Leaves) { StartCoroutine(End()); return; }

            Fighter me = _self.Fighter;
            if (_was == CombatState.Windup && me.State == CombatState.Guard) _lesson.PulledBack();
            if (me.State == CombatState.Dodge) _dodged = true;
            _was = me.State;
            if (me.CanAct && _self.BladeReady) _lesson.Held(player.Hand.Held, player.Hand.Extent, Time.deltaTime);
            _lesson.Tick(Time.deltaTime);
            man.Strikes = _lesson.WantsBlows;
            hud.LessonRunDown = _lesson.WantsBlows && !man.Winder.Drives && man.Body.Fighter.State == CombatState.Idle;
            if (man.Body.Fighter.State == CombatState.Idle) _dodged = false;
            if (_lesson.IsOver && !Saved.Learned)
            {
                Saved.Learned = true;
                Saved.Keep();
                _voice.PlayOneShot(learned, .8f);
            }
        }

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            Combatant man = StrawMan.Here != null ? StrawMan.Here.Body : null;
            if (_lesson == null || man == null || Combatant.ByArrow) return;
            if (striker == _self && victim == man && (outcome == StrikeOutcome.Hit || outcome == StrikeOutcome.Decisive)) _lesson.Landed(_self.Fighter.Line, _self.Fighter.Flow);
            if (striker != man) return;
            if (outcome == StrikeOutcome.Blocked || outcome == StrikeOutcome.Parried || outcome == StrikeOutcome.GuardBroken) _lesson.Stopped();
            if (outcome == StrikeOutcome.Evaded) _lesson.Avoided();
        }

        private void OnMissed() { if (_dodged) _lesson?.Avoided(); }

        private IEnumerator Darken()
        {
            _changing = player.StandsStill = true;
            talk.OfferAside(this, "");
            _self.SwordDrawn = false;
            hud.FadeOut();
            while (!hud.IsDark) yield return null;
        }

        private IEnumerator Begin()
        {
            StrawMan man = StrawMan.Here;
            talk.OfferAside(this, "");
            _changing = true;
            // First he winds him up; if he cannot get to the handle it is left out.
            if (man.Winder.Begin(player)) while (man.Winder.Going) yield return null;
            man.Winder.Finish();
            yield return Darken();
            while (!_body.Sheathed) yield return null;
            Transform rack = StoryPlace.Find(Rack).transform, floor = StoryPlace.Find(Stands).transform;
            _laidDown = _body.Likeness();
            _laidDown.transform.SetPositionAndRotation(rack.position, rack.rotation);
            _body.TakeWooden(wooden);
            _mayDraw = player.MayDraw;
            player.MayDraw = true;
            _self.Motor.Teleport(floor.position + Vector3.up * .03f, floor.rotation);
            cameraRig.LookAlong(floor.eulerAngles.y);
            (man.Body.Target, _self.Target) = (_self, man.Body);
            var steps = player.GetComponent<AudioSource>();
            steps.mute = true; // wood is not heard to be drawn
            _self.SwordDrawn = true;
            while (!_body.IsReady) yield return null;
            yield return GameTime.Wait(.5f);
            steps.mute = false;
            _lesson = _unfinished ?? new Lesson(); // what he has learned he need not learn again
            _unfinished = null;
            _was = _self.Fighter.State;
            _lesson.Did += OnDid;
            Combatant.BladeContact += OnContact;
            man.Missed += OnMissed;
            hud.Lesson = _lesson;
            player.StandsStill = _changing = false;
            hud.FadeIn();
        }

        private void OnDid() { if (_lesson.Resting) _voice.PlayOneShot(learned, .35f); }

        private IEnumerator End()
        {
            StrawMan man = StrawMan.Here;
            man.Strikes = false;
            Combatant.BladeContact -= OnContact;
            man.Missed -= OnMissed;
            hud.Lesson = null;
            _lesson.Did -= OnDid;
            if (!_lesson.IsOver) _unfinished = _lesson;
            yield return Darken();
            man.Body.Target = _self.Target = null;
            _self.Fighter.Revive(); // he has got his breath back
            var steps = player.GetComponent<AudioSource>();
            steps.mute = true;
            while (!_body.Sheathed) yield return null;
            steps.mute = false;
            _body.TakeWooden(null);
            Destroy(_laidDown);
            player.MayDraw = _mayDraw;
            Transform floor = StoryPlace.Find(Stands).transform;
            _self.Motor.Teleport(floor.position + Vector3.up * .03f, floor.rotation);
            cameraRig.LookAlong(floor.eulerAngles.y);
            yield return GameTime.Wait(.3f);
            _lesson = null;
            player.StandsStill = _changing = false;
            hud.FadeIn();
        }
    }
}
