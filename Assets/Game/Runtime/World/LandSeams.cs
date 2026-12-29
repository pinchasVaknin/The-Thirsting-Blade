using Game.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    /// <summary>
    /// Every piece of land has its own map of where one can walk, and where two pieces meet the maps do not know of each other: nobody would find a way across. This joins them along the edge, as soon as both are loaded, near the player only.
    /// </summary>
    public sealed class LandSeams : MonoBehaviour
    {
        /// <summary>Metres between two joints, and how far beside the edge the land is looked for (the maps end some decimetres before it, and there the joint must begin, or whoever walks turns back to it); how near the player is when an edge is joined, and how far when it is given up.</summary>
        private const float Apart = 5f, Reach = .15f, Near = 140f, Far = 200f;
        private const int InAFrame = 6;

        [SerializeField] private Transform player;

        private static readonly int Joints = (int)(CedarRoad.Half * 2f / Apart);
        private readonly NavMeshLinkInstance[] _links = new NavMeshLinkInstance[Joints];
        private int _seam = -1, _next;
        private float _looks;

        /// <summary>The edges between two pieces of the forest, and the one to the Vale.</summary>
        private static float Edge(int seam) => CedarRoad.South + seam * CedarRoad.Piece;

        /// <summary>So many joints hold now.</summary>
        public int Holding { get { int n = 0; foreach (NavMeshLinkInstance one in _links) if (NavMesh.IsLinkValid(one)) n++; return n; } }

        private void Update()
        {
            float z = player.position.z;
            if (_seam >= 0 && Mathf.Abs(z - Edge(_seam)) > Far) Forget();
            if (_seam < 0)
            {
                if ((_looks -= Time.deltaTime) > 0f) return;
                _looks = 1f;
                for (int i = 0; i < CedarRoad.Pieces; i++) if (Mathf.Abs(z - Edge(i)) < Near && Loaded(i)) (_seam, _next) = (i, 0);
                return;
            }
            for (int i = 0; i < InAFrame && _next < Joints; i++, _next++) Join(_next);
        }

        /// <summary>There is land on both sides, beside the road.</summary>
        private static bool Loaded(int seam)
        {
            float x = seam == 0 ? CedarRoad.At(0f).X : 0f;
            return Ground(x, Edge(seam) - 3f, out _) && Ground(x, Edge(seam) + 3f, out _);
        }

        private static bool Ground(float x, float z, out Vector3 at)
        {
            bool found = Physics.Raycast(new Vector3(x, 95f, z), Vector3.down, out RaycastHit hit, 130f, Layers.Scenery, QueryTriggerInteraction.Ignore);
            at = hit.point;
            return found;
        }

        private void Join(int i)
        {
            float x = -CedarRoad.Half + (i + .5f) * Apart, edge = Edge(_seam);
            if (!Ground(x, edge - Reach, out Vector3 south) || !Ground(x, edge + Reach, out Vector3 north)) return;
            if (!NavMesh.SamplePosition(south, out NavMeshHit from, 1.2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(north, out NavMeshHit to, 1.2f, NavMesh.AllAreas)) return;
            if (from.position.z > edge || to.position.z < edge) return;
            _links[i] = NavMesh.AddLink(new NavMeshLinkData { startPosition = from.position, endPosition = to.position, width = Apart - 1.2f, costModifier = -1f, bidirectional = true, area = 0, agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID });
        }

        private void Forget()
        {
            for (int i = 0; i < Joints; i++) if (NavMesh.IsLinkValid(_links[i])) NavMesh.RemoveLink(_links[i]);
            _seam = -1;
        }

        private void OnDestroy() => Forget();
    }
}
