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
using Vanth.District;
using Vanth.PostArtifact;

/// Hears what the player hears, also while the Editor is muted.
public class DistrictEar : MonoBehaviour { readonly List<float> l = new List<float>(); public bool on; void OnAudioFilterRead(float[] d, int c) { if (on) lock (l) l.AddRange(d); } public float[] Cut() { lock (l) { var a = l.ToArray(); l.Clear(); return a; } } }

/// The residential district, played the way a player does it. Ride: play Memory_Station first (or Citadel_Stage_03 with the save set aside). The rest: play Residential_District.
/// Places are the layout's metres (x east, y north), see ArtSource/Blender/District.
public static class DistrictTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static StringBuilder log; static int bad;
    static Vector3 W(float x, float y, float z = 0.9f) => new Vector3(y - 23.8f, z - 0.9f, 358.4f - x);
    static Vector2 L(Vector3 w) => new Vector2(358.4f - w.z, w.x + 23.8f);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float max) { max += Time.time; while (Time.time < max) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Press(Vector2 move) { if (ir) typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move); }
    static void Jump() => typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    static async Task<string> Play(System.Func<Task> body, float step = 0f)
    {
        log = new StringBuilder(); bad = 0; pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); ir.enabled = false; Time.captureDeltaTime = step;
        try { await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; Press(Vector2.zero); if (ir) ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    static async Task<bool> To(Vector3 goal, float secs = 14f, bool hop = false)
    {
        float t0 = Time.time, next = 0f, seen = t0, aside = -1f; var was = pm.SimulatedPosition; float turn = 1f; while (Time.time - t0 < secs)
        {
            var d = Vector3.ProjectOnPlane(goal - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.45f) { Press(Vector2.zero); return true; }
            if (Time.time - seen > 0.7f) { if ((pm.SimulatedPosition - was).magnitude < 0.25f) { aside = Time.time + 0.35f; turn = -turn; } was = pm.SimulatedPosition; seen = Time.time; }      // a stem in the way: one step to the side, as anyone would
            pm.transform.rotation = Quaternion.LookRotation(d); Press(Time.time < aside ? new Vector2(turn, 0.1f) : new Vector2(0, d.magnitude < 1.5f ? 0.4f : 1f)); if (hop && Time.time > next) { Jump(); next = Time.time + 0.15f; } await Frame();
        }
        Press(Vector2.zero); return false;
    }

    /// Into the station's lift, up, and out into the hall. Real time: every picture is measured.
    public static Task<string> Ride(string shots = "") => Play(async () =>
    {
        var power = StationPower.Instance; power.Restore(StationPower.Step.LiftOn); var lift = power.lift; pm.Teleport(new Vector3(100.9f, 0.03f, 287.5f), Quaternion.Euler(0, 90, 0)); await Secs(0.6f); lift.call.Interact(); Say(await Until(() => lift.Open > 0.99f, 8f), "the doors of the station's lift are open");
        Say(await To(new Vector3(104.2f, 0, 287.5f)), "walked into the car"); pm.transform.rotation = Quaternion.Euler(0, -90, 0); await Secs(0.4f); lift.panel.Interact(); Say(await Until(() => DistrictRide.Riding, 9f), "doors shut, the ride begins");
        var at = pm.SimulatedPosition; var eye = pm.GetComponentInChildren<Camera>().transform; float yaw = pm.transform.eulerAngles.y, t0 = Time.realtimeSinceStartup, last = t0, moved = 0f, jolt = 0f, eyeWas = eye.position.y, shot = 0f; int n = 0, i = 0; var slow = new List<(float ms, float at)>(); int pauses = 0; var why = new StringBuilder(); var meters = new[] { "CreateGraphicsPipelineImpl", "CreateGraphicsPipelineAsync", "CreateComputePipelineImpl", "CreateGpuProgram", "Shader.CreateGPUProgram", "Gfx.UploadTextureData", "Async.UploadMesh", "Mesh.UploadMeshData", "FastCookTriangleMesh", "StaticBatching.Combine", "Gfx.WaitForPresentOnGfxThread", "GC.Collect", "Shader.Parse", "Loading.UpdatePreloading", "Physics.Simulate" }.Select(q => (q, r: new Unity.Profiling.ProfilerRecorder(q, 2, Unity.Profiling.ProfilerRecorderOptions.StartImmediately | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame))).ToArray();
        while (DistrictRide.Riding && Time.realtimeSinceStartup - t0 < 70f)
        {
            await Frame(); n++; float now = Time.realtimeSinceStartup, ms = (now - last) * 1000f; last = now; if (ms > 465f && ms < 545f) pauses++;     // an Editor in the background pauses for half a second again and again, also when nobody moves
            else if (ms > 45f) { slow.Add((ms, now - t0)); if (ms > 90f) why.AppendLine($"     {ms:0} ms at {now - t0:0.0}: " + string.Join(", ", meters.Where(q => q.r.Valid && q.r.LastValue > 4000000).Select(q => $"{q.q} {q.r.LastValue / 1e6:0}"))); } if (!pm) { Say(false, "the player is gone"); return; }
            moved = Mathf.Max(moved, (pm.SimulatedPosition - at).magnitude); jolt = Mathf.Max(jolt, Mathf.Abs(eye.position.y - eyeWas)); eyeWas = eye.position.y; if (shots != "" && now - t0 > shot) { ScreenCapture.CaptureScreenshot(shots + "/ride_" + (i++).ToString("00") + ".png"); shot += 1.25f; }
        }
        float all = Time.realtimeSinceStartup - t0; Say(!DistrictRide.Riding, $"the ride took {all:0.0} s, {n / all:0} pictures a second"); foreach (var s in DistrictRide.Log) log.AppendLine("     " + s); log.Append(why); foreach (var q in meters) q.r.Dispose();
        Say(slow.All(s => s.ms < 120f), "pictures that took more than 45 ms: " + (slow.Count == 0 ? "none" : string.Join(", ", slow.Select(s => $"{s.ms:0} ms at {s.at:0.0} s"))) + $"; {pauses} pauses of the Editor itself"); Say(moved < 0.03f, $"the player was never moved ({moved * 1000f:0} mm), biggest step of the eyes in one picture {jolt * 1000f:0.0} mm");
        Say(SceneManager.sceneCount == 1 && SceneManager.GetActiveScene().name == DistrictStage.SceneName, "only the district is loaded: " + string.Join(", ", Enumerable.Range(0, SceneManager.sceneCount).Select(k => SceneManager.GetSceneAt(k).name)));
        var m = Object.FindAnyObjectByType<CheckpointManager>(); Say(m && m.Current && m.Current.index == 100, "begin again in the lift: " + (m && m.Current ? m.Current.name : "none")); Say(Object.FindObjectsByType<AudioListener>().Length == 1 && Object.FindObjectsByType<Camera>().Count(c => c.enabled) == 1, "one camera, one pair of ears");
        Say(pm.settings.runSpeed < 9.21f && pm.settings.sprintSpeed < 14.41f && !pm.settings.wallJumpEnabled, $"moves as in the station: {pm.settings.name}, walk {pm.settings.runSpeed}, run {pm.settings.sprintSpeed}"); Say(await To(W(70.9f, 124.5f)), "walked out of the car");
    });

    /// The same out of the real game: chase scene and station together, lift ready. Writes the save: set it aside first.
    public static async Task<string> Real()
    {
        PlayerPrefs.SetInt("VANTH.PostArtifact.Flags", 127); PlayerPrefs.SetInt("VANTH.PostArtifact.Checkpoint", 7); PlayerPrefs.Save(); SceneManager.LoadScene(PostArtifactSave.SceneName); await Frame(); await Frame(); float t = Time.realtimeSinceStartup;
        while (!PostArtifactStage.Instance || !StationPower.Instance || Time.timeSinceLevelLoad < 1.5f) { if (Time.realtimeSinceStartup - t > 20f) return "FAIL no scene"; await Frame(); }
        string first = await Ride(); return first + await Play(async () =>
        {
            Say(!DistrictStage.Preview && Vanth.Carry.Inventory.Keep, "the save counts"); Say(PlayerPrefs.GetInt("VANTH.PostArtifact.Flags") == 127, "the station's progress is still there"); var flow = Vanth.Flow.GameFlow.Instance; Say(flow && flow.Current == Vanth.Flow.GameFlow.State.Playing, "the game's frame came along: " + (flow ? flow.Current.ToString() : "none"));
            foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) log.AppendLine("     root " + g.name + (g.activeSelf ? "" : " (off)")); foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>()) log.AppendLine($"     volume {v.name} weight {v.weight:0.00}");
            await Secs(1f); Say(await To(W(70.9f, 118.5f)) && await To(W(70.9f, 112f)), "walked out into the open"); pm.Teleport(W(80f, 60f, -60f), Quaternion.identity); await Secs(1.6f); Say(pm.SimulatedPosition.y > -1f, $"fallen out of the world: begins again at {L(pm.SimulatedPosition):F1}");
        });
    }
    /// To the title in the middle of the ride, once while the district is still being read and once after the handover. Play Memory_Station.
    public static Task<string> Leave(float after) => Play(async () =>
    {
        SceneManager.LoadScene(StationRoot.SceneName); await Secs(1f); while (!StationPower.Instance) await Frame(); await Secs(0.5f); pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); ir.enabled = false; var power = StationPower.Instance; power.Restore(StationPower.Step.LiftOn); var lift = power.lift;
        pm.Teleport(new Vector3(100.9f, 0.03f, 287.5f), Quaternion.Euler(0, 90, 0)); await Secs(0.3f); lift.call.Interact(); await Until(() => lift.Open > 0.99f, 8f); Say(await To(new Vector3(104.2f, 0, 287.5f)), "in the car"); await Secs(0.4f); lift.panel.Interact(); Say(await Until(() => DistrictRide.Riding, 9f), "riding"); await Secs(after); var flow = Vanth.Flow.GameFlow.Instance;
        typeof(Vanth.Flow.GameFlow).GetMethod("Pause", F).Invoke(flow, null); float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 1f) await Frame(); Say(flow.Current == Vanth.Flow.GameFlow.State.Paused, "paused"); Say(flow.Choose("menu.totitle"), "to the title"); t = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != "VANTH_Suspended" && Time.realtimeSinceStartup - t < 20f) await Frame(); Say(SceneManager.GetActiveScene().name == "VANTH_Suspended" && SceneManager.sceneCount == 1, $"title after {Time.realtimeSinceStartup - t:0.0} s: " + string.Join(", ", Enumerable.Range(0, SceneManager.sceneCount).Select(k => SceneManager.GetSceneAt(k).name)));
        Say(!DistrictRide.Riding && !Object.FindAnyObjectByType<DistrictRide>() && !GameObject.Find("RideCrack") && Time.timeScale == 1f, "nothing of the ride is left"); ir = null;
    });

    static readonly (string n, float x, float y)[] Way = { ("hall", 70.9f, 124.5f), ("steps", 70.9f, 120f), ("door", 70.9f, 117.2f), ("pavement", 70.9f, 113.5f), ("yard", 80f, 105f), ("playground", 74f, 86f), ("past the swings", 71.5f, 69f), ("to the garages", 72f, 56f), ("along the garages", 48f, 51f), ("torn block", 34f, 56f), ("Linden Street", 33.5f, 38f), ("lookout", 55f, 25.5f), ("round the bus stop", 58f, 28.2f), ("back on the pavement", 67f, 26f), ("lookout east", 110f, 25f), ("corner", 146f, 34.5f), ("School Street", 153f, 50f), ("School Street, middle", 153f, 90f), ("before the shelter", 158f, 128f), ("shelter door", 166.6f, 132.5f) };
    /// On foot from the lift to the shelter's door.
    public static Task<string> Walk() => Play(async () =>
    {
        await Until(() => DistrictStage.Instance.lift.Opened, 15f); pm.Teleport(new Vector3(104.15f, 0.02f, 287.5f), Quaternion.Euler(0, -90, 0)); await Secs(0.4f);
        await Until(() => DistrictStage.Instance.lift.Opened, 15f); float t0 = Time.time; bool way = true;
        foreach (var w in Way) { bool ok = await To(W(w.x, w.y), 16f); way &= ok; Say(ok, $"{w.n}: {Time.time - t0:0} s, at {L(pm.SimulatedPosition):F1}, height {pm.SimulatedPosition.y + 0.9f:0.00}"); if (!ok) pm.Teleport(W(w.x, w.y, 14f), Quaternion.identity); }
        var m = Object.FindAnyObjectByType<CheckpointManager>(); Say(m.Current && m.Current.index == 103, "last place to begin again: " + m.Current.name);
        pm.Teleport(W(70.9f, 124.5f, 1f), Quaternion.identity); await Secs(0.3f); Say(await To(W(68.2f, 125f)) && await To(W(67.7f, 124.4f)) && await To(W(67.7f, 121f)) && await To(W(66.2f, 120f)) && await To(W(66.1f, 123.6f)) && await To(W(66.6f, 125.2f)), $"up the stairs to the second floor ({pm.SimulatedPosition.y + 0.9f:0.00})");
        Say(!await To(W(67.7f, 121.5f, 4f), 3f, true), $"the gate to the floors above holds ({L(pm.SimulatedPosition):F1}, {pm.SimulatedPosition.y + 0.9f:0.00})");
        pm.Teleport(W(66.3f, 125.3f, 1f), Quaternion.identity); await Secs(0.3f); Say(!await To(W(66.2f, 121f, 0f), 3f, true), $"the gate to the basement holds ({L(pm.SimulatedPosition):F1}, {pm.SimulatedPosition.y + 0.9f:0.00})");
        foreach (var (n, x, y, a, b) in new[] { ("the open garage", 70f, 50f, 70f, 45f), ("the grocery", 140.1f, 42f, 140.1f, 50f) }) { pm.Teleport(W(x, y, 12f), Quaternion.identity); await Secs(1.4f); Say(await To(W(a, b), 5f), $"into {n}: height {pm.SimulatedPosition.y + 0.9f:0.00}"); }
    }, 1f / 60f);

    /// Doors that stay shut, the slide, things that give way, things that do not, low fences.
    public static Task<string> Things() => Play(async () =>
    {
        await Until(() => DistrictStage.Instance.lift.Opened, 15f); var act = Object.FindAnyObjectByType<Interactor>(); var cam = act.GetComponent<Camera>(); var pitch = typeof(PlayerCameraController).GetField("pitch", F); var view = pm.GetComponent<PlayerCameraController>();
        async Task Face(Vector3 p) { for (int i = 0; i < 4; i++) { var d = p - cam.transform.position; pm.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(d, Vector3.up)); pitch.SetValue(view, -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg); await Frame(); } }
        foreach (var d in Object.FindObjectsByType<LockedDoor>().OrderBy(d => d.name))
        {
            var foot = d.FocusPoint + d.transform.forward * 1.1f; Physics.Raycast(foot, Vector3.down, out var hit, 4f); pm.Teleport(hit.point + Vector3.up * 0.03f, Quaternion.identity); await Secs(0.35f); await Face(d.FocusPoint); await Secs(0.15f); bool seen = act.Focus == (object)d; d.Interact(); await Frame(); Say(seen && d.Tried == 1, $"{d.name}: can be tried and stays shut ({(seen ? "in reach" : "not in focus: " + act.Focus)})");
        }
        var slide = Object.FindAnyObjectByType<PlaygroundSlide>(); pm.Teleport(slide.up[0] + Vector3.up * 0.05f, Quaternion.identity); await Secs(0.4f); await Face(slide.FocusPoint); await Secs(0.1f); Say(act.Focus == (object)slide, "the slide can be used from its ladder: " + act.Focus); slide.Interact(); float t0 = Time.time, high = 0f; Vector3 eye = cam.transform.position; float step = 0f;
        while (PlaygroundSlide.Riding && Time.time - t0 < 20f) { await Frame(); high = Mathf.Max(high, pm.transform.position.y); step = Mathf.Max(step, (cam.transform.position - eye).magnitude); eye = cam.transform.position; } Say(slide.Rides == 1 && pm.enabled, $"up and down in {Time.time - t0:0.0} s, fastest {slide.Fastest:0.0} m/s, {high - slide.up[0].y:0.0} m high, longest step of the eyes {step * 100f:0} cm"); await Secs(0.4f);
        Say((pm.SimulatedPosition - slide.down[slide.down.Length - 1]).magnitude < 0.6f && await To(slide.down[slide.down.Length - 1] + Vector3.ProjectOnPlane(slide.down[slide.down.Length - 1] - slide.down[0], Vector3.up).normalized * 3f, 3f), $"stands free after it and walks on: {L(pm.SimulatedPosition):F1}, end of the slide {L(slide.down[slide.down.Length - 1]):F1}");
        // all round the slide: running and jumping against it must never leave the player under it
        int stuck = 0; var mid = Vector3.Lerp(slide.up[0], slide.down[slide.down.Length - 1], 0.5f); for (int i = 0; i < 16; i++) { float a = i * 22.5f * Mathf.Deg2Rad; var from = mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.5f; Physics.Raycast(from + Vector3.up * 8f, Vector3.down, out var h, 20f); pm.Teleport(h.point + Vector3.up * 0.05f, Quaternion.identity); await Secs(0.1f); await To(mid, 1.4f, i % 2 == 1); await To(h.point, 3f, true); if (Vector3.ProjectOnPlane(pm.SimulatedPosition - mid, Vector3.up).magnitude < 3f) { stuck++; log.AppendLine($"     from {L(h.point):F1}: stays at {L(pm.SimulatedPosition):F1}, {pm.SimulatedPosition.y + 0.9f:0.00}"); } } Say(stuck == 0, $"16 runs into the slide, {stuck} times held fast");
        // light things
        int moved = 0, all = 0; foreach (var k in Object.FindObjectsByType<LooseThing>().GroupBy(q => q.name.Split('_')[1]).OrderBy(q => q.Key))
        {
            float best = 0f; string where = ""; foreach (var q in k.Take(3)) { var c = q.GetComponent<Collider>().bounds.center; float was = 0f; for (int side = 0; side < 4 && was < 0.25f; side++) { var dir = Quaternion.Euler(0, side * 90f + 20f, 0) * Vector3.forward; if (!Physics.Raycast(c - dir * 2f + Vector3.up * 1.2f, Vector3.down, out var h, 3.5f)) continue; if (Physics.CheckCapsule(h.point + Vector3.up * 0.5f, h.point + Vector3.up * 1.4f, 0.38f)) continue; var at = q.transform.position; pm.Teleport(h.point + Vector3.up * 0.03f, Quaternion.LookRotation(dir)); await Secs(0.1f); Press(new Vector2(0, 1)); await Secs(0.55f); Press(Vector2.zero); await Secs(0.35f); was = Vector3.ProjectOnPlane(q.transform.position - at, Vector3.up).magnitude; } if (was > best) { best = was; where = L(c).ToString("F0"); } }
            all++; if (best > 0.15f) moved++; Say(best > 0.15f, $"{k.Key} ({k.Count()}): pushed {best:0.0} m at {where}");
        }
        await Secs(2f); int lost = Object.FindObjectsByType<LooseThing>().Count(q => q.transform.position.y < -14f), awake = Object.FindObjectsByType<LooseThing>().Count(q => !q.Body.isKinematic && !q.Body.IsSleeping()); Say(lost == 0, $"{Object.FindObjectsByType<LooseThing>().Length} light things, none lost, {awake} still moving");
        foreach (var (n, x, y, a, b) in new[] { ("the low rail before No. 14", 83f, 112.4f, 83f, 118f), ("the green fence", 34f, 112f, 34f, 122f), ("the railing of the lookout", 100f, 25f, 100f, 18f), ("a parked car", 56f, 107.5f, 56f, 114f), ("a street lamp", 78f, 30f, 78f, 37f) }) { pm.Teleport(W(x, y, 12f), Quaternion.identity); await Secs(1.2f); bool got = await To(W(a, b), 2.2f); log.AppendLine($"     against {n}: ends at {L(pm.SimulatedPosition):F1}{(got ? " (went through or round)" : "")}"); }
    }, 1f / 60f);

    /// Every light thing of a kind, pushed from the free sides: how far, how fast.
    public static Task<string> Shove(string kind, int most = 12) => Play(async () =>
    {
        foreach (var q in Object.FindObjectsByType<LooseThing>().Where(q => q.name.Contains("_" + kind + "_")).OrderBy(q => q.name).Take(most))
        {
            var c = q.GetComponent<Collider>().bounds; string t = ""; for (int side = 0; side < 4; side++)
            {
                var dir = Quaternion.Euler(0, side * 90f + 20f, 0) * Vector3.forward; if (!Physics.Raycast(c.center - dir * 1.5f + Vector3.up * 1.2f, Vector3.down, out var h, 3.5f) || h.rigidbody) { t += " nofloor"; continue; } if (Physics.CheckCapsule(h.point + Vector3.up * 0.55f, h.point + Vector3.up * 1.4f, 0.38f)) { t += " blocked"; continue; }
                var at = q.transform.position; float top = 0f; pm.Teleport(h.point + Vector3.up * 0.03f, Quaternion.LookRotation(dir)); await Secs(0.1f); int n = q.Pushed; Press(new Vector2(0, 1)); for (float e = Time.time + 0.6f; Time.time < e;) { await Frame(); top = Mathf.Max(top, q.Body.linearVelocity.magnitude); } Press(Vector2.zero); await Secs(0.3f); t += $" {Vector3.ProjectOnPlane(q.transform.position - at, Vector3.up).magnitude:0.00}m/{q.Pushed - n}x/{top:0.0}";
            }
            log.AppendLine($"     {q.name} at {L(c.center):F1} size {c.size:F2}:{t}");
        }
    }, 1f / 60f);

    /// What is heard, place by place, recorded into files and not to the speakers.
    public static Task<string> Sound(string folder) => Play(async () =>
    {
        var stage = DistrictStage.Instance; var amb = stage.GetComponentInChildren<DistrictAmbience>(); await Until(() => stage.lift.Opened, 30f); int ch = 2, hz = AudioSettings.outputSampleRate; var l = new float[0]; var ear = Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<DistrictEar>();
        Say(Object.FindObjectsByType<AudioListener>().Count(q => q.enabled) == 1, "one listener"); string Levels(IEnumerable<AudioSource> all) => string.Join(" ", all.Where(s => s.isPlaying && s.volume > 0.01f).Select(s => s.name.Replace("Bed_", "") + " " + s.volume.ToString("0.00")).Take(9));
        async Task Tape(float secs) { ear.Cut(); ear.on = true; await Secs(secs); ear.on = false; l = ear.Cut(); }
        var got = new Dictionary<string, float>(); try
        {
            foreach (var (n, x, y, z, yaw) in new[] { ("hall", 70.9f, 122.5f, .92f, 0f), ("cellar", 67.5f, 125f, .92f, 0f), ("door", 70.9f, 118.6f, .92f, -90f), ("courtyard", 80f, 80f, 6f, -90f), ("washing", 104f, 86f, 6f, 0f), ("garages", 65f, 38f, -2f, 90f), ("railing", 80f, 25f, -2f, -90f), ("school", 157f, 84f, 4f, 0f) })
            {
                var p = W(x, y, z); if (z != .92f && Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var h, 120)) p = h.point + Vector3.up * .05f; pm.Teleport(p, Quaternion.Euler(0, yaw, 0)); await Secs(1.6f); await Tape(6.5f);
                double e = 0; float peak = 0; foreach (var v in l) { e += v * v; peak = Mathf.Max(peak, Mathf.Abs(v)); } float rms = got[n] = 10 * Mathf.Log10((float)(e / Mathf.Max(1, l.Length)) + 1e-12f); log.AppendLine($"     {n}: {rms:0.0} dB, peak {peak:0.00}, inside {amb.Inside:0.00}, open {amb.Open:0.00} | {Levels(amb.GetComponentsInChildren<AudioSource>())}"); Keep(n);
            }
            var a = W(60, 84, 9); Physics.Raycast(a, Vector3.down, out var hit, 50); pm.Teleport(hit.point + Vector3.up * .05f, Quaternion.identity); await Secs(.8f); var way = To(W(46, 76), 5f); await Tape(4f); await way; Keep("steps_grass"); pm.Teleport(W(70.9f, 125.4f, .93f), Quaternion.identity); await Secs(.8f); way = To(W(70.9f, 112f), 5f); await Tape(4f); await way; Keep("steps_hall_out");
        }
        finally { Object.Destroy(ear); }
        void Keep(string name) { using var w = new System.IO.BinaryWriter(System.IO.File.Create($"{folder}/{name}.wav")); int bytes = l.Length * 2; w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(hz); w.Write(hz * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(bytes); foreach (var x in l) w.Write((short)Mathf.Clamp(x * 32767f, -32767f, 32767f)); }
        Say(got["railing"] > got["hall"] + 4 && got["courtyard"] > got["hall"] + 2, "loud at the railing, quiet in the hall"); Say(got.Values.All(v => v > -60 && v < -16), "nowhere silent, nowhere loud");
    });
    public static Task<string> Feet() => Play(async () =>
    {
        var stage = DistrictStage.Instance; var feet = stage.feet; await Until(() => stage.lift.Opened, 30f); var names = System.Enum.GetNames(typeof(DistrictFootsteps.Ground));
        foreach (var (n, x, y, x1, y1, want) in new[] { ("lift", 70.9f, 129.2f, 70.9f, 127.1f, 4), ("hall", 70.9f, 125f, 70.9f, 119f, 0), ("pavement", 86f, 113.6f, 97f, 113.6f, 0), ("yard, grass", 60f, 84f, 50f, 78f, 2), ("School Street", 156.5f, 62f, 156.5f, 74f, 1), ("Linden Street", 118f, 30f, 130f, 30f, 1) })
        {
            var p = W(x, y, .95f); if (y < 118 && Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var h, 120)) p = h.point + Vector3.up * .05f; pm.Teleport(p, Quaternion.identity); await Secs(0.7f); var was = feet.Played.ToArray(); int pud = feet.Puddles; await To(W(x1, y1), 4f); await Secs(.2f); var now = feet.Played.Select((v, i) => v - was[i]).ToArray();
            Say(now[want] > 0 && now[want] >= now.Sum() * .6f, $"{n}: " + string.Join(", ", now.Select((v, i) => (v, i)).Where(q => q.v > 0).Select(q => q.v + " " + names[q.i])) + $", {feet.Puddles - pud} in water");
        }
        // the nearest puddle to the entrance: a step in it splashes
        var best = Vector3.zero; float d = 1e9f; for (int j = 0; j < feet.map.height; j += 2) for (int i = 0; i < feet.map.width; i += 2) if (feet.map.GetPixel(i, j).g > .9f && feet.map.GetPixel(i + 3, j).g > .9f && feet.map.GetPixel(i, j + 3).g > .9f) { var q = new Vector3(feet.mapBox.x + i * .25f, 60, feet.mapBox.y + j * .25f); float r = (q - W(70.9f, 105f)).sqrMagnitude; if (r < d) { d = r; best = q; } }
        if (Physics.Raycast(best, Vector3.down, out var hh, 120)) { var l = L(hh.point); pm.Teleport(hh.point + new Vector3(-3, .3f, 0), Quaternion.identity); await Secs(.7f); int pud = feet.Puddles; await To(hh.point + new Vector3(3, 0, 0), 3f); Say(feet.Puddles > pud, $"puddle at ({l.x:0.0}, {l.y:0.0}): {feet.Puddles - pud} splashes"); }
        int lands = feet.Lands, jumps = feet.Jumps; Jump(); await Secs(1.4f); Say(feet.Jumps > jumps && feet.Lands > lands, "jump and landing are heard");
    });

    /// Running and jumping at every edge of the district, all around. Nothing may let the player out.
    public static Task<string> Edges(int part = 0, int of = 1) => Play(async () =>
    {
        // the outline of what can be walked on; pushed outwards from a few metres inside
        var P = new (float x, float y, float dx, float dy)[] { }; var list = new List<(float x, float y, float dx, float dy)>(); void Line(float x0, float y0, float x1, float y1, float dx, float dy, int n) { for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; list.Add((Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), dx, dy)); } }
        Line(8, 25, 172, 25, 0, -1, 34); Line(7.5f, 26, 7.5f, 34, -1, 0, 3); Line(173, 26, 173, 36, 1, 0, 3); Line(6, 36, 14, 46, -0.8f, 0.6f, 4); Line(17.5f, 40, 30, 47, 0, 1, 3); Line(31, 55, 31, 104, -1, 0, 12); Line(30.5f, 108, 30.5f, 116, -1, 0, 3); Line(31, 115, 39, 115, 0, 1, 3); Line(42, 115, 120, 115, 0, 1, 18); Line(120, 113, 120, 117, 1, 0.2f, 2);
        Line(124, 106, 132, 103, 0.8f, 0.7f, 4); Line(131, 60, 131, 100, 1, 0, 9); Line(47, 44, 82, 44, 0, 1, 1); Line(38, 38, 120, 38, 0, 1, 16); Line(120, 45, 130, 45, 0, 1, 3); Line(133, 41, 147, 41, 0, 1, 4); Line(163, 40, 163, 120, 1, 0, 16); Line(166, 38, 174, 38, 0.3f, 1, 3); Line(150, 60, 150, 144, -1, 0, 16); Line(151, 144, 163, 144, 0, 1, 5); Line(164, 124, 164, 129, 1, 0, 3); Line(164, 137, 164, 144, 1, 0, 3); Line(174, 128, 186, 122, 0.4f, -1, 4); Line(180, 128, 186, 140, 1, 0.1f, 4); Line(176, 138, 186, 143, 0.1f, 1, 4);
        bool Outside(Vector2 q, float h) => h < -13.5f || q.y < 21.9f || q.x < 3.5f || q.x > 189f || q.y > 147f && q.x > 28f || q.x < 27.8f && q.y > 52f || q.y > 118.2f && q.x < 147.5f && h > 0.2f && !(q.x > 65f && q.x < 73.5f) && !(q.x > 147.5f) || q.x > 134.3f && q.x < 145.7f && q.y > 57f && q.y < 101f || q.x > 176.5f && q.y > 40f && q.y < 118f || q.x > 176.2f && q.y < 62f;
        int tries = 0; var sb = new StringBuilder(); for (int i = part; i < list.Count; i += of)
        {
            var e = list[i]; for (int k = -1; k <= 1; k++)
            {
                if (!Physics.Raycast(W(e.x, e.y, 30f), Vector3.down, out var hit, 60f)) { Say(false, $"no ground at {e.x:0}, {e.y:0}"); continue; } if (hit.point.y + 0.9f > 9f) continue;
                var dir = Quaternion.Euler(0, k * 40f, 0) * new Vector3(e.dy, 0, -e.dx).normalized; pm.Teleport(hit.point + Vector3.up * 0.05f, Quaternion.LookRotation(dir)); await Secs(0.1f); float next = 0f; bool got = false; tries++;
                for (float t = Time.time + 1.6f; Time.time < t;) { pm.transform.rotation = Quaternion.LookRotation(dir); Press(new Vector2(0, 1)); if (Time.time >= next) { Jump(); next = Time.time + 0.14f; } await Frame(); if (Outside(L(pm.SimulatedPosition), pm.SimulatedPosition.y + 0.9f)) { got = true; break; } }
                Press(Vector2.zero); if (got) Say(false, $"from ({e.x:0.0}, {e.y:0.0}) turned {k * 40}: out at {L(pm.SimulatedPosition):F1}, height {pm.SimulatedPosition.y + 0.9f:0.0}");
            }
        }
        Say(bad == 0, $"{tries} runs with jumps at the edge");
    }, 1f / 30f);

    /// Every place a player can stand, on a net of 30 cm, on the ground and on things: from each there must be a way back to the street.
    public static string Traps(float climb = 1.0f)
    {
        var cap = Object.FindAnyObjectByType<PlayerMovement>().GetComponentInChildren<CapsuleCollider>(); float r = cap.radius * 0.96f, tall = cap.height; int mask = ~0; const float D = 0.3f; int nx = 625, ny = 420; Physics.SyncTransforms();
        var at = new List<(int i, int j, float h)>(); var cell = new Dictionary<int, List<int>>(); var hits = new RaycastHit[24];
        for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
        {
            float x = 4f + i * D, y = 22.2f + j * D; if (x > 188f || y > 146.5f) continue; int n = Physics.SphereCastNonAlloc(W(x, y, 30f), r * 0.6f, Vector3.down, hits, 60f, mask, QueryTriggerInteraction.Ignore); var l = new List<int>();
            var hs = new List<float>(); for (int k = 0; k < n; k++) if (hits[k].distance > 0f && hits[k].normal.y > 0.6f) hs.Add(hits[k].point.y); float probe = 30f; for (int k = 0; k < 6; k++) { if (!Physics.SphereCast(W(x, y, probe), r * 0.6f, Vector3.down, out var q, 60f, mask, QueryTriggerInteraction.Ignore)) break; if (q.normal.y > 0.6f) hs.Add(q.point.y); probe = q.point.y + 0.9f - r * 0.6f - 0.35f; }
            foreach (float h in hs.Distinct()) { var foot = W(x, y); foot.y = h; if (Physics.CheckCapsule(foot + Vector3.up * (r + 0.12f), foot + Vector3.up * (tall - r), r, mask, QueryTriggerInteraction.Ignore)) continue; if (l.Any(o => Mathf.Abs(at[o].h - h) < 0.1f)) continue; l.Add(at.Count); at.Add((i, j, h)); }
            if (l.Count > 0) cell[j * nx + i] = l;
        }
        int start = -1; float best = 9f; for (int k = 0; k < at.Count; k++) { float d = (new Vector2(4f + at[k].i * D, 22.2f + at[k].j * D) - new Vector2(120f, 30f)).magnitude; if (d < best) { best = d; start = k; } }
        List<int> Next(int a, bool back) { var o = new List<int>(); for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) if ((di != 0 || dj != 0) && cell.TryGetValue((at[a].j + dj) * nx + at[a].i + di, out var l)) foreach (int b in l) { float up = back ? at[a].h - at[b].h : at[b].h - at[a].h; if (up <= climb && up > -14f) o.Add(b); } return o; }
        bool[] Flood(bool back) { var seen = new bool[at.Count]; var q = new Queue<int>(); q.Enqueue(start); seen[start] = true; while (q.Count > 0) foreach (int b in Next(q.Dequeue(), back)) if (!seen[b]) { seen[b] = true; q.Enqueue(b); } return seen; }
        var reach = Flood(false); var home = Flood(true); var stuck = Enumerable.Range(0, at.Count).Where(k => reach[k] && !home[k]).ToList(); var sb = new StringBuilder($"{at.Count} places to stand, {reach.Count(v => v)} can be reached, {stuck.Count} without a way back\n"); var done = new HashSet<int>(); var set = new HashSet<int>(stuck); int shown = 0;
        foreach (int s0 in stuck) { if (done.Contains(s0)) continue; var q = new Queue<int>(); q.Enqueue(s0); done.Add(s0); var g = new List<int>(); while (q.Count > 0) { int a = q.Dequeue(); g.Add(a); foreach (int b in Next(a, false).Concat(Next(a, true))) if (set.Contains(b) && done.Add(b)) q.Enqueue(b); } if (shown++ < 25) sb.AppendLine($"  {g.Count} places round ({4f + g.Average(k => at[k].i) * D:0.0}, {22.2f + g.Average(k => at[k].j) * D:0.0}), height {g.Min(k => at[k].h) + 0.9f:0.0}..{g.Max(k => at[k].h) + 0.9f:0.0}"); }
        return sb.ToString();
    }

    /// From one place towards another with jumps: does the player get there?
    public static Task<string> Try(float x0, float y0, float x1, float y1, float h) => Play(async () => { pm.Teleport(W(x0, y0, h), Quaternion.identity); await Secs(0.6f); log.AppendLine($"     starts at {L(pm.SimulatedPosition):F1}, {pm.SimulatedPosition.y + 0.9f:0.00}"); bool ok = await To(W(x1, y1), 4f, true); log.AppendLine($"     {(ok ? "got there" : "did not get there")}: {L(pm.SimulatedPosition):F1}, {pm.SimulatedPosition.y + 0.9f:0.00}"); }, 1f / 60f);

    /// Pictures a second at places that show a lot.
    public static Task<string> Rate() => Play(async () =>
    {
        await Until(() => DistrictStage.Instance.lift.Opened, 15f); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
        foreach (var (n, x, y, tx, ty) in new[] { ("hall", 70.9f, 124f, 70.9f, 117f), ("entrance", 70.9f, 115f, 90f, 40f), ("yard", 98f, 99f, 40f, 64f), ("lookout", 80f, 25f, 90f, -100f), ("lookout back", 90f, 25f, 80f, 110f), ("street", 112f, 34.8f, 172f, 46f), ("School Street", 153f, 50f, 160f, 140f), ("shelter", 158f, 126f, 60f, 60f) })
        {
            Physics.Raycast(W(x, y, n == "hall" ? 2.5f : 30f), Vector3.down, out var hit, 60f); pm.Teleport(hit.point + Vector3.up * 0.03f, Quaternion.LookRotation(Vector3.ProjectOnPlane(W(tx, ty) - W(x, y), Vector3.up))); await Secs(0.5f); int f = Time.frameCount; float t = Time.realtimeSinceStartup; await Secs(1.6f); float r = (Time.frameCount - f) / (Time.realtimeSinceStartup - t); Say(r > 60f, $"{n}: {r:0} pictures a second");
        }
    });
}
