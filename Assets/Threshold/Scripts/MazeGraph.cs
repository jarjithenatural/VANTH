using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The Threshold's layout as a graph of cells (written by the builder from the same data it builds the stone
    /// from, so the two can't disagree). The stalker walks it, and sound travels along it: a noise behind a wall
    /// reaches you the long way round, through the openings, never straight through the stone.
    ///
    /// Cells are square, `cell` metres, in a `width` x `depth` grid whose (0,0) cell starts at `origin` (min x, min z).
    /// Every walkable route between two neighbouring cells passes through the middle of their shared side
    /// (openings are always centred), so cell centre -> side midpoint -> next centre is always clear floor.
    /// </summary>
    public class MazeGraph : MonoBehaviour
    {
        public int width = 16, depth = 14;
        public float cell = 12f;
        public Vector3 origin;
        [Tooltip("open to +X neighbour, per cell (x + z * width)")] public bool[] openX;
        [Tooltip("open to +Z neighbour, per cell")] public bool[] openZ;
        [Tooltip("Cells that are inside one hall (no walls between them), for search radius and patrol picks.")]
        public int[] room;

        public static MazeGraph Instance { get; private set; }
        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        public int Count => width * depth;
        public int X(int i) => i % width;
        public int Z(int i) => i / width;
        public int Index(int x, int z) => x + z * width;
        public bool InGrid(int x, int z) => x >= 0 && z >= 0 && x < width && z < depth;

        public Vector3 Centre(int i) => origin + new Vector3((X(i) + 0.5f) * cell, 0f, (Z(i) + 0.5f) * cell);

        /// <summary>The cell under p, or -1 outside the grid.</summary>
        public int CellOf(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - origin.x) / cell), z = Mathf.FloorToInt((p.z - origin.z) / cell);
            return InGrid(x, z) ? Index(x, z) : -1;
        }

        /// <summary>The cell under p, or the nearest one if p is outside the grid (the entrance hall, the way out).</summary>
        public int NearestCell(Vector3 p)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((p.x - origin.x) / cell), 0, width - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt((p.z - origin.z) / cell), 0, depth - 1);
            return Index(x, z);
        }

        public bool Open(int a, int b)
        {
            int ax = X(a), az = Z(a), bx = X(b), bz = Z(b);
            if (az == bz && Mathf.Abs(ax - bx) == 1) return openX[Mathf.Min(a, b)];
            if (ax == bx && Mathf.Abs(az - bz) == 1) return openZ[Index(ax, Mathf.Min(az, bz))];
            return false;
        }

        readonly List<int> nb = new List<int>(4);
        public List<int> Neighbours(int i)
        {
            nb.Clear();
            int x = X(i), z = Z(i);
            if (x + 1 < width && openX[i]) nb.Add(i + 1);
            if (x > 0 && openX[i - 1]) nb.Add(i - 1);
            if (z + 1 < depth && openZ[i]) nb.Add(i + width);
            if (z > 0 && openZ[i - width]) nb.Add(i - width);
            return nb;
        }

        public int Degree(int i) => Neighbours(i).Count;

        /// <summary>Midpoint of the side shared by neighbouring cells a and b.</summary>
        public Vector3 Gate(int a, int b) => (Centre(a) + Centre(b)) * 0.5f;

        // ------------------------------------------------------------------ distances (breadth-first: all steps cost one cell)
        int[] dist; int[] queue; int distFrom = -1, distFrame = -1;

        /// <summary>Steps along open sides from cell `from` to every cell (cached per frame and source).</summary>
        public int[] StepsFrom(int from)
        {
            if (dist == null || dist.Length != Count) { dist = new int[Count]; queue = new int[Count]; }
            if (from == distFrom && distFrame == Time.frameCount) return dist;
            for (int i = 0; i < dist.Length; i++) dist[i] = int.MaxValue;
            int head = 0, tail = 0;
            dist[from] = 0; queue[tail++] = from;
            while (head < tail)
            {
                int c = queue[head++];
                foreach (int n in Neighbours(c))
                    if (dist[n] == int.MaxValue) { dist[n] = dist[c] + 1; queue[tail++] = n; }
            }
            distFrom = from; distFrame = Time.frameCount;
            return dist;
        }

        /// <summary>
        /// How far a sound made at `a` has to travel to reach `b`, along the corridors: straight within one cell or
        /// between neighbours with an open side, otherwise centre to centre through the openings. Height adds on.
        /// </summary>
        public float WalkDistance(Vector3 a, Vector3 b)
        {
            int ca = NearestCell(a), cb = NearestCell(b);
            float dy = Mathf.Abs(a.y - b.y);
            Vector3 fa = new Vector3(a.x, 0f, a.z), fb = new Vector3(b.x, 0f, b.z);
            if (ca == cb || Open(ca, cb)) return Vector3.Distance(fa, fb) + dy * 0.5f;
            var d = StepsFrom(ca);
            if (d[cb] == int.MaxValue) return float.PositiveInfinity;
            Vector3 cA = Centre(ca), cB = Centre(cb);
            return Vector3.Distance(fa, cA) + d[cb] * cell + Vector3.Distance(cB, fb) + dy * 0.5f;
        }

        // ------------------------------------------------------------------ paths
        /// <summary>A walkable path (cell centres and side midpoints) from the cell of `from` to the cell of `to`,
        /// ending at `to` itself (clamped into its cell).</summary>
        public List<Vector3> Path(Vector3 from, Vector3 to)
        {
            var pts = new List<Vector3>();
            int a = NearestCell(from), b = NearestCell(to);
            var d = StepsFrom(b); // walk downhill from a toward b
            if (d[a] == int.MaxValue) return pts;
            int c = a;
            int guard = Count;
            while (c != b && guard-- > 0)
            {
                int next = -1, best = d[c];
                foreach (int n in Neighbours(c)) if (d[n] < best) { best = d[n]; next = n; }
                if (next < 0) break;
                if (c != a || ((from - Centre(a)).sqrMagnitude > 1f && !InLine(from, Centre(a), Gate(c, next)))) pts.Add(Centre(c));
                pts.Add(Gate(c, next));
                c = next;
            }
            pts.Add(ClampInto(b, to));
            return pts;
        }

        /// <summary>Already on the line from a cell's centre out to one of its gates (so walking back to the
        /// centre first would be a step backwards).</summary>
        static bool InLine(Vector3 p, Vector3 centre, Vector3 gate)
        {
            Vector3 d = gate - centre; d.y = 0f; float len = d.magnitude;
            if (len < 1e-3f) return true;
            d /= len;
            Vector3 v = p - centre; v.y = 0f;
            float along = Vector3.Dot(v, d);
            return along > -0.5f && (v - d * along).magnitude < 1f;
        }

        /// <summary>Keep a point inside its cell's open floor (away from the walls) so a walker can stand there.</summary>
        public Vector3 ClampInto(int i, Vector3 p)
        {
            Vector3 c = Centre(i);
            float m = cell * 0.5f - 2.2f;
            return new Vector3(Mathf.Clamp(p.x, c.x - m, c.x + m), c.y, Mathf.Clamp(p.z, c.z - m, c.z + m));
        }

        /// <summary>
        /// A point a walker can stand on near p: on the straight lines through its cell's centre (the cross a
        /// walker uses), so it never ends up inside a pillar, platform or alcove placed off those lines.
        /// </summary>
        public Vector3 StandNear(Vector3 p)
        {
            int i = NearestCell(p);
            Vector3 c = Centre(i);
            float m = cell * 0.5f - 1.2f;
            float dx = Mathf.Clamp(p.x - c.x, -m, m), dz = Mathf.Clamp(p.z - c.z, -m, m);
            return Mathf.Abs(dx) > Mathf.Abs(dz) ? new Vector3(c.x + dx, c.y, c.z) : new Vector3(c.x, c.y, c.z + dz);
        }

        /// <summary>Cells reachable in at most `steps` steps from cell i.</summary>
        public List<int> Around(int i, int steps)
        {
            var d = StepsFrom(i);
            var list = new List<int>();
            for (int k = 0; k < Count; k++) if (d[k] <= steps) list.Add(k);
            return list;
        }

        void OnDrawGizmosSelected()
        {
            if (openX == null) return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
            for (int i = 0; i < Count; i++)
                foreach (int n in Neighbours(i)) if (n > i) Gizmos.DrawLine(Centre(i) + Vector3.up, Centre(n) + Vector3.up);
        }
    }
}
