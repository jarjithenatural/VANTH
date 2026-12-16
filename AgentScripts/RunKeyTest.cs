using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Parkour.Player;
using Vanth.Threshold;

// The run key: hold, toggle, double-tap W, rebinding, and that running is exactly as fast as before.
// Drives the real keyboard device with Input System state events (the reader stays enabled). Open
// Citadel_Stage_02 (any level with an open corridor works), enter Play Mode, run Run(). Restores the run settings.
public static class RunKeyTest
{
    static PlayerMovement pm; static PlayerInputReader ir;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Hold(float s, params Key[] keys)
    {
        float t = Time.time + s;
        do { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys)); await Frame(); peak = Mathf.Max(peak, Speed()); } while (Time.time < t);
    }
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static float peak;
    static float Speed() { var v = pm.Velocity; v.y = 0f; return v.magnitude; }
    static float Peak() { float p = peak; peak = 0f; return p; }

    static async Task Start(Vector3 at, Vector3 dir)
    {
        await Hold(0.2f);
        pm.Teleport(at + Vector3.up * 0.05f, Quaternion.LookRotation(dir));
        await Hold(0.4f);
        peak = 0f;
    }

    public static async Task<string> Run()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        var st = Object.FindAnyObjectByType<Stalker>(); bool stOn = st && st.gameObject.activeSelf; if (st) st.gameObject.SetActive(false);
        var graph = Object.FindAnyObjectByType<MazeGraph>();
        var sb = new StringBuilder();
        Key keepKey = PlayerInputReader.RunKey; var keepMode = PlayerInputReader.CurrentRunMode; bool keepTap = PlayerInputReader.DoubleTapRun;
        // a long straight corridor: the maze's long axis at x = 8, heading +z
        Vector3 a = pm.SimulatedPosition, fwd = Vector3.forward; float bestRun = 0f;
        if (graph) for (int c = 0; c < graph.Count; c++) foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            Vector3 o = graph.Centre(c) + Vector3.up;
            float len = Physics.SphereCast(o, 0.5f, d, out var h, 200f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 200f;
            if (len > bestRun) { bestRun = len; a = graph.Centre(c); fwd = d; }
        }
        try
        {
            ir.enabled = true;
            var s = pm.settings;
            sb.AppendLine($"straight used: {bestRun:0} m clear from {a} heading {fwd}");
            sb.AppendLine($"settings: walk/run {s.runSpeed} m/s, sprint {s.sprintSpeed} m/s, crouch {s.crouchSpeed} m/s; run key {PlayerInputReader.RunKey}, mode {PlayerInputReader.CurrentRunMode}, double-tap {PlayerInputReader.DoubleTapRun}");

            // --- hold
            PlayerInputReader.SetRunKey(Key.LeftAlt); PlayerInputReader.SetRunMode(PlayerInputReader.RunMode.Hold); PlayerInputReader.SetDoubleTapRun(true);
            await Start(a, fwd);
            await Hold(1.2f, Key.W); float walk = Peak(); bool runW = ir.RunHeld;
            await Start(a, fwd);
            await Hold(1.6f, Key.W, Key.LeftAlt); float run = Peak(); bool runA = ir.RunHeld;
            await Hold(1.0f, Key.W); float after = Speed(); bool runAfter = ir.RunHeld;
            sb.AppendLine($"hold: W {walk:0.00} m/s (run {runW}); W+Alt {run:0.00} m/s (run {runA}); let go of Alt {after:0.00} m/s (run {runAfter})  {Ok(!runW && runA && !runAfter && run > walk + 1f)}");
            sb.AppendLine($"  top speeds against the settings: walk {walk:0.00} vs {s.runSpeed}, run {run:0.00} vs {s.sprintSpeed}  {Ok(Mathf.Abs(walk - s.runSpeed) < 0.3f && Mathf.Abs(run - s.sprintSpeed) < 0.3f)}");
            await Start(a, fwd);
            await Hold(1.0f, Key.LeftAlt); bool runStill = ir.RunHeld; float still = Speed();
            sb.AppendLine($"  Alt alone, standing: run {runStill}, speed {still:0.00}  {Ok(!runStill && still < 0.1f)}");
            await Start(a, fwd);
            await Hold(1.0f, Key.S, Key.LeftAlt); bool runBack = ir.RunHeld;
            sb.AppendLine($"  Alt walking backwards: run {runBack} (forward only, as the double tap)  {Ok(!runBack)}");

            // --- double tap
            await Start(a, fwd);
            await Hold(0.08f, Key.W); await Hold(0.08f); await Hold(1.2f, Key.W); bool dt = ir.RunHeld; float dtS = Peak();
            sb.AppendLine($"double-tap W on: run {dt}, {dtS:0.00} m/s  {Ok(dt && Mathf.Abs(dtS - s.sprintSpeed) < 0.3f)}");
            PlayerInputReader.SetDoubleTapRun(false);
            await Start(a, fwd);
            await Hold(0.08f, Key.W); await Hold(0.08f); await Hold(1.2f, Key.W); bool dtOff = ir.RunHeld;
            sb.AppendLine($"double-tap W off: run {dtOff}  {Ok(!dtOff)}");
            await Start(a, fwd);
            await Hold(1.2f, Key.W, Key.LeftAlt); bool keyWithTapOff = ir.RunHeld;
            sb.AppendLine($"  the key still runs with double-tap off: {keyWithTapOff}  {Ok(keyWithTapOff)}");
            PlayerInputReader.SetDoubleTapRun(true);

            // --- toggle
            PlayerInputReader.SetRunMode(PlayerInputReader.RunMode.Toggle);
            await Start(a, fwd);
            await Hold(0.3f, Key.W); await Hold(0.08f, Key.W, Key.LeftAlt); await Hold(1.2f, Key.W); bool tOn = ir.RunHeld; float tS = Peak();
            await Hold(0.08f, Key.W, Key.LeftAlt); await Hold(1.0f, Key.W); bool tOff = ir.RunHeld;
            sb.AppendLine($"toggle: tap Alt while walking -> run {tOn} ({tS:0.00} m/s); tap again -> run {tOff}  {Ok(tOn && !tOff)}");
            await Start(a, fwd);
            await Hold(0.08f, Key.LeftAlt); await Hold(0.8f); await Hold(1.2f, Key.W); bool tStand = ir.RunHeld;
            sb.AppendLine($"  tap Alt standing, then walk a moment later -> run {tStand}  {Ok(tStand)}");
            await Hold(0.6f); await Hold(1.0f, Key.W); bool tStop = ir.RunHeld;
            sb.AppendLine($"  stop for 0.6 s, walk on -> run {tStop} (a stop ends it)  {Ok(!tStop)}");
            PlayerInputReader.SetRunMode(PlayerInputReader.RunMode.Hold);

            // --- rebinding
            bool w = PlayerInputReader.SetRunKey(Key.W), sp = PlayerInputReader.SetRunKey(Key.Space), esc = PlayerInputReader.SetRunKey(Key.Escape), e = PlayerInputReader.SetRunKey(Key.E);
            sb.AppendLine($"rebinding to W {w}, Space {sp}, Escape {esc}, E {e}: refused; key still {PlayerInputReader.RunKey}  {Ok(!w && !sp && !esc && !e && PlayerInputReader.RunKey == Key.LeftAlt)}");
            bool q = PlayerInputReader.SetRunKey(Key.Q);
            await Start(a, fwd);
            await Hold(1.2f, Key.W, Key.Q); bool qRun = ir.RunHeld;
            await Hold(0.5f, Key.W, Key.LeftAlt); bool altNow = ir.RunHeld;
            sb.AppendLine($"rebound to Q {q}: W+Q runs {qRun}; W+Alt no longer runs {!altNow}  {Ok(q && qRun && !altNow)}");
            PlayerInputReader.ReloadRunSettings();
            sb.AppendLine($"  saved: after reload the key is {PlayerInputReader.RunKey}  {Ok(PlayerInputReader.RunKey == Key.Q)}");

            // --- Shift: crouch by default, run if chosen
            PlayerInputReader.SetRunKey(Key.LeftAlt);
            await Start(a, fwd);
            await Hold(0.8f, Key.W, Key.LeftShift); bool crouchShift = pm.IsCrouching, runShift = ir.RunHeld;
            await Hold(0.6f);
            sb.AppendLine($"Shift with Alt as the run key: crouch {crouchShift}, run {runShift}  {Ok(crouchShift && !runShift)}");
            PlayerInputReader.SetRunKey(Key.LeftShift);
            await Start(a, fwd);
            await Hold(1.2f, Key.W, Key.LeftShift); bool crouchShift2 = pm.IsCrouching, runShift2 = ir.RunHeld;
            await Hold(0.6f, Key.W, Key.C); bool slideC = pm.IsCrouching;
            sb.AppendLine($"Shift as the run key: crouch {crouchShift2}, run {runShift2}; C still crouches/slides {slideC}  {Ok(!crouchShift2 && runShift2 && slideC)}");
            PlayerInputReader.SetRunKey(Key.LeftAlt);

            // --- jump while running (the run carries into the air as before)
            await Start(a, fwd);
            await Hold(1.4f, Key.W, Key.LeftAlt); float before = Peak();
            await Hold(0.05f, Key.W, Key.LeftAlt, Key.Space); float peak = 0f, airSpeed = 0f;
            for (float t = Time.time + 1.2f; Time.time < t;) { await Hold(0f, Key.W, Key.LeftAlt); peak = Mathf.Max(peak, pm.SimulatedPosition.y - a.y); if (!pm.IsGrounded) airSpeed = Speed(); }
            sb.AppendLine($"running jump: {before:0.00} m/s on the ground, {airSpeed:0.00} m/s in the air, apex {peak:0.00} m  INFO");
            await Hold(0.5f);
        }
        finally
        {
            PlayerInputReader.SetRunKey(keepKey); PlayerInputReader.SetRunMode(keepMode); PlayerInputReader.SetDoubleTapRun(keepTap);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            if (st && stOn) st.gameObject.SetActive(true);
        }
        return sb.ToString();
    }
}
