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
        /// <summary>He fights from afar, with a bow.</summary>
        public bool AtRange { get; set; }
        /// <summary>Beaten, he is left alone by every blade: the others still fight, and nobody has decided about him.</summary>
        public bool Spared { get; set; }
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

        /// <summary>May this one's blade cut him? Enemies, and comrades who stand in the way.</summary>
        public bool CanCut(Combatant other)
        {
            if (other == this || other.Fighter.IsDead || other.Fighter.IsBeaten && other.Spared) return false;
            return IsEnemyOf(other) || definition.faction == Faction.Bandit && other.definition.faction == Faction.Bandit;
        }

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
            Vector3 thrown = (along * .9f - back).normalized * (PushOf(outcome) * (Fighter.Burns ? 1.5f : 1f));
            victim.Motor.Push(thrown);
            victim.Jolted?.Invoke(thrown);
            if (PushOf(outcome) >= 1.8f) victim.ThrownAgainstComrades(thrown);
            bool met = outcome == StrikeOutcome.Blocked || outcome == StrikeOutcome.Parried;
            if (met) victim.Met?.Invoke();
            // A cut from below is not thrown back but swept off to the side.
            Vector3 aside = met ? victim.transform.right * (1.2f * SwordPoses.Sweeps(victim.Fighter.Line)) : Vector3.zero;
            Vector3 rebound = (back - along * .5f + aside).normalized * ReboundOf(outcome);
            if (rebound != Vector3.zero) { Motor.Push(rebound); Jolted?.Invoke(rebound); }
            BladeContact?.Invoke(this, victim, outcome, point);
        }

        /// <summary>Whoever stands behind a man who is thrown back gets him in the chest.</summary>
        private void ThrownAgainstComrades(Vector3 thrown)
        {
            for (int i = 0; i < Living.Count; i++)
            {
                Combatant other = Living[i];
                if (other == this || other.definition.faction != definition.faction || other.Fighter.IsOut || DistanceTo(other) > 1.25f) continue;
                if (Vector3.Dot((other.transform.position - transform.position).normalized, thrown.normalized) < .5f) continue;
                other.Fighter.Jostle();
                other.Motor.Push(thrown * .6f);
                other.Jolted?.Invoke(thrown * .6f);
            }
        }

        /// <summary>An arrow has reached his body.</summary>
        /// <param name="way">Where it was flying.</param>
        public StrikeOutcome Pierced(Combatant archer, float damage, BodyZone zone, Vector3 point, Vector3 way)
        {
            StrikeOutcome outcome = Fighter.Pierce(damage, zone);
            if (outcome != StrikeOutcome.Hit) return outcome;
            Vector3 thrown = Vector3.ProjectOnPlane(way, Vector3.up).normalized;
            Motor.Push(thrown);
            Jolted?.Invoke(thrown);
            ByArrow = true;
            BladeContact?.Invoke(archer, this, outcome, point);
            ByArrow = false;
            return outcome;
        }

        /// <summary>What <see cref="BladeContact"/> tells of just now was done by an arrow, not by the sword of the archer.</summary>
        public static bool ByArrow { get; private set; }

        /// <summary>His blade was in the way of an arrow.</summary>
        public void TurnedAside(Combatant archer, Vector3 point, Vector3 way)
        {
            Fighter.TurnAside();
            Met?.Invoke();
            Jolted?.Invoke(Vector3.ProjectOnPlane(way, Vector3.up).normalized * .5f);
            BladeContact?.Invoke(archer, this, StrikeOutcome.Blocked, point);
        }

        /// <summary>He drives his sword into somebody who lies there beaten.</summary>
        public void Finish(Combatant victim, Vector3 point)
        {
            StrikeOutcome outcome = victim.Fighter.Receive(Fighter.MakeContact(BodyZone.Torso, false));
            if (outcome != StrikeOutcome.Ignored) BladeContact?.Invoke(this, victim, outcome, point);
        }

        /// <summary>His foot has reached <paramref name="victim"/>.</summary>
        public StrikeOutcome KickInto(Combatant victim, float speed)
        {
            StrikeOutcome outcome = victim.Fighter.ReceiveKick();
            if (outcome != StrikeOutcome.Hit) return outcome;
            Vector3 thrown = Vector3.ProjectOnPlane(victim.transform.position - transform.position, Vector3.up).normalized;
            victim.Motor.Push(thrown * speed);
            victim.Jolted?.Invoke(thrown * 3f);
            Jolted?.Invoke(-thrown * .5f);
            return outcome;
        }

        /// <summary>He is thrown, or goes backwards, and this one is in the way.</summary>
        public void StumblesInto(Combatant other, Vector3 way)
        {
            other.Fighter.Jostle();
            other.Motor.Push(way * 2.6f);
            other.Jolted?.Invoke(way * 2f);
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
            if (state == CombatState.Windup && Fighter.Burns) { Motor.Push(transform.forward * ((Target != null ? Charging.Step(DistanceTo(Target)) : Charging.StepsAlone) * 8.6f)); return; }
            if (state == CombatState.Strike && !Fighter.Burns && (Target == null || DistanceTo(Target) > 1.5f)) Motor.Push(transform.forward * LungeSpeed);
        }
    }
}
