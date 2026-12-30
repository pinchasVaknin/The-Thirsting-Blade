using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>What somebody does at a place in the village.</summary>
    public enum Activity { Stand, Sell, Tea, Field, Rest, Sleep, Forge, Play, Captive, Bench }

    public enum DayState { Walking, Settling, Busy, Rising }

    /// <summary>A place where one person at a time can do one thing: a cushion, a bed, a furrow.</summary>
    public sealed class Place
    {
        private object _who;

        public Place(Activity activity) => Activity = activity;

        public Activity Activity { get; }
        public bool IsFreeFor(object who) => _who == null || _who == who;

        public bool Take(object who)
        {
            if (!IsFreeFor(who)) return false;
            _who = who;
            return true;
        }

        public void Leave(object who) { if (_who == who) _who = null; }
    }

    /// <summary>
    /// The round of somebody's day: walk to a place, settle there, be busy for a while, get up, walk to the next.
    /// Places are visited in order; one that is taken is passed over.
    /// </summary>
    public sealed class VillagerDay
    {
        private readonly IReadOnlyList<Place> _places;
        private readonly Random _random;
        private readonly int _round;
        private float _left;
        private int _kept = -1;

        /// <param name="first">The place where the day begins; whoever starts there is already busy.</param>
        /// <param name="round">So many of the places are visited every day; the rest only by whoever is sent there. Negative: all of them.</param>
        public VillagerDay(IReadOnlyList<Place> places, int seed, int first = 0, int round = -1)
        {
            if (places == null || places.Count == 0) throw new ArgumentException("A day needs a place", nameof(places));
            _places = places;
            _round = round < 0 ? places.Count : round;
            _random = new Random(seed);
            Index = first % places.Count;
            for (int i = 0; i < places.Count && !places[Index].Take(this); i++) Index = (Index + 1) % places.Count;
            State = DayState.Busy;
            Settled = 1f;
            _left = Length(Activity) * (float)(.2 + .8 * _random.NextDouble()); // not everybody gets up at the same moment
        }

        public DayState State { get; private set; }
        public int Index { get; private set; }
        public Activity Activity => _places[Index].Activity;
        /// <summary>0 on the feet, 1 when seated, lying or bent over the work.</summary>
        public float Settled { get; private set; }

        /// <summary>Somebody is in conversation with them: work that bends the back is left until it is over.</summary>
        public bool Attends { get; set; }
        /// <summary>Work that nobody goes on with while they talk: they straighten up and turn round.</summary>
        public static bool IsLeft(Activity activity) => activity == Activity.Field || activity == Activity.Forge;
        private bool _turnedAway;

        /// <returns>True while the work is left, or not yet taken up again.</returns>
        private bool LeavesWork(float dt, bool arrived)
        {
            if (Attends && IsLeft(Activity))
            {
                Settled = Math.Max(0f, Settled - dt / SettleTime(Activity));
                _turnedAway |= Settled <= 0f;
                return true;
            }
            if (_turnedAway && !arrived) return true; // first back to where the work is
            _turnedAway = false;
            return false;
        }

        /// <summary>Seconds it takes to get down to an activity, or up from it.</summary>
        public static float SettleTime(Activity activity) =>
            activity switch { Activity.Stand => .3f, Activity.Play => .2f, Activity.Field => 1.3f, Activity.Forge => .9f, Activity.Captive => 1.1f, Activity.Sleep => 5f, _ => 2.2f };

        /// <param name="arrived">Stands at the place, turned the right way.</param>
        /// <param name="held">Somebody talks to them: nothing goes on until that is over.</param>
        public void Tick(float dt, bool arrived, bool held)
        {
            switch (State)
            {
                case DayState.Walking:
                    if (arrived && !held) State = DayState.Settling;
                    break;
                case DayState.Settling:
                    if (IsWantedElsewhere && !held && _places[_kept].Take(this)) { _next = _kept; State = DayState.Rising; break; }
                    if (LeavesWork(dt, arrived)) break;
                    Settled = Math.Min(1f, Settled + dt / SettleTime(Activity));
                    if (Settled < 1f) break;
                    State = DayState.Busy;
                    _left = Length(Activity);
                    break;
                case DayState.Busy:
                    if (LeavesWork(dt, arrived)) break;
                    if (Settled < 1f) { Settled = Math.Min(1f, Settled + dt / SettleTime(Activity)); break; }
                    if (held || Index == _kept) break;
                    if (_kept >= 0) { if (_places[_kept].Take(this)) { _next = _kept; State = DayState.Rising; } break; }
                    _left -= dt;
                    if (_left > 0f) break;
                    int next = Next();
                    if (next == Index) { _left = Length(Activity); break; }
                    _next = next;
                    _places[_next].Take(this);
                    State = DayState.Rising;
                    break;
                case DayState.Rising:
                    Settled = Math.Max(0f, Settled - dt / SettleTime(Activity));
                    if (Settled > 0f) break;
                    if (_kept >= 0 && _places[_next] != _places[_kept] && _places[_kept].Take(this)) { _places[_next].Leave(this); _next = _kept; } // sent for while getting up
                    SetOut(_next);
                    break;
            }
        }

        /// <summary>The way is barred: try another place.</summary>
        public void GiveUp()
        {
            if (State != DayState.Walking || _kept >= 0) return;
            int next = Next();
            if (next == Index) return;
            _places[next].Take(this);
            SetOut(next);
        }

        private int _next;
        private bool IsWantedElsewhere => _kept >= 0 && Index != _kept;

        /// <summary>The story needs them at a place: they go there and stay until <see cref="LetGo"/>.</summary>
        public void Send(int place)
        {
            _kept = place;
            if (State == DayState.Walking && Index != place && _places[place].Take(this)) SetOut(place);
        }

        /// <summary>As <see cref="Send"/>, but they are there already: a scene begins while nobody looks.</summary>
        public void PutAt(int place)
        {
            _kept = place;
            if (_places[Index] != _places[place]) _places[Index].Leave(this);
            if (State == DayState.Rising && _places[_next] != _places[place]) _places[_next].Leave(this);
            _places[place].Take(this);
            Index = place;
            State = DayState.Busy;
            Settled = 1f;
            _left = Length(Activity);
        }

        /// <summary>The day goes on as every day.</summary>
        public void LetGo() => _kept = -1;

        private void SetOut(int place)
        {
            _places[Index].Leave(this);
            Index = place;
            State = DayState.Walking;
        }

        private int Next()
        {
            for (int i = 1; i < _places.Count; i++)
            {
                int at = (Index + i) % _places.Count;
                if (at < _round && _places[at] != _places[Index] && _places[at].IsFreeFor(this)) return at;
            }
            return Index;
        }

        private float Length(Activity activity)
        {
            (float least, float most) = activity switch
            {
                Activity.Stand => (4f, 9f), Activity.Play => (.6f, 3f), Activity.Field => (16f, 28f), Activity.Forge => (40f, 70f),
                Activity.Tea => (45f, 75f), Activity.Rest => (30f, 50f), Activity.Sleep => (60f, 90f), _ => (100f, 200f)
            };
            return least + (most - least) * (float)_random.NextDouble();
        }
    }

    /// <summary>
    /// When somebody lifts the head to a stranger, and when they stop walking for one. They stop once, look, and go on; not again until the stranger has been away.
    /// </summary>
    public sealed class Curiosity
    {
        public const float Sees = 6.5f, StopsAt = 2.6f, StepsBack = 4.2f, Forgets = 10f, StopsFor = 2.5f;
        private bool _greeted;
        private float _stopped;

        /// <summary>They have heard what the stranger did: they stop a step further away.</summary>
        public bool Wary { get; set; }
        public bool Looks { get; private set; }
        public bool Stops => _stopped > 0f;
        /// <summary>True in the one moment when the stranger has come near.</summary>
        public bool JustMet { get; private set; }
        /// <summary>Has something to say in passing and has not said it yet: somebody else may be speaking just now. Over when the stranger has gone on.</summary>
        public bool WantsToRemark { get; private set; }

        public void HasRemarked() => WantsToRemark = false;

        public void Tick(float dt, float distance)
        {
            JustMet = false;
            _stopped = Math.Max(0f, _stopped - dt);
            Looks = distance < (Looks ? Sees + 1f : Sees);
            if (!Looks) WantsToRemark = false;
            if (distance > Forgets) _greeted = false;
            if (_greeted || distance > (Wary ? StepsBack : StopsAt)) return;
            _greeted = JustMet = WantsToRemark = true;
            _stopped = StopsFor;
        }

        /// <summary>A new scene: they have something new to say to him.</summary>
        public void Forget() => _greeted = false;
    }
}
