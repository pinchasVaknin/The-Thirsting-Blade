using UnityEngine;

namespace Game
{
    /// <summary>What the player wants this frame, whatever device (or test bot) it came from.</summary>
    public struct PlayerIntent
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Run;
        /// <summary>The grip is closed: sweeping the hand now cuts.</summary>
        public bool Grip;
        /// <summary>Pull a cut back before it falls.</summary>
        public bool Feint;
        /// <summary>The same button is kept down: the cut is held back (<see cref="Core.Charging"/>).</summary>
        public bool HoldsBack;
        /// <summary>Lays out his bag, or packs it up.</summary>
        public bool Bag;
        public bool Thrust;
        public bool Dodge;
        public bool Kick;
        public bool ToggleSword;
        /// <summary>Takes the bow in hand, or puts it away.</summary>
        public bool Bow;
        /// <summary>For the horse.</summary>
        public bool Whistle;
        public bool Talk;
        /// <summary>The same key is kept down.</summary>
        public bool HoldsTalk;
        public bool Skip;
        /// <summary>Begins or ends going stooped.</summary>
        public bool Stoop;
    }

    public interface IPlayerIntentSource
    {
        PlayerIntent Read();
    }
}
