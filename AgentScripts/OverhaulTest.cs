using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Threshold;

/// Tests of the stalker overhaul in the real Threshold scene (play mode): the lockers and machine housings, throwing,
/// the sheeting, the sleeping start, the gait (foot slip, hand plants, skids) and the voice. Each returns a report;
/// run them one per play session with a fresh Threshold save (scratchpad batch.sh).
public static class OverhaulTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static ThresholdStage stage; static Stalker st; static MazeGraph graph;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s, bool crouch = false) { float t = Time.time + s; while (Time.time < t) { SetInput(Vector2.zero, crouch); await Frame(); } }
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        stage = Object.FindAnyObjectByType<ThresholdStage>();
        st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include); graph = Object.FindAnyObjectByType<MazeGraph>();
        ThresholdStage.SkipFirstSleep = true;
        if (st && st.Current == Stalker.State.Dormant) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
    }

    static void SetInput(Vector2 move, bool crouch = false, bool run = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, run);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
    }

    static async Task Place(Vector3 feet, Vector3 face, bool crouch = false)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(face).normalized));
        await Secs(0.4f, crouch);
    }

    static float MaxNoise(float since, NoiseKind? kind = null)
    {
        float r = 0f; foreach (var e in Noise.Recent) if (e.byPlayer && e.time >= since && (kind == null || e.kind == kind)) r = Mathf.Max(r, e.radius); return r;
    }

    /// Get into a prop (quick, or careful = crouched). Returns false if it never shut.
    static async Task<bool> Enter(HideProp p, bool careful)
    {
        await Place(p.exitPoint.position, -p.transform.forward, careful);
        lastWhy = $"canInteract {p.CanInteract(Vector3.zero)} busy {p.Busy} occupied {(HideProp.Occupied ? HideProp.Occupied.name : "-")} grounded {pm.IsGrounded} moveEnabled {pm.enabled} crouching {pm.IsCrouching}";
        p.Interact();
        float t = Time.time + 6f;
        while (Time.time < t && !p.ConcealsFully) { SetInput(Vector2.zero, careful); await Frame(); }
        return p.ConcealsFully;
    }

    static async Task Leave(HideProp p)
    {
        if (HideProp.Occupied != p) return;
        HideProp.SimulateLeave = true;
        float t = Time.time + 6f;
        while (Time.time < t && (HideProp.Occupied != null || p.Busy)) await Frame();
        HideProp.SimulateLeave = false;
        await Secs(0.3f);
    }

    static string lastWhy = "";
    static HideProp First(HideProp.Kind k) { foreach (var p in HideProp.All) if (p && p.kind == k) return p; return null; }

    // ------------------------------------------------------------------ the hiding props
    public static async Task<string> Props()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine($"props in the scene: {HideProp.All.Count}");
            foreach (var kind in new[] { HideProp.Kind.Locker, HideProp.Kind.Machine })
            {
                var p = First(kind);
                if (p == null) { sb.AppendLine($"no {kind}  FAIL"); continue; }
                st.ResetTo(graph.Centre(graph.Index(1, 1))); st.canSee = false;
                Noise.Reset();
                // quick: loud
                float t0 = Time.time;
                bool inQuick = await Enter(p, false);
                float quick = MaxNoise(t0, NoiseKind.Interact);
                bool moveOff = !pm.enabled, eyeOk = Vector3.Distance(pm.GetComponent<PlayerCameraController>().cameraPivot.position, p.eye.position) < 0.12f;
                sb.AppendLine($"{p.name}: quick entry shut {inQuick}, noise {quick:0.0} m, movement off {moveOff}, eye at the slats {eyeOk}  {Ok(inQuick && quick >= 10f && moveOff && eyeOk)}");
                // knock: a hard head turn inside
                int k0 = p.Knocks; var lockWas = Cursor.lockState; Cursor.lockState = CursorLockMode.Locked;
                var pivot = pm.GetComponent<PlayerCameraController>().cameraPivot;
                for (int i = 0; i < 6; i++) { typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, new Vector2(i % 2 == 0 ? 60f : -60f, 0f)); await Frame(); }
                Cursor.lockState = lockWas;
                sb.AppendLine($"  hard head turns inside: knocks {p.Knocks - k0}  INFO (needs a locked cursor, which a test in the editor may not get)");
                await Leave(p);
                float off = Vector3.Distance(Flat(pm.SimulatedPosition), Flat(p.exitPoint.position));
                sb.AppendLine($"  left: free {HideProp.Occupied == null && pm.enabled}, at the exit ({off:0.00} m off)  {Ok(HideProp.Occupied == null && pm.enabled && off < 0.6f)}");
                // careful: quiet
                Noise.Reset(); t0 = Time.time;
                bool inCareful = await Enter(p, true);
                float careful = MaxNoise(t0, NoiseKind.Interact);
                sb.AppendLine($"  careful (crouched) entry: shut {inCareful}, noise {careful:0.0} m  {Ok(inCareful && careful < 6f && careful < quick)}");
                await Leave(p);
            }

            // unseen and quiet inside a locker, the stalker comes to that cell on another sound: it may listen, it must not open it
            var lk = First(HideProp.Kind.Locker);
            if (lk)
            {
                st.canSee = true;
                st.ResetTo(graph.StandNear(lk.transform.position + lk.transform.forward * 26f));
                await Enter(lk, true);
                int c0 = stage.Catches, op0 = st.PropsOpened, in0 = st.PropsInspected;
                await Secs(1.0f);
                Noise.Emit(lk.transform.position + lk.transform.forward * 4f + lk.transform.right * 3f, 30f, NoiseKind.Object, false);
                float t = Time.time;
                while (Time.time - t < 70f && !(st.Current == Stalker.State.Patrol && Time.time - t > 10f)) await Frame();
                sb.AppendLine($"quiet and unseen in {lk.name}, a sound outside draws it there: inspected {st.PropsInspected - in0}, opened {st.PropsOpened - op0}, caught {stage.Catches > c0}  {Ok(stage.Catches == c0 && st.PropsOpened == op0)}");
                await Leave(lk);

                // seen getting in: it comes straight to it and tears it open
                st.ResetTo(graph.StandNear(lk.transform.position + lk.transform.forward * 9f));
                st.transform.rotation = Quaternion.LookRotation(Flat(lk.transform.position - st.transform.position));
                st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
                c0 = stage.Catches; op0 = st.PropsOpened; int sg0 = st.Sightings; var modes = new List<string>(); System.Action<Stalker.Mode> onMode = m => modes.Add(m.ToString()); st.ModeChanged += onMode;
                await Place(lk.exitPoint.position, -lk.transform.forward);
                lk.Interact();
                t = Time.time;
                while (Time.time - t < 30f && stage.Catches == c0) await Frame();
                st.ModeChanged -= onMode;
                sb.AppendLine($"  (sightings {st.Sightings - sg0}, awareness {st.Awareness:0.00}, calm {st.Calm}, at {P(st.transform.position)} vs locker {P(lk.transform.position)}, modes: {string.Join(">", modes)})");
                sb.AppendLine($"seen getting into {lk.name} from 9 m: opened {st.PropsOpened - op0}, caught {stage.Catches > c0} after {Time.time - t:0.0} s  {Ok(stage.Catches > c0)}");
                await Secs(2f);
                if (HideProp.Occupied) HideProp.Occupied.Release();
            }
        }
        finally { HideProp.SimulateLeave = false; if (HideProp.Occupied) HideProp.Occupied.Release(); SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ throwing
    public static async Task<string> Throw()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine($"throwables: {Throwable.All.Count}, hand {(ThrowHand.Instance ? "on " + ThrowHand.Instance.name : "missing")}  {Ok(Throwable.All.Count > 0 && ThrowHand.Instance)}");
            Throwable th = null; foreach (var t in Throwable.All) if (t && !t.Held) { th = t; break; }
            if (th == null || !ThrowHand.Instance) return sb.ToString();
            // stand in a cell, throw down the corridor; the stalker two cells away, out of sight
            int cell = graph.NearestCell(th.transform.position);
            var nb = new List<int>(graph.Neighbours(cell));   // (the graph reuses its list)
            Vector3 c = graph.Centre(cell), dir = nb.Count > 0 ? (graph.Centre(nb[0]) - c).normalized : Vector3.forward;
            await Place(c - dir * 3f, dir);
            // the stalker two cells on, the way the throw goes (the impact lands about a cell out, so it is ~1 cell from it)
            int far = nb.Count > 0 ? nb[0] : cell; foreach (int n2 in graph.Neighbours(far)) if (n2 != cell) { far = n2; break; }
            st.canSee = false; st.ResetTo(graph.Centre(far)); st.Debug_ForceState(Stalker.State.Patrol, graph.Centre(far));
            sb.AppendLine($"  throw cell {graph.X(cell)},{graph.Z(cell)}, stalker cell {graph.X(far)},{graph.Z(far)} at {P(st.transform.position)}, mode {st.CurrentMode}");
            th.Interact();
            await Secs(0.2f);
            sb.AppendLine($"picked up: held {ThrowHand.Instance.Held == th}  {Ok(ThrowHand.Instance.Held == th)}");
            Noise.Reset();
            int hits0 = th.Hits; float t0 = Time.time;
            ThrowHand.SimulateThrow = true;
            while (Time.time - t0 < 4f && th.Hits == hits0) await Frame();
            float r = 0f; Vector3 at = default; foreach (var e in Noise.Recent) if (e.kind == NoiseKind.Object && e.radius > r) { r = e.radius; at = e.position; }
            sb.AppendLine($"thrown: hit {th.Hits > hits0} at {P(th.transform.position)}, {Vector3.Distance(th.transform.position, pm.SimulatedPosition):0.0} m away, noise {r:0.0} m  {Ok(th.Hits > hits0 && r >= 10f)}");
            sb.AppendLine($"  just after the hit: stalker at {P(st.transform.position)}, {graph.WalkDistance(at, st.transform.position):0} m by the corridors, mode {st.CurrentMode}, heard {st.Heard}");
            float t1 = Time.time; float best = 999f; bool went = false;
            while (Time.time - t1 < 25f)
            {
                went |= st.Current == Stalker.State.Investigate || st.Current == Stalker.State.Search || st.Current == Stalker.State.Listen;
                best = Mathf.Min(best, Vector3.Distance(Flat(st.transform.position), Flat(at)));
                await Frame();
            }
            sb.AppendLine($"the stalker 2 cells away: reacted {went}, came within {best:0.0} m of the impact, now {st.CurrentMode}; objects inspected {st.ObjectsInspected}  {Ok(went && best < 6f)}");
            sb.AppendLine($"  player stayed at {P(pm.SimulatedPosition)}: {Vector3.Distance(Flat(st.transform.position), Flat(pm.SimulatedPosition)):0.0} m from it  INFO (distraction)");
        }
        finally { ThrowHand.SimulateThrow = false; SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ sheeting
    public static async Task<string> Sheets()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            sb.AppendLine($"sheeted alcoves: {HangingStrips.All.Count}  {Ok(HangingStrips.All.Count > 0)}");
            if (HangingStrips.All.Count == 0) return sb.ToString();
            var hs = HangingStrips.All[0];
            HidingSpot spot = null; float bd = 99f;
            foreach (var s in HidingSpot.Spots) { float d = Vector3.Distance(s.mouth.position, hs.transform.position); if (d < bd) { bd = d; spot = s; } }
            Vector3 deep = spot.deep.position; deep.y = graph.origin.y;
            await Place(deep, -spot.Direction);
            await Secs(2.5f);
            Vector3 eye = pm.SimulatedPosition + Vector3.up * 1.6f;
            Vector3 look = spot.mouth.position - spot.Direction * 7f + Vector3.up * 3f;
            bool still = HangingStrips.Blocks(look, eye);
            sb.AppendLine($"{hs.name}: standing still behind it, sway {hs.Sway:0.00}: blocks sight from 7 m out {still}  {Ok(still)}");
            // the stalker in front, looking in: does it see?
            st.enabled = false;
            st.transform.position = graph.StandNear(spot.mouth.position - spot.Direction * 6f); st.transform.rotation = Quaternion.LookRotation(Flat(deep - st.transform.position));
            Physics.SyncTransforms();
            bool seenStill = st.InSight(out _, out _);
            sb.AppendLine($"  the stalker 6 m out looking straight in: sees the player {seenStill}  {Ok(!seenStill)}");
            // move behind it: rustle, sway, gaps
            int r0 = hs.Rustles; Noise.Reset(); float t0 = Time.time;
            pm.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, spot.Direction));
            float tEnd = Time.time + 1.2f; float maxSway = 0f; bool shown = false;
            while (Time.time < tEnd) { SetInput(new Vector2(0f, 1f)); await Frame(); pm.transform.rotation = Quaternion.LookRotation(Flat(spot.mouth.position - pm.SimulatedPosition)); maxSway = Mathf.Max(maxSway, hs.Sway); shown |= !HangingStrips.Blocks(look, pm.SimulatedPosition + Vector3.up * 1.6f); }
            SetInput(Vector2.zero);
            sb.AppendLine($"  walking out through it: rustles {hs.Rustles - r0}, noise {MaxNoise(t0, NoiseKind.Interact):0.0} m, sway peak {maxSway:0.00}, gaps showed {shown}  {Ok(hs.Rustles > r0 && shown)}");
            await Secs(6f);
            sb.AppendLine($"  six seconds later: sway {hs.Sway:0.00} (settles)  {Ok(hs.Sway <= hs.revealSway)}");
            st.enabled = true;
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.enabled = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ the sleeping start
    public static async Task<string> Dormant()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            int sc = graph.NearestCell(st.transform.position);
            st.ResetTo(graph.Centre(sc));
            st.BeginDormant(120f);
            await Secs(1f);
            sb.AppendLine($"asleep: mode {st.CurrentMode}, speed {st.Speed:0.0}  {Ok(st.CurrentMode == Stalker.Mode.Dormant && st.Speed < 0.05f)}");
            int woke = 0; System.Action onWoke = () => woke++; st.Woke += onWoke;
            // crouch-walk one cell away: it sleeps on
            var nb = graph.Neighbours(sc);
            Vector3 c = graph.Centre(nb.Count > 0 ? nb[0] : sc);
            await Place(c, graph.Centre(sc) - c, true);
            float t = Time.time + 4f;
            pm.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, Flat(graph.Centre(sc) - c)));
            while (Time.time < t) { SetInput(new Vector2(0f, 1f), true); await Frame(); }
            SetInput(Vector2.zero);
            await Secs(2f);
            sb.AppendLine($"crouch-walking one cell away: still asleep {st.CurrentMode == Stalker.Mode.Dormant}  {Ok(woke == 0 && st.CurrentMode == Stalker.Mode.Dormant)}");
            // run toward it: it wakes
            await Place(c, graph.Centre(sc) - c);
            t = Time.time + 2.5f; float wokeAt = -1f;
            while (Time.time < t || (wokeAt < 0f && Time.time < t + 4f)) { SetInput(Time.time < t ? new Vector2(0f, 1f) : Vector2.zero, false, true); if (woke > 0 && wokeAt < 0f) wokeAt = Time.time; await Frame(); }
            SetInput(Vector2.zero);
            await Secs(3f);
            sb.AppendLine($"running toward it: woke {woke > 0}, now {st.CurrentMode}  {Ok(woke > 0 && st.CurrentMode != Stalker.Mode.Dormant)}");
            st.Woke -= onWoke;
            // and on its own, after the time runs out
            st.ResetTo(graph.Centre(sc)); st.BeginDormant(3f);
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            await Secs(8f);
            sb.AppendLine($"left alone with a 3 s sleep: awake after 8 s {st.CurrentMode != Stalker.Mode.Dormant}  {Ok(st.CurrentMode != Stalker.Mode.Dormant)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ the gait
    public static async Task<string> Gait()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var b = st.body;
        try
        {
            st.canSee = false;
            // walk a patrol for a while
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            b.MaxPlantedSlip = 0f; int s0 = b.Steps;
            await Secs(15f);
            sb.AppendLine($"patrol 15 s: {b.Steps - s0} steps, worst planted-foot slip {b.MaxPlantedSlip * 100f:0.0} cm  {Ok(b.Steps - s0 > 5 && b.MaxPlantedSlip < 0.06f)}");
            // a chase across corners: pursue an estimate far off
            b.MaxPlantedSlip = 0f; s0 = b.Steps; int h0 = b.HandPlants, k0 = b.Skids;
            float peak = 0f;
            var far = graph.Centre(graph.Index(2, 11));
            st.Debug_ForceState(Stalker.State.Pursue, far);
            float t = Time.time;
            int bad = 0, frames = 0;
            while (Time.time - t < 12f) { b.MaxPlantedSlip = 0f; await Frame(); frames++; if (b.MaxPlantedSlip > 0.1f) bad++; peak = Mathf.Max(peak, st.Speed); }
            sb.AppendLine($"pursuit 12 s: peak {peak:0.0} m/s, {b.Steps - s0} steps, {b.HandPlants - h0} hand plants, {b.Skids - k0} skids, frames with a planted foot off by > 10 cm: {bad} of {frames}  {Ok(b.Steps - s0 > 8 && bad <= frames / 200 + 1 && b.HandPlants - h0 > 0)}");
            sb.AppendLine($"  stumbles so far {b.Stumbles}  INFO");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    /// Where the planted-foot slip comes from: each frame the slip grows past 10 cm, what the creature was doing.
    public static async Task<string> GaitDiag()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var b = st.body;
        try
        {
            st.canSee = false;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            await Secs(1f);
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(2, 11)));
            int lines = 0; Vector3 last = st.transform.position;
            float t = Time.time;
            while (Time.time - t < 12f && lines < 25)
            {
                b.MaxPlantedSlip = 0f;
                await Frame();
                Vector3 p = st.transform.position; float moved = Vector3.Distance(p, last); last = p;
                if (b.MaxPlantedSlip > 0.1f)
                {
                    lines++;
                    sb.AppendLine($"t {Time.time - t:0.00} slip {b.MaxPlantedSlip:0.00} m, speed {st.Speed:0.0}, moved {moved:0.00} m in {Time.deltaTime * 1000f:0} ms, state {st.Current}, skids {b.Skids}, stumbles {b.Stumbles}, steps {b.Steps}");
                }
            }
            sb.AppendLine($"done: {lines} frames over 10 cm");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ voice
    public static async Task<string> Voice()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var v = st.GetComponent<StalkerVoice>();
        try
        {
            int n = v.breathClose.Length + v.callFar.Length + v.throat.Length + v.scream.Length + v.detect.Length + v.investigate.Length + v.pursuit.Length + v.lost.Length + v.foundHide.Length;
            sb.AppendLine($"clip bank: {n} voice clips, breath loops {(v.breathCalm ? v.breathCalm.name : "-")}/{(v.breathHunting ? v.breathHunting.name : "-")}  {Ok(n >= 30 && v.breathCalm && v.breathHunting)}");
            var said = new HashSet<string>();
            // wander, then a chase, then losing the player
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            st.ResetTo(graph.Centre(graph.Index(8, 8))); st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
            float t = Time.time; while (Time.time - t < 25f) { said.Add(v.LastSaid); await Frame(); }
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(8, 12)));
            t = Time.time; while (Time.time - t < 10f) { said.Add(v.LastSaid); await Frame(); }
            st.Debug_ForceState(Stalker.State.Search, st.transform.position);
            t = Time.time; while (Time.time - t < 15f) { said.Add(v.LastSaid); await Frame(); }
            said.Remove("");
            sb.AppendLine($"over 50 s of wandering, pursuit and search it said: {string.Join(", ", said)} ({v.Said} sounds)  {Ok(said.Count >= 2)}");
            sb.AppendLine($"breathing {(v.breath && v.breath.isPlaying)}, hunting breath {(v.breathHunt && v.breathHunt.isPlaying)}  {Ok(v.breath && v.breath.isPlaying)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }
}
