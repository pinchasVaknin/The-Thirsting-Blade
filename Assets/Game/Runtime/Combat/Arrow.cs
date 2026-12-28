using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// An arrow in the air. It flies where it was shot and does what it meets: a blade in its way throws it aside, whoever holds it and whatever he meant to do;
    /// a body, also that of a comrade, is hit; in wood and earth it sticks. There is no luck in it.
    /// </summary>
    [DefaultExecutionOrder(108)] // after the swords have taken their place
    public sealed class Arrow : MonoBehaviour
    {
        public const float Damage = 15f;
        /// <summary>From its middle to the point; and how near to the steel it has to come, metres: the guard, the width of the blade and a little grace.</summary>
        public const float Half = .45f, Reach = .12f;
        private const int Steps = 5;
        private const float Stays = 14f, FarAway = 60f;

        private Combatant _archer;
        private Vector3 _speed, _spin;
        private Vector3[] _bases = new Vector3[16], _tips = new Vector3[16];
        private bool _flies, _tumbles;
        private float _time;
        private AudioClip _sticks;

        /// <summary>(victim or null, turned aside) when an arrow has come to its end; for the tools.</summary>
        public static event System.Action<Combatant, bool> Ended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Ended = null;

        public bool Flies => _flies;

        public void Shoot(Combatant archer, Vector3 from, Vector3 at, AudioClip sticks)
        {
            (_archer, _sticks, _flies, _tumbles, _time) = (archer, sticks, true, false, 0f);
            transform.SetParent(null);
            transform.localScale = Vector3.one;
            Vector3 way = at - from;
            _speed = way.normalized * ArrowFlight.Speed + Vector3.up * ArrowFlight.Lift(way.magnitude);
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(_speed));
            gameObject.SetActive(true);
            Remember();
        }

        private void Remember()
        {
            var all = Combatant.All;
            for (int i = 0; i < all.Count && i < _bases.Length; i++)
                if (all[i].TryGetComponent(out SwordAnimator sword)) (_bases[i], _tips[i]) = (sword.BladeBase, sword.BladeTip);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _time += dt;
            if (!_flies)
            {
                if (_tumbles) Tumble(dt);
                if (_time > Stays) gameObject.SetActive(false);
                return;
            }
            Vector3 from = transform.position;
            _speed += Vector3.down * (ArrowFlight.Falls * dt);
            Vector3 to = from + _speed * dt, way = _speed.normalized;
            transform.SetPositionAndRotation(to, Quaternion.LookRotation(way));
            if (Meets(from, to, way)) return;
            Remember();
            if (Physics.Linecast(from, to + way * Half, out RaycastHit wall, Layers.Scenery, QueryTriggerInteraction.Ignore)) { Stick(wall.point - way * (Half - .07f), null); return; }
            if (_time * ArrowFlight.Speed > FarAway) { _flies = false; gameObject.SetActive(false); Ended?.Invoke(null, false); }
        }

        private bool Meets(Vector3 from, Vector3 to, Vector3 way)
        {
            var all = Combatant.All;
            for (int step = 1; step <= Steps; step++)
            {
                float t = step / (float)Steps;
                Vector3 head = Vector3.Lerp(from, to, t) + way * Half, behind = Vector3.Lerp(from, to, (step - 1f) / Steps) + way * Half;
                for (int i = 0; i < all.Count; i++)
                {
                    Combatant one = all[i];
                    if (one == _archer || one.Fighter.IsDead || one.Fighter.IsBeaten && one.Spared || (one.transform.position - head).sqrMagnitude > 9f) continue;
                    if (i < _bases.Length && one.BladeReady && one.Fighter.State != CombatState.Stagger && one.TryGetComponent(out SwordAnimator sword))
                    {
                        Vector3 low = Vector3.Lerp(_bases[i], sword.BladeBase, t), high = Vector3.Lerp(_tips[i], sword.BladeTip, t);
                        if (BladeGeometry.SegmentDistance(behind, head, low, high, out Vector3 met) < Reach) { Aside(one, met, way); return true; }
                    }
                    if (!one.TryGetComponent(out ITouchable body) || !body.Touches(behind, head, out BodyZone zone, out Vector3 point)) continue;
                    if (one.Pierced(_archer, Damage, zone, point, way) != StrikeOutcome.Hit) continue; // it goes past him
                    Stick(point - way * (Half - .09f), one.TryGetComponent(out HurtBody hurt) ? hurt.Nearest(point) : one.transform);
                    Ended?.Invoke(one, false);
                    return true;
                }
            }
            return false;
        }

        private void Aside(Combatant who, Vector3 point, Vector3 way)
        {
            (_flies, _tumbles, _time) = (false, true, 0f);
            Vector3 side = Vector3.Cross(Vector3.up, way) * (Vector3.Dot(point - who.transform.position, Vector3.Cross(Vector3.up, way)) >= 0f ? 1f : -1f);
            transform.position = point - way * Half;
            _speed = side * Random.Range(2.6f, 4.2f) + Vector3.up * Random.Range(1.6f, 3f) - way * Random.Range(.2f, 1.6f);
            _spin = new Vector3(Random.Range(500f, 900f), Random.Range(-300f, 300f), 0f);
            who.TurnedAside(_archer, point, way);
            Ended?.Invoke(who, true);
        }

        private void Tumble(float dt)
        {
            _speed += Vector3.down * (9.8f * dt);
            Vector3 next = transform.position + _speed * dt;
            transform.Rotate(_spin * dt, Space.Self);
            if (_speed.y < 0f && Physics.Linecast(transform.position + Vector3.up * .3f, next, out RaycastHit ground, Layers.Scenery, QueryTriggerInteraction.Ignore))
            {
                _tumbles = false;
                transform.SetPositionAndRotation(ground.point + ground.normal * .012f, Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, ground.normal), ground.normal));
                return;
            }
            transform.position = next;
        }

        private void Stick(Vector3 at, Transform into)
        {
            (_flies, _time) = (false, 0f);
            transform.position = at;
            if (into != null) transform.SetParent(into, true);
            AudioSource.PlayClipAtPoint(_sticks, at, into != null ? .5f : .9f);
            if (into == null) Ended?.Invoke(null, false);
        }
    }
}
