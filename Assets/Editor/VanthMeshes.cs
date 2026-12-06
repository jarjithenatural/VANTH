using System.Collections.Generic;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Sweeps a convex cross-section along a 3D path into ONE continuous mesh.
    /// Neighbouring segments share their edge vertices, so connected surf sections have no
    /// collision seams and their shading blends smoothly (curved-feeling transitions).
    /// UVs are in metres (u = distance along path, v = distance across the face).
    /// </summary>
    public static class VanthMeshes
    {
        /// <summary>Isosceles triangle: a surf ridge with both faces at sideAngle.</summary>
        public static Vector2[] RidgeSection(float sideAngle, float height)
        {
            float half = height / Mathf.Tan(sideAngle * Mathf.Deg2Rad);
            return new[] { new Vector2(-half, 0f), new Vector2(half, 0f), new Vector2(0f, height) };
        }

        /// <summary>Right triangle: one surf face at sideAngle, vertical back. faceLeft = surf face looks toward -X.</summary>
        public static Vector2[] WallSection(float sideAngle, float height, bool faceLeft)
        {
            float w = height / Mathf.Tan(sideAngle * Mathf.Deg2Rad);
            return faceLeft
                ? new[] { new Vector2(-w, 0f), new Vector2(0f, 0f), new Vector2(0f, height) }
                : new[] { new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(0f, height) };
        }

        /// <summary>
        /// path: points in local space (first point is usually (0,0,0)). section: convex polygon,
        /// x = right, y = up relative to the path.
        /// </summary>
        public static Mesh Sweep(string name, Vector3[] path, Vector2[] section)
        {
            int n = path.Length, m = section.Length;
            var right = new Vector3[n];
            var up = new Vector3[n];
            var fwd = new Vector3[n];
            var dist = new float[n];

            for (int i = 0; i < n; i++)
            {
                Vector3 f = i == 0 ? path[1] - path[0]
                          : i == n - 1 ? path[n - 1] - path[n - 2]
                          : (path[i + 1] - path[i]).normalized + (path[i] - path[i - 1]).normalized;
                f.Normalize();
                fwd[i] = f;
                right[i] = Vector3.Cross(Vector3.up, f).normalized;
                up[i] = Vector3.Cross(f, right[i]);
                dist[i] = i == 0 ? 0f : dist[i - 1] + Vector3.Distance(path[i], path[i - 1]);
            }

            Vector3 P(int i, int k) => path[i] + right[i] * section[k].x + up[i] * section[k].y;

            Vector2 c2 = Vector2.zero;
            foreach (var s in section) c2 += s;
            c2 /= m;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Side strips, one per section edge.
            for (int k = 0; k < m; k++)
            {
                int k2 = (k + 1) % m;
                float edgeLen = Vector2.Distance(section[k], section[k2]);
                int start = verts.Count;
                for (int i = 0; i < n; i++)
                {
                    verts.Add(P(i, k)); uvs.Add(new Vector2(dist[i], 0f));
                    verts.Add(P(i, k2)); uvs.Add(new Vector2(dist[i], edgeLen));
                }
                Vector2 mid = (section[k] + section[k2]) * 0.5f - c2;
                for (int i = 0; i < n - 1; i++)
                {
                    int a = start + i * 2, b = a + 1, c = a + 2, d = a + 3;
                    Vector3 outward = right[i] * mid.x + up[i] * mid.y;
                    AddTri(verts, tris, a, c, b, outward);
                    AddTri(verts, tris, b, c, d, outward);
                }
            }

            // End caps.
            Cap(verts, uvs, tris, section, i => P(0, i), -fwd[0], m);
            Cap(verts, uvs, tris, section, i => P(n - 1, i), fwd[n - 1], m);

            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Cap(List<Vector3> v, List<Vector2> uv, List<int> t, Vector2[] section, System.Func<int, Vector3> point, Vector3 outward, int m)
        {
            int start = v.Count;
            for (int k = 0; k < m; k++) { v.Add(point(k)); uv.Add(section[k]); }
            for (int k = 1; k < m - 1; k++) AddTri(v, t, start, start + k, start + k + 1, outward);
        }

        static void AddTri(List<Vector3> v, List<int> t, int a, int b, int c, Vector3 outward)
        {
            Vector3 nrm = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(nrm, outward) >= 0f) { t.Add(a); t.Add(b); t.Add(c); }
            else { t.Add(a); t.Add(c); t.Add(b); }
        }

        /// <summary>Flat quad in XZ centred at the origin, UV 0..1.</summary>
        public static Mesh Quad(string name, float sizeX, float sizeZ, bool vertical)
        {
            float hx = sizeX * 0.5f, hz = sizeZ * 0.5f;
            var mesh = new Mesh { name = name };
            mesh.vertices = vertical
                ? new[] { new Vector3(-hx, -hz, 0), new Vector3(hx, -hz, 0), new Vector3(hx, hz, 0), new Vector3(-hx, hz, 0) }
                : new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.triangles = vertical ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 3, 2, 0, 2, 1 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
