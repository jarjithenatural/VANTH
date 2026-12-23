using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    // Surfaces: the body leaves the floor under the brain's anchor and climbs. A route is a line of contact points on
    // the stone (with their normals): up a wall and along it beside the corridor the brain walks (kept in step with
    // the anchor), up onto the underside of a lintel to hang there over a doorway, high on a wall to cling and watch,
    // and the drop back down (onto the anchor, or onto someone below). Routes are measured with rays when they are
    // made, so they fit whatever stone is there; one that cannot be measured is not made.
    public partial class StalkerBody
    {
        [Header("Surfaces")]
        [Tooltip("May it climb walls and hang from lintels at all.")]
        public bool allowSurfaces = true;
        [Tooltip("Crawling speed on walls and ceilings when it climbs on its own time (m/s).")]
        public float climbSpeed = 3.2f;
        [Tooltip("Fastest it may move along a surface route while keeping up with the brain (m/s): walking / hunting.")]
        public float surfaceMaxSpeed = 5f, surfaceMaxSpeedHunt = 15f;
        [Tooltip("Height range of a run along a wall (m).")]
        public Vector2 wallRunHeight = new Vector2(2.4f, 4.6f);

        public enum RouteKind { WallRun, Perch, WallPerch, Drop }
        class Route
        {
            public RouteKind kind;
            public readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(), f = new List<Vector3>();
            public readonly List<float> key = new List<float>();
            public readonly List<bool> air = new List<bool>();
            public Vector3 axisO, axisD; public bool timeBased, hold, hunt;
            public Vector3 look;
            public void Add(Vector3 pos, Vector3 nrm, Vector3 fwd, float k, bool inAir = false)
            {
                if (key.Count > 0 && k <= key[key.Count - 1] + 1e-4f) k = key[key.Count - 1] + 1e-3f;
                p.Add(pos); n.Add(nrm.normalized); f.Add(fwd); key.Add(k); air.Add(inAir);
            }
            public float End => key.Count > 0 ? key[key.Count - 1] : 0f;
            public void Sample(float k, out Vector3 pos, out Vector3 nrm, out Vector3 fwd, out bool inAir, out float ratio)
            {
                int i = 0, hi = key.Count - 1;
                if (k <= key[0]) { pos = p[0]; nrm = n[0]; fwd = f[0]; inAir = air[0]; ratio = 1f; return; }
                if (k >= key[hi]) { pos = p[hi]; nrm = n[hi]; fwd = f[hi]; inAir = air[hi]; ratio = 1f; return; }
                int lo = 0;
                while (hi - lo > 1) { int m = (lo + hi) >> 1; if (key[m] <= k) lo = m; else hi = m; }
                i = lo;
                float s = (k - key[i]) / Mathf.Max(1e-5f, key[i + 1] - key[i]);
                pos = Vector3.Lerp(p[i], p[i + 1], s);
                nrm = Vector3.Slerp(n[i], n[i + 1], s).normalized;
                fwd = Vector3.Slerp(f[i], f[i + 1], s);
                inAir = air[i] || air[i + 1] && s > 0.5f;
                ratio = Vector3.Distance(p[i], p[i + 1]) / Mathf.Max(1e-4f, key[i + 1] - key[i]);
            }
        }

        Route route; float routeKey; bool perched, inAirNow;
        Vector3 perchLook; Quaternion frameTarget = Quaternion.identity;
        /// <summary>The body stands on the floor under the brain's anchor (not on a wall, a ceiling, or in the air).</summary>
        public bool OnFloor => route == null || onFloorNow;
        bool onFloorNow = true;
        public bool InAir => route != null && inAirNow;
        /// <summary>The brain must not walk on while this is true (climbing to a perch, hanging there, dropping).</summary>
        public bool HoldsAnchor => route != null && route.hold;
        /// <summary>The brain should scale its pace by this, so the body can keep up on a longer route than the floor's.</summary>
        public float PaceScale { get; private set; } = 1f;
        public bool Perched => perched;
        public RouteKind? CurrentRoute => route != null ? route.kind : (RouteKind?)null;
        public int WallRuns { get; private set; }
        public int Perches { get; private set; }
        public int Drops { get; private set; }
        /// <summary>It came down from a surface at this floor point (the brain moves its anchor there).</summary>
        public event System.Action<Vector3> Landed;

        float FloorY => graph ? graph.origin.y : transform.position.y;

        float AirRemaining()
        {
            if (route == null) return 0.2f;
            for (int i = 0; i < route.key.Count; i++)
                if (route.key[i] > routeKey && !route.air[i])
                    return route.timeBased ? route.key[i] - routeKey : Mathf.Max(0.1f, (route.key[i] - routeKey) / Mathf.Max(1f, speed));
            return 0.2f;
        }

        Vector3 PerchLook() => perchLook;

        void UpdateFrame(float dt)
        {
            Vector3 ap = transform.position;
            Quaternion ar = transform.rotation;
            PaceScale = 1f;
            if (route == null)
            {
                Fp = ap;
                Fr = OnFloorFrameBlend(ar, dt);
                inAirNow = false; onFloorNow = true; perched = false;
                return;
            }
            float ratio;
            if (route.timeBased) routeKey += dt;
            else
            {
                // a wall run: in step with the anchor along the corridor; if the brain turns off it, come down
                Vector3 d = ap - route.axisO; float along = Vector3.Dot(d, route.axisD);
                Vector3 off = d - route.axisD * along; off.y = 0f;
                if (off.magnitude > 1.6f || along < routeKey - 3f) { DropTo(ap, false); return; }
                routeKey = Mathf.Max(routeKey, along);
            }
            route.Sample(routeKey, out Vector3 p, out Vector3 n, out Vector3 fw, out bool air, out ratio);
            if (!route.timeBased)
            {
                // keep the body's speed sane: the brain slows while the route is longer than the floor under it
                float limit = route.hunt ? surfaceMaxSpeedHunt : surfaceMaxSpeed;
                float bodySpeed = Mathf.Max(0.01f, speed) * ratio;
                PaceScale = Mathf.Clamp(limit / bodySpeed, 0.25f, 1f);
            }
            Fp = p;
            Vector3 fwd = Vector3.ProjectOnPlane(fw, n); if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(Fw, n);
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(Vector3.forward, n);
            Quaternion want = Quaternion.LookRotation(fwd.normalized, n);
            Fr = Quaternion.Slerp(Fr, want, 1f - Mathf.Exp(-dt * (air ? 9f : 16f)));
            inAirNow = air;
            onFloorNow = !air && Vector3.Dot(n, Vector3.up) > 0.97f && p.y - FloorY < 0.25f;

            if (routeKey >= route.End - 1e-4f)
            {
                switch (route.kind)
                {
                    case RouteKind.Perch:
                    case RouteKind.WallPerch:
                        perched = true; break;                                  // it stays, until told to come down
                    case RouteKind.Drop:
                        Landed?.Invoke(Fp); landing = 1f; route = null; perched = false; onFloorNow = true; break;
                    default:
                        route = null; break;
                }
            }
        }

        // on the floor the frame is the anchor's; coming off a route it settles back over a few frames
        Quaternion OnFloorFrameBlend(Quaternion ar, float dt)
        {
            if (Quaternion.Angle(Fr, ar) < 0.5f) return ar;
            return Quaternion.Slerp(Fr, ar, 1f - Mathf.Exp(-dt * 14f));
        }

        // ================================================================== requests
        /// <summary>
        /// Up a wall beside the straight corridor ahead and along it, in step with the anchor, then down (or, hunting,
        /// a leap down). Needs a long enough straight run and a wall that is really there. False if not possible.
        /// </summary>
        public bool TryWallRun(IReadOnlyList<Vector3> path, bool hunt)
        {
            if (!allowSurfaces || route != null || !OnFloor || xQuad < 0.95f || flipping || bFlip > 0.01f || path == null || path.Count == 0) return false;
            Vector3 a = transform.position; a.y = FloorY;
            Vector3 dir = path[0] - a; dir.y = 0f;
            if (dir.magnitude < 0.5f) return false;
            dir.Normalize();
            Vector3 b = path[0]; b.y = FloorY;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 seg = path[i] - path[i - 1]; seg.y = 0f;
                if (seg.magnitude < 0.1f) continue;
                if (Vector3.Angle(seg, dir) > 4f) break;
                b = path[i]; b.y = FloorY;
            }
            float len = Vector3.Dot(b - a, dir);
            if (len < (hunt ? 13f : 10f)) return false;
            float H = hunt ? Random.Range(wallRunHeight.x, Mathf.Lerp(wallRunHeight.x, wallRunHeight.y, 0.4f)) : Random.Range(wallRunHeight.x, wallRunHeight.y);
            int first = Random.value < 0.5f ? -1 : 1;
            for (int k = 0; k < 2; k++)
            {
                var r = BuildWallRun(a, dir, len, H, k == 0 ? first : -first, hunt);
                if (r != null) { route = r; routeKey = 0f; WallRuns++; return true; }
            }
            return false;
        }

        Route BuildWallRun(Vector3 a, Vector3 dir, float len, float H, int side, bool hunt)
        {
            Vector3 up = Vector3.up, sd = Vector3.Cross(up, dir) * side;
            const float step = 0.5f;
            int N = Mathf.FloorToInt((len - 0.8f) / step);
            if (N < 10) return null;
            var w = new float[N]; var ok = new bool[N];
            for (int k = 0; k < N; k++)
            {
                float s = 0.5f + k * step;
                Vector3 c = a + dir * s + up * H;
                ok[k] = Physics.Raycast(c, sd, out var h1, 8f, ~0, QueryTriggerInteraction.Ignore) && Vector3.Dot(h1.normal, -sd) > 0.92f
                     && Physics.Raycast(c + up * 1.4f, sd, out var h2, 8.5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h2.distance - h1.distance) < 0.25f
                     && Physics.Raycast(a + dir * s + up * 0.5f, sd, out var h3, 8.5f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h3.distance - h1.distance) < 0.25f;
                w[k] = ok[k] ? h1.distance : 0f;
            }
            // the longest stretch of one flat wall (a short gap, under 2.6 m, it leaps across)
            int bestA = -1, bestB = -1;
            for (int k = 0; k < N; k++)
            {
                if (!ok[k]) continue;
                int e = k; float wref = w[k];
                int j = k + 1;
                while (j < N)
                {
                    if (ok[j] && Mathf.Abs(w[j] - wref) < 0.2f) { e = j; j++; continue; }
                    int g = j; while (g < N && !ok[g]) g++;
                    if (g < N && g - j <= 5 && Mathf.Abs(w[g] - wref) < 0.2f) { j = g; continue; }
                    break;
                }
                if (bestA < 0 || e - k > bestB - bestA) { bestA = k; bestB = e; }
                k = e;
            }
            if (bestA < 0) return null;
            float sA = 0.5f + bestA * step, sB = 0.5f + bestB * step;
            float W = 0f; int cnt = 0;
            for (int k = bestA; k <= bestB; k++) if (ok[k]) { W += w[k]; cnt++; }
            W /= Mathf.Max(1, cnt);
            if (W < 1.2f || W > 7.5f) return null;

            // the body's way across the corridor, up the corner, onto the wall: floor, a quarter arc, wall
            const float rho = 0.7f;
            float lFloor = Mathf.Max(0f, W - rho), lArc = Mathf.PI * 0.5f * rho, lWall = Mathf.Max(0f, H - rho);
            float total = lFloor + lArc + lWall;
            float entry = hunt ? Mathf.Clamp(total * 0.45f, 2.6f, 4.2f) : Mathf.Clamp(total * 0.38f, 2.2f, 3.6f);
            float exit = hunt ? 3.4f : entry;
            float s0 = 0.2f, s1 = s0 + entry;
            if (sA > s1 + 0.25f) { s0 = sA - entry + 0.25f; s1 = s0 + entry; }
            if (s0 < 0.1f) return null;
            float s3 = Mathf.Min(len - 0.3f, sB + exit * 0.5f), s2 = s3 - exit;
            if (s2 - s1 < 3f) return null;

            var r = new Route { kind = RouteKind.WallRun, axisO = a, axisD = dir, hunt = hunt };
            r.Add(a + dir * 0f, up, dir, 0f);
            r.Add(a + dir * s0, up, dir, s0);
            // entry: across and up
            const int M = 14;
            for (int j = 1; j <= M; j++)
            {
                float lam = total * j / M, s = s0 + entry * j / M;
                CrossSection(lam, W, rho, lFloor, lArc, out float x, out float y, out float nx, out float ny);
                r.Add(a + dir * s + sd * x + up * y, -sd * nx + up * ny, dir, s, hunt && lam > lFloor * 0.6f && lam < total - 0.4f);
            }
            // along the wall: rising and falling a little, a hand-over-hand rhythm in the height
            float seed = Random.value * 10f;
            for (float s = s1 + step; s < s2; s += step)
            {
                int k = Mathf.Clamp(Mathf.RoundToInt((s - 0.5f) / step), 0, N - 1);
                float amp = 0.35f * Mathf.Clamp01((s - s1) / 2f) * Mathf.Clamp01((s2 - s) / 2f);
                bool gap = !ok[k];
                r.Add(a + dir * s + sd * W + up * (H + amp * Mathf.Sin(s * 0.55f + seed)), -sd, dir, s, gap);
            }
            if (hunt)
            {
                // a leap down to the corridor floor ahead: pushes off, turns in the air, lands on all fours
                Vector3 p0 = a + dir * s2 + sd * W + up * H, p2 = a + dir * s3;
                Vector3 p1 = Vector3.Lerp(p0, p2, 0.5f) + up * 0.8f - sd * 0.5f;
                for (int j = 1; j <= 10; j++)
                {
                    float e = j / 10f, s = Mathf.Lerp(s2, s3, e);
                    Vector3 q = (1 - e) * (1 - e) * p0 + 2 * (1 - e) * e * p1 + e * e * p2;
                    r.Add(q, Vector3.Slerp(-sd, up, Mathf.SmoothStep(0f, 1f, e * 1.25f)), dir, s, j < 10);
                }
            }
            else
            {
                // down the corner and back across to the middle
                for (int j = 1; j <= M; j++)
                {
                    float lam = total * (1f - (float)j / M), s = s2 + exit * j / M;
                    CrossSection(lam, W, rho, lFloor, lArc, out float x, out float y, out float nx, out float ny);
                    r.Add(a + dir * s + sd * x + up * y, -sd * nx + up * ny, dir, s);
                }
            }
            r.Add(a + dir * Mathf.Min(len, s3 + 0.5f), up, dir, Mathf.Min(len, s3 + 0.5f));
            return r;
        }

        /// <summary>A point of the floor-to-wall path in the corridor's cross-section: x toward the wall, y up; normal (nx toward the wall, ny up).</summary>
        static void CrossSection(float lam, float W, float rho, float lFloor, float lArc, out float x, out float y, out float nx, out float ny)
        {
            if (lam <= lFloor) { x = lam; y = 0f; nx = 0f; ny = 1f; return; }
            if (lam <= lFloor + lArc)
            {
                float th = -Mathf.PI * 0.5f + (lam - lFloor) / rho;   // around the corner's centre (W - rho, rho)
                float cx = W - rho, cy = rho;
                x = cx + rho * Mathf.Cos(th); y = cy + rho * Mathf.Sin(th);
                nx = -Mathf.Cos(th); ny = -Mathf.Sin(th);
                return;
            }
            x = W; y = rho + (lam - lFloor - lArc); nx = -1f; ny = 0f;
        }

        /// <summary>
        /// Up the face of the wall beside a doorway, over its top edge and under the lintel: it hangs there, upside
        /// down, over the way through, and turns to face `watch`. False if there is no lintel it can use.
        /// </summary>
        public bool TryPerchLintel(Vector3 door, Vector3 passageDir, Vector3 watch)
        {
            if (!allowSurfaces || route != null || !OnFloor || flipping) return false;
            Vector3 up = Vector3.up; float fy = FloorY; door.y = fy;
            passageDir.y = 0f; if (passageDir.sqrMagnitude < 0.01f) return false;
            Vector3 ad = passageDir.normalized;
            Vector3 here = transform.position; here.y = fy;
            if (Vector3.Dot(door - here, ad) < 0f) ad = -ad;        // ad: from the anchor's side into the passage
            Vector3 rgt = Vector3.Cross(up, ad);
            if (!Physics.Raycast(door + up * 1.2f, up, out var hu, 8f, ~0, QueryTriggerInteraction.Ignore) || hu.normal.y > -0.9f) return false;
            float Hl = hu.point.y - fy;
            if (Hl < 3.2f || Hl > 7.6f) return false;
            if (!Physics.Raycast(door - ad * 6f + up * (Hl + 0.5f), ad, out var hf, 7f, ~0, QueryTriggerInteraction.Ignore) || Vector3.Dot(hf.normal, -ad) < 0.9f) return false;
            if (!Physics.Raycast(door + ad * 6f + up * (Hl + 0.5f), -ad, out var hb, 7f, ~0, QueryTriggerInteraction.Ignore)) return false;
            float faceA = Vector3.Dot(hf.point - door, ad), faceB = Vector3.Dot(hb.point - door, ad);
            float T = faceB - faceA;
            if (T < 0.6f || T > 4f) return false;
            if (!Physics.Raycast(door + up * 1.2f, rgt, out var hj, 8f, ~0, QueryTriggerInteraction.Ignore)) return false;
            float xj = hj.distance;
            if (!Physics.Raycast(door + up * 1.2f, -rgt, out var hj2, 8f, ~0, QueryTriggerInteraction.Ignore)) return false;
            float centre = (xj - hj2.distance) * 0.5f;                    // the opening's middle, across
            float sideSign = Random.value < 0.5f ? -1f : 1f;
            float halfW = (xj + hj2.distance) * 0.5f;
            float X = centre + sideSign * (halfW + 0.75f);
            Vector3 faceO = door + ad * faceA;                            // on face A, at floor level, middle of the opening
            // there must be wall to climb beside the opening
            if (!Physics.Raycast(faceO - ad * 1.2f + rgt * X + up * 1.5f, ad, out var hc, 1.8f, ~0, QueryTriggerInteraction.Ignore)) return false;

            const float rho = 0.6f;
            var r = new Route { kind = RouteKind.Perch, timeBased = true, hold = true };
            float v = climbSpeed, k = 0f;
            Vector3 last = Fp;
            void Go(Vector3 pos, Vector3 n, Vector3 f, float spd)
            {
                k += Vector3.Distance(last, pos) / Mathf.Max(0.5f, spd); last = pos;
                r.Add(pos, n, f, k);
            }
            r.Add(Fp, up, Vector3.ProjectOnPlane(Fw, up), 0f);
            Vector3 baseA = faceO + rgt * X;                               // where face A meets the floor, beside the opening
            Vector3 toBase = baseA - ad * rho - Fp; toBase.y = 0f;
            Go(baseA - ad * rho, up, toBase.sqrMagnitude > 0.01f ? toBase.normalized : ad, v * 1.2f);
            // the concave corner, floor to face
            for (int j = 1; j <= 6; j++)
            {
                float th = -Mathf.PI * 0.5f + j / 6f * Mathf.PI * 0.5f;
                Vector3 c = baseA - ad * rho + up * rho;
                Vector3 pos = c + ad * (rho * Mathf.Cos(th)) + up * (rho * Mathf.Sin(th));
                Vector3 n = -(ad * Mathf.Cos(th) + up * Mathf.Sin(th));
                Go(pos, n, Vector3.Slerp(ad, up, j / 6f), v);
            }
            // up the face, then across it over the opening
            Go(baseA + up * (Hl + 0.45f), -ad, up, v * 0.85f);
            Vector3 top = faceO + rgt * centre + up * (Hl + 0.45f);
            int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(baseA + up * (Hl + 0.45f), top) / 0.5f));
            Vector3 across = (top - (baseA + up * (Hl + 0.45f))).normalized;
            for (int j = 1; j <= steps; j++) Go(Vector3.Lerp(baseA + up * (Hl + 0.45f), top, (float)j / steps), -ad, Vector3.Slerp(up, across, Mathf.Clamp01(j * 0.5f)), v);
            // over the edge (convex): head first, down and under
            Vector3 edge = faceO + rgt * centre + up * Hl;
            Go(edge + up * 0.2f, -ad, -up, v * 0.7f);
            Go(edge + up * 0.02f - ad * 0.02f, (-ad - up).normalized, (ad - up).normalized, v * 0.6f);
            Go(edge + ad * 0.25f, -up, ad, v * 0.6f);
            // under the lintel to the middle of the way through
            Vector3 hang = door + rgt * centre + ad * (faceA + T * 0.5f) + up * Hl;
            Go(hang, -up, ad, v * 0.8f);
            // turns round in place, to face whatever it watches
            Vector3 face = watch - hang; face.y = 0f;
            if (face.sqrMagnitude < 0.01f) face = -ad;
            for (int j = 1; j <= 5; j++) { k += 0.22f; r.Add(hang, -up, Vector3.Slerp(ad, face.normalized, j / 5f), k); }
            r.look = watch;
            perchLook = watch;
            route = r; routeKey = 0f; Perches++; perched = false;
            return true;
        }

        /// <summary>High on a wall beside it (head down, watching the corridor below). False if there is no wall near.</summary>
        public bool TryWallPerch(Vector3 watch)
        {
            if (!allowSurfaces || route != null || !OnFloor || flipping) return false;
            Vector3 up = Vector3.up; float fy = FloorY;
            Vector3 a = transform.position; a.y = fy;
            float best = 99f; Vector3 bestDir = Vector3.zero; float bestW = 0f;
            for (int q = 0; q < 8; q++)
            {
                Vector3 d = Quaternion.Euler(0f, q * 45f, 0f) * Vector3.forward;
                if (Physics.Raycast(a + up * 2f, d, out var h, 6.5f, ~0, QueryTriggerInteraction.Ignore) && Vector3.Dot(h.normal, -d) > 0.95f
                    && Physics.Raycast(a + up * 5.5f, d, out var h2, 7f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h2.distance - h.distance) < 0.25f
                    && Physics.Raycast(a + up * 0.5f, d, out var h3, 7f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(h3.distance - h.distance) < 0.25f)
                {
                    float score = h.distance + Random.value * 1.5f;
                    if (score < best) { best = score; bestDir = d; bestW = h.distance; }
                }
            }
            if (bestDir == Vector3.zero || bestW < 1.4f) return false;
            float H = Random.Range(3.6f, 5.2f);
            const float rho = 0.7f;
            float lFloor = Mathf.Max(0f, bestW - rho), lArc = Mathf.PI * 0.5f * rho, lWall = H - rho, total = lFloor + lArc + lWall;
            var r = new Route { kind = RouteKind.WallPerch, timeBased = true, hold = true };
            float k = 0f; Vector3 last = Fp;
            r.Add(Fp, up, bestDir, 0f);
            for (int j = 1; j <= 18; j++)
            {
                CrossSection(total * j / 18f, bestW, rho, lFloor, lArc, out float x, out float y, out float nx, out float ny);
                Vector3 pos = a + bestDir * x + up * y;
                k += Vector3.Distance(last, pos) / climbSpeed; last = pos;
                Vector3 n = -bestDir * nx + up * ny;
                r.Add(pos, n, Vector3.Slerp(bestDir, up, Mathf.Clamp01((float)j / 9f)), k);
            }
            // turns head down to hang and look into the corridor
            Vector3 hang = last;
            for (int j = 1; j <= 6; j++) { k += 0.25f; r.Add(hang, -bestDir, Vector3.Slerp(up, -up, j / 6f), k); }
            perchLook = watch; r.look = watch;
            route = r; routeKey = 0f; Perches++; perched = false;
            return true;
        }

        /// <summary>
        /// Lets go and comes down (from a perch, a wall), landing on all fours at `at` (on the floor). `attack`: it
        /// throws itself at someone (a faster, flatter fall). Then Landed is raised.
        /// </summary>
        public void DropTo(Vector3 at, bool attack)
        {
            if (route == null || route.kind == RouteKind.Drop) return;
            Vector3 up = Vector3.up; at.y = FloorY;
            Vector3 p0 = Fp, n0 = SurfaceUp;
            Vector3 flat = at - p0; flat.y = 0f;
            Vector3 fwd = flat.sqrMagnitude > 0.04f ? flat.normalized : Vector3.ProjectOnPlane(Fw, up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = transform.forward;
            float height = Mathf.Max(0f, p0.y - at.y), dist = flat.magnitude;
            float dur = (attack ? 0.32f : 0.45f) + Mathf.Sqrt(height) * 0.12f + dist * 0.025f;
            Vector3 ctrl = Vector3.Lerp(p0, at, 0.5f) + up * (attack ? 0.2f : 0.6f) + n0 * 0.6f;
            var r = new Route { kind = RouteKind.Drop, timeBased = true, hold = true, hunt = attack };
            r.Add(p0, n0, Vector3.ProjectOnPlane(fwd, n0).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(fwd, n0) : Fw, 0f, true);
            for (int j = 1; j <= 12; j++)
            {
                float e = j / 12f;
                Vector3 q = (1 - e) * (1 - e) * p0 + 2 * (1 - e) * e * ctrl + e * e * at;
                // it rights itself in the air: belly to the floor before it lands
                r.Add(q, Vector3.Slerp(n0, up, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e * 1.4f))), fwd, dur * e, j < 12);
            }
            route = r; routeKey = 0f; perched = false; Drops++;
        }

        /// <summary>Back to the floor now, under the anchor, without a fall (tests, resets).</summary>
        public void ClearRoute() { route = null; perched = false; onFloorNow = true; inAirNow = false; ReplantAll(); }
    }
}
