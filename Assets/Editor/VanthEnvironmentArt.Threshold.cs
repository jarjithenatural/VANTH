using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// VANTH/Apply Threshold Visual Upgrade: the Threshold (Stage II) lit like the Citadel, light and grade only.
    /// It works on the open, already built Citadel_Stage_02 scene and can be run again at any time (it is idempotent);
    /// the builder runs it at the end of a rebuild. No geometry, collider, gameplay script or sound is changed.
    ///  - WP05 F1/V14: its own renderer (PC_Renderer_Threshold, index 3) with volumetric air and room-scale SSAO.
    ///  - WP01 V5: camera dithering (no banding in fog and vignette gradients).
    ///  - WP06 L1: each hall's fill becomes a soft-shadowed spot from high above (piers cast shadows).
    ///  - WP06 L3: each slit's glow becomes a downward spot with a slit-shaped cookie (rectangular pools).
    ///  - WP06 L2: the ember casts soft shadows down here (a scene component; the shared player prefab is untouched).
    ///  - WP07 E3: the polished floor's gloss breaks up into broad worn and damp patches.
    ///  - WP09 V17: the slab dust is lit dust (visible where light catches it).
    ///  - WP11 V1/V9/V10 + WP19 V4: exposure, bloom, vignette and shadow tint retuned for real light.
    ///  - WP14 V11/F15: Room 380 gets a clean grade and clean air.
    ///  - WP15 L10: hall reflection probes at 256 and a little more reflection.
    ///  - WP18 P7: a few slit lights drift slowly (20-40 s), as cloud passes far above.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string ThrRendererPath = "Assets/Settings/PC_Renderer_Threshold.asset";
        const string CitRendererSrc = "Assets/Settings/PC_Renderer_Citadel.asset";
        const string ThrPost = "Assets/Threshold/VANTH_Threshold_Post.asset";
        const string ThrRoomPost = "Assets/Threshold/VANTH_Room380_Post.asset";
        const string ThrMatDir = "Assets/Threshold/Materials";
        const string ThrCookie = "Assets/Threshold/Textures/Thr_SlitCookie.png";

        [MenuItem("VANTH/Apply Threshold Visual Upgrade")]
        static void ThresholdMenu() => Debug.Log(ApplyThresholdUpgrade(true, true));

        public static string ApplyThresholdUpgrade(bool save, bool bakeProbes)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Citadel_Stage_02") return "[threshold] open Citadel_Stage_02 first (active: " + scene.name + ")";
            var log = new List<string>
            {
                ApplyThresholdRenderer(),
                ApplyThresholdLights(),
                ApplyThresholdFloor(),
                ApplyThresholdSurfaces(),
                ApplyThresholdDust(),
                ApplyThresholdPost(),
                ApplyThresholdProbes(bakeProbes),
            };
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) { EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); }
            return string.Join("\n", log);
        }

        // ------------------------------------------------------------------ renderer: real air, stronger AO
        public static Vanth.Environment.VanthAtmosphereFeature.Settings ThresholdAir() => new Vanth.Environment.VanthAtmosphereFeature.Settings
        {
            steps = 16, maxDistance = 120f, density = 0.003f, baseHeight = 0f, falloff = 4000f,
            ambientScale = 0.5f, referenceFog = 0.0105f, sunStrength = 0.7f, anisotropy = 0.6f, pointStrength = 0.5f,
        };

        static string ApplyThresholdRenderer()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ThrRendererPath) == null && !AssetDatabase.CopyAsset(CitRendererSrc, ThrRendererPath))
                return "[threshold] renderer: could not copy " + CitRendererSrc;
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ThrRendererPath);
            var atmo = data.rendererFeatures.Find(x => x is Vanth.Environment.VanthAtmosphereFeature) as Vanth.Environment.VanthAtmosphereFeature;
            if (atmo == null) return "[threshold] renderer: the Citadel renderer copy has no air feature";
            atmo.name = "VanthThresholdAir";
            atmo.settings = ThresholdAir();
            atmo.SetActive(true);
            EditorUtility.SetDirty(atmo);
            foreach (var feat in data.rendererFeatures)
            {
                if (feat == null || feat.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(feat);
                so.FindProperty("m_Settings.Intensity").floatValue = 0.8f;
                so.FindProperty("m_Settings.Radius").floatValue = 0.45f;
                so.FindProperty("m_Settings.Falloff").floatValue = 90f;
                so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.25f;
                so.ApplyModifiedPropertiesWithoutUndo();
                feat.SetActive(true);
            }
            EditorUtility.SetDirty(data);

            int index = AddRenderer(PCAssetPath, data);
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobile != null)
            {
                var so = new SerializedObject(mobile);
                var list = so.FindProperty("m_RendererDataList");
                var def = list.GetArrayElementAtIndex(0).objectReferenceValue;
                while (list.arraySize <= index) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = def; }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mobile);
            }
            int cams = 0;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                var acd = cam.GetComponent<UniversalAdditionalCameraData>();
                if (acd == null) continue;
                acd.SetRenderer(index); acd.dithering = true;
                EditorUtility.SetDirty(acd); cams++;
            }
            return $"[threshold] renderer: {ThrRendererPath} (index {index}) with volumetric air (density 0.003, follows the 0.0105 fog) and SSAO 0.8 / 0.45 m on {cams} camera(s), dithering on; shared and Citadel renderers untouched";
        }

        // ------------------------------------------------------------------ light: shadowed hall spots, slit-shaped pools, the ember
        static string ApplyThresholdLights()
        {
            var cookie = SlitCookie();
            var dir = Quaternion.Euler(72f, 205f, 0f) * Vector3.forward;   // the builder's slit-light direction
            var all = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            int halls = 0, slits = 0;
            var drift = new List<Light>();
            foreach (var l in all)
            {
                if (l.name.StartsWith("HallFill"))
                {
                    // a point at 55% of the hall height, range 0.8 x its longest side -> a soft-shadowed spot looking down
                    float y = Mathf.Max(3f, l.transform.position.y);
                    float halfExtent = l.range / 0.8f * 0.5f;
                    if (l.type == LightType.Point) l.range = Mathf.Max(l.range, y * 1.8f);
                    l.type = LightType.Spot;
                    l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    l.spotAngle = Mathf.Clamp(2f * Mathf.Atan(halfExtent * 0.85f / y) * Mathf.Rad2Deg, 70f, 150f);
                    l.innerSpotAngle = l.spotAngle * 0.45f;
                    l.shadows = LightShadows.Soft;
                    l.shadowResolution = LightShadowResolution.Medium;
                    l.shadowStrength = 0.8f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f; l.shadowNearPlane = 0.5f;
                    EditorUtility.SetDirty(l); halls++;
                }
                else if (l.name == "SlitGlow")
                {
                    // which way the slot runs: its shafts (siblings) land on the floor in a line through this pool
                    Vector3 pool = l.transform.position; pool.y = 0f;
                    Vector3 axis = Vector3.zero; float reach = 0f;
                    if (l.transform.parent)
                        foreach (Transform s in l.transform.parent)
                        {
                            if (s.name != "Shaft") continue;
                            Vector3 f = s.position + dir * (s.position.y / Mathf.Max(0.3f, -dir.y)); f.y = 0f;
                            Vector3 off = f - pool;
                            if (off.magnitude > 24f) continue;
                            // only shafts of this slot: the offset lies along X or along Z
                            bool alongX = Mathf.Abs(off.z) < 0.75f, alongZ = Mathf.Abs(off.x) < 0.75f;
                            if (!(alongX ^ alongZ)) continue;
                            if (off.magnitude > reach) { reach = off.magnitude; axis = alongX ? Vector3.right : Vector3.forward; }
                        }
                    if (axis == Vector3.zero) axis = Vector3.right;
                    float length = Mathf.Max(4f, reach * 2f + 4f);
                    float y = Mathf.Max(2f, l.transform.position.y);
                    l.type = LightType.Spot;
                    // look down; the cookie's long side (u) runs along the slot
                    l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.Cross(axis, Vector3.up));
                    l.spotAngle = Mathf.Clamp(2f * Mathf.Atan(length * 0.62f / y) * Mathf.Rad2Deg, 40f, 160f);
                    l.innerSpotAngle = l.spotAngle * 0.8f;
                    l.cookie = cookie;
                    l.intensity = 5f;
                    l.shadows = LightShadows.None;
                    EditorUtility.SetDirty(l); slits++;
                    if (slits % 3 == 1) drift.Add(l);
                }
            }

            var root = GameObject.Find("ThresholdLook") ?? new GameObject("ThresholdLook");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
            Ensure<Vanth.Threshold.EmberShadow>(root);
            var sd = Ensure<Vanth.Threshold.SlitDrift>(root); sd.lights = drift.ToArray();
            EditorUtility.SetDirty(root);
            return $"[threshold] light: {halls} hall fills -> soft-shadowed spots (512 tier), {slits} slit glows -> slit-cookie spots ({drift.Count} drift slowly), ember shadows on at start";
        }

        /// <summary>A soft-edged slot of light: long along u, narrow along v (256 x 256, the cone is square).</summary>
        static Texture2D SlitCookie()
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(ThrCookie);
            if (t != null) return t;
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.R8, false, true);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), v = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 0.98f, u));   // long side
                    float b = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.42f, v));   // narrow side, soft penumbra
                    float k = a * b;
                    px[y * N + x] = new Color(k, k, k, k);
                }
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(ThrCookie, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ThrCookie);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ThrCookie);
            imp.textureType = TextureImporterType.Cookie; imp.sRGBTexture = false; imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp; imp.alphaSource = TextureImporterAlphaSource.FromGrayScale;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ThrCookie);
        }

        // ------------------------------------------------------------------ the polished floor wears
        static string ApplyThresholdFloor()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{ThrMatDir}/Thr_Floor_Polished.mat");
            if (m == null) return "[threshold] floor: Thr_Floor_Polished.mat not found";
            var src = m.GetTexture("_MetallicGlossMap") as Texture2D;
            if (src == null) return "[threshold] floor: no gloss map";
            string path = AssetDatabase.GetAssetPath(src);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.userData == "wear-v1") return "[threshold] floor: gloss already worn (" + path + ")";
            bool readable = imp.isReadable;
            if (!readable) { imp.isReadable = true; imp.SaveAndReimport(); src = AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
            int w = src.width, h = src.height;
            var px = src.GetPixels();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w, v = (float)y / h;
                    // broad, tile-safe patches (one or two per 4 m slab): worn paths duller, a few damp spots glossier
                    float broad = Periodic(u, v, 2, 7) * 0.65f + Periodic(u, v, 3, 9) * 0.35f;
                    float damp = Mathf.Clamp01((Periodic(u, v, 2, 13) - 0.72f) * 5f);
                    var c = px[y * w + x];
                    float a = c.a - Mathf.Clamp01((broad - 0.45f) * 2.2f) * 0.18f + damp * 0.04f;
                    c.a = Mathf.Clamp(a, 0.55f, 0.95f);
                    px[y * w + x] = c;
                }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            outTex.SetPixels(px); outTex.Apply();
            System.IO.File.WriteAllBytes(path, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.isReadable = readable; imp.userData = "wear-v1"; imp.SaveAndReimport();
            return $"[threshold] floor: broad worn and damp gloss patches baked into {path} (smoothness ~0.70-0.92)";
        }

        /// <summary>Smooth noise that repeats exactly every tile (so the slab texture stays seamless).</summary>
        static float Periodic(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float H(int a, int b) { a = ((a % period) + period) % period; b = ((b % period) + period) % period; uint n = (uint)(a * 374761393 + b * 668265263 + seed * 982451653); n = (n ^ (n >> 13)) * 1274126177u; return (n & 0xffffff) / 16777215f; }
            return Mathf.Lerp(Mathf.Lerp(H(ix, iy), H(ix + 1, iy), fx), Mathf.Lerp(H(ix, iy + 1), H(ix + 1, iy + 1), fx), fy);
        }

        // ------------------------------------------------------------------ 4K surfaces (ambientCG CC0 scans, see Textures/4K/CREDITS.md)
        const string Thr4K = "Assets/Threshold/Textures/4K";
        struct SurfaceSet { public string mat, set; public float tile, smooth; }
        static readonly SurfaceSet[] ThrSurfaces =
        {
            new SurfaceSet { mat = "Thr_Concrete_Smooth",    set = "Thr4K_SmoothCast",  tile = 4f, smooth = 0.8f },
            new SurfaceSet { mat = "Thr_Concrete_Board",     set = "Thr4K_BoardFormed", tile = 4f, smooth = 1f },
            new SurfaceSet { mat = "Thr_Concrete_Weathered", set = "Thr4K_Weathered",   tile = 4f, smooth = 1f },
            new SurfaceSet { mat = "Thr_Concrete_Ceiling",   set = "Thr4K_BoardTies",   tile = 4f, smooth = 0.9f },
            new SurfaceSet { mat = "Thr_Iron_Plate",         set = "Thr2K_Steel",       tile = 2f, smooth = 0.75f },
        };

        static string ApplyThresholdSurfaces()
        {
            if (!AssetDatabase.IsValidFolder(Thr4K)) return "[threshold] surfaces: " + Thr4K + " missing (run ArtSource/Blender/Threshold/vanth_threshold_textures.py)";
            var done = new List<string>();
            foreach (var s in ThrSurfaces)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{ThrMatDir}/{s.mat}.mat");
                var col = Tex4K($"{s.set}_Color.jpg", TextureImporterType.Default, true);
                var nrm = Tex4K($"{s.set}_Normal.jpg", TextureImporterType.NormalMap, false);
                var msk = Tex4K($"{s.set}_Mask.png", TextureImporterType.Default, false);
                if (m == null || col == null || nrm == null || msk == null) { done.Add(s.mat + " SKIPPED (missing)"); continue; }
                // keep the material's overall brightness: scale its tint by old/new mean albedo (first run only)
                var old = m.GetTexture("_BaseMap");
                if (old != col)
                {
                    float before = MeanLum(old), after = MeanLum(col);
                    if (after > 0.01f && before > 0.01f)
                    {
                        var c = m.GetColor("_BaseColor"); float k = Mathf.Clamp(before / after, 0.3f, 3f);
                        m.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a));
                    }
                }
                m.SetTexture("_BaseMap", col); m.SetTexture("_MainTex", col);
                m.SetTextureScale("_BaseMap", Vector2.one / s.tile); m.SetTextureScale("_MainTex", Vector2.one / s.tile);
                m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap", msk); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_SmoothnessTextureChannel", 0f); m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                m.SetFloat("_Smoothness", s.smooth);
                m.SetTexture("_OcclusionMap", msk); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP");
                EditorUtility.SetDirty(m);
                done.Add($"{s.mat} <- {s.set} ({col.width}, tiles every {s.tile} m)");
            }
            return "[threshold] surfaces: " + string.Join("; ", done);
        }

        static Texture2D Tex4K(string file, TextureImporterType type, bool srgb)
        {
            string path = $"{Thr4K}/{file}";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            bool big = !file.StartsWith("Thr2K") && !file.EndsWith("_Mask.png");   // AO, height and smoothness are broad: 2K is enough for the masks
            if (imp.textureType != type || imp.sRGBTexture != srgb || imp.maxTextureSize != (big ? 4096 : 2048) || !imp.streamingMipmaps
                || imp.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                imp.textureType = type; imp.sRGBTexture = srgb; imp.mipmapEnabled = true; imp.streamingMipmaps = true;
                imp.maxTextureSize = big ? 4096 : 2048; imp.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7 / BC5 for normals
                imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 8; imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Mean luminance of a texture as sampled (sRGB decoded), via a tiny blit.</summary>
        static float MeanLum(Texture t)
        {
            if (t == null) return 0f;
            var rt = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var r = new Texture2D(32, 32, TextureFormat.RGBA32, false, true); r.ReadPixels(new Rect(0, 0, 32, 32), 0, 0); r.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            float sum = 0f; foreach (var c in r.GetPixels()) sum += c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            Object.DestroyImmediate(r);
            return sum / 1024f;
        }

        // ------------------------------------------------------------------ dust only where light is
        static string ApplyThresholdDust()
        {
            var srcM = AssetDatabase.LoadAssetAtPath<Material>($"{CitMatDir}/V_CitIn_Dust.mat");
            var shader = Shader.Find("VANTH/CitadelDust");
            if (shader == null) return "[threshold] dust: shader VANTH/CitadelDust missing";
            string mpath = $"{ThrMatDir}/V_Thr_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include))
            {
                var cur = r.sharedMaterial;
                if (cur == null || (cur != m && !cur.name.Contains("Mote"))) continue;
                if (m == null)
                {
                    m = srcM ? new Material(srcM) : new Material(shader);
                    m.shader = shader; m.SetFloat("_Gain", 0.9f); m.SetFloat("_LampGain", 0.25f);
                    if (cur.HasProperty("_BaseMap") && cur.GetTexture("_BaseMap")) m.SetTexture("_BaseMap", cur.GetTexture("_BaseMap"));
                    m.enableInstancing = true;
                    AssetDatabase.CreateAsset(m, mpath);
                }
                r.sharedMaterial = m; EditorUtility.SetDirty(r); n++;
            }
            return $"[threshold] dust: {n} slab-dust systems on lit dust ({mpath}); counts unchanged";
        }

        // ------------------------------------------------------------------ grade
        static string ApplyThresholdPost()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ThrPost);
            if (p != null)
            {
                if (p.TryGet<ColorAdjustments>(out var ca)) ca.postExposure.Override(0.8f);          // V1 first step (1.1 -> 0.8)
                if (p.TryGet<Bloom>(out var bl)) { bl.scatter.Override(0.6f); bl.highQualityFiltering.Override(true); }   // V9
                if (p.TryGet<Vignette>(out var vg)) vg.intensity.Override(0.25f);                     // V10: constant, never tied to crouch
                if (p.TryGet<ShadowsMidtonesHighlights>(out var smh))                                  // V4: colder shadows
                    smh.shadows.Override(new Vector4(0.95f, 0.98f, 1.06f, 0f));
                if (p.TryGet<SplitToning>(out var st)) st.shadows.Override(new Color(0.45f, 0.49f, 0.57f));
                EditorUtility.SetDirty(p);
            }
            var r = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ThrRoomPost);
            if (r != null)
            {
                if (r.TryGet<Vignette>(out var vg)) vg.intensity.Override(0f);                        // V11: no film language
                if (r.TryGet<FilmGrain>(out var fg)) fg.intensity.Override(0f);
                if (r.TryGet<ColorAdjustments>(out var ca)) ca.contrast.Override(4f);
                if (r.TryGet<WhiteBalance>(out var wb)) wb.tint.Override(-3f);                       // a few units toward green (negative = green)
                EditorUtility.SetDirty(r);
            }
            // F15: clean air in Room 380 (the maze fog thins out at its door)
            var grade = GameObject.Find("Room380_Grade");
            string air = "no Room380_Grade";
            if (grade)
            {
                var zoneT = grade.transform.parent ? grade.transform.parent.Find("Room380_Air") : null;
                var zone = zoneT ? zoneT.gameObject : new GameObject("Room380_Air");
                zone.transform.SetParent(grade.transform.parent, false);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(zone);
                zone.transform.position = new Vector3(0f, 1.6f, 244f);
                var c = Ensure<Vanth.Threshold.ClearAirZone>(zone); c.size = new Vector3(8.4f, 3.4f, 8f); c.blend = 1.5f;
                EditorUtility.SetDirty(zone); air = "Room 380 clean air";
            }
            return $"[threshold] grade: exposure 0.8, bloom scatter 0.6 HQ, vignette 0.25, colder shadows; Room 380: no vignette or grain, contrast 4, a touch green; {air}";
        }

        // ------------------------------------------------------------------ probes
        static string ApplyThresholdProbes(bool bake)
        {
            RenderSettings.reflectionIntensity = 0.35f;
            int up = 0, baked = 0;
            var dirPath = "Assets/Threshold/Probes";
            foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include))
            {
                if (!p.name.StartsWith("Probe_")) continue;
                if (p.name.StartsWith("Probe_Hall") && p.resolution < 256) { p.resolution = 256; up++; }
                EditorUtility.SetDirty(p);
                if (!bake) continue;
                string path = $"{dirPath}/{p.name}.exr";
                p.mode = ReflectionProbeMode.Baked;
                if (Lightmapping.BakeReflectionProbe(p, path))
                {
                    baked++; AssetDatabase.ImportAsset(path);
                    p.mode = ReflectionProbeMode.Custom;
                    p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
                }
                else p.mode = ReflectionProbeMode.Custom;
            }
            return $"[threshold] probes: {up} hall probes 128 -> 256 ({baked} probes re-baked with the new light), reflection intensity 0.35";
        }
    }
}
