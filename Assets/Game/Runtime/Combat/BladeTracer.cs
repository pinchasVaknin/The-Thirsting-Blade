using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Sweeps the live blade between frames, so a fast cut cannot skip through an opponent at a low frame rate.</summary>
    [RequireComponent(typeof(SwordAnimator))]
    public sealed class BladeTracer : MonoBehaviour
    {
        private const int Steps = 6;
        private const float BladeThickness = .05f;

        private Combatant _self;
        private SwordAnimator _sword;
        private Vector3 _lastBase, _lastTip;
        private bool _wasLive;

        private void Awake()
        {
            _self = GetComponent<Combatant>();
            _sword = GetComponent<SwordAnimator>();
            _sword.Posed += Trace;
        }

        private void Trace()
        {
            Vector3 bladeBase = _sword.BladeBase, tip = _sword.BladeTip;
            if (_self.Fighter.BladeIsLive && _wasLive) Sweep(bladeBase, tip);
            _wasLive = _self.Fighter.BladeIsLive;
            _lastBase = bladeBase;
            _lastTip = tip;
        }

        private void Sweep(Vector3 bladeBase, Vector3 tip)
        {
            for (int i = 1; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                Vector3 a = Vector3.Lerp(_lastBase, bladeBase, t), b = Vector3.Lerp(_lastTip, tip, t);
                foreach (Combatant other in Combatant.All)
                {
                    if (!_self.CanCut(other) || _self.DistanceTo(other) > 3f) continue;
                    if (!FindContact(_self, other, a, b, BladeThickness, out BodyZone zone, out Vector3 point)) continue;
                    _self.Strike(other, zone, point);
                    return;
                }
            }
        }

        /// <summary>Steel meets steel first when the opponent guards the right line; otherwise the blade reaches the body.</summary>
        public static bool FindContact(Combatant striker, Combatant other, Vector3 a, Vector3 b, float thickness, out BodyZone zone, out Vector3 point)
        {
            zone = BodyZone.Torso;
            bool guarded = other.Fighter.State == CombatState.Guard && BladeLines.Covers(other.Fighter.Line, striker.Fighter.Line);
            if (guarded && other.TryGetComponent(out SwordAnimator theirs) &&
                BladeGeometry.SegmentDistance(a, b, theirs.BladeBase, theirs.BladeTip, out point) < thickness) return true;
            return other.GetComponent<ITouchable>().Touches(a, b, out zone, out point);
        }
    }
}
