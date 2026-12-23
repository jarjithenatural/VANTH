using System.Linq;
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
        ThresholdStage.SkipFirstSleep = true;
        if (st && st.Current == Stalker.State.Dormant) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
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
        for (float _tEnd = Time.time + 12f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero); await Frame(); }
    }

    static async Task<Vector3> Walk(Vector3 dir, float seconds, bool crouch = false, bool run = false, bool jumpAtStart = false)
    {
        pm.transform.rotation = Quaternion.LookRotation(dir);
        float t = Time.time + seconds; bool j = jumpAtStart;
        while (Time.time < t) { SetInput(new Vector2(0f, 1f), j, crouch, run); j = false; await Frame(); }
        for (float _tEnd = Time.time + 8f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false, crouch); await Frame(); }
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
            st.BeginCalm(0f);   // a catch in an earlier test leaves it calm for a while (by design): start this one without it
            st.ResetTo(Cell(3, 6)); await Go(Cell(3, 6) + new Vector3(5f, 0f, 0f), Vector3.right);
            int c0 = stage.Catches;
            await Walk(Vector3.right, 0.5f);
            sb.AppendLine($"walked ~6 m from it: heard {st.Heard} times, state {st.Current}, guess off by {Vector3.Distance(st.Estimate, pm.SimulatedPosition):0.0} m  {Ok(st.Current == Stalker.State.Listen || st.Current == Stalker.State.Investigate)}");
            float tl = Time.time; var seen = new HashSet<Stalker.State>();
            while (Time.time - tl < 120f && !(st.Current == Stalker.State.Patrol || st.Current == Stalker.State.Return) && stage.Catches == c0) { seen.Add(st.Current); await Frame(); }
            sb.AppendLine($"player still: after {Time.time - tl:0} s it went through {string.Join(", ", seen)}; now {st.Current}; caught {stage.Catches > c0}");
            if (stage.Catches > c0) { await Secs(4f); ir.enabled = false; st.BeginCalm(0f); }   // let the respawn (fade, checkpoint, stalker sent away) finish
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
            SetInput(Vector2.zero, false, true); for (float _tEnd = Time.time + 20f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false, true); await Frame(); }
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
    public static async Task<string> SightSurvey()
    {
        Bind();
        
        var sb = new StringBuilder();
        st.enabled = false;
        var why = new System.Collections.Generic.Dictionary<string, int>();
        var blockers = new System.Collections.Generic.Dictionary<string, int>();
        int[] seenAt = new int[4], tried = new int[4]; float[] dists = { 4f, 7f, 10f, 14f };
        int n = 0;
        for (int i = 0; i < graph.Count && n < 60; i += 7)
        {
            foreach (int j in graph.Neighbours(i).ToArray())
            {
                Vector3 a = graph.Centre(i), b = graph.Centre(j); Vector3 dir = (b - a); dir.y = 0f; dir.Normalize();
                for (int k = 0; k < dists.Length; k++)
                {
                    Vector3 p = a + dir * dists[k];
                    if (Physics.CheckSphere(p + Vector3.up * 1f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    st.transform.SetPositionAndRotation(a, Quaternion.LookRotation(dir));
                    await Go(p, -dir);
                    for (int f = 0; f < 6; f++) await Frame();
                    bool s = st.InSight(out _);
                    tried[k]++; if (s) seenAt[k]++;
                    else { why.TryGetValue(st.SightWhy, out int c); why[st.SightWhy] = c + 1; if (st.SightWhy == "blocked") { blockers.TryGetValue(st.SightBlocker, out int c2); blockers[st.SightBlocker] = c2 + 1; } }
                }
                n++; break;
            }
        }
        for (int k = 0; k < dists.Length; k++) sb.AppendLine($"{dists[k]} m: seen {seenAt[k]}/{tried[k]}");
        foreach (var kv in why) sb.AppendLine($"  missed because {kv.Key}: {kv.Value}");
        foreach (var kv in blockers) sb.AppendLine($"    blocked by {kv.Key}: {kv.Value}");
        st.enabled = true;
        return sb.ToString();
    }

    public static async Task<string> Vision()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var voice = st.GetComponent<StalkerVoice>();
        try
        {
            var a = Cell(8, 5); var b = Cell(8, 4);
            { var fa = b - a; fa.y = 0f; st.transform.rotation = Quaternion.LookRotation(fa); }
            st.ResetTo(a); await Secs(2f);   // off any wall or perch it was on (the eyes are where the body is), and settled
            st.enabled = false;
            sb.AppendLine($"long axis cells 12 m apart, {graph.WalkDistance(a, b):0} m by the corridors");
            async Task<bool> Check(Vector3 stalkerAt, Vector3 faceTo, Vector3 playerAt, bool crouch = false)
            {
                st.transform.position = stalkerAt;
                var f = faceTo - stalkerAt; f.y = 0f; st.transform.rotation = Quaternion.LookRotation(f);
                st.body.Listen(f);   // its head looks the way it faces (not still sweeping from a look-around)
                await Go(playerAt, Vector3.forward);
                for (float _tEnd = Time.time + 10f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero, false, crouch); await Frame(); }
                return st.InSight(out _);
            }
            var near10 = graph.StandNear(Vector3.Lerp(a, b, 10f / 12f));   // inside its (short) sight range of 12 m
            bool seen10 = await Check(a, b, near10);
            sb.AppendLine($"standing in the open 10 m ahead of it: seen {seen10} ({st.SightWhy})  {Ok(seen10)}");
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

    /// The redesigned stalker in motion and its cost. Motion: the AI runs on its own for `secs` (the player parked
    /// far off); it samples the ankles' height above the floor at each foot plant, the steps heard, the face's shape
    /// weights and any NaN in the pose. Cost: frame time looking at it from 3.5 m with the new body, the old body
    /// swapped back in, and no body drawn.
    public static async Task<string> StalkerLook(float secs = 25f)
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        var body = st.body; var smr = body.skin;
        try
        {
            st.BeginCalm(0f);
            await Go(Cell(1, 1), Vector3.forward);
            int steps0 = body.Steps; float minAnkle = 9f, maxAnkle = -9f; int nan = 0;
            float[] wMax = new float[smr.sharedMesh.blendShapeCount]; int faceChanges = 0; float lastW = 0f;
            float plantMin = 9f, plantMax = -9f; int lastSteps = body.Steps; float walked = 0f; Vector3 lp = st.transform.position;
            for (float t = Time.time + secs; Time.time < t;)
            {
                await Frame();
                float floor = st.transform.position.y;
                float aL = body.footL.position.y - floor, aR = body.footR.position.y - floor;
                minAnkle = Mathf.Min(minAnkle, aL, aR); maxAnkle = Mathf.Max(maxAnkle, aL, aR);
                if (body.Steps != lastSteps) { float a = Mathf.Min(aL, aR); plantMin = Mathf.Min(plantMin, a); plantMax = Mathf.Max(plantMax, a); lastSteps = body.Steps; }
                foreach (var tr in new[] { body.head, body.handL, body.footR }) if (float.IsNaN(tr.position.x)) nan++;
                for (int i = 0; i < wMax.Length; i++) wMax[i] = Mathf.Max(wMax[i], smr.GetBlendShapeWeight(i));
                float w = smr.GetBlendShapeWeight(0); if (Mathf.Abs(w - lastW) > 0.5f) faceChanges++; lastW = w;
                var p = st.transform.position; p.y = 0f; lp.y = 0f; walked += Vector3.Distance(p, lp); lp = st.transform.position;
            }
            sb.Append($"motion {secs:0}s: walked {walked:0.0} m, steps {body.Steps - steps0} ({(body.Steps - steps0) / Mathf.Max(walked, 0.01f):0.00}/m), ");
            sb.Append($"ankle above floor {minAnkle:0.000}..{maxAnkle:0.000} m, at plants {plantMin:0.000}..{plantMax:0.000} m, NaN {nan}, ");
            sb.Append("face max ["); for (int i = 0; i < wMax.Length; i++) sb.Append($"{smr.sharedMesh.GetBlendShapeName(i)} {wMax[i]:0} "); sb.Append($"] mouth-moving frames {faceChanges}, state {st.Current}\n");

            // cost
            st.enabled = false;
            Vector3 f = st.transform.forward;
            var cam = Camera.main;
            pm.transform.position = st.transform.position + f * 3.5f;
            var newMesh = smr.sharedMesh; var newMat = smr.sharedMaterial;
            var oldMesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Threshold/Meshes/Thr_Stalker_Skinned.asset");
            var oldMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Stalker_Skin.mat");
            async Task<string> Measure(string n)
            {
                var dts = new System.Collections.Generic.List<float>();
                for (float t = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < t;) { cam.transform.rotation = Quaternion.LookRotation(body.head.position - cam.transform.position); await Task.Yield(); }
                for (float t = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < t;) { cam.transform.rotation = Quaternion.LookRotation(body.head.position - cam.transform.position); await Task.Yield(); dts.Add(Time.unscaledDeltaTime); }
                dts.Sort(); float avg = 0f; foreach (var d in dts) avg += d; avg /= dts.Count;
                return $"{n} {avg * 1000f:0.00} ms ({1f / avg:0} fps, 1% low {1f / dts[(int)(dts.Count * 0.99f)]:0}); ";
            }
            sb.Append(await Measure("new"));
            if (oldMesh) { smr.sharedMesh = oldMesh; smr.sharedMaterial = oldMat; sb.Append(await Measure("old")); smr.sharedMesh = newMesh; smr.sharedMaterial = newMat; }
            smr.enabled = false; sb.Append(await Measure("none")); smr.enabled = true;
            sb.Append($"\nnew mesh {newMesh.vertexCount} v {newMesh.triangles.Length / 3} t {newMesh.blendShapeCount} shapes; old {(oldMesh ? oldMesh.vertexCount : 0)} v {(oldMesh ? oldMesh.triangles.Length / 3 : 0)} t; ");
            long tex = 0; foreach (var n in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" }) { var tx = newMat.GetTexture(n); if (tx) tex += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tx); }
            long otex = 0; foreach (var n in new[] { "_BaseMap", "_BumpMap" }) { var tx = oldMat ? oldMat.GetTexture(n) : null; if (tx) otex += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tx); }
            sb.Append($"textures new {tex / 1048576f:0.0} MB, old {otex / 1048576f:0.0} MB (editor figures)");
        }
        finally { st.enabled = true; ir.enabled = true; SetInput(Vector2.zero); }
        return sb.ToString();
    }

    /// The stalker up close and far, still, listening and screaming, from fixed poses relative to it (AI paused, the
    /// body keeps animating). For before/after comparisons of its look.
    public static async Task<string> StalkerShots(string dir)
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            st.BeginCalm(0f);
            var a = Cell(8, 5); var b = Cell(8, 4);
            st.ResetTo(a); st.enabled = false;
            var f0 = b - a; f0.y = 0f; st.transform.rotation = Quaternion.LookRotation(f0);
            await Go(Cell(8, 9), Vector3.forward);                 // the player out of the way
            await Secs(1.5f);
            Vector3 fwd = st.transform.forward, right = st.transform.right, root = st.transform.position;
            void Look(string n, Vector3 cam, Vector3 at, float fov)
            {
                var d = at - cam; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
                sb.Append(Shot($"{dir}/stalker_{n}.png", cam.x, cam.y, cam.z, pitch, yaw, fov) + " ");
            }
            Vector3 H() { var hb = st.body.headBone ? st.body.headBone : st.body.head; return hb.position + hb.up * 0.15f; }   // the head you see
            Look("A_face", H() + fwd * 1.25f + Vector3.up * 0.02f, H(), 40f);
            Look("B_face34", H() + fwd * 1.1f + right * 0.8f - Vector3.up * 0.1f, H(), 40f);
            Look("C_eye_level", root + fwd * 2.6f + Vector3.up * 1.7f, H(), 62f);
            Look("D_full", root + fwd * 7.5f + Vector3.up * 1.7f, root + Vector3.up * 1.9f, 60f);
            st.body.Listen(right); await Secs(1.6f);
            Look("E_listen", root + fwd * 2.6f + Vector3.up * 1.7f, H(), 62f);
            st.body.Roar(fwd, 2f); await Secs(0.7f);
            Look("F_scream", root + fwd * 3.2f + Vector3.up * 1.7f, H(), 62f);
            Look("G_scream_close", H() + fwd * 1.3f, H(), 42f);
            await Secs(2f);
        }
        finally { st.enabled = true; ir.enabled = true; SetInput(Vector2.zero); }
        return sb.ToString();
    }

    /// Chase speeds: flat out while it sees you, slower (but faster than a walk) once it has lost sight.
    public static async Task<string> Chase()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            st.BeginCalm(0f);
            var a = Cell(8, 5); var b = Cell(8, 4);
            // 1: in sight, 12 m down the long axis, player standing still
            st.ResetTo(a); await Go(b, a - b);
            int c0 = stage.Catches; float peak = 0f, t0 = Time.time;
            st.Debug_ForceState(Stalker.State.Pursue, b);
            while (Time.time - t0 < 8f && stage.Catches == c0) { SetInput(Vector2.zero); peak = Mathf.Max(peak, st.Speed); await Frame(); }
            sb.AppendLine($"in sight 12 m away: peak {peak:0.0} m/s, caught {stage.Catches > c0} after {Time.time - t0:0.0} s  {Ok(stage.Catches > c0 && peak > 10f)}");
            if (stage.Catches > c0) { await Secs(4f); ir.enabled = false; st.BeginCalm(0f); }
            // 2: out of sight, through stone (long way round): trailing pace only
            var c = Cell(8, 8); int found = -1;
            for (int i = 0; i < graph.Count && found < 0; i++) { var p = graph.Centre(i); if (Vector3.Distance(p, c) < 14f && graph.WalkDistance(p, c) > 40f) found = i; }
            if (found >= 0)
            {
                st.ResetTo(c); await Go(graph.Centre(found), Vector3.forward);
                st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(found));
                float peakHidden = 0f, peakSeen = 0f; bool seenAny = false; t0 = Time.time; c0 = stage.Catches;
                while (Time.time - t0 < 3.5f && stage.Catches == c0)
                {
                    SetInput(Vector2.zero);
                    if (st.SeesPlayer || Time.time - st.LastSeenTime < 1f) { seenAny = true; peakSeen = Mathf.Max(peakSeen, st.Speed); }
                    else peakHidden = Mathf.Max(peakHidden, st.Speed);
                    await Frame();
                }
                sb.AppendLine($"out of sight (corridor way {graph.WalkDistance(graph.Centre(found), c):0} m): peak {peakHidden:0.0} m/s (walk 10.0, run 16.1)  {Ok(peakHidden > 10.05f && peakHidden < 16f)}{(seenAny ? $"  [then saw you: {peakSeen:0.0}]" : "")}");
            }
            st.Debug_ForceState(Stalker.State.Return, st.transform.position);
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
        for (float _tEnd = Time.time + 40f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero); await Frame(); }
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
            // the same renderer as the player camera (the Threshold has its own: air, SSAO), and its dithering
            var srcData = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (srcData)
            {
                var fi = typeof(UnityEngine.Rendering.Universal.UniversalAdditionalCameraData).GetField("m_RendererIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (fi != null) data.SetRenderer((int)fi.GetValue(srcData));
                data.dithering = srcData.dithering;
            }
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
