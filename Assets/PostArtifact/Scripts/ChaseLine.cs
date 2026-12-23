using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>A line through world points, measured in metres from its start.</summary>
    public class ChaseLine
    {
        readonly Vector3[] p; readonly float[] d;
        public float Length => d[d.Length - 1];

        public ChaseLine(Vector3[] points)
        {
            p = points; d = new float[p.Length];
            for (int i = 1; i < p.Length; i++) d[i] = d[i - 1] + Vector3.Distance(p[i - 1], p[i]);
        }

        public Vector3 At(float s)
        {
            s = Mathf.Clamp(s, 0f, Length);
            int i = 1; while (i < p.Length - 1 && d[i] < s) i++;
            return Vector3.Lerp(p[i - 1], p[i], Mathf.InverseLerp(d[i - 1], d[i], s));
        }

        /// <summary>Distance along the line nearest to a place (seen from above), looking only between two distances.</summary>
        public float Nearest(Vector3 at, float from = 0f, float to = float.MaxValue)
        {
            float best = Mathf.Clamp(from, 0f, Length), bestD = float.MaxValue;
            for (int i = 1; i < p.Length; i++)
            {
                if (d[i] < from || d[i - 1] > to) continue;
                Vector2 a = new Vector2(p[i - 1].x, p[i - 1].z), b = new Vector2(p[i].x, p[i].z), q = new Vector2(at.x, at.z), ab = b - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude) : 0f;
                float dist = (a + ab * t - q).sqrMagnitude;
                if (dist < bestD) { bestD = dist; best = Mathf.Lerp(d[i - 1], d[i], t); }
            }
            return best;
        }
    }
}
