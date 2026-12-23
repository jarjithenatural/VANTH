using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Threshold;

/// Tests of the stalker's new body (play mode, real Threshold scene): the three postures and the moves between them,
/// the chase on all fours with its rolls into the bridge, the runs along the walls, the perch under a lintel and the
/// drop from it. Run each in its own play session (scratchpad batch.sh); run Chase at several capture rates
/// (runE.sh MotionTest Chase 20 / 30 / 60 / 144) for the frame-rate check.
public static class MotionTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Stalker st; static MazeGraph graph; static StalkerBody b;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) { SetInput(Vector2.zero); await Frame(); } }
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";
    static string Ok(bool x) => x ? "PASS" : "FAIL";
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include); graph = Object.FindAnyObjectByType<MazeGraph>();
        b = st.body;
        ThresholdStage.SkipFirstSleep = true;
        if (st.Current == Stalker.State.Dormant) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
        st.body.Debug_Awake();
        ir.enabled = false;
    }

    static void SetInput(Vector2 move)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
    }

    static async Task Place(Vector3 feet, Vector3 face)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(face).normalized));
        await Secs(0.3f);
    }

    /// No catches in these tests (a catch slows time and sends it away, which is not what is being measured).
    static void NoCatch() => typeof(Stalker).GetField("caughtThisLife", F).SetValue(st, true);

    static void Done() { SetInput(Vector2.zero); ir.enabled = true; st.canSee = true; st.Debug_Posture = null; }

    /// Watches the body over a stretch of frames.
    class Watch
    {
        public Dictionary<string,int> who = new Dictionary<string,int>(); public float slipTime; public int guard0 = -1, guard; public int frames, slipFrames, popFrames; public float worstSlip, worstStep, worstSpeed, peakSpeed, maxHeight, maxApart;
        public void Tick(StalkerBody b, Stalker st, float floorY)
        {
            frames++;
            if (guard0 < 0) guard0 = b.GuardHits; guard = b.GuardHits - guard0;
            if (b.MaxPlantedSlip > 0.1f) { slipFrames++; slipTime += Time.deltaTime; }
            worstSlip = Mathf.Max(worstSlip, b.MaxPlantedSlip);
            // a pop: a bone turning more in one frame than 1650 degrees a second allows (and at least 9 degrees)
            if (b.MaxBoneStep > 9f && b.MaxBoneSpeed > 1650f) { popFrames++; who.TryGetValue(b.WorstBone, out int c); who[b.WorstBone] = c + 1; }
            worstStep = Mathf.Max(worstStep, b.MaxBoneStep);
            worstSpeed = Mathf.Max(worstSpeed, b.MaxBoneSpeed);
            peakSpeed = Mathf.Max(peakSpeed, st.Speed);
            maxHeight = Mathf.Max(maxHeight, b.ContactPosition.y - floorY);
            maxApart = Mathf.Max(maxApart, Vector3.Distance(Flat(b.ContactPosition), Flat(st.transform.position)));
            b.MaxPlantedSlip = 0f; b.MaxBoneStep = 0f; b.MaxBoneSpeed = 0f;
        }
        public string Line() => $"{frames} frames, guard held a bone {guard} times, planted slip > 10 cm in {slipFrames} frames ({slipTime:0.00} s, worst {worstSlip * 100f:0.0} cm), pops {popFrames} (worst bone step {worstStep:0.0} deg, fastest {worstSpeed:0} deg/s) [" + string.Join(",", System.Linq.Enumerable.Select(who, kv => kv.Key + ":" + kv.Value)) + "]";
        /// Clean: a planted contact off its spot (over 10 cm) for at most `slipSecs` in all, and almost no pops.
        public bool Clean(float slipSecs = 0.3f) => slipTime <= slipSecs && popFrames <= frames / 300 + 1;
    }

    // ------------------------------------------------------------------ the three postures, walking about
    public static async Task<string> Postures()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false;
            st.wallRunChance = 0f; st.lurkChance = 0f; st.restChance = 0f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            float fy = graph.origin.y;
            foreach (var p in new[] { StalkerBody.Posture.Upright, StalkerBody.Posture.Quad, StalkerBody.Posture.Bridge, StalkerBody.Posture.Quad, StalkerBody.Posture.Upright })
            {
                st.Debug_Posture = p;
                if (st.Current != Stalker.State.Patrol) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
                var tw = new Watch(); b.ResetBoneSteps(); b.MaxPlantedSlip = 0f;
                float t0 = Time.time; int flips0 = b.Flips;
                // the change itself
                while (Time.time - t0 < 2.2f) { await Frame(); tw.Tick(b, st, fy); }
                bool reached = p == StalkerBody.Posture.Upright ? b.Quadness < 0.02f : p == StalkerBody.Posture.Quad ? b.Quadness > 0.98f && b.Bridgeness < 0.02f : b.Bridgeness > 0.98f;
                sb.AppendLine($"to {p}: reached {reached} (quad {b.Quadness:0.00} bridge {b.Bridgeness:0.00}, flips {b.Flips - flips0}); change: {tw.Line()}  {Ok(reached && tw.popFrames <= 2)}");
                // walking in it
                var w = new Watch(); int s0 = b.Steps, h0 = b.HandPlants;
                t0 = Time.time;
                while (Time.time - t0 < 10f) { await Frame(); w.Tick(b, st, fy); }
                bool hands = p == StalkerBody.Posture.Upright || b.HandPlants - h0 > 3;
                sb.AppendLine($"  walking {p} 10 s: {b.Steps - s0} steps, {b.HandPlants - h0} hand plants, peak {w.peakSpeed:0.0} m/s; {w.Line()}  {Ok(b.Steps - s0 > 4 && hands && w.Clean())}");
            }
        }
        finally { Done(); }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ the chase: all fours, a gallop, rolls into the bridge
    public static async Task<string> Chase()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.wallRunChanceHunt = 0f; st.ambushChance = 0f;
            st.chaseBridgeChance = 0.5f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            await Secs(0.5f);
            float fy = graph.origin.y;
            var w = new Watch(); b.ResetBoneSteps();
            int s0 = b.Steps, h0 = b.HandPlants, f0 = b.Flips, k0 = b.Skids;
            float bridgeTime = 0f, quadTime = 0f, t0 = Time.time;
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(2, 12)));
            float realT = Time.realtimeSinceStartup; int realF = 0;
            while (Time.time - t0 < 16f)
            {
                await Frame(); realF++;
                w.Tick(b, st, fy);
                if (b.Bridgeness > 0.9f) bridgeTime += Time.deltaTime; else if (b.Quadness > 0.9f) quadTime += Time.deltaTime;
                if (st.Current != Stalker.State.Pursue) st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(Random.Range(0, 16), Random.Range(0, 14))));
            }
            float ms = (Time.realtimeSinceStartup - realT) * 1000f / Mathf.Max(1, realF);
            sb.AppendLine($"chase 16 s: peak {w.peakSpeed:0.0} m/s, {b.Steps - s0} foot plants, {b.HandPlants - h0} hand plants, {b.Skids - k0} skids, flips {b.Flips - f0}, on all fours {quadTime:0.0} s, bridge {bridgeTime:0.0} s");
            sb.AppendLine($"  {w.Line()}  {Ok(w.peakSpeed > 10f && quadTime > 6f && b.HandPlants - h0 > 10 && w.Clean())}");
            sb.AppendLine($"  rolled into the bridge at least once {Ok(b.Flips - f0 >= 1 && bridgeTime > 0.5f)}");
            sb.AppendLine($"  frame {ms:0.0} ms real (dt {Time.deltaTime * 1000f:0.0} ms)  INFO");
        }
        finally { Done(); }
        return sb.ToString();
    }

    public static async Task<string> ChaseDiag()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.wallRunChanceHunt = 0f; st.ambushChance = 0f; st.chaseBridgeChance = 0.5f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            await Secs(0.5f);
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(2, 12)));
            b.ResetBoneSteps(); await Frame(); b.ResetBoneSteps();
            float t0 = Time.time; int lines = 0; Vector3 lastA = st.transform.position, lastC = b.ContactPosition;
            while (Time.time - t0 < 16f && lines < 45)
            {
                await Frame();
                float anc = Vector3.Distance(st.transform.position, lastA) / Time.deltaTime, con = Vector3.Distance(b.ContactPosition, lastC) / Time.deltaTime; lastA = st.transform.position; lastC = b.ContactPosition;
                if (b.GuardWorst > 0f && Time.time - t0 > 2f) { lines++; sb.AppendLine($"t {Time.time - t0:0.00} {b.GuardWorstBone} wanted {b.GuardWorst:0}deg (dt {Time.deltaTime * 1000f:0}ms) spd {st.Speed:0.0} anc {anc:0.0} con {con:0.0} ts {Time.timeScale:0.00} {b.Debug_State()}"); }
                b.MaxBoneStep = 0f; b.MaxBoneSpeed = 0f; b.GuardWorst = 0f;
                if (st.Current != Stalker.State.Pursue) st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(Random.Range(0, 16), Random.Range(0, 14))));
            }
        }
        finally { Done(); }
        return sb.ToString();
    }

    public static async Task<string> SpeedDiag()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.wallRunChanceHunt = 0f; st.ambushChance = 0f; st.chaseBridgeChance = 0f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            await Secs(0.5f);
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(2, 12)));
            Vector3 last = st.transform.position; float t0 = Time.time;
            for (int i = 0; i < 300; i++)
            {
                await Frame();
                Vector3 p = st.transform.position; float v = Vector3.Distance(p, last) / Time.deltaTime; last = p;
                if (i % 15 == 0) sb.AppendLine($"t {Time.time - t0:0.00} dt {Time.deltaTime * 1000f:0.0}ms anchor {v:0.0} m/s brain {st.Speed:0.0} state {st.Current} | {b.Debug_State()}");
            }
        }
        finally { Done(); }
        return sb.ToString();
    }

    public static async Task<string> PopDiag()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.wallRunChance = 0f; st.wallRunChanceHunt = 0f; st.ambushChance = 0f; st.lurkChance = 0f; st.chaseBridgeChance = 0.5f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            int lines = 0; float t0 = Time.time;
            async Task Run(string what, float secs)
            {
                b.ResetBoneSteps(); await Frame(); b.ResetBoneSteps();
                float e = Time.time + secs;
                while (Time.time < e && lines < 40)
                {
                    await Frame();
                    if (b.MaxBoneStep > 30f) { lines++; sb.AppendLine($"{what} t {Time.time - t0:0.00} {b.WorstBone} {b.MaxBoneStep:0}deg spd {st.Speed:0.0} {b.Debug_State()}"); }
                    b.MaxBoneStep = 0f;
                }
            }
            foreach (var p in new[] { StalkerBody.Posture.Quad, StalkerBody.Posture.Bridge, StalkerBody.Posture.Quad, StalkerBody.Posture.Upright, StalkerBody.Posture.Quad })
            { st.Debug_Posture = p; if (st.Current != Stalker.State.Patrol) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position); await Run(p.ToString(), 5f); }
            st.Debug_Posture = null;
            st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(2, 12)));
            await Run("chase", 14f);
        }
        finally { Done(); }
        return sb.ToString();
    }

    public static async Task<string> SlipDiag()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
            b.MaxPlantedSlip = 0f;
            float t0 = Time.time; int lines = 0;
            while (Time.time - t0 < 60f && lines < 30)
            {
                await Frame();
                if (b.MaxPlantedSlip > 0.06f) { lines++; sb.AppendLine($"t {Time.time - t0:0.00} slip {b.MaxPlantedSlip:0.00} state {st.Current} route {b.CurrentRoute} onFloor {b.OnFloor} {b.Debug_State()}"); }
                b.MaxPlantedSlip = 0f;
            }
            sb.AppendLine($"wall runs {b.WallRuns}");
        }
        finally { Done(); }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ pictures of the postures
    public static async Task<string> Shots(string dir)
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.BeginCalm(0f);
            Vector3 a = graph.Centre(graph.Index(8, 5)), c = graph.Centre(graph.Index(8, 4));
            st.ResetTo(a); st.enabled = false;
            var f0 = Flat(c - a); st.transform.rotation = Quaternion.LookRotation(f0);
            await Place(graph.Centre(graph.Index(8, 9)), Vector3.forward);
            Vector3 fwd = st.transform.forward, right = st.transform.right, root = st.transform.position;
            void Look(string n, Vector3 cam, Vector3 at, float fov)
            {
                var d = at - cam; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
                sb.Append(Shot($"{dir}/posture_{n}.png", cam.x, cam.y, cam.z, pitch, yaw, fov) + " ");
            }
            b.SetPosture(StalkerBody.Posture.Quad); await Secs(1.5f);
            Look("A_quad_side", root + right * 4.2f + fwd * 0.6f + Vector3.up * 1.1f, root + Vector3.up * 0.8f + fwd * 0.3f, 55f);
            Look("B_quad_front", root + fwd * 3.6f + right * 1.2f + Vector3.up * 0.9f, root + Vector3.up * 0.9f, 55f);
            b.SetPosture(StalkerBody.Posture.Bridge); await Secs(1.8f);
            Look("C_bridge_side", root + right * 4.2f + fwd * 0.4f + Vector3.up * 1.2f, root + Vector3.up * 0.9f, 55f);
            Look("D_bridge_front", root + fwd * 3.4f - right * 1.0f + Vector3.up * 0.8f, root + Vector3.up * 1.0f, 55f);
            b.SetPosture(StalkerBody.Posture.Quad); await Secs(1.5f);
            bool wp = b.TryWallPerch(root + fwd * 6f);
            float t = Time.time; while (Time.time - t < 12f && !b.Perched) await Frame();
            await Secs(0.8f);
            Vector3 cp = b.ContactPosition, up = b.SurfaceUp;
            sb.Append($"[wall perch {wp} perched {b.Perched} at {P(cp)}] ");
            Look("E_wall", cp + up * 4.5f + Vector3.up * -2.0f + Flat(Vector3.Cross(up, Vector3.up)).normalized * 1.5f, cp - Vector3.up * 0.3f, 60f);
            Look("F_wall_below", root + fwd * 5f + Vector3.up * 1.6f, cp, 62f);
            b.ClearRoute(); b.SetPosture(StalkerBody.Posture.Upright); await Secs(1.5f);
        }
        finally { st.enabled = true; Done(); }
        return sb.ToString();
    }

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

    // ------------------------------------------------------------------ up the walls
    public static async Task<string> WallRun()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.lurkChance = 0f; st.restChance = 0f; st.ambushChance = 0f;
            st.wallRunChance = 1f; st.wallRunChanceHunt = 1f; st.chaseBridgeChance = 0f;
            st.ResetTo(graph.Centre(graph.Index(8, 8)));
            NoCatch();
            await Place(graph.Centre(graph.Index(1, 1)), Vector3.forward);
            float fy = graph.origin.y;
            foreach (bool hunt in new[] { false, true })
            {
                st.Debug_Posture = StalkerBody.Posture.Quad;
                st.Debug_ForceState(hunt ? Stalker.State.Pursue : Stalker.State.Patrol, graph.Centre(graph.Index(Random.Range(0, 16), Random.Range(0, 14))));
                var w = new Watch(); b.ResetBoneSteps();
                int r0 = b.WallRuns; float onWall = 0f, t0 = Time.time, airT = 0f;
                while (Time.time - t0 < (hunt ? 25f : 40f))
                {
                    await Frame(); w.Tick(b, st, fy);
                    if (!b.OnFloor) onWall += Time.deltaTime;
                    if (b.InAir) airT += Time.deltaTime;
                    if (hunt && st.Current != Stalker.State.Pursue) st.Debug_ForceState(Stalker.State.Pursue, graph.Centre(graph.Index(Random.Range(0, 16), Random.Range(0, 14))));
                    if (!hunt && st.Current != Stalker.State.Patrol && st.Current != Stalker.State.Return) st.Debug_ForceState(Stalker.State.Patrol, st.transform.position);
                }
                string what = hunt ? "hunting" : "walking";
                sb.AppendLine($"{what}: {b.WallRuns - r0} wall runs, {onWall:0.0} s off the floor ({airT:0.0} s in the air), highest {w.maxHeight:0.0} m, body up to {w.maxApart:0.0} m from the anchor  {Ok(b.WallRuns - r0 >= 1 && w.maxHeight > 2f && w.maxApart < 8f)}");
                sb.AppendLine($"  {w.Line()}  {Ok(w.Clean(1.0f))}");
            }
        }
        finally { Done(); }
        return sb.ToString();
    }

    static bool LintelDoor(Vector3 near, out Vector3 door, out Vector3 dir)
    {
        door = dir = Vector3.zero; float best = float.MaxValue;
        for (int c = 0; c < 238; c++)
        {
            var nb = new List<int>(graph.Neighbours(c));
            foreach (int n in nb)
            {
                if (n < c) continue;
                Vector3 d = (graph.Centre(c) + graph.Centre(n)) * 0.5f; d.y = graph.origin.y;
                if (!Physics.Raycast(d + Vector3.up * 1.2f, Vector3.up, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float hl = h.point.y - graph.origin.y;
                if (h.normal.y > -0.9f || hl < 3.2f || hl > 7.6f) continue;
                float s = Vector3.Distance(d, near);
                if (s < best && s > 14f) { best = s; door = d; dir = Flat(graph.Centre(n) - graph.Centre(c)).normalized; }
            }
        }
        return best < float.MaxValue;
    }

    // ------------------------------------------------------------------ the perch under a lintel, and the drop
    public static async Task<string> Ambush()
    {
        Bind();
        var sb = new StringBuilder();
        try
        {
            st.canSee = false; st.wallRunChance = 0f; st.lurkChance = 0f;
            Vector3 start = graph.Centre(graph.Index(8, 8));
            st.ResetTo(start);
            if (!LintelDoor(start, out Vector3 door, out Vector3 dir)) return "no lintel door found  FAIL";
            // the player waits out of sight, well away
            await Place(graph.Centre(graph.Index(0, 0)), Vector3.forward);
            Vector3 ad = Vector3.Dot(door - start, dir) >= 0f ? dir : -dir;
            Vector3 watch = graph.StandNear(door + ad * 6f);
            float fy = graph.origin.y;
            var w = new Watch(); b.ResetBoneSteps();
            int a0 = st.Ambushes, p0 = b.Perches;
            st.BeginAmbush(door, dir, watch);
            float t0 = Time.time;
            while (Time.time - t0 < 45f && !b.Perched) { await Frame(); w.Tick(b, st, fy); }
            float tookS = Time.time - t0;
            bool perched = b.Perched;
            string kind = b.CurrentRoute?.ToString() ?? "-";
            sb.AppendLine($"door {P(door)}: perched {perched} after {tookS:0.0} s (route {kind}), {b.Perches - p0} climbs, body {b.ContactPosition.y - fy:0.0} m up, surface up {P(b.SurfaceUp)}, state {st.Current}  {Ok(perched && b.ContactPosition.y - fy > 3f)}");
            sb.AppendLine($"  climb: {w.Line()}  {Ok(w.Clean(1.0f))}");
            if (!perched) return sb.ToString();
            await Secs(2f);
            sb.AppendLine($"  hangs still (anchor held {b.HoldsAnchor}, upside down {Vector3.Dot(b.SurfaceUp, Vector3.down) > 0.9f})  {Ok(b.HoldsAnchor && Vector3.Dot(b.SurfaceUp, Vector3.down) > 0.9f)}");
            // the player walks in under it
            st.canSee = true;
            Vector3 stand = graph.StandNear(door + ad * 5f);
            sb.AppendLine($"  before: body {P(b.ContactPosition)} perched {b.Perched} stand {P(stand)}");
            int d0 = st.DropAttacks, caught = 0;
            System.Action onCaught = () => caught++;
            st.Caught += onCaught;
            w = new Watch(); b.ResetBoneSteps();
            t0 = Time.time; float landedAt = -1f;
            pm.Teleport(stand + Vector3.up * 0.05f, Quaternion.LookRotation(Flat(door - stand).normalized));
            string seen = "";
            while (Time.time - t0 < 6f)
            {
                await Frame(); if (caught == 0) w.Tick(b, st, fy);
                if (seen.Length < 900 && Time.frameCount % 20 == 0) seen += $" [{Time.time - t0:0.0}s {st.Current} sees {st.SeesPlayer} why {st.SightWhy}/{st.SightBlocker} aw {st.Awareness:0.00} noises {typeof(Stalker).GetField("ambushNoises", F).GetValue(st)} perched {b.Perched} route {b.CurrentRoute} across {Vector3.Distance(Flat(b.ContactPosition), Flat(pm.SimulatedPosition)):0.0} body {P(b.ContactPosition)} player {P(pm.SimulatedPosition)}]";
                if (st.DropAttacks > d0 && landedAt < 0f && b.OnFloor && b.CurrentRoute == null) landedAt = Time.time - t0;
            }
            st.Caught -= onCaught;
            sb.AppendLine($"  sees the player below: drop attacks {st.DropAttacks - d0}, landed after {landedAt:0.00} s, state {st.Current}, caught {caught}  {Ok(st.DropAttacks > d0 && landedAt > 0f)}");
            sb.AppendLine("  " + seen);
            sb.AppendLine($"  drop: {w.Line()}  {Ok(w.Clean(0.5f))}");
        }
        finally { Done(); }
        return sb.ToString();
    }
}
