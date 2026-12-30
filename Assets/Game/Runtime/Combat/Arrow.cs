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

        private static LastMoment _moment = new LastMoment();

        private Combatant _archer, _mark;
        private Vector3 _speed, _spin;
        private Vector3[] _bases = new Vector3[16], _tips = new Vector3[16];
        private bool _flies, _tumbles, _slows;
        private float _time;
        private AudioClip _sticks;

        /// <summary>(victim or null, turned aside) when an arrow has come to its end; for the tools.</summary>
        public static event System.Action<Combatant, bool> Ended;

        /// <summary>Time runs slowly for this one, which comes from so many degrees aside of where he looks; for the tools.</summary>
        public static event System.Action<Arrow, float> Slowed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => (Ended, Slowed, _moment) = (null, null, new LastMoment());

        public bool Flies => _flies;
        /// <summary>Ren has shot it: it stays where it has come to rest until he takes it back.</summary>
        public bool IsRens { get; private set; }
        public bool Rests => gameObject.activeInHierarchy && !_flies && !_tumbles;
        private const float KeepsRens = 900f, RensFarAway = 140f;
        private float _damage = Damage, _falls = ArrowFlight.Falls;

        /// <summary>Ren shoots: straight where he looks, as fast and as hard as he has drawn.</summary>
        public void Fly(Combatant archer, Vector3 from, Vector3 at, float power, AudioClip sticks)
        {
            Shoot(archer, null, from, at, sticks);
            (IsRens, _damage, _falls) = (true, RenShot.Hurts(power), RenShot.Falls);
            Vector3 way = (at - from).normalized;
            _speed = Vector3.RotateTowards(way, Vector3.up, RenShot.Tilt * Mathf.Deg2Rad, 0f) * RenShot.Speed(power);
            transform.rotation = Quaternion.LookRotation(_speed);
        }

        /// <summary>It is in his hand again, or gone.</summary>
        public void TakenBack() { transform.SetParent(null); gameObject.SetActive(false); }

        public void Shoot(Combatant archer, Combatant mark, Vector3 from, Vector3 at, AudioClip sticks)
        {
            (_archer, _mark, _sticks, _flies, _tumbles, _slows, _time) = (archer, mark, sticks, true, false, false, 0f);
            (IsRens, _damage, _falls) = (false, Damage, ArrowFlight.Falls);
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
                if (_time > (IsRens ? KeepsRens : Stays)) gameObject.SetActive(false);
                return;
            }
            Vector3 from = transform.position;
            _speed += Vector3.down * (_falls * dt);
            Vector3 to = from + _speed * dt, way = _speed.normalized;
            transform.SetPositionAndRotation(to, Quaternion.LookRotation(way));
            if (Meets(from, to, way)) { NoLongerSlow(); return; }
            Remember();
            if (Physics.Linecast(from, to + way * Half, out RaycastHit wall, Layers.Scenery, QueryTriggerInteraction.Ignore)) { NoLongerSlow(); Stick(wall.point - way * (Half - .07f), null); return; }
            Slow(to + way * Half);
            if (_time * (IsRens ? RenShot.Slowest : ArrowFlight.Speed) > (IsRens ? RensFarAway : FarAway)) { _flies = false; gameObject.SetActive(false); Ended?.Invoke(null, false); }
        }

        /// <summary>The moment before it lands on the player.</summary>
        private void Slow(Vector3 head)
        {
            if (_mark == null || _mark.Definition.faction != Faction.Player || _mark.Fighter.IsDead) { NoLongerSlow(); return; }
            float comes = Comes(head, _mark, out float passes);
            if (!_slows)
            {
                Vector3 from = Vector3.ProjectOnPlane(head - _mark.transform.position, Vector3.up);
                if (comes <= 0f || from.magnitude > LastMoment.Near || passes > LastMoment.Body || InTheWay(head, comes)) return;
                float aside = Vector3.Angle(_mark.transform.forward, from);
                if (!_moment.Begins(Time.time, from.magnitude, passes, aside)) return;
                _slows = true;
                Slowed?.Invoke(this, aside);
            }
            // Asked for anew in every frame, so that it ends with the arrow.
            if (comes > 0f) GameTime.SlowMotion(LastMoment.Pace, .08f); else NoLongerSlow();
        }

        private void NoLongerSlow()
        {
            if (_slows) _moment.Ends(Time.time);
            _slows = false;
        }

        /// <summary>Seconds until it is nearest to him if both go on as they do, and how near that is.</summary>
        private float Comes(Vector3 head, Combatant one, out float passes)
        {
            Vector3 to = Vector3.ProjectOnPlane(one.transform.position - head, Vector3.up), speed = Vector3.ProjectOnPlane(_speed - one.Motor.Velocity, Vector3.up);
            float comes = Vector3.Dot(to, speed) / Mathf.Max(.01f, speed.sqrMagnitude);
            passes = (to - speed * comes).magnitude;
            return comes;
        }

        /// <summary>A tree, a cart or somebody else will have it.</summary>
        private bool InTheWay(Vector3 head, float comes)
        {
            if (Physics.Linecast(head, _mark.transform.position + Vector3.up * 1.2f, Layers.Scenery, QueryTriggerInteraction.Ignore)) return true;
            var all = Combatant.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == _mark || all[i] == _archer || all[i].Fighter.IsOut) continue;
                float before = Comes(head, all[i], out float passes);
                if (before > 0f && before < comes && passes < LastMoment.Body) return true;
            }
            return false;
        }

        private bool Meets(Vector3 from, Vector3 to, Vector3 way)
        {
            var all = Combatant.All;
            int steps = Mathf.Max(Steps, Mathf.CeilToInt(_speed.magnitude * Time.deltaTime / .1f));
            for (int step = 1; step <= steps; step++)
            {
                float t = step / (float)steps;
                Vector3 head = Vector3.Lerp(from, to, t) + way * Half, behind = Vector3.Lerp(from, to, (step - 1f) / steps) + way * Half;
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
                    if (one.Pierced(_archer, _damage, zone, point, way) != StrikeOutcome.Hit) continue; // it goes past him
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
