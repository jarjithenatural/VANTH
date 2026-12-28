using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Vanth.Health;

/// Pictures of the Office of Public Health from fixed eye positions (plan metres: x, y, height), through the stage's renderer and post profile. Edit or play mode.
public static class HealthShots
{
    static readonly (string n, float x, float y, float z, float tx, float ty, float tz, float fov)[] Views = {
        ("hall", 5.2f, 6.2f, 1.62f, 17f, 8.4f, 1.7f, 74f), ("hallW", 19f, 2.2f, 1.62f, 5f, 8f, 1.9f, 74f), ("desk", 12.2f, 8.6f, 1.62f, 12.3f, 12f, 1.0f, 74f), ("stair", 12f, 4.6f, 1.62f, 12f, -3f, 1.7f, 74f), ("planwall", 17.4f, 7.2f, 1.62f, 20f, 7.45f, 1.62f, 60f), ("doorAB", 17f, 9.6f, 1.62f, 20f, 10.5f, 1.4f, 60f), ("doorAC", 17f, 4.4f, 1.62f, 20f, 3f, 1.3f, 60f),
        ("archive", 21.2f, 3.2f, 1.62f, 33f, 1.6f, 1.4f, 74f), ("aisle", 24.4f, 5.2f, 1.62f, 24.4f, -5f, 1.2f, 74f), ("ducts", 31.4f, 1.5f, 1.62f, 28.4f, 5.9f, 1.2f, 74f), ("reading", 34.6f, 3f, 1.62f, 39.5f, 0f, 0.9f, 74f),
        ("corrD", 41f, 0.2f, 1.62f, 55f, -0.8f, 1.4f, 74f), ("passD", 42.2f, 1.4f, 1.62f, 42f, 8.6f, 1.4f, 74f), ("plant", 45.6f, -2.8f, 1.62f, 47f, -9f, 1.5f, 78f), ("plantW", 50f, -3.4f, 1.62f, 42f, -9f, 1.4f, 78f), ("wheels", 45f, -7f, 1.62f, 44.6f, -9.6f, 1.2f, 74f),
        ("corrB", 21f, 10.5f, 1.62f, 43f, 10.6f, 1.4f, 74f), ("corrBe", 55f, 10.4f, 1.62f, 45f, 10.6f, 1.4f, 74f), ("fall", 48.6f, 10.4f, 1.62f, 45f, 10.6f, 1.3f, 74f), ("registry", 26.3f, 13.0f, 1.62f, 21.8f, 16.6f, 0.9f, 74f), ("director", 40.2f, 13f, 1.62f, 35f, 16.6f, 1.0f, 74f), ("directorE", 34.8f, 13f, 1.62f, 40.4f, 17f, 1.0f, 74f), ("conf", 47.4f, 13f, 1.62f, 42.4f, 16.8f, 1.0f, 74f), ("tube", 49f, 12.9f, 1.62f, 53.4f, 18f, 1.1f, 74f), ("tubeE", 54.8f, 16.8f, 1.62f, 49f, 14f, 1.0f, 74f),
        ("corrE", 57f, 10.4f, 1.62f, 76f, 10.6f, 1.4f, 74f), ("lab1", 57f, 13f, 1.62f, 63f, 17f, 1.0f, 74f), ("lab2", 71.2f, 13f, 1.62f, 65.4f, 17f, 0.9f, 74f), ("niche", 69f, 9.6f, 1.62f, 69f, 4f, 1.2f, 74f),
        ("corrF", 77.9f, 11.4f, 1.62f, 77.9f, -4f, 1.3f, 74f), ("iso", 78.8f, 0.4f, 1.62f, 76.4f, -3f, 1.2f, 74f), ("shutter", 77.9f, 6.4f, 1.62f, 77.9f, 3f, 1.4f, 74f), ("corrFb", 77.9f, -12.4f, 1.62f, 77.9f, 3f, 1.3f, 74f), ("room6", 75.6f, -7.6f, 1.62f, 72f, -11.4f, 1.0f, 74f), ("colddoor", 77.9f, -9.4f, 1.62f, 77.9f, -13f, 1.2f, 74f), ("cold", 77.9f, -13.9f, 1.62f, 77.8f, -20.2f, 1.1f, 74f), ("coldS", 81.6f, -14.4f, 1.62f, 74f, -19.6f, 1.2f, 74f), ("case", 77.8f, -18.7f, 1.62f, 77.8f, -20f, 0.9f, 60f),
        ("red", 17.6f, 3f, 1.62f, 20.2f, 3f, 1.15f, 62f), ("crank", 42.6f, 0.3f, 1.62f, 40.2f, 0f, 1.25f, 66f), ("bar", 42f, 5.7f, 1.62f, 42f, 8.6f, 1.1f, 66f), ("wayout", 23f, 10.5f, 1.62f, 20.2f, 10.5f, 1.15f, 62f), ("fuse", 53.2f, 10.5f, 1.62f, 53.2f, 9f, 1.36f, 52f), ("pipe", 42f, -0.6f, 1.62f, 42.7f, 4f, 1.6f, 74f), ("valve", 46.4f, -6.6f, 1.62f, 47.4f, -9.7f, 1.6f, 66f), ("fanR", 23.8f, 15.3f, 1.55f, 22.5f, 14.98f, 1.0f, 44f), ("fanL", 38.2f, 3.6f, 1.5f, 37f, 3.28f, 0.95f, 44f), ("doorside", 18.6f, 9.4f, 1.62f, 20f, 9.35f, 1.3f, 50f), ("book", 12.2f, 10.1f, 1.62f, 12.2f, 11.1f, 1.05f, 50f),
    };
    static System.Collections.Generic.HashSet<string> Done => done ??= new System.Collections.Generic.HashSet<string>(UnityEditor.SessionState.GetString("hea_warm", "").Split('\n')); static System.Collections.Generic.HashSet<string> done;
    /// The graphics driver prepares every kind of surface when it is first drawn. All in one picture takes longer than Unity waits, and the graphics device is lost.
    /// So: one material at a time in tiny pictures, for some seconds. Again until "0 left", after every change of the shader and after opening the Editor.
    public static string Warm(float seconds, bool again = false)
    {
        if (again) { UnityEditor.SessionState.SetString("hea_warm", ""); done = null; } var kinds = new System.Collections.Generic.Dictionary<string, Renderer>(); var all = Object.FindObjectsByType<Renderer>(); var was = all.ToDictionary(r => r, r => r.forceRenderingOff);
        foreach (var r in all) if (r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)) foreach (var m in r.sharedMaterials) if (m) { var k = m.name + (r.lightmapIndex >= 0 && r.lightmapIndex < 65000 ? " map" : " probe"); if (!kinds.TryGetValue(k, out var old) || old.sharedMaterials.Length > r.sharedMaterials.Length) kinds[k] = r; }
        var groups = Object.FindObjectsByType<LODGroup>(); foreach (var g in groups) g.enabled = false; var cam = new GameObject("WarmCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 140f; cam.fieldOfView = 70; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.dithering = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High; var rt = new RenderTexture(96, 54, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; var t = new Texture2D(1, 1); var decals = Object.FindObjectsByType<DecalProjector>(); foreach (var d in decals) d.enabled = false;
        var sw = System.Diagnostics.Stopwatch.StartNew(); int left = 0; long worst = 0; string slow = ""; try
        {
            foreach (var r in all) r.forceRenderingOff = true;
            foreach (var k in kinds.OrderBy(q => q.Value.sharedMaterials.Length))
            {
                if (Done.Contains(k.Key)) continue; if (sw.Elapsed.TotalSeconds > seconds) { left++; continue; } long t0 = sw.ElapsedMilliseconds; k.Value.forceRenderingOff = false; var b = k.Value.bounds; float dist = Mathf.Clamp(b.extents.magnitude * 1.2f, 0.4f, 30f);
                foreach (var side in new[] { new Vector3(1, 0.6f, 0.4f), new Vector3(-1, -0.5f, -0.4f) }) { cam.transform.position = b.center + side.normalized * dist; cam.transform.LookAt(b.center); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); }
                k.Value.forceRenderingOff = true; Done.Add(k.Key); if (sw.ElapsedMilliseconds - t0 > worst) { worst = sw.ElapsedMilliseconds - t0; slow = k.Key; }
            }
            if (left == 0) foreach (var g in decals.GroupBy(d => d.material)) { var d = g.First(); d.enabled = true; foreach (var r in all) r.forceRenderingOff = false; cam.transform.position = d.transform.position - d.transform.forward * 0.6f; cam.transform.rotation = d.transform.rotation; cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); d.enabled = false; }
        }
        finally { foreach (var d in decals) d.enabled = true; foreach (var g in groups) g.enabled = true; foreach (var r in was) if (r.Key) r.Key.forceRenderingOff = r.Value; RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); UnityEditor.SessionState.SetString("hea_warm", string.Join("\n", Done)); }
        return $"{left} left of {kinds.Count} kinds, slowest {worst} ms: {slow}";
    }
    public static string Take(string dir, string names, int w, int h)
    {
        Directory.CreateDirectory(dir); var go = new GameObject("shotcam") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.04f; cam.farClipPlane = 140f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true;
        var d = cam.GetUniversalAdditionalCameraData(); d.SetRenderer(4); d.renderPostProcessing = true; d.dithering = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; cam.targetTexture = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); int n = 0; string miss = ""; var fading = System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), g => g.fadeMode != LODFadeMode.None); foreach (var g in fading) g.fadeMode = LODFadeMode.None; var stage = Object.FindAnyObjectByType<HealthStage>(); if (!Application.isPlaying && stage) stage.CarLight();
        foreach (var q in names.Split('|'))
        {
            var f = q.Split(' '); var v = Views.FirstOrDefault(s => s.n == f[0]); if (f.Length >= 7) { float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); v = (f[0], F(1), F(2), F(3), F(4), F(5), F(6), f.Length > 7 ? F(7) : 74f); } if (v.n == null) { miss += q + " "; continue; }
            var a = HealthStage.World(v.x, v.y, v.z); var b = HealthStage.World(v.tx, v.ty, v.tz); go.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(v.fov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg * 0.8f; cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, f[0] + ".jpg"), tex.EncodeToJPG(90)); n++;
        }
        foreach (var g in fading) g.fadeMode = LODFadeMode.CrossFade; RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go); return n + " pictures" + (miss != "" ? ", unknown: " + miss : "");
    }
}
