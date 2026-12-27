using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Puts a <see cref="Fighter"/> into the world and lets other fighters find it.</summary>
    [RequireComponent(typeof(CharacterMotor))]
    [DefaultExecutionOrder(-50)]
    public sealed class Combatant : MonoBehaviour
    {
        private const float LungeSpeed = 2.6f;
        private static readonly List<Combatant> Living = new List<Combatant>();

        [SerializeField] private CharacterDefinition definition;

        /// <summary>(striker, victim, outcome, contact point) for every blade contact anywhere.</summary>
        public static event Action<Combatant, Combatant, StrikeOutcome, Vector3> BladeContact;

        public static IReadOnlyList<Combatant> All => Living;
        public CharacterDefinition Definition => definition;
        public Fighter Fighter { get; private set; }
        public CharacterMotor Motor { get; private set; }
        /// <summary>The opponent this fighter is squared up to, if any.</summary>
        public Combatant Target { get; set; }
        public bool SwordDrawn { get; set; }
        /// <summary>The blade is out and in the hands; before that nobody can cut or guard with it.</summary>
        public bool BladeReady { get; set; }
        /// <summary>How fast the movement of this moment runs; other than 1 only where frames were deleted or added by hand.</summary>
        public float Pace { get; set; } = 1f;
        /// <summary>How far from the centre the guard is held, 0..1.</summary>
        public float GuardExtent { get; set; } = 1f;
        /// <summary>A blow or its rebound threw this body; the vector is direction and strength.</summary>
        public event Action<Vector3> Jolted;
        /// <summary>This fighter's blade has just stopped a cut.</summary>
        public event Action Met;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Living.Clear();
            BladeContact = null;
        }

        private void Awake()
        {
            Motor = GetComponent<CharacterMotor>();
            Fighter = new Fighter(definition.ToFighterSpec(), definition.weapon.ToSpec());
            Fighter.StateChanged += OnStateChanged;
        }

        private void OnEnable() => Living.Add(this);
        private void OnDisable() => Living.Remove(this);
        private void Update() => Fighter.Tick(Time.deltaTime * Pace);

        public bool IsEnemyOf(Combatant other) =>
            other != this && definition.faction != other.definition.faction && other.definition.faction != Faction.Villager;

        public float DistanceTo(Combatant other)
        {
            Vector3 gap = other.transform.position - transform.position;
            gap.y = 0f;
            return gap.magnitude;
        }

        /// <summary>Called by the blade when it touches <paramref name="victim"/>.</summary>
        public void Strike(Combatant victim, BodyZone zone, Vector3 point)
        {
            Vector3 toStriker = transform.position - victim.transform.position;
            bool fromFront = Vector3.Dot(victim.transform.forward, toStriker.normalized) > .2f;
            StrikeOutcome outcome = victim.Fighter.Receive(Fighter.MakeContact(zone, fromFront));
            Fighter.OnStrikeLanded(outcome);
            if (outcome == StrikeOutcome.Ignored) return;

            // The victim is thrown along the cut, not simply backwards; stopped steel throws the striker back.
            Vector3 back = toStriker.normalized;
            Vector3 along = Fighter.Line.IsThrust ? Vector3.zero : -transform.right * Mathf.Sin(Fighter.Line.Angle * Mathf.Deg2Rad);
            Vector3 thrown = (along * .9f - back).normalized * PushOf(outcome);
            victim.Motor.Push(thrown);
            victim.Jolted?.Invoke(thrown);
            bool met = outcome == StrikeOutcome.Blocked || outcome == StrikeOutcome.Parried;
            if (met) victim.Met?.Invoke();
            // A cut from below is not thrown back but swept off to the side.
            Vector3 aside = met ? victim.transform.right * (1.2f * SwordPoses.Sweeps(victim.Fighter.Line)) : Vector3.zero;
            Vector3 rebound = (back - along * .5f + aside).normalized * ReboundOf(outcome);
            if (rebound != Vector3.zero) { Motor.Push(rebound); Jolted?.Invoke(rebound); }
            BladeContact?.Invoke(this, victim, outcome, point);
        }

        private static float PushOf(StrikeOutcome outcome)
        {
            switch (outcome)
            {
                case StrikeOutcome.Hit: return 1.8f;
                case StrikeOutcome.Blocked: return 1.4f;
                case StrikeOutcome.Clashed: return 1.5f;
                case StrikeOutcome.GuardBroken: return 2f;
                case StrikeOutcome.Decisive: return 3.2f;
                case StrikeOutcome.Parried: return .5f;
                default: return 0f;
            }
        }

        private static float ReboundOf(StrikeOutcome outcome)
        {
            switch (outcome)
            {
                case StrikeOutcome.Blocked: return 1.2f;
                case StrikeOutcome.Clashed: return 1.5f;
                case StrikeOutcome.Parried: return 2.4f;
                default: return 0f;
            }
        }

        private void OnStateChanged(CombatState state)
        {
            if (state == CombatState.Dead) Motor.SetSolid(false);
            if (state != CombatState.Windup && state != CombatState.Strike) return;
            SwordDrawn = true;
            if (state == CombatState.Strike && (Target == null || DistanceTo(Target) > 1.5f)) Motor.Push(transform.forward * LungeSpeed);
        }
    }
}
