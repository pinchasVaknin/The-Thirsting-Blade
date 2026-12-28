using System;
using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>Lets a kick land where the foot really is, and whoever is thrown back by it falls against those behind him.</summary>
    [RequireComponent(typeof(Combatant), typeof(SwordAnimator)), DefaultExecutionOrder(101)] // after the body has taken its pose
    public sealed class Kicker : MonoBehaviour
    {
        /// <summary>He is thrown at this speed, which dies away within a second: some two metres.</summary>
        private const float Speed = 14.5f, Stumbles = .7f, Bumps = .92f, Near = 2.2f;

        [SerializeField] private AudioClip thud;

        private Combatant _self, _thrown;
        private SwordAnimator _body;
        private Vector3 _from, _way;
        private float _left;
        private bool _was;

        /// <summary>(who was kicked, whom he fell against or null).</summary>
        public static event Action<Combatant, Combatant> Landed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Landed = null;

        private void Awake() => (_self, _body) = (GetComponent<Combatant>(), GetComponent<SwordAnimator>());

        private void LateUpdate()
        {
            if (_left > 0f) Stumble();
            Vector3 sole = _body.KickingSole;
            bool live = _self.Fighter.FootIsLive;
            if (live && _was) Reach(sole);
            (_was, _from) = (live, sole);
        }

        private void Reach(Vector3 sole)
        {
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                Combatant other = all[i];
                if (!_self.IsEnemyOf(other) || other.Fighter.IsOut || _self.DistanceTo(other) > Near) continue;
                if (!other.TryGetComponent(out ITouchable body)) continue;
                if (!body.Touches(_body.KickingKnee, sole, out _, out Vector3 point) && !body.Touches(_from, sole, out _, out point)) continue;
                _self.Fighter.KickLanded();
                if (_self.KickInto(other, Speed) != StrikeOutcome.Hit) return;
                AudioSource.PlayClipAtPoint(thud, point, .9f);
                (_thrown, _left) = (other, Stumbles);
                _way = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up).normalized;
                Landed?.Invoke(other, null);
                return;
            }
        }

        private void Stumble()
        {
            _left -= Time.deltaTime;
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                Combatant other = all[i];
                if (other == _self || other == _thrown || other.Fighter.IsOut || !other.IsEnemyOf(_self) || _thrown.DistanceTo(other) > Bumps) continue;
                if (Vector3.Dot(Vector3.ProjectOnPlane(other.transform.position - _thrown.transform.position, Vector3.up).normalized, _way) < .35f) continue;
                _thrown.StumblesInto(other, _way);
                Landed?.Invoke(_thrown, other);
                _left = 0f;
                return;
            }
        }
    }
}
