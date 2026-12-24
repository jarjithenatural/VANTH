using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Threshold;
using Vanth.PostArtifact;

// Play Mode checks for what follows the seven fragments. Start from Citadel_Stage_02 (Link, Resume) or Citadel_Stage_03.
public static class PostArtifactTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";
    static void Set(string n, object v) => typeof(PlayerInputReader).GetField($"<{n}>k__BackingField", F).SetValue(ir, v);
    static void In(Vector2 move, bool jump = false, bool slide = false, bool run = false)
    {
        if (ir.enabled) ir.enabled = false;
        Set("Move", move); Set("CrouchHeld", slide); Set("SlideHeld", slide); Set("RunHeld", run); Set("LookDelta", Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static void Bind() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); }
    static async Task<bool> WaitScene(string name, float max)
    {
        float t = Time.realtimeSinceStartup;
        while (SceneManager.GetActiveScene().name != name || PostArtifactStage.Instance == null || Time.timeSinceLevelLoad < 0.2f) { if (Time.realtimeSinceStartup - t > max) return false; await Frame(); }
        Bind(); return true;
    }

    /// Seven fragments, the gate, the reveal (not before z 200), being caught once, the steel door, the travel.
    public static async Task<string> Link()
    {
        var sb = new StringBuilder(); Bind();
        ThresholdStage.SkipFirstSleep = true;
        var st = ThresholdStage.Instance; var link = Object.FindAnyObjectByType<PostArtifactLink>();
        sb.AppendLine($"link present {link != null}, no chaser before the fragments {Object.FindAnyObjectByType<Chaser>(FindObjectsInactive.Include) == null}  {Ok(link != null && !link.Revealed && Object.FindAnyObjectByType<Chaser>(FindObjectsInactive.Include) == null)}");
        foreach (var f in st.fragments) { f.Interact(); await Frame(); }
        await Secs(11.8f);
        sb.AppendLine($"gate open {st.gate.IsOpen}, stalker still there {st.stalker.gameObject.activeSelf}  {Ok(st.gate.IsOpen && st.stalker.gameObject.activeSelf)}");
        ir.enabled = false;
        pm.Teleport(new Vector3(0f, 0.05f, 175f), Quaternion.identity); await Secs(0.3f);
        float min = 99f; bool early = false;
        async Task Walk(float toZ, float max)
        {
            float t = Time.time;
            while (link && !link.Travelling && pm.SimulatedPosition.z < toZ && Time.time - t < max)
            {
                pm.transform.rotation = Quaternion.LookRotation(new Vector3(-pm.SimulatedPosition.x * 0.3f, 0f, 1f)); In(Vector2.up);
                if (link.Revealed && pm.SimulatedPosition.z < 199f) early = true;
                if (link.Revealed && link.Chaser) min = Mathf.Min(min, pm.SimulatedPosition.z - link.Chaser.transform.position.z);
                await Frame();
            }
            In(Vector2.zero);
        }
        await Walk(202f, 6f);
        sb.AppendLine($"revealed at {P(pm.SimulatedPosition)}, not early {!early}, stalker away {!st.stalker.gameObject.activeSelf}  {Ok(link.Revealed && !early && !st.stalker.gameObject.activeSelf)}");
        float t0 = Time.time; while (link.Catches == 0 && Time.time - t0 < 12f) { In(Vector2.zero); await Frame(); }
        await Secs(1.4f); ir.enabled = false;
        sb.AppendLine($"stood still: caught {link.Catches} after {Time.time - t0 - 1.4f:0.0} s, back at {P(pm.SimulatedPosition)}, chaser gone {!link.Revealed}  {Ok(link.Catches == 1 && Mathf.Abs(pm.SimulatedPosition.z - 175f) < 4f && !link.Revealed)}");
        min = 99f; await Walk(236f, 12f);
        sb.AppendLine($"normal pace to the door: closest {min:0.0} m, caught again {link.Catches - 1}, travelling {link.Travelling}, door shut {st.door.Shut}  {Ok(link.Travelling && st.door.Shut && link.Catches == 1)}");
        bool there = await WaitScene(PostArtifactSave.SceneName, 15f);
        sb.AppendLine($"in the chase {there}; the maze's own room 380 not entered {!ThresholdSave.Has(ThresholdSave.Flag.InRoom380)}, door crossed saved {ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)}  {Ok(there && !ThresholdSave.Has(ThresholdSave.Flag.InRoom380) && ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed))}");
        return sb.ToString();
    }

    /// Loading the maze scene with a save that belongs in the chase goes straight on.
    public static async Task<string> Resume()
    {
        bool there = await WaitScene(PostArtifactSave.SceneName, 20f);
        await Secs(0.5f);
        for (int i = 0; i < 300 && there && PostArtifactStage.Instance.Station == null; i++) await Frame(); await Secs(0.5f);
        return $"sent on to the chase {there}, at {(there ? P(pm.SimulatedPosition) : "-")}, checkpoint {PostArtifactSave.Checkpoint}, over {PostArtifactSave.Has(PostArtifactSave.Flag.ChaseOver)}  {Ok(there)}";
    }

    /// Long frames during a whole run: when, where, how long, and whether memory was being collected.
    public static async Task<string> Hitches(bool chaser)
    {
        await Fresh(); var sb = new StringBuilder(); var s = PostArtifactStage.Instance; if (!chaser) s.Chaser.body.gameObject.SetActive(false);
        var run = Route(false, false); float t0 = Time.time; int gc = System.GC.CollectionCount(0), n = 0, frames = 0; float real = Time.realtimeSinceStartup, start = real;
        while (!run.IsCompleted)
        {
            await Frame(); frames++;
            float now = Time.realtimeSinceStartup, d = now - real; real = now; int g = System.GC.CollectionCount(0);
            if (d > 0.04f) { n++; if (n <= 40) sb.Append($"[{Time.time - t0:0.0}s at {s.PlayerS:0} m: {d * 1000f:0} ms, gc {g - gc}] "); }
            gc = g;
        }
        return $"{n} long frames in {real - start:0.0} s, mean {frames / (real - start):0} fps\n{sb}\n{await run}";
    }

    /// Runs from a checkpoint, stops at a place, and writes down what the pursuer does (20 times a second).
    public static async Task<string> StopTrace(int cp, float seconds)
    {
        var sb = new StringBuilder(); await Fresh(cp); var s = PostArtifactStage.Instance; ir.enabled = false; float t0 = Time.time, next = 0f;
        var ps = typeof(Chaser).GetField("playerSpeed", F); var sl = typeof(Chaser).GetField("slack", F);
        while (Time.time - t0 < seconds + 3f && s.Catches == 0)
        {
            Vector3 to = s.Line.At(s.PlayerS + 3.5f) - pm.SimulatedPosition; to.y = 0f; pm.transform.rotation = Quaternion.LookRotation(to);
            In(Time.time - t0 < seconds ? Vector2.up : Vector2.zero);
            if (Time.time - t0 > seconds - 1f && Time.time > next) { next = Time.time + 0.05f; sb.AppendLine($"{Time.time - t0 - seconds:0.00}: gap {s.Gap:0.00} aim {s.Chaser.TargetGap:0.0} it {s.Chaser.Speed:0.0} reads {ps.GetValue(s.Chaser):0.0} slack {sl.GetValue(s.Chaser):0.00} player {pm.HorizontalSpeed:0.0} dist {Vector3.Distance(s.Chaser.transform.position, pm.SimulatedPosition):0.0}"); }
            await Frame();
        }
        In(Vector2.zero); ir.enabled = true; return sb + $"caught {s.Catches}";
    }

    /// Which air, grade, renderer and light the player is in now.
    static string Air()
    {
        var s = PostArtifactStage.Instance; var cam = Camera.main; var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); int r = (int)typeof(UnityEngine.Rendering.Universal.UniversalAdditionalCameraData).GetField("m_RendererIndex", F).GetValue(data);
        bool inside = Mathf.Approximately(s.Station.volume.weight, 1f) && s.chaseVolume.weight == 0f && r == 4 && Mathf.Approximately(RenderSettings.fogDensity, s.Station.fogDensity) && RenderSettings.ambientSkyColor.maxColorComponent < 0.001f, outside = s.Station.volume.weight == 0f && s.chaseVolume.weight == 1f && r == 3 && RenderSettings.fogDensity > 0.0104f;
        return $"air of the {(inside ? "station" : outside ? "chase" : "NEITHER")}: fog {RenderSettings.fogDensity:0.0000}, renderer {r}, lightmaps {LightmapSettings.lightmaps.Length} {LightmapSettings.lightmapsMode}, probes {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}, cameras {Camera.allCamerasCount}, listeners {Object.FindObjectsByType<AudioListener>().Length}, players {Object.FindObjectsByType<PlayerMovement>().Length}, preview off {!s.Station.preview.activeInHierarchy}, route on {s.chaseRoute.gameObject.activeSelf}  {Ok((s.Chasing ? outside : inside) && Camera.allCamerasCount == 1 && Object.FindObjectsByType<PlayerMovement>().Length == 1 && !s.Station.preview.activeInHierarchy)}";
    }

    /// A clean start inside one Play session: reload the chase with the given saved checkpoint.
    static async Task Fresh(int cp = 0)
    {
        PostArtifactSave.Clear(); if (cp > 0) PostArtifactSave.SetCheckpoint(cp);
        var old = PostArtifactStage.Instance; SceneManager.LoadScene(PostArtifactSave.SceneName);
        while (PostArtifactStage.Instance == null || PostArtifactStage.Instance == old || PostArtifactStage.Instance.Station == null || Time.timeSinceLevelLoad < 0.15f) await Frame();
        await Frame(); await Frame(); Bind();
    }

    /// Everything in the chase scene, one after the other in one Play session.
    public static async Task<string> Pace() { await Fresh(); return await Route(); }
    public static async Task<string> Rest()
    {
        var sb = new StringBuilder();
        await Fresh(); sb.Append(await Route(true, false));
        await Fresh(); sb.Append(await Caught());
        var at = new[] { new Vector3(0, 0, 73), new Vector3(8, 0, 118), new Vector3(30, 0, 160), new Vector3(35, 0, 199), new Vector3(58, 0, 214) };
        PostArtifactStage s;
        for (int cp = 1; cp <= 5; cp++)
        {
            await Fresh(cp); s = PostArtifactStage.Instance; await Frame(); await Frame();
            sb.AppendLine($"continue from checkpoint {cp}: at {P(pm.SimulatedPosition)}, chasing {s.Chasing}, gap {s.Gap:0.0}  {Ok(s.Chasing && Vector3.Distance(pm.SimulatedPosition, at[cp - 1]) < 2f && s.Gap > 12f)}");
        }
        foreach (int cp in new[] { 5, 6, 7 })   // 5: a save from the first block version, now on the wrong side of the shut door
        {
            PostArtifactSave.Clear(); PostArtifactSave.Add(PostArtifactSave.Flag.ChaseOver); PostArtifactSave.SetCheckpoint(cp);
            SceneManager.LoadScene(PostArtifactSave.SceneName); await Frame(); await Frame(); while (PostArtifactStage.Instance == null || PostArtifactStage.Instance.Station == null) await Frame(); await Secs(0.8f); s = PostArtifactStage.Instance; Bind();
            Vector3 home = cp == 7 ? new Vector3(78f, 0f, 287.5f) : new Vector3(58f, 0f, 274.9f);
            sb.AppendLine($"continue after the chase (saved {cp}): at {P(pm.SimulatedPosition)}, door shut {s.memoryDoor && s.memoryDoor.Shut}, no chase {!s.Chasing}, falls {s.checkpoints.RespawnCount}  {Ok(!s.Chasing && s.memoryDoor.Shut && s.checkpoints.RespawnCount == 0 && pm.IsGrounded && Vector3.Distance(pm.SimulatedPosition, home) < 0.3f)}");
            sb.AppendLine("    " + Air());
        }
        return sb.ToString();
    }

    static bool StopRoute; static float HoldAt = -1f, HoldFor, HeldGap, HeldAt;
    public static bool Trace; static float nextTrace;
    public static async Task<string> TraceRun(bool run) { Trace = true; await Fresh(); try { return await Route(run, false); } finally { Trace = false; } }
    /// Normal pace, sprinting, and normal pace held to 30 frames a second: the scenes must be the same in all three.
    public static async Task<string> Three()
    {
        var sb = new StringBuilder();
        foreach (var (fps, run) in new[] { (60, false), (60, true), (144, false), (30, false), (30, true) })
            sb.Append($"--- {fps} fps, {(run ? "sprint" : "normal")}: ").Append(await Steady(fps, async () => { await Fresh(); return await Route(run, false); }));
        return sb.ToString();
    }

    /// Fixed time steps: the editor's own pauses (it runs behind other windows here) cannot disturb the result, and it runs faster than real time.
    static async Task<string> Steady(int fps, System.Func<Task<string>> body)
    { Time.captureDeltaTime = 1f / fps; try { return await body(); } finally { Time.captureDeltaTime = 0f; } }
    public static Task<string> CaughtSteady() => Steady(60, Caught);
    public static Task<string> RestSteady() => Steady(60, Rest);
    public static Task<string> PaceSteady() => Steady(60, Pace);
    public static Task<string> LinkSteady() => Steady(60, Link);

    /// The whole route with real movement input; run = sprint.
    public static async Task<string> Route(bool run = false, bool facility = true)
    {
        var sb = new StringBuilder(); Bind(); var s = PostArtifactStage.Instance;
        ir.enabled = false;
        try
        {
            float lh = s.Line.Nearest(new Vector3(30, 0, 196), 150f, 330f);
            float[] jumps = { s.Line.Nearest(new Vector3(0, 0, 46), 0, 100), s.Line.Nearest(new Vector3(30, 0, 174), 130, 260), s.Line.Nearest(new Vector3(44, 0, 199), lh, lh + 60) };
            float[] slides = { s.Line.Nearest(new Vector3(0, 0, 100), 60, 160), s.Line.Nearest(new Vector3(58, 0, 236), lh + 100) };
            var secMin = new float[s.sections.Length]; var secSum = new float[secMin.Length]; var secN = new int[secMin.Length]; for (int i = 0; i < secMin.Length; i++) secMin[i] = 99f;
            float near = 99f, top = 0f; bool lunge = false; int wall0 = s.Chaser.WallRuns; float lungeAt = 0f;
            bool[] done = new bool[jumps.Length]; int respawns = 0;
            float t0 = Time.time, min = 99f, max = 0f, minAt = 0f; int cp = -1;
            while (s && s.Chasing && !StopRoute && Time.time - t0 < 75f)
            {
                if (HoldAt > 0f && s.PlayerS >= HoldAt && (HeldGap < 0f || Time.time - HeldAt < HoldFor))
                { if (HeldGap < 0f) { HeldGap = s.Gap; HeldAt = Time.time; } In(Vector2.zero); await Frame(); if (s.Catches > 0) break; continue; }
                float ps = s.PlayerS, v = pm.HorizontalSpeed;
                Vector3 to = s.Line.At(ps + 3.5f) - pm.SimulatedPosition; to.y = 0f;
                if (to.sqrMagnitude > 0.01f) pm.transform.rotation = Quaternion.LookRotation(to);
                if (s.checkpoints.RespawnCount != respawns) { respawns = s.checkpoints.RespawnCount; for (int i = 0; i < done.Length; i++) if (jumps[i] > ps) done[i] = false; }
                bool j = false, sl = false;
                for (int i = 0; i < jumps.Length; i++) if (!done[i] && pm.IsGrounded && jumps[i] - ps < (i == 1 ? 1.4f : v * 0.3f) && jumps[i] > ps - 0.5f) { j = true; done[i] = true; }
                foreach (float q in slides) if (ps > q - 5f && ps < q + 2.4f) sl = true;
                In(Vector2.up, j, sl, run && !sl);
                if (s.Chaser.S > 0f) { if (s.Gap < min) { min = s.Gap; minAt = ps; } max = Mathf.Max(max, s.Gap); }
                if (Trace && Time.time > nextTrace) { nextTrace = Time.time + 0.5f; sb.Append($"[{ps:0} gap {s.Gap:0.0}/{s.Chaser.TargetGap:0.0} v {s.Chaser.Speed:0.0} pl {pm.HorizontalSpeed:0.0} fps {1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):0}] "); }
                if (s.Chaser.S > 0f)
                {
                    int k = 0; for (int i = 0; i < secMin.Length; i++) if (ps >= s.sections[i].fromS) k = i;
                    secMin[k] = Mathf.Min(secMin[k], s.Gap); secSum[k] += s.Gap; secN[k]++; top = Mathf.Max(top, s.Chaser.Speed);
                    near = Mathf.Min(near, Vector3.Distance(s.Chaser.transform.position, pm.SimulatedPosition));
                    if (s.Chaser.Lunging && !lunge) { lunge = true; lungeAt = ps; }
                }
                if (PostArtifactSave.Checkpoint != cp) { cp = PostArtifactSave.Checkpoint; sb.Append($"cp{cp} {Time.time - t0:0.0}s gap {s.Gap:0.0}; "); for (int i = 0; i < done.Length; i++) if (jumps[i] > ps) done[i] = false; }
                if (s.Catches > 3) break;
                await Frame();
            }
            In(Vector2.zero);
            sb.Append("\n"); for (int i = 0; i < secMin.Length; i++) sb.Append($"{s.sections[i].name} aim {s.sections[i].gap:0.0} got {secSum[i] / Mathf.Max(1, secN[i]):0.0} (min {secMin[i]:0.0}); ");
            sb.AppendLine($"\nlunge {lunge} at {lungeAt:0} m, wall runs {s.Chaser.WallRuns - wall0}, closest in space {near:0.0} m, top speed {top:0.0}  {Ok(lunge && s.Chaser.WallRuns > wall0 && near < 4.5f)}");
            sb.AppendLine($"\n{(run ? "sprint" : "normal pace")}: {Time.time - t0:0.0} s, gap {min:0.0} (at {minAt:0} m) .. {max:0.0} m, caught {s.Catches}, falls {s.checkpoints.RespawnCount - s.Catches}, at {P(pm.SimulatedPosition)}  {Ok(!s.Chasing && s.Catches == 0 && s.checkpoints.RespawnCount == 0)}");
            if (!facility) return sb.ToString();
            sb.AppendLine("as the door falls: " + s.Station.volume.weight.ToString("0.00")); await Secs(5.5f); sb.AppendLine(Air());
            sb.AppendLine($"route switched off {!s.chaseRoute.gameObject.activeSelf}  {Ok(!s.chaseRoute.gameObject.activeSelf)}");
            sb.AppendLine($"door shut {s.memoryDoor.Shut}, saved over {s.Over}, chaser gone {!s.Chaser.gameObject.activeSelf}  {Ok(s.memoryDoor.Shut && s.Over && !s.Chaser.gameObject.activeSelf)}");
            pm.Teleport(new Vector3(58f, 0.05f, 273f), Quaternion.Euler(0f, 180f, 0f));
            float t = Time.time; while (Time.time - t < 1f) { In(Vector2.up); await Frame(); } In(Vector2.zero);
            sb.AppendLine($"cannot go back: stopped at z {pm.SimulatedPosition.z:0.0}  {Ok(pm.SimulatedPosition.z > 270f)}");
            foreach (var d in s.doors)
            {
                Vector3 f = -d.transform.forward, front = d.transform.position + f * 1.3f + Vector3.up * 0.05f; var look = Quaternion.LookRotation(-f);
                pm.Teleport(front, look); await Secs(0.3f); bool offered = s.interactor.Focus == d;
                d.Interact(); await Secs(d.accessible ? 1.9f : 0.2f); pm.Teleport(front + d.transform.right * 0.1f, look);
                t = Time.time; while (Time.time - t < 0.9f) { In(Vector2.up); await Frame(); } In(Vector2.zero);
                bool inside = Vector3.Dot(pm.SimulatedPosition - d.transform.position, f) < -1f; if (!offered) sb.Append("NOT OFFERED ");
                sb.AppendLine($"door {d.number}: opened {d.IsOpen}, walked in {inside}  {Ok(inside == (d.number == 380))}");
            }
            In(Vector2.zero); await Secs(0.2f); if (s.doors.Length > 0) { pm.Teleport(new Vector3(80f, 0.05f, 287.5f), Quaternion.identity); await Secs(0.2f); }
            sb.AppendLine($"room 380 saved after entering {PostArtifactSave.Has(PostArtifactSave.Flag.InRoom380)}, checkpoint {PostArtifactSave.Checkpoint}  {Ok(PostArtifactSave.Has(PostArtifactSave.Flag.InRoom380) && PostArtifactSave.Checkpoint == 7)}");
        }
        finally { In(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    /// Standing still is caught; the respawn leaves a fair head start; a fall into the void respawns too.
    public static async Task<string> Caught()
    {
        var sb = new StringBuilder(); Bind(); var s = PostArtifactStage.Instance; ir.enabled = false;
        try
        {
            float t0 = Time.time; while (s.Catches == 0 && Time.time - t0 < 14f) { In(Vector2.zero); await Frame(); }
            sb.AppendLine($"stood still at the start: caught {s.Catches} after {Time.time - t0:0.0} s  {Ok(s.Catches == 1)}");
            await Secs(1.6f); var busy = typeof(Vanth.Checkpoints.CheckpointManager).GetField("respawning", F); while ((bool)busy.GetValue(s.checkpoints)) await Frame(); ir.enabled = false;   // its fade runs in real time
            pm.Teleport(new Vector3(30f, 0.05f, 160f), Quaternion.identity);
            typeof(PostArtifactStage).GetField("<PlayerS>k__BackingField", F).SetValue(s, s.Line.Nearest(new Vector3(30, 0, 160), 130, 260));
            await Secs(0.3f);
            pm.Teleport(new Vector3(30f, -1f, 176.2f), Quaternion.identity);
            int n = s.checkpoints.RespawnCount; t0 = Time.time; while (s.checkpoints.RespawnCount == n && Time.time - t0 < 4f) await Frame();
            await Secs(0.5f);
            sb.AppendLine($"fell: back at {P(pm.SimulatedPosition)}, gap {s.Gap:0.0}  {Ok(Mathf.Abs(pm.SimulatedPosition.z - 160f) < 2f && s.Gap > 12f)}");
            // stopping in the middle of the run
            await Fresh(5); s = PostArtifactStage.Instance; ir.enabled = false; t0 = Time.time;
            while (Time.time - t0 < 2f) { pm.transform.rotation = Quaternion.identity; In(Vector2.up); await Frame(); }
            float t1 = Time.time; float g1 = s.Gap; while (s.Catches == 0 && Time.time - t1 < 9f) { In(Vector2.zero); await Frame(); }
            sb.AppendLine($"ran, then stopped with it {g1:0.0} m behind: caught {s.Catches} after {Time.time - t1:0.0} s  {Ok(s.Catches == 1 && Time.time - t1 < 6f && Time.time - t1 > 1.1f)}");
            // the same once it has settled at its closest distance; and a short stop, which must be forgiven
            foreach (float stop in new[] { 9f, 0.8f })
            {
                await Fresh(3); s = PostArtifactStage.Instance; ir.enabled = false; var run = Route(false, false); t0 = Time.time;
                HoldAt = s.Line.Nearest(new Vector3(50, 0, 199), 200, 330); HoldFor = stop; HeldGap = -1f;
                while (!run.IsCompleted && s.Catches == 0 && s.PlayerS < HoldAt + 30f) await Frame();
                float took = Time.time - HeldAt; int c = s.Catches; HoldAt = -1f;
                sb.AppendLine($"stopped {stop:0.0} s in the long hall with it {HeldGap:0.0} m behind: caught {c}, {took:0.0} s after stopping  {Ok(stop > 5f ? c == 1 && took > 1.1f && took < 6f : c == 0)}");
                StopRoute = true; await run; StopRoute = false; ir.enabled = false;
            }
        }
        finally { In(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }
}
