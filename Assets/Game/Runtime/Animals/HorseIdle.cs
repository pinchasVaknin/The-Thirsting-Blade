using UnityEngine;

namespace Game
{
    /// <summary>The small life of a horse: it looks about, sniffs at the ground and chews, plays with its ears, strikes with its tail and rests one hind leg on the toe.</summary>
    internal sealed class HorseIdle
    {
        private readonly System.Random _chance;
        private float _time, _nextHead = 3f, _nextRest = 5f, _nextEar, _nextSwish = 2f;
        private float _downGoal, _lookGoal, _downSpeed, _lookSpeed, _restGoal, _flick, _strike;
        private int _ear;

        /// <summary>Degrees the neck goes down, and turns to the right.</summary>
        public float Down, Look;
        /// <summary>-1 rests the left hind leg, 1 the right one.</summary>
        public float Rest;
        /// <summary>-1..1 the jaw, the strike of the tail.</summary>
        public float Chews, Strike;
        public readonly float[] Ears = new float[2];
        /// <summary>-1 or 1: this hind leg hurts, and it stands on the other one. 0 for a sound horse.</summary>
        public float Hurts;
        /// <summary>Somebody sits on it: it does not graze or doze.</summary>
        public bool Attentive;

        public HorseIdle(int seed) => _chance = new System.Random(seed);

        private float Between(float a, float b) => a + (b - a) * (float)_chance.NextDouble();

        /// <summary>It puts its head down to the grass, for so many seconds.</summary>
        public void Graze(float seconds) => (_downGoal, _lookGoal, _nextHead) = (104f, 6f, _time + seconds);

        /// <param name="calm">1 standing, 0 on the move.</param>
        /// <param name="stranger">Where somebody is who is worth a look, degrees to the right; NaN if nobody.</param>
        public void Tick(float calm, float stranger, float dt)
        {
            _time += dt;
            bool stands = calm > .9f;
            if (!stands) { _downGoal = 0f; _lookGoal = 0f; _nextHead = Mathf.Max(_nextHead, _time + 2.5f); _nextRest = Mathf.Max(_nextRest, _time + 5f); _restGoal = 0f; }
            else if (!float.IsNaN(stranger)) { _downGoal = -8f; _lookGoal = Mathf.Clamp(stranger, -62f, 62f); }
            else if (_time > _nextHead)
            {
                bool grazes = _chance.NextDouble() < .4;
                _downGoal = grazes ? Between(100f, 106f) : Between(-6f, 14f);
                _lookGoal = grazes ? Between(-12f, 12f) : _chance.NextDouble() < .5 ? 0f : Between(-45f, 45f);
                _nextHead = _time + (grazes ? Between(6f, 11f) : Between(3f, 7f));
            }
            if (stands && _time > _nextRest)
            {
                _restGoal = _restGoal != 0f ? 0f : _chance.NextDouble() < .5 ? -1f : 1f;
                _nextRest = _time + (_restGoal != 0f ? Between(9f, 16f) : Between(4f, 9f));
            }
            if (Attentive) (_downGoal, _lookGoal, _restGoal, _nextRest) = (Mathf.Min(_downGoal, 4f), 0f, 0f, _time + 4f);
            if (Hurts != 0f) _restGoal = Hurts;
            // A head is heavy: it gathers speed and comes to rest.
            Down = Mathf.SmoothDamp(Down, _downGoal, ref _downSpeed, stands ? .75f : .35f, 95f, dt);
            Look = Mathf.SmoothDamp(Look, _lookGoal, ref _lookSpeed, stands ? .5f : .3f, 110f, dt);
            Rest = Mathf.MoveTowards(Rest, _restGoal, dt * (stands ? 1.1f : 3.5f));
            Chews = Mathf.Clamp01((Down - 60f) / 25f) * Mathf.Sin(_time * 8.5f);

            if (_time > _nextEar) { _flick = 1f; _ear = _chance.Next(2); _nextEar = _time + Between(1f, 4.5f); }
            if (_time > _nextSwish) { _strike = 1f; _nextSwish = _time + Between(2.5f, 8f); }
            _flick = Mathf.MoveTowards(_flick, 0f, dt * 4f);
            _strike = Mathf.MoveTowards(_strike, 0f, dt * .6f);
            for (int i = 0; i < 2; i++) Ears[i] = 5f * Mathf.Sin(_time * .7f + i * 1.7f) + (i == _ear ? 34f * Mathf.Sin(_flick * Mathf.PI) : 0f);
            Strike = Mathf.Sin(_strike * Mathf.PI * 3f) * Mathf.Sin(_strike * Mathf.PI) * Mathf.Lerp(.35f, 1f, calm);
        }
    }
}
