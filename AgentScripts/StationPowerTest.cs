using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.PostArtifact;

/// The power of the Memory Station, played the way a player does it: walk there, look at the control, press the key. Play Memory_Station first.
public static class StationPowerTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Interactor eye; static StationPower p; static StringBuilder log; static int bad;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float max) { max += Time.time; while (Time.time < max) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Press(Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static async Task<string> Play(System.Func<Task> body)
    {
        log = new StringBuilder(); bad = 0; pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); eye = Object.FindAnyObjectByType<Interactor>(); p = StationPower.Instance; ir.enabled = false; Time.captureDeltaTime = 1f / 60f;
        try { await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.captureDeltaTime = 0f; Press(Vector2.zero); Regulator.SimulateHold = false; ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    static async Task Stand(float x, float z, float tx, float tz) { Press(Vector2.zero); pm.Teleport(new Vector3(x, 0.03f, z), Quaternion.LookRotation(new Vector3(tx - x, 0, tz - z))); await Secs(0.35f); }
    static async Task<bool> Go(float x, float z, float secs = 9f)
    {
        float t0 = Time.time; while (Time.time - t0 < secs) { var d = Vector3.ProjectOnPlane(new Vector3(x, 0, z) - pm.SimulatedPosition, Vector3.up); if (d.magnitude < 0.3f) { Press(Vector2.zero); await Secs(0.25f); return true; } pm.transform.rotation = Quaternion.LookRotation(d); Press(new Vector2(0, d.magnitude < 1f ? 0.45f : 1f)); await Frame(); }
        Press(Vector2.zero); return false;
    }
    static MonoBehaviour cc; static Transform pivot;
    /// Turns the head to a point, through the camera controller's own angles.
    static async Task Look(Vector3 at)
    {
        var cam = eye.transform; cc = cc ? cc : pm.GetComponent<PlayerCameraController>(); for (int i = 0; i < 3; i++)
        {
            var d = at - cam.position; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg; var set = cc.GetType().GetMethods(F).FirstOrDefault(m => m.Name == "SetLook" && m.GetParameters().Length == 2);
            if (set != null) set.Invoke(cc, new object[] { yaw, pitch }); else { pm.transform.rotation = Quaternion.Euler(0, yaw, 0); var f = cc.GetType().GetFields(F).First(q => q.FieldType == typeof(float) && q.Name == "pitch"); f.SetValue(cc, pitch); var y = cc.GetType().GetFields(F).FirstOrDefault(q => q.FieldType == typeof(float) && q.Name.ToLower() == "yaw"); y?.SetValue(cc, yaw); }
            await Frame();
        }
    }
    /// Looks at a control and presses. False if the prompt was not that control's.
    static async Task<bool> Use(Interactable it) { await Look(it.FocusPoint); await Frame(); bool ok = eye.Focus == it; if (!ok) log.AppendLine($"     looked at {it.name}, prompt was {(eye.Focus ? eye.Focus.name : "none")}, {(it.FocusPoint - eye.transform.position).magnitude:0.00} m"); Interactor.SimulatePress = true; await Frame(); await Frame(); return ok; }
    /// Holds the key on a regulator and drags it by looking.
    static async Task Drag(Regulator r, float to, float secs = 3f)
    {
        await Look(r.FocusPoint); await Frame(); Regulator.SimulateHold = true; Interactor.SimulatePress = true; await Frame(); await Frame(); float t = Time.time + secs;
        while (Time.time < t && Mathf.Abs(r.value - to) > 0.012f) { float a = Mathf.Lerp(-r.swing, r.swing, to) * Mathf.Deg2Rad; await Look(r.transform.TransformPoint(new Vector3(Mathf.Sin(a) * r.length, r.length, 0))); }
        Regulator.SimulateHold = false; await Frame(); await Frame();
    }
    static string Now() => $"{p.Now}; one {p.one.Now} {p.one.Speed * 60f:0} rough {p.one.Rough:0.00} set {p.regulatorOne.value:0.00}; two {p.two.Now} {p.two.Speed * 60f:0} rough {p.two.Rough:0.00} set {p.regulatorTwo.value:0.00}";

    /// The machines: from what the player finds to the closed coupling.
    public static Task<string> Machines() => Play(async () =>
    {
        p.Restore(StationPower.Step.Apart); await Stand(31.15f, 292.45f, 31.15f, 294f); await Secs(1.5f);
        Say(p.one.Now == TwinMachine.State.Inactive && p.two.Now == TwinMachine.State.Irregular, "as found: " + Now()); Say(p.one.red.on && !p.one.green.on && p.two.amber.on, "lamps: one red, two amber and pulsing");
        float a = 99, b = 0; for (float t = Time.time + 6f; Time.time < t;) { a = Mathf.Min(a, p.two.Speed); b = Mathf.Max(b, p.two.Speed); await Frame(); } Say(b - a > 0.35f, $"the second one hunts: {a * 60f:0} to {b * 60f:0} r/min within 6 s");
        // pulled too early
        await Use(p.couple); float dogHome = p.dog.localPosition.x, most = 0f; for (float t = Time.time + 1.2f; Time.time < t;) { most = Mathf.Max(most, dogHome - p.dog.localPosition.x); await Frame(); } Say(p.Now == StationPower.Step.Apart && !p.couple.On && !p.couple.Busy && most > 0.05f, $"coupling pulled too early: moves {most * 100f:0} cm, is thrown back");
        Say(await Use(p.startOne), "prompt at the start lever of machine one: " + p.startOne.name); await Secs(1.2f); Say(p.one.on && p.one.Now == TwinMachine.State.Starting, "started: " + Now());
        Say(await Until(() => p.one.Now != TwinMachine.State.Starting, 9f) && p.one.Now == TwinMachine.State.Irregular, "up to speed, but wrong: " + Now());
        await Drag(p.regulatorOne, p.one.goodAt); Say(Mathf.Abs(p.regulatorOne.value - p.one.goodAt) < 0.03f, $"regulator one dragged to {p.regulatorOne.value:0.00}"); Say(await Until(() => p.one.Now == TwinMachine.State.Normal, 6f), "machine one settles: " + Now());
        await Use(p.couple); await Secs(1.2f); Say(p.Now == StationPower.Step.Apart, "coupling refused with only one of them right");
        // single presses: a click each way
        float v = p.regulatorTwo.value; await Look(p.regulatorTwo.transform.TransformPoint(new Vector3(-0.12f, 0.3f, 0))); await Frame(); Interactor.SimulatePress = true; await Secs(0.1f); Say(v - p.regulatorTwo.value > 0.4f / 24f && v - p.regulatorTwo.value < 1.6f / 24f, $"a short press left of the handle: {v:0.000} -> {p.regulatorTwo.value:0.000}");
        await Drag(p.regulatorTwo, p.two.goodAt); Say(await Until(() => p.InStep, 6f), "both right: " + Now()); await Secs(0.6f); Say(p.together.on && p.one.green.on && p.two.green.on, "green on both, and the lamp over the coupling");
        double d = System.Math.Abs((p.one.Phase - p.two.Phase) % 1.0); Say(await Use(p.couple), "prompt at the coupling lever"); Say(await Until(() => p.Now == StationPower.Step.Coupled, 5f), $"coupled (they were {d:0.00} turns apart)"); await Secs(1f);
        double e = System.Math.Abs(p.one.Phase - p.two.Phase) % 1.0; e = System.Math.Min(e, 1.0 - e); Say(e < 0.002 && p.one.Now == TwinMachine.State.Synchronized && p.two.Now == TwinMachine.State.Synchronized, $"one turn: {e:0.0000} apart; " + Now()); await Secs(1.2f); Say(p.incoming.All(l => l.on), "the lamps on the transfer switch are lit");
        await Secs(1.5f); Say(Mathf.Abs(p.one.Speed - p.coupledSpeed) < 0.03f, $"common speed {p.one.Speed * 60f:0} r/min"); await Use(p.startOne); await Use(p.regulatorOne); await Secs(0.5f); Say(p.one.Now == TwinMachine.State.Synchronized && p.one.on, "nothing on the stand can undo it");
    });

    /// From the closed coupling to the lift.
    public static Task<string> Power() => Play(async () =>
    {
        p.Restore(StationPower.Step.Coupled); var door = StationRoot.Instance.doors.First(q => q.number == 380); await Stand(42.8f, 291.3f, 44f, 291.3f); Say(p.room.Level == 0f && !p.lift.Powered && !p.generator.powered, "Room 380 is dark, set and lift are dead");
        Say(await Use(p.transfer), "prompt at the transfer switch"); Say(await Until(() => p.Now == StationPower.Step.PowerOn, 2f), "thrown"); float t0 = Time.time; Say(await Until(() => p.room.Level > 0.99f, 9f), $"the supply runs along the switchgear and Room 380 lights up after {Time.time - t0:0.0} s"); Say(p.feeders.All(l => l.on) && p.tubes.All(t => t.lamp.enabled && t.lamp.intensity > 2f), "all lamps on the way are lit, two dead tubes are back");
        await Stand(73.6f, 287.5f, 76f, 287.5f); if (!door.IsOpen) { await Use(door); await Secs(2.4f); } Say(await Go(78.5f, 287.5f), $"walked into Room 380 ({pm.SimulatedPosition.x:0.0})"); Say(await Go(89.5f, 285.65f), "walked to the desk");
        await Use(p.generator.feeder); await Secs(0.8f); Say(!p.lift.Powered && !p.generator.feeder.On, "feeder refused while the set stands still"); Say(await Use(p.generator.start), "prompt at the start switch"); await Secs(1.5f); Say(p.generator.On && p.generator.Speed > 0.03f && p.generator.Speed < 0.6f, $"running up: {p.generator.Speed:0.00}"); await Use(p.generator.feeder); await Secs(0.8f); Say(!p.generator.feeder.On, "feeder refused while it runs up");
        t0 = Time.time; Say(await Until(() => p.generator.Ready, 16f), $"at speed and voltage after {Time.time - t0 + 3.1f:0.0} s"); Say(await Use(p.generator.feeder), "prompt at the feeder"); Say(await Until(() => p.lift.Powered, 3f), "the lift has power: " + p.Now);
        Say(await Go(100.9f, 285.9f), "walked to the lift"); Say(await Use(p.lift.call), "prompt at the call button"); Say(await Until(() => p.lift.Open > 0.99f, 8f), "the doors are open"); await Secs(0.5f);
        Say(await Go(100.9f, 287.5f) && await Go(104.2f, 287.5f), $"walked into the car ({pm.SimulatedPosition.x:0.0}, {pm.SimulatedPosition.y:0.00}, {pm.SimulatedPosition.z:0.0})"); await Go(104f, 288.1f); Say(await Use(p.lift.panel), "prompt at the button in the car"); Say(await Until(() => p.lift.Open < 0.01f, 8f), "doors shut"); Say(await Until(() => p.lift.Open > 0.99f && !p.lift.Busy, 14f), "it holds, lets go and opens again: nobody is locked in");
        Say(await Go(104f, 287.5f) && await Go(100f, 287.5f), "walked out"); // the doorway
        await Go(101.2f, 285.9f); await Use(p.lift.call); await Secs(1f); await Go(102.7f, 287.5f, 3f); float shut = 1f; for (float t = Time.time + 6f; Time.time < t;) { shut = Mathf.Min(shut, p.lift.Open); await Frame(); } Say(p.lift.Open > 0.99f, $"standing in the doorway: the doors turn back (narrowest {shut:0.00})");
    });

    /// Everything pulled in the wrong order, from every state.
    public static Task<string> Order() => Play(async () =>
    {
        var levers = new (string, ThrowLever)[] { ("coupling", p.couple), ("transfer", p.transfer), ("generator", p.generator.start), ("feeder", p.generator.feeder), ("call", p.lift.call) };
        foreach (var s in new[] { StationPower.Step.Apart, StationPower.Step.Coupled, StationPower.Step.PowerOn, StationPower.Step.GeneratorOn, StationPower.Step.LiftOn })
        {
            await Stand(68f, 287.5f, 75f, 287.5f); p.Restore(s); await Secs(0.2f); bool ok = p.Now == s && p.one.coupled == (s >= StationPower.Step.Coupled) && p.room.Level == (s >= StationPower.Step.PowerOn ? 1f : 0f) && p.generator.Ready == (s >= StationPower.Step.GeneratorOn) && p.lift.Powered == (s >= StationPower.Step.LiftOn);
            Say(ok, $"restored {s}: room {p.room.Level}, set {p.generator.Speed}, lift {p.lift.Powered}, transfer {p.transfer.On}"); int next = (int)s;      // the lever that comes next is levers[next]
            for (int i = 0; i < levers.Length; i++) { if (i == next && i < 4) continue; if (i == 4 && s == StationPower.Step.LiftOn) continue; levers[i].Item2.Interact(); await Secs(0.7f); } Say(p.Now == s, $"   every other lever pulled: still {p.Now}");
        }
        // a player who does the last steps at once, without waiting for anything
        p.Restore(StationPower.Step.Coupled); await Secs(0.1f); p.transfer.Interact(); await Secs(0.5f); p.generator.start.Interact(); await Secs(0.5f); Say(p.Now == StationPower.Step.GeneratorOn, "set started while the lamps are still coming on: " + p.Now); Say(await Until(() => p.room.Level > 0.99f && p.generator.powered, 9f) && await Until(() => p.generator.Ready, 14f), "the room still lights up, the set still arrives"); p.generator.feeder.Interact(); Say(await Until(() => p.lift.Powered, 3f), "and the lift gets power");
        p.Restore(StationPower.Step.Apart);
    });

    /// Someone who gets nowhere: the right place grows, quietly.
    public static Task<string> Help() => Play(async () =>
    {
        p.Restore(StationPower.Step.Apart); await Stand(31.15f, 292.45f, 31.15f, 294f); p.startOne.Interact(); await Secs(1f); p.regulatorOne.Set(p.one.goodAt + 0.075f); p.regulatorTwo.Set(p.two.goodAt - 0.075f); await Secs(40f); Say(!p.InStep, $"after 40 s: still not right, help {p.one.help:0.000}"); Say(await Until(() => p.InStep, 90f), $"after {p.Stuck:0} s of trying the same place counts, help {p.one.help:0.000}"); p.Restore(StationPower.Step.Apart);
    });
    /// Running and jumping at everything that has to hold: the fence before the stairs, the machines, the lift's shut doors, the generator, the office walls.
    public static Task<string> Hold() => Play(async () =>
    {
        p.Restore(StationPower.Step.LiftOn); int tries = 0;
        async Task Try(string what, float x, float z, float dx, float dz, System.Func<Vector3, bool> inside, float y = 0.03f)
        {
            pm.Teleport(new Vector3(x, y, z), Quaternion.LookRotation(new Vector3(dx, 0, dz))); Press(Vector2.zero); await Secs(0.15f); float next = 0f, high = 0f; bool got = false; Vector3 at = default; tries++;
            for (float t = Time.time + 1.7f; Time.time < t;) { pm.transform.rotation = Quaternion.LookRotation(new Vector3(dx, 0, dz)); Press(new Vector2(0, 1)); if (Time.time >= next) { typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true); next = Time.time + 0.12f; } await Frame(); var q = pm.SimulatedPosition; high = Mathf.Max(high, q.y); if (inside(q)) { got = true; at = q; } }
            Press(Vector2.zero); if (got) Say(false, $"{what} from ({x}, {z}) towards ({dx}, {dz}): got to {at:F2}, highest {high:0.00}");
        }
        foreach (var z in new[] { 291.9f, 292.6f, 293.3f, 294f, 294.7f }) foreach (var dz in new[] { -0.5f, 0f, 0.5f }) await Try("fence", 100.2f, z, 1f, dz, q => q.x > 102.75f && q.z > 291f);
        await Try("fence from the drums", 101.7f, 296.6f, 0.4f, -1f, q => q.x > 102.75f, 1.1f); foreach (var z in new[] { 286.7f, 288.3f }) await Try("lift doors", 100.4f, z, 1f, 0f, q => q.x > 102.9f);
        System.Func<Vector3, bool> drive = q => q.x > 29.6f && q.x < 32.7f && q.z > 293.1f && q.z < 295.6f; foreach (var x in new[] { 29.7f, 30.4f, 31.15f, 31.9f, 32.6f }) await Try("machines", x, 291.6f, 0f, 1f, drive); await Try("machines", 28.9f, 292.2f, 0.5f, 1f, drive); await Try("machines", 33.4f, 292.2f, -0.5f, 1f, drive); await Try("machines, back", 31.15f, 296.4f, 0f, -1f, drive);
        await Try("transfer switch", 42.4f, 291.3f, 1f, 0f, q => q.x > 43.9f && q.z > 290.8f && q.z < 292f); foreach (var x in new[] { 76.6f, 79f, 82f }) await Try("office wall", x, 291.4f, 0f, 1f, q => q.z > 292.9f && !(q.x > 80.3f && q.x < 81.7f)); await Try("office wall, east", 84f, 295f, -1f, 0f, q => q.x < 82.5f);
        Say(bad == 0, $"{tries} tries with jumps, nothing gave way");
    });

    // ---- saving: play Citadel_Stage_03 for this one, with the save set aside
    static async Task<bool> Load(PostArtifactSave.Flag flags)
    {
        PlayerPrefs.SetInt("VANTH.PostArtifact.Flags", (int)flags); PlayerPrefs.Save(); UnityEngine.SceneManagement.SceneManager.LoadScene(PostArtifactSave.SceneName); await Frame(); await Frame(); float t = Time.realtimeSinceStartup;
        while (!PostArtifactStage.Instance || !StationPower.Instance || Time.timeSinceLevelLoad < 0.8f) { if (Time.realtimeSinceStartup - t > 20f) return false; await Frame(); }
        p = StationPower.Instance; return true;
    }
    static bool Whole(StationPower.Step s) => p.Now == s && p.one.coupled == (s >= StationPower.Step.Coupled) && p.transfer.On == (s >= StationPower.Step.PowerOn) && p.room.Level == (s >= StationPower.Step.PowerOn ? 1f : 0f) && p.generator.powered == (s >= StationPower.Step.PowerOn) && p.generator.Ready == (s >= StationPower.Step.GeneratorOn) && p.lift.Powered == (s >= StationPower.Step.LiftOn);
    /// The whole thing on foot in the real scene, from the place where the chase ends to the inside of the lift. Then: waking up in Room 380 with nothing done yet.
    public static async Task<string> Full()
    {
        PlayerPrefs.SetInt("VANTH.PostArtifact.Checkpoint", 6); if (!await Load(PostArtifactSave.Flag.Entered | PostArtifactSave.Flag.ChaseOver)) return "FAIL no scene"; await Secs(0.6f);
        return await Play(async () =>
        {
            float t0 = Time.time; bool way = true; Say(p.Now == StationPower.Step.Apart, "begins at " + pm.SimulatedPosition.ToString("F1"));
            async Task Path(string what, params (float x, float z)[] w) { foreach (var (x, z) in w) way &= await Go(x, z, 12f); Say(way, $"{what}: {pm.SimulatedPosition:F1}, {Time.time - t0:0} s"); }
            await Path("on foot to the machines", (57f, 274.9f), (45f, 274.6f), (28.3f, 274.9f), (28.3f, 278.7f), (27.6f, 284f), (27.9f, 291.9f), (31.15f, 292.4f));
            Say(await Use(p.startOne), "started machine one"); await Until(() => p.one.Now != TwinMachine.State.Starting && p.one.Speed > 0.2f, 9f); await Drag(p.regulatorOne, p.one.goodAt, 5f); await Drag(p.regulatorTwo, p.two.goodAt, 5f); Say(await Until(() => p.InStep, 9f), "both run evenly: " + Now()); await Secs(0.8f);
            Say(await Use(p.couple), "coupling lever"); Say(await Until(() => p.incoming.All(l => l.on), 9f), $"coupled, the transfer switch is alive, {Time.time - t0:0} s");
            await Path("on foot to the transfer switch", (39.8f, 292f), (42.7f, 291.3f)); Say(await Use(p.transfer), "switched over"); await Path("through the hall", (42.4f, 288.4f), (47f, 287.5f), (60f, 287.5f), (73.4f, 287.4f)); Say(await Until(() => p.room.Level > 0.99f, 4f), "Room 380 has light");
            var door = StationRoot.Instance.doors.First(q => q.number == 380); Say(await Use(door), "door 380"); await Secs(2.2f); await Path("to the desk", (77.2f, 287.4f), (89.5f, 285.65f)); Say(await Use(p.generator.start), "start switch"); Say(await Until(() => p.generator.Ready, 18f), "the set is up"); Say(await Use(p.generator.feeder), "feeder"); await Secs(1f);
            await Path("to the lift", (100.9f, 285.9f)); Say(p.lift.Powered && await Use(p.lift.call), "call button"); Say(await Until(() => p.lift.Open > 0.99f, 9f), "doors open"); await Path("into the car", (100.9f, 287.5f), (104.2f, 287.5f), (104f, 288.1f)); Say(await Use(p.lift.panel), "button in the car"); Say(await Until(() => p.lift.Open < 0.01f, 9f), "doors shut"); Say(await Until(() => p.lift.Open > 0.99f, 14f), "it holds and opens again"); Say(PostArtifactSave.Has(PostArtifactSave.Flag.LiftOn | PostArtifactSave.Flag.InRoom380), $"saved: {PostArtifactSave.Flags}, {Time.time - t0:0} s from the start without looking for anything");
            // waking up in Room 380 in the dark
            Time.captureDeltaTime = 0f; PlayerPrefs.SetInt("VANTH.PostArtifact.Checkpoint", 7); Say(await Load(PostArtifactSave.Flag.Entered | PostArtifactSave.Flag.ChaseOver | PostArtifactSave.Flag.InRoom380), "loaded with checkpoint 7"); await Secs(0.8f);
            pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); eye = Object.FindAnyObjectByType<Interactor>(); cc = null; ir.enabled = false; Time.captureDeltaTime = 1f / 60f; way = true; t0 = Time.time; door = StationRoot.Instance.doors.First(q => q.number == 380); Say(p.Now == StationPower.Step.Apart && p.room.Level == 0f, $"in the dark room at {pm.SimulatedPosition:F1}, door open {door.IsOpen}");
            if (!door.IsOpen) { await Path("to the door", (76.6f, 287.45f)); Say(await Use(door), "door 380 from the inside"); await Secs(2.2f); } await Path("out into the hall", (73.4f, 287.4f), (68f, 287.5f));
        });
    }
    public static async Task<string> Saved()
    {
        log = new StringBuilder(); bad = 0;
        const PostArtifactSave.Flag Old = PostArtifactSave.Flag.Entered | PostArtifactSave.Flag.ChaseOver | PostArtifactSave.Flag.InRoom380, S = PostArtifactSave.Flag.Synchronized, P = PostArtifactSave.Flag.PowerOn, G = PostArtifactSave.Flag.GeneratorOn, L = PostArtifactSave.Flag.LiftOn;
        try
        {
            foreach (var (f, s) in new[] { (Old | S, StationPower.Step.Coupled), (Old | S | P, StationPower.Step.PowerOn), (Old | S | P | G, StationPower.Step.GeneratorOn), (Old | S | P | G | L, StationPower.Step.LiftOn), (PostArtifactSave.Flag.Entered | PostArtifactSave.Flag.ChaseOver, StationPower.Step.Apart), (Old, StationPower.Step.Apart) })
            { bool ok = await Load(f); Say(ok && Whole(s), $"loaded with {f}: {(p ? p.Now.ToString() : "-")}"); }
            // the old save goes on: each step is written the moment it happens
            var pl = Object.FindAnyObjectByType<PlayerMovement>(); Say(pl != null, "player at " + (pl ? pl.SimulatedPosition.ToString("F1") : "-"));
            p.startOne.Interact(); p.regulatorOne.Set(p.one.goodAt); p.regulatorTwo.Set(p.two.goodAt); Say(await Until(() => p.InStep, 12f), "both right"); Say(PostArtifactSave.Flags == Old, "nothing of the adjusting is saved: " + PostArtifactSave.Flags);
            await Secs(0.6f); p.couple.Interact(); Say(await Until(() => PostArtifactSave.Has(S), 6f), "coupled is saved"); await Until(() => p.incoming.All(l => l.on), 4f);
            p.transfer.Interact(); Say(await Until(() => PostArtifactSave.Has(P), 3f), "power is saved"); await Until(() => p.generator.powered && p.room.Level > 0.99f, 9f);
            p.generator.start.Interact(); Say(await Until(() => PostArtifactSave.Has(G), 2f), "set is saved"); await Until(() => p.generator.Ready, 20f); p.generator.feeder.Interact(); Say(await Until(() => PostArtifactSave.Has(L), 4f), "lift is saved: " + PostArtifactSave.Flags);
            Say(await Load(PostArtifactSave.Flags) && Whole(StationPower.Step.LiftOn), "loaded again: " + p.Now);
        }
        catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
    public static string Set(int step) { p = StationPower.Instance; p.Restore((StationPower.Step)step); return p.Now.ToString(); }
}
