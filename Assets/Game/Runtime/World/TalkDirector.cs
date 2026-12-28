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

        private const float AheadOfOthers = 10f;

        private Combatant _self;
        private VillagerMind _partner;
        private Dialogue _play;
        private Func<Vector3> _playedAt;
        private Action _played;
        private float _left;
        private bool _murmurs;

        /// <summary>A conversation has come to its end.</summary>
        public event Action<string> Finished;
        /// <summary>Somebody has just begun to say this.</summary>
        public event Action<Line> Said;
        /// <summary>What the story offers here and now, before anything else; empty for nothing. The key calls <see cref="Taken"/>.</summary>
        public string Offers { get; set; } = "";
        public event Action Taken;
        /// <summary>What it is called to sit down on a seat, if it is more than sitting.</summary>
        public Func<Seat, string> NameOfSeat { get; set; }
        /// <summary>Somebody is speaking, or it is somebody's turn.</summary>
        public bool Busy => _partner != null || _play != null || _left > 0f;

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
        /// <param name="where">Where the others stand.</param>
        public void Play(Dialogue dialogue, Func<Vector3> where, Action over)
        {
            End();
            (_play, _playedAt, _played) = (dialogue, where, over);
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
            bool free = player.isActiveAndEnabled && _self.Target == null && !_self.Fighter.IsDead;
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

            if (Offers.Length > 0) { hud.Offer(Offers); return; }
            Seat seat = free ? SeatNearer(near) : null;
            if (seat != null) hud.Offer(NameOfSeat?.Invoke(seat) ?? "E  Sit down");
            else if (near != null && _partner == near && near.Talk != null && near.Talk.Going) hud.Offer("E  Go on");
            else if (near != null && near.HasMuchToSay) hud.Offer(near.Offer);
            else hud.Offer(player.Seated && !player.StandsStill ? "Move  Get up" : "");
        }

        private void Speak()
        {
            if (_play != null) { if (_play.Going) NextOfPlay(); return; }
            if (Offers.Length > 0) { Taken?.Invoke(); return; }
            VillagerMind near = _self.Target == null ? Nearest() : null;
            Seat seat = _self.Target == null ? SeatNearer(near) : null;
            if (seat != null) { player.SitDown(seat); return; }
            if (near == null) return;
            if (_partner != null && _partner != near) Leave();
            if (near.HasMuchToSay) GoOn(near);
            else if (_partner == near && near.Talk != null && near.Talk.Going) Finish();
            else if (near.Talk != null) near.Bow(); // everything is said
            else if (near.Remark.Length > 0) Remark(near);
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
            Say(who.Talk.Next());
        }

        private void Begin(VillagerMind who)
        {
            who.HasRemarked();
            _murmurs = false;
            _partner = who;
            who.Held = true;
        }

        private void Say(Line line)
        {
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
            float distance = Vector3.Distance(_playedAt(), player.transform.position);
            if (!free) return;
            if (!_play.Going) { if (distance < BlackCloth.JubeiSpeaks + .5f) NextOfPlay(); return; }
            if (distance > BlackCloth.JubeiSpeaks + 3f) { _play.BreakOff(_left <= 0f && !_play.Over); hud.Say("", ""); hud.Offer(""); return; }
            hud.Offer("E  Go on");
            if (_left < -2.5f) NextOfPlay(); // two men who stand before each other do not wait for a key
        }

        private void NextOfPlay()
        {
            if (!_play.Over) { Say(_play.Next()); return; }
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
