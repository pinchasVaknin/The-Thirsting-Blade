using UnityEngine;

namespace Game
{
    /// <summary>
    /// The quilt of a bed: takes the shape that belongs to somebody who has got so far into it, and tells the skirt under it how high it may lie.
    /// The shapes and the heights are made by QuiltMesh.
    /// </summary>
    public sealed class QuiltCover : MonoBehaviour
    {
        public const int CellsX = 41, CellsZ = 51;
        public const float Cell = .04f, FromX = -.8f, FromZ = -.7f, Unit = .004f;

        [SerializeField] private SkinnedMeshRenderer cloth;
        [SerializeField, Tooltip("How high its inner side lies, for one moment of lying down after the other.")] private byte[] heights;

        private float _down;

        public void Follow(float down)
        {
            _down = down;
            cloth.SetBlendShapeWeight(0, 100f * VillagerMind.Covered(down));
        }

        /// <summary>The highest a thing at this place may reach, or far up where the quilt does not lie.</summary>
        public float Ceiling(Vector3 place)
        {
            Vector3 at = transform.InverseTransformPoint(place);
            float x = (at.x - FromX) / Cell, z = (at.z - FromZ) / Cell;
            if (_down <= VillagerMind.QuiltMoves || at.z < Posture.Hem(_down) || x < 0f || z < 0f || x >= CellsX - 1 || z >= CellsZ - 1) return float.MaxValue;
            const int size = CellsX * CellsZ;
            int moments = heights.Length / size;
            float m = VillagerMind.Covered(_down) * (moments - 1);
            int first = Mathf.Min((int)m, moments - 2);
            return transform.position.y + Mathf.Lerp(Height(first * size, x, z), Height((first + 1) * size, x, z), m - first);
        }

        private float Height(int from, float x, float z)
        {
            int i = (int)x, j = (int)z, a = from + j * CellsX + i;
            return Mathf.Lerp(Mathf.Lerp(heights[a], heights[a + 1], x - i), Mathf.Lerp(heights[a + CellsX], heights[a + CellsX + 1], x - i), z - j) * Unit;
        }
    }
}
