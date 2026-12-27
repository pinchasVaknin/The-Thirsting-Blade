using UnityEngine;

namespace Game
{
    /// <summary>
    /// The feet of a duellist. Each stays planted where it stands until the body has moved off it, then steps to its place in the stance.
    /// The hips can therefore keep facing the opponent whichever way the fighter moves.
    /// </summary>
    public sealed class Footwork
    {
        private const float StepTime = .24f;
        private const float Drift = .13f;
        private const float TurnDrift = 24f;
        private const float Lift = .045f;

        // Left foot behind with its toes turned out a little, right foot in front.
        private static readonly Vector3[] Stance = { new Vector3(-.12f, 0f, -.25f), new Vector3(.11f, 0f, .23f) };
        private static readonly float[] Toes = { -24f, 4f };

        private readonly Vector3[] _place = new Vector3[2], _from = new Vector3[2];
        private readonly float[] _yaw = new float[2], _fromYaw = new float[2], _step = { 1f, 1f };
        private Vector3 _lastRoot, _velocity;
        private int _leading; // the foot that stepped last

        /// <summary>False while the walking animation owns the feet.</summary>
        public bool Standing { get; set; }
        /// <summary>Extra reach of the front foot, metres: a cut is carried by a step.</summary>
        public float Reach { get; set; }
        /// <summary>0 with both feet down, 1 in the middle of a step.</summary>
        public float InStep => Mathf.Max(Arc(0), Arc(1));
        /// <summary>0..1 through a whole pair of steps, right foot first; stands still while both feet are down.</summary>
        public float Cycle { get; private set; }
        public Vector3 Middle => (_place[0] + _place[1]) * .5f;

        public Vector3 Place(int foot) => _place[foot] + Vector3.up * (Lift * Arc(foot));
        public float Yaw(int foot) => _yaw[foot];
        /// <summary>The back heel floats, and a stepping foot lifts its heel first.</summary>
        public float HeelLift(int foot) => (foot == 0 ? 9f : 0f) + 14f * Arc(foot);

        /// <summary>Takes the feet over from wherever the animation has them.</summary>
        public void Begin(Vector3 root, Vector3 left, Vector3 right, float yaw)
        {
            _place[0] = left;
            _place[1] = right;
            _place[0].y = _place[1].y = root.y;
            _yaw[0] = _yaw[1] = yaw;
            _step[0] = _step[1] = 1f;
            _lastRoot = root;
            _velocity = Vector3.zero;
            Standing = true;
        }

        /// <summary>Puts both feet straight into the stance.</summary>
        public void Stand(Vector3 root, float yaw)
        {
            Begin(root, Home(0, root, yaw), Home(1, root, yaw), yaw);
            for (int i = 0; i < 2; i++) _yaw[i] = yaw + Toes[i];
        }

        public void Tick(float dt, Vector3 root, float yaw)
        {
            if (dt <= 0f) return;
            Vector3 moved = (root - _lastRoot) / dt;
            moved.y = 0f;
            _velocity = Vector3.Lerp(_velocity, moved, 1f - Mathf.Exp(-18f * dt));
            _lastRoot = root;
            float time = StepTime / (1f + Mathf.Min(3f, _velocity.magnitude) * .28f);

            for (int i = 0; i < 2; i++)
            {
                if (_step[i] >= 1f) continue;
                _step[i] = Mathf.Min(1f, _step[i] + dt / time);
                float t = Mathf.SmoothStep(0f, 1f, _step[i]);
                // Aim at where the stance will be when the foot lands, and half a stride beyond it.
                Vector3 goal = Home(i, root, yaw) + _velocity * (time * (1f - _step[i]) + time * .55f);
                goal.y = Ground(goal, root.y);
                _place[i] = Vector3.Lerp(_from[i], goal, t);
                _yaw[i] = Mathf.LerpAngle(_fromYaw[i], yaw + Toes[i], t);
            }

            Cycle = (_leading == 1 ? 0f : .5f) + _step[_leading] * .5f;

            int next = -1;
            float need = 1f;
            for (int i = 0; i < 2; i++)
            {
                if (_step[i] < 1f || _step[1 - i] < .8f) continue;
                Vector3 off = Home(i, root, yaw) - _place[i];
                off.y = 0f;
                float wants = Mathf.Max(off.magnitude / Drift, Mathf.Abs(Mathf.DeltaAngle(_yaw[i], yaw + Toes[i])) / TurnDrift);
                // While moving the feet take turns.
                wants *= Mathf.Lerp(1f, i == _leading ? .5f : 1.5f, _velocity.magnitude * 2f);
                if (wants <= 1f) continue;
                // The foot on the side of the movement goes first, so the legs never cross.
                wants += .35f * (1f + Vector3.Dot(off.normalized, (Home(i, root, yaw) - root).normalized));
                if (wants <= need) continue;
                need = wants;
                next = i;
            }
            if (next < 0) return;
            _step[next] = 0f;
            _leading = next;
            _from[next] = _place[next];
            _fromYaw[next] = _yaw[next];
        }

        private float Arc(int foot) => Mathf.Sin(Mathf.Clamp01(_step[foot]) * Mathf.PI);

        private Vector3 Home(int foot, Vector3 root, float yaw)
        {
            Vector3 offset = Stance[foot];
            if (foot == 1) offset.z += Reach;
            return root + Quaternion.Euler(0f, yaw, 0f) * offset;
        }

        private static float Ground(Vector3 at, float level) =>
            Physics.Raycast(new Vector3(at.x, level + .4f, at.z), Vector3.down, out RaycastHit hit, .8f, Layers.Scenery, QueryTriggerInteraction.Ignore) ? hit.point.y : level;
    }
}
