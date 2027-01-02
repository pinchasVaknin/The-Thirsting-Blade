using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The horse goes down and he with it: out of the saddle to the ground beside it, a moment there, and up on his feet.</summary>
    public sealed class Tumble : PlayerController.ILabour
    {
        private const float Falls = .55f, Lies = 1.15f, Rises = 1.0f;
        private readonly Combatant _self;
        private readonly SwordAnimator _body;
        private readonly Vector3 _from, _to;
        private readonly Quaternion _way;
        private float _time;

        public Tumble(Combatant self, SwordAnimator body, Vector3 from, Vector3 to, Quaternion way) => (_self, _body, _from, _to, _way) = (self, body, from, to, way);

        public bool Goes(float dt)
        {
            _time += dt;
            float falls = Mathf.Clamp01(_time / Falls), rises = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Falls + Lies, Falls + Lies + Rises, _time));
            if (_time < Falls + .1f) _self.Motor.Teleport(Vector3.Lerp(_from, _to, Mathf.Sqrt(falls)) + Vector3.up * (.15f * Mathf.Sin(falls * Mathf.PI)), _way);
            else _self.Motor.Move(Vector3.zero);
            _body.Bends = Posture.StruckDown(Mathf.SmoothStep(0f, 1f, falls), 0f, Mathf.Sin(Time.time * 5f), .3f * Mathf.Sin(Time.time * 2f));
            _body.Seated = Mathf.Min(1f, falls * 2f) * (1f - rises);
            _body.OnTheGround = rises < .5f;
            if (rises < 1f) return true;
            _body.OnTheGround = false;
            return false;
        }
    }
}
