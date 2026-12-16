using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;

// Play Mode checks for Citadel_Stage_01_TheThreshold: climbs (driven like a player), puzzles, revelation, exit.
public static class CitadelTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static PlayerCameraController look; static CitadelStage stage; static CheckpointManager cm; static CitadelLight lightRun;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    /// Air control changes speed by airAcceleration * runSpeed * wish per second, for as long as the key is held, and a
    /// held key lasts at least one frame (2.5 ticks at 40 fps). The share of full input that makes the change wanted
    /// (dv) within this frame, so the bot steers the same at any frame rate.
    static float FrameShare(float dv) { var s = pm.settings; return Mathf.Clamp01(dv / (s.airAcceleration * s.runSpeed * Mathf.Max(Time.deltaTime, 1f / s.tickRate))); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static Vector3 H(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.00},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); look = pm.GetComponent<PlayerCameraController>();
        stage = Object.FindAnyObjectByType<CitadelStage>(); cm = Object.FindAnyObjectByType<CheckpointManager>(); lightRun = Object.FindAnyObjectByType<CitadelLight>();
    }

    static void SetInput(Vector2 move, bool jump, bool crouch = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }

    static void Face(Vector3 point)
    {
        Vector3 eye = pm.SimulatedPosition + Vector3.up * 1.62f;
        Vector3 d = point - eye;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, H(d).magnitude) * Mathf.Rad2Deg;
        pm.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(PlayerCameraController).GetField("pitch", F).SetValue(look, pitch);
    }

    static string FocusName() { var it = Object.FindAnyObjectByType<Interactor>(); return it != null && it.Focus != null ? it.Focus.name : "none"; }

    static void FaceFlat(Vector3 dir) { if (H(dir).sqrMagnitude > 1e-4f) pm.transform.rotation = Quaternion.LookRotation(H(dir).normalized); }

    static async Task Go(Vector3 feet, Vector3 lookAt)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(H(lookAt - feet).sqrMagnitude > 0.01f ? H(lookAt - feet).normalized : Vector3.forward));
        for (float _tEnd = Time.time + 10f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false); Face(lookAt); await Frame(); }
    }

    /// Walk to a point on the same level (slowing near it).
    static async Task<bool> Walk(Vector3 target, float timeout = 20f)
    {
        float t0 = Time.time;
        while (Time.time - t0 < timeout)
        {
            Vector3 to = H(target - pm.SimulatedPosition);
            if (to.magnitude < 0.35f) break;
            FaceFlat(to);
            SetInput(new Vector2(0f, Mathf.Clamp(to.magnitude * 0.35f, 0.12f, 1f)), false);
            await Frame();
        }
        for (float _tEnd = Time.time + 15f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false); await Frame(); }
        return H(target - pm.SimulatedPosition).magnitude < 0.6f;
    }

    /// A hop as a player makes it with this movement (Quake-style: no speed can be gained in the air, but it can be
    /// shed at once by pulling back): a short run-up to the speed the gap needs, the jump, then steering and
    /// braking in the air to come down on the target.
    static async Task<(bool ok, Vector3 at)> Hop(Vector3 target, float timeout = 3f)
    {
        float g = pm.settings.gravity, v0 = pm.settings.JumpVelocity;   // the scene's own (tamed) jump, not the Firmament's
        for (float _tEnd = Time.time + 6f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false); await Frame(); }
        Vector3 fwd = H(target - pm.SimulatedPosition).normalized;
        FaceFlat(fwd);
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        float dy = target.y - pm.SimulatedPosition.y;
        float disc = v0 * v0 - 2f * g * dy;
        float tAir = disc > 0f ? (v0 + Mathf.Sqrt(disc)) / g : 0.4f;
        float need = H(target - pm.SimulatedPosition).magnitude / tAir;
        float t0 = Time.time;
        // run-up
        while (Time.time - t0 < 0.6f && pm.IsGrounded && Vector3.Dot(pm.Velocity, fwd) < need * 1.1f)
        { SetInput(new Vector2(0f, 1f), false); await Frame(); }
        SetInput(new Vector2(0f, 1f), true);
        bool left = false;
        while (Time.time - t0 < timeout)
        {
            await Frame();
            Vector3 q = pm.SimulatedPosition, v = pm.Velocity, to = H(target - q);
            if (!pm.IsGrounded) left = true;
            if (left && pm.IsGrounded) break;
            if (!left) { SetInput(new Vector2(0f, 1f), true); continue; }
            float d2 = v.y * v.y + 2f * g * (q.y - target.y);
            float tLeft = d2 > 0f ? Mathf.Max(0.04f, (v.y + Mathf.Sqrt(d2)) / g) : 0.04f;
            Vector3 wish = to / tLeft - H(v);
            Vector2 mv = wish.magnitude > 0.25f ? new Vector2(Vector3.Dot(wish.normalized, right), Vector3.Dot(wish.normalized, fwd)) : Vector2.zero;
            mv *= FrameShare(wish.magnitude);   // a key held for one frame acts for that whole frame: ask only for what is needed
            SetInput(mv, false);
        }
        for (float _tEnd = Time.time + 12f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false); await Frame(); }
        Vector3 p = pm.SimulatedPosition;
        bool ok = pm.IsGrounded && Mathf.Abs(p.y - target.y) < 0.3f && H(target - p).magnitude < 2.2f;
        if (ok) { await Walk(target, 2f); p = pm.SimulatedPosition; }
        return (ok, p);
    }

    static async Task<string> Climb(string name, Vector3 start, Vector3[] holds, int respawns0)
    {
        await Go(start, holds[0]);
        for (int i = 0; i < holds.Length; i++)
        {
            var (ok, at) = await Hop(holds[i]);
            if (!ok || cm.RespawnCount != respawns0) return $"FAIL {name}: hold {i}/{holds.Length - 1} target {P(holds[i])} landed {P(at)} respawns {cm.RespawnCount - respawns0} light {lightRun.Ember:0.00}";
        }
        return $"PASS {name}: {holds.Length} holds, light left {lightRun.Ember:0.00} burning={lightRun.Burning}";
    }

    // ------------------------------------------------------------------ public entry points
    public static string Info()
    {
        Bind();
        var g = GameFlow.Instance;
        return $"flow={g?.Current} pos={P(pm.SimulatedPosition)} cp={(cm.Current ? cm.Current.index : -1)} light={lightRun.Ember:0.00} burning={lightRun.Burning} zone={lightRun.CurrentZone} " +
               $"held=[{string.Join(",", stage.Held)}] set=[{string.Join(",", stage.IsSet)}] stone={stage.stone.Moved} lift={stage.lift.Lowered} panel={stage.panel.Open} door={stage.door.IsOpen} ended={stage.Ended} respawns={cm.RespawnCount}";
    }

    public static string Clear() { CitadelSave.Clear(); return "citadel progress cleared"; }

    public static async Task<string> Climbs()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            int r0 = cm.RespawnCount;
            // The gallery climb: stones along the right wall.
            var g = new Vector3[12];
            for (int k = 0; k <= 10; k++) g[k] = new Vector3((k % 2 == 0) ? 58.5f : 57.5f, -38.9f + k, 340f - 2.6f * k);
            g[11] = new Vector3(57.5f, -28f, 309f);
            sb.AppendLine(await Climb("gallery", new Vector3(57.5f, -40f, 344f), g, r0));

            // The shaft: 31 ledges round the walls, then the landing.
            Vector2[] ring =
            {
                new Vector2(-71.8f, 342.2f), new Vector2(-68f, 342.2f), new Vector2(-64.2f, 342.2f), new Vector2(-64.2f, 346f),
                new Vector2(-64.2f, 349.8f), new Vector2(-68f, 349.8f), new Vector2(-71.8f, 349.8f), new Vector2(-71.8f, 346f),
            };
            var s = new Vector3[32];
            for (int k = 0; k <= 30; k++) { var p = ring[(k + 2) % 8]; s[k] = new Vector3(p.x, 1.1f * (k + 1), p.y); }
            s[31] = new Vector3(-66f, 35.2f, 343.7f);
            r0 = cm.RespawnCount;
            sb.AppendLine(await Climb("shaft", new Vector3(-62f, 0f, 344f), s, r0));

            // The beam: walk it to its end, step off onto the hovering slab.
            r0 = cm.RespawnCount;
            await Go(new Vector3(-62f, 35.2f, 344f), new Vector3(0f, 35f, 344f));
            bool walked = await Walk(new Vector3(-4.6f, 35.2f, 344f), 25f);
            SetInput(new Vector2(0f, 0.3f), false);
            float t0 = Time.time;
            while (Time.time - t0 < 4f && !(pm.IsGrounded && pm.SimulatedPosition.y < 20f)) { await Frame(); SetInput(pm.SimulatedPosition.x < -3.5f ? new Vector2(0f, 0.3f) : Vector2.zero, false); }
            SetInput(Vector2.zero, false); await Secs(0.3f);
            var at = pm.SimulatedPosition;
            sb.AppendLine($"{Ok(walked && Mathf.Abs(at.y - 12f) < 0.3f && cm.RespawnCount == r0)} beam to slab: walked={walked} now {P(at)} respawns {cm.RespawnCount - r0}");

            // The throat: a running line along the middle, jumping the three voids.
            r0 = cm.RespawnCount;
            await Go(new Vector3(0f, 0f, 72f), new Vector3(0f, 0f, 170f));
            float[] edges = { 92f, 112f, 134f };
            int next = 0; t0 = Time.time; bool fell = false;
            while (Time.time - t0 < 20f && pm.SimulatedPosition.z < 166f)
            {
                var p = pm.SimulatedPosition;
                FaceFlat(Vector3.forward + new Vector3(-p.x * 0.1f, 0f, 0f));
                bool jump = next < edges.Length && pm.IsGrounded && p.z > edges[next] - 0.9f; // take off near the edge
                if (jump) next++;
                SetInput(new Vector2(0f, 1f), jump);
                typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, true); // running (double-tap W): the last void needs it in the Citadel
                await Frame();
                if (cm.RespawnCount != r0 || pm.SimulatedPosition.y < -3f) { fell = true; break; }
            }
            SetInput(Vector2.zero, false); typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, false);
            sb.AppendLine($"{Ok(!fell && pm.SimulatedPosition.z >= 166f)} throat run: reached {P(pm.SimulatedPosition)} voids jumped {next}/3 light {lightRun.Ember:0.00}");
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
        return sb.ToString();
    }

    public static async Task<string> Puzzles()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            // I: the stone, pushed from the hall side.
            await Go(new Vector3(-56.6f, -40f, 261.5f), stage.stone.FocusPoint);
            await Walk(new Vector3(-56.6f, -40f, 262.4f));
            Face(stage.stone.FocusPoint); await Frame(); await Frame();
            string f1 = FocusName();
            Interactor.SimulatePress = true; await Secs(8.5f);
            sb.AppendLine($"{Ok(stage.stone.Moved)} stone: focus='{f1}' moved={stage.stone.Moved} stone at {P(stage.stone.transform.position)}");
            await Go(new Vector3(-61.4f, -40f, 270f), stage.fragments[0].FocusPoint);
            Face(stage.fragments[0].FocusPoint); await Frame(); await Frame();
            string ff1 = FocusName();
            Interactor.SimulatePress = true; await Secs(1.5f);
            sb.AppendLine($"{Ok(stage.Held[0])} fragment I: focus='{ff1}' held={stage.Held[0]}");

            // II: the lever on the gallery, then the cage on the floor.
            await Go(new Vector3(57.5f, -28f, 307.4f), stage.lever.FocusPoint);
            Face(stage.lever.FocusPoint); await Frame(); await Frame();
            string fl = FocusName();
            Interactor.SimulatePress = true; await Secs(15f);
            sb.AppendLine($"{Ok(stage.lift.Lowered)} lever: focus='{fl}' lowered={stage.lift.Lowered} cage at {P(stage.lift.cage.position)}");
            await Go(new Vector3(47.3f, -40f, 286.8f), stage.fragments[1].FocusPoint);
            Face(stage.fragments[1].FocusPoint); await Frame(); await Frame();
            string ff2 = FocusName();
            Interactor.SimulatePress = true; await Secs(1.5f);
            sb.AppendLine($"{Ok(stage.Held[1])} fragment II: focus='{ff2}' held={stage.Held[1]}");

            // III: the odd panel from the walkway, then (route tested in Climbs) the fragment on the slab.
            await Go(new Vector3(-58.2f, 0f, 344f), stage.panel.FocusPoint);
            Face(stage.panel.FocusPoint); await Frame(); await Frame();
            string fp = FocusName();
            Interactor.SimulatePress = true; await Secs(5f);
            bool through = await Walk(new Vector3(-62.2f, 0f, 344f), 6f);
            sb.AppendLine($"{Ok(stage.panel.Open && through)} panel: focus='{fp}' open={stage.panel.Open} walked into the shaft={through} at {P(pm.SimulatedPosition)}");
            await Go(new Vector3(0f, 12f, 341.6f), stage.fragments[2].FocusPoint);
            Face(stage.fragments[2].FocusPoint); await Frame(); await Frame();
            string ff3 = FocusName();
            Interactor.SimulatePress = true; await Secs(1.5f);
            sb.AppendLine($"{Ok(stage.Held[2])} fragment III: focus='{ff3}' held={stage.Held[2]}");

            // The door: set the three, the revelation, the door sinks.
            await Go(new Vector3(0f, -16f, 462.6f), stage.door.FocusPoint);
            Face(stage.door.FocusPoint); await Frame(); await Frame();
            string fd = FocusName();
            Interactor.SimulatePress = true;
            float t0 = Time.time;
            bool sawReveal = false;
            while (Time.time - t0 < 70f && !stage.door.IsOpen) { await Frame(); sawReveal |= stage.Revealing; }
            sb.AppendLine($"{Ok(stage.door.IsOpen && sawReveal)} door: focus='{fd}' set=[{string.Join(",", stage.IsSet)}] revelation={sawReveal} open={stage.door.IsOpen} after {Time.time - t0:0}s");
            await Secs(17f); // the door reports open as it starts to sink (16 s)
            sb.AppendLine($"INFO revelation lines: {string.Join(" | ", CitadelStage.RevelationLines())}");
            sb.AppendLine($"INFO saved flags: {PlayerPrefs.GetInt("VANTH.Citadel.Flags")} checkpoint {PlayerPrefs.GetInt("VANTH.Citadel.Checkpoint")}");

            // Through the door and down: the threshold checkpoint, then walk the whole stair.
            await Go(new Vector3(0f, -16f, 463f), new Vector3(0f, -16f, 500f));
            bool inRoom = await Walk(new Vector3(0f, -16f, 486f), 12f);
            await Secs(0.5f);
            int cpIdx = cm.Current ? cm.Current.index : -1;
            sb.AppendLine($"{Ok(inRoom && cpIdx == 4)} through the door: room reached={inRoom} checkpoint={cpIdx}");
            float d0 = Time.time;
            bool down = await Walk(new Vector3(0f, -136f, 752f), 60f);
            sb.AppendLine($"{Ok(down)} descent walked in {Time.time - d0:0}s, at {P(pm.SimulatedPosition)}, fog {RenderSettings.fogDensity:0.0000}");
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
        return sb.ToString();
    }

    public static async Task<string> Exit()
    {
        Bind(); ir.enabled = false;
        try
        {
            // The way out is behind the Light Relay's seal and up through the Lantern Well (RelayTest and WellTest play
            // them; here the seal and the well's door are opened).
            var seal = Object.FindAnyObjectByType<RelaySeal>();
            if (seal != null) seal.SetOpenInstant();
            var well = Object.FindAnyObjectByType<LightWell>();
            var door = (MechanismStructure)well.structures[5]; door.SetLatchedInstant();
            float doorZ = door.parts[0].position.z - 5f;
            await Go(new Vector3(-20f, -102f, doorZ), new Vector3(-40f, -100f, doorZ));
            await Walk(new Vector3(-42f, -102f, doorZ), 8f);
            await Secs(1f);
            return $"{Ok(stage.Ended)} exit: ended={stage.Ended} done flag={CitadelSave.Has(CitadelSave.Flag.StageDone)}";
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
    }

    /// Light-out: stand in the throat's burn zone until the light dies; expect a respawn at the last checkpoint.
    public static async Task<string> LightOut()
    {
        Bind(); ir.enabled = false;
        try
        {
            cm.ResumeFrom(0); await Frame();
            int r0 = cm.RespawnCount, o0 = lightRun.OutCount;
            await Go(new Vector3(0f, 0f, 80f), new Vector3(0f, 0f, 120f));
            float t0 = Time.time;
            while (Time.time - t0 < 50f && lightRun.OutCount == o0) await Frame();
            await Secs(1f);
            return $"{Ok(lightRun.OutCount == o0 + 1 && cm.RespawnCount > r0)} light ran out after {Time.time - t0:0.0}s in the throat; respawned at {P(pm.SimulatedPosition)}; light now {lightRun.Ember:0.00}";
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
    }

    /// Renders from a pose (does not move the player).
    public static string Shot(string path, float x, float y, float z, float pitch, float yaw, float fov)
    {
        var src = Camera.main;
        if (src == null) return "no main camera";
        var go = new GameObject("TempShotCam");
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(src);
            var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0));
            cam.fieldOfView = fov;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            return path;
        }
        finally { Object.DestroyImmediate(go); }
    }
}

