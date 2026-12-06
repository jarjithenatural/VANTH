using System.Collections.Generic;
using UnityEngine;

namespace Parkour.EditorTools
{
    /// <summary>
    /// Builds flat-shaded prism meshes (boxes, ramps, surf ridges) with UVs in metres,
    /// so a 1 m grid texture is never stretched, whatever the object's size.
    /// </summary>
    public static class GreyboxMesh
    {
        /// <summary>Box with its pivot at the bottom centre.</summary>
        public static Mesh Box(string name, float sx, float sy, float sz)
        {
            var poly = new[] { new Vector2(-sx / 2, 0), new Vector2(sx / 2, 0), new Vector2(sx / 2, sy), new Vector2(-sx / 2, sy) };
            return Prism(name, poly, sz, false);
        }

        /// <summary>Ramp rising toward +Z. Pivot = centre of the LOW edge, on the ground.</summary>
        public static Mesh Ramp(string name, float width, float length, float height)
        {
            // Cross-section in (z, y), extruded along X.
            var poly = new[] { new Vector2(0, 0), new Vector2(length, 0), new Vector2(length, height) };
            return Prism(name, poly, width, true);
        }

        /// <summary>Triangular surf ridge running along Z, both sides at 'sideAngle' degrees. Pivot = bottom centre.</summary>
        public static Mesh Ridge(string name, float sideAngle, float height, float length)
        {
            float half = height / Mathf.Tan(sideAngle * Mathf.Deg2Rad);
            var poly = new[] { new Vector2(-half, 0), new Vector2(half, 0), new Vector2(0, height) };
            return Prism(name, poly, length, false);
        }

        /// <summary>
        /// Extrudes a convex polygon. alongX=false: polygon in XY, extruded along Z.
        /// alongX=true: polygon (x→Z, y→Y), extruded along X. Extrusion is centred on 0.
        /// </summary>
        public static Mesh Prism(string name, Vector2[] poly, float length, bool alongX)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float e0 = -length * 0.5f, e1 = length * 0.5f;

            Vector3 Map(Vector2 p, float e) => alongX ? new Vector3(e, p.y, p.x) : new Vector3(p.x, p.y, e);
            Vector3 MapDir(Vector2 d) => alongX ? new Vector3(0, d.y, d.x) : new Vector3(d.x, d.y, 0);
            Vector3 extrudeAxis = alongX ? Vector3.right : Vector3.forward;

            Vector2 centroid = Vector2.zero;
            foreach (var p in poly) centroid += p;
            centroid /= poly.Length;

            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                Vector2 edge = b - a;
                float len = edge.magnitude;
                Vector2 perp = new Vector2(edge.y, -edge.x).normalized;
                if (Vector2.Dot(perp, (a + b) * 0.5f - centroid) < 0) perp = -perp;

                var pts = new[] { Map(a, e0), Map(b, e0), Map(b, e1), Map(a, e1) };
                // u along the edge, v along the extrusion, both in metres.
                var uv = new[] { new Vector2(0, e0), new Vector2(len, e0), new Vector2(len, e1), new Vector2(0, e1) };
                AddPolygon(verts, uvs, tris, pts, uv, MapDir(perp));
            }

            // Caps
            var cap0 = new Vector3[n]; var cap1 = new Vector3[n]; var capUv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                cap0[i] = Map(poly[i], e0);
                cap1[i] = Map(poly[i], e1);
                capUv[i] = poly[i];
            }
            AddPolygon(verts, uvs, tris, cap0, capUv, -extrudeAxis);
            AddPolygon(verts, uvs, tris, cap1, capUv, extrudeAxis);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds a convex polygon as a triangle fan, wound so it faces 'outward'.</summary>
        static void AddPolygon(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3[] pts, Vector2[] uvPts, Vector3 outward)
        {
            int start = v.Count;
            v.AddRange(pts);
            uv.AddRange(uvPts);
            for (int i = 1; i < pts.Length - 1; i++)
            {
                // Unity: the visible side of triangle (a,b,c) is where Cross(b-a, c-a) points.
                Vector3 nrm = Vector3.Cross(pts[i] - pts[0], pts[i + 1] - pts[0]);
                if (Vector3.Dot(nrm, outward) >= 0) { t.Add(start); t.Add(start + i); t.Add(start + i + 1); }
                else { t.Add(start); t.Add(start + i + 1); t.Add(start + i); }
            }
        }
    }
}
