using System.Collections.Generic;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// Where the Double can crawl: a grid over one flat floor, measured once from the colliders at its own size (22 cm wide, 20 cm high), so it fits under
    /// a fence and through a hole for pipes where a person does not. Doors that sink are asked anew every time.
    /// </summary>
    public class CrawlMap : MonoBehaviour
    {
        [Tooltip("World.")] public Bounds area; public float cell = 0.12f, floor; [Tooltip("Half its width, and its height.")] public float half = 0.11f, tall = 0.20f;
        int nx, nz; bool[] free, low, wall; sbyte[] door; float[] cost; int[] from, stamp; bool[] done; int run; readonly List<(float f, int i)> heap = new List<(float, int)>();
        public int FreeCells { get; private set; }
        public bool Ready => free != null;
        void Start() => Measure();
        int I(int x, int z) => x + z * nx;
        Vector3 P(int i) => new Vector3(area.min.x + (i % nx + 0.5f) * cell, floor, area.min.z + (i / nx + 0.5f) * cell);
        bool Cell(Vector3 p, out int i) { int x = Mathf.FloorToInt((p.x - area.min.x) / cell), z = Mathf.FloorToInt((p.z - area.min.z) / cell); i = I(Mathf.Clamp(x, 0, nx - 1), Mathf.Clamp(z, 0, nz - 1)); return x >= 0 && z >= 0 && x < nx && z < nz; }
        static bool Counts(Collider c) { if (c.isTrigger || c.attachedRigidbody && !c.attachedRigidbody.isKinematic) return false; return !c.GetComponentInParent<Parkour.Player.PlayerMovement>() && !c.GetComponentInParent<DoubleBody>() && !c.GetComponentInParent<SinkDoor>(); }

        /// <summary>Measures the floor again (once at the start; again after something was built or moved).</summary>
        public void Measure()
        {
            Physics.SyncTransforms(); nx = Mathf.CeilToInt(area.size.x / cell); nz = Mathf.CeilToInt(area.size.z / cell); int n = nx * nz; free = new bool[n]; low = new bool[n]; wall = new bool[n]; door = new sbyte[n]; cost = new float[n]; from = new int[n]; stamp = new int[n]; done = new bool[n]; run = 0; FreeCells = 0; var hit = new Collider[16];
            bool Any(Vector3 c, Vector3 h) { int k = Physics.OverlapBoxNonAlloc(c, h, hit, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore); for (int j = 0; j < k; j++) if (Counts(hit[j])) return true; return false; }
            for (int i = 0; i < n; i++)
            {
                var p = P(i); door[i] = -1; for (int d = 0; d < SinkDoor.All.Count; d++) if (SinkDoor.All[d].Covers(p)) door[i] = (sbyte)d;
                free[i] = !Any(p + Vector3.up * (0.03f + tall * 0.5f), new Vector3(half, tall * 0.5f, half)) && Physics.Raycast(p + Vector3.up * 0.15f, Vector3.down, 0.2f, ~0, QueryTriggerInteraction.Ignore); if (!free[i]) continue; FreeCells++;
                low[i] = Any(p + Vector3.up * 0.55f, new Vector3(half, 0.25f, half));
            }
            for (int i = 0; i < n; i++) if (free[i]) { int x = i % nx, z = i / nx; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int X = x + a, Z = z + b; if (X < 0 || Z < 0 || X >= nx || Z >= nz || !free[I(X, Z)]) wall[i] = true; } }
        }
        /// <summary>No room to raise the arm here: a hole, a fence, a door that is half shut.</summary>
        public bool Low(Vector3 p) { if (!Cell(p, out int i)) return false; if (low[i]) return true; foreach (var d in SinkDoor.All) if (d.Height < 0.8f && d.Covers(p, 0.15f)) return true; return false; }
        public bool Free(Vector3 p) => Cell(p, out int i) && free[i] && door[i] < 0;
        /// <summary>May it pass here, if it arrives in so many seconds? A door has to be open wide enough then, even if it is let go now.</summary>
        bool Pass(int i, float seconds) => free[i] && (door[i] < 0 || door[i] < SinkDoor.All.Count && SinkDoor.All[door[i]].GapIn(seconds) > tall + 0.06f);
        /// <summary>The nearest free place on the floor.</summary>
        public bool Nearest(Vector3 p, out Vector3 at, float within = 0.8f)
        {
            at = p; Cell(p, out int c); int cx = c % nx, cz = c / nx, r = Mathf.CeilToInt(within / cell); float best = float.MaxValue; for (int a = -r; a <= r; a++) for (int b = -r; b <= r; b++) { int x = cx + a, z = cz + b; if (x < 0 || z < 0 || x >= nx || z >= nz) continue; int i = I(x, z); if (!free[i] || door[i] >= 0) continue; var q = P(i); float d = (q - new Vector3(p.x, floor, p.z)).sqrMagnitude; if (d < best) { best = d; at = q; } }
            return best < within * within;
        }

        void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (heap[p].f <= heap[c].f) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
        int Pop() { int top = heap[0].i, last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int c = 0; while (true) { int l = c * 2 + 1, r = l + 1, m = c; if (l < last && heap[l].f < heap[m].f) m = l; if (r < last && heap[r].f < heap[m].f) m = r; if (m == c) break; (heap[m], heap[c]) = (heap[c], heap[m]); c = m; } return top; }
        /// <summary>
        /// The way from a to b, or null if there is none now. speed: how fast it crawls, to know what a sinking door will still leave open when it gets there.
        /// </summary>
        public List<Vector3> Way(Vector3 a, Vector3 b, float speed)
        {
            if (!Ready || !Nearest(a, out var s) || !Nearest(b, out var g)) return null; Cell(s, out int S); Cell(g, out int G); run++; heap.Clear(); cost[S] = 0f; from[S] = -1; stamp[S] = run; done[S] = false; Push(0f, S); int gx = G % nx, gz = G / nx;
            while (heap.Count > 0)
            {
                int i = Pop(); if (done[i] && stamp[i] == run) continue; done[i] = true; if (i == G) break; int x = i % nx, z = i / nx;
                for (int u = -1; u <= 1; u++) for (int v = -1; v <= 1; v++)
                    {
                        if (u == 0 && v == 0) continue; int X = x + u, Z = z + v; if (X < 0 || Z < 0 || X >= nx || Z >= nz) continue; int j = I(X, Z); if (stamp[j] == run && done[j]) continue; float step = cell * (u != 0 && v != 0 ? 1.4142f : 1f), c = cost[i] + step * (wall[j] ? 1.9f : 1f); if (!Pass(j, c / speed)) continue; if (u != 0 && v != 0 && (!free[I(X, z)] || !free[I(x, Z)])) continue;
                        if (stamp[j] == run && c >= cost[j]) continue; stamp[j] = run; done[j] = false; cost[j] = c; from[j] = i; int dx = Mathf.Abs(X - gx), dz = Mathf.Abs(Z - gz); Push(c + cell * (Mathf.Max(dx, dz) + 0.4142f * Mathf.Min(dx, dz)), j);
                    }
            }
            if (stamp[G] != run || !done[G]) return null; var raw = new List<Vector3>(); for (int i = G; i >= 0; i = from[i]) raw.Add(P(i)); raw.Reverse();
            // pull the string tight, but keep off the walls
            var way = new List<Vector3> { raw[0] }; int at = 0; while (at < raw.Count - 1) { int to = at + 1; for (int k = Mathf.Min(raw.Count - 1, at + 40); k > at + 1; k--) if (Clear(raw[at], raw[k])) { to = k; break; } way.Add(raw[to]); at = to; } return way;
        }
        bool Clear(Vector3 a, Vector3 b) { float l = Vector3.Distance(a, b); int n = Mathf.CeilToInt(l / (cell * 0.5f)); for (int k = 0; k <= n; k++) { if (!Cell(Vector3.Lerp(a, b, k / (float)n), out int i) || !free[i] || wall[i] || door[i] >= 0) return false; } return true; }
        /// <summary>Is this doorway still open enough for something that gets there in so many seconds?</summary>
        public bool Shuts(Vector3 p, float seconds) => !Cell(p, out int i) || !Pass(i, seconds);
        /// <summary>Free places that can be reached from here, at least and at most so far along the floor.</summary>
        public List<Vector3> Around(Vector3 p, float least, float most, float speed)
        {
            var list = new List<Vector3>(); if (!Ready || !Nearest(p, out var s)) return list; Cell(s, out int S); run++; heap.Clear(); cost[S] = 0f; stamp[S] = run; done[S] = false; Push(0f, S);
            while (heap.Count > 0) { int i = Pop(); if (done[i] && stamp[i] == run) continue; done[i] = true; if (cost[i] > most) break; if (cost[i] >= least && !wall[i] && door[i] < 0) list.Add(P(i)); int x = i % nx, z = i / nx; for (int k = 0; k < 4; k++) { int X = x + (k == 0 ? 1 : k == 1 ? -1 : 0), Z = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (X < 0 || Z < 0 || X >= nx || Z >= nz) continue; int j = I(X, Z); float c = cost[i] + cell; if (!Pass(j, 0f) || stamp[j] == run && (done[j] || c >= cost[j])) continue; stamp[j] = run; done[j] = false; cost[j] = c; Push(c, j); } }
            return list;
        }
    }
}
