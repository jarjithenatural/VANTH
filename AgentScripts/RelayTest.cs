using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

// Play Mode checks for the Light Relay: every configuration traced (exactly one solution; the reversed loop wakes
// nothing), objectives, then the chamber played as a player would: open the light, turn, push, reset, solve, exit.
public static class RelayTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static PlayerCameraController look; static CitadelStage stage; static LightRelay relay;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static Vector3 H(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); look = pm.GetComponent<PlayerCameraController>();
        stage = Object.FindAnyObjectByType<CitadelStage>(); relay = Object.FindAnyObjectByType<LightRelay>();
    }

    static void SetInput(Vector2 move)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
    }

    static void Face(Vector3 point)
    {
        Vector3 eye = pm.SimulatedPosition + Vector3.up * pm.EyeHeight;
        Vector3 d = point - eye;
        pm.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(PlayerCameraController).GetField("pitch", F).SetValue(look, -Mathf.Atan2(d.y, H(d).magnitude) * Mathf.Rad2Deg);
    }

    static async Task Go(Vector3 feet, Vector3 lookAt)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(H(lookAt - feet).normalized));
        for (int i = 0; i < 12; i++) { SetInput(Vector2.zero); Face(lookAt); await Frame(); }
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

    static RelayReceiver.State[] States() => (RelayReceiver.State[])typeof(LightRelay).GetField("states", F).GetValue(relay);
    static string S(RelayReceiver.State[] s) => string.Join("/", System.Array.ConvertAll(s, x => x.ToString()));

    /// Every panel notch x monolith position, traced directly: how many light all three lenses.
    public static string Combinations()
    {
        Bind();
        if (relay == null) return "no LightRelay in scene";
        var src = relay.source;
        bool wasOn = src.On;
        if (!wasOn) src.SetOnInstant();
        var m = relay.mirrors; var o = relay.obstructions;
        int[] keepM = System.Array.ConvertAll(m, x => x.Index); bool[] keepO = System.Array.ConvertAll(o, x => x.Moved);
        var sb = new StringBuilder();
        int total = 0, solutions = 0, anyLit = 0; string sol = "";
        for (int a = 0; a < m[0].yaws.Length; a++)
            for (int b = 0; b < m[1].yaws.Length; b++)
                for (int c = 0; c < m[2].yaws.Length; c++)
                    for (int ob = 0; ob < 4; ob++)
                    {
                        m[0].SetIndexInstant(a); m[1].SetIndexInstant(b); m[2].SetIndexInstant(c);
                        o[0].SetMovedInstant((ob & 1) != 0); o[1].SetMovedInstant((ob & 2) != 0);
                        relay.Trace();
                        var st = States(); total++;
                        int lit = 0; foreach (var x in st) if (x == RelayReceiver.State.Lit) lit++;
                        if (lit > 0) anyLit++;
                        if (lit == st.Length) { solutions++; sol += $"[P {m[0].yaws[a]},{m[1].yaws[b]},{m[2].yaws[c]} O {ob}] "; }
                    }
        sb.AppendLine($"configurations {total}, with at least one lens lit {anyLit}, all three lit {solutions}: {sol} {Ok(solutions == 1)}");

        // The reversed loop: P1 east, P2/P3 at the solution, monoliths aside: every lens threaded backwards.
        m[0].SetIndexInstant(4); m[1].SetIndexInstant(1); m[2].SetIndexInstant(1); o[0].SetMovedInstant(true); o[1].SetMovedInstant(true);
        relay.Trace();
        var rs = States();
        bool allWrong = System.Array.TrueForAll(rs, x => x == RelayReceiver.State.Wrong);
        sb.AppendLine($"reversed loop: lenses {S(rs)}, beam points {relay.BeamPoints.Count}  {Ok(allWrong)}");

        // The solution: describe the path.
        m[0].SetIndexInstant(0); o[0].SetMovedInstant(true); o[1].SetMovedInstant(true);
        relay.Trace();
        var path = new StringBuilder();
        foreach (var p in relay.BeamPoints) path.Append($"({p.x:0.#},{p.z:0.#}) ");
        sb.AppendLine($"solution path: {path} lenses {S(States())}");

        // Each obstruction alone breaks it.
        o[0].SetMovedInstant(false); relay.Trace(); string withO1 = S(States());
        o[0].SetMovedInstant(true); o[1].SetMovedInstant(false); relay.Trace(); string withO2 = S(States());
        sb.AppendLine($"west monolith in place: {withO1}; north monolith in place: {withO2}  {Ok(withO1 == "Lit/Lit/Dark" && withO2 == "Lit/Lit/Dark")}");

        for (int i = 0; i < m.Length; i++) m[i].SetIndexInstant(keepM[i]);
        for (int i = 0; i < o.Length; i++) o[i].SetMovedInstant(keepO[i]);
        relay.Trace();
        return sb.ToString();
    }

    /// The chamber played through, as a player.
    public static async Task<string> Play()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            if (relay == null) return "no LightRelay";
            CitadelSave.Clear();
            stage.door.SetOpenInstant(); // (the hall is tested by CitadelTest; start below the door)
            var src = relay.source; var m = relay.mirrors; var o = relay.obstructions;

            // Arriving: the objective is to restore the light.
            await Go(new Vector3(0f, -136f, 752f), new Vector3(0f, -133f, 800f));
            string objOutside = stage.CurrentObjective(pm.SimulatedPosition);
            await Go(new Vector3(0f, -136f, 784f), new Vector3(0f, -133f, 800f));
            await Secs(1.5f);
            var shown = stage.ObjectiveShown;
            sb.AppendLine($"on the landing: objective {objOutside ?? "none"}; in the chamber: {shown.key} (alpha {shown.alpha:0.00})  {Ok(objOutside == null && shown.key == "cit.obj.light" && shown.alpha > 0.5f)}");
            sb.AppendLine($"beam before the light: {(relay.beam.enabled ? "on" : "off")}  {Ok(!relay.beam.enabled)}");

            // Open the lantern.
            string f = await Use(src, new Vector3(0f, -136f, 819.2f));
            await Secs(5f);
            sb.AppendLine($"lantern: focus {f}, on={src.On}, beam {relay.BeamPoints.Count} points, objective now {stage.ObjectiveShown.key}  {Ok(src.On && relay.beam.enabled && stage.ObjectiveShown.key == "cit.obj.relay")}");
            sb.AppendLine($"  first light: {S(States())}, ends at ({relay.BeamPoints[relay.BeamPoints.Count - 1].x:0.#},{relay.BeamPoints[relay.BeamPoints.Count - 1].z:0.#})");

            // Turn the south panel 3 notches (0 -> 22.5 -> 45 -> back to 315): sends the light west.
            Vector3 standP1 = new Vector3(0f, -136f, 797.6f);
            for (int i = 0; i < 3; i++) { f = await Use(m[0], standP1); await Secs(i == 2 ? 2.4f : 1.2f); }
            sb.AppendLine($"south panel: focus {f}, notch {m[0].Index} (yaw {m[0].yaws[m[0].Index]}), lenses {S(States())}  {Ok(m[0].Index == 0 && States()[0] == RelayReceiver.State.Lit)}");

            // A wrong turn, then the reset lever: everything goes back.
            f = await Use(m[1], new Vector3(-22f, -136f, 802f)); await Secs(2.4f);
            int afterWrong = m[1].Index;
            f = await Use(relay.resetLever, new Vector3(9f, -136f, 781f));
            await Secs(4.5f);
            sb.AppendLine($"reset: west panel had gone to {afterWrong}, now P {m[0].Index},{m[1].Index},{m[2].Index} (starts {m[0].startIndex},{m[1].startIndex},{m[2].startIndex}), lever focus {f}  {Ok(m[0].Index == m[0].startIndex && m[1].Index == m[1].startIndex && m[2].Index == m[2].startIndex)}");

            // Now solve: south panel x3, west panel x2, north panel x3, both monoliths.
            for (int i = 0; i < 3; i++) { await Use(m[0], standP1); await Secs(i == 2 ? 2.4f : 1.2f); }
            for (int i = 0; i < 2; i++) { await Use(m[1], new Vector3(-22f, -136f, 802f)); await Secs(i == 0 ? 2.4f : 1.2f); }
            sb.AppendLine($"  after two panels: {S(States())}, light ends at ({relay.BeamPoints[relay.BeamPoints.Count - 1].x:0.#},{relay.BeamPoints[relay.BeamPoints.Count - 1].z:0.#})");
            f = await Use(o[0], new Vector3(-24f, -136f, 833.6f)); await Secs(4.4f);
            sb.AppendLine($"west monolith: focus {f}, moved={o[0].Moved}, lenses {S(States())}  {Ok(o[0].Moved)}");
            for (int i = 0; i < 3; i++) { await Use(m[2], new Vector3(-22f, -136f, 844f)); await Secs(i == 1 ? 2.4f : 1.2f); }
            sb.AppendLine($"north panel: notch {m[2].Index} (yaw {m[2].yaws[m[2].Index]}), lenses {S(States())}  {Ok(m[2].Index == 1)}");
            f = await Use(o[1], new Vector3(-12f, -136f, 843.6f)); await Secs(4.4f);
            sb.AppendLine($"north monolith: focus {f}, moved={o[1].Moved}, lenses {S(States())}");
            await Secs(1.5f);
            sb.AppendLine($"solved={relay.Solved}, flag={CitadelSave.Has(CitadelSave.Flag.RelayDone)}  {Ok(relay.Solved && CitadelSave.Has(CitadelSave.Flag.RelayDone))}");

            // Locked once solved.
            int before = m[0].Index; await Use(m[0], standP1); await Secs(1.2f);
            sb.AppendLine($"after solving, the south panel no longer turns: {m[0].Index == before}  {Ok(m[0].Index == before)}");

            // The seal opens; walk through it and out.
            float t0 = Time.time;
            while (!relay.seal.IsOpen && Time.time - t0 < 30f) await Frame();
            sb.AppendLine($"seal open after {Time.time - t0:0.0}s: {relay.seal.IsOpen}, slab top y {relay.seal.slab.position.y + 22f:0.00}  {Ok(relay.seal.IsOpen)}");
            // Through the seal lies the Lantern Well: the conduit takes the light and the way goes on upward (WellTest).
            await Go(new Vector3(0f, -136f, 850f), new Vector3(0f, -134f, 880f));
            float t1 = Time.time;
            while (pm.SimulatedPosition.z < 866f && Time.time - t1 < 8f) { SetInput(new Vector2(0f, 0.6f)); await Frame(); }
            SetInput(Vector2.zero);
            var well = Object.FindAnyObjectByType<LightWell>();
            t1 = Time.time; while (well != null && !well.conduit.On && Time.time - t1 < 6f) await Frame();
            await Secs(0.5f);
            sb.AppendLine($"walked through the seal into the well: z {pm.SimulatedPosition.z:0.0}, conduit lit={well != null && well.conduit.On}, objective {stage.ObjectiveShown.key}, stage ended={stage.Ended}  {Ok(well != null && well.conduit.On && stage.ObjectiveShown.key == "cit.obj.ascend" && !stage.Ended)}");
            return sb.ToString();
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
    }

    /// For screenshots: 0 dark, 1 light on (first notch), 2 light west+north (blocked by the west monolith),
    /// 3 the reversed loop (every lens passed the wrong way).
    public static string Arrange(int step)
    {
        Bind();
        var src = relay.source; var m = relay.mirrors; var o = relay.obstructions;
        if (step >= 1 && !src.On) src.SetOnInstant();
        if (step == 2) { m[0].SetIndexInstant(0); m[1].SetIndexInstant(1); }
        if (step == 3) { m[0].SetIndexInstant(4); m[1].SetIndexInstant(1); m[2].SetIndexInstant(1); o[0].SetMovedInstant(true); o[1].SetMovedInstant(true); }
        relay.Trace();
        return $"step {step}: lenses {S(States())}";
    }

    /// Save and restore: the relay remembers its parts, the light and the solved state.
    public static string SaveState() => $"flags={CitadelSave.Flags} relay='{CitadelSave.RelayState}' checkpoint={CitadelSave.Checkpoint}";
}
