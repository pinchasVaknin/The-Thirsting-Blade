using Game.Core;
using UnityEngine;

namespace Game
{
    /// <summary>The small life of a bear or a wolf: it looks about, shifts its weight, plays with its ears and its tail. Large things (sniffing the ground, listening) are acts.</summary>
    internal sealed class BeastIdle
    {
        private readonly System.Random _chance;
        private readonly bool _bear;
        private float _time, _nextLook = 2f, _nextShift = 4f, _nextEar, _nextSwish = 2f, _downGoal, _lookGoal, _shiftGoal, _downSpeed, _lookSpeed, _shiftSpeed, _flick, _strike;
        private int _ear;

        /// <summary>Degrees the neck goes down, and turns to the right.</summary>
        public float Down, Look;
        /// <summary>-1 stands on the left legs, 1 on the right ones.</summary>
        public float Shift;
        /// <summary>-1..1: the tail strikes.</summary>
        public float Swish;
        /// <summary>Degrees each ear is turned outwards.</summary>
        public readonly float[] Ears = new float[2];

        public BeastIdle(BeastKind kind, int seed) => (_bear, _chance) = (kind == BeastKind.Bear, new System.Random(seed));

        private float Between(float a, float b) => a + (b - a) * (float)_chance.NextDouble();

        /// <param name="calm">1 standing with nothing else to do, 0 on the move.</param>
        /// <param name="stranger">Where somebody is who is worth a look, degrees to the right; NaN if nobody.</param>
        public void Tick(float calm, float stranger, float dt)
        {
            _time += dt;
            bool stands = calm > .85f;
            if (!stands) { _downGoal = _shiftGoal = 0f; _lookGoal = 0f; _nextLook = Mathf.Max(_nextLook, _time + 1.5f); _nextShift = Mathf.Max(_nextShift, _time + 3f); }
            else if (_time > _nextLook)
            {
                _downGoal = _bear ? Between(-6f, 16f) : Between(-6f, 10f);
                _lookGoal = _chance.NextDouble() < .35 ? 0f : Between(-44f, 44f);
                _nextLook = _time + Between(1.8f, 5f);
            }
            if (!float.IsNaN(stranger)) (_downGoal, _lookGoal) = (stands ? -4f : 0f, Mathf.Clamp(stranger, -64f, 64f));
            if (stands && _time > _nextShift) { _shiftGoal = _chance.NextDouble() < .3 ? 0f : Between(.6f, 1f) * (_shiftGoal > 0f ? -1f : 1f); _nextShift = _time + Between(4f, 9f); }
            // A head is heavy, that of a bear more so.
            float slow = _bear ? .62f : .34f;
            Down = Mathf.SmoothDamp(Down, _downGoal, ref _downSpeed, stands ? slow : .3f, 80f, dt);
            Look = Mathf.SmoothDamp(Look, _lookGoal, ref _lookSpeed, stands ? slow : .3f, _bear ? 75f : 150f, dt);
            Shift = Mathf.SmoothDamp(Shift, _shiftGoal, ref _shiftSpeed, stands ? .7f : .25f, 2f, dt);

            if (_time > _nextEar) { _flick = 1f; _ear = _chance.Next(2); _nextEar = _time + Between(.9f, 4f); }
            if (_time > _nextSwish) { _strike = 1f; _nextSwish = _time + Between(3f, 9f); }
            _flick = Mathf.MoveTowards(_flick, 0f, dt * 3.6f);
            _strike = Mathf.MoveTowards(_strike, 0f, dt * .55f);
            for (int i = 0; i < 2; i++) Ears[i] = 4f * Mathf.Sin(_time * .8f + i * 1.9f) + (i == _ear ? (_bear ? 20f : 34f) * Mathf.Sin(_flick * Mathf.PI) : 0f);
            Swish = Mathf.Sin(_strike * Mathf.PI * 3f) * Mathf.Sin(_strike * Mathf.PI) * calm;
        }
    }
}