public static class CitadelTrace
{
    public static async System.Threading.Tasks.Task<string> HopTrace(float sx, float sy, float sz, float tx, float ty, float tz)
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); var ir = pm.GetComponent<PlayerInputReader>();
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Set(Vector2 m, bool j) { typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, m); typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero); if (j) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true); }
        async System.Threading.Tasks.Task Fr() { int f = Time.frameCount; while (Time.frameCount == f) await System.Threading.Tasks.Task.Yield(); }
        ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            Vector3 s = new Vector3(sx, sy + 0.05f, sz), t = new Vector3(tx, ty, tz);
            Vector3 d = t - s; d.y = 0;
            pm.Teleport(s, Quaternion.LookRotation(d.normalized));
            for (int i = 0; i < 20; i++) { Set(Vector2.zero, false); await Fr(); }
            Set(new Vector2(0, 1), true);
            for (int i = 0; i < 50; i++)
            {
                await Fr();
                var p = pm.SimulatedPosition; var v = pm.Velocity;
                if (i % 3 == 0) sb.AppendLine($"f{i} ({p.x:0.00},{p.y:0.00},{p.z:0.00}) v({v.x:0.0},{v.y:0.0},{v.z:0.0}) g={pm.IsGrounded} {pm.CurrentState}");
                Vector3 to = t - p; to.y = 0;
                if (to.sqrMagnitude > 0.01f) pm.transform.rotation = Quaternion.LookRotation(to.normalized);
                Set(to.magnitude > 0.45f ? new Vector2(0, 1) : Vector2.zero, false);
            }
        }
        finally { Set(Vector2.zero, false); ir.enabled = true; }
        return sb.ToString();
    }
}

