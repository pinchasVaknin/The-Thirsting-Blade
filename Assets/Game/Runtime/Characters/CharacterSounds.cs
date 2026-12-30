using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Footsteps by distance walked, plus the sword leaving the scabbard and cutting air.</summary>
    [RequireComponent(typeof(Combatant), typeof(AudioSource))]
    public sealed class CharacterSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip[] swings;
        [SerializeField] private AudioClip draw;

        private Combatant _combatant;
        private AudioSource _source;
        private float _walked;
        private bool _wasDrawn;

        private void Awake()
        {
            _combatant = GetComponent<Combatant>();
            _source = GetComponent<AudioSource>();
            _combatant.Fighter.StateChanged += OnStateChanged;
        }

        private void Update()
        {
            if (_combatant.SwordDrawn && !_wasDrawn) _source.PlayOneShot(draw, .6f);
            _wasDrawn = _combatant.SwordDrawn;

            float speed = _combatant.Motor.Velocity.magnitude;
            _walked += speed * Time.deltaTime;
            if (_walked < Mathf.Lerp(.72f, 1.35f, speed / 4.5f)) return;
            _walked = 0f;
            _source.PlayOneShot(steps[Random.Range(0, steps.Length)], Mathf.Lerp(.12f, .35f, speed / 4.5f));
        }

        /// <summary>A foot set down hard: heard by whoever does not see him.</summary>
        public void Stamp() => _source.PlayOneShot(steps[Random.Range(0, steps.Length)], 1f);

        private void OnStateChanged(CombatState state)
        {
            if (state == CombatState.Kick) { _source.pitch = .72f; _source.PlayOneShot(swings[0], .4f); return; }
            if (state != CombatState.Strike) return;
            // Each cut that flows sounds a step higher.
            _source.pitch = _combatant.Fighter.Burns ? .7f : 1f + .09f * _combatant.Fighter.Flow;
            _source.PlayOneShot(swings[Random.Range(0, swings.Length)], .6f);
        }
    }
}
