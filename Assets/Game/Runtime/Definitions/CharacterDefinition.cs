using Game.Core;
using UnityEngine;

namespace Game
{
    public enum Faction { Player, Bandit, Villager, Beast }

    /// <summary>A fighter as data: body, movement, and (for enemies) senses and fighting style.</summary>
    [CreateAssetMenu(menuName = "Game/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string displayName = "Ronin";
        public Faction faction = Faction.Bandit;
        public WeaponDefinition weapon;

        [Header("Body")]
        [Tooltip("Off for a man of straw and wood: no blood, no steel.")] public bool bleeds = true;
        public float health = 100f;
        public float stamina = 100f;
        public float balance = 100f;
        public float parryWindow = .20f;
        [Tooltip("Can parry a chain by moving a raised guard in rhythm.")] public bool shiftParry;
        [Tooltip("A wound does not take from it a blow that has begun; only lost balance does.")] public bool stubborn;
        [Range(0f, .9f), Tooltip("Wounded down to this share of health he gives up alive. 0: he fights to the death.")] public float yieldsBelow;
        [Tooltip("Points of health that come back in a second once nobody has touched him for a while. Against several at once wounds that heal would undo everything.")] public float heals = 4f;
        public float walkSpeed = 1.55f;
        public float runSpeed = 4.4f;
        public float duelSpeed = 1.75f;

        [Header("Senses")]
        public float noticeRange = 16f;
        public float personalSpace = 7f;
        public float warningTime = 3.5f;

        [Header("Fighting style")]
        [Range(0f, 1f)] public float guardSkill = .6f;
        [Range(.1f, .6f)] public float reactionTime = .20f;
        [Range(0f, 1f)] public float feintChance = .12f;
        [Range(0f, 1f)] public float flowChance = .45f;
        [Range(0f, 8f), Tooltip("How much sooner he strikes at a back or at somebody who is busy.")] public float opportunism = 2f;
        [Range(0f, 1f), Tooltip("How eagerly he goes round to where nobody else stands.")] public float flanks = .6f;
        public float minPause = .9f;
        public float maxPause = 2.3f;

        public FighterSpec ToFighterSpec() => new FighterSpec { Stubborn = stubborn, Health = health, Stamina = stamina, ParryWindow = parryWindow, Balance = balance, HealthRegen = heals, ShiftParry = shiftParry, YieldsBelow = yieldsBelow };

        public AwarenessSpec ToAwarenessSpec() => new AwarenessSpec { NoticeRange = noticeRange, PersonalSpace = personalSpace, WarningTime = warningTime };

        private float Longer => weapon.bladeLength - .72f;

        public DuelStyle ToDuelStyle() => new DuelStyle
        {
            GuardSkill = guardSkill, ReactionTime = reactionTime, FeintChance = feintChance, FlowChance = flowChance, MinPause = minPause, MaxPause = maxPause, Opportunism = opportunism, Flanks = flanks,
            // Whoever has the longer weapon keeps the longer distance.
            StrikeRange = 2.1f + Longer, HoldRange = 2.7f + Longer, PressRange = 1.5f + Longer
        };
    }
}
