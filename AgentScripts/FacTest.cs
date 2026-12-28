using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Facility;

/// The research facility's laboratory, played the way a player does it. Open Facility_Laboratories first; Missing and Reach also work in edit mode. Places are plan metres.
public static class FacTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Camera cam; static StringBuilder log; static int bad;
    static Vector3 W(float x, float y, float z = 0.03f) => new Vector3(x, z, y);
    static Vector2 P => new Vector2(pm.SimulatedPosition.x, pm.SimulatedPosition.z);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Press(Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static async Task<string> Play(System.Func<Task> body, float step = 0f)
    {
        log = new StringBuilder(); bad = 0; pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); cam = Object.FindAnyObjectByType<Interactor>().GetComponent<Camera>(); ir.enabled = false; Time.captureDeltaTime = step; int seen = cam.cullingMask, sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate; if (step > 0f) { cam.cullingMask = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        try { await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; QualitySettings.vSyncCount = sync; Application.targetFrameRate = cap; if (cam) cam.cullingMask = seen; Press(Vector2.zero); ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    static async Task Warp(float x, float y, float tx, float ty) { pm.Teleport(W(x, y), Quaternion.LookRotation(W(tx, ty) - W(x, y))); await Secs(0.25f); }
    static async Task<bool> To(float x, float y, float secs = 10f) { float t0 = Time.time; while (Time.time - t0 < secs) { var d = new Vector3(x - P.x, 0f, y - P.y); if (d.magnitude < 0.35f) { Press(Vector2.zero); return true; } pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0f, d.magnitude < 1.2f ? 0.4f : 1f)); await Frame(); } Press(Vector2.zero); return false; }

    public static string Missing()
    {
        var s = new StringBuilder(); int n = 0; foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true)) { if (!c) s.AppendLine("MISSING SCRIPT in " + g.name); else n++; }
        var rs = Object.FindObjectsByType<Renderer>(); foreach (var r in rs) if (r.sharedMaterials.Any(m => !m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("Error"))) s.AppendLine("no material: " + r.transform.parent?.name + "/" + r.name); foreach (var f in Object.FindObjectsByType<MeshFilter>()) if (!f.sharedMesh) s.AppendLine("no mesh: " + f.name);
        foreach (var m in rs.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct()) foreach (var t in new[] { "_BaseMap", "_NormalMap", "_MaskMap", "_WearMap" }) if (m.shader.name == "VANTH/Health Surface" && m.HasProperty(t) && !m.GetTexture(t) && !(t == "_NormalMap" && m.name == "Fac_sheet") && m.GetFloat("_Kind") != 2f) s.AppendLine($"{m.name} has no {t}");
        foreach (var g in Object.FindObjectsByType<Transform>()) if (g.name.StartsWith("MISSING")) s.AppendLine(g.name); foreach (var a in Object.FindObjectsByType<AudioSource>()) if (!a.clip && a.playOnAwake) s.AppendLine("no clip: " + a.name);
        long mem = rs.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t => t).Distinct().Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)); long lm = LightmapSettings.lightmaps.Sum(l => (l.lightmapColor ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(l.lightmapColor) : 0) + (l.lightmapDir ? UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(l.lightmapDir) : 0));
        return $"{n} scripts and {rs.Length} renderers looked at; textures {mem / 1048576} MB, baked light {lm / 1048576} MB in {LightmapSettings.lightmaps.Length} maps\n" + (s.Length == 0 ? "nothing missing" : s.ToString());
    }
    /// Where a body 0.32 thick and 1.75 high can stand and get to from the door.
    public static string Reach()
    {
        const float S = 0.1f; int nx = 212, ny = 152; float X(int i) => -0.6f + i * S; float Y(int j) => -0.6f + j * S; bool Free(int i, int j) { var a = W(X(i), Y(j), 0.44f); foreach (var c in Physics.OverlapCapsule(a, a + Vector3.up * 0.98f, 0.32f, ~0, QueryTriggerInteraction.Ignore)) if (!c.GetComponentInParent<PlayerMovement>()) return false; return Physics.Raycast(a, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore); }
        var seen = new bool[nx, ny]; var q = new Queue<(int, int)>(); q.Enqueue((Mathf.RoundToInt(1.6f / S), Mathf.RoundToInt(3.4f / S))); seen[q.Peek().Item1, q.Peek().Item2] = true; int all = 0, free = 0, outside = 0; for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) if (Free(i, j)) free++;
        while (q.Count > 0) { var (i, j) = q.Dequeue(); all++; if (X(i) < 0 || Y(j) < 0 || X(i) > 20 || Y(j) > 14) outside++; foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int x = i + a, y = j + b; if (x < 0 || y < 0 || x >= nx || y >= ny || seen[x, y] || !Free(x, y)) continue; seen[x, y] = true; q.Enqueue((x, y)); } }
        var m = new StringBuilder(); for (int j = ny - 1; j >= 0; j -= 5) { for (int i = 0; i < nx; i += 3) m.Append(seen[i, j] ? '.' : Free(i, j) ? 'x' : '#'); m.Append('\n'); } return $"{all * S * S:0.0} square metres can be walked of {free * S * S:0.0} free ones, {outside} points outside the room\n" + m;
    }
    /// Once round everything, then against every wall and machine at a run.
    public static Task<string> Walk() => Play(async () =>
    {
        await Warp(0.85f, 2.8f, 4f, 3f); Say(pm.IsGrounded, "stands on the floor at the door"); foreach (var (x, y, n) in new[] { (2.05f, 4.6f, "west aisle"), (2.0f, 12.0f, "in front of the fume cupboards"), (5.8f, 12.1f, "the second aisle's end"), (5.85f, 5f, "back down the second aisle"), (5.8f, 2.4f, "the free space"), (9.4f, 4.0f, "third aisle"), (9.4f, 12f, "third aisle's end"), (13f, 12f, "fourth aisle"), (13f, 4.0f, "and back"), (17.5f, 2.6f, "the east side"), (17.5f, 12f, "the far corner"), (2.4f, 12.2f, "all along the cupboards"), (2.0f, 4.2f, "west aisle again"), (1.2f, 2.8f, "back at the door") }) { float t = Time.time; Say(await To(x, y), $"{n} in {Time.time - t:0.0} s: {P:F1}"); }
        foreach (var (x, y, tx, ty, n) in new[] { (2f, 2.8f, -3f, 2.8f, "west door"), (18f, 2.8f, 23f, 2.8f, "east door"), (3f, 11.9f, 3f, 17f, "fume cupboard"), (1.8f, 8f, -3f, 8f, "wall bench"), (2.2f, 8f, 6f, 8f, "island"), (10f, 1.5f, 10f, -4f, "south wall"), (17.6f, 9f, 24f, 9f, "east wall"), (15f, 12f, 15f, 18f, "north wall") }) { await Warp(x, y, tx, ty); await To(tx, ty, 1.6f); Say(P.x > 0.2f && P.x < 19.8f && P.y > 0.2f && P.y < 13.8f && pm.IsGrounded, $"held by the {n}: {P:F2}"); }
    }, 1f / 50f);
    /// Holds a real W key (of a second, made-up keyboard) towards a point: what is pushed looks at the key as well as at the speed.
    static float held;
    static async Task HoldW(Keyboard k, float x, float y, float secs) { float t0 = Time.time; while (Time.time - t0 < secs) { var d = new Vector3(x - P.x, 0f, y - P.y); if (d.magnitude < 0.3f) break; pm.transform.rotation = Quaternion.LookRotation(d); InputState.Change(k, new KeyboardState(Key.W), InputUpdateType.Dynamic); await Frame(); held = Mathf.Max(held, ir.Move.y); } InputState.Change(k, new KeyboardState(), InputUpdateType.Dynamic); await Frame(); }
    /// Every stool: walked into from the open side, then pressed against a bench. It has to give way, stay on its feet and stay out of the furniture.
    public static Task<string> Chairs() => Play(async () =>
    {
        var key = InputSystem.AddDevice<Keyboard>("TestKeys"); var was = InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; ir.enabled = true; key.MakeCurrent(); var game = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
        var all = Object.FindObjectsByType<Vanth.PostArtifact.LooseChair>().OrderBy(c => c.transform.position.x).ToArray(); var home = all.ToDictionary(c => c, c => c.transform.position); var turn = all.ToDictionary(c => c, c => c.transform.rotation); Say(all.Length == 7, all.Length + " stools can be pushed"); await Secs(1f); foreach (var c in all) Say(c.transform.position.y > -0.02f && c.transform.position.y < 0.03f && c.transform.up.y > 0.999f, $"stands still at {c.transform.position:F3}, asleep {c.Body.IsSleeping()}");
        foreach (var c in all)
        {
            foreach (var o in all) { o.Body.position = o.transform.position = home[o]; o.Body.rotation = o.transform.rotation = turn[o]; o.Body.linearVelocity = o.Body.angularVelocity = Vector3.zero; } Physics.SyncTransforms(); await Secs(0.1f);
            var from = c.transform.position; float s = Physics.CheckCapsule(W(from.x, from.z - 1.1f, 0.5f), W(from.x, from.z - 1.1f, 1.4f), 0.36f, ~0, QueryTriggerInteraction.Ignore) ? 1f : -1f; await Warp(from.x + 0.04f, from.z + s * 1.1f, from.x, from.z); await HoldW(key, from.x, from.z - s * 1.2f, 2.2f); float way = Vector3.Distance(c.transform.position, from), walked = Mathf.Abs(P.y - (from.z + s * 1.1f)); await Secs(1.2f);
            Say(held > 0.9f && way > 0.4f && walked > 0.9f, $"W {held:0.0}: stool at ({from.x:0.0}, {from.z:0.0}) pushed {way:0.00} m while the player went {walked:0.00} m"); Say(c.transform.up.y > 0.99f && Mathf.Abs(c.transform.position.y) < 0.04f && c.Body.linearVelocity.magnitude < 0.05f, $"     then stands at {c.transform.position:F2}, upright {c.transform.up.y:0.000}");
        }
        foreach (var c in all)
        {
            float side = c.transform.position.x < 1.9f ? 1f : c.transform.position.x < 3f ? -1f : 1f; var q = c.transform.position; if (Physics.CheckCapsule(W(q.x + side * 0.9f, q.z, 0.5f), W(q.x + side * 0.9f, q.z, 1.4f), 0.34f, ~0, QueryTriggerInteraction.Ignore)) side = -side; await Warp(q.x + side * 0.9f, q.z, q.x, q.z); await HoldW(key, q.x - side * 3f, q.z, 2.5f); await Secs(1f); var hull = c.GetComponent<Collider>(); float deep = 0f; string what = "";
            foreach (var o in Physics.OverlapBox(hull.bounds.center, hull.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) if (o != hull && o.name != "Solid_Floor_Tile" && !o.GetComponentInParent<PlayerMovement>() && Physics.ComputePenetration(hull, hull.transform.position, hull.transform.rotation, o, o.transform.position, o.transform.rotation, out _, out float d) && d > deep) { deep = d; what = o.name; }
            Say(deep < 0.02f && c.transform.up.y > 0.98f && Mathf.Abs(c.transform.position.y) < 0.05f && c.transform.position.x > 0f && c.transform.position.x < 20f, $"pressed sideways: at {c.transform.position:F2}, upright {c.transform.up.y:0.000}, {deep * 1000f:0} mm into {(what == "" ? "nothing" : what)}, player at {P:F2}");
        }
        }
        finally { InputSystem.settings.backgroundBehavior = was; InputSystem.settings.editorInputBehaviorInPlayMode = game; InputSystem.RemoveDevice(key); }
    }, 1f / 50f);
    /// One stool at a place, walked into from another one, step by step.
    public static Task<string> OneChair(float x, float y, float turn, float fx, float fy, float tx, float ty, float secs) => Play(async () =>
    {
        var key = InputSystem.AddDevice<Keyboard>("TestKeys"); key.MakeCurrent(); ir.enabled = true; var c = Object.FindObjectsByType<Vanth.PostArtifact.LooseChair>().OrderBy(q => (q.transform.position - W(x, y)).sqrMagnitude).First(); c.Body.position = W(x, y, 0.002f); c.Body.rotation = Quaternion.Euler(0f, turn, 0f); c.Body.linearVelocity = c.Body.angularVelocity = Vector3.zero;
        try { await Warp(fx, fy, tx, ty); float t0 = Time.time; int i = 0; while (Time.time - t0 < secs) { var d = new Vector3(tx - P.x, 0f, ty - P.y); if (d.magnitude < 0.3f) break; pm.transform.rotation = Quaternion.LookRotation(d); InputState.Change(key, new KeyboardState(Key.W), InputUpdateType.Dynamic); await Frame(); if (i++ % 3 == 0) log.AppendLine($"{Time.time - t0:0.00} player {P:F2} v {pm.Velocity:F1}  stool {c.transform.position.x:0.00} {c.transform.position.z:0.00} v {c.Body.linearVelocity:F2} turn {c.transform.eulerAngles.y:0} up {c.transform.up.y:0.000} asleep {c.Body.IsSleeping()}"); } }
        finally { InputState.Change(key, new KeyboardState(), InputUpdateType.Dynamic); await Frame(); InputSystem.RemoveDevice(key); }
    }, 1f / 50f);
    /// Pictures through the player's own camera while the game runs: "name x y tx ty pitch|..." (plan metres, pitch down in degrees).
    public static Task<string> Eyes(string dir, string spots, int w, int h) => Play(async () =>
    {
        System.IO.Directory.CreateDirectory(dir); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            foreach (var q in spots.Split('|'))
            {
                var f = q.Split(' '); float N(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); await Warp(N(1), N(2), N(3), N(4)); await Secs(0.5f); var was = cam.transform.localRotation; cam.targetTexture = rt; cam.transform.localRotation = Quaternion.Euler(N(5), 0f, 0f);
                cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null; cam.targetTexture = null; cam.transform.localRotation = was; System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, f[0] + ".jpg"), tex.EncodeToJPG(92)); Say(true, f[0] + " eye height " + (cam.transform.position.y).ToString("0.00") + ", field of view " + cam.fieldOfView.ToString("0"));
            }
        }
        finally { cam.targetTexture = null; RenderTexture.active = null; rt.Release(); Object.DestroyImmediate(tex); }
    });
    public static Task<string> Perf(float secs, int height) => Play(async () =>
    {
        RenderTexture rt = null; if (height > 0) { rt = new RenderTexture(height * 16 / 9, height, 24, RenderTextureFormat.DefaultHDR); cam.targetTexture = rt; } log.AppendLine($"     measured at {cam.pixelWidth}x{cam.pixelHeight}"); int q = QualitySettings.vSyncCount, f = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var R = Unity.Profiling.ProfilerCategory.Render; var set = Unity.Profiling.ProfilerRecorder.StartNew(R, "SetPass Calls Count"); var tri = Unity.Profiling.ProfilerRecorder.StartNew(R, "Triangles Count"); var draw = Unity.Profiling.ProfilerRecorder.StartNew(R, "Draw Calls Count"); var t = new FrameTiming[1];
        try { foreach (var (n, x, y, tx, ty) in new[] { ("from the door", 0.9f, 2.8f, 5.6f, 12.6f), ("west aisle", 2f, 5f, 2.1f, 13f), ("along the cupboards", 1f, 11.9f, 9f, 13f), ("desk", 5.5f, 9f, 4.3f, 8.4f), ("across from the far end", 18.5f, 12f, 1f, 5f), ("back to the door", 5.8f, 12f, 1.2f, 2f) }) { await Warp(x, y, tx, ty); await Secs(0.6f); var ms = new List<float>(); var g = new List<float>(); float end = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < end) { await Frame(); ms.Add(Time.unscaledDeltaTime * 1000f); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, t) > 0 && t[0].gpuFrameTime > 0) g.Add((float)t[0].gpuFrameTime); } ms.Sort(); g.Sort(); log.AppendLine($"     {n}: middle {ms[ms.Count / 2]:0.0} ms, slow {ms[ms.Count * 95 / 100]:0.0} ms, graphics card {(g.Count > 0 ? g[g.Count / 2] : 0):0.0} ms, {draw.LastValue} draws, {set.LastValue} changes, {tri.LastValue / 1000}k triangles"); } }
        finally { cam.targetTexture = null; if (rt) rt.Release(); QualitySettings.vSyncCount = q; Application.targetFrameRate = f; set.Dispose(); tri.Dispose(); draw.Dispose(); }
    });
}
