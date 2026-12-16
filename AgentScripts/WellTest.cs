using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Checkpoints;

// Play Mode checks for the Lantern Well (behind the Light Relay):
//  - Optics: every arrangement of the four turning panels, the carriage and the veil traced directly; each ring and
//    each lumen wakes in exactly the arrangements the design says, and the damaged panels behave as described.
//  - Play: the well climbed as a player (turn, wait, walk, hop), every structure woken and put to sleep again,
//    the permanent ones staying, and out through the door.
//  - Shortcuts: the gaps the light closes cannot be jumped (run, crouch-jump) while it is dark.
//  - Restore: the scene reloaded keeps every panel, carriage and permanent structure.
public static class WellTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static PlayerCameraController look; static CitadelStage stage; static LightWell well;
    static CheckpointManager cm;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static Vector3 H(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.00},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); look = pm.GetComponent<PlayerCameraController>();
        stage = Object.FindAnyObjectByType<CitadelStage>(); well = Object.FindAnyObjectByType<LightWell>(); cm = Object.FindAnyObjectByType<CheckpointManager>();
    }

    static void SetInput(Vector2 move, bool jump, bool crouch = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }

    static void Face(Vector3 point)
    {
        Vector3 eye = pm.SimulatedPosition + Vector3.up * pm.EyeHeight;
        Vector3 d = point - eye;
        pm.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(PlayerCameraController).GetField("pitch", F).SetValue(look, -Mathf.Atan2(d.y, H(d).magnitude) * Mathf.Rad2Deg);
    }

    static void FaceFlat(Vector3 dir) { if (H(dir).sqrMagnitude > 1e-4f) pm.transform.rotation = Quaternion.LookRotation(H(dir).normalized); }

    static async Task Go(Vector3 feet, Vector3 lookAt)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(H(lookAt - feet).sqrMagnitude > 0.01f ? H(lookAt - feet).normalized : Vector3.forward));
        for (int i = 0; i < 12; i++) { SetInput(Vector2.zero, false); Face(lookAt); await Frame(); }
    }

    static string FocusName() { var it = Object.FindAnyObjectByType<Interactor>(); return it != null && it.Focus != null ? it.Focus.name : "none"; }

    /// Stand at 'stand', look at the thing, press E once. Returns what was in focus.
    static async Task<string> Use(Interactable it, Vector3 stand)
    {
        await Go(stand, it.FocusPoint);
        for (int i = 0; i < 4; i++) { Face(it.FocusPoint); await Frame(); }
        string f = FocusName();
        Interactor.SimulatePress = true;
        await Frame(); await Frame();
        return f;
    }

    /// Press E on a panel until it reaches a notch (waiting out each turn, and an unstable panel's sag).
    static async Task<string> TurnTo(RelayMirror m, int notch, Vector3 stand)
    {
        string f = "";
        for (int guard = 0; guard < 12 && m.Index != notch; guard++)
        {
            f = await Use(m, stand);
            float t0 = Time.time;
            while ((m.Moving || m.Settling) && Time.time - t0 < 14f) await Frame();
            await Secs(0.2f);
        }
        return f;
    }

    /// Walk to a point (slowing near it). Returns whether it got there.
    static async Task<bool> Walk(Vector3 target, float timeout = 20f)
    {
        float t0 = Time.time;
        while (Time.time - t0 < timeout)
        {
            Vector3 to = H(target - pm.SimulatedPosition);
            if (to.magnitude < 0.35f) break;
            FaceFlat(to);
            SetInput(new Vector2(0f, Mathf.Clamp(to.magnitude * 0.35f, 0.15f, 1f)), false);
            await Frame();
        }
        for (int i = 0; i < 15; i++) { SetInput(Vector2.zero, false); await Frame(); }
        return H(target - pm.SimulatedPosition).magnitude < 0.7f && Mathf.Abs(pm.SimulatedPosition.y - target.y) < 0.6f;
    }

    /// A hop as a player makes it (as CitadelTest.Hop): a run-up to the speed the gap needs, the jump (optionally a
    /// crouch-jump, which lifts the feet), steering and braking in the air onto the target.
    static async Task<(bool ok, Vector3 at)> Hop(Vector3 target, bool crouchJump = false, float timeout = 3f)
    {
        float g = pm.settings.gravity, v0 = pm.settings.JumpVelocity;   // the scene's own (tamed) jump, not the Firmament's
        for (int i = 0; i < 6; i++) { SetInput(Vector2.zero, false); await Frame(); }
        Vector3 fwd = H(target - pm.SimulatedPosition).normalized;
        FaceFlat(fwd);
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        float dy = target.y - pm.SimulatedPosition.y;
        float disc = v0 * v0 - 2f * g * Mathf.Min(dy, 1.35f);
        float tAir = disc > 0f ? (v0 + Mathf.Sqrt(disc)) / g : 0.4f;
        float need = H(target - pm.SimulatedPosition).magnitude / tAir;
        float t0 = Time.time;
        // Run-up: an input in proportion to the speed the gap needs (ground speed settles at about 9 m/s * input).
        float runIn = Mathf.Clamp(need / 8.5f, 0.25f, 1f);
        while (Time.time - t0 < 0.9f && pm.IsGrounded && Vector3.Dot(pm.Velocity, fwd) < need * 0.95f)
        { SetInput(new Vector2(0f, runIn), false); await Frame(); }
        SetInput(new Vector2(0f, runIn), true, crouchJump);
        bool left = false;
        while (Time.time - t0 < timeout)
        {
            await Frame();
            Vector3 q = pm.SimulatedPosition, v = pm.Velocity, to = H(target - q);
            if (!pm.IsGrounded) left = true;
            if (left && pm.IsGrounded) break;
            if (!left) { SetInput(new Vector2(0f, runIn), true, crouchJump); continue; }
            float d2 = v.y * v.y + 2f * g * (q.y - target.y);
            float tLeft = d2 > 0f ? Mathf.Max(0.04f, (v.y + Mathf.Sqrt(d2)) / g) : 0.3f;
            // Steer as a player does: push on while short, nudge sideways, ease off (gently) only when well over.
            float alongErr = Vector3.Dot(to, fwd) - Vector3.Dot(H(v), fwd) * tLeft;
            float latErr = Vector3.Dot(to, right) - Vector3.Dot(H(v), right) * tLeft;
            float fIn = alongErr > 0.2f ? 1f : alongErr < -1.5f ? -0.3f : 0f;
            SetInput(new Vector2(Mathf.Clamp(latErr * 1.5f, -1f, 1f), fIn), false, crouchJump);
        }
        for (int i = 0; i < 12; i++) { SetInput(Vector2.zero, false); await Frame(); }
        Vector3 p = pm.SimulatedPosition;
        bool ok = pm.IsGrounded && Mathf.Abs(p.y - target.y) < 0.35f && H(target - p).magnitude < 2.2f;
        return (ok, p);
    }

    // ------------------------------------------------------------------ parts
    static RelayMirror M1 => well.mirrors[0];
    static RelayMirror S1 => well.mirrors[1];
    static RelayMirror M3 => well.mirrors[2];
    static RelayMirror S2 => well.mirrors[3];
    static RelayObstruction Car => well.carriages[0];
    static RelayLumen Post => well.lumens[0];
    static RelayLumen Vein => well.lumens[1];
    static RelayLumen VeilL => well.lumens[2];
    static SuspendedStructure Bridge => (SuspendedStructure)well.structures[0];
    static MaterializeStructure Steps => (MaterializeStructure)well.structures[1];
    static MechanismStructure Drawbridge => (MechanismStructure)well.structures[2];
    static MechanismStructure Veil => (MechanismStructure)well.structures[3];
    static LiftStructure Lift => (LiftStructure)well.structures[4];
    static MechanismStructure Door => (MechanismStructure)well.structures[5];

    /// The light a lumen took this frame (the tracer's per-frame maximum).
    static float Took(RelayLumen l)
    {
        int frame = (int)typeof(RelayLumen).GetField("frame", F).GetValue(l);
        return frame == Time.frameCount ? (float)typeof(RelayLumen).GetField("frameSum", F).GetValue(l) : 0f;
    }
    static void ClearLumens() { foreach (var l in well.lumens) typeof(RelayLumen).GetField("frame", F).SetValue(l, -1); }
    static string States() => string.Join("/", System.Array.ConvertAll(well.Optics.states, x => x.ToString()));

    static void Light() { if (!well.conduit.On) well.conduit.SetOnInstant(); }

    // ------------------------------------------------------------------ optics
    public static string Optics()
    {
        Bind();
        if (well == null) return "no LightWell in scene";
        Light();
        var sb = new StringBuilder();
        int[] keep = System.Array.ConvertAll(well.mirrors, x => x.Index); bool keepCar = Car.Moved;
        // ring/lumen -> the arrangements that wake it
        var wakes = new Dictionary<string, List<string>>();
        void Note(string k, string cfg) { if (!wakes.TryGetValue(k, out var l)) wakes[k] = l = new List<string>(); l.Add(cfg); }
        int total = 0; bool weakNeverLens = true;
        bool veilOpenPass = false;
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1) { Veil.SetLatchedInstant(); Physics.SyncTransforms(); veilOpenPass = true; }
            for (int a = 0; a < M1.yaws.Length; a++)
                for (int b = 0; b < S1.yaws.Length; b++)
                    for (int c = 0; c < M3.yaws.Length; c++)
                        for (int d = 0; d < S2.yaws.Length; d++)
                            for (int e = 0; e < 2; e++)
                            {
                                M1.SetIndexInstant(a); S1.SetIndexInstant(b); M3.SetIndexInstant(c); S2.SetIndexInstant(d); Car.SetMovedInstant(e == 1);
                                ClearLumens(); well.Trace(); total++;
                                string cfg = $"{a}{b}{c}{d}{e}{(veilOpenPass ? "o" : "c")}";
                                var st = well.Optics.states;
                                string[] rn = { "A", "B", "C" };
                                for (int i = 0; i < st.Length; i++) if (st[i] == RelayReceiver.State.Lit) Note("ring " + rn[i], cfg);
                                if (Took(Post) > 0f) Note("post", cfg);
                                if (Took(Vein) > 0f) Note("vein", cfg);
                                if (Took(VeilL) > 0f) Note("veil", cfg);
                                // A lens never wakes for the weak share alone: the post's light is always the weak share.
                                if (Took(Post) > 0f && Took(Post) >= well.Optics.wakePower) weakNeverLens = false;
                            }
        }
        string Desc(string k) => wakes.TryGetValue(k, out var l) ? $"{l.Count}" : "0";
        bool Only(string k, System.Func<string, bool> rule) => wakes.TryGetValue(k, out var l) && l.TrueForAll(c => rule(c)) && l.Count > 0;
        // Expected (indices: M1 a, S1 b, M3 c, S2 d, carriage e, veil o/c):
        //  post: a=2 (225).  ring A: a=2, b=0 (north), c=3 (157.5 sags to 135).  vein: a=2, b=2 (east).
        //  veil: a=2, b=2, d=7, closed.  ring B: a=2, b=2, d=7, open.  ring C: a=2, b=2, d=0, e=1.
        bool post = Only("post", c => c[0] == '2');
        bool ringA = Only("ring A", c => c[0] == '2' && c[1] == '0' && c[2] == '3');
        bool vein = Only("vein", c => c[0] == '2' && c[1] == '2');
        bool veil = Only("veil", c => c[0] == '2' && c[1] == '2' && c[3] == '7' && c[5] == 'c');
        bool ringB = Only("ring B", c => c[0] == '2' && c[1] == '2' && c[3] == '7' && c[5] == 'o');
        bool ringC = Only("ring C", c => c[0] == '2' && c[1] == '2' && c[3] == '0' && c[4] == '1');
        sb.AppendLine($"arrangements {total}: post {Desc("post")} {Ok(post)}, ring A {Desc("ring A")} {Ok(ringA)}, vein {Desc("vein")} {Ok(vein)}, veil {Desc("veil")} {Ok(veil)}, ring B {Desc("ring B")} {Ok(ringB)}, ring C {Desc("ring C")} {Ok(ringC)}");
        // (counts: post 3*4*8*2*2=384; ring A 8*2*2=32; vein 4*8*2*2=128; veil 4*2=8 (c only); ring B 4*2=8; ring C 4*2=8)
        bool counts = Desc("post") == "384" && Desc("ring A") == "32" && Desc("vein") == "128" && Desc("veil") == "8" && Desc("ring B") == "8" && Desc("ring C") == "8";
        sb.AppendLine($"  exact counts as designed: {Ok(counts)}; the weak share never reaches lens strength: {Ok(weakNeverLens)}");

        // The damaged panels, one at a time.
        M1.SetIndexInstant(2); S1.SetIndexInstant(0); M3.SetIndexInstant(3); ClearLumens(); well.Trace();
        var o = well.Optics;
        float mainP = o.rays[0].power, firstSplit = o.rays.Count > 1 ? o.rays[1].power : 0f;
        sb.AppendLine($"cracked M1 at 225: {o.rays.Count} rays, strengths {string.Join(",", o.rays.ConvertAll(r => r.power.ToString("0.00")))}; post took {Took(Post):0.00}  {Ok(o.rays.Count >= 3 && Mathf.Abs(Took(Post) - 0.34f) < 0.01f)}");
        M3.SetIndexInstant(2); well.Trace(); string sagWrong = States();
        M3.SetIndexInstant(3); well.Trace(); string sagRight = States();
        sb.AppendLine($"unstable M3: set at 135 it sags to 112.5 (rings {sagWrong}); set at 157.5 it sags to 135 (rings {sagRight})  {Ok(sagWrong.StartsWith("Dark") && sagRight.StartsWith("Lit"))}");
        S1.SetIndexInstant(2); S2.SetIndexInstant(5); well.Trace();
        var r2 = well.Optics.rays[well.Optics.rays.Count - 1];
        Vector3 d2 = (r2.points[r2.points.Count - 1] - r2.points[r2.points.Count - 2]).normalized;
        float climb = Mathf.Asin(d2.y) * Mathf.Rad2Deg, bearing = Mathf.Atan2(d2.x, d2.z) * Mathf.Rad2Deg;
        sb.AppendLine($"misaligned S2 at its 225 notch: light leaves at bearing {Mathf.Repeat(bearing, 360f):0.0} (not 225) climbing {climb:0.0} deg  {Ok(Mathf.Abs(Mathf.DeltaAngle(bearing, 236.25f)) < 1f && climb > 10f)}");
        S2.SetIndexInstant(0); Car.SetMovedInstant(false); well.Trace();
        string partialMiss = States(); var rp = well.Optics.rays[well.Optics.rays.Count - 1]; float missEndZ = rp.points[rp.points.Count - 1].z;
        Car.SetMovedInstant(true); well.Trace(); string partialHit = States();
        sb.AppendLine($"partial M5: carriage back, the light passes through the broken part (rings {partialMiss}, light ends z {missEndZ:0.0}); slid, the whole part sends it to ring C ({partialHit})  {Ok(partialMiss.EndsWith("Dark") && partialHit.EndsWith("Lit"))}");

        // Light at every elevation: the path of the full solution.
        var heights = new SortedSet<int>();
        foreach (var r in well.Optics.rays) foreach (var p in r.points) heights.Add(Mathf.RoundToInt(p.y));
        sb.AppendLine($"full path heights: {string.Join(", ", heights)}");

        for (int i = 0; i < well.mirrors.Length; i++) well.mirrors[i].SetIndexInstant(keep[i]);
        Car.SetMovedInstant(keepCar); well.Trace();
        return sb.ToString();
    }

    // ------------------------------------------------------------------ play
    /// The well played as a player. Needs a fresh state (CitadelSave.Clear() + RelayDone set + reload: see Fresh()).
    public static async Task<string> Play()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            if (well == null) return "no LightWell";
            float t;
            // Arrive through the seal.
            await Go(new Vector3(0f, -136f, 860f), new Vector3(0f, -133f, 876f));
            await Walk(new Vector3(0f, -136f, 866f), 4f);
            await Secs(1.5f);
            var shown = stage.ObjectiveShown;
            sb.AppendLine($"entering: conduit on={well.conduit.On}, objective {shown.key}, checkpoint {CitadelSave.Checkpoint}  {Ok(well.conduit.On && shown.key == "cit.obj.ascend")}");

            // 1. The hanging bridge is slack: from the landing, L1 cannot be reached.
            await Go(new Vector3(-5f, -127f, 883f), new Vector3(-20f, -124f, 883f));
            await Secs(0.5f);
            float slackY = Bridge.platform.transform.position.y;
            var (darkOk, darkAt) = await Hop(new Vector3(-18.5f, -124f, 883f));
            sb.AppendLine($"bridge dark: slab centre y {slackY:0.00} (rest -125.50), hop from the landing to L1: {(darkOk ? "made it" : "fell short")} at {P(darkAt)}  {Ok(!darkOk && slackY < -128f)}");

            // Turn M1 once (202.5 -> 225): the true share to U1 and up, the weak share to the post.
            string f = await TurnTo(M1, 2, new Vector3(2.4f, -136f, 873.4f));
            t = Time.time; while (!Bridge.Active && Time.time - t < 6f) await Frame();
            await Secs(Bridge.steadySeconds + 0.3f);
            float steadyY = Bridge.platform.transform.position.y;
            sb.AppendLine($"M1 (focus {f}) at {M1.yaws[M1.Index]}: post lit={Post.Lit}, bridge active={Bridge.Active}, slab y {steadyY:0.00}  {Ok(Post.Lit && Bridge.Active && Mathf.Abs(steadyY + 125.5f) < 0.1f)}");
            await Go(new Vector3(-5f, -127f, 883f), new Vector3(-20f, -124f, 883f));
            await Walk(new Vector3(-18.5f, -124f, 883f), 12f);
            bool crossed = pm.SimulatedPosition.x < -16.3f && Mathf.Abs(pm.SimulatedPosition.y + 124f) < 0.3f;
            sb.AppendLine($"walked the bridge up to L1: {crossed} at {P(pm.SimulatedPosition)}  {Ok(crossed)}");

            // 2. S1 north (45 -> 90 -> 0), M3 one past (157.5): RING_A, the drawbridge.
            Vector3 standS1 = new Vector3(-19.4f, -124f, 876f), standM3 = new Vector3(-19.4f, -124f, 906f);
            f = await TurnTo(S1, 0, standS1);
            sb.AppendLine($"S1 (focus {f}) at {S1.yaws[S1.Index]}");
            await TurnTo(M3, 2, standM3);
            await Secs(0.5f);
            sb.AppendLine($"M3 set at 135, settled at yaw {M3.turntable.eulerAngles.y:0.0}: ring A {States()}  {Ok(States().StartsWith("Dark") && Mathf.Abs(Mathf.DeltaAngle(M3.turntable.eulerAngles.y, 112.5f)) < 0.5f)}");
            f = await TurnTo(M3, 3, standM3);
            await Secs(0.5f);
            sb.AppendLine($"M3 (focus {f}) set at 157.5, settled at yaw {M3.turntable.eulerAngles.y:0.0}: rings {States()}  {Ok(States().StartsWith("Lit"))}");
            t = Time.time; while (!Drawbridge.Finished && Time.time - t < 16f) await Frame();
            sb.AppendLine($"drawbridge lowered after {Time.time - t:0.0}s: latched={Drawbridge.Latched}  {Ok(Drawbridge.Finished)}");
            await Go(new Vector3(-19f, -124f, 917f), new Vector3(17f, -124f, 917f));
            await Walk(new Vector3(17.5f, -124f, 917f), 12f);
            crossed = pm.SimulatedPosition.x > 14.3f && Mathf.Abs(pm.SimulatedPosition.y + 124f) < 0.3f;
            sb.AppendLine($"crossed the drawbridge to E1: {crossed} at {P(pm.SimulatedPosition)}  {Ok(crossed)}");

            // 3. S1 east (0 -> 45 -> 90): the column, the steps of light.
            await TurnTo(S1, 2, standS1);
            t = Time.time; while (!Steps.AllWhole && Time.time - t < 10f) await Frame();
            sb.AppendLine($"S1 east: vein lit={Vein.Lit}, steps whole after {Time.time - t:0.0}s  {Ok(Steps.AllWhole)}");
            // Climb them: E1 -> step 0 -> ... -> step 11 -> L2.
            await Go(new Vector3(15.2f, -124f, 876f), new Vector3(12.6f, -123f, 876f));
            int climbed = 0; string climbFail = "";
            var holds = new List<Vector3>();
            for (int i = 0; i < 12; i++) { float a = 30f * i * Mathf.Deg2Rad; holds.Add(new Vector3(10f + Mathf.Cos(a) * 2.6f, -123f + i, 876f + Mathf.Sin(a) * 2.6f)); }
            holds.Add(new Vector3(14.9f, -112f, 874.6f)); // off the top step onto L2
            foreach (var h in holds)
            {
                var (ok, at) = await Hop(h);
                if (!ok) { climbFail = $" stopped at hold {climbed} target {P(h)} landed {P(at)}"; break; }
                climbed++;
            }
            sb.AppendLine($"climbed the steps of light: {climbed}/{holds.Count} holds{climbFail}  {Ok(climbed == holds.Count)}");

            // 4. S2: three notches to 180 strike the veil; it rolls aside; ring B; the lift starts.
            Vector3 standS2 = new Vector3(17.3f, -112f, 876f);
            f = await TurnTo(S2, 7, standS2);
            t = Time.time; while (!Veil.Finished && Time.time - t < 10f) await Frame();
            await Secs(1f);
            sb.AppendLine($"S2 (focus {f}) at notch {S2.yaws[S2.Index]}: veil rolled aside={Veil.Finished}, rings {States()}  {Ok(Veil.Finished && well.Optics.states[1] == RelayReceiver.State.Lit)}");
            t = Time.time; while (!Lift.Latched && Time.time - t < 4f) await Frame();
            sb.AppendLine($"lift woke={Lift.Latched}  {Ok(Lift.Latched)}");

            // 5. Round to 337.5 (one press back), ride up, slide the carriage.
            await TurnTo(S2, 0, standS2);
            sb.AppendLine($"S2 back to {S2.yaws[S2.Index]}: rings {States()} (ring B stays permanent: lift running={Lift.Latched})");
            await Go(new Vector3(19f, -112f, 902.5f), new Vector3(19f, -112f, 910f));
            t = Time.time; while (Lift.Height < 0.05f && Time.time - t < 25f) await Frame(); // wait for it to come down to us
            t = Time.time; while (Lift.Height > 0.001f && Time.time - t < 25f) await Frame();
            bool onDeck = await Walk(new Vector3(19f, -112f, 908.5f), 5f);
            t = Time.time; while (Lift.Height < 0.999f && Time.time - t < 20f) { SetInput(Vector2.zero, false); await Frame(); }
            float rideTop = pm.SimulatedPosition.y;
            await Walk(new Vector3(19f, -102f, 915f), 6f);
            bool onL3 = pm.SimulatedPosition.z > 912.2f && Mathf.Abs(pm.SimulatedPosition.y + 102f) < 0.3f;
            sb.AppendLine($"rode the lift: boarded={onDeck}, at the top y {rideTop:0.00}, stepped onto L3={onL3} at {P(pm.SimulatedPosition)}  {Ok(onDeck && Mathf.Abs(rideTop + 102f) < 0.2f && onL3)}");
            var carStand = Car.FocusPoint + (Car.FocusPoint - Car.transform.position - Vector3.up * 1.4f).normalized * 1.2f; carStand.y = -102f;
            sb.AppendLine($"before the carriage: rings {States()}  {Ok(States().EndsWith("Dark"))}");
            f = await Use(Car, carStand);
            t = Time.time; while (Car.Moving && Time.time - t < 6f) await Frame();
            await Secs(0.5f);
            sb.AppendLine($"carriage (focus {f}) slid={Car.Moved}: rings {States()}  {Ok(Car.Moved && States().EndsWith("Lit"))}");
            t = Time.time; while (!Door.Finished && Time.time - t < 10f) await Frame();
            sb.AppendLine($"door open={Door.Finished}, well done={well.Done}, flag={CitadelSave.Has(CitadelSave.Flag.WellDone)}  {Ok(Door.Finished && well.Done && CitadelSave.Has(CitadelSave.Flag.WellDone))}");

            // Deactivation: continuous structures let go when the light leaves; permanent ones stay.
            await TurnTo(S2, 7, standS2); // (the lift has carried nobody down: teleport is fine for a check)
            await TurnTo(S1, 0, standS1);
            t = Time.time; while (!Steps.AllGone && Time.time - t < 12f) await Frame();
            var stepCol = Steps.pieces[5].GetComponent<Collider>();
            sb.AppendLine($"S1 turned away: steps gone after {Time.time - t:0.0}s (colliders off={!stepCol.enabled}); drawbridge still down={Drawbridge.Finished}, lift={Lift.Latched}, door={Door.Finished}  {Ok(Steps.AllGone && !stepCol.enabled && Drawbridge.Finished && Lift.Latched && Door.Finished)}");
            await TurnTo(M1, 3, new Vector3(2.4f, -136f, 873.4f));
            t = Time.time; while (Bridge.Active && Time.time - t < 8f) await Frame();
            await Secs(Bridge.slackSeconds + 0.5f);
            sb.AppendLine($"M1 turned away: bridge slack after {Time.time - t - Bridge.slackSeconds - 0.5f:0.0}s, slab y {Bridge.platform.transform.position.y:0.00}  {Ok(!Bridge.Active && Bridge.platform.transform.position.y < -128f)}");
            // ...and both come back.
            await TurnTo(M1, 2, new Vector3(2.4f, -136f, 873.4f));
            await TurnTo(S1, 2, standS1);
            t = Time.time; while ((!Steps.AllWhole || !Bridge.Active) && Time.time - t < 12f) await Frame();
            sb.AppendLine($"turned back: steps whole={Steps.AllWhole}, bridge steady={Bridge.Active}  {Ok(Steps.AllWhole && Bridge.Active)}");

            // Out through the door.
            float doorZ = Door.parts[0].position.z - 5f; // open: slid 5 m north into the west wall
            await Go(new Vector3(-20f, -102f, doorZ), new Vector3(-40f, -100f, doorZ));
            t = Time.time;
            while (!stage.Ended && Time.time - t < 12f) { FaceFlat(Vector3.left); SetInput(new Vector2(0f, 0.7f), false); await Frame(); }
            SetInput(Vector2.zero, false);
            sb.AppendLine($"walked out through the door: x {pm.SimulatedPosition.x:0.0}, stage ended={stage.Ended}  {Ok(stage.Ended)}");
            sb.AppendLine($"save: '{CitadelSave.WellState}' flags {CitadelSave.Flags}");
            return sb.ToString();
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
    }

    // ------------------------------------------------------------------ shortcuts
    /// With everything dark: the gaps cannot be crossed by running, crouch-jumping or from the slack bridge.
    public static async Task<string> Shortcuts()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            Light();
            M1.SetIndexInstant(1); S1.SetIndexInstant(1); await Secs(Bridge.slackSeconds + 1f);
            async Task Try(string name, Vector3 from, Vector3 to, bool crouch, bool expectOk = false)
            {
                await Go(from, to);
                var (ok, at) = await Hop(to, crouch);
                sb.AppendLine($"{name}: {(ok ? "reached" : "did not reach")} {P(to)}, ended at {P(at)}  {Ok(ok == expectOk)}");
            }
            await Try("landing -> L1, run-jump", new Vector3(-4f, -127f, 883f), new Vector3(-17f, -124f, 883f), false);
            await Try("landing -> L1, crouch-jump", new Vector3(-4f, -127f, 883f), new Vector3(-17f, -124f, 883f), true);
            // From the slack bridge's high end (it hangs below L1's lip).
            Vector3 slab = Bridge.platform.transform.position, slabEnd = Bridge.platform.transform.TransformPoint(new Vector3(-3.6f, 0f, 0f));
            await Try("slack bridge -> L1, crouch-jump", slabEnd + new Vector3(0.6f, 0.1f, 0f), new Vector3(-17.5f, -124f, slabEnd.z), true);
            await Try("ground -> landing via the lumen post", new Vector3(-12.1f, -132.4f, 883f), new Vector3(-5f, -127f, 883f), true);
            await Try("E1 -> L2 (no steps)", new Vector3(15.5f, -124f, 880f), new Vector3(16f, -112f, 880f), true);
            await Try("L2 -> L3 (lift asleep)", new Vector3(19f, -112f, 903f), new Vector3(19f, -102f, 914f), true);
            // And the honest ways do work (the stair, the landing).
            await Go(new Vector3(-5f, -136f, 901f), new Vector3(-5f, -127f, 884f));
            bool stair = await Walk(new Vector3(-5f, -127f, 883.5f), 10f);
            sb.AppendLine($"ground -> landing by the stair: {stair}  {Ok(stair)}");
            return sb.ToString();
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
    }

    /// Standing on the lift's seams as it leaves or arrives: the player rides it or stays on the landing, never sticks.
    public static async Task<string> Seams()
    {
        Bind(); ir.enabled = false; var sb = new StringBuilder();
        try
        {
            if (!Lift.Latched) Lift.SetLatchedInstant();
            foreach (float z in new[] { 905.0f, 905.3f, 905.6f })
            {
                float t = Time.time; while (Lift.Height < 0.05f && Time.time - t < 25f) await Frame();
                t = Time.time; while (Lift.Height > 0.001f && Time.time - t < 25f) await Frame();
                await Go(new Vector3(19f, -112f, z), new Vector3(19f, -112f, 920f));
                t = Time.time; while (Lift.Height < 0.5f && Time.time - t < 10f) { SetInput(Vector2.zero, false); await Frame(); }
                Vector3 p = pm.SimulatedPosition;
                // then walk away north (on the deck) or south (on L2): whichever, it must move freely.
                Vector3 dir = p.y > -110f ? Vector3.forward : Vector3.back;
                for (int i = 0; i < 20; i++) { FaceFlat(dir); SetInput(new Vector2(0f, 0.6f), false); await Frame(); }
                Vector3 q = pm.SimulatedPosition;
                sb.Append($"seam z {z}: as it rose {P(p)} -> walked {(dir.z > 0 ? "on" : "off")} to {P(q)} moved {Ok(H(q - p).magnitude > 0.8f && pm.IsGrounded)}; ");
                for (int i = 0; i < 6; i++) { SetInput(Vector2.zero, false); await Frame(); }
            }
            // At the top: stand on L3's lip as the deck leaves.
            {
                float t = Time.time; while (Lift.Height < 0.999f && Time.time - t < 25f) await Frame();
                await Go(new Vector3(19f, -102f, 911.9f), new Vector3(19f, -102f, 920f));
                t = Time.time; while (Lift.Height > 0.5f && Time.time - t < 12f) { SetInput(Vector2.zero, false); await Frame(); }
                Vector3 p = pm.SimulatedPosition;
                Vector3 dir = p.y > -103f ? Vector3.forward : Vector3.back;
                for (int i = 0; i < 20; i++) { FaceFlat(dir); SetInput(new Vector2(0f, 0.6f), false); await Frame(); }
                Vector3 q = pm.SimulatedPosition;
                sb.Append($"top lip: as it fell {P(p)} -> walked to {P(q)} moved {Ok(H(q - p).magnitude > 0.8f && pm.IsGrounded)}");
            }
        }
        finally { SetInput(Vector2.zero, false); ir.enabled = true; }
        return sb.ToString();
    }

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

    /// The hall lit along the whole solution (everything woken), photographed from a few places.
    public static async Task<string> Shots(string dir)
    {
        Bind(); Light();
        well.Arrange(new[] { 2, 2, 3, 0 }, new[] { true });
        foreach (var s in well.structures) if (s.hold == LightStructure.Hold.Once) s.SetLatchedInstant();
        await Secs(6f);
        var sb = new StringBuilder();
        void S(string n, Vector3 p, float pitch, float yaw, float fov = 70f) => sb.Append(Shot($"{dir}/well_{n}.png", p.x, p.y, p.z, pitch, yaw, fov) + " ");
        S("1_entrance", new Vector3(0f, -134.3f, 864.5f), -32f, 0f, 75f);
        S("2_bridge", new Vector3(-2f, -125.3f, 880f), -5f, 255f);
        S("3_L1_north", new Vector3(-20f, -122.3f, 878f), 0f, 10f);
        S("4_steps", new Vector3(19f, -122.3f, 884f), -20f, 235f);
        S("5_south_up", new Vector3(10f, -110.3f, 885f), -12f, 190f);
        S("6_L3_door", new Vector3(10f, -100.3f, 918f), -4f, 270f);
        S("7_vault_down", new Vector3(0f, -80f, 895f), 80f, 0f, 80f);
        return sb.ToString();
    }

    // ------------------------------------------------------------------ setup and restore
    /// Fresh well: progress cleared, the relay solved (so the conduit is lit), scene reloaded.
    public static async Task<string> Fresh()
    {
        CitadelSave.Clear();
        CitadelSave.Add(CitadelSave.Flag.DoorOpen | CitadelSave.Flag.LightRestored | CitadelSave.Flag.RelayDone);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        for (int i = 0; i < 30; i++) await Frame();
        Bind();
        return $"fresh: conduit on={well.conduit.On}, mirrors {string.Join(",", System.Array.ConvertAll(well.mirrors, m => m.Index))}, flags {CitadelSave.Flags}";
    }

    /// After Play(): reload and check everything comes back as it was left.
    public static async Task<string> Restore()
    {
        Bind();
        string saved = CitadelSave.WellState;
        int[] idx = System.Array.ConvertAll(well.mirrors, m => m.Index); bool car = Car.Moved;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        for (int i = 0; i < 30; i++) await Frame();
        Bind();
        int[] idx2 = System.Array.ConvertAll(well.mirrors, m => m.Index);
        bool same = string.Join(",", idx) == string.Join(",", idx2) && Car.Moved == car;
        await Secs(1.5f);
        bool perm = Drawbridge.Latched && Veil.Latched && Lift.Latched && Door.Latched && well.Done;
        return $"restored '{saved}': panels {string.Join(",", idx2)} (were {string.Join(",", idx)}), carriage {Car.Moved}  {Ok(same)}; permanent: drawbridge {Drawbridge.Latched}, veil {Veil.Latched}, lift {Lift.Latched}, door {Door.Latched}, done {well.Done}  {Ok(perm)}; rings {States()}; steps whole {Steps.AllWhole}, bridge steady {Bridge.Active}";
    }
}