public static class CitadelPose
{
    /// Put the player at a spot (so the stage's light/fog match it), wait, then render from a pose.
    public static async System.Threading.Tasks.Task<string> PutShot(float px, float py, float pz, string path, float x, float y, float z, float pitch, float yaw, float fov)
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>();
        pm.Teleport(new Vector3(px, py + 0.05f, pz), Quaternion.Euler(0f, yaw, 0f));
        float t = Time.time + 0.6f; while (Time.time < t) await System.Threading.Tasks.Task.Yield();
        return CitadelTest.Shot(path, x, y, z, pitch, yaw, fov);
    }
}

public static class CitadelGate
{
    /// In the Firmament: open the gate (as the ending does), walk into the dark between the doors.
    public static async System.Threading.Tasks.Task<string> Walk()
    {
        var passage = Object.FindAnyObjectByType<CitadelPassage>();
        if (passage == null) return "FAIL no CitadelPassage in this scene";
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); var ir = pm.GetComponent<PlayerInputReader>();
        var relay = Object.FindAnyObjectByType<Vanth.Relay.RelayRun>(); if (relay) relay.enabled = false;
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        void Set(Vector2 m) { typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, m); typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero); }
        ir.enabled = false;
        passage.OpenNow();
        var t = passage.transform;
        float t0 = Time.time;
        while (passage.OpenProgress < 1f && Time.time - t0 < 25f) await System.Threading.Tasks.Task.Yield();
        var dark = passage.darkness;
        string state = $"opened={passage.Opened} progress={passage.OpenProgress:0.00} darkness={(dark ? dark.activeSelf : false)} doorL={passage.doorL.localPosition}";
        Vector3 from = t.TransformPoint(new Vector3(0f, 185.1f, 100f)), to = t.TransformPoint(new Vector3(0f, 185f, 80f));
        pm.Teleport(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(to - from, Vector3.up).normalized));
        float t1 = Time.time;
        string scene0 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        while (Time.time - t1 < 6f && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == scene0) { if (pm) Set(new Vector2(0f, 0.5f)); await System.Threading.Tasks.Task.Yield(); }
        try { if (ir) { Set(Vector2.zero); ir.enabled = true; } } catch { }
        return $"{state} | entered={CitadelSave.HasProgress} scene now={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}";
    }
}
