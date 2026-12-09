using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Threshold;

// Play Mode checks for the Threshold (Citadel stage II). Open Assets/Scenes/Citadel/Citadel_Stage_02.unity, enter
// Play Mode, then run an entry. Shots(dir) photographs the places that follow the two references.
public static class ThresholdTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static ThresholdStage stage; static CheckpointManager cm; static Stalker st; static MazeGraph graph;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.00},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        stage = Object.FindAnyObjectByType<ThresholdStage>(); cm = Object.FindAnyObjectByType<CheckpointManager>();
        st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include); graph = Object.FindAnyObjectByType<MazeGraph>();
    }

    static void SetInput(Vector2 move, bool jump = false, bool crouch = false, bool run = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, run);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }

    static async Task Go(Vector3 feet, Vector3 dir)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(dir));
        for (int i = 0; i < 12; i++) { SetInput(Vector2.zero); await Frame(); }
    }

    static async Task<Vector3> Walk(Vector3 dir, float seconds, bool crouch = false, bool run = false, bool jumpAtStart = false)
    {
        pm.transform.rotation = Quaternion.LookRotation(dir);
        float t = Time.time + seconds; bool j = jumpAtStart;
        while (Time.time < t) { SetInput(new Vector2(0f, 1f), j, crouch, run); j = false; await Frame(); }
        for (int i = 0; i < 8; i++) { SetInput(Vector2.zero, false, crouch); await Frame(); }
        return pm.SimulatedPosition;
    }

    static Vector3 Cell(int x, int z) => graph.Centre(graph.Index(x, z));

    // ------------------------------------------------------------------ structure
    /// The maze: connected, no dead ends; every fragment, hiding spot and checkpoint where it can be reached.
    public static string Structure()
    {
        Bind();
        var sb = new StringBuilder();
        var d = graph.StepsFrom(graph.Index(8, 0));
        int unreachable = 0, dead = 0;
        for (int i = 0; i < graph.Count; i++) { if (d[i] == int.MaxValue) unreachable++; if (graph.Degree(i) < 2) dead++; }
        sb.AppendLine($"cells {graph.Count}: unreachable {unreachable}, dead ends {dead}  {Ok(unreachable == 0 && dead == 0)}");
        int far = 0; for (int i = 0; i < graph.Count; i++) if (d[i] != int.MaxValue) far = Mathf.Max(far, d[i]);
        sb.AppendLine($"longest walk from the entrance: {far} cells ({far * graph.cell:0} m)");
        // fragments: standing room around each, not inside stone
        foreach (var f in stage.fragments)
        {
            var p = f.transform.position;
            bool buried = Physics.CheckSphere(p + Vector3.up * 0.55f, 0.15f, ~0, QueryTriggerInteraction.Ignore);
            bool floor = Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, 1.2f);
            sb.AppendLine($"fragment {f.index} {FragmentShapes.Names[f.index]} at {P(p)}: inside stone {buried}, rests on something {floor}  {Ok(!buried && floor)}");
        }
        int spotsBad = 0;
        foreach (var s in HidingSpot.Spots)
        {
            bool deepFree = !Physics.CheckCapsule(s.deep.position + Vector3.up * 0.45f, s.deep.position + Vector3.up * (s.interactive ? 1.4f : 0.5f), 0.35f, ~0, QueryTriggerInteraction.Ignore);
            bool mouthFree = !Physics.CheckSphere(s.mouth.position + Vector3.up * 1f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
            if (!deepFree || !mouthFree) { spotsBad++; sb.AppendLine($"  spot {s.name}: deep free {deepFree}, mouth free {mouthFree}"); }
        }
        sb.AppendLine($"hiding spots {HidingSpot.Spots.Count}: blocked {spotsBad}  {Ok(spotsBad == 0)}");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ hearing
    /// Sound levels and the stalker's response: still = nothing; crouching barely carries; walking carries a little;
    /// running carries far; a hard landing on iron rings out. Sounds behind walls travel the long way round.
    public static async Task<string> Hearing()
    {
        Bind(); ir.enabled = false; st.canSee = false;
        var sb = new StringBuilder();
        var noise = pm.GetComponent<PlayerNoise>();
        try
        {
            st.gameObject.SetActive(false);
            // what each movement emits
            var start = Cell(3, 6);
            async Task<(int n, float r)> Measure(bool crouch, bool run, float secs)
            {
                await Go(start, Vector3.forward);
                int n0 = Noise.Recent.Count; Noise.Recent.Clear();
                float tEnd = Time.time + secs;
                pm.transform.rotation = Quaternion.LookRotation(Vector3.right);
                while (Time.time < tEnd) { SetInput(new Vector2(0f, crouch || run || secs > 0 ? 1f : 0f), false, crouch, run); await Frame(); }
                SetInput(Vector2.zero);
                float r = 0f; foreach (var e in Noise.Recent) if (e.byPlayer) r = Mathf.Max(r, e.radius);
                return (Noise.Recent.Count, r);
            }
            await Go(start, Vector3.forward); Noise.Recent.Clear(); await Secs(1.5f);
            int still = Noise.Recent.FindAll(e => e.byPlayer).Count;
            sb.AppendLine($"standing still 1.5 s: {still} sounds  {Ok(still == 0)}");
            var c = await Measure(true, false, 0.8f); sb.AppendLine($"crouch-walking: {c.n} steps, carries {c.r:0.0} m");
            var w = await Measure(false, false, 0.8f); sb.AppendLine($"walking: {w.n} steps, carries {w.r:0.0} m");
            var r = await Measure(false, true, 1.2f); sb.AppendLine($"running: {r.n} steps, carries {r.r:0.0} m");
            sb.AppendLine($"crouch < walk < run: {Ok(c.r < w.r && w.r < r.r && c.r < 3f && r.r > 18f)}");
            await Go(start, Vector3.forward); Noise.Recent.Clear();
            SetInput(Vector2.zero, true); await Secs(1.2f);
            float jl = 0f; foreach (var e in Noise.Recent) if (e.kind == NoiseKind.Land || e.kind == NoiseKind.Jump) jl = Mathf.Max(jl, e.radius);
            sb.AppendLine($"jump and land on stone: carries {jl:0.0} m  {Ok(jl > w.r)}");
            // land on the iron plinth
            var iron = GameObject.Find("IronPlinth_Top");
            var acoustics = iron.GetComponent<SurfaceAcoustics>();
            sb.AppendLine($"iron plinth marked hollow: {(acoustics != null ? $"loudness {acoustics.loudness:0.0}" : "no")}  {Ok(acoustics != null)}");
            await Go(iron.transform.position + new Vector3(2.2f, 3.5f, 2.2f), Vector3.forward); Noise.Recent.Clear();
            await Secs(1.2f);
            float il = 0f; foreach (var e in Noise.Recent) if (e.kind == NoiseKind.Land) il = Mathf.Max(il, e.radius);
            sb.AppendLine($"drop 2.6 m onto iron: carries {il:0.0} m");
            // the same drop onto stone, beside it: the iron must be the louder of the two
            await Go(iron.transform.position + new Vector3(-4.2f, 3.5f - 0.9f, 0f), Vector3.forward); Noise.Recent.Clear();
            await Secs(1.2f);
            float sl = 0f; foreach (var e in Noise.Recent) if (e.kind == NoiseKind.Land) sl = Mathf.Max(sl, e.radius);
            sb.AppendLine($"the same drop onto stone beside it: carries {sl:0.0} m  {Ok(il > sl * 1.5f)}");

            // the stalker hears through the corridors, not through stone
            st.gameObject.SetActive(true);
            st.ResetTo(Cell(8, 8)); await Frame();
            float straight = 0f, walk = 0f; int found = -1;
            for (int i = 0; i < graph.Count && found < 0; i++)
            {
                var p = graph.Centre(i); straight = Vector3.Distance(p, st.transform.position); walk = graph.WalkDistance(p, st.transform.position);
                if (straight < 14f && walk > 40f) found = i;
            }
            if (found >= 0)
            {
                int h0 = st.Heard;
                Noise.Emit(graph.Centre(found), 24f, NoiseKind.Step, true); await Frame();
                sb.AppendLine($"a run step {straight:0} m away in a straight line but {walk:0} m round by the corridors: heard {st.Heard > h0}  {Ok(st.Heard == h0)}");
            }
            int h1 = st.Heard;
            Noise.Emit(st.transform.position + st.transform.forward * 6f, 24f, NoiseKind.Step, true); await Frame();
            sb.AppendLine($"the same step 6 m away in the open: heard {st.Heard > h1}, state {st.Current}  {Ok(st.Heard > h1)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; if (st) { st.gameObject.SetActive(true); st.canSee = true; } }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ the hunt
    /// A real sequence: the player walks near the stalker (it listens, investigates the guessed spot), the player
    /// stays still (it searches, gives up, goes back to patrol); a loud run makes it give chase; it loses the trail
    /// when the player hides deep and silent; touching a careless player sends them to the checkpoint with
    /// fragments kept.
    public static async Task<string> Hunt()
    {
        Bind(); ir.enabled = false; st.canSee = false;
        var sb = new StringBuilder();
        try
        {
            // 1. a quiet walk 5 m from it: heard faintly -> listen -> investigate the guessed spot -> search -> back to patrol
            st.ResetTo(Cell(3, 6)); await Go(Cell(3, 6) + new Vector3(5f, 0f, 0f), Vector3.right);
            int c0 = stage.Catches;
            await Walk(Vector3.right, 0.5f);
            sb.AppendLine($"walked ~6 m from it: heard {st.Heard} times, state {st.Current}, guess off by {Vector3.Distance(st.Estimate, pm.SimulatedPosition):0.0} m  {Ok(st.Current == Stalker.State.Listen || st.Current == Stalker.State.Investigate)}");
            float tl = Time.time; var seen = new HashSet<Stalker.State>();
            while (Time.time - tl < 120f && !(st.Current == Stalker.State.Patrol || st.Current == Stalker.State.Return) && stage.Catches == c0) { seen.Add(st.Current); await Frame(); }
            sb.AppendLine($"player still: after {Time.time - tl:0} s it went through {string.Join(", ", seen)}; now {st.Current}; caught {stage.Catches > c0}");
            if (stage.Catches > c0) { await Secs(4f); ir.enabled = false; }   // let the respawn (fade, checkpoint, stalker sent away) finish
            // 1b. the same walk far away by the corridors: not heard
            st.ResetTo(Cell(3, 6)); await Go(Cell(5, 6), Vector3.right); int hh = st.Heard;
            await Walk(Vector3.right, 0.6f);
            sb.AppendLine($"walked {graph.WalkDistance(pm.SimulatedPosition, st.transform.position):0} m (by the corridors) from it: heard {st.Heard > hh}  {Ok(st.Heard == hh)}");

            // 2. a run 9 m from it: pursuit
            st.ResetTo(Cell(8, 4)); await Go(Cell(8, 6), Vector3.back);
            await Walk(Vector3.back, 1.2f, false, true);
            sb.AppendLine($"ran toward it from 24 m: state {st.Current}  {Ok(st.Current == Stalker.State.Pursue)}");
            // and the trail goes cold when the runner stops, far off and silent
            await Go(Cell(8, 9), Vector3.forward);
            float tp = Time.time; while (Time.time - tp < 30f && st.Current == Stalker.State.Pursue) { SetInput(Vector2.zero); await Frame(); }
            sb.AppendLine($"runner gone quiet far off: pursuit ended after {Time.time - tp:0.0} s, now {st.Current}  {Ok(st.Current != Stalker.State.Pursue)}");

            // 3. hide deep in a crawl space, silent: it searches (feels in from the mouth) and does not find the player
            HidingSpot crawl = null;
            foreach (var s in HidingSpot.Spots) if (!s.interactive && graph.Z(graph.NearestCell(s.deep.position)) >= 6 && graph.Z(graph.NearestCell(s.deep.position)) <= 7) { crawl = s; break; }
            st.ResetTo(graph.StandNear(crawl.mouth.position + (crawl.mouth.position - crawl.deep.position).normalized * 12f));
            await Go(crawl.deep.position, crawl.Direction);
            SetInput(Vector2.zero, false, true); for (int i = 0; i < 20; i++) { SetInput(Vector2.zero, false, true); await Frame(); }
            int c1 = stage.Catches;
            Noise.Emit(crawl.mouth.position, 30f, NoiseKind.Object, false);  // something drew it here (a slab fell)
            float t3 = Time.time; bool reached = false, wasPursue = false;
            while (Time.time - t3 < 120f && !((st.Current == Stalker.State.Patrol || st.Current == Stalker.State.Return) && Time.time - t3 > 5f))
            {
                SetInput(Vector2.zero, false, true);
                reached |= st.Reaching && Vector3.Distance(st.transform.position, crawl.mouth.position) < 1.5f;
                wasPursue |= st.Current == Stalker.State.Pursue;
                await Frame();
            }
            sb.AppendLine($"hidden deep, crouched, silent: it felt in at the mouth {reached}; caught {stage.Catches > c1}; it went back to {st.Current}  {Ok(stage.Catches == c1)}");
            sb.AppendLine($"  hidden flag while there: {stage.Hidden}");

            // 4. a shallow alcove is not safe when it reaches in
            HidingSpot shallow = null;
            foreach (var s in HidingSpot.Spots) if (s.name.EndsWith("_shallow")) { shallow = s; break; }
            if (shallow != null)
            {
                st.ResetTo(graph.StandNear(shallow.mouth.position + shallow.Direction * -10f));
                await Go(shallow.deep.position, -shallow.Direction);
                int c2 = stage.Catches;
                Noise.Emit(shallow.mouth.position, 30f, NoiseKind.Object, false);
                float t4 = Time.time;
                while (Time.time - t4 < 30f && stage.Catches == c2) { SetInput(Vector2.zero); await Frame(); }
                sb.AppendLine($"standing at the back of a shallow recess ({shallow.name}) while it searches there: caught {stage.Catches > c2}  {Ok(stage.Catches > c2)}");
                await Secs(3.5f);
                sb.AppendLine($"  back at checkpoint {cm.Current?.name} at {P(pm.SimulatedPosition)}, fragments kept {ThresholdSave.TakenCount}");
            }
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ sight
    /// What it sees: a player in the open ahead of it; not one behind it, behind stone or deep in a hiding place.
    /// Live: it walks toward a player standing in its way, stops, screams, runs at them and catches them.
    public static async Task<string> Vision()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var voice = st.GetComponent<StalkerVoice>();
        try
        {
            st.enabled = false;
            var a = Cell(8, 5); var b = Cell(8, 4);
            sb.AppendLine($"long axis cells 12 m apart, {graph.WalkDistance(a, b):0} m by the corridors");
            async Task<bool> Check(Vector3 stalkerAt, Vector3 faceTo, Vector3 playerAt, bool crouch = false)
            {
                st.transform.position = stalkerAt;
                var f = faceTo - stalkerAt; f.y = 0f; st.transform.rotation = Quaternion.LookRotation(f);
                await Go(playerAt, Vector3.forward);
                for (int i = 0; i < 10; i++) { SetInput(Vector2.zero, false, crouch); await Frame(); }
                return st.InSight(out _);
            }
            sb.AppendLine($"standing in the open 12 m ahead of it: seen {await Check(a, b, b)}  {Ok(await Check(a, b, b))}");
            bool behind = await Check(a, a + (a - b), b);
            sb.AppendLine($"12 m behind it: seen {behind}  {Ok(!behind)}");
            var far = Cell(8, 5) + (Cell(8, 4) - Cell(8, 5)) * 2.4f;
            bool farOff = await Check(a, b, graph.StandNear(far));
            sb.AppendLine($"~29 m ahead (past its range): seen {farOff}  {Ok(!farOff)}");
            var c = Cell(8, 8); int found = -1;
            for (int i = 0; i < graph.Count && found < 0; i++)
            {
                var p = graph.Centre(i); float straight = Vector3.Distance(p, c), walk = graph.WalkDistance(p, c);
                if (straight < 14f && walk > 40f) found = i;
            }
            if (found >= 0)
            {
                bool wall = await Check(c, graph.Centre(found), graph.Centre(found));
                sb.AppendLine($"facing a player {Vector3.Distance(c, graph.Centre(found)):0} m away through stone: seen {wall}  {Ok(!wall)}");
            }
            HidingSpot crawl = null;
            foreach (var s in HidingSpot.Spots) if (!s.interactive) { crawl = s; break; }
            if (crawl != null)
            {
                var front = graph.StandNear(crawl.mouth.position - crawl.Direction * 2.5f);
                bool hid = await Check(front, crawl.deep.position, crawl.deep.position, true);
                sb.AppendLine($"deep in a crawl space, it standing at the mouth looking in: seen {hid}  {Ok(!hid)}");
            }

            // live: it walks toward a player standing in its way
            st.enabled = true;
            st.ResetTo(a);
            await Go(b, a - b);
            int s0 = st.Sightings, scr0 = voice ? voice.Screams : 0, c0 = stage.Catches;
            st.Debug_ForceState(Stalker.State.Investigate, b);
            float t0 = Time.time; bool roared = false; float spottedAt = -1f;
            while (Time.time - t0 < 12f && stage.Catches == c0)
            {
                SetInput(Vector2.zero);
                if (spottedAt < 0f && st.Sightings > s0) spottedAt = Time.time - t0;
                roared |= st.Roaring;
                await Frame();
            }
            sb.AppendLine($"walking toward a player standing in its way: spotted after {spottedAt:0.0} s, screamed {roared} (voice {(voice ? voice.Screams - scr0 : -1)}), caught {stage.Catches > c0} after {Time.time - t0:0.0} s  {Ok(spottedAt >= 0f && roared && stage.Catches > c0)}");
            if (stage.Catches > c0) { await Secs(4f); ir.enabled = false; }
            sb.AppendLine($"growls so far {(voice ? voice.Growls : -1)}, breathing {(voice && voice.breath ? voice.breath.isPlaying : false)}  {Ok(voice && voice.breath && voice.breath.isPlaying)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.enabled = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ fragments, the way out, the door, the room
    /// Take all seven (walking up to each, pressing take), check the save after each, the way out opening, walk the
    /// corridor and through the door: it slams, the stalker is gone, the room is reached and saved.
    public static async Task<string> Sequence()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            st.ResetTo(Cell(16, 13));
            foreach (var f in stage.fragments)
            {
                if (!f.gameObject.activeSelf) continue;
                Vector3 at = f.transform.position;
                Vector3 back = graph.NearestCell(at) >= 0 ? (graph.Centre(graph.NearestCell(at)) - at) : Vector3.back; back.y = 0f;
                if (back.sqrMagnitude < 0.01f) back = Vector3.back;
                Vector3 stand = at + back.normalized * 1.4f; stand.y = at.y;
                if (Physics.CheckCapsule(stand + Vector3.up * 0.5f, stand + Vector3.up * 1.4f, 0.35f)) stand = at + Vector3.up * 0.02f + back.normalized * 0.9f;
                await Go(stand, at - stand);
                var cam = Camera.main.transform; cam.LookAt(f.FocusPoint);
                await Frame();
                f.Interact();
                await Frame();
                sb.AppendLine($"fragment {f.index} {FragmentShapes.Names[f.index]}: taken {!f.gameObject.activeSelf}, saved {ThresholdSave.Took(f.index)}, phase {stage.Phase}");
            }
            sb.AppendLine($"all seven: {ThresholdSave.TakenCount}  {Ok(ThresholdSave.TakenCount == 7)}; escape flag {ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen)}");
            await Secs(12f);
            sb.AppendLine($"the gate sank: {stage.gate.IsOpen && !stage.gate.slab.gameObject.activeSelf}  {Ok(stage.gate.IsOpen)}");
            // walk the way out
            st.ResetTo(Cell(0, 0));
            await Go(Cell(8, 13), Vector3.forward);
            float t0 = Time.time;
            while (Time.time - t0 < 25f && pm.SimulatedPosition.z < 236f)
            {
                var p = pm.SimulatedPosition;
                pm.transform.rotation = Quaternion.LookRotation(Vector3.forward + new Vector3(-p.x * 0.3f, 0f, 0f));
                SetInput(new Vector2(0f, 1f)); await Frame();
            }
            SetInput(Vector2.zero);
            await Secs(2f);
            sb.AppendLine($"walked the way out to {P(pm.SimulatedPosition)}; door shut {stage.door.Shut}; stalker gone {!st.gameObject.activeSelf}  {Ok(stage.door.Shut && !st.gameObject.activeSelf)}");
            sb.AppendLine($"  door saved crossed {ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)}");
            // try to go back: the door holds
            await Go(new Vector3(0f, 0f, 231f), Vector3.back);
            var back2 = await Walk(Vector3.back, 1.2f);
            sb.AppendLine($"walked back at the door: stopped at z {back2.z:0.00} (door at 229.8)  {Ok(back2.z > 229.7f)}");
            stage.door.Interact();
            sb.AppendLine($"  tried the handle: still shut {stage.door.Shut}");
            await Go(new Vector3(0f, 0f, 238f), Vector3.forward);
            await Walk(Vector3.forward, 0.6f);
            await Secs(0.5f);
            sb.AppendLine($"into room 380: in room {stage.InRoom}, saved {ThresholdSave.Has(ThresholdSave.Flag.InRoom380)}, checkpoint {ThresholdSave.Checkpoint}  {Ok(stage.InRoom && ThresholdSave.Checkpoint == 8)}");
            int doors = 0; foreach (var d in Object.FindObjectsByType<SealedDoor>()) doors++;
            sb.AppendLine($"doors in the room: {doors}  {Ok(doors == 5)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    /// After a reload: where the player is, what is taken, the door, the stalker.
    public static string Restored()
    {
        Bind();
        var sb = new StringBuilder();
        sb.AppendLine($"player at {P(pm.SimulatedPosition)} (checkpoint {ThresholdSave.Checkpoint}); taken {ThresholdSave.TakenCount}; phase {stage.Phase}");
        int hidden = 0; foreach (var f in stage.fragments) if (!f.gameObject.activeSelf) hidden++;
        sb.AppendLine($"fragments hidden in the world: {hidden} (= taken {Ok(hidden == ThresholdSave.TakenCount)})");
        sb.AppendLine($"gate open {stage.gate.IsOpen} (saved {ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen)}); door shut {stage.door.Shut} (saved {ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)}); stalker active {st.gameObject.activeSelf}; warning showing {stage.WarningShowing}");
        return sb.ToString();
    }


    // ------------------------------------------------------------------ the raised fragments, by jumping
    /// A player's hop: a short run-up from behind `from`, jump about `jumpAt` metres before the target, let go of the
    /// stick once landed near it.
    static async Task<bool> Hop(StringBuilder sb, string label, Vector3 from, Vector3 to, float runUp = 1.6f, float jumpAt = 1.9f, bool run = false)
    {
        Vector3 dir = to - from; dir.y = 0f;
        if (from.y > 0.3f && !run) runUp = Mathf.Min(runUp, 0.5f);   // on a block: no room behind
        await Go(from - dir.normalized * runUp, dir);
        float tEnd = Time.time + 3f; bool jumped = false, airborne = false;
        while (Time.time < tEnd)
        {
            Vector3 p = pm.SimulatedPosition; Vector3 left = to - p; left.y = 0f;
            if (jumped && !pm.IsGrounded) airborne = true;
            if (airborne && pm.IsGrounded && left.magnitude < 1.0f) break;
            bool jumpNow = !jumped && left.magnitude < jumpAt && pm.IsGrounded;
            if (jumpNow) jumped = true;
            pm.transform.rotation = Quaternion.LookRotation(left.sqrMagnitude > 0.01f ? left : dir);
            SetInput(new Vector2(0f, 1f), jumpNow, false, run); await Frame();
        }
        for (int i = 0; i < 40; i++) { SetInput(Vector2.zero); await Frame(); }
        var e = pm.SimulatedPosition; bool ok = Mathf.Abs(e.y - to.y) < 0.25f && Vector3.Distance(new Vector3(e.x, 0, e.z), new Vector3(to.x, 0, to.z)) < 1.3f;
        sb.AppendLine($"  {label}: ended {P(e)} want {P(to)}  {Ok(ok)}");
        return ok;
    }

    static Vector3 Top(string name, int nth = 0)
    {
        var list = new List<Transform>(); foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name == name) list.Add(t);
        var b2 = list[nth].GetComponent<Collider>().bounds; return new Vector3(b2.center.x, b2.max.y, b2.center.z);
    }

    public static async Task<string> Climbs()
    {
        Bind(); ir.enabled = false; st.gameObject.SetActive(false);
        var sb = new StringBuilder();
        try
        {
            // the sixth (north-west): five blocks, a metre up each time
            var blocks = new List<Vector3>(); foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name == "ClimbBlock") { var b = t.GetComponent<Collider>().bounds; blocks.Add(new Vector3(b.center.x, b.max.y, b.center.z)); }
            blocks.Sort((a, b) => a.y.CompareTo(b.y));
            sb.AppendLine($"north-west climb, {blocks.Count} blocks:");
            Vector3 start = blocks[0] + (blocks[0] - blocks[1]).normalized * 2.2f; start.y = 0f;
            bool all = await Hop(sb, "floor -> block 1", start, blocks[0]);
            for (int i = 0; i + 1 < blocks.Count; i++) all &= await Hop(sb, $"block {i + 1} -> {i + 2}", blocks[i], blocks[i + 1]);
            var f5 = stage.fragments[5].transform.position;
            sb.AppendLine($"  fragment 5 within reach of the top: {Vector3.Distance(blocks[blocks.Count - 1], f5):0.0} m  {Ok(all && Vector3.Distance(blocks[blocks.Count - 1], f5) < 3f)}");

            // the second (west walk): three steps up, then two 2.6 m gaps at 4.2 m
            var steps = new List<Vector3>(); foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name.StartsWith("WestStep")) { var b = t.GetComponent<Collider>().bounds; steps.Add(new Vector3(b.center.x, b.max.y, b.center.z)); }
            steps.Sort((a, b) => a.y.CompareTo(b.y));
            var walks = new List<Bounds>(); foreach (var t in Object.FindObjectsByType<Transform>()) if (t.name == "WestWalk") walks.Add(t.GetComponent<Collider>().bounds);
            walks.Sort((a, b) => a.center.z.CompareTo(b.center.z));
            sb.AppendLine($"west walk, {steps.Count} steps, {walks.Count} spans:");
            Vector3 s0 = steps[0] + Vector3.back * 1.5f; s0.y = 0f;
            bool w = await Hop(sb, "floor -> step 1", s0, steps[0], 0.7f);
            for (int i = 0; i + 1 < steps.Count; i++) w &= await Hop(sb, $"step {i + 1} -> {i + 2}", steps[i], steps[i + 1]);
            Vector3 w0 = new Vector3(walks[0].center.x, walks[0].max.y, walks[0].min.z + 1f);
            w &= await Hop(sb, "step 3 -> walk", steps[steps.Count - 1], w0);
            for (int i = 0; i + 1 < walks.Count; i++)
            {
                Vector3 a = new Vector3(walks[i].center.x, walks[i].max.y, walks[i].max.z - 0.6f), b = new Vector3(walks[i + 1].center.x, walks[i + 1].max.y, walks[i + 1].min.z + 1.2f);
                w &= await Hop(sb, $"gap {i + 1} (running)", a, b, 6f, 4.1f, true);
            }
            sb.AppendLine($"  west walk to the second fragment  {Ok(w)}");

            // the fifth: onto the iron plinth (1.15 m)
            var iron = Top("IronPlinth_Top"); Vector3 fl = iron + new Vector3(-3.6f, 0f, 0f); fl.y = 0f;
            int n0 = Noise.Recent.Count; Noise.Recent.Clear();
            bool ir2 = await Hop(sb, "floor -> iron plinth", fl, iron, 1.6f, 3.3f);
            float loud = 0f; foreach (var e in Noise.Recent) if (e.byPlayer) loud = Mathf.Max(loud, e.radius);
            sb.AppendLine($"  landing on the iron carried {loud:0} m");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.gameObject.SetActive(true); }
        return sb.ToString();
    }
    // ------------------------------------------------------------------ pictures
    public static string Shot(string path, float x, float y, float z, float pitch, float yaw, float fov, int w = 1280, int h = 720)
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
            data.volumeLayerMask = ~0; data.volumeTrigger = go.transform;
            go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, 0));
            cam.fieldOfView = fov;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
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

    public static async Task<string> Shots(string dir)
    {
        Bind();
        var sb = new StringBuilder();
        if (st) st.ResetTo(Cell(8, 9));
        await Secs(0.5f);
        void S(string n, Vector3 p, float pitch, float yaw, float fov = 70f) => sb.Append(Shot($"{dir}/thr_{n}.png", p.x, p.y, p.z, pitch, yaw, fov) + " ");
        S("A_entrance_ref", new Vector3(-6f, 4.7f, -106f), -7f, 14f, 72f);
        S("A_entrance_wide", new Vector3(30f, 3.6f, -96f), -10f, -18f, 80f);
        S("colonnade", new Vector3(-10f, 1.7f, 4f), -4f, 28f, 75f);
        S("maze_corridor", Cell(4, 5) + new Vector3(0f, 1.7f, 0f), -2f, 90f, 72f);
        S("maze_north", Cell(12, 12) + new Vector3(0f, 1.7f, 0f), -14f, 270f, 75f);
        S("long_axis", Cell(8, 3) + new Vector3(0f, 1.7f, -4f), -1f, 0f, 60f);
        S("long_hall", Cell(5, 6) + new Vector3(2f, 1.7f, 2f), -3f, 70f, 75f);
        S("way_out", new Vector3(0f, 1.7f, 172f), 0f, 0f, 70f);
        S("door", new Vector3(0.4f, 1.6f, 224f), 2f, 0f, 62f);
        S("B_room380_ref", new Vector3(-2.2f, 1.55f, 240.6f), 2f, 24f, 74f);
        S("B_room380_doors", new Vector3(0f, 1.6f, 240.8f), 3f, 0f, 70f);
        if (st)
        {
            var sp = st.transform.position;
            S("stalker", sp + st.transform.forward * 6.5f + new Vector3(1.2f, 1.6f, 0f), -8f, Quaternion.LookRotation(-st.transform.forward).eulerAngles.y - 8f, 60f);
        }
        return sb.ToString();
    }
}
