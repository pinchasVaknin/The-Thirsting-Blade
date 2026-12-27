using UnityEngine;

namespace Game
{
    public static class BladeGeometry
    {
        /// <summary>Shortest distance between segments ab and cd, and the point on ab where it occurs.</summary>
        public static float SegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 onFirst)
        {
            Vector3 u = b - a, v = d - c, w = a - c;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float det = uu * vv - uv * uv;
            float s = det > 1e-7f ? Mathf.Clamp01((uv * vw - vv * uw) / det) : 0f;
            float t = vv > 1e-7f ? Mathf.Clamp01((uv * s + vw) / vv) : 0f;
            s = uu > 1e-7f ? Mathf.Clamp01((uv * t - uw) / uu) : 0f;
            onFirst = a + u * s;
            return Vector3.Distance(onFirst, c + v * t);
        }
    }
}
