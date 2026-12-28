using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Health;
using Vanth.TheDouble;

/// The hand test, played the way a player does it: look at a handle, hold the key, hold F, walk away, call. Places are plan metres (x, y).
public static class DoubleTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Camera cam; static DoubleTool tool; static DoubleArm arm; static DoubleHome home; static DoubleBody body; static SinkDoor door; static HandCrank crank; static CrankLamp lamp; static HoldLever leverA, leverB; static StringBuilder log; static int bad;
    static Vector3 W(float x, float y, float z = 0.02f) => new Vector3(x, z, y); static Vector2 P => new Vector2(pm.SimulatedPosition.x, pm.SimulatedPosition.z); static Vector2 D => new Vector2(body.transform.position.x, body.transform.position.z);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float most) { float t = Time.time + most; while (Time.time < t) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Press(Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static void Find() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); cam = Object.FindAnyObjectByType<Interactor>().cam; tool = Object.FindAnyObjectByType<DoubleTool>(); arm = tool.arm; home = tool.home; body = tool.body; door = Object.FindAnyObjectByType<SinkDoor>(); crank = Object.FindAnyObjectByType<HandCrank>(); lamp = Object.FindAnyObjectByType<CrankLamp>(); foreach (var l in Object.FindObjectsByType<HoldLever>()) if (l.name == "Lever_A") leverA = l; else if (l.name == "Lever_B") leverB = l; }
    static async Task<string> Play(System.Func<Task> what, float step = 0f, bool blind = true)
    {
        log = new StringBuilder(); bad = 0; Find(); ir.enabled = false; Time.captureDeltaTime = step; int seen = cam.cullingMask, sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate; if (step > 0f) { if (blind) cam.cullingMask = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        try { await what(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; QualitySettings.vSyncCount = sync; Application.targetFrameRate = cap; if (cam) cam.cullingMask = seen; Press(Vector2.zero); HoldKey.Simulate = false; DoubleTool.SimulateF = DoubleTool.SimulateQ = false; ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    static readonly FieldInfo Pitch = typeof(PlayerCameraController).GetField("pitch", F);
    static void Look(Vector3 at) { var look = pm.GetComponent<PlayerCameraController>(); var d = at - (pm.transform.position + Vector3.up * 1.62f); pm.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)); Pitch.SetValue(look, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
    static async Task Warp(float x, float y, Vector3 at) { Press(Vector2.zero); pm.Teleport(W(x, y), Quaternion.identity); await Secs(0.15f); Look(at); await Secs(0.15f); }
    static async Task<bool> To(float x, float y, float secs = 12f, float pace = 1f) { float t0 = Time.time; while (Time.time - t0 < secs) { var d = new Vector3(x - P.x, 0f, y - P.y); if (d.magnitude < 0.3f) { Press(Vector2.zero); return true; } pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0f, d.magnitude < 0.9f ? 0.35f : pace)); await Frame(); } Press(Vector2.zero); return false; }
    static async Task Tap() { DoubleTool.SimulateF = true; await Secs(0.08f); DoubleTool.SimulateF = false; await Secs(0.03f); }
    static async Task Back() { if (tool.Is == DoubleTool.Where.Out) tool.Call(); await Until(() => tool.Is == DoubleTool.Where.Back, 40f); await Secs(0.1f); }

    // ------------------------------------------------------------------ pictures
    public static string Shot(string file, float px, float py, float pz, float tx, float ty, float tz, float fov, int w, int h, float work)
    {
        var c = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.03f; c.farClipPlane = 60f; c.fieldOfView = fov; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.transform.position = W(px, py, pz); c.transform.LookAt(W(tx, ty, tz)); var a = c.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        Light l = null; if (work > 0f) { l = new GameObject("Work") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>(); l.type = LightType.Point; l.range = 12f; l.intensity = work; l.transform.position = c.transform.position + Vector3.up * 0.5f + c.transform.right * 0.6f; }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var t = new Texture2D(w, h, TextureFormat.RGB24, false); c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes(file, t.EncodeToJPG(90)); RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(c.gameObject); if (l) Object.DestroyImmediate(l.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); return "ok";
    }
    static async Task Late(System.Action shot) { bool done = false; UnityEngine.Events.UnityAction go = null; go = () => { if (done) return; done = true; Application.onBeforeRender -= go; shot(); }; Application.onBeforeRender += go; for (int i = 0; i < 4 && !done; i++) await Frame(); if (!done) { Application.onBeforeRender -= go; shot(); } }
    static void Snap(string dir, string n, Vector3 from, Vector3 at, float fov = 40f, float work = 3f, int w = 480, int h = 360) => Shot(dir + "/" + n + ".jpg", from.x, from.z, from.y, at.x, at.z, at.y, fov, w, h, work);

    /// The Double beside the lever, all its states, from the side.
    public static Task<string> Poses(string dir) => Play(async () =>
    {
        await Back(); await Warp(8.9f, 5.5f, leverA.FocusPoint); var side = Vector3.zero; void S(string n) { var c = body.transform.position; Snap(dir, n, c + new Vector3(-1.1f, 0.95f, 1.5f), c + new Vector3(0.15f, 0.55f, -0.05f), 44f); }
        DoubleTool.SimulateF = true; await Secs(0.2f); S("p1_down"); await Secs(0.4f); S("p2_watch"); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(0.7f); S("p3_shown"); await Secs(0.8f); HoldKey.Simulate = false; await Secs(0.5f); DoubleTool.SimulateF = false; await Secs(0.05f); log.AppendLine($"tape {arm.tape.length:0.00} s, {arm.tape.grasps.Count} grasps, first {arm.tape.grasps.FirstOrDefault()?.from:0.00}..{arm.tape.grasps.FirstOrDefault()?.to:0.00}; now {arm.Now}");
        await Warp(6.5f, 5.3f, leverA.FocusPoint); await Until(() => arm.Grasping, 5f); await Secs(0.35f); S("p4_works"); { var g = leverA.Grip.position; Snap(dir, "p5_grip", g + new Vector3(-0.45f, 0.22f, 0.40f), g, 34f, 2f); Snap(dir, "p6_grip", g + new Vector3(-0.30f, -0.18f, -0.42f), g, 34f, 2f); } await Until(() => !arm.Grasping, 5f); await Secs(0.25f); S("p7_lets"); Say(true, "pictures"); await Back();
    });
    /// The way home from the side, a picture every few frames.
    public static Task<string> Gait(string dir) => Play(async () =>
    {
        await Back(); await Warp(8.6f, 6.0f, W(9.6f, 6.0f, 0f)); await Tap(); await Secs(1.0f); await Warp(3.2f, 6.2f, W(8f, 6.1f, 0.4f)); tool.Call(); await Secs(1.0f); for (int i = 0; i < 12; i++) { var c = body.transform.position; Snap(dir, $"g{i:00}", c + new Vector3(-0.35f, 0.42f, -1.35f), c + new Vector3(-0.22f, 0.13f, 0f), 42f); await Secs(0.05f); }
        Say(await Until(() => tool.Is == DoubleTool.Where.Back, 20f), $"home, crawled {home.Crawled:0.0} m");
    }, 1f / 60f);

    // ------------------------------------------------------------------ the four points of the task, and what lies around them
    static async Task Hold(float secs) { HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(secs); HoldKey.Simulate = false; await Frame(); }
    /// Shows it something at the handle in front: pause, hold, pause, hold... in seconds.
    static async Task Teach(params float[] beats) { DoubleTool.SimulateF = true; for (int i = 0; i < beats.Length; i++) if (i % 2 == 0) await Secs(beats[i]); else await Hold(beats[i]); DoubleTool.SimulateF = false; await Frame(); await Frame(); }
    static Task AtLeverA() => Warp(8.95f, 5.6f, leverA.FocusPoint); static Task AtLeverB() => Warp(11.35f, 3.25f, leverB.FocusPoint); static Task AtCrank() => Warp(13.5f, 6.95f, crank.FocusPoint);

    /// Point 1 and 2: it repeats at once, with the same pauses, never misses, and goes on.
    public static Task<string> Exact() => Play(async () =>
    {
        await Back(); await AtLeverA(); var shown = new List<(float t, bool on)>(); float t0 = 0f; System.Action<Workable, bool> see = (w, on) => shown.Add((Time.time - t0, on)); Workable.Shown += see; var did = new List<(float t, bool on, bool real)>(); System.Action<bool, float, Workable> act = (on, r, w) => did.Add((Time.time, on, w)); arm.Did += act; t0 = Time.time; float end = 0f;
        try { await Teach(0.7f, 1.3f, 0.45f, 0.6f, 0.35f); end = Time.time; Workable.Shown -= see; await Warp(3f, 5.5f, leverA.FocusPoint); await Secs(arm.tape.length * 6f); } finally { Workable.Shown -= see; arm.Did -= act; }
        var g = arm.tape.grasps; Say(g.Count == 2, $"{g.Count} grasps kept of 2 shown, round {arm.tape.length:0.000} s"); log.AppendLine("     shown " + string.Join("  ", shown.Select(q => (q.on ? "takes " : "lets go ") + q.t.ToString("0.000")))); float worst = 0f; int rounds = 0; var a = did.Where(q => q.t > end - 0.05f).ToList(); float len = arm.tape.length, first = a.Count > 0 ? a[0].t - g[0].from : 0f;
        for (int i = 0; i + 3 < a.Count; i += 4, rounds++) for (int k = 0; k < 4; k++) { float want = first + rounds * len + (k < 2 ? (k == 0 ? g[0].from : g[0].to) : (k == 2 ? g[1].from : g[1].to)); worst = Mathf.Max(worst, Mathf.Abs(a[i + k].t - want)); }
        Say(rounds >= 5 && worst < 0.034f, $"{rounds} rounds, the largest difference to what was shown is {worst * 1000f:0} ms (a picture lasts 17 ms)"); Say(a.All(q => q.real), "every grasp hit the lever"); Say(a.Count > 0 && Mathf.Abs(first - end) < 0.06f, $"the first round began {(first - end) * 1000f:0} ms after F was let go"); Say(arm.Now == DoubleArm.State.Working, "still working"); Say(leverA.ByDouble || !arm.Grasping, "the lever is held by it"); await Back(); Say(!leverA.Worked, "called: the lever is free");
    }, 1f / 60f);
    /// Held from the first moment to the last: it never lets go, the door stays up.
    public static Task<string> Through() => Play(async () =>
    {
        await Back(); await AtLeverA(); DoubleTool.SimulateF = true; await Secs(0.1f); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(2.5f); DoubleTool.SimulateF = false; await Secs(0.1f); HoldKey.Simulate = false; Say(arm.tape.grasps.Count == 1, $"held {arm.tape.grasps[0].from:0.00} to {arm.tape.grasps[0].to:0.00} of {arm.tape.length:0.00} s"); await Until(() => door.Height > 2.1f, 6f); float low = 9f, t = Time.time + 8f; float walk = Time.time; await To(0.75f, 4.2f); await To(0.75f, 2.4f); await To(9f, 1.7f); walk = Time.time - walk; while (Time.time < t) { low = Mathf.Min(low, door.Height); await Frame(); } Say(low > 1.9f, $"the door never sank below {low:0.00} m while it worked"); await To(12f, 1.7f, 4f); Say(P.x > 10.6f, $"walked through the door, the way round took {walk:0.0} s"); float open = door.Height; tool.Call(); bool under = false, hole = false; float c0 = Time.time; await Until(() => { var h = body.Wrist; if (Mathf.Abs(h.x - 10.15f) < 0.2f) { under |= h.z < 3f; hole |= h.z > 6f; } return tool.Is == DoubleTool.Where.Back; }, 30f); Say(tool.Is == DoubleTool.Where.Back, $"called from the other side with the door at {open:0.00} m: home in {Time.time - c0:0.0} s, {(under ? "under the door" : hole ? "through the hole" : "?")}, {home.Jumps} jumps");
    }, 1f / 60f);
    /// The crank gives light next door for as long as it turns.
    public static Task<string> Light() => Play(async () =>
    {
        await Back(); Say(lamp.Lit <= 0f, "the lamp in C is dark at first"); await AtCrank(); await Teach(0.3f, 3f, 0.05f); await Secs(2f); await To(15.5f, 5.9f); await To(20f, 5.0f); float least = 1f, sum = 0f; int n = 0; float t = Time.time + 7f; while (Time.time < t) { least = Mathf.Min(least, lamp.Lit); sum += lamp.Lit; n++; await Frame(); } Say(sum / n > 0.7f, $"in C for 7 s: light {sum / n:0.00} on average, {least:0.00} at least"); tool.Call(); await Secs(2.2f); Say(lamp.Lit <= 0.02f, $"two seconds after the call: {lamp.Lit:0.00}"); await Until(() => tool.Is == DoubleTool.Where.Back, 30f); Say(tool.Is == DoubleTool.Where.Back, "home");
    }, 1f / 60f);
    /// Point 3 and 4: from every place to every place, door shut. Then out of B again without it.
    public static Task<string> Everywhere() => Play(async () =>
    {
        var at = new (string n, float x, float y)[] { ("A lever", 8.95f, 5.6f), ("A door", 8.6f, 1.7f), ("B crank", 13.5f, 6.95f), ("B lever", 11.35f, 3.25f), ("C far end", 22.2f, 6.6f) }; float longest = 0f; int bad0 = 0, all = 0; string s = "";
        foreach (var d in at) foreach (var p in at) { await Back(); await Until(() => door.Height <= 0f, 8f); await Warp(d.x, d.y, W(d.x + 1f, d.y, 0.3f)); await Tap(); await Secs(0.5f); if (tool.Is != DoubleTool.Where.Out) { bad0++; s += $" [{d.n}: not set down]"; continue; } await Warp(p.x, p.y, W(p.x - 1f, p.y + 0.4f, 1.4f)); float t = Time.time; tool.Call(); await Until(() => tool.Is == DoubleTool.Where.Back, 40f); all++; t = Time.time - t; longest = Mathf.Max(longest, t); if (tool.Is != DoubleTool.Where.Back) { bad0++; s += $" [{d.n} to {p.n}: lies at {D:F1}, stuck {home.Stuck}]"; } if (home.Jumps > 0) s += $" [{d.n} to {p.n}: {home.Jumps} jumps]"; }
        Say(bad0 == 0, $"{all} ways, door shut: all home, the longest took {longest:0.0} s{s}");
    }, 1f / 40f);
    public static Task<string> Locked() => Play(async () =>
    {
        await Back(); await AtLeverA(); await Tap(); await Secs(1f); foreach (var (n, x, y) in new[] { ("B", 14f, 4f), ("C", 21f, 4f) }) { await Until(() => door.Height <= 0f, 8f); await Warp(x, y, leverB.FocusPoint); if (x > 16f) { await To(17.2f, 5.85f); await To(15.6f, 5.85f); await To(14.4f, 4f); } await To(11.5f, 3.15f); Look(leverB.FocusPoint); await Secs(0.1f); await Hold(2.8f); float h = door.Height; await To(11.2f, 1.75f, 3f); await To(8.8f, 1.7f, 3f); Say(P.x < 9.6f, $"out of {n} alone while the Double stands in A: door was {h:0.00} m, now at {P:F1}"); } await Back();
    }, 1f / 60f);
    /// Never onto the player, never onto the Double.
    public static Task<string> Under() => Play(async () =>
    {
        await Back(); door.height.Set(2.15f); await Warp(10.15f, 1.7f, W(14f, 1.7f, 1.5f)); await Secs(7f); Say(door.Height > 1.85f && pm.IsGrounded, $"7 s under it: it waits at {door.Height:0.00} m"); await To(12f, 1.7f); await Secs(6f); Say(door.Height <= 0f, "walked away: it is shut"); door.height.Set(2.15f); await Warp(8.9f, 1.7f, W(12f, 1.7f, 0f)); await Tap(); await Secs(0.6f); var where = D; await Warp(12.8f, 1.7f, W(9f, 1.7f, 0.2f)); float gap = 9f; door.height.Set(0.62f); tool.Call(); await Until(() => { if (body.Out && door.Covers(body.transform.position, 0.1f)) gap = Mathf.Min(gap, door.Height); return tool.Is == DoubleTool.Where.Back; }, 25f); Say(tool.Is == DoubleTool.Where.Back, $"called through the closing door from {where:F1}: home; the lowest the door came while it lay below it: {(gap > 5f ? "it took the hole" : gap.ToString("0.00") + " m")}");
    }, 1f / 60f);
    /// Every way shut, the hole too: it goes on where nobody sees it.
    public static Task<string> NoWay() => Play(async () =>
    {
        var plug = new GameObject("TestPlug").AddComponent<BoxCollider>(); plug.transform.position = W(10.15f, 7.13f, 0.16f); plug.size = new Vector3(0.3f, 0.3f, 0.34f); Vector3 seen = Vector3.zero; bool wasSeen = false; try { tool.map.Measure(); await Back(); await Until(() => door.Height <= 0f, 8f); await Warp(8.6f, 6f, W(9.6f, 6f, 0f)); await Tap(); await Secs(1f); foreach (var (x, y, tx, ty) in new[] { (13f, 4f, 16f, 5f), (21f, 4f, 24f, 4f) }) { if (tool.Is == DoubleTool.Where.Back) { await Warp(8.6f, 6f, W(9.6f, 6f, 0f)); await Tap(); await Secs(1f); } await Warp(x, y, W(tx, ty, 1.2f)); tool.Call(); int j = 0; wasSeen = false; float t = Time.time; await Until(() => { if (home.Jumps > j) { j = home.Jumps; seen = home.JumpedTo; wasSeen |= home.Visible(seen); } return tool.Is == DoubleTool.Where.Back; }, 40f); Say(tool.Is == DoubleTool.Where.Back && j == 1 && !wasSeen, $"no way to ({x}, {y}): home in {Time.time - t:0.0} s, {j} jump to ({seen.x:0.0}, {seen.z:0.0}), {(wasSeen ? "SEEN" : "not in view")}, {Vector3.Distance(seen, pm.transform.position):0.0} m from the player"); } } finally { Object.DestroyImmediate(plug.gameObject); tool.map.Measure(); }
    }, 1f / 60f);
    /// Eight seconds at most; nothing shown keeps the old recording; too far away; the same recording at another lever; a lever's recording at the crank.
    public static Task<string> Rules() => Play(async () =>
    {
        await Back(); await AtLeverA(); int ticks = tool.voice.Ticks; DoubleTool.SimulateF = true; await Secs(0.6f); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(9.2f); Say(!tool.Showing && arm.Now == DoubleArm.State.Working && Mathf.Abs(arm.tape.length - 8f) < 0.03f, $"F held for 9.8 s: the recording ended by itself at {arm.tape.length:0.00} s and it works"); Say(tool.voice.Ticks - ticks == 8, $"{tool.voice.Ticks - ticks} ticks"); HoldKey.Simulate = false; DoubleTool.SimulateF = false; await Secs(0.1f); Say(arm.Now == DoubleArm.State.Working, "letting go of F afterwards does not call it");
        var old = arm.tape; DoubleTool.SimulateF = true; await Secs(1.5f); DoubleTool.SimulateF = false; await Secs(0.1f); Say(arm.tape == old && arm.Now == DoubleArm.State.Working, $"nothing shown: it goes on with the old one ({DoubleHud.Last})");
        await Teach(0.4f, 1.2f, 0.4f); Say(arm.tape != old && arm.tape.length < 3f, "shown again: the new one replaces it"); await Tap(); Say(tool.Is == DoubleTool.Where.Coming, "a tap calls it"); await Until(() => tool.Is == DoubleTool.Where.Back, 20f); bool real = false, air = false; System.Action<bool, float, Workable> act = (on, r, w) => { if (on) { real |= w; air |= !w; } }; arm.Did += act; try { await AtLeverB(); await Tap(); await Secs(4f); Say(real && !air && door.Height > 0.2f, $"set down at the other lever: it works that one, door at {door.Height:0.00} m"); await Back(); real = air = false; await AtCrank(); await Tap(); await Secs(4f); Say(air && !real && lamp.Lit <= 0f, "set down at the crank with a lever's recording: it grasps at air, the lamp stays dark"); } finally { arm.Did -= act; }
        await Back(); await Warp(13.5f, 6.3f, W(13.5f, 5f, 0f)); await Tap(); await Secs(0.8f); old = arm.tape; await Warp(13.5f, 7.0f, crank.FocusPoint); DoubleTool.SimulateF = true; await Secs(0.4f); await Hold(1f); DoubleTool.SimulateF = false; await Secs(0.1f); Say(tool.Near && arm.tape == old && !arm.Reaches(crank.Rest), $"stands {Vector2.Distance(D, new Vector2(13.6f, 8f)):0.0} m from the crank: that is not learned (\"{DoubleHud.Last}\")"); await Back();
    }, 1f / 60f);
    /// From where, in front of a handle, does setting down work, and does it then stand so that it reaches?
    public static Task<string> Placing() => Play(async () =>
    {
        await Back(); foreach (var (w, ox, oy) in new[] { ((Workable)leverA, -1f, 0f), (leverB, 1f, 0f), (crank, 0f, -1f) }) { int ok = 0, all = 0; string s = ""; foreach (float d in new[] { 0.65f, 0.9f, 1.3f, 1.8f }) foreach (float k in new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f }) { float x = w.Rest.x + ox * d + oy * k, y = w.Rest.z + oy * d + ox * k; await Warp(x, y, w.FocusPoint); await Frame(); all++; if (tool.Spot(out var p, out _) && arm.Reaches(p, w.Rest)) ok++; else s += $" ({d},{k})"; } Say(ok == all, $"{w.name}: {ok} of {all} places in front of it work{s}"); }
    }, 1f / 60f);
    static void Run(bool on, bool slide = false) { foreach (var (n, v) in new[] { ("RunHeld", on), ("SlideHeld", slide), ("CrouchHeld", slide) }) typeof(PlayerInputReader).GetField($"<{n}>k__BackingField", F).SetValue(ir, v); }
    /// Can the player beat the door alone? Pull, let go, run the way round as fast as possible, slide under it.
    public static Task<string> Dash() => Play(async () =>
    {
        await Back(); await Until(() => door.Height <= 0f, 8f); await AtLeverA(); await Hold(3.2f); float h = door.Height, t = Time.time, fast = 0f; Run(true); async Task Go(float x, float y, float near, bool slide) { float t0 = Time.time; while (Time.time - t0 < 4f) { var d = new Vector3(x - P.x, 0f, y - P.y); if (d.magnitude < near) return; pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0f, 1f)); Run(true, slide && d.magnitude < 3.2f); fast = Mathf.Max(fast, pm.HorizontalSpeed); await Frame(); } }
        await Go(1.0f, 4.3f, 0.7f, false); await Go(0.95f, 2.7f, 0.6f, false); await Go(9.75f, 1.7f, 0.3f, true); float gap = door.Height; t = Time.time - t; await Go(12f, 1.7f, 0.4f, true); await Secs(0.3f); Run(false); Press(Vector2.zero); Say(P.x < 10f, $"door at {h:0.00} m when let go; run at up to {fast:0.0} m/s and slide: at the door after {t:0.0} s, {gap:0.00} m open; {(P.x > 10f ? "THROUGH without the Double" : "not through")}"); await Secs(0.5f);
    }, 1f / 60f);
    /// The real keys, on a second, made-up keyboard: F and E as a finger presses them. Pressed inside the input system's own update, as the driver does it; no test switch is used.
    public static Task<string> Keys() => Play(async () =>
    {
        await Back(); await AtLeverA(); var k = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("TestKeys"); var now = new UnityEngine.InputSystem.Key[0]; const UnityEngine.InputSystem.Key f = UnityEngine.InputSystem.Key.F, e = UnityEngine.InputSystem.Key.E;
        void Press2() { k.MakeCurrent(); UnityEngine.InputSystem.LowLevel.InputState.Change(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(now), UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType); } async Task For(float secs, params UnityEngine.InputSystem.Key[] q) { now = q; await Secs(secs); }
        UnityEngine.InputSystem.InputSystem.onAfterUpdate += Press2; try
        {
            var old = arm.tape; await For(0.7f, f); Say(tool.Showing, "F held: it watches"); int held = 0, of = 0; now = new[] { f, e }; float t = Time.time + 1.2f; while (Time.time < t) { await Frame(); of++; if (leverA.ByPlayer) held++; } Say(held > of * 0.9f, $"E held as well: the player has the lever in {held} of {of} pictures"); await For(0.4f, f); Say(!leverA.ByPlayer, "E let go: the lever is free"); await For(0.3f); Say(arm.Now == DoubleArm.State.Working && arm.tape != old && arm.tape.grasps.Count == 1, $"F let go: it repeats a new recording, {arm.tape.length:0.00} s with one grasp of {(arm.tape.grasps.Count > 0 ? arm.tape.grasps[0].to - arm.tape.grasps[0].from : 0f):0.00} s"); await For(3f); Say(arm.Now == DoubleArm.State.Working, "no key: it goes on"); await For(0.1f, f); await For(0.1f); Say(tool.Is == DoubleTool.Where.Coming, "F tapped: it comes");
        } finally { UnityEngine.InputSystem.InputSystem.onAfterUpdate -= Press2; UnityEngine.InputSystem.InputSystem.RemoveDevice(k); }
    });
    /// What the player sees, at the player's own light. Writes pictures.
    public static Task<string> Eyes(string dir) => Play(async () =>
    {
        void S(string n) { var c = cam.transform; Shot(dir + "/" + n + ".jpg", c.position.x, c.position.z, c.position.y, (c.position + c.forward).x, (c.position + c.forward).z, (c.position + c.forward).y, 74f, 960, 540, 0f); }
        await Back(); await Warp(3.4f, 5.3f, W(10f, 5.0f, 1.2f)); S("e01_start"); await Warp(8.7f, 5.2f, leverA.FocusPoint + Vector3.down * 0.25f); DoubleTool.SimulateF = true; await Secs(0.22f); S("e02_setdown"); await Secs(0.7f); S("e03_watches"); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(1.4f); S("e04_shown"); DoubleTool.SimulateF = false; await Secs(0.1f); HoldKey.Simulate = false; await Until(() => arm.Grasping && door.Height > 1.8f, 12f); await Warp(6.6f, 1.7f, W(10f, 3.8f, 0.9f)); S("e05_through_fence"); await Warp(12.6f, 2.0f, W(10f, 2.0f, 0.5f)); await Until(() => door.Height > 1.9f, 8f); tool.Call(); for (int i = 0; i < 7; i++) { await Secs(0.55f); if (tool.Is == DoubleTool.Where.Coming) { Look(body.Wrist); await Frame(); await Frame(); S($"e06_comes_{i}"); } }
        await Back(); await Until(() => door.Height <= 0f, 8f); await Warp(8.6f, 6.4f, W(9.6f, 6.4f, 0f)); await Tap(); await Secs(0.9f); await Warp(12.6f, 6.0f, W(10.3f, 7.1f, 0.2f)); tool.Call(); await Until(() => body.Wrist.x > 10.22f, 8f); S("e07_hole_1"); await Secs(0.45f); S("e07_hole_2"); await Secs(0.6f); S("e07_hole_3"); await Back(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Secs(2f); S("e08_crank"); await Warp(17.3f, 5.6f, W(21f, 3f, 1.1f)); await Secs(0.5f); S("e09_light_in_C"); await Warp(15.2f, 5.9f, crank.FocusPoint); S("e10_from_doorway"); await Back();
    }, 1f / 60f, false);

    // ------------------------------------------------------------------ overdrive
    static DoubleHeat heat => arm.heat; static SurgeWheel wheel => Object.FindAnyObjectByType<SurgeWheel>(); static SurgeGate gate => Object.FindAnyObjectByType<SurgeGate>(); static SurgeLamp[] Hall => Object.FindObjectsByType<SurgeLamp>().OrderBy(l => l.transform.position.x).ToArray();
    static async Task Cold() { DoubleTool.SimulateQ = false; if (tool.Is == DoubleTool.Where.Out) { heat.Set(0f); await Until(() => !heat.Seized, 1f); } await Back(); heat.Set(0f); wheel.Set(0f); await Until(() => gate.Height <= 0f && crank.Speed <= 0f, 12f); }
    /// Pictures of overdrive, through the player's eyes and from the side.
    public static Task<string> OverEyes(string dir) => Play(async () =>
    {
        void S(string n, float fov = 74f) { var c = cam.transform; Shot(dir + "/" + n + ".jpg", c.position.x, c.position.z, c.position.y, (c.position + c.forward).x, (c.position + c.forward).z, (c.position + c.forward).y, fov, 960, 540, 0f); }
        await Cold(); await Warp(21.0f, 6.45f, W(30f, 6.5f, 1.7f)); S("o01_gate_dark"); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Secs(1.5f); await Warp(12.55f, 6.55f, crank.FocusPoint); S("o02_cold"); DoubleTool.SimulateQ = true; foreach (var (t, n) in new[] { (1.1f, "o03_1s"), (1.6f, "o04_3s"), (1.9f, "o05_5s") }) { await Secs(t); await Late(() => S(n)); log.AppendLine($"{n}: heat {heat.Heat:0.00} rate {heat.Rate:0.0} crank {crank.Speed:0.0} wheel {wheel.Spin:0.00} fire {body.GetComponent<DoubleGlow>().Fire:0.0} streak {body.GetComponent<DoubleGlow>().Streak:0.00} m"); }
        await Late(() => { var m = crank.transform.position; Snap(dir, "o06_side", m + new Vector3(-1.5f, 0.15f, -0.9f), m + new Vector3(0f, -0.25f, -0.35f), 46f, 0f, 960, 540); Snap(dir, "o07_near", m + new Vector3(-0.55f, 0.30f, -0.75f), m + new Vector3(0f, -0.05f, -0.15f), 40f, 0f, 960, 540); });
        await Until(() => heat.Seized, 4f); await Secs(0.05f); S("o08_seizes"); await Secs(0.9f); S("o09_lies"); DoubleTool.SimulateQ = false; Say(true, "pictures"); await Cold();
    }, 1f / 60f, false);
    /// The hall as the player sees it from the gate, and from inside.
    public static Task<string> HallEyes(string dir) => Play(async () =>
    {
        void S(string n) { var c = cam.transform; Shot(dir + "/" + n + ".jpg", c.position.x, c.position.z, c.position.y, (c.position + c.forward).x, (c.position + c.forward).z, (c.position + c.forward).y, 74f, 960, 540, 0f); }
        await Cold(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Secs(1f); await Warp(20.6f, 6.3f, W(24f, 5.6f, 1.55f)); await Secs(1f); S("h01_slow_crank"); DoubleTool.SimulateQ = true; float t0 = Time.time; for (int i = 0; i < 6; i++) { await Secs(i == 0 ? 1.6f : 0.75f); S($"h02_wakes_{i}"); log.AppendLine($"{Time.time - t0:0.0} s: wheel {wheel.Spin:0.00}, gate {gate.Height:0.00} m, lamps {string.Join(" ", Hall.Select(l => l.Lit.ToString("0.0")))}, heat {heat.Heat:0.00}"); } DoubleTool.SimulateQ = false;
        await Warp(26.2f, 6.5f, W(40f, 6.5f, 1.7f)); await Secs(0.2f); S("h03_inside"); await Warp(38f, 8.6f, W(47f, 3.5f, 1.8f)); S("h04_middle"); await Warp(44f, 6.5f, W(24f, 6.6f, 1.6f)); S("h05_back"); await Until(() => wheel.Spin < 0.3f, 25f); S("h06_running_down"); Say(true, "pictures"); await Warp(21f, 6f, W(24f, 6f, 1f)); await Cold();
    }, 1f / 60f, false);
    /// Does the hand stay on the handle, however fast it goes round?
    public static Task<string> OnHandle() => Play(async () =>
    {
        await Cold(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Secs(1.2f); foreach (bool q in new[] { false, true }) { DoubleTool.SimulateQ = q; await Secs(q ? 1.8f : 0.5f); float worst = 0f, sum = 0f; int n = 0, off = 0, frames = 0; float t = Time.time + 1.6f; while (Time.time < t) { bool held = arm.Held; await Late(() => { frames++; if (!arm.Held || !held) { off++; return; } var tip = (body.TipOf(0) + body.TipOf(1) + body.TipOf(2) + body.fingers[1].position + body.fingers[4].position + body.fingers[7].position) / 6f; float d = Vector3.Distance(tip, crank.Grip.position); worst = Mathf.Max(worst, d); sum += d; n++; }); } Say(worst < 0.09f, $"{(q ? "overdrive" : "own pace")}: middle of the fingers {sum / Mathf.Max(1, n) * 100f:0.0} cm from the handle on average, {worst * 100f:0.0} cm at most, in {n} pictures; free hand in {off} of {frames}"); } DoubleTool.SimulateQ = false; await Cold();
    }, 1f / 60f);
    /// Overdrive: what it does, when it seizes, what happens then, and that it loses nothing it knew.
    public static Task<string> Over() => Play(async () =>
    {
        await Cold(); await AtCrank(); float t; if (arm.tape.Empty) { await Tap(); await Secs(1f); DoubleTool.SimulateQ = true; await Secs(1f); Say(heat.Heat <= 0f && heat.Drive <= 0f, $"it knows nothing: Q does nothing (\"{DoubleHud.Last}\")"); DoubleTool.SimulateQ = false; await Cold(); await AtCrank(); }
        await Teach(0.4f, 1.4f, 0.3f); var tape = arm.tape; await Secs(1f); int r0 = arm.Rounds; float a0 = arm.Round; t = Time.time; await Secs(4f); float slow = (arm.Rounds - r0 + (arm.Round - a0) / tape.length) * tape.length / (Time.time - t); var order = new List<bool>(); bool real = true; System.Action<bool, float, Workable> act = (on, r, w) => { order.Add(on); real &= w; }; arm.Did += act;
        try { DoubleTool.SimulateQ = true; t = Time.time; float warned = -1f; await Until(() => heat.Rate >= heat.most - 0.01f, 3f); float full = Time.time - t; r0 = arm.Rounds; a0 = arm.Round; float t1 = Time.time; await Secs(3f); float quick = (arm.Rounds - r0 + (arm.Round - a0) / tape.length) * tape.length / (Time.time - t1); Say(Mathf.Abs(slow - 1f) < 0.02f && Mathf.Abs(quick - 5f) < 0.1f, $"its own pace {slow:0.00}, in overdrive {quick:0.00} times as fast, after {full:0.0} s"); bool turns = true; for (int i = 1; i < order.Count; i++) turns &= order[i] != order[i - 1]; Say(turns && real && order.Count > 8, $"{order.Count} times takes and lets go, always in turn, always the crank"); await Until(() => { if (heat.Warning && warned < 0f) warned = Time.time - t; return heat.Seized; }, 9f); float burnt = Time.time - t; Say(heat.Seized && burnt - warned > 1.2f, $"Q held on: warning after {warned:0.0} s, seized after {burnt:0.0} s"); } finally { arm.Did -= act; }
        t = Time.time; await Secs(0.6f); Say(!arm.Held && !crank.ByDouble && body.Wrist.y < 0.2f, $"it has let go, the hand lies on the floor ({body.Wrist.y:0.00} m)"); await Secs(1.2f); Say(heat.Drive <= 0f && arm.Now == DoubleArm.State.Seized, "Q does nothing now"); DoubleTool.SimulateQ = false; DoubleTool.SimulateF = true; await Secs(0.5f); DoubleTool.SimulateF = false; await Secs(0.1f); Say(arm.Now == DoubleArm.State.Seized && arm.tape == tape && !tool.Showing, $"F held: it learns nothing (\"{DoubleHud.Last}\"), the recording is still there"); await Until(() => !heat.Seized, 14f); float down = Time.time - t; await Secs(1.5f); Say(arm.Now == DoubleArm.State.Working && arm.tape == tape && crank.Turned > 0f && down < 9.5f, $"after {down:0.0} s it goes on with the same recording by itself");
        DoubleTool.SimulateQ = true; await Until(() => heat.Seized, 9f); DoubleTool.SimulateQ = false; await Secs(0.3f); await Tap(); Say(tool.Is == DoubleTool.Where.Out, $"called while seized: \"{DoubleHud.Last}\""); t = Time.time; await Until(() => tool.Is == DoubleTool.Where.Back, 20f); Say(tool.Is == DoubleTool.Where.Back, $"it came by itself, {Time.time - t:0.0} s after the call");
        await Cold(); await AtCrank(); await Tap(); await Secs(1f); DoubleTool.SimulateQ = true; await Secs(4.5f); DoubleTool.SimulateQ = false; float hot = heat.Heat; await Secs(0.2f); tool.Call(); t = Time.time; bool rested = false; await Until(() => { rested |= home.Resting; return tool.Is == DoubleTool.Where.Back; }, 20f); Say(rested && tool.Is == DoubleTool.Where.Back && heat.Heat <= heat.ready + 0.01f, $"called at heat {hot:0.00}: it came, waited beside the player, and was on the back after {Time.time - t:0.0} s"); await Secs(9f); Say(heat.Heat <= 0f, "and cools down completely"); await Cold();
    }, 1f / 60f);
    /// A person at the crank, or the Double at its own pace, cannot wake the hall. Overdrive can.
    public static Task<string> Alone() => Play(async () =>
    {
        await Cold(); await AtCrank(); float most = 0f; await Hold(8f); most = wheel.Spin; Say(most <= 0f && gate.Height <= 0f, $"8 s of cranking by hand: wheel {most:0.00}, gate {gate.Height:0.00} m"); await Teach(0.2f, 2f, 0.05f); await Secs(20f); Say(wheel.Spin <= 0f && gate.Height <= 0f && Hall.All(l => l.Lit <= 0f), $"20 s of the Double at its own pace: wheel {wheel.Spin:0.00} (creeps with {wheel.Current:0.000}), gate shut, no lamp burns, light in C {lamp.Lit:0.00}"); await Cold();
    }, 1f / 40f);
    /// The way it is meant: show, walk to the gate, overdrive from there, let go in time, in, to the far end, and out again.
    public static Task<string> Wake() => Play(async () =>
    {
        await Cold(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await To(15.5f, 5.9f); await To(17.6f, 5.9f); await To(20f, 6.6f); await To(22.8f, 6.5f); Say(P.x > 22.4f, "walked from the crank to the gate"); DoubleTool.SimulateQ = true; float t = Time.time; await Until(() => gate.Height > 1.7f, 8f); float open = Time.time - t; await Until(() => wheel.Spin >= 1f, 3f); DoubleTool.SimulateQ = false; Say(!heat.Seized && gate.Height > 1.7f, $"gate open to walk through after {open:0.0} s, wheel full after {Time.time - t:0.0} s, heat {heat.Heat:0.00}: not seized"); int lit = Hall.Count(l => l.Lit > 0.5f); Say(lit == 6, $"{lit} of 6 lamps burn"); t = Time.time; await To(26f, 6.5f); await To(48f, 6.5f, 12f); float there = Time.time - t; await To(26f, 6.5f, 12f); await To(22.6f, 6.5f, 5f); Say(P.x < 23.4f, $"at the far end after {there:0.0} s, out again after {Time.time - t:0.0} s, gate at {gate.Height:0.00} m, {Hall.Count(l => l.Lit > 0.3f)} lamps still burn"); var outs = new List<string>(); int before = Hall.Count(l => l.Burning); t = Time.time; await Until(() => { int k = Hall.Count(l => l.Burning); if (k < before) { before = k; outs.Add($"{27.35f + k * 4.1f:0}"); } return wheel.Spin <= 0f && gate.Height <= 0f; }, 40f); Say(gate.Height <= 0f, $"wheel empty and gate shut after {Time.time - t:0.0} s more; lamps went out at x = {string.Join(", ", outs)}"); await Cold();
    }, 1f / 60f);
    /// Nobody is shut in: the lamps out, the gate down, the Double far away. And the Double comes under the bars.
    public static Task<string> ShutIn() => Play(async () =>
    {
        await Cold(); await AtCrank(); await Tap(); await Secs(1f); await Warp(27f, 7.5f, gate.lever.FocusPoint); Say(gate.Height <= 0f, "inside, gate shut"); tool.Call(); float t = Time.time; await Until(() => tool.Is == DoubleTool.Where.Back, 40f); Say(tool.Is == DoubleTool.Where.Back && home.Jumps == 0, $"the Double comes under the bars from the crank in {Time.time - t:0.0} s"); await To(25.6f, 7.9f); Look(gate.lever.FocusPoint); await Secs(0.1f); await Hold(2.9f); float h = gate.Height; await To(25.0f, 6.6f, 3f); await To(22.8f, 6.5f, 3f); Say(P.x < 23.5f, $"lever pulled, gate at {h:0.00} m: out, now at {P:F1}"); gate.height.Set(2.2f); await Warp(24.2f, 6.5f, W(28f, 6.5f, 1.5f)); await Secs(6f); Say(gate.Height > 1.6f && pm.IsGrounded, $"6 s under it: it waits at {gate.Height:0.00} m"); await To(22f, 6.5f); await Secs(5f); Say(gate.Height <= 0f, "walked away: it is shut"); await Cold();
    }, 1f / 60f);
    /// Flashing: how much of the picture gets brighter and darker again more than three times in any second (WCAG and XAG 118: a change of a tenth, darker part below 0.8; a quarter of the picture is the limit).
    public static Task<string> Flash() => Play(async () =>
    {
        await Cold(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Secs(1f); const int w = 64, h = 36; foreach (var (n, x, y, at, stay) in new[] { ("in front of the hand", 13.3f, 6.2f, crank.FocusPoint, true), ("from the doorway", 15.6f, 5.6f, crank.FocusPoint, true), ("at the gate", 21.6f, 6.3f, W(30f, 6.4f, 1.7f), false) })
        {
            DoubleTool.SimulateQ = false; heat.Set(0f); await Until(() => !heat.Seized, 1f); wheel.Set(0f); await Until(() => heat.Drive <= 0f && gate.Height <= 0f, 8f); await Warp(x, y, at); await Secs(1.2f); var c = new GameObject("EyeCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); c.enabled = false; c.CopyFrom(cam); c.cullingMask = ~0; c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation); var a = c.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; var rt = new RenderTexture(w * 4, h * 4, 24, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = true }; var small = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32); var tex = new Texture2D(w, h, TextureFormat.RGB24, false); c.targetTexture = rt; var film = new List<float[]>(); DoubleTool.SimulateQ = true; float end = Time.time + 8.4f; int k = 0;
            try { while (Time.time < end) { await Late(() => { c.Render(); UnityEngine.Graphics.Blit(rt, small); RenderTexture.active = small; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null; var q = tex.GetPixels(); var v = new float[w * h]; for (int i = 0; i < v.Length; i++) { var l = q[i].linear; v[i] = 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b; } film.Add(v); }); k++; } } finally { DoubleTool.SimulateQ = false; Object.DestroyImmediate(c.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(small); Object.DestroyImmediate(tex); }
            int per = 30; float worst = 0f; var many = new int[film.Count]; for (int i = 0; i < w * h; i++) { float lo = film[0][i], hi = lo; int dir = 0; var turns = new List<int>(); for (int f = 1; f < film.Count; f++) { float v = film[f][i]; if (dir >= 0) { hi = Mathf.Max(hi, v); if (hi - v >= 0.1f && v < 0.8f) { if (dir > 0) turns.Add(f); else turns.Add(f); dir = -1; lo = v; } } if (dir <= 0) { lo = Mathf.Min(lo, v); if (v - lo >= 0.1f && lo < 0.8f) { turns.Add(f); dir = 1; hi = v; } } } for (int f = 0; f < film.Count; f++) if (turns.Count(q => q > f - per && q <= f) > 6) many[f]++; } foreach (int m in many) worst = Mathf.Max(worst, m / (float)(w * h)); Say(worst < 0.25f, $"{n}: at most {worst * 100f:0.0} % of the picture flashes more than three times in a second ({film.Count} pictures)");
        }
        await Cold();
    }, 1f / 30f, false);
    /// Overdrive with the real key Q, on a made-up keyboard, from the next room.
    public static Task<string> KeyQ() => Play(async () =>
    {
        await Cold(); await AtCrank(); await Teach(0.2f, 1.5f, 0.1f); await Warp(20f, 5f, W(24f, 6f, 1.5f)); var k = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("TestKeys"); var now = new UnityEngine.InputSystem.Key[0]; void Press2() { k.MakeCurrent(); UnityEngine.InputSystem.LowLevel.InputState.Change(k, new UnityEngine.InputSystem.LowLevel.KeyboardState(now), UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType); }
        UnityEngine.InputSystem.InputSystem.onAfterUpdate += Press2; try { now = new[] { UnityEngine.InputSystem.Key.Q }; await Secs(2f); float rate = heat.Rate, lit = lamp.Surge; now = new UnityEngine.InputSystem.Key[0]; await Secs(1f); Say(rate > 4.9f && lit > 0.8f && heat.Rate < 1.01f && arm.Now == DoubleArm.State.Working, $"Q held in the next room: {rate:0.0} times as fast, lamp C flares ({lit:0.00}); let go: {heat.Rate:0.0}, it goes on working"); } finally { UnityEngine.InputSystem.InputSystem.onAfterUpdate -= Press2; UnityEngine.InputSystem.InputSystem.RemoveDevice(k); } await Cold();
    });
    /// Puts the player in front of the racing hand and leaves it like that for a few seconds, for a picture of the real screen.
    public static Task<string> Pose(float x, float y, float secs, bool gateView) => Play(async () => { await Cold(); await AtCrank(); await Teach(0.2f, 2f, 0.05f); await Warp(x, y, gateView ? W(30f, 6.4f, 1.8f) : crank.FocusPoint); DoubleTool.SimulateQ = true; await Secs(secs); Time.timeScale = 0f; Say(true, "stands still"); });
}
