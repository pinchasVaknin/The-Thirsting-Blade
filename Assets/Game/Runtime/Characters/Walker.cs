using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>Takes a fighter over the navigation mesh to a place.</summary>
    public sealed class Walker
    {
        private const float RepathTime = .4f;

        private NavMeshPath _path; // made at the first step: Unity allows none while an object is being built
        private readonly Vector3[] _corners = new Vector3[32];
        private float _repath;

        /// <summary>Returns true on arrival.</summary>
        public bool Go(Combatant who, Vector3 goal, float speed, float near = .6f)
        {
            Vector3 at = who.transform.position, gap = goal - at;
            gap.y = 0f;
            if (gap.magnitude < near) { who.Motor.Move(Vector3.zero); return true; }

            _path ??= new NavMeshPath();
            _repath -= Time.deltaTime;
            if (_repath <= 0f)
            {
                _repath = RepathTime;
                Vector3 end = NavMesh.SamplePosition(goal, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : goal;
                NavMesh.CalculatePath(at, end, NavMesh.AllAreas, _path);
            }
            Vector3 next = goal;
            int count = _path.GetCornersNonAlloc(_corners);
            for (int i = 1; i < count; i++)
            {
                next = _corners[i];
                Vector3 step = next - at;
                step.y = 0f;
                if (step.magnitude > .4f) break;
            }
            Vector3 way = next - at;
            way.y = 0f;
            who.Motor.Move(way.normalized * speed);
            who.Motor.Face(way);
            return false;
        }
    }
}
