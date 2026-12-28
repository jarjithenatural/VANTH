using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// Looks for things that are seen but can be walked through: every drawn surface between shin and head height must have something solid close by.
public static class DistrictGhosts
{
    static Vector3 W(float x, float y, float z) => new Vector3(y - 23.8f, z - 0.9f, 358.4f - x);
    static Vector3 L(Vector3 w) => new Vector3(358.4f - w.z, w.x + 23.8f, w.y + 0.9f);
    const float D = 0.25f; const int NX = 750, NY = 505;
    /// Every place the player can get to on foot or with a jump, on a net of 25 cm: cell -> heights of the feet.
    static Dictionary<int, List<float>> Reach(float r, float tall, float climb)
    {
        var cell = new Dictionary<int, List<float>>(NX * NY); var hits = new RaycastHit[24];
        for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++)
        {
            float x = 3f + i * D, y = 21.5f + j * D; List<float> l = null; float probe = 30f;
            for (int k = 0; k < 6; k++) { if (!Physics.SphereCast(W(x, y, probe), r * 0.6f, Vector3.down, out var q, 60f, ~0, QueryTriggerInteraction.Ignore)) break; if (q.normal.y > 0.55f) { var foot = W(x, y, 0); foot.y = q.point.y; if (!Physics.CheckCapsule(foot + Vector3.up * (r + 0.12f), foot + Vector3.up * (tall - r), r * 0.96f, ~0, QueryTriggerInteraction.Ignore)) (l ??= new List<float>()).Add(q.point.y + 0.9f); } probe = q.point.y + 0.9f - r * 0.6f - 0.35f; }
            if (l != null) cell[j * NX + i] = l;
        }
        var got = new Dictionary<int, List<float>>(); var todo = new Queue<(int, float)>(); int s0 = Mathf.RoundToInt((30f - 21.5f) / D) * NX + Mathf.RoundToInt((120f - 3f) / D); foreach (float h in cell[s0]) { todo.Enqueue((s0, h)); got[s0] = new List<float> { h }; }
        while (todo.Count > 0) { var (c, h) = todo.Dequeue(); for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) { int n = c + dj * NX + di; if (n == c || !cell.TryGetValue(n, out var l)) continue; foreach (float z in l) { if (z - h > climb) continue; if (!got.TryGetValue(n, out var g)) got[n] = g = new List<float>(); if (g.Contains(z)) continue; g.Add(z); todo.Enqueue((n, z)); } } }
        return got;
    }
    /// near: how far a seen surface may reach into the space of a player who stands there (his body is 80 cm wide)
    public static string Find(float near = 0.2f, float low = 0.25f, float high = 1.6f, int most = 70, float r = 0.4f, float tall = 1.8f)
    {
        Physics.SyncTransforms(); var stage = Object.FindAnyObjectByType<Vanth.District.DistrictStage>(); var skipMat = new HashSet<string> { "grassblade", "twig", "posters", "paper", "blood", "scorch", "shade", "roadpaint", "patch", "leak", "ground", "wire", "ink", "tape", "sheet" };
        var found = new Dictionary<string, List<Vector3>>(); int tried = 0; var reach = Reach(r, tall, 1.0f);
        bool In(Vector3 l) { int i = Mathf.RoundToInt((l.x - 3f) / D), j = Mathf.RoundToInt((l.y - 21.5f) / D); if (i < 0 || j < 0 || i >= NX || j >= NY) return false; if ((new Vector2(3f + i * D, 21.5f + j * D) - new Vector2(l.x, l.y)).magnitude > near || !reach.TryGetValue(j * NX + i, out var g)) return false; foreach (float h in g) if (l.z > h + low && l.z < h + high) return true; return false; }
        foreach (var mf in stage.world.GetComponentsInChildren<MeshFilter>())
        {
            string n = mf.name; if (!mf.sharedMesh || n.StartsWith("City") || n.StartsWith("Weeds") || n.StartsWith("Grass") || n.StartsWith("Marks") || n.StartsWith("Paper") || n.StartsWith("Blood") || n.StartsWith("Hill") || n.StartsWith("Ground") || n.StartsWith("Smoke") || n == "Ash" || n.EndsWith("_L1") || mf.GetComponentInParent<Vanth.District.ArrivalLift>()) continue;
            var mats = mf.GetComponent<MeshRenderer>().sharedMaterials; using var data = MeshUtility.AcquireReadOnlyMeshData(mf.sharedMesh); var m = data[0]; var v = new Unity.Collections.NativeArray<Vector3>(m.vertexCount, Unity.Collections.Allocator.Temp); m.GetVertices(v); var T = mf.transform.localToWorldMatrix; var P = new Vector3[v.Length]; for (int i = 0; i < P.Length; i++) P[i] = L(T.MultiplyPoint3x4(v[i]));
            for (int s = 0; s < m.subMeshCount; s++)
            {
                string mat = s < mats.Length && mats[s] ? mats[s].name.Replace("District_", "") : "?"; if (skipMat.Contains(mat)) continue; int c = m.GetSubMesh(s).indexCount; var ix = new Unity.Collections.NativeArray<int>(c, Unity.Collections.Allocator.Temp); m.GetIndices(ix, s);
                for (int i = 0; i + 2 < c; i += 3)
                {
                    Vector3 a = P[ix[i]], b = P[ix[i + 1]], d = P[ix[i + 2]]; if (a.x < 2 || a.x > 192 || a.y < 20 || a.y > 150 || a.z > 14) continue; float e = Mathf.Max((b - a).magnitude, (d - a).magnitude, (d - b).magnitude); int k = Mathf.Clamp(Mathf.CeilToInt(e / 0.12f), 1, 90);
                    for (int p = 0; p <= k; p++) for (int q = 0; q <= k - p; q++) { var l = a + (b - a) * (p / (float)k) + (d - a) * (q / (float)k); tried++; if (!In(l)) continue; string key = $"{n}/{mat} @{Mathf.Floor(l.x / 3) * 3:0},{Mathf.Floor(l.y / 3) * 3:0}"; if (!found.TryGetValue(key, out var list)) found[key] = list = new List<Vector3>(); list.Add(l); }
                }
                ix.Dispose();
            }
            v.Dispose();
        }
        // one line for each object and kind of surface
        var sb = new StringBuilder($"{tried} points looked at, {reach.Count} cells reached, {found.Sum(f => f.Value.Count)} points the player can stand in, in {found.Count} places\n");
        foreach (var g in found.GroupBy(f => f.Key.Split('@')[0]).OrderByDescending(g => g.Sum(f => f.Value.Count)).Take(most)) { var all = g.SelectMany(f => f.Value).ToList(); sb.AppendLine($"{g.Key} {all.Count}: " + string.Join(" ", g.OrderByDescending(f => f.Value.Count).Take(7).Select(f => f.Key.Split('@')[1] + $"({f.Value.Min(q => q.z):0.0}..{f.Value.Max(q => q.z):0.0})"))); }
        return sb.ToString();
    }
}
