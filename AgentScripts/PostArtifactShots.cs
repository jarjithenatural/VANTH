using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.PostArtifact;

/// Contact sheets of the chase: Look = the route ahead from the player's eyes; Chase = over the shoulder during a real run.
public static class PostArtifactShots
{
    const int W = 800, H = 450;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static Camera Cam(out RenderTexture rt)
    {
        var cam = new GameObject("ShotCam").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 80f; cam.enabled = false;
        var a = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); a.SetRenderer(3); a.renderPostProcessing = true;
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; return cam;
    }
    static void Snap(Camera cam, RenderTexture rt, Texture2D sheet, int i, int cols, int rows)
    { cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), (i % cols) * W, (rows - 1 - i / cols) * H); RenderTexture.active = null; }

    public static async Task<string> Look(string file)
    {
        var s = PostArtifactStage.Instance; s.enabled = false; s.Chaser.gameObject.SetActive(false);
        var cam = Cam(out var rt);
        var v = new (Vector3 a, Vector3 b)[] {
            (new Vector3(0,1.6f,3), new Vector3(0,2f,20)), (new Vector3(0,1.6f,36), new Vector3(0,2.5f,60)), (new Vector3(0,1.6f,66), new Vector3(5,3f,90)),
            (new Vector3(5,1.6f,80), new Vector3(-3,2f,95)), (new Vector3(1,1.6f,104), new Vector3(8,3f,117)), (new Vector3(8,1.6f,117), new Vector3(8,4f,135)),
            (new Vector3(30,1.6f,160), new Vector3(30,1.6f,185)), (new Vector3(32,1.6f,199), new Vector3(60,3f,199)), (new Vector3(97,1.6f,199), new Vector3(88,2.6f,208)),
            (new Vector3(94,1.6f,207.3f), new Vector3(70,2f,207)), (new Vector3(58,1.6f,212), new Vector3(58,1.8f,236)), (new Vector3(58,1.6f,246), new Vector3(58,2f,270)) };
        var sheet = new Texture2D(W * 3, H * 4, TextureFormat.RGB24, false);
        for (int i = 0; i < v.Length; i++) { cam.transform.position = v[i].a; cam.transform.LookAt(v[i].b); await Frame(); Snap(cam, rt, sheet, i, 3, 4); }
        sheet.Apply(); File.WriteAllBytes(file, sheet.EncodeToJPG(88)); return "saved " + file;
    }

    /// The first sight of it in the maze's hallway: looks back from the player while the Link test walks in.
    public static async Task<string> Reveal(string file)
    {
        var cam = Cam(out var rt); var sheet = new Texture2D(W * 3, H * 2, TextureFormat.RGB24, false); string log = "";
        var link = Object.FindAnyObjectByType<PostArtifactLink>(); while (!link.Revealed) await Frame();
        float t0 = Time.time; float[] at = { 0.1f, 0.4f, 0.8f, 1.2f, 1.6f, 2.1f };
        for (int i = 0; i < at.Length; i++)
        {
            while (Time.time - t0 < at[i]) await Frame();
            Vector3 c = link.Chaser.transform.position + Vector3.up * 1.8f, eye = Vanth.Threshold.ThresholdStage.Instance.player.SimulatedPosition + Vector3.up * 1.6f;
            cam.fieldOfView = i < 4 ? 28f : 50f; cam.transform.position = eye; cam.transform.LookAt(c);
            Snap(cam, rt, sheet, i, 3, 2); log += $"{at[i]}: gap {eye.z - c.z:0.0} posture {link.Chaser.body.CurrentPosture}\n";
        }
        sheet.Apply(); File.WriteAllBytes(file, sheet.EncodeToJPG(88)); Object.Destroy(cam.gameObject); return log + "saved " + file;
    }

    /// While `run` plays the route, looks back at the pursuer at these distances; the second list looks at it from the side.
    public static async Task<string> Chase(string file, float[] at, float side = 0f)
    {
        var cam = Cam(out var rt); var s = PostArtifactStage.Instance; var log = ""; int lungeFrame = 0;
        var sheet = new Texture2D(W * 3, H * ((at.Length + 2) / 3), TextureFormat.RGB24, false); int i = 0;
        Time.captureDeltaTime = 1f / 60f;   // taking a picture costs no game time
        try {
        while (i < at.Length && s && s.Chasing)
        {
            if (at[i] < 0f ? s.Chaser.Lunging && lungeFrame++ % 4 == 0 : s.PlayerS >= at[i])
            {
                Vector3 eye = s.player.SimulatedPosition + Vector3.up * 1.6f, c = s.Chaser.transform.position + Vector3.up * 1.1f;
                if (side > 0f) { eye = c + s.Chaser.transform.right * side + Vector3.up * 0.5f + s.Chaser.transform.forward * 1f; }
                cam.transform.position = eye; cam.transform.LookAt(c + (side > 0f ? Vector3.zero : Vector3.up * 0.4f));
                Snap(cam, rt, sheet, i, 3, (at.Length + 2) / 3);
                log += $"{i}: s {s.PlayerS:0} gap {s.Gap:0.0} chaser {s.Chaser.transform.position} route {s.Chaser.body.CurrentRoute} posture {s.Chaser.body.CurrentPosture}\n"; i++;
            }
            await Frame();
        }
        } finally { Time.captureDeltaTime = 0f; }
        sheet.Apply(); File.WriteAllBytes(file, sheet.EncodeToJPG(88)); Object.Destroy(cam.gameObject); return log + "saved " + file;
    }
}
