using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Meshes for the Threshold that boxes can't make: tapered piers (wider at the top, as in the reference),
    /// the seven fragments (their outlines extruded with chamfered edges), and the stalker's limbs (tapered,
    /// rounded tubes) and head (a long, faceless ovoid). Saved into Assets/Threshold/Meshes.
    /// </summary>
    public static class ThresholdMeshes
    {
        public const string Dir = "Assets/Threshold/Meshes";

        static Mesh Store(Mesh m)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) { AssetDatabase.CreateFolder("Assets/Threshold", "Meshes"); }
            string path = $"{Dir}/{m.name}.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(m, old); Object.DestroyImmediate(m); return old; }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>A stored copy of an imported skinned mesh, bound to joints made by the builder.</summary>
        public static Mesh Rebound(Mesh src, string name, Matrix4x4[] bindposes)
        {
            var m = Object.Instantiate(src);
            m.name = name;
            m.bindposes = bindposes;
            m.RecalculateBounds();
            return Store(m);
        }

        /// <summary>
        /// A tapered pier: bottom bx x bz, top tx x tz, height h, origin at the bottom centre. Flat faces, UVs in
        /// metres (so the concrete keeps its scale), small chamfer-free edges (the size reads at distance).
        /// </summary>
        public static Mesh Frustum(string name, float bx, float bz, float tx, float tz, float h)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3[] b = { new Vector3(-bx / 2, 0, -bz / 2), new Vector3(bx / 2, 0, -bz / 2), new Vector3(bx / 2, 0, bz / 2), new Vector3(-bx / 2, 0, bz / 2) };
            Vector3[] u = { new Vector3(-tx / 2, h, -tz / 2), new Vector3(tx / 2, h, -tz / 2), new Vector3(tx / 2, h, tz / 2), new Vector3(-tx / 2, h, tz / 2) };
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Vector3 p0 = b[i], p1 = b[j], p2 = u[j], p3 = u[i];
                Vector3 nn = Vector3.Cross(p3 - p0, p1 - p0).normalized;
                int k = v.Count;
                v.AddRange(new[] { p0, p1, p2, p3 });
                for (int q = 0; q < 4; q++) n.Add(nn);
                float w0 = Vector3.Distance(p0, p1), w1 = Vector3.Distance(p3, p2), off = (w0 - w1) * 0.5f, hh = Vector3.Distance((p0 + p1) / 2, (p3 + p2) / 2);
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(w0, 0), new Vector2(off + w1, hh), new Vector2(off, hh) });
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            // caps
            int c = v.Count;
            v.AddRange(u); for (int q = 0; q < 4; q++) { n.Add(Vector3.up); uv.Add(new Vector2(u[q].x, u[q].z)); }
            t.AddRange(new[] { c, c + 2, c + 1, c, c + 3, c + 2 });
            c = v.Count;
            v.AddRange(b); for (int q = 0; q < 4; q++) { n.Add(Vector3.down); uv.Add(new Vector2(b[q].x, b[q].z)); }
            t.AddRange(new[] { c, c + 1, c + 2, c, c + 2, c + 3 });
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }

        // ---------------------------------------------------------------- fragments
        static float Area(IList<Vector2> p) { float a = 0; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (p[j].x - p[i].x) * (p[j].y + p[i].y); return a * 0.5f; }

        /// <summary>Ear clipping (simple polygons, counter-clockwise).</summary>
        static List<int> Triangulate(Vector2[] poly)
        {
            var idx = new List<int>(); for (int i = 0; i < poly.Length; i++) idx.Add(i);
            if (Area(poly) < 0) idx.Reverse();
            var tris = new List<int>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 1000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int a = idx[(i + idx.Count - 1) % idx.Count], b = idx[i], c = idx[(i + 1) % idx.Count];
                    Vector2 A = poly[a], B = poly[b], C = poly[c];
                    if ((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x) <= 1e-7f) continue; // reflex
                    bool inside = false;
                    foreach (int o in idx)
                    {
                        if (o == a || o == b || o == c) continue;
                        if (InTri(poly[o], A, B, C)) { inside = true; break; }
                    }
                    if (inside) continue;
                    tris.AddRange(new[] { a, b, c });
                    idx.RemoveAt(i); clipped = true; break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) tris.AddRange(new[] { idx[0], idx[1], idx[2] });
            return tris;
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>
        /// A fragment: the outline extruded `depth` deep, the two faces inset by `chamfer` and joined to the sides by a
        /// chamfer (so every edge catches light), the faces gently domed and skewed so no two read the same.
        /// </summary>
        public static Mesh Fragment(int k, float depth = 0.09f, float chamfer = 0.012f)
        {
            var poly = Vanth.Threshold.FragmentShapes.Outlines[k];
            var ccw = new List<Vector2>(poly); if (Area(ccw) < 0) ccw.Reverse();
            var outer = ccw.ToArray();
            var inner = Inset(outer, chamfer);
            var tris = Triangulate(inner);
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            float hd = depth * 0.5f;
            // faces (domed: thicker toward the middle of the outline)
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? 1f : -1f;
                int b0 = v.Count;
                foreach (var p in inner)
                {
                    float dome = 0.25f * depth * (1f - Mathf.Clamp01(p.magnitude / 0.4f));
                    v.Add(new Vector3(p.x, p.y, s * (hd + dome * 0.5f) + p.y * 0.02f * (k % 3 - 1)));
                    uv.Add(p * 2f + Vector2.one * 0.5f);
                }
                for (int i = 0; i < tris.Count; i += 3)
                    if (side == 0) t.AddRange(new[] { b0 + tris[i], b0 + tris[i + 2], b0 + tris[i + 1] });
                    else t.AddRange(new[] { b0 + tris[i], b0 + tris[i + 1], b0 + tris[i + 2] });
            }
            // chamfers and sides, as separate flat quads (each wound to face outward)
            int nOut = outer.Length;
            for (int i = 0; i < nOut; i++)
            {
                int j = (i + 1) % nOut;
                Vector3 fi = v[i], fj = v[j], bi = v[nOut + i], bj = v[nOut + j];
                Vector3 oi = new Vector3(outer[i].x, outer[i].y, hd - chamfer), oj = new Vector3(outer[j].x, outer[j].y, hd - chamfer);
                Vector3 obi = new Vector3(outer[i].x, outer[i].y, -hd + chamfer), obj = new Vector3(outer[j].x, outer[j].y, -hd + chamfer);
                Vector2 e = outer[j] - outer[i]; Vector3 outN = new Vector3(e.y, -e.x, 0f).normalized; // outward for counter-clockwise
                Quad(v, t, uv, fi, fj, oj, oi, (outN + Vector3.forward).normalized);
                Quad(v, t, uv, oi, oj, obj, obi, outN);
                Quad(v, t, uv, obi, obj, bj, bi, (outN + Vector3.back).normalized);
            }
            // face triangles: make sure the front looks +Z and the back -Z
            int faceTris = tris.Count * 2;
            for (int i = 0; i < faceTris; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 want = i < tris.Count ? Vector3.forward : Vector3.back;
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), want) < 0f) { int s = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = s; }
            }
            var m = new Mesh { name = "Thr_Fragment_" + Vanth.Threshold.FragmentShapes.Names[k] };
            // flat-shade: unweld
            var fv = new List<Vector3>(); var fuv = new List<Vector2>(); var ft = new List<int>();
            for (int i = 0; i < t.Count; i++) { fv.Add(v[t[i]]); fuv.Add(uv[t[i]]); ft.Add(i); }
            m.SetVertices(fv); m.SetUVs(0, fuv); m.SetTriangles(ft, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }

        static void Quad(List<Vector3> v, List<int> t, List<Vector2> uv, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var s = b; b = d; d = s; }
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }

        /// <summary>Move each vertex inward along its corner bisector (a small inset for the chamfer).</summary>
        static Vector2[] Inset(Vector2[] p, float d)
        {
            var o = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[(i + p.Length - 1) % p.Length], b = p[i], c = p[(i + 1) % p.Length];
                Vector2 n1 = new Vector2(-(b - a).y, (b - a).x).normalized, n2 = new Vector2(-(c - b).y, (c - b).x).normalized;
                Vector2 bis = (n1 + n2); float l = bis.magnitude;
                bis = l > 1e-4f ? bis / l : n1;
                float k = Mathf.Clamp(1f / Mathf.Max(0.35f, Vector2.Dot(bis, n1)), 1f, 2.5f);
                o[i] = b + bis * d * k;   // inward for counter-clockwise outlines
            }
            return o;
        }

        // ---------------------------------------------------------------- the stalker
        /// <summary>
        /// A limb: a rounded tube hanging down from the origin along -Y, `length` long, radius r0 at the top and r1 at
        /// the bottom, with a slight bulge a third of the way down (muscle that isn't quite in the right place).
        /// </summary>
        public static Mesh Limb(string name, float length, float r0, float r1, float bulge = 0.12f, int seg = 14, int rings = 16, float flatten = 1f)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            // Profile: cap (hemisphere at r0) -> body -> cap (hemisphere at r1)
            var prof = new List<Vector2>(); // (radius, y)
            int capR = 5;
            for (int i = 0; i <= capR; i++) { float a = Mathf.PI * 0.5f * i / capR; prof.Add(new Vector2(r0 * Mathf.Sin(a), r0 * Mathf.Cos(a))); }
            for (int i = 1; i < rings; i++)
            {
                float f = (float)i / rings;
                float r = Mathf.Lerp(r0, r1, f) * (1f + bulge * Mathf.Sin(Mathf.PI * Mathf.Clamp01(f * 1.6f)));
                prof.Add(new Vector2(r, -length * f));
            }
            for (int i = 0; i <= capR; i++) { float a = Mathf.PI * 0.5f * i / capR; prof.Add(new Vector2(r1 * Mathf.Cos(a), -length - r1 * Mathf.Sin(a))); }
            for (int i = 0; i < prof.Count; i++)
                for (int j = 0; j <= seg; j++)
                {
                    float a = 2f * Mathf.PI * j / seg;
                    var p = new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x * flatten);
                    v.Add(p); uv.Add(new Vector2((float)j / seg, (float)i / (prof.Count - 1)));
                }
            for (int i = 0; i < prof.Count - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * (seg + 1) + j, b = a + seg + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }

        /// <summary>An ovoid (sx, sy, sz radii), centre at the origin: the head, the ribcage.</summary>
        public static Mesh Ovoid(string name, float sx, float sy, float sz, float taper = 0.15f, int seg = 24, int rings = 18)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= rings; i++)
            {
                float th = Mathf.PI * i / rings, y = Mathf.Cos(th), r = Mathf.Sin(th);
                float tp = 1f - taper * (1f - y) * 0.5f;  // narrower toward the bottom (the chin that isn't there)
                for (int j = 0; j <= seg; j++)
                {
                    float a = 2f * Mathf.PI * j / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * r * sx * tp, y * sy, Mathf.Sin(a) * r * sz * tp));
                    uv.Add(new Vector2((float)j / seg, (float)i / rings));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    int a = i * (seg + 1) + j, b = a + seg + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }

        /// <summary>A plain cylinder along +Y (tubes, lever handles), origin at the bottom centre.</summary>
        public static Mesh Cylinder(string name, float radius, float length, int seg = 20)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= 1; i++)
                for (int j = 0; j <= seg; j++)
                {
                    float a = 2f * Mathf.PI * j / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * radius, i * length, Mathf.Sin(a) * radius)); uv.Add(new Vector2((float)j / seg, i));
                }
            for (int j = 0; j < seg; j++) { int a = j, b = j + seg + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            for (int e = 0; e <= 1; e++)
            {
                int c = v.Count; v.Add(new Vector3(0, e * length, 0)); uv.Add(new Vector2(0.5f, 0.5f));
                for (int j = 0; j <= seg; j++) { float a = 2f * Mathf.PI * j / seg; v.Add(new Vector3(Mathf.Cos(a) * radius, e * length, Mathf.Sin(a) * radius)); uv.Add(new Vector2(0.5f, 0.5f)); }
                for (int j = 0; j < seg; j++) if (e == 1) t.AddRange(new[] { c, c + 2 + j, c + 1 + j }); else t.AddRange(new[] { c, c + 1 + j, c + 2 + j });
            }
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }

        /// <summary>A flat quad facing -Z with UVs 0..1 (the 380 wall, which carries its own texture).</summary>
        public static Mesh WallQuad(string name, float w, float h)
        {
            var m = new Mesh { name = name };
            m.SetVertices(new List<Vector3> { new Vector3(-w / 2, 0, 0), new Vector3(w / 2, 0, 0), new Vector3(w / 2, h, 0), new Vector3(-w / 2, h, 0) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.SetNormals(new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            m.RecalculateTangents(); m.RecalculateBounds();
            return Store(m);
        }
    }
}
