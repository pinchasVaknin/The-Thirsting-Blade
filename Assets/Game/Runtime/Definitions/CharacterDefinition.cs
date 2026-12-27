using Game.Core;
using UnityEngine;

namespace Game
{
    public enum Faction { Player, Bandit, Villager }

    /// <summary>A fighter as data: body, movement, and (for enemies) senses and fighting style.</summary>
    [CreateAssetMenu(menuName = "Game/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string displayName = "Ronin";
        public Faction faction = Faction.Bandit;
        public WeaponDefinition weapon;

        [Header("Body")]
        public float health = 100f;
        public float stamina = 100f;
        public float balance = 100f;
        public float parryWindow = .20f;
        [Tooltip("Can parry a chain by moving a raised guard in rhythm.")] public bool shiftParry;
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
        public float minPause = .9f;
        public float maxPause = 2.3f;

        public FighterSpec ToFighterSpec() => new FighterSpec { Health = health, Stamina = stamina, ParryWindow = parryWindow, Balance = balance, ShiftParry = shiftParry };

        public AwarenessSpec ToAwarenessSpec() => new AwarenessSpec { NoticeRange = noticeRange, PersonalSpace = personalSpace, WarningTime = warningTime };

        public DuelStyle ToDuelStyle() => new DuelStyle
        {
            GuardSkill = guardSkill, ReactionTime = reactionTime, FeintChance = feintChance, FlowChance = flowChance, MinPause = minPause, MaxPause = maxPause
        };
    }
}
