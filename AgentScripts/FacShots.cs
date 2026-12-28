using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Vanth.Health;

/// Pictures of the research facility from fixed eye positions (plan metres: x, y, height), through the stage's renderer and post profile. Edit or play mode.
public static class FacShots
{
    static Vector3 World(float x, float y, float z) => new Vector3(x, z, y);
    static readonly (string n, float x, float y, float z, float tx, float ty, float tz, float fov)[] Views = {
        ("entry", 0.9f, 2.8f, 1.62f, 5.6f, 12.6f, 1.35f, 74f), ("aisleW", 2.0f, 5.0f, 1.62f, 2.1f, 13f, 1.3f, 74f), ("aisleE", 5.8f, 4.4f, 1.62f, 5.5f, 13f, 1.35f, 74f), ("row", 0.9f, 11.9f, 1.62f, 8f, 13.3f, 1.35f, 74f), ("rowE", 9.6f, 11.6f, 1.62f, 2f, 13.4f, 1.3f, 74f), ("still", 1.95f, 12.2f, 1.62f, 1.95f, 13.6f, 1.15f, 60f),
        ("desk", 5.55f, 8.9f, 1.62f, 4.3f, 8.4f, 1.0f, 66f), ("shelves", 5.3f, 7.0f, 1.62f, 4.0f, 7.5f, 1.3f, 66f), ("sink", 4.6f, 4.0f, 1.62f, 4.0f, 5.6f, 1.0f, 66f), ("machines", 1.9f, 7.6f, 1.62f, 0.3f, 7.0f, 1.1f, 70f), ("cylinders", 1.6f, 12.4f, 1.62f, 0.5f, 13.9f, 1.1f, 66f), ("shower", 2.2f, 4.2f, 1.62f, 0f, 4.7f, 1.3f, 74f), ("back", 3.4f, 11.9f, 1.62f, 1.2f, 1.8f, 1.3f, 74f), ("ceiling", 2.2f, 6.0f, 1.62f, 5.5f, 11f, 3.6f, 74f), ("bare", 9.4f, 4.3f, 1.62f, 17f, 10f, 1.2f, 74f), ("across", 9.3f, 12.0f, 1.62f, 3f, 5f, 1.2f, 74f),
    };
    static System.Collections.Generic.HashSet<string> Done => done ??= new System.Collections.Generic.HashSet<string>(UnityEditor.SessionState.GetString("fac_warm", "").Split('\n')); static System.Collections.Generic.HashSet<string> done;
    /// The graphics driver prepares every kind of surface when it is first drawn. All in one picture takes longer than Unity waits, and the graphics device is lost.
    /// So: one material at a time in tiny pictures, for some seconds. Again until "0 left", after every change of the shader and after opening the Editor.
    public static string Warm(float seconds, bool again = false) { bool was = Vanth.Facility.FacilityStage.Shading(4, false); try { return WarmNow(seconds, again); } finally { if (was) Vanth.Facility.FacilityStage.Shading(4, true); } }
    static string WarmNow(float seconds, bool again)
    {
        if (again) { UnityEditor.SessionState.SetString("fac_warm", ""); done = null; } var kinds = new System.Collections.Generic.Dictionary<string, Renderer>(); var all = Object.FindObjectsByType<Renderer>(); var was = all.ToDictionary(r => r, r => r.forceRenderingOff);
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
        finally { foreach (var d in decals) d.enabled = true; foreach (var g in groups) g.enabled = true; foreach (var r in was) if (r.Key) r.Key.forceRenderingOff = r.Value; RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); UnityEditor.SessionState.SetString("fac_warm", string.Join("\n", Done)); }
        return $"{left} left of {kinds.Count} kinds, slowest {worst} ms: {slow}";
    }
    public static string Take(string dir, string names, int w, int h) { bool was = Vanth.Facility.FacilityStage.Shading(4, false); try { return TakeNow(dir, names, w, h); } finally { if (was) Vanth.Facility.FacilityStage.Shading(4, true); } }
    static string TakeNow(string dir, string names, int w, int h)
    {
        Directory.CreateDirectory(dir); var go = new GameObject("shotcam") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.04f; cam.farClipPlane = 140f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true;
        var d = cam.GetUniversalAdditionalCameraData(); d.SetRenderer(4); d.renderPostProcessing = true; d.dithering = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; cam.targetTexture = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); int n = 0; string miss = ""; var ember = Application.isPlaying ? null : GameObject.Find("EmberLight")?.GetComponent<Light>(); if (ember) ember.enabled = false; var fading = System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), g => g.fadeMode != LODFadeMode.None); foreach (var g in fading) g.fadeMode = LODFadeMode.None; 
        foreach (var q in names.Split('|'))
        {
            var f = q.Split(' '); var v = Views.FirstOrDefault(s => s.n == f[0]); if (f.Length >= 7) { float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); v = (f[0], F(1), F(2), F(3), F(4), F(5), F(6), f.Length > 7 ? F(7) : 74f); } if (v.n == null) { miss += q + " "; continue; }
            var a = FacShots.World(v.x, v.y, v.z); var b = FacShots.World(v.tx, v.ty, v.tz); go.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(v.fov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg * 0.8f; var work = f[0].StartsWith("lit_") ? new GameObject("worklight") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Light>() : null; if (work) { work.type = LightType.Point; work.transform.position = a + Vector3.up * 0.25f; work.range = 9f; work.intensity = 3f; work.shadows = LightShadows.None; }      // "lit_...": a work light at the eye, to look for faults
            cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, f[0] + ".jpg"), tex.EncodeToJPG(90)); n++; if (work) Object.DestroyImmediate(work.gameObject);
        }
        if (ember) ember.enabled = true; foreach (var g in fading) g.fadeMode = LODFadeMode.CrossFade; RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go); return n + " pictures" + (miss != "" ? ", unknown: " + miss : "");
    }
}
