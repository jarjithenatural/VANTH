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

        /// <summary>
        /// Box with chamfered (45°) edges and corners. Pivot = bottom centre. UVs are box-projected in metres,
        /// so one material tiles at the same scale on every block. bevel &lt;= 0 gives a plain box.
        /// The chamfers catch light along every edge, which reads as cast concrete instead of a greybox cube.
        /// </summary>
        public static Mesh BevelBox(string name, float sx, float sy, float sz, float bevel)
        {
            float hx = sx * 0.5f, hy = sy * 0.5f, hz = sz * 0.5f;
            float b = Mathf.Clamp(bevel, 0f, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 centre = new Vector3(0f, hy, 0f);

            // Corner c (sign combo) yields three points: on its X face, Y face and Z face.
            Vector3 PX(float x, float y, float z) => new Vector3(x * hx, y * (hy - b), z * (hz - b)) + centre;
            Vector3 PY(float x, float y, float z) => new Vector3(x * (hx - b), y * hy, z * (hz - b)) + centre;
            Vector3 PZ(float x, float y, float z) => new Vector3(x * (hx - b), y * (hy - b), z * hz) + centre;

            void Poly(Vector3[] pts)
            {
                Vector3 c = Vector3.zero;
                foreach (var p in pts) c += p;
                c /= pts.Length;
                Vector3 outward = c - centre;
                Vector3 n = Vector3.Cross(pts[1] - pts[0], pts[2] - pts[0]);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                // Box projection by dominant normal axis, in metres.
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                int start = verts.Count;
                foreach (var p in pts)
                {
                    verts.Add(p);
                    if (ay >= ax && ay >= az) uvs.Add(new Vector2(p.x, p.z));
                    else if (ax >= az) uvs.Add(new Vector2(p.z, p.y));
                    else uvs.Add(new Vector2(p.x, p.y));
                }
                for (int i = 1; i < pts.Length - 1; i++)
                {
                    Vector3 tn = Vector3.Cross(verts[start + i] - verts[start], verts[start + i + 1] - verts[start]);
                    if (Vector3.Dot(tn, n) >= 0f) { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
                    else { tris.Add(start); tris.Add(start + i + 1); tris.Add(start + i); }
                }
            }

            if (b <= 0.0001f)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Poly(new[] { PX(s, -1, -1), PX(s, 1, -1), PX(s, 1, 1), PX(s, -1, 1) });
                    Poly(new[] { PY(-1, s, -1), PY(1, s, -1), PY(1, s, 1), PY(-1, s, 1) });
                    Poly(new[] { PZ(-1, -1, s), PZ(1, -1, s), PZ(1, 1, s), PZ(-1, 1, s) });
                }
            }
            else
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    // Main faces (inset).
                    Poly(new[] { PX(s, -1, -1), PX(s, 1, -1), PX(s, 1, 1), PX(s, -1, 1) });
                    Poly(new[] { PY(-1, s, -1), PY(1, s, -1), PY(1, s, 1), PY(-1, s, 1) });
                    Poly(new[] { PZ(-1, -1, s), PZ(1, -1, s), PZ(1, 1, s), PZ(-1, 1, s) });
                }
                foreach (float s in new[] { -1f, 1f })
                foreach (float t in new[] { -1f, 1f })
                {
                    // Edge chamfers: X-Y edges run along Z, X-Z along Y, Y-Z along X.
                    Poly(new[] { PX(s, t, -1), PY(s, t, -1), PY(s, t, 1), PX(s, t, 1) });
                    Poly(new[] { PX(s, -1, t), PZ(s, -1, t), PZ(s, 1, t), PX(s, 1, t) });
                    Poly(new[] { PY(-1, s, t), PZ(-1, s, t), PZ(1, s, t), PY(1, s, t) });
                }
                foreach (float x in new[] { -1f, 1f })
                foreach (float y in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    Poly(new[] { PX(x, y, z), PY(x, y, z), PZ(x, y, z) });
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Catmull-Rom smoothing: returns a dense path through every control point.</summary>
        public static Vector3[] SmoothPath(Vector3[] pts, int subdivisions)
        {
            if (pts.Length < 3 || subdivisions < 2) return pts;
            var outPts = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
                for (int k = 0; k < subdivisions; k++)
                {
                    float t = k / (float)subdivisions, t2 = t * t, t3 = t2 * t;
                    outPts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            outPts.Add(pts[pts.Length - 1]);
            return outPts.ToArray();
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
