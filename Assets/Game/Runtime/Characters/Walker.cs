using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>Takes a fighter over the navigation mesh to a place.</summary>
    public sealed class Walker
    {
        /// <summary>Seconds between two looks at the way; beside the map he looks again only after so many.</summary>
        private const float RepathTime = .4f, LostAfter = 1.2f;

        private NavMeshPath _path; // made at the first step: Unity allows none while an object is being built
        private readonly Vector3[] _corners = new Vector3[32];
        private float _repath;
        private int _next, _count;

        /// <summary>Returns true on arrival.</summary>
        public bool Go(Combatant who, Vector3 goal, float speed, float near = .6f)
        {
            Vector3 at = who.transform.position, gap = goal - at;
            gap.y = 0f;
            if (gap.magnitude < near) { who.Motor.Move(Vector3.zero); return true; }

            _path ??= new NavMeshPath();
            _repath -= Time.deltaTime;
            // Between two pieces of land there is a strip that belongs to no map: there he goes on as he meant to, or he would turn back to where the strip begins.
            if (_repath <= 0f && (_repath < -LostAfter || _count == 0 || OnTheMap(at)))
            {
                _repath = RepathTime;
                Vector3 end = NavMesh.SamplePosition(goal, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : goal;
                NavMesh.CalculatePath(at, end, NavMesh.AllAreas, _path);
                (_next, _count) = (1, _path.GetCornersNonAlloc(_corners));
            }
            Vector3 next = goal;
            for (; _next < _count; _next++)
            {
                next = _corners[_next];
                Vector3 step = next - at;
                step.y = 0f;
                if (step.magnitude > .4f || _next == _count - 1) break;
            }
            Vector3 way = next - at;
            way.y = 0f;
            who.Motor.Move(way.normalized * speed);
            who.Motor.Face(way);
            return false;
        }

        private static bool OnTheMap(Vector3 at)
        {
            if (!NavMesh.SamplePosition(at, out NavMeshHit hit, .6f, NavMesh.AllAreas)) return false;
            float x = hit.position.x - at.x, z = hit.position.z - at.z;
            return x * x + z * z < .01f;
        }
    }
}
