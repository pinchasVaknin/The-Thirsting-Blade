using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Once a fight with animals is over, all of it, Ren may go to one he has killed: with E he shuts its eyes (<see cref="EyesShut"/>). Nothing begins by itself, the user does not want to be led from one to the next.
    /// Later, with the knife of the hunter, the same key goes on from there: first the eyes, then the knife.
    /// </summary>
    public sealed class LastServices : MonoBehaviour
    {
        private const float Calm = 1.8f, Near = 2.4f, Level = 1.5f;

        [SerializeField] private PlayerController player;
        [SerializeField] private TalkDirector talk;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Hud hud;

        private readonly List<BeastFighter> _dead = new List<BeastFighter>();
        private Combatant _self;
        private EyesShut _now;
        private BeastFighter _next;
        private float _calm;

        /// <summary>What he is doing just now, or null.</summary>
        public EyesShut Now => _now;
        /// <summary>For how many he has done it.</summary>
        public int Done { get; private set; }

        private void Awake()
        {
            _self = player.GetComponent<Combatant>();
            talk.AsideTaken += Begins;
        }
        private void OnEnable() => Combatant.BladeContact += OnContact;
        private void OnDisable() => Combatant.BladeContact -= OnContact;

        private void OnContact(Combatant striker, Combatant victim, StrikeOutcome outcome, Vector3 point)
        {
            if (striker == _self && victim.Fighter.IsDead && victim.TryGetComponent(out BeastFighter beast) && !_dead.Contains(beast)) _dead.Add(beast);
        }

        private void Update()
        {
            if (_now != null)
            {
                if (player.Labours) return;
                if (!_now.CutShort || _next.HasEyesShut) Done++;
                _now = null;
            }
            _next = null;
            if (_dead.Count > 0)
            {
                _calm = Fights() ? 0f : _calm + Time.deltaTime;
                if (_calm > Calm && !GameTime.Paused && !player.KeepsSword && !player.Rides && !player.Sits && !player.Works && !player.Labours && !player.PicksUp && !talk.Busy && !_self.Fighter.IsDead) Looks();
            }
            talk.OfferAside(this, _next != null ? HuntWords.ShutsEyes : "");
        }

        /// <summary>The nearest of those he has killed.</summary>
        private void Looks()
        {
            float best = Near;
            for (int i = _dead.Count - 1; i >= 0; i--)
            {
                BeastFighter one = _dead[i];
                if (one == null || !one.IsDead || one.HasEyesShut) { _dead.RemoveAt(i); continue; }
                Vector3 to = one.transform.position - player.transform.position;
                if (to.magnitude < best && Mathf.Abs(to.y) < Level) (best, _next) = (to.magnitude, one);
            }
        }

        private void Begins()
        {
            if (!talk.IsAsideOf(this) || _next == null) return;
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
