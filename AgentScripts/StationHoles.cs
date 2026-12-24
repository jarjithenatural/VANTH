using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Looks for see-through mistakes: from everywhere the player can stand, in all six directions, every surface that shows its missing back,
/// and every gap with nothing behind it. Works on the open station scene in edit mode and leaves it as it was.
public static class StationHoles
{
    const string Src = @"Shader ""Hidden/StationHoles"" { Properties { _Id (""Id"", Vector) = (0,0,0,0) _Off (""Off"", Float) = 0 } SubShader { Tags { ""RenderPipeline"" = ""UniversalPipeline"" } Pass { Cull Off ZWrite On
HLSLPROGRAM
#pragma vertex V
#pragma fragment F
#include ""UnityCG.cginc""
float4 _Id; float _Off;
float4 V(float4 p : POSITION) : SV_POSITION { return UnityObjectToClipPos(p.xyz); }
float4 F(float4 p : SV_POSITION, bool front : SV_IsFrontFace) : SV_Target { if (_Off > .5) discard; if (_Id.w > 1.5) return front ? float4((frac(1 / p.w * .7) * .25 + .15).xxx, 1) : float4(frac(_Id.x * 3.7) * .6 + .4, frac(_Id.y * 5.3) * .8, frac(_Id.z * 7.1 + _Id.x) * .8, 1); return front ? float4(0,0,0,1) : float4(_Id.xyz, 1); }
ENDHLSL } } }";

    public static readonly (string n, float x0, float x1, float z0, float z1, float y, float step)[] Areas = {
        ("lock", 54.8f, 61.3f, 270.9f, 276.8f, 0f, 1.1f), ("corridor", 26.3f, 54.5f, 273.1f, 276.7f, 0f, 1.1f), ("passage", 26.8f, 29.8f, 276.8f, 279.4f, 0f, 1f),
        ("pump hall", 22.3f, 43.8f, 279.3f, 296.8f, 0f, 1.1f), ("pit", 29.8f, 38.3f, 284.3f, 290.8f, -1.7f, 0.7f), ("gallery", 44.4f, 61f, 284.8f, 290.4f, 0f, 1f), ("hall", 61f, 74.8f, 283.8f, 291.2f, 0f, 1f),
        ("store", 47.3f, 53.8f, 279.5f, 284.6f, 0f, 1f), ("room 380", 75.2f, 102.1f, 277.9f, 297.1f, 0f, 2.6f) };

    public static string Look(string only, float least)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool dirty = scene.isDirty; var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        var sh = ShaderUtil.CreateShaderAsset(Src, true); var seen = new Material(sh) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 }; var off = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; off.SetFloat("_Off", 1f);
        var rs = Object.FindObjectsByType<MeshRenderer>().Where(r => r.enabled).ToArray(); var keep = rs.Select(r => r.sharedMaterials).ToArray(); var block = new MaterialPropertyBlock();
        var fades = Object.FindObjectsByType<LODGroup>().Where(g => g.fadeMode != LODFadeMode.None).ToArray(); var modes = fades.Select(g => g.fadeMode).ToArray();
        var cam = new GameObject("HoleCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f; cam.fieldOfView = 90f; cam.allowHDR = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white; cam.useOcclusionCulling = false;
        var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = false; a.renderShadows = false; a.requiresColorOption = CameraOverrideOption.Off;
        const int N = 160; var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); cam.targetTexture = rt; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false, true); int spots = 0;
        try
        {
            foreach (var g in fades) g.fadeMode = LODFadeMode.None;
            for (int i = 0; i < rs.Length; i++)
            {
                rs[i].sharedMaterials = keep[i].Select(m => m && (m.renderQueue >= 2900 || m.HasProperty("_Cull") && m.GetFloat("_Cull") == 0f) ? off : seen).ToArray();
                int id = i + 1; block.SetVector("_Id", new Vector4(((id & 15) + 0.5f) / 17f, ((id >> 4 & 15) + 0.5f) / 17f, ((id >> 8 & 15) + 0.5f) / 17f, 1)); rs[i].SetPropertyBlock(block);
            }
            Physics.SyncTransforms(); var worst = new Dictionary<int, (int px, Vector3 p, Vector3 d, int views)>(); (int px, Vector3 p, Vector3 d, int views) gap = (0, default, default, 0);
            var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
            foreach (var (n, x0, x1, z0, z1, y, step) in Areas)
            {
                if (only != "" && !only.Split(',').Contains(n)) continue; int here = 0;
                for (float x = x0; x <= x1; x += step) for (float z = z0; z <= z1; z += step)
                {
                    var f = new Vector3(x, y, z); if (Physics.CheckCapsule(f + Vector3.up * 0.42f, f + Vector3.up * 1.5f, 0.33f, ~0, QueryTriggerInteraction.Ignore) || !Physics.Raycast(f + Vector3.up * 0.3f, Vector3.down, 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    here++; foreach (var eye in new[] { 0.95f, 1.62f, 2.45f })
                    {
                        cam.transform.position = f + Vector3.up * eye;
                        foreach (var d in dirs)
                        {
                            cam.transform.rotation = Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, N, N), 0, 0, false); var px = tex.GetRawTextureData<Color32>(); var count = new Dictionary<int, int>(); int white = 0;
                            for (int i = 0; i < px.Length; i++) { var c = px[i]; if (c.r < 4 && c.g < 4 && c.b < 4) continue; if (c.r > 250 && c.g > 250 && c.b > 250) { white++; continue; } int u = i % N, v = i / N; if (u == 0 || v == 0 || u == N - 1 || v == N - 1) continue; bool Back(int j) => px[j].r > 3 || px[j].g > 3 || px[j].b > 3; if (!(Back(i - 1) && Back(i + 1) && Back(i - N) && Back(i + N))) continue;   // lines a pixel thin are only the rim of something round
                                int id = c.r * 17 / 255 | c.g * 17 / 255 << 4 | c.b * 17 / 255 << 8; count.TryGetValue(id, out var k); count[id] = k + 1; }
                            foreach (var (id, k) in count) { worst.TryGetValue(id, out var w); worst[id] = k > w.px ? (k, cam.transform.position, d, w.views + 1) : (w.px, w.p, w.d, w.views + 1); }
                            if (white > 0) gap = white > gap.px ? (white, cam.transform.position, d, gap.views + 1) : (gap.px, gap.p, gap.d, gap.views + 1);
                        }
                    }
                }
                spots += here; log.AppendLine($"{n}: {here} places");
            }
            string Path(Transform t) { var s = t.name; for (int i = 0; i < 2 && t.parent; i++) { t = t.parent; s = t.name + "/" + s; } return s; }
            log.AppendLine(gap.px == 0 ? "no gap anywhere" : $"GAPS in {gap.views} views, worst {gap.px} px from {gap.p} towards {gap.d}");
            foreach (var (id, w) in worst.OrderByDescending(q => q.Value.px).Where(q => q.Value.px >= least)) log.AppendLine($"{w.px,6} px in {w.views,5} views  {(id >= 1 && id <= rs.Length ? Path(rs[id - 1].transform) + " at " + rs[id - 1].bounds.center.ToString("0.0") : "id " + id)}  seen from {w.p.ToString("0.0")} {w.d.ToString("0")}");
            log.AppendLine($"{worst.Count} objects show a back somewhere, {worst.Count(q => q.Value.px >= least)} with {least} px or more");
        }
        finally
        {
            for (int i = 0; i < rs.Length; i++) { rs[i].sharedMaterials = keep[i]; rs[i].SetPropertyBlock(null); } for (int i = 0; i < fades.Length; i++) fades[i].fadeMode = modes[i];
            cam.targetTexture = null; RenderTexture.active = null; rt.Release(); Object.DestroyImmediate(tex); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(seen); Object.DestroyImmediate(off); Object.DestroyImmediate(sh);
        }
        log.AppendLine($"{spots} places x 18 views, {t0.Elapsed.TotalSeconds:0} s; scene dirty before {dirty}, after {scene.isDirty}"); return log.ToString();
    }

    /// The same places as StationShots' "@name x y z tx ty tz fov|...", backs in colour.
    public static string Show(string folder, string spots, int w, int h)
    {
        var sh = ShaderUtil.CreateShaderAsset(Src, true); var seen = new Material(sh) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 }; var off = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; off.SetFloat("_Off", 1f);
        var rs = Object.FindObjectsByType<MeshRenderer>().Where(r => r.enabled).ToArray(); var keep = rs.Select(r => r.sharedMaterials).ToArray(); var block = new MaterialPropertyBlock(); var fades = Object.FindObjectsByType<LODGroup>().Where(g => g.fadeMode != LODFadeMode.None).ToArray(); foreach (var g in fades) g.fadeMode = LODFadeMode.None;
        var cam = new GameObject("HoleCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 120f; cam.allowHDR = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta; var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderShadows = false;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); cam.targetTexture = rt; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true); var log = "";
        try
        {
            for (int i = 0; i < rs.Length; i++) { rs[i].sharedMaterials = keep[i].Select(m => m && (m.renderQueue >= 2900 || m.HasProperty("_Cull") && m.GetFloat("_Cull") == 0f) ? off : seen).ToArray(); int id = i + 1; block.SetVector("_Id", new Vector4(((id & 15) + 0.5f) / 17f, ((id >> 4 & 15) + 0.5f) / 17f, ((id >> 8 & 15) + 0.5f) / 17f, 2)); rs[i].SetPropertyBlock(block); }
            foreach (var q in spots.Split('|'))
            {
                var t = q.Split(' '); float F(int i) => float.Parse(t[i], System.Globalization.CultureInfo.InvariantCulture); cam.fieldOfView = F(7); cam.transform.position = new Vector3(F(1), F(2), F(3)); cam.transform.LookAt(new Vector3(F(4), F(5), F(6))); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); tex.Apply(); System.IO.File.WriteAllBytes($"{folder}/{t[0]}_b.jpg", tex.EncodeToJPG(95)); log += t[0] + " ";
            }
        }
        finally { for (int i = 0; i < rs.Length; i++) { rs[i].sharedMaterials = keep[i]; rs[i].SetPropertyBlock(null); } foreach (var g in fades) g.fadeMode = LODFadeMode.CrossFade; cam.targetTexture = null; RenderTexture.active = null; rt.Release(); Object.DestroyImmediate(tex); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(seen); Object.DestroyImmediate(off); Object.DestroyImmediate(sh); }
        return log;
    }
}
