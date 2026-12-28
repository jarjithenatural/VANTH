using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Pictures of the residential district from eye height. Places are given in the layout's metres (x east, y north), see ArtSource/Blender/District:
/// name x y eye tx ty tz fov. "eye" counts from the ground found there; with a leading = it is the layout's own height.
public static class DistrictShots
{
    static Vector3 W(float x, float y, float z) => new Vector3(y - 23.8f, z - 0.9f, 358.4f - x);
    /// After a shader has changed the graphics driver has to prepare it for every kind of material. All in one picture takes it longer than Unity waits (30 s), and
    /// the graphics device is lost. So: one kind at a time, everything else switched off, for some seconds. Returns how many kinds are left.
    static System.Collections.Generic.HashSet<string> Done => done ??= new System.Collections.Generic.HashSet<string>(UnityEditor.SessionState.GetString("dis_warm", "").Split('\n')); static System.Collections.Generic.HashSet<string> done;
    public static string Warm(float seconds, bool again = false)
    {
        if (again) UnityEditor.SessionState.SetString("dis_warm", ""); var kinds = new System.Collections.Generic.Dictionary<string, Renderer>(); var all = Object.FindObjectsByType<Renderer>(); var was = all.ToDictionary(r => r, r => r.forceRenderingOff);
        foreach (var r in all) if (r.enabled && r.gameObject.activeInHierarchy) foreach (var m in r.sharedMaterials) if (m) { var k = m.shader.name + " " + string.Join(" ", m.shaderKeywords.OrderBy(q => q)) + " " + (m.HasProperty("_Cull") ? m.GetFloat("_Cull") : -1) + " " + m.renderQueue + " " + r.shadowCastingMode + " " + r.receiveShadows; if (!kinds.TryGetValue(k, out var old) || old.sharedMaterials.Length > r.sharedMaterials.Length) kinds[k] = r; }
        var cam = new GameObject("WarmCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 6500; cam.fieldOfView = 70; cam.clearFlags = CameraClearFlags.Skybox; var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; var rt = new RenderTexture(96, 54, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; var t = new Texture2D(1, 1);
        var sw = System.Diagnostics.Stopwatch.StartNew(); int left = 0; long worst = 0; string slow = ""; try
        {
            foreach (var r in all) r.forceRenderingOff = true;
            foreach (var k in kinds)
            {
                if (Done.Contains(k.Key)) continue; if (sw.Elapsed.TotalSeconds > seconds) { left++; continue; } long t0 = sw.ElapsedMilliseconds; k.Value.forceRenderingOff = false; var b = k.Value.bounds; float d = Mathf.Clamp(b.extents.magnitude * 1.2f, 1.5f, 60f);
                foreach (var side in new[] { new Vector3(1, 0.6f, 0.4f), new Vector3(-1, 0.5f, -0.4f) }) { cam.transform.position = b.center + side.normalized * d; cam.transform.LookAt(b.center); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); }
                k.Value.forceRenderingOff = true; Done.Add(k.Key); if (sw.ElapsedMilliseconds - t0 > worst) { worst = sw.ElapsedMilliseconds - t0; slow = k.Key; }
            }
        }
        finally { foreach (var r in was) if (r.Key) r.Key.forceRenderingOff = r.Value; RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); UnityEditor.SessionState.SetString("dis_warm", string.Join("\n", Done)); }
        return $"{left} left of {kinds.Count} kinds, slowest {worst} ms: {slow}";
    }
    public static string Take(string folder, string spots, int w = 1280, int h = 720, float car = 0f)
    {
        Directory.CreateDirectory(folder); var cam = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 6500f; cam.clearFlags = CameraClearFlags.Skybox;
        var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High; a.dithering = true;
        var stage = Object.FindAnyObjectByType<Vanth.District.DistrictStage>(); float was = stage.liftAir.weight; stage.liftAir.weight = car; if (!Application.isPlaying) { stage.lift.Light(); int parts = UnityEditor.SessionState.GetInt("dis_parts", 3); if (stage.air) stage.air.Sharpen((parts & 1) != 0); Vanth.District.DistrictAir.NearShadows = (parts & 2) != 0; }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); Physics.SyncTransforms(); int n = 0; string said = "";
        foreach (var q in spots.Split('|'))
        {
            var p = q.Split(' '); float F(int i) => float.Parse(p[i].TrimStart('=', '+'), System.Globalization.CultureInfo.InvariantCulture); var at = W(F(1), F(2), F(3));
            if (p[3][0] != '=') { if (Physics.Raycast(W(F(1), F(2), 40), Vector3.down, out var hit, 90, ~0, QueryTriggerInteraction.Ignore)) at = hit.point + Vector3.up * F(3); else said += p[0] + ": no ground; "; }
            cam.fieldOfView = F(7); cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation((p[6][0] == '+' && Physics.Raycast(W(F(4), F(5), 40), Vector3.down, out var th, 90, ~0, QueryTriggerInteraction.Ignore) ? th.point + Vector3.up * F(6) : W(F(4), F(5), F(6))) - at)); cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); File.WriteAllBytes(folder + "/" + p[0] + ".jpg", tex.EncodeToJPG(90)); n++;
        }
        if (!Application.isPlaying && stage.air) stage.air.Sharpen(false); RenderTexture.active = null; cam.targetTexture = null; stage.liftAir.weight = was; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); return n + " pictures " + said;
    }
}
