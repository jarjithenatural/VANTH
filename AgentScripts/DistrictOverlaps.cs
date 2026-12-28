using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// Looks for drawn surfaces that lie in the same place and face the same way: these flicker or show two textures at once.
public static class DistrictOverlaps
{
    static Vector3 L(Vector3 w) => new Vector3(358.4f - w.z, w.x + 23.8f, w.y + 0.9f);
    struct Tri { public Vector3 a, b, c, n; public int who; }
    /// x0..y1: the part of the layout to look at. gap: metres between the two surfaces.
    public static string Find(float x0 = 40, float y0 = 117, float x1 = 100, float y1 = 131, float gap = 0.004f, float step = 0.06f, int most = 60, float zmax = 16)
    {
        var stage = Object.FindAnyObjectByType<Vanth.District.DistrictStage>(); var tris = new List<Tri>(); var names = new List<string>(); var glass = new HashSet<int>();
        foreach (var mf in stage.world.GetComponentsInChildren<MeshFilter>())
        {
            string n = mf.name; if (!mf.sharedMesh || System.Text.RegularExpressions.Regex.IsMatch(n, "^(City|Weeds|Grass|Hill|Smoke|Ash|TREE|Wires)") || mf.GetComponentInParent<Vanth.District.ArrivalLift>()) continue;
            var bb = mf.GetComponent<Renderer>().bounds; var lo = L(bb.min); var hi = L(bb.max); if (Mathf.Max(lo.x, hi.x) < x0 || Mathf.Min(lo.x, hi.x) > x1 || Mathf.Max(lo.y, hi.y) < y0 || Mathf.Min(lo.y, hi.y) > y1) continue;
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials; using var data = MeshUtility.AcquireReadOnlyMeshData(mf.sharedMesh); var m = data[0]; var v = new Unity.Collections.NativeArray<Vector3>(m.vertexCount, Unity.Collections.Allocator.Temp); m.GetVertices(v); var T = mf.transform.localToWorldMatrix; var P = new Vector3[v.Length]; for (int i = 0; i < P.Length; i++) P[i] = L(T.MultiplyPoint3x4(v[i])); v.Dispose();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                string mat = s < mats.Length && mats[s] ? mats[s].name.Replace("District_", "") : "?"; int who = names.Count; names.Add(n + "/" + mat); int c = m.GetSubMesh(s).indexCount; var ix = new Unity.Collections.NativeArray<int>(c, Unity.Collections.Allocator.Temp); m.GetIndices(ix, s);
                for (int i = 0; i + 2 < c; i += 3) { var t = new Tri { a = P[ix[i]], b = P[ix[i + 1]], c = P[ix[i + 2]], who = who }; if (Mathf.Min(t.a.z, t.b.z, t.c.z) > zmax || Mathf.Max(t.a.x, t.b.x, t.c.x) < x0 || Mathf.Min(t.a.x, t.b.x, t.c.x) > x1 || Mathf.Max(t.a.y, t.b.y, t.c.y) < y0 || Mathf.Min(t.a.y, t.b.y, t.c.y) > y1) continue; t.n = Vector3.Cross(t.b - t.a, t.c - t.a); if (t.n.magnitude < 2e-4f) continue; t.n = t.n.normalized; tris.Add(t); }
                ix.Dispose();
            }
        }
        // cells of 50 cm; a triangle is entered wherever its box reaches
        const float C = 0.5f; var grid = new Dictionary<(int, int, int), List<int>>(); for (int i = 0; i < tris.Count; i++) { var t = tris[i]; var lo = Vector3.Min(t.a, Vector3.Min(t.b, t.c)) - Vector3.one * 0.01f; var hi = Vector3.Max(t.a, Vector3.Max(t.b, t.c)) + Vector3.one * 0.01f; lo = Vector3.Max(lo, new Vector3(x0, y0, -20)); hi = Vector3.Min(hi, new Vector3(x1, y1, zmax)); for (int x = Mathf.FloorToInt(lo.x / C); x <= Mathf.FloorToInt(hi.x / C); x++) for (int y = Mathf.FloorToInt(lo.y / C); y <= Mathf.FloorToInt(hi.y / C); y++) for (int z = Mathf.FloorToInt(lo.z / C); z <= Mathf.FloorToInt(hi.z / C); z++) { if (!grid.TryGetValue((x, y, z), out var l)) grid[(x, y, z)] = l = new List<int>(); l.Add(i); } }
        var pairs = new Dictionary<string, List<Vector3>>(); long tried = 0;
        for (int i = 0; i < tris.Count; i++)
        {
            var t = tris[i]; float e1 = (t.b - t.a).magnitude, e2 = (t.c - t.a).magnitude, e3 = (t.c - t.b).magnitude, e = Mathf.Max(e1, e2, e3); int k = Mathf.Clamp(Mathf.CeilToInt(e / step), 2, 160); (int, int, int) was = (int.MinValue, 0, 0); List<int> l = null;
            for (int p = 0; p < k; p++) for (int q = 0; q < k - p; q++)
            {
                var at = t.a + (t.b - t.a) * ((p + 0.33f) / k) + (t.c - t.a) * ((q + 0.33f) / k); if (at.x < x0 || at.x > x1 || at.y < y0 || at.y > y1 || at.z > zmax) continue; var key = (Mathf.FloorToInt(at.x / C), Mathf.FloorToInt(at.y / C), Mathf.FloorToInt(at.z / C)); if (key != was) { was = key; grid.TryGetValue(key, out l); } if (l == null) continue;
                foreach (int j in l)
                {
                    if (j <= i) continue; var o = tris[j]; if (Vector3.Dot(o.n, t.n) < 0.9995f || Mathf.Abs(Vector3.Dot(at - o.a, o.n)) > gap) continue; tried++;
                    var x = at - o.n * Vector3.Dot(at - o.a, o.n); if (Vector3.Dot(Vector3.Cross(o.b - o.a, x - o.a), o.n) < 1e-5f || Vector3.Dot(Vector3.Cross(o.c - o.b, x - o.b), o.n) < 1e-5f || Vector3.Dot(Vector3.Cross(o.a - o.c, x - o.c), o.n) < 1e-5f) continue;
                    string a = names[t.who], b = names[o.who], w = string.CompareOrdinal(a, b) < 0 ? a + " + " + b : b + " + " + a; if (!pairs.TryGetValue(w, out var g)) pairs[w] = g = new List<Vector3>(); g.Add(at);
                }
            }
        }
        var sb = new StringBuilder($"{tris.Count} triangles, {pairs.Count} kinds of overlap\n");
        foreach (var g in pairs.OrderByDescending(g => g.Value.Count).Take(most)) sb.AppendLine($"{g.Value.Count,6} {g.Key}: " + string.Join(" ", g.Value.GroupBy(q => (Mathf.Floor(q.x / 2) * 2, Mathf.Floor(q.y / 2) * 2, Mathf.Floor(q.z))).OrderByDescending(q => q.Count()).Take(5).Select(q => $"({q.Average(r => r.x):0.0},{q.Average(r => r.y):0.0},{q.Average(r => r.z):0.0})")));
        return sb.ToString();
    }
}
