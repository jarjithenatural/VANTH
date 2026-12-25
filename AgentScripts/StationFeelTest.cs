using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Parkour.Player;
using Vanth.PostArtifact;

/// The Memory Station's movement, footsteps, wet floor sign and locked doors. Play Memory_Station first (Leave: Citadel_Stage_03).
public static class StationFeelTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static StationPlayer sp; static StationFootsteps st;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static void Press(Vector2 move, bool run = false) { typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move); typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, run); }
    static void Jump() => typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    static void Bind() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); sp = StationPlayer.Instance; st = sp.GetComponent<StationFootsteps>(); }
    static async Task<string> Steady(System.Func<StringBuilder, Task> body)
    {
        var log = new StringBuilder(); Bind(); ir.enabled = false; Time.captureDeltaTime = 1f / 60f;
        try { await body(log); } catch (System.Exception e) { log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; Press(Vector2.zero); ir.enabled = true; }
        return log.ToString();
    }
    static async Task Put(float x, float z, float tx, float tz, float y = 0.03f) { Press(Vector2.zero); pm.Teleport(new Vector3(x, y, z), Quaternion.LookRotation(new Vector3(tx - x, 0, tz - z))); await Secs(0.5f); }
    struct S { public float t; public StationFootsteps.Ground g; public float wet, vol; public string clips; public Vector3 at; }
    /// Straight towards a place; every sounded step on the way.
    static async Task<List<S>> Way(float x, float z, bool run, float secs = 8f, System.Action each = null)
    {
        var l = new List<S>(); float t0 = Time.time, had = st.LastAt; top = 0f;
        while (Time.time - t0 < secs)
        {
            var d = Vector3.ProjectOnPlane(new Vector3(x, 0, z) - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.3f || Vector3.Dot(d, pm.transform.forward) < 0f && Time.time - t0 > 0.3f) break;
            pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0, 1), run); await Frame(); top = Mathf.Max(top, pm.HorizontalSpeed); each?.Invoke();
            if (st.LastAt != had) { had = st.LastAt; l.Add(new S { t = Time.time, g = st.LastGround, wet = st.LastWet, vol = st.LastVolume, clips = st.LastClips, at = pm.SimulatedPosition }); }
        }
        Press(Vector2.zero); return l;
    }
    static float top;
    static string Rhythm(List<S> l) { var d = l.Zip(l.Skip(1), (a, b) => b.t - a.t).ToList(); return $"{l.Count} steps, every {(d.Count > 0 ? d.Average() : 0):0.00} s (shortest {(d.Count > 0 ? d.Min() : 0):0.00}), loudness {l.Average(s => s.vol):0.00}"; }
    static bool Twice(List<S> l) => l.Zip(l.Skip(1), (a, b) => a.clips.Split(' ')[0] == b.clips.Split(' ')[0]).Any(q => q);

    public static Task<string> Movement() => Steady(async log =>
    {
        var own = (MovementSettings)typeof(StationPlayer).GetField("theirs", F).GetValue(sp); var asset = own; var s = pm.settings;
        log.AppendLine($"{Ok(sp.Here && s != own && s.name.Contains("Memory Station"))} in the station the player has a copy: {s.name}");
        log.AppendLine($"     arrives with walk {own.runSpeed:0.0} run {own.sprintSpeed:0.0} jump {own.jumpHeight:0.00}; here walk {s.runSpeed:0.0} run {s.sprintSpeed:0.0} jump {s.jumpHeight:0.00}, wall jump {s.wallJumpUpSpeed:0.0}, slide up to {s.slideBoostMaxSpeed:0.0}");
        await Put(53f, 275f, 28f, 275f); await Way(30f, 275f, false, 3f); float w = top; await Put(53f, 275f, 28f, 275f); await Way(30f, 275f, true, 3f); float r = top;
        log.AppendLine($"{Ok(Mathf.Abs(w - sp.walk) < 0.3f && Mathf.Abs(r - sp.run) < 0.3f && r > w * 1.4f)} measured: walking {w:0.0} m/s, running {r:0.0} m/s ({r / w:0.00} times)");
        foreach (var (n, x, z) in new[] { ("corridor", 45f, 274.6f), ("gallery", 47f, 287.5f), ("door hall", 68f, 287.5f), ("bridge", 34f, 287.5f), ("pump hall", 24f, 292f) })
            foreach (bool moving in new[] { false, true })
            {
                await Put(x, z, x + 5f, z); if (moving) { Press(new Vector2(0, 1), true); await Secs(0.35f); } float y0 = pm.SimulatedPosition.y, hi = 0f; int j = st.Jumps, l = st.Lands; float up = Time.time, air = 0f; Jump();
                await Frame(); for (float t = Time.time + 1.5f; Time.time < t;) { await Frame(); hi = Mathf.Max(hi, pm.SimulatedPosition.y - y0); if (pm.IsGrounded && Time.time - up > 0.15f) { air = Time.time - up; break; } } Press(Vector2.zero); await Secs(0.1f);
                log.AppendLine($"{Ok(hi > 0.75f && hi < 0.95f && st.Jumps == j + 1 && st.Lands == l + 1)} jump in the {n}{(moving ? ", running" : "")}: {hi:0.00} m, head at {hi + s.standingHeight:0.00} m, {air:0.00} s in the air, one push-off and one landing heard; {pm.SimulatedPosition}, on {(pm.GroundCollider ? pm.GroundCollider.name : "nothing")}");
            }
        // outside: everything as it was
        sp.enabled = false; await Frame(); log.AppendLine($"{Ok(pm.settings == asset && (pm.GetComponent<PlayerMotor>().collisionMask & (1 << 30)) != 0)} switched off, the player's own settings are back: walk {pm.settings.runSpeed} run {pm.settings.sprintSpeed} jump {pm.settings.jumpHeight}"); sp.enabled = true; await Frame(); await Frame();
        pm.Teleport(new Vector3(58f, 40f, 200f), Quaternion.identity); await Frame(); await Frame(); bool gone = pm.settings == asset && !sp.Here; int heard = st.Played.Sum(); await Secs(0.2f); await Put(58f, 274.9f, 50f, 274.9f); await Frame();
        log.AppendLine($"{Ok(gone && sp.Here)} far outside: original settings; back inside: the station's again. The asset itself still says {asset.runSpeed} / {asset.sprintSpeed} / {asset.jumpHeight}");
    });

    public static Task<string> Steps() => Steady(async log =>
    {
        await Put(53f, 274.3f, 28f, 274.3f); int before = st.Played.Sum(); await Secs(2f); log.AppendLine($"{Ok(st.Played.Sum() == before)} standing still for 2 s: {st.Played.Sum() - before} steps");
        var a = await Way(31f, 274.3f, false); log.AppendLine($"{Ok(a.Count > 5 && a.All(s => s.g == StationFootsteps.Ground.Concrete) && a.All(s => s.clips.Contains("Concrete_Walk")) && !Twice(a))} walking on concrete: {Rhythm(a)}, never the same clip twice running");
        await Secs(0.6f); before = st.Played.Sum(); await Secs(1.5f); log.AppendLine($"{Ok(st.Played.Sum() == before)} stopped: {st.Played.Sum() - before} steps afterwards");
        await Put(53f, 274.3f, 28f, 274.3f); var b = await Way(28f, 274.3f, true); var bb = b.Skip(1).ToList(); log.AppendLine($"{Ok(bb.Count > 3 && bb.All(s => s.clips.Contains("Concrete_Run")) && bb.Average(s => s.vol) > a.Average(s => s.vol) * 1.25f && !Twice(b))} running on concrete: {Rhythm(bb)}");
        foreach (bool run in new[] { false, true })
        {
            await Put(24.5f, 287.5f, 44f, 287.5f); var c = await Way(43.5f, 287.5f, run); var on = c.Where(s => s.at.x > 29.6f && s.at.x < 38.4f).ToList(); var off = c.Where(s => s.at.x < 29.1f || s.at.x > 38.9f).ToList(); var first = c.FirstOrDefault(s => s.g == StationFootsteps.Ground.Metal);
            log.AppendLine($"{Ok(on.Count > 1 && on.All(s => s.g == StationFootsteps.Ground.Metal && s.clips.Contains("Metal")) && off.Count > 1 && off.All(s => s.g == StationFootsteps.Ground.Concrete) && !Twice(on))} {(run ? "running" : "walking")} over the bridge: {on.Count} steps on steel, {off.Count} on concrete; first steel step {first.at.x - 29.5f:0.00} m after its edge; {Rhythm(c)}");
        }
        foreach (var (n, x0, z0, x1, z1, inside) in new[] { ("gallery puddle", 45.5f, 285.95f, 53.5f, 285.95f, new Rect(47.3f, 285.2f, 3.8f, 1.6f)), ("corridor puddle", 50f, 275.95f, 37f, 275.95f, new Rect(41.1f, 275f, 5.2f, 2f)), ("puddle at the tanks", 31f, 292.4f, 37.5f, 292.6f, new Rect(32.6f, 291.9f, 3f, 1.6f)), ("puddle in Room 380", 94f, 290.2f, 100f, 290.2f, new Rect(95.4f, 289.2f, 2.8f, 2.2f)) })
            foreach (bool run in new[] { false, true })
            {
                float d0 = 0; for (float q = 0; q <= 1f; q += 0.005f) { var p = new Vector3(Mathf.Lerp(x0, x1, q), 0, Mathf.Lerp(z0, z1, q)); if (st.Wet(p) > 0.75f) d0 += 0.005f; }
                await Put(x0, z0, x1, z1); int pu = st.Puddles, da = st.Damp; var c = await Way(x1, z1, run); var wet = c.Where(s => s.clips.Contains("Puddle")).ToList();
                log.AppendLine($"{Ok(d0 <= 0 || wet.Count > 0 && wet.All(s => s.clips.Contains("Concrete") && inside.Contains(new Vector2(s.at.x, s.at.z))))} {(run ? "running" : "walking")} through the {n} ({d0 * Vector2.Distance(new Vector2(x0, z0), new Vector2(x1, z1)):0.0} m of water on the way): {wet.Count} splashes over the concrete sound, {st.Damp - da} damp steps: {string.Join(", ", c.Select(s => s.clips.Contains("Puddle") ? "SPLASH" : s.clips.Contains("Damp") ? "damp" : "dry"))}");
            }
        await Put(34f, 285.1f, 38f, 285.1f, -1.67f); var pit = await Way(37f, 285.1f, false, 2f); log.AppendLine($"     sump: {pit.Count} steps, {pit.Count(s => s.clips.Contains("Puddle"))} splashes; wet map there {st.Wet(new Vector3(34f, -1.7f, 285.1f)):0.00}, on the bridge above {(st.Wet(new Vector3(34f, 0f, 287.5f))):0.00}");
        log.AppendLine($"     shortest gap allowed 0.14 s; steps so far: {st.Played[0]} concrete, {st.Played[1]} steel, {st.Damp} damp, {st.Puddles} puddle");
    });

    /// The sign is walked and run into from several sides and must fall over, stay near, come to rest on the floor and never hold the player up.
    public static Task<string> Sign() => Steady(async log =>
    {
        var rb = sp.sign; Vector3 home = new Vector3(49.95f, 0f, 286.02f); Quaternion turn = Quaternion.Euler(0, 62f, 0); if (Vector3.Distance(home, rb.position) > 0.05f) { log.Append("restart Play Mode first: the sign is not where it was built"); return; } home = rb.position; turn = rb.rotation; await Secs(1f);
        log.AppendLine($"{Ok(Vector3.Distance(home, rb.position) < 0.01f && Quaternion.Angle(turn, rb.rotation) < 0.5f && rb.IsSleeping())} stands still by itself: moved {Vector3.Distance(home, rb.position) * 1000:0} mm, asleep {rb.IsSleeping()}, {home}");
        foreach (var (n, from, run, stop) in new[] { ("walking, from the west", 270f, false, false), ("walking, from the east", 90f, false, false), ("running, from the west", 270f, true, false), ("walking, from the south", 180f, false, false), ("running, from the north", 0f, true, false), ("walking up and stopping", 300f, false, true), ("grazing its side", 270f, false, false) })
        {
            rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.position = home; rb.rotation = turn; rb.WakeUp(); bool graze = n.StartsWith("graz"); var dir = Quaternion.Euler(0, from, 0) * Vector3.forward; float room = Mathf.Min(4.5f, dir.z > 0.7f ? 3.8f : dir.z < -0.7f ? 0.95f : 4.5f); var a = home + dir * room; var b = home - dir * (stop ? 0.1f : Mathf.Min(3.5f, dir.z > 0.7f ? 0.95f : 3.5f)); if (graze) { a.z += 0.42f; b.z += 0.42f; }
            await Put(a.x, a.z, b.x, b.z); float fast = 0f, spin = 0f, far = 0f, low = 9f, high = 0f, slowest = 99f;
            void Watch() { fast = Mathf.Max(fast, rb.linearVelocity.magnitude); spin = Mathf.Max(spin, rb.angularVelocity.magnitude); far = Mathf.Max(far, Vector3.Distance(rb.position, home)); foreach (var c in rb.GetComponentsInChildren<Collider>()) { low = Mathf.Min(low, c.bounds.min.y); high = Mathf.Max(high, c.bounds.min.y); } if (Vector3.ProjectOnPlane(pm.SimulatedPosition - home, Vector3.up).magnitude < 0.8f && Vector3.Dot(pm.SimulatedPosition - home, dir) > -0.3f) slowest = Mathf.Min(slowest, pm.HorizontalSpeed); }
            await Way(b.x, b.z, run, 3f, Watch); float rest = 0f; for (float t0 = Time.time; Time.time - t0 < 6f;) { await Frame(); Watch(); if (rb.IsSleeping()) { rest = Time.time - t0; break; } }
            var p1 = rb.position; var r1 = rb.rotation; await Secs(0.7f); float tilt = Vector3.Angle(rb.transform.up, Vector3.up), drift = Vector3.Distance(p1, rb.position) + Quaternion.Angle(r1, rb.rotation) * 0.01f; bool down = tilt > 60f;
            log.AppendLine($"{Ok((down || graze) && low > -0.03f && far < 2.5f && fast < 3.4f && rest > 0f && drift < 0.004f)} {n}: leans {tilt:0} deg ({(down ? "fell" : "still up")}), {far:0.00} m away, fastest {fast:0.0} m/s and {spin:0.0} rad/s, lowest point {low * 1000:0} mm, lifted {high * 1000:0} mm, at rest after {rest:0.0} s, then moved {drift * 1000:0.0} mm; player's slowest there {(slowest > 90 ? "-" : slowest.ToString("0.0"))} m/s");
        }
        // kicked along: many passes over and into it
        for (int i = 0; i < 6; i++) { await Put(rb.position.x + (i % 2 == 0 ? -3f : 3f), Mathf.Clamp(rb.position.z, 285f, 290f), rb.position.x, rb.position.z); await Way(rb.position.x + (i % 2 == 0 ? 3f : -3f), rb.position.z, i > 2, 2f); } await Secs(2f);
        log.AppendLine($"{Ok(rb.position.y > -0.02f && rb.position.y < 0.5f && rb.position.x > 44.5f && rb.position.x < 61f && rb.position.z > 284.4f && rb.position.z < 290.6f && rb.IsSleeping())} after six more passes it lies at {rb.position}, asleep {rb.IsSleeping()}");
        rb.position = home; rb.rotation = turn; rb.linearVelocity = rb.angularVelocity = Vector3.zero;
    });

    public static Task<string> Doors() => Steady(async log =>
    {
        var root = StationRoot.Instance; var it = Object.FindAnyObjectByType<Vanth.Citadel.Interactor>();
        foreach (var d in root.doors.OrderBy(q => q.number))
        {
            var f = d.FocusPoint; var n = -d.transform.forward; if (Vector3.Dot(n, new Vector3(68f, 1f, 287.5f) - f) < 0) n = -n; var a = f + n * 1.5f; await Put(a.x, a.z, f.x, f.z); await Secs(0.3f); bool offered = it.Focus == d; if (d.accessible) { log.AppendLine($"{Ok(offered && d.lockedClips.Length == 0)} door {d.number}: offered, not a locked one"); continue; }
            int before = d.Tried; await Secs(0.5f); bool quiet = d.Tried == before; Vanth.Citadel.Interactor.SimulatePress = true; await Frame(); await Frame(); var src = Object.FindObjectsByType<AudioSource>().Where(s => s.clip && s.clip.name.StartsWith("Door_Locked")).ToList(); int one = d.Tried - before; string what = src.Count > 0 ? src[0].clip.name + " in " + src[0].outputAudioMixerGroup : "nothing";
            for (int i = 0; i < 12; i++) { Vanth.Citadel.Interactor.SimulatePress = true; await Frame(); await Frame(); } int mash = d.Tried - before; await Secs(1.8f);
            log.AppendLine($"{Ok(offered && quiet && one == 1 && src.Count == 1 && mash == 1 && !d.IsOpen && Quaternion.Angle(d.leaf.localRotation, Quaternion.identity) < 0.01f)} door {d.number}: silent until tried, one press = {what}, twelve more at once add {mash - one}, still shut");
        }
        await Put(66f, 287.5f, 60f, 287.5f); var all = Vanth.Citadel.Interactable.All.Where(q => q).Select(q => q.name + ":" + q.GetType().Name).OrderBy(q => q).ToList(); log.AppendLine("     everything in the station that answers E: " + string.Join(", ", all));
    });

    /// Edit mode or play mode: everything drawn that hangs over a spot one can stand on, lower than a jumping head (standing height + jump).
    public static string Headroom(float reach)
    {
        Physics.SyncTransforms(); const float D = 0.1f, X0 = 25f, Z0 = 270f; const int NX = 510, NZ = 280; var hit = new Collider[16]; var free = new bool[NX, NZ]; int spots = 0;
        for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) { float x = X0 + i * D, z = Z0 + j * D; int n = Physics.OverlapCapsuleNonAlloc(new Vector3(x, 0.46f, z), new Vector3(x, 1.42f, z), 0.38f, hit, ~0, QueryTriggerInteraction.Ignore); bool ok = Physics.Raycast(new Vector3(x, 0.3f, z), Vector3.down, 0.36f, ~0, QueryTriggerInteraction.Ignore); for (int k = 0; k < n && ok; k++) if (!hit[k].GetComponentInParent<PlayerMovement>() && !hit[k].attachedRigidbody) ok = false; if (free[i, j] = ok) spots++; }
        var found = new Dictionary<string, (HashSet<int> cells, float low, Vector3 at)>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var b = r.bounds; if (!r.enabled || r.name.EndsWith("_LOD1") || b.max.y < 1.86f || b.min.y > reach || b.max.x < X0 || b.min.x > X0 + NX * D || b.max.z < Z0 || b.min.z > Z0 + NZ * D) continue; var m = r.GetComponent<MeshFilter>().sharedMesh; if (!m) continue;
            using var da = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(m); var v = new Unity.Collections.NativeArray<Vector3>(m.vertexCount, Unity.Collections.Allocator.Temp); da[0].GetVertices(v); var w = v.Select(p => r.transform.TransformPoint(p)).ToArray();
            for (int sm = 0; sm < m.subMeshCount; sm++)
            {
                var ix = new Unity.Collections.NativeArray<int>((int)m.GetIndexCount(sm), Unity.Collections.Allocator.Temp); da[0].GetIndices(ix, sm);
                for (int t = 0; t + 2 < ix.Length; t += 3)
                {
                    Vector3 a = w[ix[t]], e = w[ix[t + 1]] - a, f = w[ix[t + 2]] - a; float lo = Mathf.Min(a.y, a.y + e.y, a.y + f.y), hi = Mathf.Max(a.y, a.y + e.y, a.y + f.y); if (hi < 1.86f || lo > reach) continue; int k = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(e.magnitude, f.magnitude, (e - f).magnitude) / 0.08f), 1, 160);
                    for (int p = 0; p <= k; p++) for (int q = 0; q <= k - p; q++) { var c = a + e * ((float)p / k) + f * ((float)q / k); if (c.y < 1.86f || c.y > reach) continue; int i = Mathf.RoundToInt((c.x - X0) / D), j = Mathf.RoundToInt((c.z - Z0) / D); if (i < 0 || j < 0 || i >= NX || j >= NZ || !free[i, j]) continue; if (!found.TryGetValue(r.name, out var g)) g = (new HashSet<int>(), 9f, c); g.cells.Add(i * NZ + j); if (c.y < g.low) { g.low = c.y; g.at = c; } found[r.name] = g; }
                }
            }
        }
        return $"{spots} spots; a head reaching {reach:0.00} m meets something drawn over {found.Values.SelectMany(g => g.cells).Distinct().Count()} of them\n" + string.Join("\n", found.OrderByDescending(g => g.Value.cells.Count).Take(14).Select(g => $"   {g.Key}: {g.Value.cells.Count} spots, lowest {g.Value.low:0.00} m at {g.Value.at}"));
    }

    /// Tries to get on top of the two tanks: straight at them, off the walls beside them, and from the railing; jump is pressed again and again in the air.
    public static Task<string> Tanks(bool wallJumps) => Steady(async log =>
    {
        pm.settings.wallJumpEnabled = wallJumps; int tries = 0, on = 0, walls0 = pm.WallJumpCount; float best = 0f; var where = new List<string>(); (float cx, float half)[] tanks = { (27.3f, 2.3f), (35.4f, 2.7f) };
        async Task Try(Vector3 at, Vector3 first, float run, string how)
        {
            tries++; pm.Teleport(at, Quaternion.LookRotation(first)); Press(Vector2.zero); for (int i = 0; i < 6; i++) await Frame(); var t = tanks.OrderBy(q => Mathf.Abs(q.cx - at.x)).First(); int w0 = pm.WallJumpCount; float t0 = Time.time, next = t0 + run; bool up = false;
            while (Time.time - t0 < 1.7f)
            {
                var p = pm.SimulatedPosition; bool off = Time.time > next + 0.02f; var to = off && (pm.WallJumpCount > w0 || !how.Contains("wall")) ? new Vector3(Mathf.Clamp(p.x, t.cx - t.half + 0.6f, t.cx + t.half - 0.6f) - p.x, 0, 294.55f - p.z) : first; if (to.sqrMagnitude > 0.01f) pm.transform.rotation = Quaternion.LookRotation(to); Press(new Vector2(0, 1), true);
                if (Time.time >= next) { Jump(); next += off ? 0.1f : 0f; if (!off) next = Time.time + 0.1f; }
                await Frame(); p = pm.SimulatedPosition; bool over = Mathf.Abs(p.x - t.cx) < t.half + 0.3f && Mathf.Abs(p.z - 294.55f) < 1.3f; if (over) best = Mathf.Max(best, p.y); if (over && pm.IsGrounded && p.y > 1.2f) up = true;
            }
            Press(Vector2.zero); if (up) { on++; where.Add($"{how} from {at}"); }
        }
        foreach (var (cx, half) in tanks) for (float x = cx - half - 0.9f; x <= cx + half + 0.95f; x += 1.1f)
        {
            await Try(new Vector3(x, 0.03f, 296.35f), Vector3.forward, 0.08f, "off the back wall"); await Try(new Vector3(x, 0.03f, 291.9f), Vector3.forward, 0.1f, "from the front"); await Try(new Vector3(x, 0.03f, 296.35f), Vector3.back, 0.02f, "from behind");
        }
        for (float x = 30.5f; x < 38.5f; x += 1.5f) await Try(new Vector3(x, 1.12f, 291f), Vector3.forward, 0.02f, "off the railing");
        log.AppendLine($"wall jumps {(wallJumps ? "ON (as before)" : "off")}: {tries} tries, {pm.WallJumpCount - walls0} wall jumps, stood on a tank {on} times, highest over a tank {best:0.00} m{(on > 0 ? "; " + string.Join("; ", where.Take(4)) : "")}"); pm.settings.wallJumpEnabled = false;
    });

    /// The door that opens: its sound, once, while the leaf turns.
    public static Task<string> Open380() => Steady(async log =>
    {
        var d = StationRoot.Instance.doors.Single(q => q.accessible); if (d.IsOpen) { log.Append("restart Play Mode first"); return; } await Put(73.4f, 287.5f, 76f, 287.5f); await Secs(0.3f); var it = Object.FindAnyObjectByType<Vanth.Citadel.Interactor>(); bool offered = it.Focus == d;
        int Loud() => Object.FindObjectsByType<AudioSource>().Count(s => s.clip && s.clip.name == "Door_380_Open"); int before = Loud(); Vanth.Citadel.Interactor.SimulatePress = true; await Frame(); await Frame(); var a = Object.FindObjectsByType<AudioSource>().FirstOrDefault(s => s.clip && s.clip.name == "Door_380_Open"); string what = a ? $"{a.clip.name}, {a.clip.length:0.0} s, in {a.outputAudioMixerGroup}, volume {a.volume:0.00}" : "nothing"; bool clank = Object.FindObjectsByType<AudioSource>().Any(s => s.clip && s.clip.name.Contains("Clank"));
        Vanth.Citadel.Interactor.SimulatePress = true; await Frame(); await Frame(); int again = Loud(); await Secs(1.5f); bool open = Quaternion.Angle(d.leaf.localRotation, Quaternion.Euler(0, d.openAngle, 0)) < 0.5f; bool through = await Go2(77.5f, 287.4f);
        log.AppendLine($"{Ok(offered && before == 0 && a && a.outputAudioMixerGroup && again == 1 && !clank && open && through)} door 380: silent before, then {what}; pressed again adds {again - 1}; old clank {clank}; open {open}, walked in {through}");
    });
    /// The store ("authorised persons only"): the same sound as door 380, once, and the leaves stop when the stop is heard.
    public static Task<string> OpenStore() => Steady(async log =>
    {
        var d = Object.FindAnyObjectByType<SwingDoor>(); if (d.IsOpen) { log.Append("restart Play Mode first"); return; } await Put(52.7f, 286.2f, 52.7f, 284.4f); await Secs(0.3f); var it = Object.FindAnyObjectByType<Vanth.Citadel.Interactor>(); bool offered = it.Focus == d; var other = StationRoot.Instance.doors.Single(q => q.accessible);
        AudioSource[] Heard() => Object.FindObjectsByType<AudioSource>().Where(s => s.clip && s.clip.name == "Door_380_Open").ToArray(); int before = Heard().Length; Vanth.Citadel.Interactor.SimulatePress = true; float t0 = Time.time; await Frame(); await Frame(); var a = Heard().FirstOrDefault(); string what = a ? $"{a.clip.name} in {a.outputAudioMixerGroup}, volume {a.volume:0.00}, {Vector3.Distance(a.transform.position, d.transform.position):0.0} m from the door" : "nothing"; bool clank = Object.FindObjectsByType<AudioSource>().Any(s => s.clip && s.clip.name.Contains("Clank")); bool same = a && a.clip == other.openClip && a.outputAudioMixerGroup == other.output;
        Vanth.Citadel.Interactor.SimulatePress = true; await Frame(); await Frame(); int again = Heard().Length; float end = 0f; while (Time.time - t0 < 3f) { await Frame(); bool stop = true; for (int i = 0; i < d.leaves.Length; i++) stop &= Quaternion.Angle(d.leaves[i].localRotation, Quaternion.Euler(0, d.angles[i], 0)) < 0.05f; if (stop) { end = Time.time - t0; break; } }
        bool through = await Go2(52.7f, 282f); log.AppendLine($"{Ok(offered && before == 0 && same && again == 1 && !clank && end > 1.3f && end < 1.5f && through)} store door: silent before, then {what}; the same clip and group as door 380: {same}; pressed again adds {again - 1}; old clank {clank}; leaves stop after {end:0.00} s; walked in {through}");
    });

    /// Runs and jumps at every railing of the pit from both sides, straight, slanting and along it. old: the rails as low as they look, to show that the test finds the fault.
    public static Task<string> Rails(bool old) => Steady(async log =>
    {
        var rails = Object.FindObjectsByType<BoxCollider>().Where(b => b.name == "Solid_Rail").ToArray(); var was = rails.Select(r => (r.center, r.size)).ToArray(); if (old) foreach (var r in rails) { float foot = r.bounds.min.y; r.size = new Vector3(r.size.x, 1.12f, r.size.z); r.center = new Vector3(0, foot + 0.56f - r.transform.position.y, 0); } Physics.SyncTransforms();
        int tries = 0, on = 0, over = 0; float best = 0f; string bestAt = ""; var where = new List<string>();
        try
        {
            async Task Try(Vector3 at, Vector3 dir, bool pit)
            {
                tries++; dir.y = 0; pm.Teleport(at, Quaternion.LookRotation(dir)); Press(Vector2.zero); for (int i = 0; i < 5; i++) await Frame(); float t0 = Time.time, next = t0 + 0.06f; bool up = false, gone = false;
                while (Time.time - t0 < 1.3f)
                {
                    pm.transform.rotation = Quaternion.LookRotation(dir); Press(new Vector2(0, 1), true); if (Time.time >= next) { Jump(); next = Time.time + 0.1f; } await Frame(); var p = pm.SimulatedPosition; float d = rails.Min(r => { var c = r.bounds.ClosestPoint(new Vector3(p.x, r.bounds.min.y, p.z)); return new Vector2(c.x - p.x, c.z - p.z).magnitude; });
                    if (p.y > best) { best = p.y; bestAt = $"{at} towards {dir}, then at {p}"; } if (pm.IsGrounded && p.y > 0.6f && d < 0.45f) up = true; if (!pit && p.y < -0.6f) gone = true;
                }
                Press(Vector2.zero); if (up) { on++; where.Add($"from {at} towards {dir}"); } if (gone) over++;
            }
            for (float x = 30.4f; x < 38.3f; x += 1.9f) foreach (float s in new[] { 0f, 0.8f })
            {
                foreach (float z in new[] { 1f, -1f }) await Try(new Vector3(x, 0.03f, 287.5f), new Vector3(s, 0, z), false);                                                     // on the bridge
                await Try(new Vector3(x, 0.03f, 282.7f), new Vector3(s, 0, 1), false); await Try(new Vector3(x, 0.03f, 292.3f), new Vector3(-s, 0, -1), false);                 // from the hall
            }
            foreach (float z in new[] { 284.3f, 286.1f, 289.2f, 290.6f }) { if (z > 286f || z < 284.5f) await Try(new Vector3(39.9f, 0.03f, z), Vector3.left, false); if (z < 289.7f) await Try(new Vector3(28.2f, 0.03f, z), Vector3.right, false); }
            foreach (var (x, y, z) in new[] { (32.7f, -0.55f, 289.6f), (35.1f, -0.55f, 289.6f), (37.5f, -0.55f, 289.6f), (34f, -1.0f, 286.3f), (36.5f, -1.0f, 286.3f) }) foreach (float s in new[] { 1f, -1f }) await Try(new Vector3(x, y, z), new Vector3(0, 0, s), true);     // off the pumps and the kerb, up at the rails
        }
        finally { for (int i = 0; i < rails.Length; i++) { rails[i].center = was[i].center; rails[i].size = was[i].size; } Physics.SyncTransforms(); }
        log.AppendLine($"{(old ? "rails 1.12 m high (as before)" : Ok(on == 0 && over == 0) + " rails as built")}: {tries} tries at {rails.Length} rails, stood on one {on} times, got over into the pit {over} times, highest feet {best:0.00} m (from {bestAt}){(on > 0 ? "; " + string.Join("; ", where.Take(3)) : "")}");
    });

    /// In the water: every step is a splash and leaves a ring; its mirror only works while the water can be seen.
    public static Task<string> Wade() => Steady(async log =>
    {
        var w = Object.FindAnyObjectByType<StationWater>(); await Put(60f, 287.5f, 74f, 287.5f); await Frame(); bool far = w.Mirroring; await Put(34f, 287.5f, 34f, 285f); Look(45f); await Frame(); await Frame(); bool near = w.Mirroring; pm.transform.rotation = Quaternion.LookRotation(Vector3.forward); await Frame(); await Frame(); bool away = w.Mirroring;
        await Put(37.4f, 284.9f, 30.4f, 284.9f, -1.66f); int rings = w.Rings; var l = await Way(30.6f, 284.9f, false, 5f); int made = w.Rings - rings;
        log.AppendLine($"{Ok(!far && near && !away)} mirror picture: from the door hall {far}, on the bridge looking at the water {near}, looking away {away}"); log.AppendLine($"{Ok(l.Count > 1 && l.All(s => s.wet > 0.75f && s.clips.Contains("Puddle")) && made >= l.Count)} wading: {Rhythm(l)}, all in water {l.All(s => s.wet > 0.75f)}, {made} rings; {l.Last().clips}");
        await Put(34f, 287.5f, 34f, 285f); Look(45f); await Secs(0.2f); rings = w.Rings; await Secs(8f); Look(0f); log.AppendLine($"{Ok(w.Rings - rings >= 3 && w.Rings - rings < 14)} drops while standing on the bridge: {w.Rings - rings} in 8 s");
    });
    /// Pictures of the Game view through the player's eyes: "name x y z tx ty tz walk|..." (walk: seconds of walking before the picture).
    public static async Task<string> Eyes(string folder, string spots)
    {
        Bind(); System.IO.Directory.CreateDirectory(folder); ir.enabled = false; string log = "";
        try
        {
            foreach (var w in spots.Split('|').Select(q => q.Split(' ')))
            {
                float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); var at = new Vector3(N(1), N(2), N(3)); var to = new Vector3(N(4), N(5), N(6)); var flat = new Vector3(to.x - at.x, 0, to.z - at.z); Press(Vector2.zero); pm.Teleport(at, Quaternion.LookRotation(flat)); await Secs(0.7f); Look(-Mathf.Atan2(to.y - at.y - 1.62f, flat.magnitude) * Mathf.Rad2Deg);
                if (N(7) > 0) { Press(new Vector2(0, 1)); await Secs(N(7)); Press(Vector2.zero); await Secs(0.45f); } else await Secs(1.6f); string f = $"{folder}/{w[0]}.png"; if (System.IO.File.Exists(f)) System.IO.File.Delete(f); ScreenCapture.CaptureScreenshot(f); for (int i = 0; i < 6; i++) await Frame(); log += $"{w[0]} {Screen.width}x{Screen.height}; ";
            }
        }
        finally { Press(Vector2.zero); ir.enabled = true; }
        return log;
    }
    /// One attempt written out: where the feet are, what they stand on.
    public static Task<string> Trace(float x, float y, float z, float dx, float dz, float secs) => Steady(async log =>
    {
        var dir = new Vector3(dx, 0, dz); pm.Teleport(new Vector3(x, y, z), Quaternion.LookRotation(dir)); Press(Vector2.zero); for (int i = 0; i < 5; i++) await Frame(); float t0 = Time.time, next = t0 + 0.06f; int n = 0; Collider was = null;
        while (Time.time - t0 < secs) { pm.transform.rotation = Quaternion.LookRotation(dir); Press(new Vector2(0, 1), true); if (Time.time >= next) { Jump(); next = Time.time + 0.1f; } await Frame(); var p = pm.SimulatedPosition; var on = pm.IsGrounded ? pm.GroundCollider : null; if (n++ % 6 == 0 || on != was) log.Append($"{Time.time - t0:0.00}: {p.y:0.00} z {p.z:0.00} {(on ? "on " + on.name : "-")} | "); was = on; }
        Press(Vector2.zero);
    });
    static void Look(float down) { var c = Object.FindAnyObjectByType<PlayerCameraController>(); typeof(PlayerCameraController).GetField("pitch", F).SetValue(c, down); }
    static async Task<bool> Go2(float x, float z) { await Way(x, z, false, 3f); return Vector3.ProjectOnPlane(pm.SimulatedPosition - new Vector3(x, 0, z), Vector3.up).magnitude < 0.8f; }

    /// The real keyboard: W, and W tapped twice.
    public static async Task<string> Keys()
    {
        Bind(); async Task Hold(float s, params Key[] k) { for (float t = Time.time + s; Time.time < t;) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); await Frame(); top = Mathf.Max(top, pm.HorizontalSpeed); } }
        var log = new StringBuilder(); bool tap = PlayerInputReader.DoubleTapRun; if (!tap) PlayerInputReader.SetDoubleTapRun(true);
        pm.Teleport(new Vector3(53f, 0.03f, 274.3f), Quaternion.Euler(0, 270, 0)); await Hold(0.4f); top = 0; await Hold(1.2f, Key.W); float w = top; bool r0 = ir.RunHeld;
        pm.Teleport(new Vector3(53f, 0.03f, 274.3f), Quaternion.Euler(0, 270, 0)); await Hold(0.5f); top = 0; await Hold(0.08f, Key.W); await Hold(0.08f); await Hold(1.4f, Key.W); float r = top; bool r1 = ir.RunHeld; await Hold(0.3f); bool r2 = ir.RunHeld; if (!tap) PlayerInputReader.SetDoubleTapRun(false);
        log.AppendLine($"{Ok(!r0 && r1 && !r2 && Mathf.Abs(w - sp.walk) < 0.3f && Mathf.Abs(r - sp.run) < 0.4f)} keyboard: W {w:0.0} m/s (run {r0}); W W {r:0.0} m/s (run {r1}); let go (run {r2})"); return log.ToString();
    }

    /// In the chase's scene, after it is over: the station's values only inside, the chase's own before and after.
    public static Task<string> Leave() => Steady(async log =>
    {
        var chase = PostArtifactStage.Instance; pm.Teleport(new Vector3(58f, 0.05f, 262f), Quaternion.identity); await Secs(0.3f); var own = pm.settings;
        log.AppendLine($"{Ok(!sp.Here && own.wallJumpEnabled)} wall jumps are there outside the station"); log.AppendLine($"{Ok(!sp.Here && own.name.Contains("Stage III"))} outside the steel door: {own.name}: walk {own.runSpeed:0.0} run {own.sprintSpeed:0.0} jump {own.jumpHeight:0.00}, no station sounds");
        int heard = st.Played.Sum(); Press(new Vector2(0, -1)); await Secs(1f); Press(Vector2.zero); log.AppendLine($"{Ok(st.Played.Sum() == heard)} walking out there: {st.Played.Sum() - heard} station steps");
        for (int i = 0; i < 3; i++)
        {
            pm.Teleport(new Vector3(58f, 0.05f, 275f), Quaternion.identity); await Frame(); await Frame(); var s = pm.settings; bool good = sp.Here && s != own && Mathf.Abs(s.runSpeed - Mathf.Min(own.runSpeed, sp.walk)) < 0.01f && Mathf.Abs(s.sprintSpeed - Mathf.Min(own.sprintSpeed, sp.run)) < 0.01f && Mathf.Abs(s.jumpHeight - sp.jump) < 0.01f && !s.wallJumpEnabled;
            pm.Teleport(new Vector3(58f, 0.05f, 262f), Quaternion.identity); await Frame(); await Frame(); log.AppendLine($"{Ok(good && !sp.Here && pm.settings == own && own.wallJumpEnabled)} in, no wall jumps: {s.runSpeed:0.0} / {s.sprintSpeed:0.0} / {s.jumpHeight:0.00}; out: {pm.settings.runSpeed:0.0} / {pm.settings.sprintSpeed:0.0} / {pm.settings.jumpHeight:0.00}");
        }
        pm.Teleport(new Vector3(58f, 0.05f, 275f), Quaternion.identity); await Frame(); await Frame(); bool on = sp.Here; UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(StationRoot.SceneName); await Secs(0.3f); log.AppendLine($"{Ok(on && pm.settings == own && (pm.GetComponent<PlayerMotor>().collisionMask & (1 << 30)) != 0)} station's scene taken away while inside: {pm.settings.name}, walk {pm.settings.runSpeed:0.0}");
    });
}
