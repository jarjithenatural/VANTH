using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;

// Environment-art review: photographs the world from the PLAYER camera at every checkpoint (and a few
// chosen views), and reports render statistics. Run in Play Mode after FlowTest.QuickPlay.
// Usage: ArtShots.Run(outputDir, tag)  -> files <tag>_cpN.png, <tag>_vN.png
public static class ArtShots
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static async Task Frames(int n) { for (int i = 0; i < n; i++) { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); } }

    // Extra views: position, yaw, pitch (degrees; negative pitch looks up).
    static readonly (Vector3 pos, float yaw, float pitch, string label)[] Views =
    {
        (new Vector3(0f, 0f, 0f), 0f, -8f, "spawn looking up-forward"),
    };

    static async Task Shot(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        for (int i = 0; i < 120 && !File.Exists(path); i++) await Frames(1);
        await Frames(2);
    }

    static void Pose(PlayerMovement pm, PlayerCameraController cc, Vector3 pos, Quaternion rot, float pitch)
    {
        pm.Teleport(pos, rot);
        typeof(PlayerCameraController).GetField("pitch", F)?.SetValue(cc, pitch);
    }

    public static async Task<string> Run(string dir, string tag, string only = "")
    {
        Directory.CreateDirectory(dir);
        var pm = Object.FindAnyObjectByType<PlayerMovement>();
        var cc = pm.GetComponent<PlayerCameraController>();
        var ir = pm.GetComponent<PlayerInputReader>();
        var cm = Object.FindAnyObjectByType<CheckpointManager>();
        var run = Object.FindAnyObjectByType<Vanth.Relay.RelayRun>();
        if (run) run.enabled = false;
        ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            for (int i = 0; i < cm.checkpoints.Length; i++)
            {
                if (only != "" && !only.Contains("cp" + i + ",")) continue;
                var sp = cm.checkpoints[i].SpawnTransform;
                cm.ResumeFrom(i);
                await Frames(3);
                Pose(pm, cc, sp.position, sp.rotation, -4f);
                await Frames(25);
                await Shot($"{dir}/{tag}_cp{i}.png");
                sb.AppendLine($"cp{i} {cm.checkpoints[i].name} @ {sp.position}");
            }
#if UNITY_EDITOR
            sb.AppendLine($"STATS drawCalls {UnityEditor.UnityStats.drawCalls} setpass {UnityEditor.UnityStats.setPassCalls} tris {UnityEditor.UnityStats.triangles / 1000}k verts {UnityEditor.UnityStats.vertices / 1000}k shadowCasters {UnityEditor.UnityStats.shadowCasters}");
#endif
            sb.AppendLine($"renderers {Object.FindObjectsByType<Renderer>().Length} lights {Object.FindObjectsByType<Light>().Length} fps~{1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}");
        }
        finally
        {
            ir.enabled = true;
            if (run) run.enabled = true;
            cm.ResumeFrom(0);
        }
        return sb.ToString();
    }

    /// Arbitrary camera pose (for overview shots): free-placed player camera.
    public static async Task<string> At(string path, float x, float y, float z, float yaw, float pitch)
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>();
        var cc = pm.GetComponent<PlayerCameraController>();
        var ir = pm.GetComponent<PlayerInputReader>();
        var run = Object.FindAnyObjectByType<Vanth.Relay.RelayRun>();
        if (run) run.enabled = false;
        ir.enabled = false;
        var mot = pm.GetComponent<PlayerMovement>();
        try
        {
            Pose(pm, cc, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0), pitch);
            await Frames(20);
            await Shot(path);
        }
        finally { ir.enabled = true; if (run) run.enabled = true; }
        return path;
    }
}
