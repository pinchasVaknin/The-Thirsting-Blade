using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Once a fight with animals is over, all of it, Ren may go to one he has killed: with E he shuts its eyes (<see cref="EyesShut"/>). Nothing begins by itself, the user does not want to be led from one to the next.
    /// With a knife in his bag the same key goes on from there: first the eyes, then the knife (<see cref="Flaying"/>).
    /// </summary>
    public sealed class LastServices : MonoBehaviour
    {
        private const float Calm = 1.8f, Near = 2.4f, Level = 1.5f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Hud hud;
        [SerializeField] private Flaying flaying;

        private readonly List<BeastFighter> _dead = new List<BeastFighter>();
        private Combatant _self;
        private EyesShut _now;
        private BeastFighter _next;
        private float _calm;
        private bool _wished;

        /// <summary>What he is doing just now, or null.</summary>
        public EyesShut Now => _now;
        /// <summary>For how many he has done it.</summary>
        public int Done { get; private set; }

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            talk.AsideTaken += Begins;
        }
        private void OnEnable() { Combatant.BladeContact += OnContact; BeastFighter.LiesHere += Knows; }
        private void OnDisable() { Combatant.BladeContact -= OnContact; BeastFighter.LiesHere -= Knows; }
        private void Knows(BeastFighter beast) { if (!_dead.Contains(beast)) _dead.Add(beast); }

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            if (striker == _self && victim.Fighter.IsDead && victim.TryGetComponent(out BeastFighter beast)) Knows(beast);
        }

        private void Update()
        {
            if (_now != null)
            {
                if (player.Labours) return;
                if (!_now.CutShort || _next.HasEyesShut) Done++;
                if (_next.HasEyesShut && !_wished && !Spoils.HasKnife(player.Pack) && !talk.Busy) { _wished = true; talk.Murmur(HuntWords.NoKnife); }
                _now = null;
            }
            _next = null;
            if (_dead.Count > 0)
            {
                _calm = Fights() ? 0f : _calm + Time.deltaTime;
                if (_calm > Calm && !GameTime.Paused && !player.KeepsSword && !player.Rides && !player.Sits && !player.Works && !player.Labours && !player.PicksUp && !talk.Busy && !_self.Fighter.IsDead) Looks();
            }
            talk.OfferAside(this, _next == null ? "" : _next.HasEyesShut ? HuntWords.TakesPelt : HuntWords.ShutsEyes);
        }

        /// <summary>The nearest of those he has killed; one he has begun with, its eyes shut, comes before another that lies beside it.</summary>
        private void Looks()
        {
            bool knife = Spoils.HasKnife(player.Pack);
            float best = Near;
            for (int i = _dead.Count - 1; i >= 0; i--)
            {
                BeastFighter one = _dead[i];
                if (one == null || !one.IsDead || one.IsFlayed) { _dead.RemoveAt(i); continue; }
                if (one.HasEyesShut && !knife) continue;
                Vector3 to = one.transform.position - player.transform.position;
                if (to.magnitude >= Near || Mathf.Abs(to.y) >= Level) continue;
                float far = one.HasEyesShut ? to.magnitude - Near : to.magnitude;
                if (far < best) (best, _next) = (far, one);
            }
        }

        private void Begins()
        {
            if (!talk.IsAsideOf(this) || _next == null) return;
            if (_next.HasEyesShut) { if (flaying.Begin(_next)) talk.OfferAside(this, ""); else _dead.Remove(_next); return; }
            if (!EyesShut.Finds(_next, out Vector3 side)) { _dead.Remove(_next); return; } // no room to kneel there
            var service = new EyesShut(player, _next, side, cameraRig, hud);
            if (!player.Begin(service)) return;
            _now = service;
            talk.OfferAside(this, "");
        }

        /// <summary>One of them is still after him.</summary>
        private bool Fights()
        {
            if (player.IsAttacked) return true;
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Target == _self && !all[i].Fighter.IsOut) return true;
            return false;
        }
    }
}
