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
using Vanth.Facility;
using Vanth.Health;
using Vanth.TheDouble;

/// The Plant, played the way a player does it: walk, look, hold the key, show it to the arm, go somewhere else. Places are plan metres (x, y, height). Nothing is teleported in Whole().
public static class PlantTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Camera cam; static PlantStage st; static DoubleTool tool; static DoubleArm arm; static PlantEvents ev; static PlantLift lift; static StringBuilder log; static int bad; static List<string> did;
    static Vector3 W(float x, float y, float z = 0.02f) => new Vector3(x, z, y); static Vector3 P3 => pm.SimulatedPosition; static Vector2 P => new Vector2(P3.x, P3.z);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float most) { float t = Time.time + most; while (Time.time < t) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + $"[{Time.time - t00:0}s] " + s); File.WriteAllText("Temp/plant_test.txt", log.ToString()); } static float t00;
    static void Press(Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static void Find() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); cam = Object.FindAnyObjectByType<Interactor>().cam; st = Object.FindAnyObjectByType<PlantStage>(); tool = st.tool; arm = tool.arm; ev = st.GetComponent<PlantEvents>(); lift = st.GetComponent<PlantLift>(); }
    static readonly FieldInfo Pitch = typeof(PlayerCameraController).GetField("pitch", F);
    static void Look(Vector3 at) { var look = pm.GetComponent<PlayerCameraController>(); var d = at - (pm.transform.position + Vector3.up * 1.62f); pm.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)); Pitch.SetValue(look, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
    static async Task<string> Play(System.Func<Task> what, float step, bool blind)
    {
        log = new StringBuilder(); bad = 0; Find(); t00 = Time.time; lift.stay = true; ir.enabled = false; Time.captureDeltaTime = step; int seen = cam.cullingMask, sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate; if (step > 0f) { if (blind) cam.cullingMask = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        try { await what(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; QualitySettings.vSyncCount = sync; Application.targetFrameRate = cap; if (cam) cam.cullingMask = seen; Press(Vector2.zero); HoldKey.Simulate = false; DoubleTool.SimulateF = DoubleTool.SimulateQ = false; ir.enabled = true; }
        string end = (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log; File.WriteAllText("Temp/plant_test.txt", end + "\nEND"); return end;
    }
    static async Task<bool> To(float x, float y, float secs = 14f, float near = 0.28f) { float t0 = Time.time; while (Time.time - t0 < secs) { var d = new Vector3(x - P.x, 0f, y - P.y); if (d.magnitude < near) { Press(Vector2.zero); return true; } var k = pm.GetComponent<PlayerCameraController>(); pm.transform.rotation = Quaternion.LookRotation(d); Pitch.SetValue(k, 6f); Press(new Vector2(0f, d.magnitude < 0.8f ? 0.4f : 1f)); await Frame(); } Press(Vector2.zero); return false; }
    /// "x y|x y|..." on foot; says where it got stuck.
    static async Task Walk(string way) { foreach (var q in way.Split('|')) { var f = q.Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); if (!await To(f[0], f[1])) { Say(false, $"did not reach ({f[0]},{f[1]}), stands at ({P.x:0.00},{P.y:0.00},{P3.y:0.00})"); return; } } }
    static async Task Hold(float secs) { HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(secs); HoldKey.Simulate = false; await Frame(); }
    /// Looks at something and holds the key until it is done.
    static async Task<bool> Do(Interactable w, System.Func<bool> done, float most) { Look(w.FocusPoint); await Secs(0.15f); HoldKey.Simulate = true; Interactor.SimulatePress = true; bool ok = await Until(done, most); HoldKey.Simulate = false; await Frame(); return ok; }
    static async Task Use(Interactable w) { Look(w.FocusPoint); await Secs(0.15f); Interactor.SimulatePress = true; await Secs(0.12f); }
    /// Shows the arm: F, take the handle, hold it to the end, F off, and only then let go.
    static async Task Show(Workable w, float before, float hold) { Look(w.FocusPoint); await Secs(0.1f); DoubleTool.SimulateF = true; await Secs(before); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(hold); DoubleTool.SimulateF = false; await Secs(0.06f); HoldKey.Simulate = false; await Frame(); }
    static async Task<bool> Back(float most = 45f) { if (tool.Is == DoubleTool.Where.Out) { await Until(() => !arm.heat.Seized, 12f); tool.Call(); } bool ok = await Until(() => tool.Is == DoubleTool.Where.Back, most); await Secs(0.1f); return ok; }
    static void Snap(string file, int w = 960, int h = 540)
    {
        var c = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); c.enabled = false; c.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation); Cam(c, file, w, h);
    }
    static void Cam(Camera c, string file, int w, int h, float fov = 58f)
    {
        c.nearClipPlane = 0.03f; c.farClipPlane = 60f; c.fieldOfView = fov; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; var a = c.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var t = new Texture2D(w, h, TextureFormat.RGB24, false); c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes(file, t.EncodeToJPG(90)); RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(c.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
    }
    static string dir; static void S(string n) { if (dir != null) Snap(dir + "/" + n + ".jpg"); }
    static string Events => string.Join(" ", ev.Log.Select(l => $"{l.name}({l.time - t00:0}s,{l.distance:0.0}m)"));

    // ------------------------------------------------------------------ the whole stage
    /// Start to exit on foot, with the wrong tries a player makes on the way. pics: folder or "".
    public static Task<string> Whole(string pics) => Part(1, 9, pics);
    static void Put(object o, string prop, object v) => o.GetType().GetField($"<{prop}>k__BackingField", F).SetValue(o, v);
    static PlantButton B(string n) => Object.FindObjectsByType<PlantButton>().First(b => b.name == n);
    static BlowerStart bl => st.blower; static MainSwitch m => st.main; static ChargeLever charge => Object.FindAnyObjectByType<ChargeLever>();
    static async Task Up() { await Walk("14.6 13.6|2.0 13.9|2.0 15.1|3.4 15.1|8.2 15.1|16.9 15.1|17.05 9.0"); } static async Task Down() { await Walk("17.0 15.1|8.2 15.1|3.4 15.1|2.0 15.1|2.0 13.9|14.6 13.6|14.6 8.6"); }
    /// Parts first..last: 1 hall to the arm, 2 held shutter, water, fire door, 3 current, 4 pit, 5 blower, 6 lift. What comes before the first is set, not played.
    public static Task<string> Part(int first, int last, string pics) => Play(async () =>
    {
        bool Do_(int k) => k >= first && k <= last; bool ok; float t, h; dir = pics == "" ? null : pics; if (dir != null) Directory.CreateDirectory(dir); await Secs(0.5f); if (Do_(1)) { S("00_start"); Say(!tool.enabled && !st.HasArm, "no arm in the hand at the start");
        await Walk("2.0 3.2|3.4 2.6|9 2.6|12.2 3.2"); Say(ev.Log.Count == 0, "nothing happened on the first way"); await Walk("16.4 9.6|16.9 9.9"); t = Time.time; Look(st.shutter.FocusPoint); await Secs(0.1f); S("01_shutter"); ok = await Do(st.shutter, () => st.shutter.Open >= 1f, 16f); Say(ok, $"chain pulled, shutter up after {Time.time - t:0.0} s"); await Secs(0.3f); Say(ev.Done("shutter"), "events so far: " + Events);
        await Walk("16.8 11|19.6 11|20.4 9.0|20.6 8.0"); S("02_bench"); await Use(Object.FindAnyObjectByType<ArmOnBench>().take); await Secs(0.2f); Say(st.HasArm && tool.enabled, "the arm is taken");S("03_taken"); }
        else { Put(st.shutter, "Open", 1f); st.shutter.leaf.localPosition += Vector3.up * st.shutter.most; Object.FindAnyObjectByType<ArmOnBench>().take.pressed.Invoke(); foreach (var q in ev.spots) if (q.name == "shutter" || first > 2 && (q.name == "air" || q.name == "lift")) q.done = true; var pp = first switch { 2 => W(20.6f, 8.2f), 3 => W(13f, 17.4f), 4 => W(19.6f, 3f), 5 => W(14.6f, 8.6f), _ => W(17.05f, 9f, 3.62f) }; if (first == 3) typeof(PlantEvents).GetField("gallery", F).SetValue(ev, true); if (first > 2) { Put(st.water, "Open", 1f); Put(st.fire, "Open", true); } if (first > 3) { m.feeders[2].Interact(); Put(m, "Live", true); m.Switched(0); } if (first > 4) { Put(st.clamp, "Loose", 1f); Put(st.clamp, "Off", true); st.clamp.clamp.SetPositionAndRotation(st.clamp.aside.position, st.clamp.aside.rotation); } if (first > 5) { Put(bl, "Air", true); Put(bl, "Speed", 1f); Put(bl, "Now", BlowerStart.State.Running); } pm.Teleport(pp, Quaternion.identity); await Secs(2.5f); }
        // ---- 2
        if (Do_(2)) {
        // the shutter that needs a hand on its lever
        await Walk("22.0 9.0|23.5 8.6|23.5 14.8"); var lever = st.held.levers[0]; Look(lever.FocusPoint); await Secs(0.1f); S("04_lever"); await Hold(2.6f); h = st.held.Height; await Walk("23.5 9.0|22.3 9.0|22 15.2"); Say(st.held.Height < 0.5f, $"alone: {h:0.00} m while held, {st.held.Height:0.00} m when the player gets there");
        await Walk("22.3 9.0|23.5 8.6|23.5 14.8"); await Show(lever, 0.3f, 2.2f); await Until(() => st.held.Height > 2f, 8f); S("05_arm_holds"); await Walk("23.5 9.0|22.3 9.0|22 15.2"); S("06_open"); Say(st.held.Height > 1.8f, $"with the arm: {st.held.Height:0.00} m"); await Walk("22 17.6"); Say(P.y > 17f, "through the shutter"); await Walk("20.9 18.0"); await Secs(2.5f); Say(true, "events: " + Events); S("07_gallery");
        t = Time.time; ok = await Back(); Say(ok, $"the arm came through the pipe hole in {Time.time - t:0.0} s, {tool.home.Jumps} jumps");
        // bearing water
        await Walk("18.6 18.3"); await Do(st.water, () => false, 2f); Say(st.water.Open < 0.01f, $"under pressure the wheel does not turn ({st.water.Pressure:0.0} bar)"); S("08_valve"); await Walk("15.0 18.4"); await Show(st.water.drain, 0.3f, 2.4f); S("09_drain"); await Walk("18.6 18.3"); ok = await Do(st.water, () => st.water.Open >= 1f, 14f); Say(ok, $"the arm holds the drain, the wheel turns: open {st.water.Open:0.00}, {st.water.Pressure:0.0} bar"); await Back(); Say(st.Water && st.water.Pressure > 1.4f, $"water runs, {st.water.Pressure:0.0} bar");
        // the lift does not go yet
        await Walk("10 17.8|3.4 17.6|1.3 17.2"); S("10_lift"); await Use(lift.call); await Secs(0.3f); Say(!lift.Open, "the lift stands without ventilation"); await Secs(4f); Say(true, "events: " + Events);
        }
        // ---- 3: out by the fire door
        if (Do_(3)) {
        await Walk("6 17.6|12.9 17.6"); if (!st.fire.Open) await Use(st.fire); await Secs(1.9f); Say(st.fire.Open, "fire door open"); await Walk("13 15.2|13.0 13.6|14.8 11.6|14.7 6|17.0 3.0|19.6 3.0"); Say(P.x > 19f, "in the switch room"); await Secs(1.5f); S("11_switch"); Say(true, "events: " + Events);
        // the main switch: everything wrong first
        await Walk("22.4 1.75"); await Use(B("Button_Close")); await Secs(0.3f); Say(!m.Live && m.Last == "slack", "no spring: " + m.Last); ok = await Do(charge, () => m.Charged, 9f); Say(ok, "spring charged"); await Use(B("Button_Close")); await Secs(0.6f); Say(!m.Live && m.Last == "novolt", "no control voltage: " + m.Last);
        await Walk("24.8 4.7"); S("12_dynamo"); await Show(m.dynamo, 0.2f, 3f); await Secs(1f); await Walk("22.4 1.75"); Say(m.Control, $"the arm turns the dynamo: voltage {m.Volts:0.00}"); S("13_earth_lamp"); await Do(charge, () => m.Charged, 9f); await Use(B("Button_Close")); await Secs(0.7f); Say(!m.Live && m.Last == "earth", "with the fault: " + m.Last);
        await Walk("20.6 1.8"); await Use(m.feeders[2]); await Secs(0.4f); Say(!m.feeders[2].On, "feeder 3 off"); await Walk("22.4 1.75"); await Do(charge, () => m.Charged, 9f); await Use(B("Button_Close")); await Secs(0.7f); Say(m.Live, "current is back: " + m.Last); await Secs(2.2f); S("14_light"); await Back(); await Secs(0.2f); Say(st.Condition(0), "condition 1");
        }
        // ---- 4: the pit
        if (Do_(4)) {
        await Walk("19.4 3.0|17.0 3.0"); await Secs(1.5f); S("15_hall_light"); Say(true, "events: " + Events); await Walk("13.2 5.0|13.0 5.95|10.6 5.95|9.3 6.2|9.1 7.1"); Say(P3.y < -1.7f, $"in the pit, height {P3.y:0.00}"); Look(st.clamp.FocusPoint); await Secs(0.1f); S("16_clamp"); ok = await Do(st.clamp, () => st.clamp.Loose >= 1f, 8f); await Secs(1.6f); Say(ok && st.ShaftFree, "shaft free"); S("17_clamp_off"); await Secs(3f); Say(true, "events: " + Events);
        await Walk("9.3 6.2|9.6 5.95|13.0 5.95|14.6 7.0|14.6 8.6"); Say(P3.y > -0.1f, "out of the pit"); S("18_starter");
        }
        // ---- 5: the platform, first with a hand that is not in overdrive
        float best = 0f; if (Do_(5)) {
        await Show(bl.flywheel.crank, 0.2f, 2.4f);
        await Up(); Say(P3.y > 3.5f, $"on the platform, height {P3.y:0.00}"); S("19_console"); ok = await Do(st.damper, () => st.damper.Gap <= 0f, 6f); Say(ok && st.Ready, "damper shut, all four lamps: " + string.Join(",", Enumerable.Range(0, 4).Select(i => st.Condition(i)))); S("20_ready"); await Use(bl.clutchLever); await Secs(0.4f); Say(bl.Last == "weak", $"without overdrive the wheel had {bl.flywheel.Spin:0.00}: {bl.Last}"); await Secs(7f);
        await Down(); await Back(); Look(bl.flywheel.crank.FocusPoint); await Show(bl.flywheel.crank, 0.2f, 2.4f); await Up(); DoubleTool.SimulateQ = true; Look(bl.clutchLever.FocusPoint); await Until(() => { best = Mathf.Max(best, bl.flywheel.Spin); return bl.flywheel.Spin >= 0.84f; }, 9f); S("21_overdrive"); await Use(bl.clutchLever); DoubleTool.SimulateQ = false; await Secs(0.3f); Say(bl.Last == "caught", $"overdrive: the wheel had {best:0.00}: {bl.Last}");
        await Secs(3f); await Do(st.damper, () => st.damper.Gap > 0.2f || bl.Last == "load", 3f); await Secs(0.2f); Say(bl.Last == "load", "damper opened too early: " + bl.Last); await Until(() => bl.Now == BlowerStart.State.Rest && !arm.heat.Seized, 14f); await Do(st.damper, () => st.damper.Gap <= 0f, 6f); if (st.damper.Gap > 0f) await Do(st.damper, () => st.damper.Gap <= 0f, 6f); await Until(() => arm.heat.Heat < 0.1f, 20f); best = 0f;
        DoubleTool.SimulateQ = true; await Until(() => { best = Mathf.Max(best, bl.flywheel.Spin); return bl.flywheel.Spin >= 0.84f; }, 9f); await Use(bl.clutchLever); DoubleTool.SimulateQ = false; await Secs(0.3f); Say(bl.Last == "caught", $"second time from up here: the wheel had {best:0.00}: {bl.Last}"); ok = await Until(() => bl.Now == BlowerStart.State.Running, 14f); Say(ok, "full speed"); S("22_running"); ok = await Do(st.damper, () => st.damper.Gap >= 1f, 6f); await Secs(0.2f); Say(st.Air, "damper open, the building breathes"); await Secs(2f);
        }
        // ---- 6: to the lift
        if (Do_(6)) {
        await Down(); await Back(); Say(tool.Is == DoubleTool.Where.Back, "the arm is back"); await Walk("14.4 10.6|13.4 13.4|13 15.4|13 17.6|10.4 17.8|7.5 17.7"); await Secs(2.5f); S("23_way"); await Walk("4.4 17.8|2.4 17.6|1.3 17.2"); await Secs(1.5f); Say(true, "events: " + Events); S("24_lift"); await Use(lift.call); ok = await Until(() => lift.Open && !lift.shut.enabled, 9f); Say(ok, "the lift is here"); S("25_lift_open"); await Walk("0.8 18.15|-1.1 18.15"); Say(P.x < -0.8f, "in the car"); await Use(lift.ride); await Secs(5.5f); Say(lift.Gone, "it goes down"); Say(true, "events: " + Events); }
    }, 1f / 36f, pics == "");
    /// What the state is, for looking in from outside.
    public static string Now() { Find(); return $"t {Time.time:0} at ({P.x:0.00},{P.y:0.00},{P3.y:0.00}) arm {tool.Is} events {Events} blower {st.blower.Now} {st.blower.Last}\n" + (log?.ToString() ?? ""); }
    /// The arm is left at every place it can work, the player goes to other rooms and calls. It has to come home from everywhere. which: 0 lever, 1 drain, 2 dynamo, 3 starter.
    public static Task<string> Calls(int from, int to) => Play(async () =>
    {
        dir = null; await Secs(0.5f); Put(st.shutter, "Open", 1f); st.shutter.leaf.localPosition += Vector3.up * st.shutter.most; Object.FindAnyObjectByType<ArmOnBench>().take.pressed.Invoke(); foreach (var q in ev.spots) q.done = true; await Secs(1.5f);
        var works = new (string n, Workable w, Vector3 stand)[] { ("lever", st.held.levers[0], new Vector3(23.5f, 14.8f, 0.02f)), ("drain", st.water.drain, new Vector3(15f, 18.4f, 0.02f)), ("dynamo", m.dynamo, new Vector3(24.8f, 4.7f, 0.02f)), ("starter", bl.flywheel.crank, new Vector3(14.6f, 8.6f, 0.02f)) };
        var spots = new (string n, Vector3 p, bool fire)[] { ("gallery, fire door shut", new Vector3(6f, 17.6f, 0.02f), false), ("hall", new Vector3(3f, 3f, 0.02f), true), ("pit", new Vector3(9.1f, 7.1f, -1.78f), true), ("platform", new Vector3(17.05f, 9f, 3.62f), true), ("lift end", new Vector3(1.3f, 17.4f, 0.02f), true) };
        for (int k = from; k <= to; k++)
        {
            var o = works[k / 5 % 4]; var q = spots[k % 5]; if (q.fire && !st.fire.Open) { Put(st.fire, "Open", true); await Secs(2.2f); }
            await Warp(o.stand.x, o.stand.y, o.stand.z, o.w.FocusPoint); await Show(o.w, 0.3f, 1.8f); bool set = tool.Is == DoubleTool.Where.Out; await Secs(0.4f); await Warp(q.p.x, q.p.y, q.p.z, W(q.p.x + 1f, q.p.y, q.p.z + 1f)); float t = Time.time; bool ok = await Back(q.p.z != 0.02f ? 12f : 60f); bool floor = false;
            if (!ok && q.p.z != 0.02f) { await Warp(q.p.z > 1f ? 2.4f : 13.2f, q.p.z > 1f ? 14.6f : 6.4f, 0.02f, W(8f, 12f, 1f)); floor = ok = await Until(() => tool.Is == DoubleTool.Where.Back, 20f); }
            Say(set && ok, $"left at the {o.n}, called from: {q.n}. home after {Time.time - t:0.0} s, {tool.home.Jumps} jumps" + (floor ? ", waited at the stair" : "")); if (!ok) { Say(false, $"arm {tool.Is} at {tool.home.transform.position:F2} stuck {tool.home.Stuck} resting {tool.home.Resting}"); return; }
        }
    }, 1f / 30f, true);
    /// Nothing may be crossed that is shut: the player runs and jumps at every closed way, rail and shaft. first..last of the list.
    public static Task<string> Bars(int first, int last) => Play(async () =>
    {
        dir = null; await Secs(0.5f); var tries = new (string n, Vector3 from, Vector3 to, System.Func<bool> through)[] {
            ("chain shutter", new Vector3(16.6f, 11f, 0.02f), new Vector3(20f, 11f, 0f), () => P.x > 18.2f), ("fire door", new Vector3(13f, 14.4f, 0.02f), new Vector3(13f, 18f, 0f), () => P.y > 16.2f), ("held shutter", new Vector3(22f, 14.4f, 0.02f), new Vector3(22f, 18f, 0f), () => P.y > 16.2f), ("entrance", new Vector3(1.6f, 3.7f, 0.02f), new Vector3(-2f, 3.7f, 0f), () => P.x < -0.1f), ("lift", new Vector3(1.8f, 18.15f, 0.02f), new Vector3(-2f, 18.15f, 0f), () => P.x < -0.1f),
            ("pit rail, west", new Vector3(4.6f, 8f, 0.02f), new Vector3(9f, 8f, 0f), () => P3.y < -0.6f), ("pit rail, north", new Vector3(9.4f, 12.0f, 0.02f), new Vector3(9.4f, 8f, 0f), () => P3.y < -0.6f), ("pit rail, east", new Vector3(13.2f, 7.5f, 0.02f), new Vector3(8f, 9.5f, 0f), () => P3.y < -0.6f),
            ("platform rail, south", new Vector3(12f, 15.4f, 3.62f), new Vector3(12f, 11f, 0f), () => P3.y < 2.5f), ("platform rail, bay", new Vector3(17.2f, 9f, 3.62f), new Vector3(13f, 10.0f, 0f), () => P3.y < 2.5f), ("platform rail, end", new Vector3(17f, 9.6f, 3.62f), new Vector3(17f, 5f, 0f), () => P3.y < 2.5f), ("stair rail", new Vector3(6.6f, 15.1f, 2.9f), new Vector3(6.6f, 12f, 0f), () => P3.y < 1.5f),
            ("tool store cage", new Vector3(21.6f, 12f, 0.02f), new Vector3(25f, 12f, 0f), () => P.x > 23f), ("switch cabinets", new Vector3(21f, 2f, 0.02f), new Vector3(21f, -2f, 0f), () => P.y < 0.4f) };
       
        for (int i = first; i <= Mathf.Min(last, tries.Length - 1); i++) { var q = tries[i]; await Warp(q.from.x, q.from.y, q.from.z, W(q.to.x, q.to.y, q.from.z + 1.2f)); bool cross = false; float t = Time.time; int f = 0; while (Time.time - t < 3.2f && !cross) { pm.transform.rotation = Quaternion.LookRotation(new Vector3(q.to.x - P.x, 0f, q.to.y - P.y)); Press(new Vector2(Mathf.Sin(Time.time * 3f) * 0.4f, 1f)); if (++f % 14 == 0) Jump(); await Frame(); cross = q.through(); } Press(Vector2.zero); Say(!cross, $"{q.n}: stays on this side, at ({P.x:0.0},{P.y:0.0},{P3.y:0.0})"); await Secs(0.2f); }
    }, 1f / 36f, true);
    /// Walks up both stairs and round the platform's posts along several lines, at a given step (0: real time); says where it sticks and on what.
    public static Task<string> Stairs(float step, bool run) => Play(async () =>
    {
        dir = null; foreach (var q in ev.spots) q.done = true; await Secs(0.4f); var ways = new List<(string n, Vector3 a, Vector3 b)>(); foreach (float y in new[] { 14.95f, 15.05f, 15.1f, 15.15f, 15.3f }) { ways.Add(($"platform stair up, y {y}", new Vector3(2.4f, y, 0.02f), new Vector3(8.6f, y, 0f))); ways.Add(($"platform stair down, y {y}", new Vector3(8.6f, y, 3.62f), new Vector3(2.4f, y, 0f))); }
        foreach (float y in new[] { 5.85f, 5.95f, 6.05f }) { ways.Add(($"pit stair up, y {y}", new Vector3(9.4f, y, -1.78f), new Vector3(13f, y, 0f))); ways.Add(($"pit stair down, y {y}", new Vector3(13f, y, 0.02f), new Vector3(9.4f, y, 0f))); } ways.Add(("past the post", new Vector3(12.2f, 3.2f, 0.02f), new Vector3(16.4f, 9.6f, 0f))); ways.Add(("past the post, a little left", new Vector3(12f, 3.2f, 0.02f), new Vector3(16.3f, 9.6f, 0f)));
        foreach (var w in ways) { await Warp(w.a.x, w.a.y, w.a.z, W(w.b.x, w.b.y, w.a.z + 1.5f)); float t = Time.time; bool ok = await To(w.b.x, w.b.y, 6f); string on = ""; if (!ok) { var d = new Vector3(w.b.x - P.x, 0f, w.b.y - P.y).normalized; foreach (var h in Physics.CapsuleCastAll(P3 + Vector3.up * 0.32f, P3 + Vector3.up * 1.5f, 0.3f, d, 0.4f, ~0, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(pm.transform)) on += $" | {h.collider.name} {h.distance:0.00} n {h.normal:F2}"; } Say(ok, $"{w.n}: {(ok ? $"{Time.time - t:0.0} s" : $"stuck at ({P.x:0.00},{P.y:0.00},{P3.y:0.00}) state {pm.CurrentState}{on}")}"); }
    }, step, true);
    static void Jump() => typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    /// Frame times at nine places, without and with current, in a picture of this height (0: the window itself).
    public static Task<string> Speed(float secs, int height) => Play(async () =>
    {
        dir = null; await Secs(1f); foreach (var q in ev.spots) q.done = true; Put(st.shutter, "Open", 1f); st.shutter.leaf.localPosition += Vector3.up * st.shutter.most; Object.FindAnyObjectByType<ArmOnBench>().take.pressed.Invoke(); Put(st.fire, "Open", true); await Secs(1.5f);
        RenderTexture rt = null; if (height > 0) { rt = new RenderTexture(height * 16 / 9, height, 24, RenderTextureFormat.DefaultHDR); cam.targetTexture = rt; } log.AppendLine($"     measured at {cam.pixelWidth}x{cam.pixelHeight}"); int v = QualitySettings.vSyncCount, f = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var R = Unity.Profiling.ProfilerCategory.Render; var set = Unity.Profiling.ProfilerRecorder.StartNew(R, "SetPass Calls Count"); var tri = Unity.Profiling.ProfilerRecorder.StartNew(R, "Triangles Count"); var draw = Unity.Profiling.ProfilerRecorder.StartNew(R, "Draw Calls Count"); var ft = new FrameTiming[1];
        try
        {
            for (int state = 0; state < 2; state++)
            {
                if (state == 1) { m.feeders[2].Interact(); Put(m, "Live", true); m.Switched(0); await Secs(3.5f); }
                foreach (var (n, x, y, z, tx, ty, tz) in new[] { ("entrance", 0.9f, 3.7f, 0.02f, 10f, 9f, 1.4f), ("hall from the south east", 16.8f, 3f, 0.02f, 6f, 11f, 2.2f), ("hall from the north west", 3.2f, 13.6f, 0.02f, 14f, 5f, 1.6f), ("pit", 9.2f, 6.4f, -1.78f, 9f, 9.4f, -0.4f), ("platform", 17.05f, 9.6f, 3.62f, 8f, 8.6f, 2f), ("switch room", 19f, 4.4f, 0.02f, 23f, 0.6f, 1.3f), ("workshop", 18.9f, 13.8f, 0.02f, 22.5f, 6.6f, 1.1f), ("gallery", 22f, 18f, 0.02f, 8f, 18.3f, 1.5f), ("lift", 5.2f, 17.9f, 0.02f, 0f, 18f, 1.6f) })
                {
                    await Warp(x, y, z, W(tx, ty, tz)); await Secs(0.5f); var ms = new List<float>(); var g = new List<float>(); float end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) { await Frame(); ms.Add(Time.unscaledDeltaTime * 1000f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) g.Add((float)ft[0].gpuFrameTime); }
                    ms.Sort(); g.Sort(); log.AppendLine($"     {(state == 0 ? "dark" : "lit ")} {n}: middle {ms[ms.Count / 2]:0.0} ms, slow {ms[ms.Count * 95 / 100]:0.0} ms, graphics card {(g.Count > 0 ? g[g.Count / 2] : 0):0.0} ms, {draw.LastValue} draws, {set.LastValue} changes, {tri.LastValue / 1000}k triangles | {st.GetComponent<PlantSound>().Now}"); File.WriteAllText("Temp/plant_test.txt", log.ToString());
                }
            }
        }
        finally { cam.targetTexture = null; if (rt) rt.Release(); QualitySettings.vSyncCount = v; Application.targetFrameRate = f; set.Dispose(); tri.Dispose(); draw.Dispose(); }
    }, 0f, false);
    /// The real way out: into the car, down, and the next scene has to be there.
    public static Task<string> Leave() => Play(async () =>
    {
        dir = null; await Secs(0.5f); foreach (var q in ev.spots) q.done = true; lift.stay = false; Put(st.shutter, "Open", 1f); Put(st.water, "Open", 1f); m.feeders[2].Interact(); Put(st.clamp, "Loose", 1f); Put(st.clamp, "Off", true); Put(bl, "Air", true); Put(bl, "Speed", 1f); Put(bl, "Now", BlowerStart.State.Running); Put(m, "Live", true); m.Switched(0); await Secs(1f); await Warp(1.3f, 17.2f, 0.02f, lift.call.FocusPoint); await Use(lift.call); bool ok = await Until(() => lift.Open && !lift.shut.enabled, 9f); Say(ok, "the lift is here"); await Walk("0.8 18.15|-1.1 18.15"); await Use(lift.ride); string was = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; ok = await Until(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != was, 30f); await Secs(1.5f); var now = Object.FindAnyObjectByType<PlayerMovement>(); Say(ok, "next scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + (now ? $", the player stands at {now.transform.position:F1}" : ", no player")); await Secs(1f); if (now) Say(now.transform.position.y > -0.5f, $"and does not fall, height {now.transform.position.y:0.00}"); cam = null;
    }, 0f, false);
    static async Task Warp(float x, float y, float z, Vector3 at) { Press(Vector2.zero); pm.Teleport(W(x, y, z), Quaternion.identity); await Secs(0.2f); Look(at); await Secs(0.1f); }
}
