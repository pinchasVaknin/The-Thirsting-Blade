using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Something a blade can reach: a body, or what stands in for one.</summary>
    public interface ITouchable
    {
        /// <summary>True when the blade segment touches it. Reports where, and which part.</summary>
        bool Touches(Vector3 bladeBase, Vector3 bladeTip, out BodyZone zone, out Vector3 point);

        /// <summary>The bone an arrow sticks in that came in here.</summary>
        Transform Nearest(Vector3 point);
    }
}
