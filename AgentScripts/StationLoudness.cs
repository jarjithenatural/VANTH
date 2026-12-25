using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.PostArtifact;

/// How loud the machines are where the player stands: every source that plays, with its distance curve, its volume and the level of its clip. Nothing is recorded.
public static class StationLoudness
{
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); } }
    static readonly System.Collections.Generic.Dictionary<AudioClip, float> level = new System.Collections.Generic.Dictionary<AudioClip, float>();
    static float Level(AudioClip c)
    {
        if (level.TryGetValue(c, out var v)) return v; var path = UnityEditor.AssetDatabase.GetAssetPath(c); var b = System.IO.File.Exists(path) ? System.IO.File.ReadAllBytes(path) : null; if (b == null || !path.EndsWith(".wav")) return level[c] = 0.05f;
        int i = 12; while (i + 8 < b.Length && System.Text.Encoding.ASCII.GetString(b, i, 4) != "data") i += 8 + System.BitConverter.ToInt32(b, i + 4); int n = System.BitConverter.ToInt32(b, i + 4) / 2; double s = 0; for (int k = 0; k < n; k++) { double x = System.BitConverter.ToInt16(b, i + 8 + k * 2) / 32768.0; s += x * x; } return level[c] = Mathf.Sqrt((float)(s / Mathf.Max(1, n)));
    }
    public static async Task<string> Run()
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); var p = StationPower.Instance; var log = new StringBuilder(); var ear = Object.FindAnyObjectByType<AudioListener>().transform;
        foreach (var (s, n, x, z) in new[] { (0, "at the stand, as found", 31.15f, 292.4f), (0, "bridge", 34f, 287.5f), (0, "corridor", 45f, 274.6f), (1, "at the stand, coupled", 31.15f, 292.4f), (1, "gallery", 50f, 287.5f), (2, "Room 380, light on", 78f, 287.5f), (4, "at the desk, set running", 89.5f, 285.7f), (4, "Room 380, at the door", 78f, 287.5f), (4, "door hall", 68f, 287.5f), (4, "at the lift", 100.9f, 286f), (4, "office", 79f, 294.5f) })
        {
            p.Restore((StationPower.Step)s); pm.Teleport(new Vector3(x, 0.03f, z), Quaternion.identity); await Secs(1.4f); double sum = 0; var parts = new System.Collections.Generic.List<(float, string)>();
            foreach (var a in Object.FindObjectsByType<AudioSource>()) { if (!a.isPlaying || !a.clip || a.volume < 0.001f) continue; float d = Vector3.Distance(a.transform.position, ear.position), k = a.rolloffMode == AudioRolloffMode.Logarithmic ? a.minDistance / Mathf.Max(a.minDistance, d) : a.rolloffMode == AudioRolloffMode.Linear ? Mathf.Clamp01((a.maxDistance - d) / (a.maxDistance - a.minDistance)) : a.GetCustomCurve(AudioSourceCurveType.CustomRolloff).Evaluate(d / a.maxDistance); if (a.spatialBlend < 0.5f) k = 1f; float r = Level(a.clip) * a.volume * k; sum += r * r; parts.Add((r, $"{a.clip.name} {20 * Mathf.Log10(r + 1e-6f):0}")); }
            parts.Sort((a, b) => b.Item1.CompareTo(a.Item1)); log.AppendLine($"{n}: {10 * System.Math.Log10(sum + 1e-9):0} dB; {string.Join(", ", parts.GetRange(0, Mathf.Min(4, parts.Count)).ConvertAll(q => q.Item2))}");
        }
        p.Restore(StationPower.Step.Apart); return log.ToString();
    }
}
