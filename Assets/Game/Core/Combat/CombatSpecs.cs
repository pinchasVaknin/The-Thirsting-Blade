namespace Game.Core
{
    /// <summary>Immutable numbers describing how a weapon handles. Seconds and points.</summary>
    public sealed class WeaponSpec
    {
        public float Damage { get; set; } = 11f;
        public float ThrustDamage { get; set; } = 13f;
        /// <summary>How hard a cut shakes the balance of whoever receives it.</summary>
        public float GuardPressure { get; set; } = 16f;
        public float StaminaCost { get; set; } = 16f;
        public float Windup { get; set; } = .46f;
        /// <summary>Windup of a cut that flows out of the previous one.</summary>
        public float FlowWindup { get; set; } = .32f;
        /// <summary>Windup of a cut whose blade was already held where the cut begins.</summary>
        public float LoadedWindup { get; set; } = .28f;
        public float FlowStaminaCost { get; set; } = 11f;
        public float Strike { get; set; } = .22f;
        public float Recovery { get; set; } = .42f;
    }

    /// <summary>Immutable numbers describing a fighter's body and training. Seconds and points.</summary>
    public sealed class FighterSpec
    {
        public float Health { get; set; } = 100f;
        public float HealthRegen { get; set; } = 4f;
        public float HealthRegenDelay { get; set; } = 8f;
        public float Stamina { get; set; } = 100f;
        public float StaminaRegen { get; set; } = 24f;
        public float StaminaRegenDelay { get; set; } = .7f;
        public float Balance { get; set; } = 100f;
        public float BalanceRegen { get; set; } = 11f;
        public float BalanceRegenDelay { get; set; } = 1.8f;
        public float ParryWindow { get; set; } = .20f;
        public float ParryCooldown { get; set; } = .45f;
        public float HitStagger { get; set; } = .30f;
        public float ParriedStagger { get; set; } = .75f;
        public float ParriedBalanceLoss { get; set; } = 34f;
        /// <summary>How long a fighter who lost balance stands open to a decisive cut.</summary>
        public float OpenTime { get; set; } = 1.7f;
        public float DecisiveFactor { get; set; } = 2f;
        public float DecisiveStagger { get; set; } = .9f;
        public float ClashRecoil { get; set; } = .34f;
        public float ClashBalanceLoss { get; set; } = 10f;
        /// <summary>After a parry, how long an instant answer from any line is possible.</summary>
        public float RiposteTime { get; set; } = .8f;
        /// <summary>Trained fighters can parry a whole chain by moving a raised guard in rhythm with it.</summary>
        public bool ShiftParry { get; set; }
        public float BlockedRecoil { get; set; } = .55f;
        public float DodgeTime { get; set; } = .42f;
        public float DodgeCost { get; set; } = 20f;
        /// <summary>Share of the dodge, from its start, during which blades miss.</summary>
        public float DodgeSafeShare { get; set; } = .65f;
        /// <summary>A windup may be turned into a feint until this share of it has passed.</summary>
        public float FeintShare { get; set; } = .65f;
        /// <summary>Wounded down to this share of health he gives up, alive, however hard the blow was; 0 for whoever fights to the death.</summary>
        public float YieldsBelow { get; set; }
        /// <summary>A wound neither takes from him a blow that has begun nor holds one back; only lost balance does.</summary>
        public bool Stubborn { get; set; }
        public float KickCost { get; set; } = 30f;
        /// <summary>What a kick does to whoever gets it: no wound, but he is thrown back and has to find his feet.</summary>
        public float KickBalanceLoss { get; set; } = 34f;
        public float KickStagger { get; set; } = 1.6f;
        /// <summary>What it costs to turn an arrow aside.</summary>
        public float ArrowCost { get; set; } = 12f;
    }
}
