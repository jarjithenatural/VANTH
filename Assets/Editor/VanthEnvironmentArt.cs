using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The environmental art pass: ETHEREAL MONOLITHIC BRUTALISM.
    /// Runs after the map builder (and on its own from VANTH ▸ Apply Environment Art). It never touches playable
    /// geometry: it changes lighting, fog, sky, post-processing and the look of the existing materials, and adds
    /// purely visual structures under one root ("EnvironmentArt") that has no colliders at all.
    /// Re-running it replaces the previous pass.
    ///
    /// Palette: cold blue-grey light, desaturated concrete, blue-grey shadows. The amber light is the only warm
    /// thing in the world and stays HDR so it keeps its glow.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string ArtDir = "Assets/Art";
        const string TexDir = ArtDir + "/Textures/Concrete";
        const string MatDir = "Assets/VANTH_Map/Materials";
        const string PostPath = "Assets/VANTH_Map/VANTH_Suspended_Post.asset";
        public const string RootName = "EnvironmentArt";

        [MenuItem("VANTH/Apply Environment Art")]
        static void Menu() => Debug.Log(Apply());

        public static string Apply() => Apply(true);

        /// <summary>Applies every stage to the open scene; saves it when save is true (the map builder saves itself).</summary>
        public static string Apply(bool save)
        {
            var log = new System.Text.StringBuilder();
            log.AppendLine(ApplyLighting());
            log.AppendLine(ApplyMaterials());
            log.AppendLine(ApplyStructures());
            log.AppendLine(Deflicker(true));   // z-fighting: visual meshes only
            log.AppendLine(ApplyOutdoorUpgrade(false));   // outdoor world only (4K materials, clouds, atmosphere)
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        // =====================================================================
        // STAGE 1: light, sky, fog, grade
        // =====================================================================
        public static string ApplyLighting()
        {
            // Cold, high, diffuse white: daylight that has passed through a great deal of cloud.
            var sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun != null)
            {
                sun.color = new Color(0.9f, 0.94f, 1f);
                sun.intensity = 1.5f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.88f;
                EditorUtility.SetDirty(sun);
            }

            // Blue-grey ambient: shadows fall to slate, never to brown or black.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.55f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.5f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.39f, 0.44f);

            // Fog: a little denser and colder, so distance reads as depth and the far structures dissolve.
            // (The citadel gate must stay visible from the route: 1 km still transmits ~40%.)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00095f;
            RenderSettings.fogColor = new Color(0.58f, 0.62f, 0.68f);

            // Sky: a darker zenith pressing down, a pale cold horizon; no warmth in the sun glow.
            var sky = RenderSettings.skybox;
            if (sky != null)
            {
                SetC(sky, "_ZenithColor", new Color(0.27f, 0.3f, 0.35f));
                SetC(sky, "_HorizonColor", new Color(0.6f, 0.64f, 0.7f));
                SetC(sky, "_BelowColor", new Color(0.54f, 0.58f, 0.64f));
                SetC(sky, "_CloudLit", new Color(0.66f, 0.70f, 0.77f));
                SetC(sky, "_CloudShadow", new Color(0.23f, 0.26f, 0.3f));
                SetC(sky, "_SunGlowColor", new Color(0.86f, 0.91f, 1f));
                SetF(sky, "_SunGlowStrength", 0.32f);
                SetF(sky, "_MassStrength", 0.78f);
                EditorUtility.SetDirty(sky);
            }

            // Clouds: same shapes, colder light and bluer undersides.
            foreach (var (name, lit, shadow) in new[]
            {
                ("V_Cloud_Sea", new Color(0.76f, 0.80f, 0.86f), new Color(0.38f, 0.43f, 0.51f)),
                ("V_Cloud_Under", new Color(0.52f, 0.57f, 0.64f), new Color(0.30f, 0.35f, 0.42f)),
                ("V_Cloud_MidWisps", new Color(0.80f, 0.84f, 0.89f), new Color(0.53f, 0.58f, 0.66f)),
                ("V_Cloud_Overcast", new Color(0.62f, 0.66f, 0.72f), new Color(0.27f, 0.30f, 0.36f)),
                ("V_Cloud_Mass", new Color(0.78f, 0.82f, 0.87f), new Color(0.66f, 0.71f, 0.78f)),
            })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
                if (m == null) continue;
                SetC(m, "_Color", lit); SetC(m, "_ShadowColor", shadow);
                EditorUtility.SetDirty(m);
            }

            // Grade: cool white balance, blue shadows, restrained contrast and bloom. Neutral tonemapping keeps the
            // amber's hue honest; it is HDR, so it is the only thing that blooms noticeably.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            if (profile != null)
            {
                var tm = Get<Tonemapping>(profile); tm.mode.Override(TonemappingMode.Neutral);
                var wb = Get<WhiteBalance>(profile); wb.temperature.Override(-6f); wb.tint.Override(0f);
                var ca = Get<ColorAdjustments>(profile);
                ca.saturation.Override(-30f); ca.contrast.Override(14f); ca.postExposure.Override(0.3f);
                ca.colorFilter.Override(new Color(0.97f, 0.985f, 1f));
                var st = Get<SplitToning>(profile);
                st.shadows.Override(new Color(0.46f, 0.49f, 0.55f)); st.highlights.Override(new Color(0.5f, 0.5f, 0.51f)); st.balance.Override(-15f);
                var smh = Get<ShadowsMidtonesHighlights>(profile);
                smh.shadows.Override(new Vector4(0.97f, 0.99f, 1.04f, 0f));
                smh.highlights.Override(new Vector4(1f, 1f, 1.02f, 0f));
                var bloom = Get<Bloom>(profile);
                bloom.threshold.Override(1.1f); bloom.intensity.Override(0.22f); bloom.scatter.Override(0.62f); bloom.tint.Override(Color.white);
                var vig = Get<Vignette>(profile);
                vig.intensity.Override(0.27f); vig.smoothness.Override(0.5f); vig.color.Override(new Color(0.02f, 0.03f, 0.05f));
                EditorUtility.SetDirty(profile);
            }

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 300f;
                EditorUtility.SetDirty(urp);
            }
            return "[art] lighting: cold sun, slate ambient, fog 0.00095, cool sky and clouds, graded";
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var c))
            {
                c = p.Add<T>(true);
                AssetDatabase.AddObjectToAsset(c, p);
            }
            c.active = true;
            return c;
        }

        // =====================================================================
        // STAGE 2: concrete — panel layout, weathering, variation
        // =====================================================================
        // A second, large-scale layer on every concrete material (URP Lit detail maps, multiplied ×2 so mid-grey is
        // neutral): cast-in-place panels of 2.4 × 1.2 m with recessed joints and tie holes, each panel a slightly
        // different pour, run-off streaks below joints, and broad weather staining. It breaks the tiling of the fine
        // texture and gives every wall the scale cue of a human-sized formwork grid.
        const float PanelTileMetres = 19.2f; // one detail tile = 8 × 16 panels

        public static string ApplyMaterials()
        {
            var detail = PanelDetail(out var detailN);
            int n = 0;
            foreach (var (name, tint, smooth, detailStrength) in new[]
            {
                ("V_Concrete_Floor", new Color(0.92f, 0.94f, 0.96f), 0.12f, 0.85f),
                ("V_Concrete_Wall", new Color(0.82f, 0.85f, 0.88f), 0.09f, 1f),
                ("V_Concrete_Dark", new Color(0.62f, 0.65f, 0.69f), 0.07f, 1f),
                ("V_Concrete_Warm", new Color(0.78f, 0.8f, 0.82f), 0.08f, 1f), // no longer warm: pale cold grey
                ("V_Concrete_Citadel", new Color(0.28f, 0.3f, 0.33f), 0.08f, 0.7f),
                ("V_Recess", new Color(0.12f, 0.13f, 0.15f), 0.05f, 0.5f),
            })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
                if (m == null) continue;
                SetC(m, "_BaseColor", tint);
                SetF(m, "_Smoothness", smooth);
                SetF(m, "_Metallic", 0f);
                if (m.HasProperty("_DetailAlbedoMap"))
                {
                    m.SetTexture("_DetailAlbedoMap", detail);
                    m.SetTexture("_DetailNormalMap", detailN);
                    m.SetTextureScale("_DetailAlbedoMap", Vector2.one / PanelTileMetres);
                    SetF(m, "_DetailAlbedoMapScale", detailStrength);
                    SetF(m, "_DetailNormalMapScale", 0.9f * detailStrength);
                    m.DisableKeyword("_DETAIL_MULX2"); m.DisableKeyword("_DETAIL_SCALED");
                    m.EnableKeyword(Mathf.Approximately(detailStrength, 1f) ? "_DETAIL_MULX2" : "_DETAIL_SCALED");
                }
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                n++;
            }
            // Surf fins: smoother poured concrete, cold and pale; steel darker and bluer.
            var surf = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_Concrete_SurfFin.mat");
            if (surf != null) { SetC(surf, "_BaseColor", new Color(0.86f, 0.89f, 0.93f)); SetF(surf, "_Smoothness", 0.22f); EditorUtility.SetDirty(surf); }
            var steel = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_Steel.mat");
            if (steel != null) { SetC(steel, "_BaseColor", new Color(0.62f, 0.66f, 0.72f)); SetF(steel, "_Smoothness", 0.3f); EditorUtility.SetDirty(steel); }
            return $"[art] materials: {n} concrete materials with panel/weathering detail, cold tints";
        }

        static Texture2D PanelDetail(out Texture2D normal)
        {
            string aPath = $"{TexDir}/VANTH_Panels_Detail.png", nPath = $"{TexDir}/VANTH_Panels_DetailNormal.png";
            const int S = 1024;
            const int cols = 8, rows = 16; // 2.4 m × 1.2 m panels over 19.2 m
            float px = PanelTileMetres / S; // metres per pixel
            var h = new float[S * S];
            var a = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (float)x / S, v = (float)y / S;
                    float cu = u * cols, cv = v * rows;
                    int ix = Mathf.FloorToInt(cu), iy = Mathf.FloorToInt(cv);
                    // Running bond: every other course shifted half a panel.
                    if ((iy & 1) == 1) { cu += 0.5f; ix = Mathf.FloorToInt(cu); }
                    float fu = cu - ix, fv = cv - iy;
                    // Joints: distance to panel edge in metres.
                    float du = Mathf.Min(fu, 1f - fu) * 2.4f, dv = Mathf.Min(fv, 1f - fv) * 1.2f;
                    float d = Mathf.Min(du, dv);
                    float joint = 1f - Mathf.SmoothStep(0.012f, 0.03f, d); // ~2.5 cm recessed joint
                    // Tie holes: 2 × 2 per panel, 0.3 m in from the edges.
                    float hole = 0f;
                    for (int hx = 0; hx < 2; hx++)
                        for (int hy = 0; hy < 2; hy++)
                        {
                            float hxM = (hx == 0 ? 0.3f : 2.1f), hyM = (hy == 0 ? 0.3f : 0.9f);
                            float dx = fu * 2.4f - hxM, dy = fv * 1.2f - hyM;
                            hole = Mathf.Max(hole, 1f - Mathf.SmoothStep(0.012f, 0.022f, Mathf.Sqrt(dx * dx + dy * dy)));
                        }
                    // Each pour slightly different; broad weather staining; run-off streaks hanging below joints.
                    float pour = (Hash(Wrap(ix, cols), Wrap(iy, rows), 7) - 0.5f) * 0.09f;
                    float stain = (Fbm(u, v, 3, 3, 4, 19) - 0.5f) * 0.22f;
                    float streakN = Fbm(u * 6f, v * 0.35f, 6 * cols / 2, 1, 3, 31); // stretched vertically
                    float below = Mathf.Clamp01(1f - fv * 1.6f);                    // darker just under each joint
                    float streak = -Mathf.Max(0f, streakN - 0.52f) * 0.5f * (0.4f + 0.6f * below);
                    float edgeWear = (Fbm(u, v, 48, 48, 2, 53) - 0.5f) * 0.06f * (1f - Mathf.SmoothStep(0.03f, 0.12f, d));
                    float g = 0.5f + pour + stain + streak + edgeWear - joint * 0.16f - hole * 0.22f;
                    // A trace of cold blue in the darker areas: shadows in the material itself lean to slate.
                    float cool = Mathf.Clamp01(0.5f - g) * 0.06f;
                    a[y * S + x] = new Color(Mathf.Clamp01(g - cool * 0.6f), Mathf.Clamp01(g - cool * 0.2f), Mathf.Clamp01(g + cool), 1f);
                    h[y * S + x] = -joint * 1f - hole * 1.4f + (Fbm(u, v, 24, 24, 3, 77) - 0.5f) * 0.25f + pour * 0.6f;
                }
            var albedo = SavePng(aPath, S, a, false, linear: true);
            normal = SavePng(nPath, S, NormalFromHeight(h, S, 2.2f), true);
            return albedo;
        }

        // ---- small, tileable noise and PNG helpers ----
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint hsh = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                hsh = (hsh ^ (hsh >> 13)) * 1274126177u;
                return ((hsh ^ (hsh >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }
        static int Wrap(int v, int p) { int r = v % p; return r < 0 ? r + p : r; }
        static float Noise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(Wrap(x0, px), Wrap(y0, py), seed), b = Hash(Wrap(x0 + 1, px), Wrap(y0, py), seed);
            float c = Hash(Wrap(x0, px), Wrap(y0 + 1, py), seed), d = Hash(Wrap(x0 + 1, px), Wrap(y0 + 1, py), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        static float Fbm(float u, float v, int fx, int fy, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                int px = Mathf.Max(1, fx << o), py = Mathf.Max(1, fy << o);
                sum += Noise(u * px, v * py, px, py, seed + o * 17) * amp;
                norm += amp; amp *= 0.5f;
            }
            return sum / norm;
        }
        static Color32[] NormalFromHeight(float[] h, int s, float strength)
        {
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float l = h[y * s + Wrap(x - 1, s)], r = h[y * s + Wrap(x + 1, s)];
                    float d = h[Wrap(y - 1, s) * s + x], u = h[Wrap(y + 1, s) * s + x];
                    var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    px[y * s + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return px;
        }
        static Texture2D SavePng(string path, int s, Color32[] px, bool isNormal, bool linear = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !isNormal && !linear; // URP detail albedo is multiplied by 2 as LINEAR data: mid-grey must stay 0.5
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void SetF(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        static void SetC(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
    }
}
