using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Unity.Profiling; using UnityEngine; using Parkour.Player; using Vanth.PostArtifact;
/// Play mode: which frames are long, and who spent the time (the game, the Editor around it, or cleaning up memory).
public static class StationStalls
{
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    public static async Task<string> Look(float x, float z, float yaw, float secs, bool water)
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); pm.Teleport(new Vector3(x, 0.03f, z), Quaternion.Euler(0, yaw, 0)); var w = Object.FindAnyObjectByType<StationWater>(FindObjectsInactive.Include); if (w) w.gameObject.SetActive(water); for (float t = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < t;) await Frame();
        ProfilerRecorder R(ProfilerCategory c, string n) => ProfilerRecorder.StartNew(c, n); var pl = R(ProfilerCategory.Internal, "PlayerLoop"); var ed = R(ProfilerCategory.Internal, "EditorLoop"); var gc = R(ProfilerCategory.Memory, "GC.Collect"); var al = R(ProfilerCategory.Memory, "GC Allocated In Frame"); var main = R(ProfilerCategory.Internal, "Main Thread");
        var d = new List<float>(); var bad = new List<string>(); double a = 0, p = 0, e = 0; int c0 = System.GC.CollectionCount(0); float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < secs) { await Frame(); float ms = Time.unscaledDeltaTime * 1000; d.Add(ms); a += al.LastValue; p += pl.LastValue / 1e6; e += ed.LastValue / 1e6; if (ms > 35) bad.Add($"{Time.realtimeSinceStartup - t0:0.0}s {ms:0} ms (game {pl.LastValue / 1e6:0}, editor {ed.LastValue / 1e6:0}, gc {gc.LastValue / 1e6:0})"); }
        if (w) w.gameObject.SetActive(true); var s = d.OrderBy(q => q).ToList(); string r = $"water {water}: {d.Count} frames, average {d.Average():0.0} ms, middle {s[s.Count / 2]:0.0}, slowest 1% {s[(int)(s.Count * .99f)]:0.0}; game {p / d.Count:0.0}, editor {e / d.Count:0.0} ms; {a / d.Count / 1024:0.0} KB rubbish a frame, {System.GC.CollectionCount(0) - c0} clean-ups; long: {bad.Count}: {string.Join("; ", bad.Take(8))}";
        pl.Dispose(); ed.Dispose(); gc.Dispose(); al.Dispose(); main.Dispose(); return r;
    }
}
