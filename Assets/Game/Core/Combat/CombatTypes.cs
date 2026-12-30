namespace Game.Core
{
    public enum CombatState
    {
        Idle, Windup, Strike, Recovery, Guard, Dodge, Stagger, Dead,
        /// <summary>Alive, but too badly wounded to go on: he is out of the fight.</summary>
        Beaten,
        /// <summary>One foot is off the ground, on its way into somebody.</summary>
        Kick,
        /// <summary>A cut is held back while the steel grows hot (<see cref="Charging"/>).</summary>
        Load
    }

    public enum BodyZone { Head, Torso, Arms, Legs }

    public enum StrikeOutcome { Ignored, Evaded, Hit, Blocked, Parried, GuardBroken, Clashed, Decisive }

    /// <summary>One blade contact, as reported by whoever detected it in the world.</summary>
    public readonly struct StrikeContact
    {
        public StrikeContact(BladeLine line, float damage, float guardPressure, BodyZone zone, bool fromFront, bool burning = false)
        {
            Burning = burning;
            Line = line;
            Damage = damage;
            GuardPressure = guardPressure;
            Zone = zone;
            FromFront = fromFront;
        }

        /// <summary>It was held back until the steel was hot.</summary>
        public bool Burning { get; }
        public BladeLine Line { get; }
        public float Damage { get; }
        public float GuardPressure { get; }
        public BodyZone Zone { get; }
        public bool FromFront { get; }
    }
}
