using UnityEngine;
public static class ThrMem
{
    public static string Run()
    {
        long tex = 0; int n = 0;
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture>()) { tex += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); n++; }
        return $"textures loaded: {n}, {tex / 1048576f:0} MB; graphics driver {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576f:0} MB; draw stats: see perf";
    }
}
