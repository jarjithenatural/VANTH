using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// Pictures of the Memory Station from fixed eye positions, through the station's own renderer and post profile (edit or play mode).
public static class StationShots
{
    public static readonly (string n, Vector3 a, Vector3 b, float fov)[] Views = {
        ("C_gallery", new Vector3(45.75f, 1.62f, 287.35f), new Vector3(56f, 1.52f, 287.5f), 74f),
        ("D_hall", new Vector3(62.4f, 1.62f, 287.5f), new Vector3(75f, 1.62f, 287.5f), 74f),
        ("door380", new Vector3(72.3f, 1.62f, 286.7f), new Vector3(75f, 1.45f, 287.5f), 74f),
        ("cabinets", new Vector3(47.2f, 1.62f, 288.1f), new Vector3(48.6f, 1.25f, 289.7f), 74f),
        ("panels", new Vector3(49.8f, 1.62f, 287.3f), new Vector3(47.2f, 1.35f, 284.5f), 74f),
        ("services", new Vector3(50.6f, 1.62f, 287.2f), new Vector3(54.5f, 3.6f, 287.0f), 74f),
        ("floor", new Vector3(47.6f, 1.62f, 287.1f), new Vector3(49.6f, 0f, 286.1f), 74f),
        ("back", new Vector3(60.4f, 1.62f, 287.6f), new Vector3(45f, 1.5f, 287.4f), 74f),
        ("lock", new Vector3(58f, 1.62f, 271.7f), new Vector3(55.2f, 1.45f, 276.4f), 74f),
        ("steeldoor", new Vector3(56.4f, 1.62f, 276.2f), new Vector3(58.4f, 1.5f, 270.4f), 74f),
        ("A_corridor", new Vector3(53.6f, 1.62f, 274.7f), new Vector3(36f, 1.62f, 275.05f), 74f),
        ("corridorW", new Vector3(37f, 1.62f, 274.6f), new Vector3(28f, 1.45f, 275.6f), 74f),
        ("passage", new Vector3(28.4f, 1.62f, 274.2f), new Vector3(28.6f, 1.55f, 281f), 74f),
        ("B_pumphall", new Vector3(27.6f, 1.62f, 282.9f), new Vector3(37.2f, 0.95f, 290f), 74f),
        ("E_long", new Vector3(24.2f, 1.62f, 288.7f), new Vector3(44f, 1.9f, 287.2f), 74f),
        ("bridge", new Vector3(37.6f, 1.62f, 287.5f), new Vector3(33.4f, -0.6f, 288.6f), 74f),
        ("pit", new Vector3(37.9f, -0.08f, 290.5f), new Vector3(30f, -0.7f, 289f), 74f),
        ("sump", new Vector3(30.4f, -0.08f, 285.1f), new Vector3(38.5f, -0.6f, 285.2f), 74f),
        ("tanks", new Vector3(40.6f, 1.62f, 291.9f), new Vector3(28f, 1.3f, 293.6f), 74f),
        ("bay", new Vector3(58.4f, 1.62f, 288.2f), new Vector3(57.6f, 1.4f, 292.6f), 74f),
        ("store", new Vector3(53.2f, 1.62f, 283.5f), new Vector3(48f, 1.1f, 280.2f), 74f),
        ("storedoor", new Vector3(54.4f, 1.62f, 287.2f), new Vector3(52.6f, 1.2f, 284.5f), 74f),
        ("room380", new Vector3(77.3f, 1.62f, 287.2f), new Vector3(95f, 1.9f, 286f), 74f),
        ("corrpipes", new Vector3(46.4f, 1.62f, 274.2f), new Vector3(51.4f, 2.6f, 276.8f), 74f),
        ("corrleak", new Vector3(42.3f, 1.62f, 274.6f), new Vector3(44.9f, 0.9f, 277f), 74f),
        ("lockpipes", new Vector3(60.9f, 1.62f, 272.4f), new Vector3(55f, 2.6f, 276.6f), 74f),
        ("ceiling_w", new Vector3(24.4f, 1.62f, 286.0f), new Vector3(33f, 4.2f, 286.2f), 74f),
        ("ceiling_e", new Vector3(42.9f, 1.62f, 285.4f), new Vector3(36f, 4.0f, 283.5f), 74f),
        ("airplant", new Vector3(36f, 1.62f, 283.3f), new Vector3(35.2f, 2.9f, 280f), 74f),
        ("header", new Vector3(39.6f, 1.62f, 289.6f), new Vector3(33.4f, 1.3f, 290.8f), 74f),
        ("pumppanel", new Vector3(41.9f, 1.62f, 289.2f), new Vector3(40.9f, 1.5f, 292.5f), 74f),
        ("tanktap", new Vector3(31.2f, 1.62f, 292.2f), new Vector3(35.6f, 2.4f, 294.2f), 74f),
        ("pumplow", new Vector3(34f, -0.08f, 290.55f), new Vector3(36f, -1.0f, 288f), 74f),
        ("outlet", new Vector3(33f, -0.08f, 285.3f), new Vector3(29.8f, -1.0f, 284.2f), 74f),
        ("hallS", new Vector3(65.9f, 1.62f, 288.4f), new Vector3(69f, 2.4f, 283.6f), 74f),
        ("hallN", new Vector3(65.4f, 1.62f, 286.6f), new Vector3(68.9f, 2.4f, 291.4f), 74f),
        ("hallup", new Vector3(63f, 1.62f, 287.5f), new Vector3(68f, 3.9f, 287.5f), 74f),
        ("baytray", new Vector3(57.4f, 1.62f, 288.0f), new Vector3(55f, 3.1f, 290f), 74f),
        ("bayup", new Vector3(57f, 1.62f, 290.0f), new Vector3(58f, 2.7f, 293.6f), 74f),
        ("mouth", new Vector3(51f, 1.62f, 287.6f), new Vector3(40f, 1.7f, 287.4f), 74f),
        ("drive", new Vector3(31.15f, 1.62f, 291.2f), new Vector3(31.15f, 1.3f, 294.6f), 74f),
        ("stand", new Vector3(31.15f, 1.62f, 292.3f), new Vector3(31.15f, 1.15f, 293.3f), 74f),
        ("driveside", new Vector3(29.2f, 1.62f, 291.3f), new Vector3(31.8f, 1.4f, 294.5f), 74f),
        ("switch", new Vector3(41.9f, 1.62f, 291.0f), new Vector3(44f, 1.3f, 291.3f), 74f),
        ("r380_in", new Vector3(76.4f, 1.62f, 287.4f), new Vector3(92f, 1.6f, 286.5f), 74f),
        ("genset", new Vector3(86.6f, 1.62f, 285.9f), new Vector3(90.8f, 1.2f, 281.8f), 74f),
        ("desk380", new Vector3(89.5f, 1.62f, 286.3f), new Vector3(89.5f, 1.1f, 284.4f), 74f),
        ("liftfront", new Vector3(98.2f, 1.62f, 287.0f), new Vector3(102.4f, 1.7f, 287.5f), 74f),
        ("stairs", new Vector3(99.6f, 1.62f, 292.2f), new Vector3(103.4f, 1.5f, 293.5f), 74f),
        ("office", new Vector3(81.6f, 1.62f, 293.7f), new Vector3(77.4f, 1.0f, 296f), 74f),
        ("officeout", new Vector3(84.2f, 1.62f, 289.6f), new Vector3(79f, 1.2f, 294f), 74f),
        ("workshop", new Vector3(80.6f, 1.62f, 281.6f), new Vector3(79.6f, 1.0f, 277.8f), 74f),
        ("stores", new Vector3(91.8f, 1.62f, 281.3f), new Vector3(95.5f, 1.0f, 277.8f), 74f),
        ("north380", new Vector3(88.4f, 1.62f, 292.4f), new Vector3(91.6f, 1.1f, 297.2f), 74f),
        ("car", new Vector3(103.2f, 1.62f, 287.2f), new Vector3(105.2f, 1.2f, 288.2f), 74f),
    };
    /// After every change of the station's shader, before anything else draws it: compiles what the views need in the background, one small
    /// picture at a time. Left to the first real picture (or to the reflection probes at the end of a bake), the compiling happens inside
    /// a graphics job, the driver waits too long for it, and the Editor is lost (24 Dec, twice).
    public static async System.Threading.Tasks.Task<string> Warm(float limit = 100f)
    {
        bool was = UnityEditor.ShaderUtil.allowAsyncCompilation; UnityEditor.ShaderUtil.allowAsyncCompilation = true; var t0 = Time.realtimeSinceStartup; int rounds = 0, quiet = 0;
        var cam = new GameObject("WarmCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High; a.dithering = true;
        var rt = new RenderTexture(320, 180, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt;
        var live = System.Array.FindAll(Object.FindObjectsByType<Light>(), l => !l.enabled && l.lightmapBakeType == LightmapBakeType.Realtime); bool lit = false;      // the lamps that scripts switch on in play: first everything without them, then with them
        try
        {
            while (quiet < (lit ? 4 : 2) && Time.realtimeSinceStartup - t0 < limit)
            {
                bool busy = false;
                foreach (var v in Views) { cam.fieldOfView = v.fov; cam.transform.position = v.a; cam.transform.LookAt(v.b); cam.Render(); while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup - t0 < limit) { busy = true; await System.Threading.Tasks.Task.Delay(100); } }
                rounds++; quiet = busy ? (lit ? 2 : 0) : quiet + 1; if (quiet == 2 && !lit) { lit = true; foreach (var l in live) l.enabled = true; } await System.Threading.Tasks.Task.Delay(50);
            }
        }
        finally { foreach (var l in live) l.enabled = false; cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); rt.Release(); UnityEditor.ShaderUtil.allowAsyncCompilation = was; }
        return $"{(quiet >= 4 ? "warm" : "NOT WARM, run it again")} after {rounds} rounds, {Time.realtimeSinceStartup - t0:0} s";
    }
    /// "@name x y z tx ty tz fov|..." instead of view names: free places.
    static (string n, Vector3 a, Vector3 b, float fov)[] Spots(string t) => System.Array.ConvertAll(t.Split('|'), q => { var w = q.Split(' '); float F(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); return (w[0], new Vector3(F(1), F(2), F(3)), new Vector3(F(4), F(5), F(6)), F(7)); });
    public static string Take(string folder, string only = "", int w = 1600, int h = 900)
    {
        Directory.CreateDirectory(folder); string log = "";
        var cam = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = true;
        var a = cam.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High; a.dithering = true;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        // near and far versions fade into each other over half a second; a single picture must not catch them half way
        var fading = System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), g => g.fadeMode != LODFadeMode.None); foreach (var g in fading) g.fadeMode = LODFadeMode.None;
        foreach (var v in (only.StartsWith("@") ? Spots(only.Substring(1)) : Views))
        {
            if (only != "" && only[0] != (char)64 && !(" " + only + " ").Contains(" " + v.n + " ")) continue;
            cam.fieldOfView = v.fov; cam.transform.position = v.a; cam.transform.LookAt(v.b); foreach (var sw in Object.FindObjectsByType<Vanth.PostArtifact.StationWater>()) sw.RenderFor(cam); cam.Render(); cam.Render();
            RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; File.WriteAllBytes($"{folder}/{v.n}.jpg", t.EncodeToJPG(92));
            var px = t.GetPixels32(); double l = 0; int hot = 0, blk = 0; foreach (var p in px) { double y = (0.2126 * p.r + 0.7152 * p.g + 0.0722 * p.b) / 255.0; l += y; if (y > 0.97) hot++; if (y < 0.02) blk++; }
            log += $"{v.n}: mean {l / px.Length:0.000} burnt {100.0 * hot / px.Length:0.0}% black {100.0 * blk / px.Length:0.0}%\n";
        }
        foreach (var g in fading) g.fadeMode = LODFadeMode.CrossFade;
        cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); rt.Release(); return log;
    }
}
