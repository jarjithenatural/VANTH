using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Threshold;

// Hiding, searching, resting, the calm after a catch, and the hunt growing (Citadel stage II). Open
// Assets/Scenes/Citadel/Citadel_Stage_02.unity, clear the Threshold save, enter Play Mode, then run an entry.
//   Survey()     every marked hiding place: cover, who can stand there, reach, sight lines from around it, exits;
//                then the whole maze floor for sheltered places that are NOT marked.
//   Hiding()     live: silent and noisy hiding in each kind of place, with little and much evidence.
//   Search()     live: search time varies and runs out, a new sound renews it, the patrol keeps away afterwards.
//   RestCalm()   live: rest far from the player, woken by sound; the calm after a catch and what breaks it.
//   Escalation() the stalker's tuning at each phase of the hunt.
//   Perf()       cost of the stalker's frame and of the cover probe (time and allocations).
public static class ThresholdHideTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static ThresholdStage stage; static CheckpointManager cm; static Stalker st; static MazeGraph graph;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) { SetInput(Vector2.zero, crouchHold); await Frame(); } }
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static bool crouchHold;

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        stage = Object.FindAnyObjectByType<ThresholdStage>(); cm = Object.FindAnyObjectByType<CheckpointManager>();
        st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include); graph = Object.FindAnyObjectByType<MazeGraph>();
        ThresholdStage.SkipFirstSleep = true;
        if (st && st.Current == Stalker.State.Dormant) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
    }

    static void SetInput(Vector2 move, bool crouch = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
    }

    static async Task Place(Vector3 feet, Vector3 face, bool crouch)
    {
        crouchHold = crouch;
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(face));
        await Secs(0.5f);
    }

    static float EyeHeight() => st.body && st.body.head ? st.body.head.position.y - st.transform.position.y : 3f;

    static bool Fits(Vector3 feet, bool crouch)
    {
        var s = pm.settings; float h = crouch ? s.crouchHeight : s.standingHeight, r = s.radius * 0.95f;
        return !Physics.CheckCapsule(feet + Vector3.up * (r + 0.06f), feet + Vector3.up * (h - r), r, ~0, QueryTriggerInteraction.Ignore);
    }

    static bool Ray(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float len = d.magnitude;
        if (len < 0.3f) return true;
        if (!Physics.Raycast(a, d / len, out var hit, len, ~0, QueryTriggerInteraction.Ignore)) return true;
        return pm != null && hit.collider.transform.IsChildOf(pm.transform);   // the player themself is not cover
    }

    /// Body points (head, chest, hips) a stalker eye at `eye` can see of someone at `feet` (0..3), ignoring range.
    static int Visible(Vector3 eye, Vector3 feet, bool crouch)
    {
        int n = 0;
        if (Ray(eye, feet + Vector3.up * (crouch ? 1.0f : 1.6f))) n++;
        if (Ray(eye, feet + Vector3.up * (crouch ? 0.7f : 1.2f))) n++;
        if (Ray(eye, feet + Vector3.up * (crouch ? 0.35f : 0.6f))) n++;
        return n;
    }

    /// Where the stalker could stand around a place (open floor on its walking level), ring by ring.
    static IEnumerable<Vector3> StandPoints(Vector3 centre, float rMax)
    {
        for (float r = 1.5f; r <= rMax; r += 1f)
            for (int a = 0; a < 48; a++)
            {
                float ang = a * Mathf.PI * 2f / 48f;
                var p = new Vector3(centre.x + Mathf.Cos(ang) * r, graph.origin.y, centre.z + Mathf.Sin(ang) * r);
                if ((graph.StandNear(p) - p).sqrMagnitude > 0.36f) continue;                           // not on its floor
                if (Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 2.4f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;  // in stone
                yield return p;
            }
    }

    struct Sight { public int points, seenAny, seenInRange, seenFull; public float nearest; public int arcs; }

    /// From all the places the stalker could stand within 14 m: how many see any of the body, how many within the
    /// range it actually has into that place (sheltered = dark), how many the whole body, the nearest, and in how
    /// many 45-degree directions it can be seen from at all.
    static Sight SightFrom(Vector3 feet, bool crouch)
    {
        var s = new Sight { nearest = float.PositiveInfinity };
        var cover = HidingSpot.CoverAt(feet, crouch);
        float range = st.sightRange * (crouch ? 0.6f : 1f);
        if (cover.sheltered) range = Mathf.Min(range, crouch ? st.shelterSightCrouched : st.shelterSight);
        float eyeH = EyeHeight();
        var arcs = new bool[8];
        foreach (var p in StandPoints(feet, 14f))
        {
            s.points++;
            int v = Visible(p + Vector3.up * eyeH, feet, crouch);
            if (v == 0) continue;
            s.seenAny++;
            Vector3 flat = feet - p; flat.y = 0f;
            float d = flat.magnitude;
            if (d <= range) { s.seenInRange++; s.nearest = Mathf.Min(s.nearest, d); int k = ((int)((Mathf.Atan2(-flat.z, -flat.x) * Mathf.Rad2Deg + 360f + 22.5f) / 45f)) % 8; arcs[k] = true; }
            if (v == 3 && d <= range) s.seenFull++;
        }
        foreach (var b in arcs) if (b) s.arcs++;
        return s;
    }

    static int Exits(Vector3 feet)
    {
        int open = 0; Vector3 c = feet + Vector3.up * 0.6f;
        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; if (!Physics.Raycast(c, new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), 4.5f, ~0, QueryTriggerInteraction.Ignore)) open++; }
        return open;
    }

    static string Kind(HidingSpot s) => !s.interactive ? "crawl space" : s.name.StartsWith("Gap") ? "twin-pier gap" : s.name.EndsWith("_shallow") ? "shallow recess" : "deep recess";

    // ------------------------------------------------------------------ survey
    public static string Survey()
    {
        Bind();
        var sb = new StringBuilder();
        var keepPos = pm.SimulatedPosition;
        pm.Teleport(graph.origin + new Vector3(-50f, 40f, -50f), Quaternion.identity);   // out of the way of the rays
        Physics.SyncTransforms();
        sb.AppendLine($"stalker eye height {EyeHeight():0.00} m; sight {st.sightRange} m (crouched x0.6), into shelter {st.shelterSight} / {st.shelterSightCrouched} m");
        sb.AppendLine("name | kind | cell | cover at the deep point (roof m, closed sides, sheltered) | player fits stand/crouch | stalker stands at mouth | deep point in reach | " +
                      "stand points within 14 m: see any / in its range / whole body, nearest m, from directions | exits from deep point | sound: walk m mouth->cell centre");
        int n = 0;
        foreach (var s in HidingSpot.Spots)
        {
            if (s == null) continue; n++;
            bool crawl = !s.interactive;
            Vector3 d = s.deep.position; d.y = graph.origin.y;
            var cs = HidingSpot.CoverAt(d, false); var cc = HidingSpot.CoverAt(d, true);
            bool fitS = Fits(d, false), fitC = Fits(d, true);
            Vector3 m = s.mouth.position;
            bool mouthOk = (graph.StandNear(m) - new Vector3(m.x, graph.origin.y, m.z)).magnitude < 1.6f && !Physics.CheckSphere(m + Vector3.up * 1.2f, 0.45f, ~0, QueryTriggerInteraction.Ignore);
            bool reach = s.InReach(d);
            var vs = SightFrom(d, false); var vc = SightFrom(d, true);
            int cell = graph.NearestCell(d);
            sb.AppendLine($"{s.name} | {Kind(s)} | ({graph.X(cell)},{graph.Z(cell)}) | stand: roof {(cs.roofed ? cs.roofHeight.ToString("0.0") : "-")} sides {cs.closedSides} {(cs.sheltered ? "SHELTERED" : "open")}, crouch: {(cc.sheltered ? "SHELTERED" : "open")} | " +
                          $"{fitS}/{fitC} | {mouthOk} | {reach} | " +
                          $"stand {vs.seenAny}/{vs.seenInRange}/{vs.seenFull} of {vs.points}, nearest {(vs.seenInRange > 0 ? vs.nearest.ToString("0.0") : "-")}, dirs {vs.arcs}; crouch {vc.seenAny}/{vc.seenInRange}/{vc.seenFull}, nearest {(vc.seenInRange > 0 ? vc.nearest.ToString("0.0") : "-")}, dirs {vc.arcs} | " +
                          $"{Exits(d)} | {graph.WalkDistance(m, graph.Centre(cell)):0.0}");
        }
        sb.AppendLine($"marked spots: {n}");

        // The whole floor: sheltered places that are not marked spots.
        sb.AppendLine("--- unmarked sheltered floor (1 m grid, crouched), grouped by cell");
        var byCell = new Dictionary<int, List<Vector3>>();
        int samples = 0, sheltered = 0, inSpots = 0;
        for (float x = graph.origin.x + 0.5f; x < graph.origin.x + graph.width * graph.cell; x += 1f)
            for (float z = graph.origin.z + 0.5f; z < graph.origin.z + graph.depth * graph.cell; z += 1f)
            {
                var p = new Vector3(x, graph.origin.y, z);
                if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;   // no floor
                if (!Fits(p, true)) continue;
                samples++;
                var c = HidingSpot.CoverAt(p, true);
                if (!c.sheltered) continue;
                sheltered++;
                if (HidingSpot.At(p) != null) { inSpots++; continue; }
                int cell = graph.NearestCell(p);
                if (!byCell.TryGetValue(cell, out var l)) byCell[cell] = l = new List<Vector3>();
                l.Add(p);
            }
        sb.AppendLine($"floor samples a crouching body fits: {samples}; sheltered {sheltered}; of those inside marked spots {inSpots}; unmarked {sheltered - inSpots} in {byCell.Count} cells");
        foreach (var kv in byCell)
        {
            var l = kv.Value; if (l.Count < 3) continue;   // a few stray points beside a wall: not a place
            Vector3 c = Vector3.zero; foreach (var p in l) c += p; c /= l.Count;
            // the nearest sample to the centroid stands for the place
            Vector3 rep = l[0]; foreach (var p in l) if ((p - c).sqrMagnitude < (rep - c).sqrMagnitude) rep = p;
            string over = Physics.Raycast(rep + Vector3.up * 0.3f, Vector3.up, out var hit, HidingSpot.RoofProbe, ~0, QueryTriggerInteraction.Ignore) ? hit.collider.name : "?";
            var cs = HidingSpot.CoverAt(rep, false); var cc = HidingSpot.CoverAt(rep, true);
            var vc = SightFrom(rep, true);
            sb.AppendLine($"  cell ({graph.X(kv.Key)},{graph.Z(kv.Key)}): {l.Count} m^2 under '{over}' at {P(rep)} roof {cc.roofHeight:0.0} m, sides {cc.closedSides}, standing sheltered {cs.sheltered}, fits standing {Fits(rep, false)}; " +
                          $"crouched seen from {vc.seenInRange} stand points in range (nearest {(vc.seenInRange > 0 ? vc.nearest.ToString("0.0") : "-")}), exits {Exits(rep)}");
        }
        pm.Teleport(keepPos, pm.transform.rotation);
        return sb.ToString();
    }

    // ------------------------------------------------------------------ live hiding
    struct Run { public bool caught, seen, peeked, reached, gaveUp, wentPursue; public float maxAware, searchLen, until; public string states, stepNote, firstSeen; }

    /// The player stays put (crouched or standing, silent unless noisy) while the stalker is drawn to the place by
    /// `sounds` sounds at the mouth; watch until it gives up and walks away, catches the player, or the time runs out.
    static async Task<Run> Watch(HidingSpot s, Vector3 feet, bool crouch, int sounds, float soundRadius, float seconds, bool playerSteps = false)
    {
        var r = new Run();
        st.BeginCalm(0f);
        Vector3 back = s.mouth.position - s.Direction * 11f;
        st.ResetTo(graph.StandNear(back));
        await Place(feet, -s.Direction, crouch);
        int c0 = stage.Catches, ab0 = st.SearchesAbandoned, pk0 = st.SpotsPeeked, rc0 = st.SpotsReached;
        for (int i = 0; i < sounds; i++) { Noise.Emit(s.mouth.position, soundRadius, NoiseKind.Object, false); await Secs(0.3f); }
        float t0 = Time.time, searchStart = -1f; var seenStates = new List<Stalker.State>();
        bool stepped = false;
        while (Time.time - t0 < seconds)
        {
            SetInput(Vector2.zero, crouch);
            if (seenStates.Count == 0 || seenStates[seenStates.Count - 1] != st.Current) seenStates.Add(st.Current);
            if (st.Current == Stalker.State.Search && searchStart < 0f) { searchStart = Time.time; r.until = st.SearchUntil - Time.time; }
            if (st.SeesPlayer && !r.seen) { st.InSight(out float sd, out bool ssh); var eye = st.body && st.body.head ? st.body.head.position : st.transform.position; r.firstSeen = $" [first seen: {st.Current}{(st.Peeking ? " peeking" : "")}{(st.Reaching ? " reaching" : "")}, {sd:0.0} m flat, sheltered {ssh}, crouched {pm.IsCrouching}, exposure {st.Exposure:0.00}, eye {P(eye)} player {P(pm.SimulatedPosition)}]"; }
            r.seen |= st.SeesPlayer; r.maxAware = Mathf.Max(r.maxAware, st.Awareness);
            r.wentPursue |= st.Current == Stalker.State.Pursue;
            // the noisy variant: once it is searching but looking elsewhere, the player shifts their weight (a step)
            if (playerSteps && !stepped && st.Current == Stalker.State.Search && Time.time - searchStart > 1f)
            {
                stepped = true; float wd = graph.WalkDistance(st.transform.position, pm.SimulatedPosition);
                Noise.Emit(pm.SimulatedPosition, pm.GetComponent<PlayerNoise>().walkStep, NoiseKind.Step, true);
                await Frame(); r.stepNote = $" [step made {wd:0.0} m (by path) from it: it went to {st.Current}, its guess {Vector3.Distance(st.Estimate, pm.SimulatedPosition):0.0} m off]";
            }
            if (stage.Catches > c0) { r.caught = true; break; }
            if (st.SearchesAbandoned > ab0 && (st.Current == Stalker.State.Patrol || st.Current == Stalker.State.Return)) { r.gaveUp = true; break; }
            await Frame();
        }
        if (searchStart > 0f) r.searchLen = Time.time - searchStart;
        r.peeked = st.SpotsPeeked > pk0; r.reached = st.SpotsReached > rc0;
        r.states = string.Join(">", seenStates);
        if (r.caught) { await Secs(3.5f); ir.enabled = false; }
        return r;
    }

    static string Line(string what, Run r) =>
        $"{what}: caught {r.caught}, seen {r.seen} (awareness max {r.maxAware:0.00}), looked in {r.peeked}, reached in {r.reached}, gave up {r.gaveUp}{(r.searchLen > 0 ? $" after {r.searchLen:0} s of searching (budget {r.until:0} s)" : "")}; {r.states}{r.stepNote}{r.firstSeen}";

    static HidingSpot First(System.Func<HidingSpot, bool> f) { foreach (var s in HidingSpot.Spots) if (s && f(s)) return s; return null; }

    public static async Task<string> Hiding()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            var deep = First(s => Kind(s) == "deep recess");
            var shallow = First(s => Kind(s) == "shallow recess");
            var crawl = First(s => Kind(s) == "crawl space");
            var gap = First(s => Kind(s) == "twin-pier gap");
            Vector3 D(HidingSpot s) { var d = s.deep.position; d.y = graph.origin.y; return d; }

            // 1. one faint sound, silent and still deep in a recess: little to go on, it looks around and leaves
            var r = await Watch(deep, D(deep), true, 1, 14f, 90f);
            sb.AppendLine(Line($"deep recess {deep.name}, one faint sound, crouched silent", r) + "  " + Ok(!r.caught && !r.seen && r.gaveUp));
            // 1b. the same standing upright: if it looks straight in from close it sees you (5.5 m in the dark), but cannot reach
            r = await Watch(deep, D(deep), false, 1, 14f, 90f);
            sb.AppendLine(Line($"deep recess {deep.name}, one faint sound, standing silent", r) + "  " + Ok(!r.caught && r.gaveUp) + " (seen or not depends on where it looks from)");
            // 2. strong evidence (three loud sounds): it looks in and reaches in; the deep back is out of reach
            r = await Watch(deep, D(deep), false, 3, 30f, 120f);
            sb.AppendLine(Line($"deep recess {deep.name}, three loud sounds, standing silent", r) + "  " + Ok(!r.caught && r.reached && r.gaveUp));
            // 3. the same at a shallow recess: the arm reaches the back (risky concealment)
            r = await Watch(shallow, D(shallow), false, 3, 30f, 90f);
            sb.AppendLine(Line($"shallow recess {shallow.name}, three loud sounds, standing silent", r) + "  " + Ok(r.caught));
            // 4. crawl space, crouched: its eye is too high to see under the slab, its arm does not reach the middle
            r = await Watch(crawl, D(crawl), true, 3, 30f, 120f);
            sb.AppendLine(Line($"crawl space {crawl.name}, three loud sounds, crouched silent", r) + "  " + Ok(!r.caught && !r.seen));
            // 5. twin-pier gap: sheltered under the lintel, but open at both ends: risky when it looks down the gap
            r = await Watch(gap, D(gap), false, 3, 30f, 120f);
            sb.AppendLine(Line($"twin-pier gap {gap.name}, three loud sounds, standing silent", r) + "  INFO (risky by design: seen only if it looks down the gap from close)");
            // 6. deep recess, one faint sound, but the player makes a sound while it searches: it comes back to the place
            r = await Watch(deep, D(deep), true, 1, 14f, 90f, playerSteps: true);
            sb.AppendLine(Line($"deep recess {deep.name}, faint sound, crouched, then the player steps while it searches", r) + "  " + Ok(r.reached || r.caught || r.wentPursue || r.peeked));
            // 7. partly exposed: standing just inside a shallow recess's opening, against one fin. The stalker circles
            //    at 5 m, always facing the player: from how many places does it see all, part, or none of the body?
            st.enabled = false;
            Vector3 side = Vector3.Cross(Vector3.up, shallow.Direction).normalized;
            int partTotal = 0, noneTotal = 0;
            foreach (var (spot, crouchX) in new[] { (shallow, false), (crawl, true), (gap, false) })
            {
            int none = 0, part = 0, full = 0, tried = 0;
            Vector3 sideX = Vector3.Cross(Vector3.up, spot.Direction).normalized;
            for (float inD = -0.4f; inD <= 1.6f; inD += 0.4f)
                for (float lat = -0.6f; lat <= 0.61f; lat += 0.3f)
                {
                    Vector3 pos = spot.mouth.position + spot.Direction * inD + sideX * lat; pos.y = graph.origin.y;
                    if (!Fits(pos, crouchX)) continue;
                    await Place(pos, -spot.Direction, crouchX); Physics.SyncTransforms();
                    for (float rr = 3f; rr <= 9f; rr += 2f)
                        for (int k = 0; k < 24; k++)
                        {
                            float a = k * 15f * Mathf.Deg2Rad;
                            Vector3 at = pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr;
                            if ((graph.StandNear(at) - at).sqrMagnitude > 0.36f || Physics.CheckCapsule(at + Vector3.up * 0.6f, at + Vector3.up * 2.4f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            st.transform.position = at; st.transform.rotation = Quaternion.LookRotation(Flat(pos - at));
                            tried++;
                            bool inS = st.InSight(out _, out _);
                            if (!inS) none++; else if (st.Exposure >= 0.99f) full++; else part++;
                        }
                }
            partTotal += part; noneTotal += none;
            sb.AppendLine($"in and around {spot.name}'s opening ({(crouchX ? "crouched" : "standing")}), {tried} stalker views within 9 m: whole body {full}, part of the body {part} (seen more slowly), nothing {none}");
            }
            sb.AppendLine($"partial cover exists (some views see only part of the body)  {Ok(partTotal > 0 && noneTotal > 0)}");
            st.enabled = true;
        }
        finally { SetInput(Vector2.zero); crouchHold = false; ir.enabled = true; st.enabled = true; }
        return sb.ToString();
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    /// A cell exactly `steps` cells (by the maze) from `cell`.
    static int Away(int cell, int steps) { var d = graph.StepsFrom(cell); for (int i = 0; i < d.Length; i++) if (d[i] == steps) return i; return cell; }

    // ------------------------------------------------------------------ search
    public static async Task<string> Search()
    {
        Bind(); ir.enabled = false; st.canSee = false;
        var sb = new StringBuilder();
        try
        {
            // Player far away and silent; a sound draws it to an empty place. How long does each search last?
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward, false);
            var lens = new List<float>(); var budgets = new List<float>();
            var centres = new[] { graph.Index(8, 8), graph.Index(4, 10), graph.Index(12, 6) };
            foreach (int cIdx in centres)
            {
                st.BeginCalm(0f);
                Vector3 c = graph.Centre(cIdx);
                st.ResetTo(graph.Centre(Away(cIdx, 1)));
                Noise.Emit(c, 35f, NoiseKind.Object, false); await Frame(); sb.Append($"[heard: {st.Current}] ");
                float t0 = Time.time, sStart = -1f; int ab0 = st.SearchesAbandoned;
                while (Time.time - t0 < 90f && st.SearchesAbandoned == ab0)
                {
                    if (st.Current == Stalker.State.Search && sStart < 0f) { sStart = Time.time; budgets.Add(st.SearchUntil - Time.time); }
                    await Frame();
                }
                if (sStart > 0f) lens.Add(Time.time - sStart);
                // After giving up: its next patrol walks keep away from that place.
                int avoid = graph.NearestCell(c); var fromAvoid = (int[])graph.StepsFrom(avoid).Clone();
                int near = 0, walks = 0; float ta = Time.time; Vector3 lastTarget = Vector3.positiveInfinity;
                while (Time.time - ta < 30f)
                {
                    if (st.Current == Stalker.State.Patrol && st.PathLength > 0)
                    {
                        var path = (List<Vector3>)typeof(Stalker).GetField("path", F).GetValue(st);
                        var end = path[path.Count - 1];
                        if ((end - lastTarget).sqrMagnitude > 1f) { lastTarget = end; walks++; if (fromAvoid[graph.NearestCell(end)] <= 2) near++; }
                    }
                    if (st.Current != Stalker.State.Patrol && st.Current != Stalker.State.Return && st.Current != Stalker.State.Rest) break;
                    await Frame();
                }
                sb.AppendLine($"search around ({graph.X(cIdx)},{graph.Z(cIdx)}): budget {(budgets.Count > 0 ? budgets[budgets.Count - 1] : -1f):0.0} s, it gave up after {(lens.Count > 0 ? lens[lens.Count - 1] : -1f):0.0} s; next {walks} patrol walks, {near} ending within 2 cells of the abandoned place  {Ok(near == 0)}");
            }
            float mn = float.MaxValue, mx = 0f; foreach (var l in lens) { mn = Mathf.Min(mn, l); mx = Mathf.Max(mx, l); }
            float bmn = float.MaxValue, bmx = 0f; foreach (var b in budgets) { bmn = Mathf.Min(bmn, b); bmx = Mathf.Max(bmx, b); }
            sb.AppendLine($"search lengths {mn:0.0}..{mx:0.0} s (budgets {bmn:0.0}..{bmx:0.0}), never longer than its budget + a reach  {Ok(mx <= bmx + 3.5f && bmx - bmn > 0.5f)}");

            // A new sound during a search renews it (redirects it to the new place).
            st.BeginCalm(0f);
            Vector3 a = graph.Centre(graph.Index(8, 8)), b2;
            st.ResetTo(graph.Centre(Away(graph.Index(8, 8), 1)));
            Noise.Emit(a, 35f, NoiseKind.Object, false);
            float tw = Time.time; while (Time.time - tw < 40f && st.Current != Stalker.State.Search) await Frame();
            await Secs(4f);
            float until0 = st.SearchUntil; b2 = graph.Centre(Away(graph.NearestCell(st.transform.position), 1));
            Noise.Emit(b2, 35f, NoiseKind.Object, false);
            await Frame();
            var afterSound = st.Current; var est = st.Estimate;
            tw = Time.time; while (Time.time - tw < 40f && st.Current != Stalker.State.Search) await Frame();
            sb.AppendLine($"a second sound 1 cell from it during a search: it went to {afterSound}, estimate {Vector3.Distance(est, b2):0.0} m from the new sound, then searched again with budget until +{st.SearchUntil - Time.time:0} s (old until +{until0 - Time.time:0} s)  {Ok((afterSound == Stalker.State.Investigate || afterSound == Stalker.State.Pursue) && Mathf.Abs(st.SearchUntil - until0) > 0.01f)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ rest and calm
    public static async Task<string> RestCalm()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        float keepChance = st.restChance; var keepTime = st.restTime; int keepLair = st.lairCell; float keepCd = st.restCooldown;
        try
        {
            // Rest: its lair is right beside the player, so it must pick somewhere else, far enough.
            Vector3 pp = graph.Centre(graph.Index(8, 8));
            await Place(pp, Vector3.forward, false);
            st.canSee = false;
            st.lairCell = graph.Index(8, 9); st.restChance = 1f; st.restTime = new Vector2(4f, 5f); st.restCooldown = 0f;
            st.BeginCalm(0f);
            st.ResetTo(graph.StandNear(graph.Centre(graph.Index(8, 12))));
            await Frame();
            var path = (List<Vector3>)typeof(Stalker).GetField("path", F).GetValue(st);
            int restCell = path.Count > 0 ? graph.NearestCell(path[path.Count - 1]) : -1;
            int steps = restCell >= 0 ? graph.StepsFrom(graph.NearestCell(pp))[restCell] : -1;
            sb.AppendLine($"rest with its lair 1 cell from the player: state {st.Current}, rests at ({graph.X(restCell)},{graph.Z(restCell)}), {steps} cells from the player (min {st.restMinSteps})  {Ok(st.Current == Stalker.State.Rest && steps >= st.restMinSteps)}");
            st.restChance = 0f;
            float t0 = Time.time; while (Time.time - t0 < 60f && st.Current == Stalker.State.Rest) await Frame();
            sb.AppendLine($"rest of {st.restTime.x}-{st.restTime.y} s (plus the walk there): ended after {Time.time - t0:0.0} s into {st.Current}  {Ok(st.Current == Stalker.State.Patrol)}");
            // woken by a sound
            st.restChance = 1f; st.ResetTo(st.transform.position); st.restChance = 0f; st.restTime = new Vector2(60f, 60f);
            t0 = Time.time; while (Time.time - t0 < 40f && !(st.Current == Stalker.State.Rest && st.PathLength == 0)) await Frame();
            Noise.Emit(st.transform.position + st.transform.forward * 7f, 12f, NoiseKind.Step, true);
            await Frame();
            sb.AppendLine($"resting, a sound 7 m away: {st.Current}  {Ok(st.Current == Stalker.State.Listen || st.Current == Stalker.State.Pursue)}");
            st.restTime = keepTime; st.lairCell = keepLair; st.restCooldown = keepCd; st.canSee = true;

            // Calm after a catch: let it touch the player.
            await Place(graph.Centre(graph.Index(6, 6)), Vector3.forward, false);
            st.BeginCalm(0f);
            int c0 = stage.Catches;
            st.ResetTo(pm.SimulatedPosition + Vector3.forward * 0.5f);
            t0 = Time.time; while (Time.time - t0 < 6f && stage.Catches == c0) await Frame();
            await Secs(3.5f);   // the fade, the checkpoint, the stalker sent away
            ir.enabled = false;
            float calmLeft = st.CalmUntil - Time.time;
            int fromPlayer = graph.StepsFrom(graph.NearestCell(pm.SimulatedPosition))[graph.NearestCell(st.transform.position)];
            sb.AppendLine($"caught once ({stage.Catches - c0}): back at {cm.Current?.name}, the stalker {fromPlayer} cells away and calm for {calmLeft:0.0} more s (set {stage.calmAfterCatch.x}-{stage.calmAfterCatch.y})  {Ok(stage.Catches - c0 == 1 && st.Calm && calmLeft > 5f && calmLeft < stage.calmAfterCatch.y)}");
            // a far, faint sound during the calm: it stops and turns, then walks on (does not go looking)
            st.canSee = false;
            Noise.Emit(st.transform.position + st.transform.forward * 10f, 14f, NoiseKind.Step, true);
            await Frame(); var s1 = st.Current;
            t0 = Time.time; var states = new HashSet<Stalker.State>(); while (Time.time - t0 < 4f) { states.Add(st.Current); await Frame(); }
            sb.AppendLine($"faint sound during the calm: {s1} then {string.Join(",", states)}  {Ok(!states.Contains(Stalker.State.Investigate) && !states.Contains(Stalker.State.Pursue))}");
            // a loud sound right beside it ends the calm at once
            Noise.Emit(st.transform.position + st.transform.forward * 3f, 24f, NoiseKind.Step, true);
            await Frame();
            sb.AppendLine($"loud sound beside it during the calm: {st.Current}, calm {st.Calm}  {Ok(st.Current == Stalker.State.Pursue && !st.Calm)}");
            st.canSee = true;
            // being seen during the calm: it comes
            { int pc = graph.Index(8, 8); await Place(graph.Centre(pc), Vector3.forward, false); Vector3 sp = graph.Centre(pc); bool found = false; foreach (var q in StandPoints(graph.Centre(pc), 12f)) if ((q - graph.Centre(pc)).magnitude >= 6f && Visible(q + Vector3.up * EyeHeight(), graph.Centre(pc), false) == 3) { sp = q; found = true; break; } st.BeginCalm(15f); st.ResetTo(sp); sb.Append($"[stalker {Vector3.Distance(sp, graph.Centre(pc)):0.0} m from the player, clear view {found}] "); }
            var toP = pm.SimulatedPosition - st.transform.position; toP.y = 0f; st.transform.rotation = Quaternion.LookRotation(toP);
            int sg0 = st.Sightings; t0 = Time.time; float awMax = 0f; string trace = ""; int hc0 = st.History.Count; while (Time.time - t0 < 5f && st.Sightings == sg0) { SetInput(Vector2.zero); await Frame(); awMax = Mathf.Max(awMax, st.Awareness); if (Time.frameCount % 40 == 0) trace += $" [{Time.time - t0:0.0}s {st.Current} {st.SightWhy} d{Vector3.Distance(st.transform.position, pm.SimulatedPosition):0.0} aw{st.Awareness:0.00}]"; }
            sb.Append($"(aw max {awMax:0.00}, states {string.Join(">", st.History.GetRange(hc0, st.History.Count - hc0))}{trace}) ");
            sb.AppendLine($"standing in its sight during the calm: spotted {st.Sightings > sg0} after {Time.time - t0:0.0} s (sight: {st.SightWhy} {st.SightBlocker}, state {st.Current}, awareness {st.Awareness:0.00})  {Ok(st.Sightings > sg0)}");
            int c1 = stage.Catches; t0 = Time.time; while (Time.time - t0 < 8f && stage.Catches == c1) { SetInput(Vector2.zero); await Frame(); }
            if (stage.Catches > c1) { await Secs(3.5f); ir.enabled = false; }
        }
        finally { st.restChance = keepChance; st.restTime = keepTime; st.lairCell = keepLair; st.restCooldown = keepCd; st.canSee = true; SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ escalation
    public static string Escalation()
    {
        Bind();
        var sb = new StringBuilder();
        var apply = typeof(ThresholdStage).GetMethod("ApplyPhase", F);
        int keep = PlayerPrefs.GetInt("VANTH.Threshold.Fragments", 0), keepPhase = PlayerPrefs.GetInt("VANTH.Threshold.Phase", 0);
        try
        {
            float prevRest = float.MaxValue, prevPause = float.MaxValue, prevSearch = 0f;
            bool mono = true;
            for (int n = 0; n <= ThresholdSave.FragmentCount; n++)
            {
                PlayerPrefs.SetInt("VANTH.Threshold.Fragments", (1 << n) - 1);
                PlayerPrefs.SetInt("VANTH.Threshold.Phase", 0);
                apply.Invoke(stage, new object[] { false });
                float restAvg = st.restChance > 0f ? (st.restTime.x + st.restTime.y) * 0.5f : 0f;
                sb.AppendLine($"{n} taken -> phase {stage.Phase}: rows {st.minRow}-{st.maxRow}, rest chance {st.restChance:0.00} for {st.restTime.x:0}-{st.restTime.y:0} s, patrol {st.patrolSpeed} m/s, pauses x{st.pauseScale}, searches x{st.searchScale}, pull to last sound {st.memoryPull}");
                if (stage.Phase >= 1) { mono &= st.pauseScale <= prevPause && st.searchScale >= prevSearch; prevPause = st.pauseScale; prevSearch = st.searchScale; }
            }
            sb.AppendLine($"from phase 1 on, pauses never lengthen and searches never shorten  {Ok(mono)}");
        }
        finally
        {
            PlayerPrefs.SetInt("VANTH.Threshold.Fragments", keep); PlayerPrefs.SetInt("VANTH.Threshold.Phase", keepPhase);
            apply.Invoke(stage, new object[] { false });
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ cost
    public static async Task<string> Perf()
    {
        Bind();
        var sb = new StringBuilder();
        var upd = typeof(Stalker).GetMethod("Update", F);
        // keep it busy: walking and seeing (player in front of it in the open)
        await Place(graph.Centre(graph.Index(8, 5)), Vector3.forward, false);
        st.BeginCalm(0f); st.ResetTo(graph.Centre(graph.Index(8, 4)));
        st.enabled = false;
        for (int i = 0; i < 50; i++) upd.Invoke(st, null);
        long a0 = System.GC.GetAllocatedBytesForCurrentThread();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        const int N = 2000;
        for (int i = 0; i < N; i++) upd.Invoke(st, null);
        sw.Stop();
        long a1 = System.GC.GetAllocatedBytesForCurrentThread();
        sb.AppendLine($"stalker frame: {sw.Elapsed.TotalMilliseconds * 1000.0 / N:0.0} us average over {N} (reflection call included), allocations {(a1 - a0) / (float)N:0} bytes per frame (path rebuilds allocate, as before)");
        // the cover probe: cached while the player stays put, re-measured when they move
        sw.Restart(); a0 = System.GC.GetAllocatedBytesForCurrentThread();
        var p0 = pm.SimulatedPosition;
        for (int i = 0; i < N; i++) HidingSpot.CoverAt(p0 + new Vector3((i % 2) * 0.3f, 0f, 0f), false);   // worst case: moved every call
        sw.Stop(); a1 = System.GC.GetAllocatedBytesForCurrentThread();
        sb.AppendLine($"cover probe, re-measured every call: {sw.Elapsed.TotalMilliseconds * 1000.0 / N:0.0} us, allocations {(a1 - a0) / (float)N:0} bytes per call");
        sw.Restart();
        for (int i = 0; i < N; i++) HidingSpot.CoverAt(p0, false);
        sw.Stop();
        sb.AppendLine($"cover probe, cached (player still): {sw.Elapsed.TotalMilliseconds * 1000.0 / N:0.00} us");
        st.enabled = true;
        return sb.ToString();
    }
}
