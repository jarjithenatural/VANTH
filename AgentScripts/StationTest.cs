using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.PostArtifact;

/// Checks of the Memory Station's own scene.
public static class StationTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) { if (!Application.isPlaying) throw new System.OperationCanceledException("the game was stopped"); await Task.Yield(); } }

    // ---- edit mode: surfaces of two objects lying in the same plane (they would flicker). Far versions are switched off meanwhile.
    public static string Overlaps()
    {
        var off = Object.FindObjectsByType<MeshRenderer>().Where(r => r.name.EndsWith("_LOD1") && r.enabled).ToList(); foreach (var r in off) r.enabled = false;
        string s; try { s = Vanth.EditorTools.VanthEnvironmentArt.Deflicker(false); } finally { foreach (var r in off) r.enabled = true; }
        return s;
    }
    public static string Counts()
    {
        long near = 0, far = 0; int n = 0; foreach (var r in Object.FindObjectsByType<MeshRenderer>()) { var m = r.GetComponent<MeshFilter>().sharedMesh; if (!m) continue; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3; n++; if (r.name.EndsWith("_LOD1")) far += t; else near += t; }
        return $"{n} renderers, {near} triangles near versions, {far} far versions; missing materials {Object.FindObjectsByType<MeshRenderer>().Count(r => r.sharedMaterials.Any(m => !m || m.shader.name.Contains("Error")))}";
    }

    // ---- play mode
    static void Press(PlayerInputReader ir, Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static PlayerMovement pm; static PlayerInputReader ir;
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static string At() => $"({pm.SimulatedPosition.x:0.0}, {pm.SimulatedPosition.y:0.00}, {pm.SimulatedPosition.z:0.0})";
    /// Real movement input towards a place on the floor. False if it is not reached in time.
    static async Task<bool> Go(float x, float z, float secs = 6f)
    {
        float t0 = Time.time; var to = new Vector3(x, 0, z);
        while (Time.time - t0 < secs)
        {
            var d = Vector3.ProjectOnPlane(to - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.35f) { Press(ir, Vector2.zero); return true; }
            pm.transform.rotation = Quaternion.LookRotation(d); Press(ir, new Vector2(0, 1)); await Frame();
        }
        Press(ir, Vector2.zero); return false;
    }
    static void Bind() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); }
    static async Task<string> Steady(System.Func<StringBuilder, Task> body)
    {
        var log = new StringBuilder(); Bind(); ir.enabled = false; Time.captureDeltaTime = 1f / 60f;
        try { await body(log); } finally { Time.captureDeltaTime = 0f; Press(ir, Vector2.zero); ir.enabled = true; pm.enabled = true; }
        return log.ToString();
    }

    /// The whole way on foot: steel door, corridor, pump hall, bridge, gallery, store, door hall, the five doors, Room 380.
    public static Task<string> Walk() => Steady(async log =>
    {
        var root = StationRoot.Instance; var doors = root.doors.OrderBy(d => d.number).ToArray(); var o = doors.Single(d => d.accessible); if (o.IsOpen) { log.Append("restart Play Mode first: 380 is already open"); return; }
        pm.Teleport(new Vector3(58f, 0.05f, 274.9f), Quaternion.identity); await Secs(0.3f); float t0 = Time.time;
        bool blocked = !await Go(58f, 268.5f, 1.5f); log.AppendLine($"{Ok(blocked && pm.SimulatedPosition.z > 270.3f)} the shut steel door stops the player at {At()}");
        foreach (var (n, x, z) in new[] { ("lock", 57f, 274.9f), ("corridor, east", 45f, 274.6f), ("corridor, west", 28.3f, 274.9f), ("passage", 28.3f, 278.7f), ("pump hall", 27.4f, 284f), ("bridge, west end", 28f, 287.5f), ("bridge, middle", 34f, 287.5f), ("bridge, east end", 40f, 287.5f), ("gallery", 47f, 287.5f), ("gallery, at the store", 52.7f, 286f) })
            log.AppendLine($"{Ok(await Go(x, z, 8f) && Mathf.Abs(pm.SimulatedPosition.y) < 0.06f)} {n}: {At()}");
        var sd = Object.FindAnyObjectByType<SwingDoor>(); bool shut = !await Go(52.7f, 282f, 1f); log.AppendLine($"{Ok(shut && pm.SimulatedPosition.z > 284.4f)} the shut store door stops the player at {At()}");
        await Go(52.7f, 286f); sd.Interact(); await Secs(1.6f); log.AppendLine($"{Ok(await Go(52.7f, 282f) && await Go(49f, 281.5f) && await Go(52.7f, 282f) && await Go(52.7f, 286f))} store opened, in and out again: {At()}");
        await Go(56.8f, 288.6f); bool mesh = !await Go(56.8f, 293f, 1f); log.AppendLine($"{Ok(mesh && pm.SimulatedPosition.z < 290.6f)} the mesh stops the player at {At()}"); await Go(57f, 287.5f);
        log.AppendLine($"{Ok(await Go(68f, 287.5f, 8f))} door hall: {At()}");
        foreach (var d in doors) { if (d.accessible) continue; d.Interact(); await Secs(0.3f); log.AppendLine($"{Ok(!d.IsOpen && Quaternion.Angle(d.leaf.localRotation, Quaternion.identity) < 0.1f)} door {d.number} stays locked"); }
        log.AppendLine($"{Ok(o.number == 380 && doors.Length == 5)} the one that opens is {o.number} of {string.Join(" ", doors.Select(d => d.number))}");
        log.AppendLine($"{Ok(await Go(73.2f, 287.5f))} reached door 380: {At()}"); bool through = await Go(76.5f, 287.5f, 1.2f); log.AppendLine($"{Ok(!through && pm.SimulatedPosition.x < 75.1f)} the shut door stops the player at x {pm.SimulatedPosition.x:0.00}");
        await Go(73.2f, 287.2f); o.Interact(); await Secs(1.9f); log.AppendLine($"{Ok(o.IsOpen)} 380 opened by {o.leaf.localEulerAngles.y:0} degrees"); log.AppendLine($"{Ok(await Go(77.4f, 287.4f, 4f) && root.room380.Contains(pm.SimulatedPosition + Vector3.up))} in Room 380: {At()}");
        log.AppendLine($"{Ok(await Go(99f, 287.6f, 8f) && await Go(98.6f, 291f, 5f) && await Go(97f, 287.4f, 5f) && await Go(83f, 287.4f, 8f) && await Go(83f, 280.4f, 6f) && await Go(78f, 280.6f, 6f))} across Room 380 and back: {At()}, {Time.time - t0:0} s in all");
    });

    /// Falling into either half of the pit and getting out again; the railing; the ladder both ways.
    public static Task<string> Pit() => Steady(async log =>
    {
        pm.Teleport(new Vector3(28f, 0.05f, 285f), Quaternion.identity); await Secs(0.2f); bool over = await Go(33f, 285f, 1.5f); log.AppendLine($"{Ok(!over && pm.SimulatedPosition.x < 29.4f)} the railing stops a walking player at {At()}");
        pm.Teleport(new Vector3(36.3f, 0.6f, 290.6f), Quaternion.identity); await Secs(1f); log.AppendLine($"{Ok(Mathf.Abs(pm.SimulatedPosition.y + 1.7f) < 0.05f)} fell among the pumps: {At()}");
        log.AppendLine($"{Ok(await Go(32.2f, 290.5f) && await Go(28.4f, 290.5f, 4f) && pm.SimulatedPosition.y > -0.05f)} up the stair on foot: {At()}"); log.AppendLine($"{Ok(await Go(32.4f, 290.5f, 4f) && pm.SimulatedPosition.y < -1.6f && await Go(28.4f, 290.5f, 4f))} down the stair and up again: {At()}");
        pm.Teleport(new Vector3(33f, 0.6f, 285.1f), Quaternion.identity); await Secs(1f); log.AppendLine($"{Ok(Mathf.Abs(pm.SimulatedPosition.y + 1.7f) < 0.05f)} fell into the sump: {At()}");
        var L = Object.FindObjectsByType<Ladder>(); var up = L.Single(l => l.name == "Ladder_Up"); var down = L.Single(l => l.name == "Ladder_Down"); log.AppendLine($"{Ok(await Go(37.9f, 284.7f, 4f))} past the suction pipes to the ladder: {At()}"); await Go(38f, 285.1f, 2f); await Secs(0.3f); pm.transform.rotation = Quaternion.Euler(0, 90, 0); await Secs(0.2f); var it = Object.FindAnyObjectByType<Vanth.Citadel.Interactor>(); log.AppendLine($"{Ok(it && it.Focus == up)} standing at its foot, looking ahead, the ladder is offered");
        up.Interact(); await Secs(2.6f); log.AppendLine($"{Ok(!Ladder.Climbing && pm.enabled && pm.SimulatedPosition.y > -0.05f && pm.SimulatedPosition.x > 38.9f)} climbed out: {At()}"); await Go(40.5f, 285.1f); log.AppendLine($"{Ok(pm.SimulatedPosition.x > 40f)} and can walk on: {At()}");
        await Go(39.8f, 285.1f); await Secs(0.3f); pm.transform.rotation = Quaternion.Euler(0, 270, 0); await Secs(0.2f); log.AppendLine($"{Ok(it && it.Focus == down)} from above it is offered too, at {At()}, focus {(it && it.Focus ? it.Focus.name : "none")}, looking {Camera.main.transform.eulerAngles}"); down.Interact(); await Secs(2.8f); log.AppendLine($"{Ok(!Ladder.Climbing && pm.SimulatedPosition.y < -1.6f)} climbed down: {At()}"); up.Interact(); await Secs(2.6f); log.AppendLine($"{Ok(pm.SimulatedPosition.y > -0.05f)} and up again: {At()}"); down.Interact(); await Secs(0.7f); bool mid = Ladder.Climbing; pm.Teleport(new Vector3(47f, 0.05f, 287.5f), Quaternion.identity); await Secs(0.6f);
        log.AppendLine($"{Ok(mid && !Ladder.Climbing && pm.enabled && Vector3.Distance(pm.SimulatedPosition, new Vector3(47f, 0f, 287.5f)) < 0.3f && await Go(49f, 287.5f))} put at a checkpoint in the middle of a climb: let go, can walk, {At()}");
    });

    /// Every spot a standing player fits on, in 10 cm steps, must connect to a way out: on the floors to the corridor, in the pit to the ladder or the stair.
    public static string Traps()
    {
        Physics.SyncTransforms(); const float D = 0.1f, X0 = 25f, Z0 = 270f; const int NX = 510, NZ = 280; var log = new StringBuilder(); var hit = new Collider[16];
        bool Fits(float x, float z, float y) { int n = Physics.OverlapCapsuleNonAlloc(new Vector3(x, y + 0.46f, z), new Vector3(x, y + 1.42f, z), 0.38f, hit, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!hit[i].GetComponentInParent<PlayerMovement>()) return false; return Physics.Raycast(new Vector3(x, y + 0.3f, z), Vector3.down, 0.36f, ~0, QueryTriggerInteraction.Ignore); }
        foreach (var (name, y, outs) in new[] { ("floors", 0f, new[] { new Vector2(40f, 275f) }), ("pit", -1.7f, new[] { new Vector2(38f, 285.1f), new Vector2(32.4f, 290.5f) }) })
        {
            var free = new bool[NX, NZ]; var seen = new bool[NX, NZ]; int total = 0; for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) if (free[i, j] = Fits(X0 + i * D, Z0 + j * D, y)) total++;
            var q = new Queue<Vector2Int>(); foreach (var o in outs) { var c = new Vector2Int(Mathf.RoundToInt((o.x - X0) / D), Mathf.RoundToInt((o.y - Z0) / D)); bool any = false; for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) if (free[c.x + a, c.y + b]) { any = true; if (!seen[c.x + a, c.y + b]) { seen[c.x + a, c.y + b] = true; q.Enqueue(new Vector2Int(c.x + a, c.y + b)); } } if (!any) log.AppendLine($"FAIL {name}: nobody fits at the way out {o}"); }
            int got = q.Count; while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var e = c + d; if (e.x < 0 || e.y < 0 || e.x >= NX || e.y >= NZ || seen[e.x, e.y] || !free[e.x, e.y]) continue; seen[e.x, e.y] = true; got++; q.Enqueue(e); } }
            var left = new List<Vector2>(); for (int i = 0; i < NX; i++) for (int j = 0; j < NZ; j++) if (free[i, j] && !seen[i, j]) left.Add(new Vector2(X0 + i * D, Z0 + j * D));
            log.AppendLine($"{name}: {total} spots, {got} reach the way out, {left.Count} do not");
            while (left.Count > 0) { var group = new List<Vector2> { left[0] }; left.RemoveAt(0); for (int k = 0; k < group.Count; k++) for (int m = left.Count - 1; m >= 0; m--) if ((left[m] - group[k]).sqrMagnitude < 0.021f) { group.Add(left[m]); left.RemoveAt(m); } log.AppendLine($"   island of {group.Count}: x {group.Min(g => g.x):0.0}..{group.Max(g => g.x):0.0} z {group.Min(g => g.y):0.0}..{group.Max(g => g.y):0.0}"); }
        }
        return log.ToString();
    }

    public static async Task<string> Perf(float secs)
    {
        var cam = Camera.main; var log = new StringBuilder($"{SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} vsync {QualitySettings.vSyncCount} target {Application.targetFrameRate}\n"); int vs = QualitySettings.vSyncCount, tf = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); var cc = Object.FindAnyObjectByType<PlayerCameraController>(); cc.enabled = false; Transform keep = cam.transform.parent; Vector3 lp = cam.transform.localPosition; Quaternion lr = cam.transform.localRotation; cam.transform.SetParent(null, true);
        try
        {
            foreach (var (n, a, b) in new[] { ("room 380", new Vector3(76.4f, 1.62f, 287.4f), new Vector3(92f, 1.5f, 286.5f)), ("room 380, back", new Vector3(98f, 1.62f, 289.6f), new Vector3(80f, 1.5f, 287f)), ("machines", new Vector3(31.15f, 1.62f, 291.6f), new Vector3(31.15f, 1.3f, 294.6f)), ("gallery", new Vector3(45.75f, 1.62f, 287.35f), new Vector3(56f, 1.52f, 287.5f)), ("cabinets", new Vector3(47.2f, 1.62f, 288.1f), new Vector3(48.6f, 1.25f, 289.7f)), ("hall", new Vector3(62.4f, 1.62f, 287.5f), new Vector3(75f, 1.62f, 287.5f)), ("back", new Vector3(74f, 1.62f, 287.6f), new Vector3(45f, 1.5f, 287.4f)), ("long view", new Vector3(24.2f, 1.62f, 288.7f), new Vector3(44f, 1.9f, 287.2f)), ("pump hall", new Vector3(27.6f, 1.62f, 282.9f), new Vector3(37.2f, 0.95f, 290f)), ("corridor", new Vector3(53.6f, 1.62f, 274.7f), new Vector3(36f, 1.62f, 275.05f)), ("room 380", new Vector3(77.3f, 1.62f, 287.2f), new Vector3(95f, 1.9f, 286f)), ("header", new Vector3(39.6f, 1.62f, 289.6f), new Vector3(33.4f, 1.3f, 290.8f)), ("flicker", new Vector3(30f, 1.62f, 291.6f), new Vector3(33.4f, 3.2f, 293f)) })
            {
                cam.transform.position = a; cam.transform.LookAt(b); for (float t = Time.realtimeSinceStartup + 0.8f; Time.realtimeSinceStartup < t;) await Frame();
                var d = new List<float>(); double gpu = 0; int gn = 0; for (float t = Time.realtimeSinceStartup + secs; Time.realtimeSinceStartup < t;) { await Frame(); cam.transform.position = a; cam.transform.LookAt(b); d.Add(Time.unscaledDeltaTime); FrameTimingManager.CaptureFrameTimings(); var ft = new FrameTiming[1]; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].gpuFrameTime > 0) { gpu += ft[0].gpuFrameTime; gn++; } }
                d.Sort(); log.AppendLine($"{n}: {d.Count / d.Sum():0} fps, slowest 1% {1f / d[Mathf.Min(d.Count - 1, (int)(d.Count * 0.99f))]:0} fps, GPU {(gn > 0 ? gpu / gn : 0):0.0} ms");
            }
        }
        finally { cam.transform.SetParent(keep, true); cam.transform.localPosition = lp; cam.transform.localRotation = lr; cc.enabled = true; QualitySettings.vSyncCount = vs; Application.targetFrameRate = tf; }
        return log.ToString();
    }

    /// The camera creeps forward 0.6 mm a frame. A still surface changes smoothly; whatever jumps back and forth shimmers. Bright = shimmer.
    public static string Shimmer(string folder, string aa)
    { float fade = LODGroup.crossFadeAnimationDuration; LODGroup.crossFadeAnimationDuration = 0.01f;
        const int W = 1600, H = 900, N = 9; Directory.CreateDirectory(folder); var log = new StringBuilder();
        var cam = new GameObject("ShimmerCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.fieldOfView = 74f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true;
        var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = aa == "taa" ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false);
        var sump = Object.FindAnyObjectByType<Vanth.PostArtifact.StationWater>(); foreach (var (n, p, l) in new[] { ("r380", new Vector3(76.4f, 1.62f, 287.4f), new Vector3(92f, 1.5f, 286.5f)), ("r380back", new Vector3(98f, 1.62f, 289.6f), new Vector3(80f, 1.5f, 287f)), ("fence", new Vector3(98.6f, 1.62f, 292.6f), new Vector3(103.4f, 1.5f, 293.5f)), ("fencefar", new Vector3(90f, 1.62f, 289.6f), new Vector3(103f, 1.6f, 292f)), ("generator", new Vector3(93.6f, 1.62f, 284f), new Vector3(91f, 1.1f, 281.8f)), ("office", new Vector3(84.2f, 1.62f, 289.6f), new Vector3(79f, 1.2f, 294f)), ("machines", new Vector3(31.15f, 1.62f, 291.6f), new Vector3(31.15f, 1.3f, 294.6f)), ("gallery", new Vector3(45.75f, 1.62f, 287.35f), new Vector3(56f, 1.52f, 287.5f)), ("water", new Vector3(33.5f, 1.62f, 287.2f), new Vector3(34.2f, -1.38f, 285f)), ("waterfar", new Vector3(27.5f, 1.62f, 282.6f), new Vector3(34f, -1f, 285f)), ("services", new Vector3(50.6f, 1.62f, 287.2f), new Vector3(54.5f, 3.6f, 287.0f)), ("tanks", new Vector3(31.2f, 1.62f, 292.2f), new Vector3(35.6f, 2.0f, 294.2f)), ("tanksfar", new Vector3(26.5f, 1.62f, 285.6f), new Vector3(34f, 1.7f, 294f)), ("hall", new Vector3(62.4f, 1.62f, 287.5f), new Vector3(75f, 1.62f, 287.5f)), ("longview", new Vector3(24.2f, 1.62f, 288.7f), new Vector3(44f, 1.9f, 287.2f)), ("pumphall", new Vector3(27.6f, 1.62f, 282.9f), new Vector3(37.2f, 0.95f, 290f)), ("bridge", new Vector3(28.6f, 1.62f, 287.5f), new Vector3(36f, 0f, 287.5f)), ("corridor", new Vector3(53.6f, 1.62f, 274.7f), new Vector3(36f, 1.62f, 275.05f)), ("mesh", new Vector3(57.4f, 1.62f, 287.6f), new Vector3(57.7f, 1.5f, 291f)), ("ceilingW", new Vector3(24.4f, 1.62f, 286f), new Vector3(33f, 4.2f, 286.2f)), ("ceilingE", new Vector3(42.9f, 1.62f, 285.4f), new Vector3(36f, 4f, 283.5f)), ("header", new Vector3(39.6f, 1.62f, 289.6f), new Vector3(33.4f, 1.3f, 290.8f)), ("hallS", new Vector3(65.9f, 1.62f, 288.4f), new Vector3(69f, 2.4f, 283.6f)) })
        {
            var y = new float[N][]; var q = Quaternion.LookRotation(l - p); var dir = (l - p).normalized; int warm = aa == "taa" ? 12 : 2; cam.transform.SetPositionAndRotation(p, q); for (int i = 0; i < 4; i++) { cam.Render(); System.Threading.Thread.Sleep(20); }      // near and far versions change over softly after a jump: let that end first
            for (int i = -warm; i < N; i++) { cam.transform.SetPositionAndRotation(p + dir * 0.0006f * i, q); if (sump && n.StartsWith("water")) sump.RenderFor(cam); cam.Render(); if (i < 0) continue; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; var c = t.GetPixels32(); y[i] = new float[c.Length]; for (int k = 0; k < c.Length; k++) y[i][k] = (0.299f * c[k].r + 0.587f * c[k].g + 0.114f * c[k].b) / 255f; }
            var o = new Color32[W * H]; int bad = 0; double sum = 0; var row = new int[9];
            for (int k = 0; k < o.Length; k++) { float s = 0; for (int i = 1; i < N - 1; i++) s = Mathf.Max(s, Mathf.Abs(2 * y[i][k] - y[i - 1][k] - y[i + 1][k])); sum += s; if (s > 0.12f) { bad++; row[(k / W) * 9 / H]++; } byte v = (byte)Mathf.Clamp(s * 900f, 0, 255); o[k] = new Color32(v, v, (byte)(y[4][k] * 90f), 255); }
            t.SetPixels32(o); t.Apply(); File.WriteAllBytes($"{folder}/shimmer_{n}_{aa}.jpg", t.EncodeToJPG(90)); log.AppendLine($"{n} {aa}: {100.0 * bad / o.Length:0.00}% of pixels jump, mean {1000 * sum / o.Length:0.0}/1000, by height from the bottom {string.Join(" ", row)}");
        }
        cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); LODGroup.crossFadeAnimationDuration = fade; rt.Release(); return log.ToString();
    }

    /// what the Game view itself shows, through the player's own eyes
    public static async Task<string> GameView(string folder)
    {
        Directory.CreateDirectory(folder); var pm = Object.FindAnyObjectByType<PlayerMovement>(); var ir = Object.FindAnyObjectByType<PlayerInputReader>(); ir.enabled = false; Press(ir, Vector2.zero); string log = "";
        try
        {
            foreach (var (n, at, to) in new[] { ("C_gallery", new Vector3(45.75f, 0, 287.35f), new Vector3(56f, 0, 287.5f)), ("cabinets", new Vector3(46.6f, 0, 287.6f), new Vector3(50.5f, 0, 289.7f)), ("D_hall", new Vector3(62.4f, 0, 287.5f), new Vector3(75f, 0, 287.5f)), ("door380", new Vector3(72.9f, 0, 287.0f), new Vector3(75f, 0, 287.5f)), ("back", new Vector3(60f, 0, 287.6f), new Vector3(45f, 0, 287.4f)), ("1_lock", new Vector3(58.6f, 0, 271.9f), new Vector3(55.4f, 0, 276.2f)), ("1_steel_door", new Vector3(56.2f, 0, 276.2f), new Vector3(58.4f, 0, 270.4f)), ("2_corridor", new Vector3(53.6f, 0, 274.7f), new Vector3(36f, 0, 275.05f)), ("3_pump_hall", new Vector3(27.6f, 0, 282.9f), new Vector3(37.2f, 0, 290f)), ("3_long_view", new Vector3(24.2f, 0, 288.7f), new Vector3(44f, 0, 287.2f)), ("3_pit", new Vector3(37.6f, -1.7f, 290.5f), new Vector3(30f, -1.7f, 289f)), ("4_transformers", new Vector3(58.4f, 0, 288.2f), new Vector3(57.6f, 0, 292.6f)), ("6_store", new Vector3(53.2f, 0, 283.3f), new Vector3(48f, 0, 280.2f)), ("7_room_380", new Vector3(77.3f, 0, 287.2f), new Vector3(95f, 0, 286f)),
                ("2_corridor_pipes", new Vector3(46.4f, 0, 274.2f), new Vector3(51.4f, 2.6f, 276.8f)), ("3_ceiling", new Vector3(24.4f, 0, 286f), new Vector3(33f, 4.2f, 286.2f)), ("3_header", new Vector3(39.6f, 0, 289.6f), new Vector3(33.4f, 1.3f, 290.8f)), ("3_pump_panel", new Vector3(41.9f, 0, 289.2f), new Vector3(40.9f, 1.5f, 292.5f)), ("5_locked_doors", new Vector3(65.9f, 0, 288.4f), new Vector3(69f, 2.4f, 283.6f)) })
            {
                var flat = new Vector3(to.x - at.x, 0, to.z - at.z); pm.Teleport(at, Quaternion.LookRotation(flat)); await Task.Delay(300);
                var cc = Object.FindAnyObjectByType<PlayerCameraController>(); typeof(PlayerCameraController).GetField("pitch", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(cc, to.y == at.y ? 0f : -Mathf.Atan2(to.y - at.y - 1.62f, flat.magnitude) * Mathf.Rad2Deg); await Task.Delay(400);   // looking up or down, as the mouse would
                string f = $"{folder}/game_{n}.png"; if (File.Exists(f)) File.Delete(f); ScreenCapture.CaptureScreenshot(f); for (int i = 0; i < 6; i++) await Frame(); log += $"{n} {Screen.width}x{Screen.height} eye {Camera.main.transform.position.y:0.00}; ";
            }
        }
        finally { ir.enabled = true; }
        return log;
    }
}
