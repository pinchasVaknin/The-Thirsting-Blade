using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Brings the player and other people into conversation: who is near enough, who says something in passing, whose turn it is and when it is over.
    /// The same key sits down where there is a seat nearer than anybody to talk to.
    /// </summary>
    public sealed class TalkDirector : MonoBehaviour
    {
        public const string Self = "Ren";

        [SerializeField] private PlayerController player;
        [SerializeField] private Hud hud;
        [SerializeField] private CameraRig cameraRig;

        private const float AheadOfOthers = 10f, SkipsAfter = .7f;
        private const string GoesOn = "E  Go on        Hold E  Skip";
        private float _held;
        private bool _letGo;

        private Combatant _self;
        private VillagerMind _partner;
        private Dialogue _play;
        private Transform _playedBy;
        private Action _played;
        private Func<int, Transform> _shown;
        private int _line;
        private TalkStage _stage;
        private float _left;
        private bool _murmurs;

        /// <summary>A conversation has come to its end.</summary>
        public event Action<string> Finished;
        /// <summary>Somebody has just begun to say this.</summary>
        public event Action<Line> Said;
        /// <summary>What the story offers here and now, before anything else; empty for nothing. The key calls <see cref="Taken"/>.</summary>
        public string Offers { get; set; } = "";
        public event Action Taken;
        /// <summary>What there is here beside the story, when that offers nothing; the key calls <see cref="AsideTaken"/>.</summary>
        public string Aside { get; private set; } = "";
        private object _asideOf;

        /// <summary>Somebody offers something, or with empty words no longer does. Nobody takes away what another one offers.</summary>
        public void OfferAside(object by, string what)
        {
            if (what.Length > 0) (Aside, _asideOf) = (what, by);
            else if (_asideOf == by) (Aside, _asideOf) = ("", null);
        }

        /// <summary>What is offered now is his: the key means him.</summary>
        public bool IsAsideOf(object who) => _asideOf == who;

        public event Action AsideTaken;
        /// <summary>What it is called to sit down on a seat, if it is more than sitting.</summary>
        public Func<Seat, string> NameOfSeat { get; set; }
        /// <summary>Somebody is speaking, or it is somebody's turn.</summary>
        public bool Busy => Talks || _left > 0f;
        /// <summary>A conversation is going on, not only a word in passing.</summary>
        public bool Talks => _partner != null || _play != null;

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            player.WantsToTalk += Speak;
        }

        /// <summary>Somebody says something that asks for no answer.</summary>
        public void Murmur(string words, string who = Self)
        {
            End();
            _murmurs = true;
            _left = Line.ReadingTime(words) + .8f;
            hud.Say(who, words);
        }

        /// <summary>A conversation that belongs to a scene. It starts by itself and waits while the player is far away.</summary>
        /// <param name="other">With whom Ren speaks.</param>
        /// <param name="shown">Who is to be seen while a line is spoken, counted from 0, instead of the speaker; null for nobody.</param>
        public void Play(Dialogue dialogue, Transform other, Action over, Func<int, Transform> shown = null)
        {
            End();
            (_play, _playedBy, _played, _shown, _line) = (dialogue, other, over, shown, 0);
        }

        /// <summary>Whatever is being said, it is over: swords are drawn.</summary>
        public void Interrupt()
        {
            _play = null;
            End();
        }

        private void Update()
        {
            VillagerMind.Stranger = player.isActiveAndEnabled ? player.transform : null;
            float dt = Time.deltaTime;
            Skip();
            bool free = player.isActiveAndEnabled && _self.Target == null && !_self.Fighter.IsDead && !player.Rides;
            if (_play != null) { _left -= dt; Perform(free); return; }
            VillagerMind near = free ? Nearest() : null;
            if (near != null && _partner == null && _left <= 0f)
            {
                if (near.Calls && near.HasMuchToSay) { near.Calls = false; GoOn(near); }
                else if (near.WantsToRemark && near.Remark.Length > 0 && (near.Talk == null || !near.Talk.Over)) { near.Bow(); Remark(near); }
            }

            _left -= dt;
            if (_partner != null)
            {
                bool gone = !free || Distance(_partner) > _partner.Hears + 1f || !_partner.CanTalk;
                if (_left <= 0f) Quiet();
                if (gone) Leave();
                else if (_left <= 0f && (_partner.Talk == null || !_partner.Talk.Going)) End();
                else if (_left <= 0f && _partner.Talk.Over) Finish();
            }
            else if (_murmurs && _left <= 0f) End();

            if (player.Rides) { hud.Offer(Aside); return; }
            if (Offers.Length > 0) { hud.Offer(Offers); return; }
            if (Aside.Length > 0 && _partner == null) { hud.Offer(Aside); return; }
            Seat seat = free ? SeatNearer(near) : null;
            if (seat != null) hud.Offer(NameOfSeat?.Invoke(seat) ?? "E  Sit down");
            else if (near != null && _partner == near && near.Talk != null && near.Talk.Going) hud.Offer(GoesOn);
            else if (near != null && near.HasMuchToSay) hud.Offer(near.Offer);
            else hud.Offer(player.Seated && !player.StandsStill ? "Move  Get up" : _left <= 0f && Fence() ? "Space  Over it" : "");
        }

        /// <summary>He stands before something he can get over. Felt for some times a second only.</summary>
        private bool Fence()
        {
            if ((_feels -= Time.deltaTime) > 0f) return _fence;
            _feels = .12f;
            return _fence = player.isActiveAndEnabled && player.MayVault(out _);
        }
        private float _feels;
        private bool _fence;

        private void Speak()
        {
            if (_play != null) { if (_play.Going) NextOfPlay(); return; }
            if (Offers.Length > 0) { Taken?.Invoke(); return; }
            if (Aside.Length > 0 && _partner == null) { AsideTaken?.Invoke(); return; }
            VillagerMind near = _self.Target == null ? Nearest() : null;
            Seat seat = _self.Target == null ? SeatNearer(near) : null;
            if (seat != null) { player.SitDown(seat); return; }
            if (near == null) return;
            if (_partner != null && _partner != near) Leave();
            if (near.HasMuchToSay) GoOn(near);
            else if (_partner == near && near.Talk != null && near.Talk.Going) Finish();
            else if (near.Talk == null && near.Remark.Length > 0 && _left <= 0f) Remark(near); // once everything is said nobody answers the key any more
        }

        /// <summary>A seat to take now, unless a talk is going on or somebody to talk to stands nearer.</summary>
        private Seat SeatNearer(VillagerMind near)
        {
            if (player.Sits || _partner != null && _partner.Talk != null && _partner.Talk.Going) return null;
            Seat seat = Seat.Near(player.transform.position, out float distance);
            return seat != null && (near == null || distance < Distance(near)) ? seat : null;
        }

        // ------------------------------------------------ with one of the village
        private void Remark(VillagerMind who)
        {
            Begin(who);
            Say(new Line(who.Name, who.Remark));
        }

        private void GoOn(VillagerMind who)
        {
            Begin(who);
            Open(who.transform);
            Say(who.Talk.Next());
        }

        private void Begin(VillagerMind who)
        {
            who.HasRemarked();
            _murmurs = false;
            _partner = who;
            who.Held = true;
        }

        // ------------------------------------------------ as in a film
        /// <summary>Whoever talks for more than a remark is filmed, and Ren stays until it is over.</summary>
        private void Open(Transform other)
        {
            if (_stage != null && _stage.Other == other) return;
            Close();
            (_held, _letGo) = (0f, false);
            if (other.TryGetComponent(out _attending)) _attending.Attends = true;
            _stage = new TalkStage(player.transform, other);
            cameraRig.Stage = _stage;
            player.Partner = other;
            hud.Film = true;
        }

        private void Close()
        {
            if (_stage == null) return;
            Vector3 to = _stage.Other.position - player.transform.position;
            cameraRig.LookAlong(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); // back behind Ren, who has turned to them
            _stage = null;
            cameraRig.Stage = null;
            player.Partner = null;
            hud.Film = false;
            hud.Skips = 0f;
            if (_attending != null) _attending.Attends = false;
            _attending = null;
        }

        private VillagerMind _attending;

        /// <summary>The key held down: the rest of the conversation is left out, as if it had been said. The press that began it does not count.</summary>
        private void Skip()
        {
            if (_stage == null) return;
            if (!player.HoldsTalk) (_held, _letGo) = (0f, true);
            else if (_letGo) _held += Time.deltaTime;
            hud.Skips = _held / SkipsAfter;
            if (_held < SkipsAfter) return;
            if (_play != null) { _play.Skip(); NextOfPlay(); }
            else if (_partner != null && _partner.Talk != null) { _partner.Talk.Skip(); Finish(); }
        }

        private void Say(Line line)
        {
            _stage?.Cut(line, line.Who == Self, _play != null ? _shown?.Invoke(_line++) : null);
            _left = Line.ReadingTime(line.Words);
            if (_partner != null) _partner.Speaks = line.Who == _partner.Name;
            hud.Say(line.Who, line.Words);
            Said?.Invoke(line);
        }

        private void Quiet() => _partner.Speaks = false;

        private void Leave()
        {
            Dialogue talk = _partner.Talk;
            if (talk != null) talk.BreakOff(_left <= 0f);
            if (talk != null && talk.Over && _left <= 0f) Finish(); else End();
        }

        private void Finish()
        {
            string who = _partner.Name;
            _partner.Talk.Close();
            End();
            Finished?.Invoke(who);
        }

        private void End()
        {
            Close();
            if (_partner != null)
            {
                if (_partner.Talk != null && _partner.Talk.Going) _partner.Talk.BreakOff(false);
                _partner.Held = false;
                _partner.Speaks = false;
            }
            _partner = null;
            _murmurs = false;
            _left = 0f;
            hud.Say("", "");
        }

        // ------------------------------------------------ in a scene
        private void Perform(bool free)
        {
            float distance = Vector3.Distance(_playedBy.position, player.transform.position);
            if (!free) { Close(); return; }
            if (!_play.Going) { if (distance < BlackCloth.JubeiSpeaks + .5f) NextOfPlay(); return; }
            if (distance > BlackCloth.JubeiSpeaks + 3f) { _play.BreakOff(_left <= 0f && !_play.Over); Close(); hud.Say("", ""); hud.Offer(""); return; }
            hud.Offer(GoesOn);
            if (_left < -2.5f) NextOfPlay(); // two men who stand before each other do not wait for a key
        }

        private void NextOfPlay()
        {
            if (!_play.Over) { Open(_playedBy); Say(_play.Next()); return; }
            Action over = _played;
            _play = null;
            End();
            hud.Offer("");
            over?.Invoke();
        }

        private float Distance(VillagerMind who) => Vector3.Distance(who.transform.position, player.transform.position);

        /// <summary>To whom he turns. Where two sit side by side it is the one who still has something to say, and nobody else comes between while a talk goes on.</summary>
        private VillagerMind Nearest()
        {
            VillagerMind best = null;
            float nearest = float.MaxValue;
            foreach (VillagerMind who in VillagerMind.All)
            {
                float distance = Distance(who);
                if (distance >= who.Hears || !who.CanTalk) continue;
                if (who == _partner && who.Talk != null && who.Talk.Going) return who;
                if (who.HasMuchToSay) distance -= AheadOfOthers;
                if (distance >= nearest) continue;
                nearest = distance;
                best = who;
            }
            return best;
        }
    }
}
