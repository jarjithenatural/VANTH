using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// STAGE 5: z-fighting. Wherever two opaque pieces of the map have faces on the same plane, facing the
    /// same way and overlapping (a floor slab sitting into the end of a walkway, a wall flush with a facade),
    /// the depth buffer cannot decide between them and the surface flickers as the camera moves.
    ///
    /// The fix is visual only: the losing piece gets its own copy of its mesh with the vertices on that plane
    /// pulled 6 mm inward, so the other surface wins cleanly. Colliders, transforms and shared mesh assets are
    /// never touched (a MeshCollider keeps the original mesh), so movement and collision are exactly as before.
    /// The copies are saved in Assets/Art/Models/Generated/Deflicker and the pass is safe to run repeatedly.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string DeflickerDir = "Assets/Art/Models/Generated/Deflicker";
        const float PlaneTol = 0.002f;   // faces closer than this are treated as coplanar
        const float Inset = 0.006f;      // how far the losing face is pulled in

        struct Tri { public int r; public Vector3 a, b, c; public float area; }
        struct Plane { public Vector3 n; public float d; }

        [MenuItem("VANTH/Environment/Report Z-Fighting")]
        public static void ReportMenu() => Debug.Log(Deflicker(false));

        public static string Deflicker(bool fix)
        {
            // Each pass separates what it finds; a later pass catches pieces that met on a newly inset plane.
            var log = new StringBuilder();
            for (int pass = 0; pass < 5; pass++)
            {
                string r = DeflickerPass(fix, out int found);
                log.AppendLine(pass == 0 ? r : r.Split((char)10)[0]);
                if (!fix || found == 0) break;
            }
            return log.ToString();
        }

        static string DeflickerPass(bool fix, out int found)
        {
            var rends = new List<MeshRenderer>();
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable && !AssetDatabase.Contains(mf.sharedMesh)) continue;
                var mat = mr.sharedMaterial;
                if (!mat || mat.renderQueue >= 2450) continue;                      // transparent, additive: no depth write
                if (mr.GetComponentInParent<Parkour.Player.MovingPlatform>()) continue; // they move: no fixed plane
                rends.Add(mr);
            }

            // Every triangle in world space, bucketed by its plane.
            var buckets = new Dictionary<(int, int, int, int), List<Tri>>();
            for (int i = 0; i < rends.Count; i++)
            {
                var mesh = rends[i].GetComponent<MeshFilter>().sharedMesh;
                var v = ReadVerts(mesh); if (v == null) continue;
                var m = rends[i].transform.localToWorldMatrix;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var t = mesh.GetTriangles(s);
                    for (int k = 0; k < t.Length; k += 3)
                    {
                        var a = m.MultiplyPoint3x4(v[t[k]]); var b = m.MultiplyPoint3x4(v[t[k + 1]]); var c = m.MultiplyPoint3x4(v[t[k + 2]]);
                        var cr = Vector3.Cross(b - a, c - a); float ar = cr.magnitude * 0.5f;
                        if (ar < 1e-4f) continue;
                        var n = cr.normalized;
                        var key = (Mathf.RoundToInt(n.x * 200), Mathf.RoundToInt(n.y * 200), Mathf.RoundToInt(n.z * 200), Mathf.RoundToInt(Vector3.Dot(n, a) * 20));
                        if (!buckets.TryGetValue(key, out var list)) buckets[key] = list = new List<Tri>();
                        list.Add(new Tri { r = i, a = a, b = b, c = c, area = ar });
                    }
                }
            }

            // Overlapping same-facing coplanar triangles from different renderers.
            var conflicts = new Dictionary<(int, int, int, int, int, int), (Plane p, float area)>();   // per pair AND per plane
            foreach (var kv in buckets)
            {
                var k = kv.Key;
                var list = new List<Tri>(kv.Value);
                for (int dd = -1; dd <= 1; dd += 2)   // neighbouring distance bucket (rounding edges)
                    if (buckets.TryGetValue((k.Item1, k.Item2, k.Item3, k.Item4 + dd), out var nb) && dd > 0) list.AddRange(nb);
                int own = kv.Value.Count;
                for (int x = 0; x < own; x++)
                {
                    var A = list[x];
                    var n = Vector3.Cross(A.b - A.a, A.c - A.a).normalized; float d = Vector3.Dot(n, A.a);
                    for (int y = x + 1; y < list.Count; y++)
                    {
                        var B = list[y];
                        if (B.r == A.r) continue;
                        var nB = Vector3.Cross(B.b - B.a, B.c - B.a).normalized;
                        if (Vector3.Dot(n, nB) < 0.9995f) continue;
                        if (Mathf.Abs(Vector3.Dot(n, B.a) - d) > PlaneTol || Mathf.Abs(Vector3.Dot(n, B.b) - d) > PlaneTol || Mathf.Abs(Vector3.Dot(n, B.c) - d) > PlaneTol) continue;
                        float ov = OverlapArea(n, A, B);
                        if (ov < 0.01f) continue;
                        var pair = A.r < B.r ? (A.r, B.r, k.Item1, k.Item2, k.Item3, k.Item4) : (B.r, A.r, k.Item1, k.Item2, k.Item3, k.Item4);
                        conflicts.TryGetValue(pair, out var prev);
                        conflicts[pair] = (new Plane { n = n, d = d }, prev.area + ov);
                    }
                }
            }

            // Group the conflicts by plane. On each plane the piece with the larger surface keeps its exact face
            // (level 0); every other piece takes the lowest inset level not used by a piece it overlaps, so chains
            // (A over B over C) separate cleanly instead of two losers landing on the same new plane.
            var planes = new List<Plane>();
            var edges = new List<Dictionary<int, HashSet<int>>>();
            int PlaneIndex(Plane p)
            {
                for (int q = 0; q < planes.Count; q++)
                    if (Vector3.Dot(planes[q].n, p.n) > 0.9995f && Mathf.Abs(planes[q].d - p.d) < 2f * PlaneTol) return q;
                planes.Add(p); edges.Add(new Dictionary<int, HashSet<int>>()); return planes.Count - 1;
            }
            void Link(Dictionary<int, HashSet<int>> g, int a, int b) { if (!g.TryGetValue(a, out var s)) g[a] = s = new HashSet<int>(); s.Add(b); }
            var sb = new StringBuilder();
            foreach (var kv in conflicts)
            {
                var i = kv.Key.Item1; var j = kv.Key.Item2; var p = kv.Value.p;
                var g = edges[PlaneIndex(p)]; Link(g, i, j); Link(g, j, i);
                float ai = PlaneArea(buckets, i, p), aj = PlaneArea(buckets, j, p);
                int lose = ai <= aj ? i : j, win = lose == i ? j : i;
                sb.AppendLine($"  {HierPath(rends[lose].transform)}  under  {HierPath(rends[win].transform)}   plane n{Round(p.n)} d{p.d:0.###}  overlap {kv.Value.area:0.##} m²");
            }
            var losers = new Dictionary<int, List<(Plane p, int level)>>();
            for (int q = 0; q < planes.Count; q++)
            {
                var g = edges[q]; var p = planes[q];
                var order = new List<int>(g.Keys);
                var area = new Dictionary<int, float>(); foreach (var r in order) area[r] = PlaneArea(buckets, r, p);
                order.Sort((a, b) => area[b] != area[a] ? area[b].CompareTo(area[a]) : a.CompareTo(b));
                var level = new Dictionary<int, int>();
                foreach (var r in order)
                {
                    int l = 0; while (true) { bool used = false; foreach (var nb in g[r]) if (level.TryGetValue(nb, out var ln) && ln == l) { used = true; break; } if (!used) break; l++; }
                    level[r] = l;
                    if (l == 0) continue;
                    if (!losers.TryGetValue(r, out var pl)) losers[r] = pl = new List<(Plane, int)>();
                    pl.Add((p, l));
                }
            }
            found = conflicts.Count;
            string head = $"[art] z-fighting: {conflicts.Count} overlapping coplanar pairs on {losers.Count} pieces ({rends.Count} opaque renderers scanned)";
            if (!fix || losers.Count == 0) return head + "\n" + sb;

            if (!AssetDatabase.IsValidFolder(DeflickerDir)) { Directory.CreateDirectory(DeflickerDir); AssetDatabase.Refresh(); }
            int fixedN = 0;
            foreach (var kv in losers)
            {
                var mr = rends[kv.Key]; var mf = mr.GetComponent<MeshFilter>();
                var src = mf.sharedMesh;
                var mesh = Object.Instantiate(src);
                var v = ReadVerts(src);
                var m = mr.transform.localToWorldMatrix; var inv = mr.transform.worldToLocalMatrix;
                int moved = 0;
                for (int q = 0; q < v.Length; q++)
                {
                    var w = m.MultiplyPoint3x4(v[q]); bool hit = false;
                    var w0 = w;
                    foreach (var (p, l) in kv.Value)
                        if (Mathf.Abs(Vector3.Dot(p.n, w0) - p.d) <= PlaneTol) { w -= p.n * (Inset * l); hit = true; }
                    if (hit) { v[q] = inv.MultiplyPoint3x4(w); moved++; }
                }
                mesh.vertices = v; mesh.RecalculateBounds();
                string name = "DF_" + Safe(IdPath(mr.transform));
                mesh.name = name;
                string path = $"{DeflickerDir}/{name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
                else AssetDatabase.CreateAsset(mesh, path);
                Undo.RecordObject(mf, "Deflicker");
                mf.sharedMesh = mesh;
                EditorUtility.SetDirty(mf);
                fixedN++;
            }
            AssetDatabase.SaveAssets();
            return head + $"; fixed {fixedN} (visual mesh only, colliders untouched)\n" + sb;
        }

        static Vector3[] ReadVerts(Mesh mesh)
        {
            if (mesh.isReadable) return mesh.vertices;
            // Imported meshes that are not readable: read the asset through a temporary readable copy.
            var copy = Object.Instantiate(mesh); var v = copy.isReadable ? copy.vertices : null; Object.DestroyImmediate(copy); return v;
        }

        static float PlaneArea(Dictionary<(int, int, int, int), List<Tri>> buckets, int r, Plane p)
        {
            float a = 0f;
            var key = (Mathf.RoundToInt(p.n.x * 200), Mathf.RoundToInt(p.n.y * 200), Mathf.RoundToInt(p.n.z * 200), Mathf.RoundToInt(p.d * 20));
            for (int dd = -1; dd <= 1; dd++)
                if (buckets.TryGetValue((key.Item1, key.Item2, key.Item3, key.Item4 + dd), out var list))
                    foreach (var t in list) if (t.r == r && Mathf.Abs(Vector3.Dot(p.n, t.a) - p.d) <= PlaneTol) a += t.area;
            return a;
        }

        // Area of the intersection of two coplanar triangles (convex clipping in the plane's 2D basis).
        static float OverlapArea(Vector3 n, Tri A, Tri B)
        {
            var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(n, u);
            Vector2 P(Vector3 q) => new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, w));
            var poly = new List<Vector2> { P(A.a), P(A.b), P(A.c) };
            var clip = new[] { P(B.a), P(B.b), P(B.c) };
            if (Cross2(clip[1] - clip[0], clip[2] - clip[0]) < 0) { var t = clip[1]; clip[1] = clip[2]; clip[2] = t; }
            for (int e = 0; e < 3 && poly.Count > 0; e++)
            {
                Vector2 c0 = clip[e], c1 = clip[(e + 1) % 3];
                var outp = new List<Vector2>();
                for (int i = 0; i < poly.Count; i++)
                {
                    var s = poly[i]; var f = poly[(i + 1) % poly.Count];
                    float ds = Cross2(c1 - c0, s - c0), df = Cross2(c1 - c0, f - c0);
                    if (ds >= 0) outp.Add(s);
                    if ((ds >= 0) != (df >= 0)) outp.Add(s + (f - s) * (ds / (ds - df)));
                }
                poly = outp;
            }
            float area = 0f;
            for (int i = 0; i < poly.Count; i++) area += Cross2(poly[i], poly[(i + 1) % poly.Count]);
            return Mathf.Abs(area) * 0.5f;
        }

        static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        static string Round(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";
        static string HierPath(Transform t) => t.parent ? HierPath(t.parent) + "/" + t.name : t.name;
        static string IdPath(Transform t) => (t.parent ? IdPath(t.parent) + "_" : "") + t.name + t.GetSiblingIndex();
        static string Safe(string s)
        {
            var b = new StringBuilder();
            foreach (var ch in s) b.Append(char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_');
            var r = b.ToString(); return r.Length > 120 ? r.Substring(r.Length - 120) : r;
        }
    }
}
