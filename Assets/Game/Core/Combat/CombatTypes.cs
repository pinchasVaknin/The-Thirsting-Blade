namespace Game.Core
{
    public enum CombatState { Idle, Windup, Strike, Recovery, Guard, Dodge, Stagger, Dead }

    public enum BodyZone { Head, Torso, Arms, Legs }

    public enum StrikeOutcome { Ignored, Evaded, Hit, Blocked, Parried, GuardBroken, Clashed, Decisive }

    /// <summary>One blade contact, as reported by whoever detected it in the world.</summary>
    public readonly struct StrikeContact
    {
        public StrikeContact(BladeLine line, float damage, float guardPressure, BodyZone zone, bool fromFront)
        {
            Line = line;
            Damage = damage;
            GuardPressure = guardPressure;
            Zone = zone;
            FromFront = fromFront;
        }

        public BladeLine Line { get; }
        public float Damage { get; }
        public float GuardPressure { get; }
        public BodyZone Zone { get; }
        public bool FromFront { get; }
    }
}
