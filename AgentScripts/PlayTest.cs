using System;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;

// Automated play-test bot for VANTH_Suspended (Play Mode only). Drives the real PlayerMovement
// through PlayerInputReader's own fields (keyboard reader disabled while a test runs).
public static class PlayTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Vanth.Checkpoints.CheckpointManager cm; static float savedDepth;

    static void Setup()
    {
        pm = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
        ir = pm.GetComponent<PlayerInputReader>();
        ir.enabled = false;
        cm = UnityEngine.Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>(); if (cm) { savedDepth = cm.fallDepthBelowCheckpoint; cm.fallDepthBelowCheckpoint = 0f; } // bot teleports skip checkpoints
        SetInput(Vector2.zero, false, false);
    }
    static void Done() { SetInput(Vector2.zero, false, false); ir.enabled = true; if (cm) cm.fallDepthBelowCheckpoint = savedDepth; }

    static void SetInput(Vector2 move, bool crouch, bool jumpPress)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jumpPress) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static void SetVelocity(Vector3 v) => typeof(PlayerMovement).GetField("velocity", F).SetValue(pm, v);
    static void Yaw(float deg) => pm.transform.rotation = Quaternion.Euler(0, deg, 0);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Seconds(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }

    public static async Task<string> Run()
    {
        Setup(); var sb = new StringBuilder();
        try
        {
            pm.Teleport(new Vector3(0, 300, 40), Quaternion.identity); await Seconds(0.3f);
            float t0 = Time.time; Vector3 p0 = pm.SimulatedPosition;
            SetInput(new Vector2(0, 1), false, false);
            float tTop = -1;
            while (Time.time - t0 < 2f) { await Frame(); if (tTop < 0 && pm.HorizontalSpeed >= 12.5f) tTop = Time.time - t0; }
            sb.Append($"RUN: top speed {pm.HorizontalSpeed:0.0} m/s, reached 12.5 m/s in {tTop:0.00}s, covered {(pm.SimulatedPosition - p0).magnitude:0.0} m in 2s. ");
            SetInput(Vector2.zero, false, false); t0 = Time.time; p0 = pm.SimulatedPosition;
            while (pm.HorizontalSpeed > 0.1f && Time.time - t0 < 3f) await Frame();
            sb.Append($"STOP: {Time.time - t0:0.00}s, {(pm.SimulatedPosition - p0).magnitude:0.0} m. ");
            // Strafe/turn responsiveness: run then press D only.
            SetInput(new Vector2(0, 1), false, false); await Seconds(1f);
            SetInput(new Vector2(1, 0), false, false); t0 = Time.time;
            while (Vector3.Angle(new Vector3(pm.Velocity.x, 0, pm.Velocity.z), Vector3.right) > 10f && Time.time - t0 < 2f) await Frame();
            sb.Append($"TURN 90deg on ground: {Time.time - t0:0.00}s. ");
            // Jump distance at run speed on the flat.
            pm.Teleport(new Vector3(0, 300, 60), Quaternion.identity); SetInput(new Vector2(0, 1), false, false); await Seconds(1f);
            Vector3 j0 = pm.SimulatedPosition; SetInput(new Vector2(0, 1), false, true); await Frame(); await Frame();
            while (!pm.IsGrounded) await Frame();
            sb.Append($"JUMP at {pm.HorizontalSpeed:0.0} m/s: {(pm.SimulatedPosition - j0).z:0.0} m long.");
        }
        finally { Done(); }
        return sb.ToString();
    }

    public static async Task<string> Slide()
    {
        Setup(); var sb = new StringBuilder();
        try
        {
            pm.Teleport(new Vector3(0, 300, 190), Quaternion.identity); await Seconds(0.2f);
            SetInput(new Vector2(0, 1), false, false);
            while (pm.SimulatedPosition.z < 228f) await Frame();
            sb.Append($"approach {pm.HorizontalSpeed:0.0} m/s; ");
            SetInput(new Vector2(0, 1), true, false);
            float t0 = Time.time, minS = 999, maxS = 0; int slideFrames = 0, frames = 0; float stuckT = 0; float lastZ = pm.SimulatedPosition.z;
            float[] marks = { 264, 300, 334, 349, 371 }; int mi = 0;
            while (pm.SimulatedPosition.z < 378f && Time.time - t0 < 20f)
            {
                await Frame(); frames++;
                if (pm.IsSliding) slideFrames++;
                float s = pm.HorizontalSpeed; minS = Mathf.Min(minS, s); maxS = Mathf.Max(maxS, s);
                if (mi < marks.Length && pm.SimulatedPosition.z >= marks[mi]) { sb.Append($"z{marks[mi]}:{s:0.0}{(pm.IsSliding ? "S" : pm.IsCrouching ? "C" : "R")} "); mi++; }
                if (pm.SimulatedPosition.z - lastZ < 0.001f) stuckT += Time.deltaTime; lastZ = pm.SimulatedPosition.z;
            }
            sb.Append($"| hall exit z={pm.SimulatedPosition.z:0.0} y={pm.SimulatedPosition.y:0.00} in {Time.time - t0:0.0}s, speed min {minS:0.0} max {maxS:0.0}, sliding {100f * slideFrames / Mathf.Max(1, frames):0}% of frames, stuck {stuckT:0.00}s. ");
            SetInput(new Vector2(0, 1), false, false); await Seconds(0.6f);
            sb.Append($"After release: crouched={pm.IsCrouching} speed {pm.HorizontalSpeed:0.0}. ");
            // Standing (no crouch) into a gate must be blocked.
            pm.Teleport(new Vector3(0, 300, 250), Quaternion.identity); SetInput(new Vector2(0, 1), false, false); await Seconds(2f);
            sb.Append($"Standing run into gate stops at z={pm.SimulatedPosition.z:0.0} (gate front 263).");
        }
        finally { Done(); }
        return sb.ToString();
    }

    // Bot jumps whenever the ground 1.6 m ahead (along velocity) drops away.
    public static async Task<string> Jump()
    {
        Setup(); var sb = new StringBuilder();
        try
        {
            pm.Teleport(new Vector3(0, 285.95f, 378), Quaternion.identity); await Seconds(0.2f);
            SetInput(new Vector2(0, 1), false, false);
            float t0 = Time.time; int jumps = 0; bool wasGrounded = true;
            while (Time.time - t0 < 14f)
            {
                await Frame();
                var p = pm.SimulatedPosition;
                if (p.y < 240f) { sb.Append($"FELL near z={p.z:0.0}. guard trips {pm.TunnelGuardTrips} jumps {jumps}"); break; }
                if (pm.IsGrounded && !wasGrounded) sb.Append($"land z{p.z:0} y{p.y:0.0}; ");
                wasGrounded = pm.IsGrounded;
                // steer toward the next fragment's centre line
                float tx = p.z < 432 ? 0 : p.z < 452 ? 2 : p.z < 472 ? -1.5f : p.z < 494 ? 1 : 0; // aim at the NEXT fragment once past mid-platform
                Vector3 to = new Vector3(tx - p.x, 0, 12f);
                Yaw(Quaternion.LookRotation(to).eulerAngles.y);
                if (pm.IsGrounded)
                {
                    Vector3 dir = new Vector3(pm.Velocity.x, 0, pm.Velocity.z).normalized;
                    if (!Physics.Raycast(p + dir * 1.6f + Vector3.up * 0.5f, Vector3.down, 3f)) { SetInput(new Vector2(0, 1), false, true); jumps++; }
                }
                if (p.z > 530f && pm.IsGrounded) { sb.Append($"REACHED PLINTH z={p.z:0.0} y={p.y:0.0} after {jumps} jumps, {Time.time - t0:0.0}s. guard trips {pm.TunnelGuardTrips}"); break; }
            }
        }
        finally { Done(); }
        return sb.ToString();
    }

    // Bot surfs: looks along its velocity and strafes into the ramp (classic surf input).
    static async Task<string> SurfFrom(Vector3 start, float yaw, Vector3 startVel, float landMinZ, float landY, float timeout)
    {
        var sb = new StringBuilder();
        pm.Teleport(start, Quaternion.Euler(0, yaw, 0)); SetVelocity(startVel);
        float t0 = Time.time, maxS = 0, surfT = 0; Vector3 last = start; string trail = "";  float nextLog = 0;
        while (Time.time - t0 < timeout)
        {
            await Frame();
            var v = pm.Velocity; var hv = new Vector3(v.x, 0, v.z);
            if (hv.sqrMagnitude > 1f) Yaw(Quaternion.LookRotation(hv).eulerAngles.y);
            Vector2 mv = Vector2.zero;
            if (pm.CurrentState == PlayerMovement.State.Surfing)
            {
                surfT += Time.deltaTime;
                Vector3 n = pm.SurfNormal; n.y = 0; n = -n.normalized; // into the ramp
                // Ramp control: press into the ramp hard when sliding down the face, ease off when climbing.
                Vector3 upSlope = Vector3.ProjectOnPlane(Vector3.up, pm.SurfNormal).normalized; float vUp = Vector3.Dot(v, upSlope);
                float k = Mathf.Clamp01(0.3f - vUp * 0.4f); // hold height on the face (skilled-player control)
                mv = new Vector2(Vector3.Dot(n, pm.transform.right), Vector3.Dot(n, pm.transform.forward)) * k;
            }
            SetInput(mv, false, false);
            maxS = Mathf.Max(maxS, pm.Velocity.magnitude);
            var p = pm.SimulatedPosition;
            if ((p - last).magnitude > 30f) { sb.Append($"RESPAWNED: last pos ({last.x:0.0},{last.y:0.0},{last.z:0.0}) surfing {surfT:0.0}s max {maxS:0.0}. trail: {trail}"); return sb.ToString(); }
            if (Time.time - t0 >= nextLog) { nextLog += 0.5f; trail += $"[{p.x:0},{p.y:0},{p.z:0} {pm.Velocity.magnitude:0} {pm.CurrentState.ToString()[0]}] "; }
            last = p;
            if (pm.IsGrounded && p.z >= landMinZ && Mathf.Abs(p.y - landY) < 1f) { sb.Append($"LANDED z={p.z:0.0} y={p.y:0.0} after {Time.time - t0:0.0}s, surfing {surfT:0.0}s, max speed {maxS:0.0} m/s. trail: {trail}"); return sb.ToString(); }
            if (p.y < landY - 25f) { sb.Append($"FELL at z={p.z:0.0} x={p.x:0.0} y={p.y:0.0}, surfing {surfT:0.0}s, max speed {maxS:0.0}. trail: {trail}"); return sb.ToString(); }
        }
        sb.Append($"TIMEOUT at {pm.SimulatedPosition}, max {maxS:0.0} trail: {trail}"); return sb.ToString();
    }

    public static async Task<string> Fin2() { Setup(); try { return await SurfFrom(new Vector3(-53f, 197f, 928f), 0f, new Vector3(0, 0, 14f), 1192f, 126f, 60f); } finally { Done(); } }
    public static async Task<string> Surf()
    {
        Setup();
        try
        {
            // Drop from the stepped tower edge onto Fin 1 (slightly right of the apex), then Fin 2 from the island.
            string a = await SurfFrom(new Vector3(3f, 270f, 597f), 0f, new Vector3(0, 0, 14f), 866f, 196f, 40f);
            string b = await SurfFrom(new Vector3(-47f, 197f, 928f), 0f, new Vector3(0, 0, 14f), 1192f, 126f, 40f);
            return "FIN1: " + a + "  FIN2: " + b;
        }
        finally { Done(); }
    }
}
