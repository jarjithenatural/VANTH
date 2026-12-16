using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Relay;

/// Drives the real player (inputs only, no teleports after the start) along the routes of the ApproachCourse:
/// run + auto-jump with air control to land on targets, slide, wall-jump climbs and wall-kick crossings,
/// boarding and riding moving platforms. Reports each route: completed or where/why it failed.
public static class RouteBot
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir;
    static void SetInput(Vector2 move, bool crouch, bool jump)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    /// Air control changes speed by airAcceleration * runSpeed * wish per second, for as long as the key is held, and a
    /// held key lasts at least one frame (2.5 ticks at 40 fps). The share of full input that makes the change wanted
    /// (dv) within this frame, so the bot steers the same at any frame rate.
    static float FrameShare(float dv) { var s = pm.settings; return Mathf.Clamp01(dv / (s.airAcceleration * s.runSpeed * Mathf.Max(Time.deltaTime, 1f / s.tickRate))); }
    static Vector3 H(Vector3 v) => new Vector3(v.x, 0, v.z);

    /// Move input (x right, y forward) for a world-space horizontal wish direction, with the body facing 'face'.
    static Vector2 Local(Vector3 wish)
    {
        var t = pm.transform;
        return new Vector2(Vector3.Dot(wish, H(t.right).normalized), Vector3.Dot(wish, H(t.forward).normalized));
    }

    /// Time until the player (y, vy) comes down to height ty (descending branch); -1 if it never gets there.
    static float TimeTo(float y, float vy, float ty, float g)
    {
        float disc = vy * vy + 2f * g * (y - ty);
        if (disc < 0f) return -1f;
        return (vy + Mathf.Sqrt(disc)) / g;
    }

    public static string lastLog = "";
    static readonly Queue<string> trace = new Queue<string>();

    /// names: comma-separated route names (prefix match), or "" for all. chain: run them one after another without teleporting.
    public static async Task<string> Run(string names = "", bool chain = false, float stepTimeout = 30f)
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        var course = Object.FindAnyObjectByType<ApproachCourse>();
        var cm = Object.FindAnyObjectByType<CheckpointManager>();
        var run = Object.FindAnyObjectByType<RelayRun>();
        var settings = typeof(PlayerMovement).GetField("settings", F).GetValue(pm) as MovementSettings;
        float g = settings.gravity;
        if (run != null && !chain) run.enabled = false; // the amber light would send the bot back; routes are tested on their own
        ir.enabled = false;
        var sb = new StringBuilder();
        var wanted = new List<string>();
        foreach (var n in names.Split(',')) if (n.Trim().Length > 0) wanted.Add(n.Trim());
        int passed = 0, total = 0;
        try
        {
            bool first = true;
            foreach (var route in course.routes)
            {
                if (wanted.Count > 0 && !wanted.Exists(w => route.name.StartsWith(w))) continue;
                total++;
                var steps = route.steps;
                if (!chain || first)
                {
                    cm.ResumeFrom(route.fromCheckpoint); // so the fall check measures from this route's checkpoint
                    Vector3 face = H(steps[1].point - steps[0].point);
                    pm.Teleport(steps[0].point + Vector3.up * 0.05f, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : Vector3.forward));
                    for (float _tEnd = Time.time + 20f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false, false); await Frame(); }
                }
                first = false;
                int respawns0 = cm.RespawnCount;
                int kicks0 = pm.WallJumpCount;
                float t0 = Time.time, maxSpeed = 0f, maxSlide = 0f;
                string fail = null;
                Vector3 from = pm.SimulatedPosition;
                for (int si = (chain && total > 1) ? 0 : 1; si < steps.Length && fail == null; si++)
                {
                    var st = steps[si];
                    float ts = Time.time;
                    float lowest = Mathf.Min(from.y, st.point.y) - 7f;
                    float laneX = from.x;
                    bool done = false;
                    bool climbedOut = false;
                    Vector3 nextDir = si + 1 < steps.Length ? H(steps[si + 1].point - st.point).normalized : Vector3.zero;
                    while (!done)
                    {
                        await Frame();
                        Vector3 p = pm.SimulatedPosition, v = pm.Velocity, hv = H(v);
                        maxSpeed = Mathf.Max(maxSpeed, hv.magnitude);
                        if (Time.frameCount % 3 == 0) { trace.Enqueue($"  t{Time.time - t0:0.00} s{si} ({p.x:0.0},{p.y:0.00},{p.z:0.0}) v({v.x:0.0},{v.y:0.0},{v.z:0.0}) {pm.CurrentState} wall:{pm.CanWallJump}"); while (trace.Count > 160) trace.Dequeue(); }
                        if (pm.IsSliding) maxSlide = Mathf.Max(maxSlide, hv.magnitude);
                        if (cm.RespawnCount != respawns0) { fail = $"respawned (fell or sealed) on step {si} {st.kind} -> {st.point}, last at ({p.x:0.0},{p.y:0.0},{p.z:0.0})"; break; }
                        if (pm.IsGrounded && p.y < Mathf.Min(from.y, st.point.y) - 1.0f && Time.time - ts > 0.3f) { fail = $"dropped to a lower level on step {si} {st.kind} -> {st.point} at ({p.x:0.0},{p.y:0.0},{p.z:0.0})"; break; }
                        if (p.y < lowest) { fail = $"fell on step {si} {st.kind} -> {st.point} at ({p.x:0.0},{p.y:0.0},{p.z:0.0})"; break; }
                        if (Time.time - ts > (st.kind == ApproachCourse.Kind.Board || st.kind == ApproachCourse.Kind.Ride ? 40f : stepTimeout)) { fail = $"timeout on step {si} {st.kind} -> {st.point} at ({p.x:0.0},{p.y:0.0},{p.z:0.0})"; break; }

                        Vector3 target = st.point;
                        if (st.platform != null && st.kind == ApproachCourse.Kind.Board) target += st.platform.transform.position - st.platform.RestPosition;
                        Vector3 toT = H(target - p);
                        float dT = toT.magnitude;
                        Vector2 mv = Vector2.zero; bool jump = false, crouch = false;
                        Vector3 faceDir = toT.sqrMagnitude > 0.01f ? toT.normalized : H(pm.transform.forward);

                        switch (st.kind)
                        {
                            case ApproachCourse.Kind.Board:
                                if (Mathf.Abs(st.platform.PathProgress - st.progress) > 0.005f && dT > 2.5f)
                                {
                                    // wait at the dock: hold the spot (braking back toward it)
                                    Vector3 back = H(from - p);
                                    if (back.magnitude > 0.4f && pm.IsGrounded) { faceDir = back.normalized; mv = new Vector2(0, Mathf.Clamp01(back.magnitude * 0.5f)); }
                                    else faceDir = toT.sqrMagnitude > 0.01f ? toT.normalized : faceDir;
                                    break;
                                }
                                goto default;
                            case ApproachCourse.Kind.Ride:
                            {
                                Vector3 centre = H(st.platform.transform.position - p);
                                if (centre.magnitude > 0.8f) { faceDir = centre.normalized; mv = new Vector2(0, 0.35f); }
                                if (Mathf.Abs(st.platform.PathProgress - st.progress) < 0.003f && pm.IsGrounded) done = true;
                                break;
                            }
                            case ApproachCourse.Kind.Climb:
                            {
                                if (p.y > target.y + 0.25f) climbedOut = true;
                                if (climbedOut && pm.IsGrounded && p.y < target.y - 0.5f) climbedOut = false; // fell back in: climb again
                                if (climbedOut)
                                {
                                    mv = new Vector2(0, 1);
                                    if (pm.IsGrounded && dT < 2f) done = true;
                                    break;
                                }
                                // Find the two walls of the chimney: the axis (x or z) with a wall on both sides.
                                Vector3 side = Vector3.right;
                                bool zx = Physics.Raycast(p + Vector3.up, Vector3.forward, 4f) && Physics.Raycast(p + Vector3.up, Vector3.back, 4f);
                                bool xx = Physics.Raycast(p + Vector3.up, Vector3.right, 4f) && Physics.Raycast(p + Vector3.up, Vector3.left, 4f);
                                if (zx && !xx) side = Vector3.forward;
                                bool hitA = Physics.Raycast(p + Vector3.up, side, out var ha, 4f);
                                bool hitB = Physics.Raycast(p + Vector3.up, -side, out var hb, 4f);
                                Vector3 toward = side;
                                if (hitA && hitB) toward = ha.distance < hb.distance ? side : -side;
                                else if (hitB) toward = -side;
                                // Stay between the walls where the climb started. When the exit lies over an end wall of
                                // the chimney, hug that wall instead (as a player would), so the last kick clears the lip.
                                Vector3 hold = H(from - p); hold -= toward * Vector3.Dot(hold, toward);
                                Vector3 toExit = H(target - p); toExit -= toward * Vector3.Dot(toExit, toward);
                                if (toExit.magnitude > 1f && Physics.Raycast(p + Vector3.up, toExit.normalized, out var hr0, toExit.magnitude, ~0, QueryTriggerInteraction.Ignore))
                                    hold = hr0.distance > 0.9f ? toExit.normalized * (hr0.distance - 0.7f) : Vector3.zero;
                                if (pm.IsGrounded)
                                {
                                    float wallDist = toward == side ? (hitA ? ha.distance : 9f) : (hitB ? hb.distance : 9f);
                                    faceDir = toward;
                                    if (hold.magnitude > 0.3f) faceDir = (toward + hold * 0.8f).normalized;
                                    if (wallDist > 0.55f) mv = new Vector2(0, 0.6f);
                                    else jump = true;
                                }
                                else
                                {
                                    // keep moving across toward the wall we are flying at; kick when it is in reach
                                    Vector3 across = Mathf.Abs(Vector3.Dot(hv, side)) > 0.5f ? (Vector3.Dot(hv, side) > 0 ? side : -side) : toward;
                                    faceDir = across;
                                    if (hold.magnitude > 0.5f) faceDir = (across + hold * 0.4f).normalized;
                                    mv = new Vector2(0, 0.5f);
                                    if (pm.CanWallJump && v.y < 7.9f) jump = true;
                                }
                                break;
                            }
                            case ApproachCourse.Kind.Kick:
                            {
                                if (pm.IsGrounded)
                                {
                                    if (dT < 2f && Mathf.Abs(target.y - p.y) < 2f) { done = true; break; }
                                    faceDir = new Vector3(Mathf.Clamp((laneX - p.x) * 0.5f, -0.3f, 0.3f), 0, Mathf.Sign(target.z - p.z)).normalized;
                                    mv = new Vector2(0, 1);
                                    Vector3 dir = hv.sqrMagnitude > 1f ? hv.normalized : faceDir;
                                    if (!Physics.Raycast(p + dir * Mathf.Clamp(hv.magnitude * 0.06f, 0.5f, 1.2f) + Vector3.up * 0.5f, Vector3.down, 3f)) jump = true;
                                }
                                else
                                {
                                    bool pastWalls = !Physics.Raycast(p + Vector3.up, Vector3.right, 6f) && !Physics.Raycast(p + Vector3.up, Vector3.left, 6f);
                                    if (pm.CanWallJump && !pastWalls) jump = true;
                                    if (pastWalls || dT < 6f) mv = AirSteer(p, v, target, g, ref faceDir);
                                    else if (!pm.CanWallJump)
                                    {
                                        bool r = Physics.Raycast(p + Vector3.up, Vector3.right, out var hr, 6f), l = Physics.Raycast(p + Vector3.up, Vector3.left, out var hl, 6f);
                                        Vector3 toward = (r && (!l || hr.distance < hl.distance)) ? Vector3.right : Vector3.left;
                                        bool crossing = Mathf.Abs(v.x) > 3f; // just kicked: let it fly across
                                        mv = crossing ? Vector2.zero : Local(toward);
                                    }
                                    else mv = Vector2.zero;
                                }
                                break;
                            }
                            default: // Run, Slide
                            {
                                bool slide = st.kind == ApproachCourse.Kind.Slide;
                                // Steer along the line from the previous point, looking a little ahead.
                                Vector3 a = H(from), b = H(target), ab = b - a;
                                float len = ab.magnitude;
                                Vector3 aim = b;
                                if (len > 0.5f)
                                {
                                    float tt = Mathf.Clamp01(Vector3.Dot(H(p) - a, ab) / (len * len));
                                    aim = a + ab * Mathf.Clamp01(tt + 2.5f / len);
                                }
                                Vector3 toAim = aim - H(p);
                                if (toAim.sqrMagnitude > 0.01f) faceDir = toAim.normalized;
                                bool arrived = dT < 1.4f && Mathf.Abs(target.y - p.y) < 0.8f && pm.IsGrounded;
                                if (arrived) { done = true; break; }
                                if (pm.IsGrounded)
                                {
                                    mv = new Vector2(0, 1);
                                    // A short hop up onto something small: don't sprint at it.
                                    if (!slide && dT < 7f && target.y > p.y + 0.5f) mv.y = Mathf.Clamp(dT / 0.55f / 13f, 0.4f, 1f);
                                    crouch = slide && (pm.IsSliding || hv.magnitude > 8f);
                                    Vector3 dir = hv.sqrMagnitude > 1f ? hv.normalized : faceDir;
                                    float look = Mathf.Clamp(hv.magnitude * 0.06f, 0.5f, 1.3f);
                                    bool gapAhead = !Physics.Raycast(p + dir * look + Vector3.up * 0.5f, Vector3.down, out var gh, 3f) || (gh.distance > 1.5f && target.y > p.y - 0.5f);
                                    bool stepAhead = Physics.Raycast(p + Vector3.up * 0.6f, dir, 1.0f, ~0, QueryTriggerInteraction.Ignore) && target.y > p.y + 0.4f;
                                    bool edgeNow = !Physics.Raycast(p + dir * 0.45f + Vector3.up * 0.5f, Vector3.down, 3f);
                                    if (stepAhead || (gapAhead && (hv.magnitude > 8f || dT < 5f || edgeNow))) jump = true;
                                }
                                else
                                {
                                    mv = dT < 14f ? AirSteer(p, v, target + nextDir * Mathf.Min(1.2f, 0.12f * H(steps[Mathf.Min(si + 1, steps.Length - 1)].point - st.point).magnitude), g, ref faceDir) : AirSteer(p, v, aim, g, ref faceDir, false);
                                }
                                break;
                            }
                        }
                        if (faceDir.sqrMagnitude > 0.01f && !(st.kind == ApproachCourse.Kind.Kick && !pm.IsGrounded)) pm.transform.rotation = Quaternion.LookRotation(faceDir);
                        SetInput(mv, crouch, jump);
                    }
                    from = st.point;
                }
                float time = Time.time - t0;
                int kicks = pm.WallJumpCount - kicks0;
                if (fail == null) passed++;
                sb.Append($"{(fail == null ? "PASS" : "FAIL")}  {route.name}  {time:0.0}s  max speed {maxSpeed:0.0}  max slide {maxSlide:0.0}  wall jumps {kicks}" + (fail != null ? $"\n      {fail}" : "") + "\n");
                if (fail != null) sb.Append(string.Join("\n", trace) + "\n");
                trace.Clear();
                SetInput(Vector2.zero, false, false);
                if (fail != null && chain) break;
            }
            if (chain && run != null) sb.Append($"relay: leg {run.Leg}  finished {run.Finished}  run {RelayRun.FormatTime(run.RunTime)}\n");
            if (chain && run != null) for (int i = 4; i < run.LegTimes.Length; i++) sb.Append($"leg {i}: {RelayRun.FormatTime(run.LegTimes[i])} {run.LegGrades[i]}  (life {run.legLife[i]}s, radiant {run.legRadiant[i]}s)\n");
        }
        finally { SetInput(Vector2.zero, false, false); ir.enabled = true; if (run != null) run.enabled = true; }
        sb.Insert(0, $"{passed}/{total} routes passed\n");
        lastLog = sb.ToString();
        return lastLog;
    }

    /// In the air: steer the horizontal velocity toward what it takes to come down on q (brake if overshooting).
    static Vector2 AirSteer(Vector3 p, Vector3 v, Vector3 q, float g, ref Vector3 faceDir, bool brake = true)
    {
        Vector3 hv = H(v);
        float t = TimeTo(p.y, v.y, q.y + 0.1f, g);
        Vector3 to = H(q - p);
        Vector3 req = t > 0.05f && brake ? to / t : to.normalized * hv.magnitude;
        float most = Mathf.Max(hv.magnitude, 1.5f); // air control can add about 1.5 m/s along the wish
        if (req.magnitude > most) req = req.normalized * most;
        Vector3 d = req - hv;
        if (hv.sqrMagnitude > 0.5f) faceDir = hv.normalized;
        if (d.magnitude < 0.25f) return Vector2.zero;
        return Local(d.normalized) * FrameShare(d.magnitude);   // a key held for one frame acts for that whole frame: ask only for what is needed
    }
}
