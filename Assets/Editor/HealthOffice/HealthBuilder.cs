using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Health;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds the scene of the Office of Public Health (level B1) from the plan and the list of things that Blender wrote. Run Setup once after new
    /// textures or models, then Build, then StartBake. It writes only into Assets/HealthOffice and its own scene; station and district are only read.
    /// </summary>
    public static partial class HealthBuilder
    {
        const string Root = "Assets/HealthOffice/", Mats = Root + "Materials/", Tex = Root + "Textures/", Models = Root + "Models/", Snd = Root + "Audio/", StaTex = "Assets/PostArtifact/Station/Textures/", DisTex = "Assets/District/Textures/", StaMats = "Assets/PostArtifact/Station/Materials/", StationPath = "Assets/Scenes/Citadel/Memory_Station.unity";
        static string StaT => stationTextures ??= Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("Sta_WearN t:Texture2D").First())).Replace('\\', '/') + "/";
        static string stationTextures;

        // ------------------------------------------------------------------ materials
        static Texture2D T(string file) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(file.StartsWith("Assets/") ? file : file.StartsWith("Sta_") ? StaT + file : file.StartsWith("Dis_") ? DisTex + file : Tex + file); if (!t) Debug.LogWarning("[health] missing " + file); return t; }
        static Material Asset(string name, string shader)
        {
            string p = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Shader.Find(shader);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s; EditorUtility.SetDirty(m); return m;
        }
        static Color C(float r, float g, float b) => new Color(r, g, b).gamma;
        static readonly string[] Kinds = { "CONCRETE", "FLOOR", "PAINT", "GALV", "BAKED" };
        static Material Surf(string name, int kind, Color tint, float smooth, params (string, float)[] f)
        {
            var m = Asset(name, "VANTH/Health Surface"); m.SetFloat("_Kind", kind); for (int i = 0; i < 5; i++) if (i == kind) m.EnableKeyword("_KIND_" + Kinds[i]); else m.DisableKeyword("_KIND_" + Kinds[i]);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smooth", smooth); m.SetTexture("_WearMap", T("Sta_Wear.png")); m.SetTexture("_WearNormal", T("Sta_WearN.png")); m.SetTexture("_StreakMap", T("Sta_Streak.png")); m.SetTexture("_PeelNormal", T("Sta_PeelN.png")); m.SetFloat("_BakedSpec", 0.2f); foreach (var (k, v) in f) m.SetFloat(k, v); return m;
        }
        static Material Maps(Material m, string c, string n, string k) { m.SetTexture("_BaseMap", T(c)); m.SetTexture("_NormalMap", T(n)); m.SetTexture("_MaskMap", T(k)); return m; }
        /// A patterned sheet made for this building (tiles, wood, terrazzo): laid by its own coordinates, never turned.
        static Material Laid(string name, string stem, float tile, Color tint, float smooth, float grime, float low, float sat = 1f, float tone = 0.10f, float bump = 1f)
        { var m = Surf(name, 0, tint, smooth, ("_TileMeters", tile), ("_AntiTile", 0f), ("_Sat", sat), ("_Grime", grime), ("_FloorDirt", low), ("_Tone", tone), ("_Pour", 0f), ("_Tie", 0f), ("_PaintTop", 0f), ("_NormalStrength", bump)); m.SetVector("_Joint", new Vector4(400f, 400f, 0f, 7f)); return Maps(m, stem + "_Color.jpg", stem + "_Normal.png", stem + "_Mask.png"); }
        static Material Conc(string name, float tint, Vector4 joint, float grime, float paintTop = 0f, Color? paint = null, float gone = 0.12f)
        { var m = Surf(name, 0, C(tint, tint, tint * 0.985f), 0.85f, ("_TileMeters", 3.2f), ("_PaintTop", paintTop), ("_PaintGone", gone), ("_Tone", 0.20f), ("_Grime", grime), ("_FloorDirt", 0.55f), ("_AntiTile", 1f), ("_Sat", 0.3f), ("_Pour", 0.17f), ("_Tie", joint.x > 20f ? 0f : 0.013f)); m.SetVector("_Joint", joint); m.SetColor("_WallPaint", paint ?? C(0.225f, 0.295f, 0.285f)); return Maps(m, "Sta_Wall_Color.jpg", "Sta_Wall_Normal.jpg", "Sta_Wall_Mask.png"); }
        static Material Plaster(string name, Color tint, float smooth, float grime, float bump, float paintTop = 0f, Color? paint = null, float gone = 0.05f)
        { var m = Surf(name, 0, tint, smooth, ("_TileMeters", 2.6f), ("_PaintTop", paintTop), ("_PaintGone", gone), ("_Tone", 0.13f), ("_Grime", grime), ("_FloorDirt", 0.5f), ("_AntiTile", 1f), ("_Sat", 0.15f), ("_Pour", 0f), ("_Tie", 0f), ("_NormalStrength", bump)); m.SetVector("_Joint", new Vector4(400f, 400f, 0f, 7f)); m.SetColor("_WallPaint", paint ?? Color.white); return Maps(m, "Dis_Plaster_Color.jpg", "Dis_Plaster_Normal.jpg", "Dis_Plaster_Mask.jpg"); }
        static Material Paint(string name, Color c, float smooth, float chip, float rust, float edge, float grime = 0.4f, float dust = 0.4f, float low = 0.4f, float peel = 0.3f) => Surf(name, 2, c, smooth, ("_Chip", chip), ("_Rust", rust), ("_EdgeWear", edge), ("_Grime", grime), ("_Dust", dust), ("_FloorDirt", low), ("_Peel", peel), ("_Tone", 0.12f));
        static Material Zinc(string name, float tint, float smooth, float grime, float ring = 0f) { var m = Surf(name, 3, new Color(tint, tint, tint).gamma, smooth, ("_TileMeters", 1f), ("_Grime", grime), ("_Dust", 0.5f), ("_EdgeWear", 0.5f), ("_RingPitch", ring), ("_FloorDirt", 0f), ("_Tone", 0.14f), ("_Sat", 0.35f), ("_Metal", 0.4f)); return Maps(m, "Sta_Galv_Color.png", "Sta_Galv_Normal.png", "Sta_Galv_Mask.png"); }
        static Material Lit(string name, Color c, float metal, float smooth, Color? glow = null)
        {
            var m = Asset(name, "Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); } else m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = glow.HasValue ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack; return m;
        }
        static void Transparent(Material g) { g.SetFloat("_Surface", 1f); g.SetFloat("_Blend", 0f); g.SetFloat("_ZWrite", 0f); g.SetOverrideTag("RenderType", "Transparent"); g.SetInt("_SrcBlend", 5); g.SetInt("_DstBlend", 10); g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); g.renderQueue = 3000; }

        /// Light of the four kinds of lamps: 0 old white, 1 warm, 2 the sick white of the laboratories, 3 cold.
        static readonly Color[] Tones = { new Color(1f, 0.95f, 0.82f), new Color(1f, 0.78f, 0.50f), new Color(0.88f, 1f, 0.88f), new Color(0.76f, 0.91f, 1f) };

        /// Steam is white and soft where it meets a wall. (The dust's grey is the grey of the concrete: nobody would see it there.)
        static Material Steam()
        {
            var m = Asset("Hea_steam", "Universal Render Pipeline/Particles/Unlit"); m.SetTexture("_BaseMap", T("Hea_Puff.png")); m.SetColor("_BaseColor", new Color(0.80f, 0.83f, 0.84f, 1.5f)); Transparent(m); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SoftParticlesEnabled", 1f); m.SetFloat("_SoftParticlesNearFadeDistance", 0f); m.SetFloat("_SoftParticlesFarFadeDistance", 0.45f); m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f / 0.45f, 0f, 0f)); m.EnableKeyword("_SOFTPARTICLES_ON"); return m;
        }

        static void Materials()
        {
            // floors
            Laid("Hea_terr", "Hea_Terrazzo", 1.2f, C(0.50f, 0.50f, 0.48f), 1.12f, 0.35f, 0f, 0.7f); Laid("Hea_lino", "Hea_Lino", 2f, C(0.78f, 0.78f, 0.78f), 1f, 0.35f, 0f); Laid("Hea_ftile", "Hea_Tile", 1.2f, C(0.42f, 0.44f, 0.43f), 0.8f, 0.4f, 0f); Conc("Hea_concf", 0.50f, new Vector4(3f, 3f, 0.006f, 0f), 0.5f).SetFloat("_Tie", 0f);
            var car = Surf("Hea_carpet", 0, C(0.30f, 0.092f, 0.078f), 0.10f, ("_TileMeters", 0.8f), ("_AntiTile", 1f), ("_Sat", 0f), ("_Grime", 0.4f), ("_FloorDirt", 0f), ("_Tone", 0.16f), ("_Pour", 0f), ("_Tie", 0f)); car.SetVector("_Joint", new Vector4(400f, 400f, 0f, 7f)); Maps(car, "Dis_Cloth_Color.jpg", "Dis_Cloth_Normal.jpg", "Dis_Cloth_Mask.jpg");
            // walls and ceilings
            Color cream = C(0.60f, 0.575f, 0.49f), green = C(0.155f, 0.215f, 0.180f); Plaster("Hea_plast", cream, 0.22f, 0.45f, 0.35f, 1.28f, green, 0.035f); Plaster("Hea_plastd", C(0.34f, 0.32f, 0.27f), 0.12f, 0.9f, 1f, 1.28f, green, 0.30f); Plaster("Hea_cplast", C(0.56f, 0.55f, 0.50f), 0.12f, 0.25f, 0.3f);
            Conc("Hea_conc", 0.62f, new Vector4(2.4f, 1.8f, 0.006f, 0f), 0.6f); Conc("Hea_concp", 0.66f, new Vector4(2.4f, 1.8f, 0.006f, 0f), 0.55f, 1.35f, C(0.235f, 0.255f, 0.235f)); Conc("Hea_cconc", 0.50f, new Vector4(2.4f, 1.5f, 0.006f, -1.5f), 0.3f);
            Laid("Hea_ceil", "Hea_Ceil", 1.2f, C(0.74f, 0.735f, 0.70f), 1f, 0.15f, 0f); Laid("Hea_ceilb", "Hea_Ceil", 1.2f, C(0.40f, 0.39f, 0.36f), 0.8f, 0.4f, 0f); Paint("Hea_cwhite", C(0.50f, 0.51f, 0.50f), 0.45f, 0.004f, 0.4f, 0.3f, 0.3f, 0.1f, 0f);
            Laid("Hea_tilew", "Hea_Tile", 1.2f, C(0.86f, 0.87f, 0.84f), 1f, 0.45f, 0.6f); Laid("Hea_tileg", "Hea_Tile", 1.2f, C(0.30f, 0.40f, 0.35f), 1f, 0.45f, 0.6f, 0.2f); Laid("Hea_tileb", "Hea_Tile", 1.2f, C(0.055f, 0.060f, 0.060f), 1f, 0.3f, 0.5f, 0.2f); Laid("Hea_tilecap", "Hea_Tile", 1.2f, C(0.17f, 0.24f, 0.21f), 1f, 0.3f, 0.2f, 0.2f);
            Laid("Hea_wood", "Hea_Wood", 1.2f, C(0.62f, 0.55f, 0.48f), 1f, 0.15f, 0.35f); Laid("Hea_woodd", "Hea_Wood", 1.2f, C(0.30f, 0.255f, 0.215f), 1f, 0.15f, 0.35f); Laid("Hea_mosaic", "Hea_Mosaic", 1.2f, C(0.85f, 0.85f, 0.85f), 1f, 0.2f, 0f);
            Laid("Hea_slab", "Hea_Lino", 2f, C(0.105f, 0.165f, 0.135f), 1.25f, 0.2f, 0.4f, 0.35f, 0.14f, 0.35f); Paint("Hea_skirt", C(0.030f, 0.034f, 0.032f), 0.62f, 0.01f, 0.1f, 0.3f, 0.2f, 0.5f, 0.5f);
            // metals and paints
            Paint("Hea_door", C(0.115f, 0.165f, 0.150f), 0.58f, 0.022f, 0.8f, 0.8f, 0.5f, 0.4f, 0.6f); Paint("Hea_frame", C(0.080f, 0.110f, 0.102f), 0.55f, 0.02f, 0.7f, 0.8f, 0.45f); Paint("Hea_white", C(0.52f, 0.53f, 0.50f), 0.60f, 0.006f, 0.6f, 0.45f, 0.4f, 0.35f, 0.6f); Paint("Hea_panel", C(0.30f, 0.33f, 0.30f), 0.60f, 0.010f, 0.6f, 0.6f, 0.45f, 0.45f);
            Paint("Hea_yellow", C(0.48f, 0.29f, 0.030f), 0.5f, 0.05f, 0.7f, 0.8f, 0.5f, 0.4f, 0.8f); Paint("Hea_mach", C(0.120f, 0.160f, 0.165f), 0.55f, 0.02f, 0.8f, 0.7f, 0.55f, 0.6f); Paint("Hea_mach2", C(0.055f, 0.070f, 0.074f), 0.5f, 0.03f, 0.9f, 0.8f, 0.55f, 0.6f); Paint("Hea_shut", C(0.27f, 0.29f, 0.28f), 0.55f, 0.02f, 0.9f, 0.7f, 0.6f, 0.3f, 0.9f); Paint("Hea_gate", C(0.040f, 0.048f, 0.046f), 0.5f, 0.05f, 1f, 0.9f, 0.4f, 0.6f); Paint("Hea_bed", C(0.46f, 0.47f, 0.44f), 0.6f, 0.05f, 1f, 1f, 0.5f, 0.4f); Paint("Hea_rack", C(0.095f, 0.115f, 0.108f), 0.5f, 0.02f, 0.8f, 0.8f, 0.4f, 0.7f); Paint("Hea_valve", C(0.150f, 0.155f, 0.150f), 0.55f, 0.04f, 1f, 0.9f, 0.5f, 0.6f); Paint("Hea_wheel", C(0.38f, 0.038f, 0.024f), 0.6f, 0.05f, 0.8f, 1f, 0.3f, 0.4f, 0f);
            Zinc("Hea_galv", 1.35f, 0.95f, 0.15f); Zinc("Hea_steel", 1.35f, 1.0f, 0.15f); Zinc("Hea_steelw", 0.80f, 0.85f, 0.35f); Zinc("Hea_duct", 1.10f, 0.85f, 0.35f, 0.11f); Zinc("Hea_ductp", 1.05f, 0.85f, 0.35f);
            // pipes: each wing its own colour (blueprint on the wall)
            foreach (var (n, c) in new[] { ("A", C(0.50f, 0.49f, 0.43f)), ("B", C(0.115f, 0.300f, 0.140f)), ("C", C(0.50f, 0.330f, 0.055f)), ("D", C(0.240f, 0.255f, 0.260f)), ("E", C(0.46f, 0.105f, 0.045f)), ("F", C(0.105f, 0.235f, 0.36f)) }) { Paint("Hea_pipe" + n, c, 0.58f, 0.018f, 0.8f, 0.6f, 0.5f, 0.6f, 0.5f); Paint("Hea_ring" + n, Color.Lerp(c, Color.white, 0.25f), 0.6f, 0.02f, 0.5f, 0.7f, 0.3f, 0.5f, 0f); }
            Lit("Hea_void", C(0.003f, 0.003f, 0.003f), 0f, 0.1f); Lit("Hea_black", C(0.016f, 0.016f, 0.017f), 0f, 0.5f); Lit("Hea_brass", C(0.52f, 0.37f, 0.15f), 1f, 0.62f); Lit("Hea_bronze", C(0.155f, 0.095f, 0.045f), 1f, 0.56f); Lit("Hea_copper", C(0.50f, 0.22f, 0.12f), 1f, 0.5f);
            Paint("Hea_fang", C(0.150f, 0.215f, 0.195f), 0.74f, 0.012f, 0.7f, 0.5f, 0.25f, 0.45f, 0.6f); Paint("Hea_fanb", C(0.20f, 0.21f, 0.20f), 0.6f, 0f, 0f, 0f, 0.3f, 0.5f); Transparent(Lit("Hea_fanx", new Color(0.10f, 0.11f, 0.105f, 0.30f), 0f, 0.35f));
            // dull things of the offices: the same layered paint without chips
            void Dull(string n, Color c, float s, float grime = 0.3f, float dust = 0.6f) => Paint("Hea_" + n, c, s, 0f, 0f, 0f, grime, dust, 0.3f, 0.1f);
            Dull("leather", C(0.075f, 0.030f, 0.018f), 0.52f); Dull("leatherg", C(0.030f, 0.060f, 0.045f), 0.5f); Dull("rubber", C(0.018f, 0.018f, 0.018f), 0.35f); Dull("grip", C(0.020f, 0.018f, 0.017f), 0.62f); Dull("grey", C(0.17f, 0.175f, 0.17f), 0.4f); Dull("fabric", C(0.14f, 0.15f, 0.14f), 0.06f); Dull("felt", C(0.035f, 0.065f, 0.045f), 0.05f); Dull("blanket", C(0.185f, 0.175f, 0.145f), 0.05f, 0.5f); Dull("binder", C(0.050f, 0.058f, 0.066f), 0.35f); Dull("card", C(0.36f, 0.27f, 0.165f), 0.15f); Dull("casew", C(0.62f, 0.63f, 0.61f), 0.62f, 0.25f, 0.3f); Dull("plastb", C(0.022f, 0.022f, 0.023f), 0.6f);
            Dull("bookr", C(0.16f, 0.030f, 0.024f), 0.3f); Dull("bookg", C(0.035f, 0.085f, 0.055f), 0.3f); Dull("bookb", C(0.030f, 0.050f, 0.095f), 0.3f); Dull("bookk", C(0.030f, 0.028f, 0.026f), 0.3f); Dull("paperb", C(0.52f, 0.47f, 0.37f), 0.1f, 0.5f, 0.3f); Dull("strip", C(0.62f, 0.60f, 0.52f), 0.1f, 0.2f, 0f); Dull("brickb", C(0.24f, 0.115f, 0.075f), 0.1f, 0.4f, 0.8f);
            var sheet = Surf("Hea_sign", 4, Color.white, 0.55f, ("_Grime", 0.30f), ("_Dust", 0.20f), ("_Tone", 0.05f)); Maps(sheet, "Hea_Signs.png", "Hea_Signs.png", "Hea_Signs.png"); sheet.SetTexture("_NormalMap", null); sheet.SetTexture("_MaskMap", T("Sta_Flat_Mask.png")); var en = Surf("Hea_enamel", 4, Color.white, 0.86f, ("_Grime", 0.18f), ("_Dust", 0.20f), ("_Tone", 0.05f)); en.SetTexture("_BaseMap", T("Hea_Signs.png")); en.SetTexture("_NormalMap", null); en.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            var pap = Surf("Hea_papers", 4, new Color(0.93f, 0.92f, 0.90f), 0.18f, ("_Grime", 0.15f), ("_Dust", 0f), ("_Tone", 0.04f)); pap.SetTexture("_BaseMap", T("Hea_Papers.png")); pap.SetTexture("_NormalMap", null); pap.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            var g = Lit("Hea_glass", new Color(0.72f, 0.80f, 0.76f, 0.16f), 0f, 0.94f); Transparent(g); g = Lit("Hea_glassb", new Color(0.18f, 0.075f, 0.025f, 0.75f), 0f, 0.92f); Transparent(g); g = Lit("Hea_glassg", new Color(0.10f, 0.22f, 0.13f, 0.60f), 0f, 0.92f); Transparent(g);
            Lit("Hea_shade", C(0.020f, 0.085f, 0.040f), 0f, 0.92f, new Color(0.07f, 0.60f, 0.20f) * 1.5f).SetTexture("_EmissionMap", T("Hea_ShadeGlow.png")); Lit("Hea_lens_r", C(0.30f, 0.014f, 0.010f), 0f, 0.8f); Lit("Hea_signal", C(0.05f, 0.03f, 0.01f), 0f, 0.85f, Color.black); var ex = Lit("Hea_exit", Color.white, 0f, 0.6f, Color.black); ex.SetTexture("_BaseMap", T("Hea_Signs.png")); ex.SetTexture("_EmissionMap", T("Hea_Signs.png"));
            for (int i = 0; i < 4; i++) { Lit("Hea_tube" + i, C(0.8f, 0.8f, 0.78f), 0f, 0.8f, Tones[i] * 55f); Lit("Hea_opal" + i, C(0.75f, 0.74f, 0.70f), 0f, 0.7f, Tones[i] * 4.2f); Lit("Hea_bulb" + i, C(0.8f, 0.8f, 0.78f), 0f, 0.8f, Tones[i] * 30f); }
            Lit("Hea_tube", C(0.40f, 0.40f, 0.38f), 0f, 0.8f); Lit("Hea_opal", C(0.42f, 0.41f, 0.37f), 0f, 0.7f); Lit("Hea_bulb", C(0.30f, 0.29f, 0.26f), 0f, 0.85f);
            foreach (var n in new[] { "vintage_suitcase_01", "vintage_suitcase_02", "wheelchair_01" }) Maps(Surf("Hea_P_" + n, 4, C(0.8f, 0.8f, 0.8f), 1f, ("_Grime", 0.25f), ("_Dust", 0.45f), ("_Tone", 0.06f), ("_OwnShade", 0f)), "Dis_P_" + n + "_Color.jpg", "Dis_P_" + n + "_Normal.jpg", "Hea_P_" + n + "_Mask.png");
            var d = Asset("Hea_D_Marks", "Shader Graphs/Decal"); d.SetTexture("Base_Map", T("Hea_Marks.png")); d.SetFloat("Normal_Blend", 0f);
            var puff = Asset("Hea_puff", "Universal Render Pipeline/Particles/Unlit"); puff.SetTexture("_BaseMap", T("Hea_Puff.png")); puff.SetColor("_BaseColor", new Color(0.32f, 0.31f, 0.29f, 1f)); Transparent(puff); puff.SetFloat("_Cull", 0f); Steam();
            // the plan and its pencil marks, held in the hand: they carry their own light so they can be read in the dark halls
            var plan = Lit("Hea_plan", new Color(0.92f, 0.91f, 0.88f), 0f, 0.12f, new Color(0.060f, 0.057f, 0.052f)); plan.SetTexture("_BaseMap", T("Hea_Carry.png")); plan.SetTexture("_EmissionMap", T("Hea_Carry.png")); plan.SetFloat("_Cull", 0f); plan.doubleSidedGI = true; Lit("Hea_pencil", C(0.035f, 0.034f, 0.038f), 0f, 0.3f); Lit("Hea_pencilr", C(0.32f, 0.018f, 0.015f), 0f, 0.3f);
        }
        

        // ------------------------------------------------------------------ imports
        static void MapImport(string path, int kind, bool alpha = false)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(path); if (!i) { Debug.LogWarning("[health] missing " + path); return; } var type = kind == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default; if (i.maxTextureSize == 4096 && i.anisoLevel == 8 && i.textureType == type && i.sRGBTexture == (kind == 0) && i.textureCompression == TextureImporterCompression.CompressedHQ && i.alphaIsTransparency == alpha) return;
            i.textureType = type; i.sRGBTexture = kind == 0; i.maxTextureSize = 4096; i.anisoLevel = 8; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Repeat; i.textureCompression = TextureImporterCompression.CompressedHQ; i.alphaIsTransparency = alpha; i.SaveAndReimport();
        }
        static void Imports()
        {
            foreach (var p in Directory.GetFiles(Tex).Select(q => q.Replace('\\', '/')).Where(q => q.EndsWith(".png") || q.EndsWith(".jpg"))) { string n = Path.GetFileNameWithoutExtension(p); if (n.StartsWith("Hea_Icon")) { var i = (TextureImporter)AssetImporter.GetAtPath(p); if (i.textureCompression != TextureImporterCompression.Uncompressed) { i.alphaIsTransparency = true; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.Uncompressed; i.wrapMode = TextureWrapMode.Clamp; i.SaveAndReimport(); } continue; } MapImport(p, n.EndsWith("_Normal") ? 1 : n.EndsWith("_Mask") ? 2 : 0, n == "Hea_Marks" || n == "Hea_Puff"); }
            foreach (var p in Directory.GetFiles(Snd, "*.wav").Select(q => q.Replace('\\', '/'))) { var a = (AudioImporter)AssetImporter.GetAtPath(p); var s = a.defaultSampleSettings; bool loops = p.Contains("Hum") || p.Contains("Vent") || p.Contains("Empty") || p.Contains("Dread") || p.Contains("Loop") || p.Contains("Tone"); bool mono = !(p.Contains("_Bed") || p.Contains("_Tone")); var type = loops ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (a.forceToMono == mono && s.loadType == type && s.quality == 0.85f) continue; a.forceToMono = mono; s.loadType = type; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.85f; a.defaultSampleSettings = s; a.SaveAndReimport(); }
        }
        static string ImportModels()
        {
            int remapped = 0; var missing = new HashSet<string>();
            foreach (var p in Directory.GetFiles(Models, "*.fbx").Select(q => q.Replace('\\', '/')))
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(p); bool dirty = false; if (i.importAnimation || i.importCameras || !i.isReadable || i.generateSecondaryUV || i.importTangents != ModelImporterTangents.CalculateMikk) { i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importBlendShapes = i.importVisibility = false; i.isReadable = true; i.generateSecondaryUV = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.useFileScale = true; dirty = true; }
                var map = i.GetExternalObjectMap(); var names = map.Keys.Where(k => k.type == typeof(Material)).Select(k => k.name).Concat(AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(m => m.name)).Distinct().ToList();
                foreach (var n in names) { var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + n.Split('.')[0] + ".mat"); if (!m) { missing.Add(n); continue; } var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n); if (map.TryGetValue(id, out var had) && had == m) continue; i.AddRemap(id, m); dirty = true; remapped++; }
                if (dirty) i.SaveAndReimport();
            }
            return $"{remapped} materials linked" + (missing.Count > 0 ? ", MISSING " + string.Join(", ", missing) : "");
        }
        static VolumeProfile Post()
        {
            const string path = Root + "Hea_Post.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            Tt Get<Tt>() where Tt : VolumeComponent { if (p.TryGet<Tt>(out var c)) return c; c = p.Add<Tt>(); c.name = typeof(Tt).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Get<Tonemapping>().mode.Override(TonemappingMode.Neutral); var a = Get<ColorAdjustments>(); a.postExposure.Override(0.50f); a.contrast.Override(18f); a.saturation.Override(-12f); var w = Get<WhiteBalance>(); w.temperature.Override(-3f); w.tint.Override(-4f);
            var b = Get<Bloom>(); b.threshold.Override(1.4f); b.intensity.Override(0.14f); b.clamp.Override(7f); b.scatter.Override(0.6f); b.highQualityFiltering.Override(true); var v = Get<Vignette>(); v.intensity.Override(0.26f); v.smoothness.Override(0.45f); var g = Get<FilmGrain>(); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.18f); g.response.Override(0.8f);
            foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return p;
        }
        public static string Setup()
        {
            if (!AssetDatabase.IsValidFolder(Root + "Materials")) AssetDatabase.CreateFolder("Assets/HealthOffice", "Materials"); AssetDatabase.Refresh(); int workers = AssetDatabase.DesiredWorkerCount; Imports(); Materials(); AssetDatabase.SaveAssets(); string s = ImportModels(); Post(); AssetDatabase.SaveAssets(); return "[health] setup: " + s;
        }
    }
}
