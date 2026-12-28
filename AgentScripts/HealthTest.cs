using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Checkpoints;
using Vanth.Health;
using Vanth.PostArtifact;

/// The Office of Public Health, played the way a player does it. Play Health_Office first (Missing and Reach also work in edit mode). Places are the plan's metres.
/// Listens at the player's ear, also while the editor itself is muted.
public class HealthEar : MonoBehaviour { readonly System.Collections.Generic.List<float> l = new System.Collections.Generic.List<float>(); public bool on; void OnAudioFilterRead(float[] d, int c) { if (on) lock (l) l.AddRange(d); } public float[] Cut() { lock (l) { var a = l.ToArray(); l.Clear(); return a; } } }
public static class HealthTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static StringBuilder log; static int bad; static Interactor act; static Camera cam; static HealthStage st; public static bool Pictures;
    static Vector3 W(float x, float y, float z = 0.03f) => HealthStage.World(x, y, z);
    static Vector2 P => HealthStage.Plan(pm.SimulatedPosition);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); var kb = UnityEngine.InputSystem.Keyboard.current; var mo = UnityEngine.InputSystem.Mouse.current; if (log != null && (kb != null && kb.eKey.wasPressedThisFrame || mo != null && mo.leftButton.wasPressedThisFrame)) log.AppendLine($"     A REAL KEY OR CLICK at {Time.time:0.0} s: the result may not count"); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float max) { max += Time.time; while (Time.time < max) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Press(Vector2 move) { if (ir) typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move); }
    static void Hold(string what, bool on) { if (ir) typeof(PlayerInputReader).GetField($"<{what}>k__BackingField", F)?.SetValue(ir, on); }
    static async Task<string> Play(System.Func<Task> body, float step = 0f, bool lift = true)
    {
        log = new StringBuilder(); bad = 0; st = HealthStage.Instance; pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); act = Object.FindAnyObjectByType<Interactor>(); cam = act.GetComponent<Camera>(); ir.enabled = false; Time.captureDeltaTime = step; int seen = cam.cullingMask, sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate; if (step > 0f && !Pictures) { cam.cullingMask = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }      // nothing is drawn while only rules are tested: many times faster
        try { if (lift) await Until(() => st.lift.Opened, 15f); await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; QualitySettings.vSyncCount = sync; Application.targetFrameRate = cap; if (cam) cam.cullingMask = seen; Press(Vector2.zero); if (ir) ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    static async Task Warp(float x, float y, float tx, float ty) { var d = W(tx, ty) - W(x, y); pm.Teleport(W(x, y), Quaternion.LookRotation(d)); await Secs(0.25f); }
    static async Task Face(Vector3 p) { var view = pm.GetComponent<PlayerCameraController>(); var pitch = typeof(PlayerCameraController).GetField("pitch", F); for (int i = 0; i < 4; i++) { var d = p - cam.transform.position; pm.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(d, Vector3.up)); pitch.SetValue(view, -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); await Frame(); } }
    static async Task<bool> To(float x, float y, float secs = 14f)
    {
        var goal = W(x, y); float t0 = Time.time, seen = t0, aside = -1f, turn = 1f; var was = pm.SimulatedPosition;
        while (Time.time - t0 < secs)
        {
            var d = Vector3.ProjectOnPlane(goal - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.4f) { Press(Vector2.zero); return true; }
            if (Time.time - seen > 0.7f) { if ((pm.SimulatedPosition - was).magnitude < 0.25f) { aside = Time.time + 0.35f; turn = -turn; } was = pm.SimulatedPosition; seen = Time.time; }
            pm.transform.rotation = Quaternion.LookRotation(d); Press(Time.time < aside ? new Vector2(turn, 0.1f) : new Vector2(0, d.magnitude < 1.2f ? 0.4f : 1f)); await Frame();
        }
        Press(Vector2.zero); return false;
    }
    // finds its way like somebody who knows the building: shortest way over a 25 cm grid, through what is open at this moment, then straight pieces of it
    static async Task<bool> Go(float x, float y, float secs = 60f)
    {
        const float S = 0.25f; int mask = ~(1 << StationPlayer.LooseLayer) & ~(1 << 2); var from = P; int nx = 340, ny = 150; (int, int) C(Vector2 p) => (Mathf.RoundToInt((p.x - 1f) / S), Mathf.RoundToInt((p.y + 21f) / S)); Vector2 V((int x, int y) c) => new Vector2(1f + c.x * S, -21f + c.y * S);
        var hits = new Collider[8]; bool Free(Vector2 p, float r = 0.36f) { var a = W(p.x, p.y, 0.46f); int n = Physics.OverlapCapsuleNonAlloc(a, a + Vector3.up * 0.98f, r, hits, mask, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!hits[i].GetComponentInParent<PlayerMovement>()) return false; return true; } var goal = C(new Vector2(x, y)); var start = C(from); var came = new Dictionary<(int, int), (int, int)> { [start] = start }; var q = new Queue<(int, int)>(); q.Enqueue(start); (int x, int y) best = start; float near = 1e9f;
        while (q.Count > 0) { var c = q.Dequeue(); float d = (V(c) - new Vector2(x, y)).magnitude; if (d < near) { near = d; best = c; } if (c == goal) break; foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var e = (c.Item1 + a, c.Item2 + b); if (e.Item1 < 0 || e.Item2 < 0 || e.Item1 >= nx || e.Item2 >= ny || came.ContainsKey(e) || !Free(V(e))) continue; came[e] = c; q.Enqueue(e); } }
        if (near > 0.9f) { log.AppendLine($"     no way from {from:F1} to {x:0.0}, {y:0.0}: ends at {V(best):F1}"); return false; } var way = new List<Vector2>(); for (var c = best; c != start; c = came[c]) way.Add(V(c)); way.Reverse(); float end = Time.time + secs; int i = 0;
        while (i < way.Count) { int k = i; for (int n = Mathf.Min(way.Count - 1, i + 60); n > i; n--) { var d = way[n] - P; bool ok = true; for (float t = 0.2f; t < d.magnitude && ok; t += 0.2f) ok = Free(P + d.normalized * t, 0.33f); if (ok) { k = n; break; } } if (!await To(way[k].x, way[k].y, Mathf.Max(0.5f, Mathf.Min(8f, end - Time.time)))) { if (Time.time >= end) return false; } i = k + 1; if (Time.time > end) return false; } return (P - new Vector2(x, y)).magnitude < 1.2f;
    }
    /// Walk to a place, look at something, and press the key if the hand really finds it.
    static async Task<bool> Use(Interactable it, float x, float y, string what) { if (!await Go(x, y)) { Say(false, $"{what}: cannot walk to {x:0.0}, {y:0.0}, stands at {P:F1}"); return false; } await Secs(0.15f); await Face(it.FocusPoint); await Frame(); await Frame(); bool ok = act.Focus == it; if (ok) { Interactor.SimulatePress = true; await Frame(); await Frame(); } else Say(false, $"{what}: the hand finds {(act.Focus ? act.Focus.name + "/" + act.Focus.transform.parent?.name : "nothing")} at {(it.FocusPoint - cam.transform.position).magnitude:0.0} m"); return ok; }
    static AirDoor EF => Object.FindAnyObjectByType<AirDoor>();
    static PushDoor Push(string n) => Object.FindObjectsByType<PushDoor>().First(d => d.name == "Door_" + n || d.name == "Door" && d.transform.parent.name == "Frame_D_" + n);
    static Tt The<Tt>() where Tt : Object => Object.FindAnyObjectByType<Tt>();
    static Vector2 Before(Transform t, float far) { var p = HealthStage.Plan(t.position - t.forward * far); return new Vector2(p.x, p.y); }
    static AirCabinet Cab(char w) => Object.FindObjectsByType<AirCabinet>().First(c => c.wing == w - 'A');
    static AirWheel Wheel(string n) => Object.FindObjectsByType<AirWheel>().First(c => c.name == n);
    static string Air => new string(Enumerable.Range(0, 6).Where(i => AirSystem.Instance.Holds(i)).Select(i => AirSystem.Names[i]).ToArray());

    /// Every reference that is empty in the scene (edit mode or play).
    public static string Missing()
    {
        var s = new StringBuilder(); int n = 0; foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (!c) { s.AppendLine("MISSING SCRIPT in " + g.name); continue; } var ns = c.GetType().Namespace ?? ""; if (ns != "Vanth.Health" && ns != "Vanth.PostArtifact" && ns != "Vanth.District") continue; n++;
            foreach (var f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) { var v = f.GetValue(c); if (typeof(Object).IsAssignableFrom(f.FieldType)) { if (!(v as Object)) s.AppendLine($"{c.GetType().Name}.{f.Name} on {c.transform.parent?.name}/{c.name}"); } else if (v is System.Array a && typeof(Object).IsAssignableFrom(f.FieldType.GetElementType())) { int k = 0; foreach (var o in a) if (!(o as Object)) k++; if (k > 0 || a.Length == 0) s.AppendLine($"{c.GetType().Name}.{f.Name} on {c.name}: {k} of {a.Length} empty"); } }
        }
        foreach (var r in Object.FindObjectsByType<Renderer>()) { if (r is ParticleSystemRenderer) continue; if (r.sharedMaterials.Any(m => !m || !m.shader || m.shader.name.Contains("Error"))) s.AppendLine("no material: " + r.transform.parent?.name + "/" + r.name); }
        var t = s.ToString().Split('\n').GroupBy(q => System.Text.RegularExpressions.Regex.Replace(q, " on .*", "")).Select(q => q.Count() > 3 ? $"{q.Key} x{q.Count()}: {q.First()}" : string.Join("\n", q)); return $"{n} looked at\n" + string.Join("\n", t);
    }

    /// Which places can be stood on and reached from the lift, with every door open (flood over a 20 cm grid, a body 0.32 thick and 1.75 high).
    public static string Reach()
    {
        st = Object.FindAnyObjectByType<HealthStage>(); var moved = new List<(Transform t, Vector3 p, Quaternion q)>(); void Keep(Transform t) => moved.Add((t, t.localPosition, t.localRotation));
        foreach (var d in Object.FindObjectsByType<AirDoor>()) { Keep(d.leaf); if (!Application.isPlaying) d.leaf.localPosition += Vector3.up * d.travel; } foreach (var d in Object.FindObjectsByType<CrankDoor>()) { Keep(d.leaf); d.leaf.localPosition = Vector3.up * d.travel; } foreach (var d in Object.FindObjectsByType<FuseDoor>()) { Keep(d.leaf); d.leaf.localPosition = Vector3.up * d.travel; } foreach (var d in Object.FindObjectsByType<HandShutter>()) { Keep(d.curtain); d.curtain.localPosition = Vector3.up * 2.4f; } foreach (var d in Object.FindObjectsByType<PushDoor>()) foreach (var l in d.leaves) { Keep(l.hinge); l.hinge.localRotation = Quaternion.Euler(0f, -l.side * d.high, 0f); } var bar = The<DoorBar>(); Keep(bar.beam); bar.beam.localPosition = bar.lies; var wall = The<SteamWall>(); bool stood = wall.block.enabled; wall.block.enabled = false; foreach (var d in Object.FindObjectsByType<SwingDoor>()) for (int i = 0; i < d.leaves.Length; i++) { Keep(d.leaves[i]); d.leaves[i].localRotation = d.leaves[i].localRotation * Quaternion.Euler(0, d.angles[i], 0); } Physics.SyncTransforms();
        const float S = 0.2f; const int nx = 460, ny = 260; float X(int i) => 0.6f + i * S; float Y(int j) => -24f + j * S; var free = new sbyte[nx, ny]; int mask = ~(1 << StationPlayer.LooseLayer) & ~(1 << 2);
        bool Free(int i, int j) { if (free[i, j] == 0) { var a = W(X(i), Y(j), 0.44f); free[i, j] = (sbyte)(!Physics.CheckCapsule(a, a + Vector3.up * 0.98f, 0.31f, mask, QueryTriggerInteraction.Ignore) && Physics.Raycast(a, Vector3.down, 0.7f, mask, QueryTriggerInteraction.Ignore) ? 1 : 2); } return free[i, j] == 1; }
        var seen = new bool[nx, ny]; var q = new Queue<(int, int)>(); var s0 = (Mathf.RoundToInt((5f - 0.6f) / S), Mathf.RoundToInt((7f + 24f) / S)); q.Enqueue(s0); seen[s0.Item1, s0.Item2] = true; int all = 0, outside = 0; string where = "";
        while (q.Count > 0) { var (i, j) = q.Dequeue(); all++; var p = new Vector2(X(i), Y(j)); if (!st.rooms.Any(r => r.Has(p, 0.45f)) && p.x > 4.2f) { outside++; if (outside < 6) where += $" ({p.x:0.0}, {p.y:0.0})"; } foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= nx || y >= ny || seen[x, y] || !Free(x, y)) continue; seen[x, y] = true; q.Enqueue((x, y)); } }
        var s = new StringBuilder($"{all * S * S:0} square metres can be walked, {outside} points outside the rooms{where}\n"); foreach (var r in st.rooms) { int can = 0, may = 0; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) if (r.Has(new Vector2(X(i), Y(j)))) { if (Free(i, j)) may++; if (seen[i, j]) can++; } s.Append($"{r.name} {can * S * S:0.0}/{may * S * S:0.0}  "); }
        s.AppendLine(); foreach (var it in Object.FindObjectsByType<Interactable>()) { if (it is SwingDoor) continue; var f = HealthStage.Plan(it.FocusPoint); float best = 99f; bool sees = false; for (int i = 0; i < nx && !sees; i++) for (int j = 0; j < ny; j++) if (seen[i, j]) { var eye = W(X(i), Y(j), 1.62f); float d = (eye - it.FocusPoint).magnitude; if (d > it.reach) { best = Mathf.Min(best, d); continue; } if (Physics.Raycast(eye, (it.FocusPoint - eye) / d, out var hit, d - 0.25f, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(it.transform) && hit.collider.GetComponentInParent<Interactable>() != it) continue; sees = true; break; } if (!sees) s.AppendLine($"NOT IN REACH {it.GetType().Name} {it.name} of {it.transform.parent?.name} at {f:F1}, nearest eye {best:0.0} m"); }
        foreach (var (t, p, r) in moved) { t.localPosition = p; t.localRotation = r; } wall.block.enabled = stood; Physics.SyncTransforms(); return s.ToString();
    }

    /// From the lift to the vaccine and back to the lift, on foot, with the hands, and with everything that frightens.
    public static Task<string> Way(string upTo = "") => Play(async () =>
    {
        float t0 = Time.time; void At(string s) => log.AppendLine($"     {Time.time - t0:0} s {s}: air {Air}, at {P:F1} in {st.RoomName}"); await Warp(5f, 7f, 10f, 7f);
        await Use(The<ItemPickup>(), 12.4f, 9.6f, "the folded plan"); await Secs(0.5f); Say(Vanth.Carry.Inventory.Instance.Has("b1plan"), "the plan is in the pockets");
        var ab = Push("AB"); await To(18.6f, 10.5f); await To(20.6f, 10.5f, 2f); Say(P.x < 19.9f && ab.Opening < 0.1f && !ab.Thrown, $"the way out does not open from the hall: {P:F1}");
        var ac = Push("AC"); await To(18.4f, 3f); float t = Time.time; Say(await To(22.2f, 3f), $"pushed through the red doors in {Time.time - t:0.0} s"); Say(await Until(() => ac.Opening < 0.1f, 9f), $"and they fell shut again after {Time.time - t:0.0} s"); At("Records");
        Say(await To(33.2f, 3f) && await To(35.2f, 3f), "through the archive to the reading room"); var cd = The<CrankDoor>(); await Use(cd.handles[1], 39.0f, -1.7f, "the crank"); HoldKey.Simulate = true; var press = cd.handles[1]; press.Interact(); t = Time.time; Say(await Until(() => cd.Caught, 9f), $"wound up in {Time.time - t:0.0} s, it catches"); HoldKey.Simulate = false; Say(await To(39.2f, -0.5f) && await To(41.6f, -0.5f), "through to the plant"); At("Plant");
        var steam = The<SteamWall>(); Say(!steam.Blowing, "the passage is still quiet"); await To(42f, 1.6f, 6f); Say(await Until(() => steam.Blowing, 14f), $"the pipe bursts before the player: {P:F1}"); await To(42f, 5f, 2.5f); Say(P.y < 2.5f, $"nobody goes through the steam: {P:F1}, {HealthHud.Last}"); var valve = The<SteamValve>(); Say(await Go(47.5f, -8.6f), "in the machine room"); await Use(valve, 47.5f, -8.6f, "the steam wheel"); Say(await Until(() => !steam.Blowing, 4f), "the steam is shut off"); await Secs(3.4f); Say(!steam.block.enabled, "the passage is free");
        var bar = The<DoorBar>(); var db = Push("DB"); await Go(42.3f, 6.6f); await To(42f, 9.6f, 1.5f); Say(P.y < 8.4f, $"the barred door holds: {P:F1}"); await Use(bar, 42f, 7.5f, "the bar"); Say(await Until(() => !db.Barred, 6f), "the bar is on the floor"); await Secs(0.8f); log.AppendLine($"     ajar by {db.Opening:0} degrees"); Say(await To(42f, 7.4f) && await To(42f, 10.4f), "pushed through to Administration"); At("Administration");
        Say(!await Go(47f, 10.6f, 1f), $"the fallen ceiling is in the way: {P:F1}"); Say(await To(37.2f, 10.7f) && await To(37.2f, 13.6f), "pushed into the Director's room"); Say(await Go(46.9f, 10.9f), "round through the Director's rooms: " + P.ToString("F1")); At("behind it");
        var fuse = The<FuseDoor>(); await Use(fuse, 53.2f, 10.0f, "the fuse"); Say(await Until(() => fuse.Open >= 1f, 9f), "the door to the laboratories goes up"); Say(fuse.lamps.All(l => l.Killed), fuse.lamps.Length + " lamps are dark for it"); Say(await To(55f, 10.5f) && await To(57.4f, 10.5f), "through to the laboratories"); At("Laboratories");
        var p = Before(Cab('F').transform, 1.0f); await Use(EF.levers[0], 74.9f, 9.5f, "door E-F"); await Secs(1f); Say(!EF.IsOpen && EF.Refusals == 1, "door E-F holds: E is full, F is empty"); p = Before(Cab('E').transform, 1.0f); await Use(Cab('E').lever, p.x, p.y, "cabinet E"); Say(await Until(() => !AirSystem.Instance.Holds(4), 4f), "the laboratories run empty"); await Secs(4f); await Use(EF.levers[0], 74.9f, 9.5f, "door E-F"); Say(await Until(() => EF.IsOpen, 5f), "door E-F opens"); Say(await To(75.2f, 10.5f) && await To(77.9f, 10.5f), "through to Isolation"); At("Isolation");
        var sh = The<HandShutter>(); for (int i = 0; i < 3; i++) { await Use(sh, 77.9f, 4.4f, "the shutter"); await Until(() => sh.Heaves == i + 1, 3f); await Secs(0.2f); } Say(sh.Up, $"three heaves: {sh.Height:0.00} m, {HealthHud.Last}"); Hold("CrouchHeld", true); Say(await To(77.9f, 1f, 9f), $"under the shutter, crouching: {P:F1}"); Hold("CrouchHeld", false); await Secs(0.4f);
        Say(await To(77.9f, -9.6f) && await To(75.2f, -9.6f), "in the open sixth room"); await Secs(1.5f); Say(await To(77.9f, -9.6f) && await To(77.9f, -11.6f), "along the rooms"); var cold = The<SwingDoor>(); await Use(cold, 77.9f, -11.6f, "the cold store's door"); await Secs(2.2f); Say(await To(77.9f, -14.6f) && await To(77.8f, -18.6f), "in the cold store: " + P.ToString("F1")); At("Cold store");
        var dir = The<HauntDirector>(); log.AppendLine("     on the way there: " + string.Join(", ", dir.Log.Select(l => $"{l.id} at {l.at - t0:0} s from {dir.all.First(h => h.id == l.id).Distance:0.0} m")));
        var end = The<HealthFinale>(); await Use(end, 77.8f, -18.7f, "the vaccine"); await Secs(0.5f); Say(Vanth.Carry.Inventory.Instance.Has("vaccine") && end.Now == HealthFinale.Part.Taken, "the vaccine is in the pockets"); Say(await Until(() => end.Now == HealthFinale.Part.Dark, 14f), "the blower has died"); At("dark"); await Secs(4f);
        await Return(end, At);
    }, 1f / 50f);

    static async Task Return(HealthFinale end, System.Action<string> At)
    {
        float back = Time.time; Say(await Go(77.9f, 1.4f), "back to the shutter"); float t = Time.time; Hold("CrouchHeld", true); bool under = await To(77.9f, 5.2f, 8f); Say(under, $"under the jammed shutter, crouching, in {Time.time - t:0.0} s: {P:F1}"); Hold("CrouchHeld", false); await Secs(0.4f); Say(!pm.IsCrouching, "stands up again"); Say(await Go(54.6f, 10.5f), "through the laboratories: " + P.ToString("F1"));
        Say(await Go(38.2f, 14.6f) && await To(37.2f, 13.4f) && await To(37.2f, 10.8f), "round through the Director's rooms: " + P.ToString("F1")); Say(await Go(21.9f, 10.5f), "at the way out: " + P.ToString("F1")); t = Time.time; Say(await To(18.6f, 10.5f, 6f), $"through its bar into the hall in {Time.time - t:0.0} s: {P:F1}"); Say(await Go(2.2f, 7.2f), "in the lift: " + P.ToString("F1")); log.AppendLine($"     the way back took {Time.time - back:0} s, {HealthLamps.Instance.lamps.Count(l => l && !l.dead)} lamps left"); Say(await Until(() => end.Now >= HealthFinale.Part.Rising, 12f), "the doors close, it rises"); At("rising");
    }
    public static Task<string> Crouch() => Play(async () =>
    {
        await Warp(77.9f, 1.2f, 77.9f, 6f); AirSystem.Instance.Die(); await Secs(2f); foreach (var on in new[] { false, true }) { await Warp(77.9f, on ? 0.6f : -2f, 77.9f, 9f); Hold("CrouchHeld", on); float t = Time.time; string s = ""; float next = 0f; while (Time.time - t < 4f) { Press(new Vector2(0, on ? 0.4f : 1f)); if (Time.time - t >= next) { next += 0.4f; s += $" {P.y:0.0}({pm.HorizontalSpeed:0.0}{(pm.IsCrouching ? "c" : "")}{(pm.IsSliding ? "s" : "")})"; } await Frame(); } Press(Vector2.zero); Hold("CrouchHeld", false); Say(on == P.y > 3.6f, $"crouch {on}:" + s); await Secs(0.5f); }
    }, 1f / 50f);
    /// Only the end: from the cold store back to the lift, with every wing as it is when the case is taken.
    public static Task<string> Back(string shots = "") => Play(async () =>
    {
        float t0 = Time.time; void At(string s) => log.AppendLine($"     {Time.time - t0:0} s {s}: at {P:F1} in {st.RoomName}"); var end = The<HealthFinale>(); await Warp(77.8f, -18.4f, 77.8f, -20f); The<SwingDoor>().Interact(); foreach (var n in new[] { "Director" }) Push(n).SetInstant(100f); await Secs(2.5f);
        end.Interact(); Say(await Until(() => end.Now == HealthFinale.Part.Dark, 14f), "the blower has died"); await Secs(4f); await Return(end, At); var m = Vanth.Messaging.Messenger.Instance; log.AppendLine($"     messenger {(m ? m.Lit ? "lit" : "not carried" : "none")}");
    }, 1f / 50f);

    /// After Ride, in the same play: the talks one after the other, the case, the lift, the last talk, the title.
    public static async Task<string> End()
    {
        string first = await Play(async () =>
        {
            var m = Vanth.Messaging.Messenger.Instance; Say(m && m.Lit, "the messenger is carried"); if (!m) return; async Task<bool> Talk(string name, float secs) { float t = Time.time; bool begun = false; int said = 0; while (Time.time - t < secs) { begun |= m.Began(name); if (begun && !m.Reading) m.Read(true); if (begun && m.Finished) { m.Read(false); log.AppendLine($"     {name}: {said} answers, over after {Time.time - t:0} s, {m.Log.Count} lines in all"); return true; } if (begun && m.Answers != null && m.Answers.Length > 0) { m.Answer(0); said++; await Secs(0.3f); } await Frame(); } log.AppendLine($"     {name}: begun {begun}, finished {m.Finished}, waited {secs:0} s"); return false; }
            var talk = Object.FindAnyObjectByType<HealthTalk>(); foreach (var q in talk.talks.Take(talk.talks.Length)) log.AppendLine($"     waits for: {q.name} in {string.Join("/", q.rooms ?? new string[0])} after {q.after} {q.done} +{q.wait:0} s");
            float open = Time.time; int old = 0; while (!m.Finished && Time.time - open < 150f) { if (!m.Reading) m.Read(true); if (m.Answers != null && m.Answers.Length > 0) { m.Answer(0); old++; await Secs(0.3f); } await Frame(); } Say(m.Finished, $"the talk that began in the station is over after {Time.time - open:0} s, {old} answers"); m.Read(false);
            await Warp(12f, 7f, 18f, 7f); Say(await Talk(talk.talks[0].name, 75f), "first talk, in the hall"); foreach (var q in talk.talks.Skip(1)) { if (q.after != 0) HealthSave.Add(q.after); if (!string.IsNullOrEmpty(q.done)) HealthSave.Do(q.done); if (q.rooms != null && q.rooms.Length > 0) { var r = Object.FindObjectsByType<Vanth.Health.HealthLamp>().First(l => st.rooms[l.room].name == q.rooms[0]); var at = HealthStage.Plan(r.transform.position); await Warp(at.x, at.y, at.x + 1f, at.y); } Say(await Talk(q.name, 80f), "the next talk: " + q.name); }
        }, 1f / 50f); if (bad > 0) return first;
        string second = await Back(); string third = await Play(async () =>
        {
            var m = Vanth.Messaging.Messenger.Instance; var end = Object.FindAnyObjectByType<HealthFinale>(); float t = Time.time; bool wrote = false; while (Time.time - t < 90f && end && end.Now != HealthFinale.Part.Over) { if (m.Began(end.lastTalk)) { wrote = true; if (m.Reading == m.Finished) m.Read(!m.Finished); if (m.Answers != null && m.Answers.Length > 0) m.Answer(0); } await Frame(); } Say(wrote && m.Finished, "the last talk, in the lift"); Say(end && end.Now == HealthFinale.Part.Over, $"black after {Time.time - t:0} s"); foreach (var l in m.Log.Skip(Mathf.Max(0, m.Log.Count - 7))) log.AppendLine("       " + (l.mine ? "> " : "< ") + l.text);
        }, 1f / 50f);
        float w = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - w < 14f && SceneManager.GetActiveScene().name == HealthStage.SceneName) await Frame(); return first + second + third + "\ntitle: " + SceneManager.GetActiveScene().name + ", flow " + Vanth.Flow.GameFlow.Instance?.Current + ", Continue would lead to " + Vanth.Threshold.ThresholdSave.ContinueScene;
    }

    // ------------------------------------------------------------------ parts of it, each for itself
    /// Through the wrecked conference room, both ways, again and again: do the loose chairs ever shut the way?
    public static Task<string> Chairs(int rounds) => Play(async () =>
    {
        Push("Director").SetInstant(100f); await Secs(0.2f); string Near() => string.Join(", ", Object.FindObjectsByType<Rigidbody>().Where(b => (HealthStage.Plan(b.worldCenterOfMass) - P).magnitude < 1.4f && !b.GetComponentInParent<PlayerMovement>()).Select(b => b.name + " " + HealthStage.Plan(b.worldCenterOfMass).ToString("F2")));
        for (int i = 0; i < rounds; i++)
        {
            await Warp(37.2f + 0.1f * (i % 3), 10.8f, 37.2f, 13f); float t = Time.time; bool a = await Go(46.9f, 10.9f, 25f); float ta = Time.time - t; string na = a ? "" : $" stuck at {P:F2}: {Near()}"; if (!a) await Warp(46.9f, 10.9f, 47f, 13f); t = Time.time; bool b = await Go(37.2f, 10.8f, 25f); Say(a && b, $"round {i + 1}: there {ta:0} s{na}, back {Time.time - t:0} s{(b ? "" : $" stuck at {P:F2}: {Near()}")}");
        }
        foreach (var c in Object.FindObjectsByType<LooseChair>().Where(c => st.rooms.First(r => r.name == "Conf").Has(HealthStage.Plan(c.transform.position), 0f))) log.AppendLine($"     {c.name} now at {HealthStage.Plan(c.transform.position):F2}, up {c.transform.up.y:0.00}");
    }, 1f / 50f);

    static bool Clear(Vector3 at) { var a = new Vector3(at.x, 0.44f, at.z); return !Physics.CheckCapsule(a, a + Vector3.up * 0.98f, 0.33f, ~(1 << 2), QueryTriggerInteraction.Ignore) && st.rooms.Any(r => r.Has(HealthStage.Plan(a), -0.3f)); }

    /// Every frightening moment: not from afar, not behind the player's back, not while they read; close and before their eyes it comes, once, and never again.
    public static Task<string> Moments() => Play(async () =>
    {
        var dir = The<HauntDirector>(); var paper = The<PaperSheet>(); Say(dir.all.Select(h => h.id).Distinct().Count() == dir.all.Length, dir.all.Length + " moments, every name once"); foreach (var d in Object.FindObjectsByType<PushDoor>()) if (d.leaves.Length == 1) d.SetInstant(100f); var whole = dir.all; foreach (var o in whole) o.enabled = false;
        foreach (var h in whole)
        {
            var goal = h.Target; bool Sees(Vector3 at) { var e = new Vector3(at.x, 1.62f, at.z); var d = goal - e; return !h.clear || !Physics.Raycast(e, d.normalized, out var hit, d.magnitude - 0.55f, ~(1 << 2), QueryTriggerInteraction.Ignore) || h.target && hit.transform.IsChildOf(h.target); }
            Vector3 Spot(float far) { Vector3 best = Vector3.zero; float off = 1e9f; for (int i = 0; i < 48; i++) for (float r = far - 0.5f; r <= far; r += 0.1f) { float a = i * Mathf.PI / 24f; var at = goal + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r; at.y = 0.03f; if (!Clear(at) || h.room != "" && st.rooms[st.RoomAt(HealthStage.Plan(at))].name != h.room || h.always.size.sqrMagnitude > 0f && h.always.Contains(at + Vector3.up * 0.9f) || !Sees(at)) continue; float q = Mathf.Abs(r - far); if (q < off) { off = q; best = at; } } return best; }
            var close = Spot(h.near - 0.25f); var far = Spot(h.near + 1.3f); if (close == Vector3.zero) { Say(false, h.id + ": nowhere to stand before it"); continue; } async Task<bool> Look(Vector3 at, bool away, float secs) { pm.Teleport(at, Quaternion.identity); float end = Time.time + secs; while (Time.time < end && !h.Played) { await Face(away ? cam.transform.position * 2f - goal : goal); } return h.Played; }
            pm.Teleport(far == Vector3.zero ? close : far, Quaternion.identity); await Secs(0.1f); h.enabled = true; dir.Ready(); bool a1 = far != Vector3.zero && await Look(far, false, 0.8f), a2 = false, a3 = false; if (!a1) { pm.Teleport(close, Quaternion.identity); await Face(cam.transform.position * 2f - goal); a2 = await Look(close, true, 0.8f); } if (!a1 && !a2) { HealthHud.Read(paper.picture, paper.cell, paper.widthToHeight); await Frame(); a3 = await Look(close, false, 0.6f); HealthHud.SimulateClose = true; await Until(() => !HealthHud.Reading, 2f); ir.enabled = false; }
            bool early = a1 || a2 || a3; dir.Ready(); bool came = await Look(close, false, 2.5f); int n = dir.Log.Count(l => l.id == h.id); Say(came && !early && n == 1, $"{h.id}: {(a1 ? "came from afar" : a2 ? "came behind the back" : a3 ? "came while reading" : came ? "came" : "did not come")}, {h.Distance:0.0} m before the player ({P:F1}, {st.RoomName}){(far == Vector3.zero ? ", no place farther off to try" : "")}"); Say(await Until(() => !h.Playing, 12f), $"     {h.id} is over again"); dir.Ready(); await Look(close, false, 0.1f); for (int i = 0; i < 25; i++) await Face(goal); Say(dir.Log.Count(l => l.id == h.id) == 1, $"     {h.id} does not come twice"); h.enabled = false;
        }
        Say(st.Player.enabled, "the player is free");
    }, 1f / 50f);

    /// Pictures of the frightening moments through the player's own eyes, while they happen.
    public static Task<string> Seen(string dir, string only = "") { Pictures = true; return Play(async () =>
    {
        var all = The<HauntDirector>().all; The<HauntDirector>().Off = true; foreach (var (id, x, y, at) in new[] { ("pipe", 41.8f, 0.2f, new[] { 0.3f, 1.6f, 5f }), ("sag", 46.4f, 12.9f, new[] { 0.05f, 0.9f }), ("fan", 23.7f, 15.2f, new[] { 0.1f, 4.8f }), ("blow", 77.9f, -5.2f, new[] { 0.12f }), ("chair", 69.6f, 11.0f, new[] { 0.1f, 2.6f }) })
        {
            if (only != "" && !only.Contains(id)) continue; var h = all.First(q => q.id == id); var t = h.Target; var p = HealthStage.Plan(t); await Warp(x, y, p.x, p.y); await Face(t); await Secs(0.6f); h.Begin(); float t0 = Time.time; int i = 0; foreach (var s in at) { while (Time.time - t0 < s) await Frame(); ScreenCapture.CaptureScreenshot($"{dir}/seen_{id}_{i++}.png"); await Frame(); await Frame(); } log.AppendLine($"     {id} from {P:F1}"); await Secs(0.5f);
        }
        var fuse = The<FuseDoor>(); if (only == "" || only.Contains("fuse")) { await Warp(50.4f, 10.5f, 56f, 10.4f); await Secs(0.5f); ScreenCapture.CaptureScreenshot($"{dir}/seen_fuse_0.png"); await Secs(0.2f); fuse.Interact(); await Secs(4f); ScreenCapture.CaptureScreenshot($"{dir}/seen_fuse_1.png"); await Secs(0.4f); }
    }, 1f / 30f); }

    /// What is heard in every room when nothing happens: loudness at the player's ear (real time), its strongest burst, and which sources play.
    public static Task<string> Rooms(float secs = 1.6f) => Play(async () =>
    {
        The<HauntDirector>().Off = true; var snd = The<HealthSound>(); var ear = Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<HealthEar>(); foreach (var (n, x, y, tx, ty) in new[] { ("Hall", 12f, 7f, 18f, 7f), ("CorrB", 30f, 10.5f, 36f, 10.5f), ("Registry", 24.4f, 15f, 22f, 15f), ("Director", 36.4f, 15f, 34f, 15.2f), ("Conf", 46.6f, 13.2f, 44f, 15f), ("Archive", 27f, 3f, 33f, 3f), ("Reading", 38.4f, 2f, 37f, 3f), ("CorrD", 48f, -0.5f, 54f, -0.5f), ("PassD", 42f, 5f, 42f, 8f), ("Plant", 46f, -4f, 49f, -6f), ("CorrE", 63f, 10.5f, 70f, 10.5f), ("Lab1", 60f, 14.4f, 63f, 14f), ("Lab2", 69.4f, 13.4f, 67f, 16f), ("CorrF", 77.9f, 8f, 77.9f, 4f), ("Room6", 74.4f, -10.6f, 72f, -9f), ("Cold", 77.9f, -15.6f, 77.8f, -19f) })
        {
            await Warp(x, y, tx, ty); await Secs(1.5f); ear.Cut(); ear.on = true; float end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) await Frame(); ear.on = false; var l = ear.Cut(); double sum = 0; float top = 0f; for (int k = 0; k + 4800 <= l.Length; k += 4800) { double e = 0; for (int q = k; q < k + 4800; q++) e += l[q] * l[q]; sum += e; top = Mathf.Max(top, (float)System.Math.Sqrt(e / 4800)); } int c = Mathf.Max(1, l.Length / 4800 * 4800);
            float Db(double v) => (float)(20.0 * System.Math.Log10(System.Math.Max(v, 1e-6))); log.AppendLine($"     {n} ({st.RoomName}): {Db(System.Math.Sqrt(sum / c)):0} dB, loudest moment {Db(top):0} dB | {snd.Now}{string.Concat(Object.FindObjectsByType<DeskFan>().Select(f => f.GetComponent<AudioSource>()).Where(f => f.volume > 0.01f).Select(f => $" fan {f.volume:0.00}"))}");
        }
        Object.Destroy(ear);
    });

    /// Every paper: opens, holds the player, closes, gives everything back.
    public static Task<string> Papers(string shot = "") => Play(async () =>
    {
        var l = Object.FindObjectsByType<PaperSheet>(); int ok = 0; foreach (var p in l)
        {
            ir.enabled = true; p.Interact(); await Frame(); await Frame(); bool open = HealthHud.Reading && !ir.enabled && !act.enabled, cell = p.picture && p.cell.xMin >= 0f && p.cell.yMin >= 0f && p.cell.xMax <= 1.0001f && p.cell.yMax <= 1.0001f && p.widthToHeight > 0.2f; await Secs(0.35f); HealthHud.SimulateClose = true; await Secs(0.5f); bool shut = !HealthHud.Reading && ir.enabled && act.enabled; if (open && cell && shut) ok++; else Say(false, $"{p.name} of {p.transform.parent?.name}: open {open}, picture {cell}, closed {shut}");
        }
        Say(ok == l.Length, $"{ok} of {l.Length} papers open, hold and close: " + string.Join(" ", l.Select(p => p.id).OrderBy(q => q)));
        var inv = Vanth.Carry.Inventory.Instance; Object.FindObjectsByType<ItemPickup>().First().Interact(); await Secs(0.3f); Say(inv.Has("b1plan"), "the plan is picked up"); inv.Select(inv.SlotOf("b1plan")); Say(await Until(() => inv.InHand is PlanHeld, 3f), "it is in the hand: " + (inv.InHand ? inv.InHand.GetType().Name : "nothing")); await Secs(0.8f); var h = inv.InHand as PlanHeld; PlanHeld.SimulateOpen = true; await Secs(1.2f); Say(h.Open, $"opened before the eyes; {h.ticks.Count(q => q && q.enabled && q.gameObject.activeInHierarchy)} rooms ticked, {h.crosses.Count(q => q && q.enabled && q.gameObject.activeInHierarchy)} crosses"); if (shot != "") { ScreenCapture.CaptureScreenshot(shot); await Secs(0.4f); } PlanHeld.SimulateOpen = true; await Secs(1f); Say(!h.Open, "folded again"); inv.Select(0); await Secs(0.6f); Say(!inv.InHand, "put away");
    });

    /// The doors' own rules, and what happens when they are used the wrong way.
    public static Task<string> Rules() => Play(async () =>
    {
        The<HauntDirector>().Off = true; var air = AirSystem.Instance; Say(Air == "BE", "at the beginning B and E hold air: " + Air); Say(!The<SteamValve>().CanInteract(W(47.5f, -8.6f, 1.6f)), "the steam wheel offers nothing before the pipe has burst"); Say(!The<DoorBar>().CanInteract(W(42f, 10f, 1.6f)), "the bar cannot be reached from behind the door");
        // the crank
        var cd = The<CrankDoor>(); await Warp(39f, -1.7f, 40f, -1.7f); await Face(cd.handles[1].FocusPoint); HoldKey.Simulate = true; cd.handles[1].Interact(); await Secs(3f); float up = cd.Height; HoldKey.Simulate = false; await Secs(2.5f); Say(up > 0.95f && up < 1.3f && cd.Height < up - 0.15f && !cd.Caught, $"let go after 3 s at {up:0.00} m, it sinks: {cd.Height:0.00} m"); await Secs(9f); Say(cd.Height <= 0f, "and is shut again"); await Warp(40.2f, -4f, 39f, -4f); cd.SetInstant(2.1f, false); await Warp(40.2f, -0.5f, 42f, -0.5f); await Secs(9f); Say(cd.Height > 1.8f && P.x > 40f && P.x < 40.4f, $"it stops above somebody: {cd.Height:0.00} m"); await Warp(42f, -0.5f, 44f, -0.5f); await Secs(16f); Say(cd.Height <= 0f, "and comes down when they are gone"); await Warp(41.4f, 0.8f, 40.4f, 0.8f); await Face(cd.handles[0].FocusPoint); HoldKey.Simulate = true; cd.handles[0].Interact(); Say(await Until(() => cd.Caught, 9f), "it can be wound from the other side too"); HoldKey.Simulate = false; await Secs(3f); Say(cd.Height > 2.2f, "and stays up");
        // the red doors: from both sides, and never onto the player
        var ac = Push("AC"); foreach (var (a, b) in new[] { (18.5f, 22f), (22f, 18.5f) }) { await Warp(a, 3.3f, b, 3.3f); float t = Time.time; Say(await To(b, 3.3f, 6f), $"red doors {a:0} to {b:0} in {Time.time - t:0.0} s"); } await Warp(18.5f, 3f, 22f, 3f); await To(20.2f, 3f, 3f); Press(Vector2.zero); await Secs(4f); var there = P; Say(there.x > 19.6f && there.x < 20.9f && ac.Opening > 10f, $"they wait for somebody who stands in them: {there:F2}, {ac.Opening:0} degrees"); Say(await To(22.2f, 3f, 4f), "who can go on");
        // the three doors that stand ajar
        foreach (var (n, x, y0, y1) in new[] { ("Registry", 23.7f, 10.6f, 14.2f), ("Director", 37.2f, 10.6f, 13.8f), ("Lab1", 60f, 10.6f, 14f) }) { await Warp(x, y0, x, y1); bool inn = await To(x, y1, 5f), out_ = await To(x, y0, 5f); Say(inn && out_, $"{n}: in {inn}, out {out_}, the door at {Push(n).Opening:0} degrees"); }
    }, 1f / 50f);
    /// The last door, which air holds: what refuses, and both ways to get through.
    public static Task<string> Last() => Play(async () =>
    {
        The<HauntDirector>().Off = true; var air = AirSystem.Instance; float t0 = Time.time; air.Changed += (w, on) => log.AppendLine($"     {Time.time - t0:0.0} s: {AirSystem.Names[w]} {(on ? "fills" : "empties")} {string.Join(" < ", new System.Diagnostics.StackTrace().GetFrames().Skip(1).Take(7).Select(f => f.GetMethod().DeclaringType?.Name + "." + f.GetMethod().Name))}");
        await Warp(74.9f, 10f, 76f, 10f); EF.levers[0].Interact(); await Secs(1.2f); Say(!EF.IsOpen, "door E-F holds"); int k = Cab('F').Refusals; Cab('F').lever.Interact(); await Secs(1.2f); Say(Air == "BE" && Cab('F').Refusals == k + 1 && HealthHud.Last == HealthText.T("full"), "a third wing is refused, and it is said: " + HealthHud.Last); Wheel("Riser_B_low").Interact(); await Secs(5f); Say(Air == "E", "the wheel in the niche empties B: " + Air); Cab('F').lever.Interact(); await Secs(5f); Say(Air == "EF", "now F can be filled: " + Air); EF.levers[0].Interact(); await Secs(3.4f); Say(EF.IsOpen, "both full: it opens as well");
        await Warp(76.2f, 10.5f, 78f, 10.5f); Cab('E').lever.Interact(); await Secs(5f); Say(EF.Open > 0.9f, $"it waits for somebody who stands in it: {EF.Open:0.00}"); await Warp(77.9f, 10.5f, 77.9f, 4f); await Secs(3f); Say(EF.Open < 0.02f, $"and falls when they are gone: {EF.Open:0.00}"); Cab('F').lever.Interact(); await Secs(5f); EF.levers[1].Interact(); await Secs(3.4f); Say(EF.IsOpen, "from inside: let F run empty, and it opens again");
    }, 1f / 50f);

    /// The whole journey's save: begins again at every place it can, with the air as it was, and at the end in the dark. Writes the save: set it aside first.
    public static async Task<string> Saved(int only = 0)
    {
        var all = new StringBuilder(); foreach (var (cp, air, flags, done) in new[] { (110, -1, 1, ""), (111, 18, 69, "pipe"), (112, 18, 71, "pipe,crank,steam.off"), (113, 18, 71, "pipe,crank,steam.off,fuse,fan,sag"), (114, 2, 71, "pipe,steam.off,fuse,chair"), (115, 2, 87, "pipe,steam.off,fuse,shutter") })
        {
            if (only > 0 && cp != only) continue; var old = HealthStage.Instance; HealthSave.Clear(); PlayerPrefs.SetString("VANTH.Health.Flags", flags.ToString()); PlayerPrefs.SetString("VANTH.Health.Checkpoint", cp.ToString()); if (air >= 0) PlayerPrefs.SetString("VANTH.Health.Air", air.ToString()); PlayerPrefs.SetString("VANTH.Health.Done", done); PlayerPrefs.Save(); SceneManager.LoadScene(HealthStage.SceneName); await Frame(); await Frame(); float t = Time.realtimeSinceStartup; while (!HealthStage.Instance || HealthStage.Instance == old || !HealthStage.Instance.Player || Time.timeSinceLevelLoad < 2f) { if (Time.realtimeSinceStartup - t > 20f) return "FAIL no scene\n" + all; await Frame(); }
            all.AppendLine($"== {cp}: " + await Play(async () =>
            {
                Say(!HealthStage.Preview, "this counts as a journey"); await Secs(1f); var c = st.checkpoints.First(q => q.index == cp); Say(P != default && (pm.SimulatedPosition - c.transform.position).magnitude < 3.5f, $"stands at {P:F1} in {st.RoomName}, air {Air}, saved {HealthSave.Checkpoint}"); if (cp > 110) Say(st.lift.Opened, "the lift stands open"); Say(The<SteamWall>().Blowing == (cp == 111) && Push("DB").Barred == (cp < 112) && (The<FuseDoor>().Open > 0.9f) == (cp >= 113) && The<HandShutter>().Up == (cp == 115), $"doors as they were left: steam {The<SteamWall>().Blowing}, bar {Push("DB").Barred}, fuse door {The<FuseDoor>().Open:0.0}, shutter {The<HandShutter>().Height:0.0}, crank {The<CrankDoor>().Height:0.0}; happened before: {string.Join(" ", The<HauntDirector>().all.Where(h => h.Played).Select(h => h.id))}"); Say(Vanth.Threshold.ThresholdSave.ContinueScene == HealthStage.SceneName, "Continue leads here"); if (cp == 115) { await Secs(3f); var f = Object.FindAnyObjectByType<HealthFinale>(); Say(f.Now == HealthFinale.Part.Dark && !AirSystem.Instance.Blower && Vanth.Carry.Inventory.Instance.Has("vaccine"), $"the end goes on: {f.Now}, vaccine in the pockets"); }
                pm.Teleport(pm.SimulatedPosition + Vector3.down * 30f, Quaternion.identity); await Secs(2f); Say(pm.SimulatedPosition.y > -1f, $"fallen out of the world: back at {P:F1}");
            }));
        }
        HealthSave.Clear(); return all.ToString();
    }

    /// Out of the station's lift into this building. Play Memory_Station first. Real time: every picture is measured.
    public static async Task<string> Ride(string shots = "", int height = 0)
    {
        RenderTexture rt = null;
        log = new StringBuilder(); bad = 0; pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); act = Object.FindAnyObjectByType<Interactor>(); cam = act.GetComponent<Camera>(); ir.enabled = false; if (height > 0) { rt = new RenderTexture(height * 16 / 9, height, 24, RenderTextureFormat.DefaultHDR); cam.targetTexture = rt; } try
        {
            async Task<bool> Walk(Vector3 g) { float t = Time.time; while (Time.time - t < 8f) { var d = Vector3.ProjectOnPlane(g - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.25f) { Press(Vector2.zero); return true; } pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0, d.magnitude < 1f ? 0.4f : 0.8f)); await Frame(); } Press(Vector2.zero); return false; }
            var power = StationPower.Instance; power.Restore(StationPower.Step.LiftOn); var lift = power.lift; pm.Teleport(new Vector3(100.9f, 0.03f, 287.5f), Quaternion.Euler(0, 90, 0)); await Secs(0.6f); lift.call.Interact(); Say(await Until(() => lift.Open > 0.99f, 8f), "the doors of the station's lift are open"); Say(await Walk(new Vector3(104.2f, 0, 287.5f)), "walked into the car"); pm.transform.rotation = Quaternion.Euler(0, -90, 0); await Secs(0.4f); lift.panel.Interact(); Say(await Until(() => HealthRide.Riding, 9f), "doors shut, the ride begins");
            var at = pm.SimulatedPosition; var eye = cam.transform; float t0 = Time.realtimeSinceStartup, last = t0, moved = 0f, jolt = 0f, eyeWas = eye.position.y, shot = 0f; int n = 0, i = 0, pauses = 0; var slow = new List<(float ms, float at)>();
            while (HealthRide.Riding && Time.realtimeSinceStartup - t0 < 70f)
            {
                await Frame(); n++; float now = Time.realtimeSinceStartup, ms = (now - last) * 1000f; last = now; if (ms > 465f && ms < 545f) pauses++; else if (ms > 45f) slow.Add((ms, now - t0)); if (!pm) { Say(false, "the player is gone"); break; } moved = Mathf.Max(moved, (pm.SimulatedPosition - at).magnitude); jolt = Mathf.Max(jolt, Mathf.Abs(eye.position.y - eyeWas)); eyeWas = eye.position.y; if (shots != "" && now - t0 > shot) { ScreenCapture.CaptureScreenshot(shots + "/hride_" + (i++).ToString("00") + ".png"); shot += 1.5f; }
            }
            float all = Time.realtimeSinceStartup - t0; Say(!HealthRide.Riding, $"the ride took {all:0.0} s, {n / all:0} pictures a second"); foreach (var s in HealthRide.Log) log.AppendLine("     " + s); Say(slow.All(s => s.ms < 120f), "pictures that took more than 45 ms: " + (slow.Count == 0 ? "none" : string.Join(", ", slow.Select(s => $"{s.ms:0} ms at {s.at:0.0} s"))) + $"; {pauses} pauses of the Editor itself"); Say(moved < 0.03f, $"the player was never moved ({moved * 1000f:0} mm), biggest step of the eyes in one picture {jolt * 1000f:0.0} mm");
            st = HealthStage.Instance; Say(SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().name == HealthStage.SceneName, "only the building is loaded: " + string.Join(", ", Enumerable.Range(0, SceneManager.sceneCount).Select(k => SceneManager.GetSceneAt(k).name))); var m = Object.FindAnyObjectByType<CheckpointManager>(); Say(m && m.Current && m.Current.index == 110, "begin again in the lift: " + (m && m.Current ? m.Current.name : "none")); Say(Object.FindObjectsByType<AudioListener>().Length == 1 && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1, "one camera, one pair of ears"); Say(pm.settings.runSpeed < 5.6f && !pm.settings.wallJumpEnabled, $"moves as in this building: {pm.settings.name}, walk {pm.settings.runSpeed}, run {pm.settings.sprintSpeed}");
            var msg = Vanth.Messaging.Messenger.Instance; Say(msg, "the messenger came along" + (msg ? $" (carried: {msg.Lit})" : "")); Say(Object.FindObjectsByType<PlayerMovement>().Length == 1, "one player"); Say(await To(8f, 7f), $"walked out into the hall: {P:F1}"); if (shots != "") { ScreenCapture.CaptureScreenshot(shots + "/hride_out.png"); await Secs(0.3f); }
        }
        catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Press(Vector2.zero); if (ir) ir.enabled = true; if (rt) { if (cam) cam.targetTexture = null; rt.Release(); } } return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }

    /// How long a picture takes, seen from places all over the building (real time, game view).
    /// height: measure at this picture height instead of the Game window's (0: as it is).
    public static Task<string> Perf(float secs, int height = 0) => Play(async () =>
    {
        RenderTexture rt = null; if (height > 0) { rt = new RenderTexture(height * 16 / 9, height, 24, RenderTextureFormat.DefaultHDR); cam.targetTexture = rt; } log.AppendLine($"     window {Screen.width}x{Screen.height}, measured at {cam.pixelWidth}x{cam.pixelHeight}"); int q = QualitySettings.vSyncCount, f = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var gpu = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count"); var tri = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); var draw = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); var t = new FrameTiming[1];
        try { foreach (var (n, x, y, tx, ty) in new[] { ("hall from the lift", 5f, 7f, 20f, 7.5f), ("hall from the desk", 18f, 11f, 6f, 3f), ("corridor B", 21f, 10.5f, 50f, 10.5f), ("archive", 21.4f, 3f, 34f, 2f), ("plant", 41f, -3f, 50f, -8f), ("conference", 47.2f, 13f, 42f, 16f), ("corridor E", 57f, 10.5f, 76f, 10.5f), ("isolation", 77.9f, 9f, 77.9f, -12f), ("cold store", 77.8f, -14.2f, 77.8f, -20f) }) { await Warp(x, y, tx, ty); await Secs(0.7f); var ms = new List<float>(); var g = new List<float>(); float end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) { await Frame(); ms.Add(Time.unscaledDeltaTime * 1000f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, t) > 0 && t[0].gpuFrameTime > 0) g.Add((float)t[0].gpuFrameTime); } ms.Sort(); g.Sort(); log.AppendLine($"     {n}: middle {ms[ms.Count / 2]:0.0} ms, slow {ms[ms.Count * 95 / 100]:0.0} ms, graphics card {(g.Count > 0 ? g[g.Count / 2] : 0):0.0} ms, {draw.LastValue} draws, {gpu.LastValue} changes, {tri.LastValue / 1000}k triangles"); } } finally { cam.targetTexture = null; if (rt) rt.Release();  QualitySettings.vSyncCount = q; Application.targetFrameRate = f; gpu.Dispose(); tri.Dispose(); draw.Dispose(); }
    });
}
