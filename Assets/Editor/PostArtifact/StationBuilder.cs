using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds the MEMORY STATION in its own scene (Assets/Scenes/Citadel/Memory_Station.unity) out of the models, maps and shader in
    /// Assets/PostArtifact/Station. It never opens, reads or writes the Threshold or the chase scene.
    ///   lock       x 54.6..61.5, z 270.6..277, 3.6 m high     corridor   x 26..54.6, z 272.8..277, 3.5 m
    ///   pump hall  x 22..44, z 279..297, 6.5 m, with a pit 1.7 m deep and a bridge over it
    ///   gallery    x 44.5..61, z 284.5..290.5, 4.6 m           door hall  x 61..75, z 283.5..291.5    door 380 at x 75, z 287.5
    ///   store      x 47..54, z 279.2..284                      transformers x 55.8..59.8, z 290.9..296   Room 380 x 75.6..102.4, z 277.6..297.4
    /// The numbers just below are the only thing the chase's builder reads from here.
    /// Order: Setup() (import settings, materials, renderer), Build() (scene), Bake() (light).
    /// </summary>
    public static partial class StationBuilder
    {
        public const string Root = "Assets/PostArtifact/Station", ScenePath = "Assets/Scenes/Citadel/Memory_Station.unity";
        const string Tex = Root + "/Textures/", Mats = Root + "/Materials/", Models = Root + "/Models/";
        const string Board = "Assets/Threshold/Textures/4K/Thr4K_BoardFormed_";   // read only: the maze's own board-formed concrete
        public const string RendererPath = Root + "/Station_Renderer.asset", PostPath = Root + "/Station_Post.asset", LightPath = Root + "/Station_Lighting.asset";
        const float P = 1.65f;

        // where the station meets the chase, and where the two checkpoints behind the steel door stand (indices 6 and 7: saves rely on them)
        public static readonly Vector3 SteelDoorAt = new Vector3(58f, 0f, 270.05f), LockSpawn = new Vector3(58f, 0f, 274.9f), Room380Spawn = new Vector3(78f, 0f, 287.5f);
        public const float LockYaw = 270f, Room380Yaw = 90f, StationEdgeZ = 269.5f;
        static readonly Bounds LockRoom = Box(54.6f, 61.5f, 0f, 5f, 271.35f, 277.2f), Room380 = Box(76f, 102.4f, 0f, 6f, 277.6f, 297.4f);
        static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return b; }

        static Transform world, group;
        static readonly Dictionary<string, GameObject> parts = new Dictionary<string, GameObject>();

        // ================================================================== materials
        static Texture2D T(string file) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(file.StartsWith("Assets/") ? file : Tex + file); if (!t) Debug.LogWarning("[station] missing " + file); return t; }
        static Material Asset(string name, string shader)
        {
            string p = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Shader.Find(shader);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s;
            EditorUtility.SetDirty(m); return m;
        }
        static Color C(float r, float g, float b) => new Color(r, g, b).gamma;   // the numbers below are linear reflectances, as in Blender
        static readonly string[] Kinds = { "CONCRETE", "FLOOR", "PAINT", "GALV", "BAKED" };

        static Material Surf(string name, int kind, Color tint, float smooth, params (string, float)[] f)
        {
            var m = Asset(name, "VANTH/Station Surface");
            m.SetFloat("_Kind", kind); for (int i = 0; i < 5; i++) if (i == kind) m.EnableKeyword("_KIND_" + Kinds[i]); else m.DisableKeyword("_KIND_" + Kinds[i]);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smooth", smooth);
            m.SetTexture("_WearMap", T("Sta_Wear.png")); m.SetTexture("_WearNormal", T("Sta_WearN.png")); m.SetTexture("_StreakMap", T("Sta_Streak.png")); m.SetTexture("_PeelNormal", T("Sta_PeelN.png"));
            m.SetFloat("_BakedSpec", 0.2f); foreach (var (k, v) in f) m.SetFloat(k, v);
            return m;
        }
        static void Maps(Material m, string stem, string cExt = ".jpg", string nExt = ".jpg")
        { m.SetTexture("_BaseMap", T(stem + "_Color" + cExt)); m.SetTexture("_NormalMap", T(stem + "_Normal" + nExt)); m.SetTexture("_MaskMap", T(stem + "_Mask.png")); }

        static Material Concrete(string name, float tint, float paintTop, Vector4 joint, bool board = false, float grime = 0.55f)
        {
            var m = Surf(name, 0, C(tint, tint, tint * 0.985f), 0.85f, ("_TileMeters", board ? 3f : 3.2f), ("_PaintTop", paintTop), ("_PaintGone", 0.25f), ("_Tone", 0.20f), ("_Grime", grime), ("_FloorDirt", 0.55f), ("_AntiTile", board ? 0f : 1f), ("_Sat", board ? 0.12f : 0.3f));
            m.SetFloat("_Pour", board ? 0f : 0.17f); m.SetFloat("_Tie", board || joint.x > 20f || name == "Sta_ceil" ? 0f : 0.013f); m.SetVector("_Joint", joint); m.SetColor("_WallPaint", C(0.225f, 0.295f, 0.285f)); Maps(m, board ? Board.TrimEnd('_') : "Sta_Wall"); return m;
        }
        static Material Paint(string name, Color c, float smooth, float chip, float rust, float edge, float grime = 0.5f, float dust = 0.4f, float low = 0.4f, float peel = 0.3f)
            => Surf(name, 2, c, smooth, ("_Chip", chip), ("_Rust", rust), ("_EdgeWear", edge), ("_Grime", grime), ("_Dust", dust), ("_FloorDirt", low), ("_Peel", peel), ("_Tone", 0.12f));
        static Material Zinc(string name, float tint, float smooth, float grime, float ring = 0f)
        { var m = Surf(name, 3, new Color(tint, tint, tint).gamma, smooth, ("_TileMeters", 1f), ("_Grime", grime), ("_Dust", 0.5f), ("_EdgeWear", 0.5f), ("_RingPitch", ring), ("_FloorDirt", 0f), ("_Tone", 0.14f), ("_Sat", 0.35f), ("_Metal", 0.4f)); Maps(m, "Sta_Galv", ".png", ".png"); return m; }
        static Material Lit(string name, Color c, float metal, float smooth, Color? glow = null)
        {
            var m = Asset(name, "Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); } else m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = glow.HasValue ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack; return m;   // light comes from the area lights, not twice
        }
        static readonly Color Tube = new Color(1f, 0.985f, 0.90f);

        const float WaterLine = -1.38f;      // the sump under the bridge: 32 cm of water
        static void Water()
        {
            foreach (var p in new[] { Tex + "Sta_Water.png", Tex + "Sta_Water_Film.png" })
            {
                var i = (TextureImporter)AssetImporter.GetAtPath(p); if (!i) { Debug.LogWarning("[station] missing " + p); continue; } if (!i.sRGBTexture && i.textureCompression == TextureImporterCompression.Uncompressed && i.anisoLevel == 8) continue;
                i.sRGBTexture = false; i.alphaIsTransparency = false; i.mipmapEnabled = true; i.anisoLevel = 8; i.wrapMode = TextureWrapMode.Repeat; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport();      // compressed, the mirror would show the blocks
            }
            var m = Asset("Sta_water", "VANTH/Station Water"); m.SetTexture("_Waves", T("Sta_Water.png")); m.SetTexture("_Film", T("Sta_Water_Film.png")); m.SetVector("_Basin", new Vector4(29.5f, 38.5f, 284f, 286.2f)); m.SetFloat("_Floor", -1.7f); m.renderQueue = -1;
            m.SetVector("_Take", new Vector4(2.9f, 2.25f, 2.65f, 0)); m.SetColor("_Murk", C(0.026f, 0.026f, 0.019f)); m.SetColor("_DustColor", C(0.10f, 0.092f, 0.072f)); m.SetFloat("_Net", 0.06f); m.SetFloat("_Slope", 0.0038f); m.SetFloat("_Gain", 2f);
        }

        static void Materials()
        {
            var f = Surf("Sta_floor", 1, C(0.62f, 0.62f, 0.61f), 1.15f, ("_TileMeters", 3f), ("_Tone", 0.22f), ("_Grime", 0.55f), ("_FloorDirt", 0f)); Maps(f, "Sta_Floor");
            f.SetColor("_ColA", C(0.080f, 0.158f, 0.140f)); f.SetColor("_ColB", C(0.225f, 0.044f, 0.030f)); f.SetColor("_ColC", C(0.42f, 0.42f, 0.37f));
            f.SetVector("_A0", new Vector4(38.7f, 74.4f, 286.55f, 288.45f)); f.SetVector("_C0", new Vector4(38.7f, 74.4f, 286.45f, 286.55f)); f.SetVector("_C1", new Vector4(38.7f, 74.4f, 288.45f, 288.55f));
            f.SetVector("_A1", new Vector4(26.2f, 28.5f, 279f, 288.45f)); f.SetVector("_C2", new Vector4(26.1f, 26.2f, 279f, 288.55f)); f.SetVector("_C3", new Vector4(28.5f, 28.6f, 279f, 286.5f)); f.SetVector("_W1", new Vector4(42.6f, 44.7f, 275.7f, 276.6f));
            f.SetVector("_B0", new Vector4(44.9f, 55.5f, 288.62f, 289.74f)); f.SetVector("_B1", new Vector4(44.9f, 50.7f, 284.5f, 285.45f)); f.SetVector("_W0", new Vector4(48.7f, 49.5f, 285.75f, 286.15f)); f.SetVector("_W2", new Vector4(33.6f, 34.5f, 292.6f, 293.0f)); f.SetVector("_D0", new Vector4(30.2f, 54.4f, 276.35f, 276.62f)); f.SetVector("_D1", new Vector4(34.2f, 35.2f, 292.5f, 293.3f));
            Concrete("Sta_wall", 0.88f, 1.35f, new Vector4(3.3f, 1.35f, 0.008f, -1.5f)); Concrete("Sta_wall2", 0.45f, 0f, new Vector4(3.3f, 1.35f, 0.008f, 0f));
            Concrete("Sta_ceil", 0.62f, 0f, new Vector4(3.3f, 1.5f, 0.006f, -1.5f), false, 0.3f); Concrete("Sta_pier", 0.74f, 0f, new Vector4(40f, 2.7f, 0.006f, 7f)); Concrete("Sta_board", 0.85f, 0f, new Vector4(60f, 60f, 0f, 30f), true, 0.45f);
            Concrete("Sta_pit", 0.40f, 0f, new Vector4(3f, 1.7f, 0.006f, -1.5f), false, 0.9f).SetVector("_Water", new Vector4(WaterLine, 286.3f, 0, 0)); Concrete("Sta_plain", 0.72f, 0f, new Vector4(2.68f, 1.35f, 0.008f, 0f), false, 0.4f); Concrete("Sta_coverc", 0.60f, 0f, new Vector4(40f, 40f, 0f, 7f), false, 0.7f);
            Paint("Sta_block", C(0.125f, 0.135f, 0.13f), 0.45f, 0f, 0f, 0f, 0.2f, 0.3f, 0.3f);   // the stand-ins for machines: plain grey on purpose
            Sheet("Sta_Mesh", 2.5f); Sheet("Sta_Grate", 10f); Water(); Asset("Sta_amber", "VANTH/Station Amber");
            Paint("Sta_beam", C(0.095f, 0.135f, 0.135f), 0.55f, 0.03f, 0.75f, 0.75f, 0.5f, 0.55f, 0.6f); Paint("Sta_frame", C(0.20f, 0.215f, 0.21f), 0.58f, 0.012f, 0.6f, 0.6f);
            Paint("Sta_white", C(0.50f, 0.51f, 0.48f), 0.6f, 0.004f, 0.3f, 0.25f, 0.2f, 0.6f, 0f); Paint("Sta_whitep", C(0.42f, 0.425f, 0.40f), 0.55f, 0.012f, 0.55f, 0.55f, 0.55f, 0.4f, 0.7f);
            Paint("Sta_panel", C(0.33f, 0.345f, 0.32f), 0.6f, 0.012f, 0.6f, 0.6f, 0.5f, 0.5f); Paint("Sta_panelB", C(0.12f, 0.165f, 0.205f), 0.58f, 0.014f, 0.6f, 0.6f, 0.5f, 0.5f); Paint("Sta_panelD", C(0.062f, 0.069f, 0.076f), 0.58f, 0.045f, 1f, 0.8f, 0.4f, 0.5f);
            Paint("Sta_conduit", C(0.36f, 0.030f, 0.020f), 0.62f, 0.008f, 0.3f, 0.4f, 0.25f, 0.45f, 0f, 0.15f); Paint("Sta_yellow", C(0.50f, 0.30f, 0.028f), 0.55f, 0.03f, 0.6f, 0.7f, 0.5f, 0.4f, 0.8f);
            Paint("Sta_mortar", C(0.30f, 0.285f, 0.255f), 0.12f, 0f, 0f, 0f, 0.5f, 0.3f, 0f, 0f);
            Paint("Sta_cable", Color.white, 0.50f, 0f, 0f, 0f, 0.15f, 0.55f, 0f, 0f).SetFloat("_Palette", 1f);
            Zinc("Sta_galv", 1.45f, 0.95f, 0.10f); Zinc("Sta_steel", 1.45f, 1.05f, 0.12f); Zinc("Sta_steelw", 0.85f, 0.85f, 0.35f); Zinc("Sta_duct", 1.25f, 0.9f, 0.25f, 0.11f); Zinc("Sta_ductp", 1.20f, 0.9f, 0.28f);
            // pipes: green and blue for water, red for what is turned by hand, bare rust for the line nobody looks after
            Paint("Sta_pgreen", C(0.105f, 0.215f, 0.180f), 0.60f, 0.012f, 0.8f, 0.6f, 0.55f, 0.6f, 0.4f); Paint("Sta_pblue", C(0.135f, 0.215f, 0.265f), 0.60f, 0.010f, 0.8f, 0.6f, 0.5f, 0.6f, 0.4f); Paint("Sta_pred", C(0.34f, 0.045f, 0.028f), 0.62f, 0.03f, 0.7f, 0.8f, 0.4f, 0.4f, 0f);
            Paint("Sta_rustp", C(0.135f, 0.078f, 0.050f), 0.30f, 0.22f, 1f, 1f, 0.7f, 0.5f, 0.6f, 0.6f);
            var pf = Surf("Sta_pitfloor", 1, C(0.40f, 0.40f, 0.385f), 1.05f, ("_TileMeters", 3f), ("_Tone", 0.28f), ("_Grime", 0.9f), ("_FloorDirt", 0f)); Maps(pf, "Sta_Floor");
            pf.SetVector("_W0", new Vector4(33.2f, 34.4f, 287.0f, 287.8f)); pf.SetVector("_W1", new Vector4(36.0f, 36.8f, 289.0f, 290.6f)); pf.SetVector("_W2", Vector4.zero); pf.SetVector("_Water", new Vector4(WaterLine, 286.3f, 0, 0)); pf.SetVector("_D0", new Vector4(29.6f, 38.4f, 286.4f, 288.4f)); pf.SetVector("_D1", new Vector4(32.4f, 38.4f, 288.4f, 290.9f));
            var s = Surf("Sta_sheet", 4, C(0.80f, 0.77f, 0.69f), 0.55f, ("_Grime", 0.6f), ("_Dust", 0.2f), ("_Tone", 0.15f)); s.SetTexture("_BaseMap", T("Sta_Labels.png")); s.SetTexture("_NormalMap", null); s.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            foreach (var n in new[] { "Sta_MCC", "Sta_Door" }) Maps(Surf(n, 4, Color.white, 1f, ("_Grime", 0.35f), ("_Dust", 0.35f), ("_Tone", 0.07f)), n, ".png", ".png");
            foreach (var n in Directory.GetFiles(Tex, "Sta_P_*_Color.jpg").Select(q => Path.GetFileName(q).Replace("_Color.jpg", ""))) Maps(Surf(n, 4, n.Contains("WetSign") ? C(0.62f, 0.60f, 0.55f) : C(0.9f, 0.9f, 0.9f), 1f, ("_Grime", 0.25f), ("_Dust", 0.3f), ("_Tone", 0.06f)), n);
            foreach (var (n, kind) in new[] { ("Sta_Tank_Color.jpg", 0), ("Sta_Tank_Normal.png", 1), ("Sta_Tank_Mask.png", 2) }) MapImport(Tex + n, kind);
            Maps(Surf("Sta_tank", 4, Color.white, 1f, ("_Grime", 0.22f), ("_Dust", 0.25f), ("_Tone", 0.05f)), "Sta_Tank", ".jpg", ".png");   // the two pressure tanks: worn steel, 1.7 mm a pixel
            Lit("Sta_void", C(0.004f, 0.004f, 0.004f), 0f, 0.1f); Lit("Sta_black", C(0.016f, 0.016f, 0.017f), 0f, 0.45f); Lit("Sta_brass", C(0.55f, 0.40f, 0.17f), 1f, 0.6f); Lit("Sta_handle", C(0.62f, 0.60f, 0.55f), 1f, 0.7f);
            Lit("Sta_lens_r", C(0.16f, 0.010f, 0.008f), 0f, 0.85f); Lit("Sta_lamp_on", C(0.02f, 0.25f, 0.06f), 0f, 0.8f, new Color(0.10f, 1.6f, 0.35f));
            Lit("Sta_tube", C(0.8f, 0.8f, 0.78f), 0f, 0.8f, Tube * 95f); Lit("Sta_bulb", C(0.8f, 0.8f, 0.78f), 0f, 0.8f, new Color(1f, 0.90f, 0.72f) * 60f); Lit("Sta_tubeoff", C(0.42f, 0.42f, 0.40f), 0f, 0.8f);
            // the glass over the extinguisher's gauge
            var g = Lit("Sta_P_Extinguisher2", new Color(0.8f, 0.82f, 0.82f, 0.10f), 0f, 0.92f); Transparent(g);
            PowerMaterials(); TelevisionMaterial();
            // stains and stencils, projected
            void Dec(string n, string c, string nor, float blend) { var d = Asset(n, "Shader Graphs/Decal"); d.SetTexture("Base_Map", T(c)); if (nor != null) d.SetTexture("Normal_Map", T(nor)); d.SetFloat("Normal_Blend", blend); }
            Dec("Sta_D_Crack", "Sta_Crack_Color.png", "Sta_Crack_Normal.png", 0.8f); Dec("Sta_D_LeakA", "Sta_Leak_A.png", null, 0f); Dec("Sta_D_LeakB", "Sta_Leak_B.png", null, 0f); Dec("Sta_D_LeakC", "Sta_Leak_C.png", null, 0f); Dec("Sta_D_Stencil", "Sta_Stencil.png", null, 0f);
        }

        /// Full size maps: kind 0 colour, 1 normal, 2 packed mask.
        static void MapImport(string path, int kind)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(path); if (!i) { Debug.LogWarning("[station] missing " + path); return; } var type = kind == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (i.maxTextureSize == 4096 && i.anisoLevel == 8 && i.textureType == type && i.sRGBTexture == (kind == 0) && i.textureCompression == TextureImporterCompression.CompressedHQ) return;
            i.textureType = type; i.sRGBTexture = kind == 0; i.maxTextureSize = 4096; i.anisoLevel = 8; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Repeat; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport();
        }

        /// A see-through sheet (steel mesh, grating). Its picture holds alpha; the small mips average it, so it never glitters.
        static void Sheet(string name, float tilesPerMeter)
        {
            string p = Tex + name + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(p);
            if (!i.alphaIsTransparency || i.anisoLevel != 8 || i.textureCompression != TextureImporterCompression.Uncompressed) { i.alphaIsTransparency = true; i.anisoLevel = 8; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Repeat; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport(); }   // compressed, the empty cells kept a faint pattern
            var m = Lit(name.Replace("Mesh", "mesh").Replace("Grate", "grate").Replace("Chain", "chain"), Color.white, 0.35f, 0.45f); m.SetTexture("_BaseMap", T(name + ".png")); m.SetTextureScale("_BaseMap", Vector2.one * tilesPerMeter); Transparent(m); m.SetFloat("_BlendModePreserveSpecular", 0f); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetFloat("_Cull", 0f); m.doubleSidedGI = true;   // no shine in the empty cells
        }
        static void Transparent(Material g) { g.SetFloat("_Surface", 1f); g.SetFloat("_Blend", 0f); g.SetFloat("_ZWrite", 0f); g.SetOverrideTag("RenderType", "Transparent"); g.SetInt("_SrcBlend", 5); g.SetInt("_DstBlend", 10); g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); g.renderQueue = 3000; }

        static string ImportModels()
        {
            int remapped = 0; var missing = new HashSet<string>();
            foreach (var p in Directory.GetFiles(Models, "*.fbx").Select(q => q.Replace('\\', '/')))
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(p); bool dirty = false;
                if (i.importAnimation || i.importCameras || i.isReadable || i.generateSecondaryUV)
                { i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importBlendShapes = i.importVisibility = false; i.isReadable = false; i.generateSecondaryUV = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.useFileScale = true; dirty = true; }
                var map = i.GetExternalObjectMap(); var names = map.Keys.Where(k => k.type == typeof(Material)).Select(k => k.name).Concat(AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(m => m.name)).Distinct().ToList();
                foreach (var n in names)
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + n.Split('.')[0] + ".mat"); if (!m) { missing.Add(n); continue; }
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n); if (map.TryGetValue(id, out var had) && had == m) continue; i.AddRemap(id, m); dirty = true; remapped++;
                }
                if (dirty) i.SaveAndReimport();
            }
            return $"{remapped} materials linked" + (missing.Count > 0 ? ", MISSING " + string.Join(", ", missing) : "");
        }

        /// A renderer of its own: the Threshold's, without its air pass, with projected stains.
        static string StationRenderer()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath)) return "renderer kept";
            if (!AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer_Threshold.asset", RendererPath)) return "renderer COPY FAILED";
            var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath); r.name = "Station_Renderer";
            foreach (var x in r.rendererFeatures.Where(q => q == null || q.name == "VanthThresholdAir").ToList()) { r.rendererFeatures.Remove(x); if (x) Object.DestroyImmediate(x, true); }
            var type = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.DecalRendererFeature"); var d = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type); d.name = "StationDecals"; d.hideFlags |= HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(d, r); r.rendererFeatures.Add(d);
            var so = new SerializedObject(d); so.FindProperty("m_Settings.technique").intValue = 1; so.FindProperty("m_Settings.maxDrawDistance").floatValue = 45f; so.ApplyModifiedPropertiesWithoutUndo();
            var rs = new SerializedObject(r); var map = rs.FindProperty("m_RendererFeatureMap"); map.arraySize = r.rendererFeatures.Count;
            for (int i = 0; i < r.rendererFeatures.Count; i++) { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(r.rendererFeatures[i], out _, out long id); map.GetArrayElementAtIndex(i).longValue = id; }
            rs.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(r); AssetDatabase.SaveAssets(); return "renderer made";
        }

        static VolumeProfile Post()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, PostPath); }
            Tt Get<Tt>() where Tt : VolumeComponent { if (p.TryGet<Tt>(out var c)) return c; c = p.Add<Tt>(); c.name = typeof(Tt).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            var t = Get<Tonemapping>(); t.mode.Override(TonemappingMode.Neutral);
            var a = Get<ColorAdjustments>(); a.postExposure.Override(0.35f); a.contrast.Override(15f); a.saturation.Override(-6f);
            var w = Get<WhiteBalance>(); w.temperature.Override(-3f); w.tint.Override(-4f);
            var b = Get<Bloom>(); b.threshold.Override(1.5f); b.intensity.Override(0.10f); b.clamp.Override(7f); b.scatter.Override(0.55f); b.highQualityFiltering.Override(true);
            var v = Get<Vignette>(); v.intensity.Override(0.2f); v.smoothness.Override(0.45f);
            var g = Get<FilmGrain>(); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.14f); g.response.Override(0.8f);
            foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return p;
        }

        public static string Setup()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");
            Materials(); AssetDatabase.SaveAssets(); string s = ImportModels(); s += ", " + StationRenderer(); Post(); AssetDatabase.SaveAssets(); return "[station] setup: " + s;
        }

        // ================================================================== placing
        enum Gi { Map, Probe, None }
        static void Group(string n) { group = new GameObject(n).transform; group.SetParent(world, false); }

        static GameObject Single(string part, Transform parent, Gi gi, float mapScale)
        {
            if (!parts.TryGetValue(part, out var src)) { Debug.LogError("[station] no part " + part); return new GameObject("MISSING_" + part); }
            var g = new GameObject(part); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; r.lightProbeUsage = gi == Gi.Map ? LightProbeUsage.Off : LightProbeUsage.BlendProbes;
            if (gi == Gi.None) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); else { GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic); r.receiveGI = gi == Gi.Map ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = mapScale; r.stitchLightmapSeams = true; }
            return g;
        }
        /// Puts a part (with its far version, if it has one) at a place. Yaw 0: its front looks towards -z.
        static GameObject Put(string part, float x, float y, float z, float yaw = 0f, Gi gi = Gi.Probe, float mapScale = 1f, float far = 0.085f)
        {
            GameObject g;
            if (parts.ContainsKey(part + "_LOD0"))
            {
                g = new GameObject(part); g.transform.SetParent(group, false); var a = Single(part + "_LOD0", g.transform, gi, mapScale); var b = Single(part + "_LOD1", g.transform, gi, mapScale * 0.5f);
                var l = g.AddComponent<LODGroup>(); l.fadeMode = LODFadeMode.CrossFade; l.animateCrossFading = true; l.SetLODs(new[] { new LOD(far, new Renderer[] { a.GetComponent<Renderer>() }), new LOD(0.0001f, new Renderer[] { b.GetComponent<Renderer>() }) }); l.RecalculateBounds();
            }
            else g = Single(part, group, gi, mapScale);
            g.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); return g;
        }
        static void Solid(string n, float x0, float x1, float y0, float y1, float z0, float z1)
        { var g = new GameObject("Solid_" + n); g.transform.SetParent(group, false); var b = g.AddComponent<BoxCollider>(); g.transform.position = new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); b.size = new Vector3(x1 - x0, y1 - y0, z1 - z0); }
        static void Area(string n, Vector3 at, Vector3 dir, Vector3 up, float w, float h, Color c, float power)
        { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(group, false); l.type = LightType.Rectangle; l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, up)); l.areaSize = new Vector2(w, h); l.color = c; l.intensity = power; l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.range = 25f; l.bounceIntensity = 1f; }
        static void Stain(string mat, Vector3 at, Vector3 dir, Vector3 up, float w, float h, float depth, Rect uv, float fade = 1f)
        { var d = new GameObject("Decal_" + mat).AddComponent<DecalProjector>(); d.transform.SetParent(group, false); d.transform.SetPositionAndRotation(at - dir * depth * 0.5f, Quaternion.LookRotation(dir, up)); d.material = AssetDatabase.LoadAssetAtPath<Material>(Mats + mat + ".mat"); d.size = new Vector3(w, h, depth * 1.6f); d.pivot = new Vector3(0, 0, depth * 0.5f); d.uvScale = uv.size; d.uvBias = uv.position; d.fadeFactor = fade; d.drawDistance = 45f; }
        static Rect Cell(float x, float y, float w, float h) => new Rect(x / 2048f, 1f - (y + h) / 2048f, w / 2048f, h / 2048f);
        static readonly Rect Full = new Rect(0, 0, 1, 1);
        static Rect Quarter(int i) => new Rect((i % 2) * 0.5f, (i / 2) * 0.5f, 0.5f, 0.5f);

        public static float LampPower = 85f, HallPower = 1.8f, CorrPower = 3.4f;

        [MenuItem("VANTH/Citadel/Build Memory Station (own scene)")]
        public static void Menu() => Debug.Log(Build());

        public static string Build()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != ScenePath) return $"[station] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Nothing was touched.";
            parts.Clear(); foreach (var p in Directory.GetFiles(Models, "*.fbx")) foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshRenderer>(true)) parts[r.GetComponent<MeshFilter>().sharedMesh.name] = r.gameObject;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); world = new GameObject("MemoryStation").transform;
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.009f; RenderSettings.fogColor = new Color(0.030f, 0.034f, 0.032f).gamma;
            Shell(); Rooms(); Services(); Equipment(); Doors(); Props(); Power(); HangTelevision(); MessengerAssets(); PlaceMessenger(); LoosenChairs(); Stains(); Lamps(); PowerLamps(); Probes(); Systems(); Wire();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = EditorBuildSettings.scenes.ToList(); if (!list.Exists(q => q.path == ScenePath)) { int at = list.FindIndex(q => q.path == PostArtifactSave.ScenePath); list.Insert(at < 0 ? list.Count : at + 1, new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            return $"[station] built {ScenePath}: {Object.FindObjectsByType<MeshRenderer>().Length} renderers";
        }

        static void Shell()
        {
            Group("Shell"); foreach (var n in new[] { "Floor", "Wall_Gallery_S", "Wall_Gallery_N", "Wall_Hall_S", "Wall_Hall_N", "Wall_380", "Wall_West", "Ceiling", "Gallery_Mouth", "Hall_Piers" }) Put(n, 0, 0, 0, 0, Gi.Map, n == "Ceiling" ? 0.6f : 1f);
            foreach (var x in new[] { 47.7f, 51f, 54.3f, 57.6f }) Put("Bay_Frame", x, 0, 284.5f, 0, Gi.Map, 0.8f, 0.12f);
            Solid("Floor", 44, 75.3f, -0.5f, 0, 283, 292); Solid("Ceiling", 44, 75.6f, 4.6f, 5, 283, 292);
            Solid("GalleryS_a", 44, 51.75f, 0, 4.6f, 284f, 284.5f); Solid("GalleryS_b", 53.65f, 61, 0, 4.6f, 284f, 284.5f); Solid("GalleryS_c", 51.75f, 53.65f, 2.3f, 4.6f, 284f, 284.5f);
            Solid("GalleryN_a", 44, 56, 0, 4.6f, 290.5f, 290.9f); Solid("GalleryN_b", 59.2f, 61, 0, 4.6f, 290.5f, 290.9f); Solid("GalleryN_c", 56, 59.2f, 3, 4.6f, 290.5f, 290.9f); Solid("Mesh", 56, 59.2f, 0, 3, 290.6f, 290.68f);
            Solid("HallS", 60.8f, 75, 0, 4.6f, 283, 283.5f); Solid("HallN", 60.8f, 75, 0, 4.6f, 291.5f, 292); Solid("End_a", 75, 75.6f, 0, 6f, 277.1f, 286.78f); Solid("End_b", 75, 75.6f, 0, 6f, 288.22f, 298); Solid("End_c", 75, 75.6f, 2.42f, 6f, 286.78f, 288.22f);
            foreach (var x in new[] { 47.7f, 51f, 54.3f, 57.6f }) { Solid("Col_S", x - .09f, x + .09f, 0, 4.2f, 284.5f, 284.68f); Solid("Col_N", x - .09f, x + .09f, 0, 4.2f, 290.32f, 290.5f); }
            foreach (var x in new[] { 61.9f, 67.7f, 73.4f }) { Solid("Pier_S", x - .32f, x + .32f, 0, 4.6f, 283.5f, 283.92f); Solid("Pier_N", x - .32f, x + .32f, 0, 4.6f, 291.08f, 291.5f); }
        }

        const float RailStop = 3f;      // the railings stop the player up to here: feet can never come to rest on a 1.1 m rail
        static SwingDoor storeDoor; static MechanicalDoor steelDoor;
        static void Rooms()
        {
            Group("Rooms");
            foreach (var (n, k) in new[] { ("Floor_South", 1f), ("Floor_Pump", 1f), ("Floor_Store", 0.7f), ("Floor_Bay", 0.5f), ("Floor_380", 0.8f), ("Lock_Walls", 1f), ("Lock_Ceiling", 0.6f), ("Corr_Walls", 1f), ("Corr_Ceiling", 0.6f), ("Corr_Beams", 0.8f), ("Corr_Drain", 0.3f),
                ("Pump_Walls", 0.7f), ("Pump_Ceiling", 0.4f), ("Pump_Frame", 0.6f), ("Pit_Walls", 0.9f), ("Pit_Edge", 0.5f), ("Mouth_Frame", 1f), ("Store_Walls", 0.7f), ("Store_Ceiling", 0.4f), ("Bay_Walls", 0.5f), ("Bay_Ceiling", 0.3f), ("R380_Walls", 0.7f), ("R380_Ceiling", 0.4f), ("R380_Frame", 0.6f),
                ("Steel_Guides", 0.8f), ("Block_Air1", 0.5f), ("Block_Air2", 0.5f) }) Put(n, 0, 0, 0, 0, Gi.Map, k);
            // the outer side of the door wall belongs to the chase's light: no baked light, no probes, just that scene's own ambient
            var outer = Put("Lock_Outer", 0, 0, 0, 0, Gi.None); outer.GetComponent<MeshRenderer>().lightProbeUsage = LightProbeUsage.Off;
            foreach (var n in new[] { "Tank_1", "Tank_2", "Pit_Bridge", "Pit_Rails", "Pit_Stair", "Pit_Ladder" }) Put(n, 0, 0, 0, 0, Gi.Probe, 1, n == "Pit_Rails" ? 0.55f : 0.16f); for (int i = 0; i < 9; i++) Put("Grating", 29.5f + i, 0, 287.5f);
            for (int i = 0; i < 49; i++) if (i != 28) Put("Drain_Cover", 30.25f + 0.5f * i, 0, 276.62f); Put("Corr_Conduit_S", 0, 0, 0); Put("Corr_Conduit_N", 0, 0, 0); Put("Mesh_Front", 0, 0, 0);
            foreach (var x in new[] { 32.7f, 35.1f, 37.5f }) { Put("Block_Pump", x, -1.7f, 289.2f); Solid("Pump", x - 0.36f, x + 0.36f, -1.7f, -0.6f, 288.25f, 290.15f); } foreach (var x in new[] { 56.95f, 58.65f }) Put("Block_Transformer", x, 0, 293.4f, 0, Gi.Map, 0.4f);
            var water = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(water.GetComponent<Collider>()); water.name = "Sump_Water"; water.transform.SetParent(group, false); water.transform.SetPositionAndRotation(new Vector3(34f, WaterLine, 285.1f), Quaternion.Euler(90f, 0f, 0f)); water.transform.localScale = new Vector3(9f, 2.2f, 1f);
            water.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Sta_water.mat"); water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var sw = water.AddComponent<StationWater>(); sw.basin = new Vector4(29.5f, 38.5f, 284f, 286.2f); sw.seenFrom = Box(22f, 51f, WaterLine, 7f, 278.6f, 297f);
            sw.posts = new[] { new Vector4(32.7f, 285.55f, 0.11f, 0), new Vector4(35.1f, 285.55f, 0.11f, 0), new Vector4(37.5f, 285.55f, 0.11f, 0), new Vector4(38.33f, 284.85f, 0.021f, 0), new Vector4(38.33f, 285.35f, 0.021f, 0) };
            sw.drips = new[] { new Vector4(30.2f, 284.19f, 0.8f, 2.6f), new Vector4(35.1f, 285.36f, 3.5f, 9f) };      // the drain's outlet, and a cold pipe that sweats

            // ---- the steel door
            var door = new GameObject("SteelDoor"); door.transform.SetParent(group, false); door.transform.position = SteelDoorAt; var slab = Put("Steel_Slab", SteelDoorAt.x, 0, SteelDoorAt.z, 0, Gi.None); slab.transform.SetParent(door.transform, true); slab.GetComponent<MeshRenderer>().lightProbeUsage = LightProbeUsage.BlendProbes; GameObjectUtility.SetStaticEditorFlags(slab, 0);
            var sc = slab.AddComponent<BoxCollider>(); sc.center = new Vector3(0, 1.68f, 0); sc.size = new Vector3(4.1f, 3.36f, 0.2f); steelDoor = door.AddComponent<MechanicalDoor>(); steelDoor.slab = slab.transform; steelDoor.lift = 3.27f;

            // ---- what stops the player. Lock and corridor
            Solid("SouthFloor", 25.5f, 62, -0.5f, 0, StationEdgeZ, 279); Solid("Lock_E", 61.5f, 62, 0, 4, 269.5f, 279); Solid("Lock_W", 54.1f, 54.6f, 0, 3.6f, 270.1f, 272.8f); Solid("Lock_Top", 54.1f, 62, 3.6f, 4, 270.6f, 279);
            Solid("Door_W", 54, 56, 0, 6.6f, StationEdgeZ, 270.6f); Solid("Door_E", 60, 62, 0, 6.6f, StationEdgeZ, 270.6f); Solid("Door_Top", 56, 60, 3.3f, 6.6f, StationEdgeZ, 270.6f);
            Solid("Corr_S", 25.5f, 54.6f, 0, 3.5f, 272.3f, 272.8f); Solid("Corr_W", 25.5f, 26, 0, 3.5f, 272.3f, 279); Solid("Corr_N", 30.2f, 62, 0, 6.5f, 277, 279); Solid("Corr_Top", 25.5f, 54.6f, 3.5f, 4, 272.3f, 278.5f); for (int x = 27; x < 55; x += 3) Solid("Pilaster", x - 0.16f, x + 0.16f, 0, 3.24f, 272.8f, 272.92f);
            Solid("Pass_a", 21.5f, 26.6f, 0, 6.5f, 278.5f, 279); Solid("Pass_b", 29.9f, 30.2f, 0, 6.5f, 278.5f, 279); Solid("Pass_c", 26.6f, 29.9f, 3, 6.5f, 278.5f, 279);
            // pump hall: a floor thick enough to be the walls of the pit
            Solid("PumpFloor_W", 21.5f, 29.5f, -2.2f, 0, 279, 297.5f); Solid("PumpFloor_E", 38.5f, 44, -2.2f, 0, 279, 297.5f); Solid("PumpFloor_S", 29.5f, 38.5f, -2.2f, 0, 279, 284); Solid("PumpFloor_N", 29.5f, 38.5f, -2.2f, 0, 291, 297.5f); Solid("PitFloor", 29.5f, 38.5f, -2.2f, -1.7f, 284, 291);
            Solid("SumpWall", 29.5f, 38.5f, -1.7f, -1.05f, 286.2f, 286.4f); Solid("Bridge", 29.5f, 38.5f, -0.22f, 0, 286.8f, 288.2f); Solid("Pump_W", 21.5f, 22, 0, 6.5f, 278.5f, 297.5f); Solid("Pump_N", 21.5f, 44.5f, 0, 6.5f, 297, 297.5f); Solid("Pump_Top", 21.5f, 44.5f, 6.5f, 7, 278.5f, 297.5f);
            Solid("Pump_Ea", 44, 44.5f, 0, 6.5f, 279, 284.9f); Solid("Pump_Eb", 44, 44.5f, 0, 6.5f, 290.1f, 297.5f); Solid("Pump_Ec", 44, 44.5f, 2.8f, 6.5f, 284.9f, 290.1f); foreach (var x in new[] { 25.2f, 30.6f, 36f, 41.4f }) { Solid("Pier", x - 0.3f, x + 0.3f, 0, 5.75f, 279, 279.35f); Solid("Pier", x - 0.3f, x + 0.3f, 0, 5.75f, 296.65f, 297); }
            foreach (var (x0, x1, z0, z1) in new[] { (29.36f, 29.42f, 283.86f, 286.78f), (29.36f, 29.42f, 288.22f, 289.93f), (38.58f, 38.64f, 283.86f, 284.70f), (38.58f, 38.64f, 285.50f, 286.78f), (38.58f, 38.64f, 288.22f, 291.14f), (29.36f, 38.64f, 283.86f, 283.92f), (29.36f, 38.64f, 291.08f, 291.14f), (29.36f, 38.64f, 286.72f, 286.78f), (29.36f, 38.64f, 288.22f, 288.28f) }) Solid("Rail", x0, x1, 0, RailStop, z0, z1);
            var ramp = new GameObject("Solid_Stair").AddComponent<BoxCollider>(); ramp.transform.SetParent(group, false); Vector3 a = new Vector3(29.5f, 0, 290.47f), b = new Vector3(31.7f, -1.7f, 290.47f), d = (b - a).normalized, up = Vector3.Cross(d, Vector3.back).normalized; if (up.y < 0) up = -up;   // the steps are walked as a slope along their noses
            ramp.transform.SetPositionAndRotation((a + b) / 2 - up * 0.1f, Quaternion.LookRotation(d, up)); ramp.size = new Vector3(0.9f, 0.2f, Vector3.Distance(a, b));
            foreach (var g in new[] { group.Find("Solid_Bridge").gameObject, ramp.gameObject }) { var a2 = g.AddComponent<SurfaceAcoustics>(); a2.hollow = true; a2.loudness = 1.4f; }   // thin steel underfoot
            foreach (var (cx, l) in new[] { (27.3f, 4.6f), (35.4f, 5.4f) }) Solid("Tank", cx - l / 2, cx + l / 2, 0, 2.84f, 293.43f, 295.67f); Solid("Air1", 31, 43.2f, 0, 2.55f, 279.35f, 281.3f); Solid("Air2", 22, 23.3f, 0, 2.2f, 289.5f, 296);
            void Rung(string n, Vector3 focus, float stand, params Vector3[] path) { var g = new GameObject(n); g.transform.SetParent(group, false); g.transform.position = focus; var l = g.AddComponent<Ladder>(); l.path = path; l.floor = stand; l.reach = 2.2f; }
            Vector3 foot = new Vector3(37.85f, -1.7f, 285.1f), top = new Vector3(39.15f, 0, 285.1f); Rung("Ladder_Up", new Vector3(38.45f, -0.15f, 285.1f), -1.7f, new Vector3(37.93f, -1.7f, 285.1f), new Vector3(37.93f, 0.05f, 285.1f), top); Rung("Ladder_Down", new Vector3(38.55f, 1.20f, 285.1f), 0f, new Vector3(37.93f, 0.05f, 285.1f), new Vector3(37.93f, -1.7f, 285.1f), foot);
            // store and Room 380
            Solid("StoreFloor", 46.5f, 54.5f, -0.5f, 0, 278.9f, 283); Solid("Store_W", 46.5f, 47, 0, 3, 278.9f, 284.2f); Solid("Store_E", 54, 54.5f, 0, 3, 278.9f, 284.2f); Solid("Store_S", 46.5f, 54.5f, 0, 3, 278.9f, 279.2f); Solid("Store_Top", 46.5f, 54.5f, 3, 3.4f, 278.9f, 284);
            Solid("Floor380", 75.3f, 103, -0.5f, 0, 277, 298); Solid("E380", 102.4f, 103, 0, 6, 277, 286.15f); Solid("E380", 102.4f, 103, 2.64f, 6, 286.15f, 288.85f); Solid("E380", 102.4f, 103, 0, 6, 288.85f, 291.6f); Solid("E380", 102.4f, 103, 0, 6, 295f, 298); Solid("S380", 75, 103, 0, 6, 277, 277.6f); Solid("N380", 75, 103, 0, 6, 297.4f, 298); Solid("Top380", 75, 103, 6, 6.5f, 277, 298); foreach (var x in new[] { 80.96f, 86.32f, 91.68f, 97.04f }) { Solid("Pier380", x - 0.32f, x + 0.32f, 0, 5.4f, 277.6f, 278); Solid("Pier380", x - 0.32f, x + 0.32f, 0, 5.4f, 297, 297.4f); }
        }

        // the runs that station_services.py laid out: pieces, colliders, and the thick runs that light probes must stay out of
        static readonly List<(Vector3 a, Vector3 b, float r)> runs = new List<(Vector3, Vector3, float)>();
        /// Trays, conduits and small ducts take one light value per piece. Left to the nearest probes, neighbours jumped from dark to bright. So a
        /// row of probes follows just under each run, one at every joint, and each piece takes its light from between its own two.
        static readonly List<Vector3> under = new();
        static void Follow(GameObject g, float y)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; bool alongX = b.size.x >= b.size.z; var d = alongX ? new Vector3(b.extents.x - 0.03f, 0, 0) : new Vector3(0, 0, b.extents.z - 0.03f);
            var c = new Vector3(b.center.x, y, b.center.z); if (g.name.StartsWith("Hall_Conduits")) c.z = 283.564f; var a = new GameObject("LightFrom").transform; a.SetParent(g.transform, false); a.position = c; foreach (var r in rs) r.probeAnchor = a;
            foreach (var e in new[] { c - d, c + d }) if (!under.Exists(u => (u - e).sqrMagnitude < 0.09f)) under.Add(e);
        }

        static void Laid()
        {
            runs.Clear(); under.Clear(); int n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; Group("Pipework");
            foreach (var line in File.ReadAllLines("ArtSource/Blender/PostArtifact/station_runs.txt"))
            {
                var w = line.Split(' '); if (w[0] == "#") continue; float F(int i) => float.Parse(w[i], inv);
                if (w[0] == "P") { var g = Put(w[1], F(2), F(3), F(4), F(5), w[6] == "M" ? Gi.Map : Gi.Probe, F(8), F(7)); if (w[1].StartsWith("TrayX_")) Follow(g, F(3) - 0.22f); else if (w[1].StartsWith("Hall_Conduits")) Follow(g, 2.86f); else if (w[1].StartsWith("TrayBend_")) Follow(g, g.GetComponentInChildren<Renderer>().bounds.min.y - 0.18f); } else if (w[0] == "S") Solid("Run" + n++, F(1), F(2), F(3), F(4), F(5), F(6)); else if (w[0] == "C") runs.Add((new Vector3(F(1), F(2), F(3)), new Vector3(F(4), F(5), F(6)), F(7)));
            }
        }
        static bool InsideRun(Vector3 p) { foreach (var (a, b, r) in runs) { var d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-6f)); if ((a + d * t - p).magnitude < r + 0.05f) return true; } return false; }

        static void Services()
        {
            Laid(); Group("Services");
            for (int k = 0; k < 19; k++)
            {
                bool last = k == 18; string End(string n) => last ? n + "_End" : n;      // these stop inside the wall; full pieces came out on the other side, in Room 380
                float x = 44.5f + P * k; string v = k % 2 == 0 ? "_a" : "_b"; string w = (k / 2) % 2 == 0 ? "_a" : "_b";
                Follow(Put(last ? "Tray_R_End" : "Tray_R" + v, x, 3.12f, 288.75f), 2.9f); Follow(Put(last ? "Tray_L_End" : "Tray_L" + w, x, 3.12f, 286.35f), 2.9f); Follow(Put(last ? "Tray_M_End" : "Tray_M" + v, x, 3.72f, 287.55f), 3.5f); Follow(Put(End("Duct_40"), x, 3.72f, 285.22f, 0, Gi.Probe, 1, 0.12f), 3.17f); Follow(Put(End("Duct_31"), x, 3.78f, 289.80f, 0, Gi.Probe, 1, 0.10f), 3.32f);
            }
            Put("Conduit_Risers", 45.45f, 2.0f, 284.5f, 0, Gi.Probe, 1, 0.12f); for (int k = 0; k < 17; k++) Follow(Put(k == 16 ? "Conduits_End" : "Conduits", 47.65f + P * k, 3.0335f, 285.55f), 2.8f);
            foreach (var (x, yaw) in new[] { (44.5f, -90f), (75f, 90f) })
            {
                Put("Seal_Tray", x, 3.20f, 288.75f, yaw); Put("Seal_Tray", x, 3.20f, 286.35f, yaw); Put("Seal_Tray_M", x, 3.80f, 287.55f, yaw); Put("Seal_Duct_40", x, 3.72f, 285.22f, yaw); Put("Seal_Duct_31", x, 3.78f, 289.80f, yaw);
            }
            Put("Seal_Cond", 75f, 3.05f, 285.758f, 90f);
            Put("Duct_Grille", 50.3f, 3.72f, 285.22f + 0.399f, 180f); Put("Duct_Grille", 56.9f, 3.72f, 285.22f + 0.399f, 180f);
        }

        static void Equipment()
        {
            Group("Switchgear"); const float X = 45.4f, W = 0.602f, Z = 289.70f; string row = "ABCACBADBCACBACB";
            for (int i = 0; i < 16; i++) { float x = X + W * i; Put("MCC_" + row[i], x, 0, Z, 0, Gi.Map, 1.1f, 0.10f); Put("MCC_Duct", x, 0, Z, 0, Gi.Map, 0.6f, 0.05f); }
            Put("MCC_End", X, 0, Z, 0, Gi.Map); Put("MCC_End_R", X + W * 16, 0, Z, 0, Gi.Map);
            for (int i = 1; i < 16; i += 2) Put(i % 4 == 1 ? "Drop_a" : "Drop_b", X + W * i + 0.301f, 3.12f, 288.935f, 0, Gi.Probe, 1, 0.12f);
            Solid("Switchgear", X - 0.02f, X + W * 16 + 0.02f, 0, 2.42f, Z - 0.02f, 290.5f);
            Group("WallPanels");
            Put("Panel_B", 45.10f, 0.39f, 284.5f, 0, Gi.Map, 1.2f); Put("Panel_A", 46.58f, 0.74f, 284.5f, 0, Gi.Map, 1.2f); Put("Panel_D", 47.98f, 1.19f, 284.5f, 0, Gi.Map, 1.2f); Put("Panel_C", 48.68f, 0.99f, 284.5f, 0, Gi.Map, 1.2f); Put("Panel_E", 49.50f, 0.59f, 284.5f, 0, Gi.Map, 1.2f);
            Put("Panel_Feed_3", 47.03f, 1.95f, 284.5f); Put("Panel_Feed_2", 48.26f, 1.95f, 284.5f); Put("Panel_Feed_2", 48.99f, 1.95f, 284.5f); Put("Panel_Feed_3", 50.0f, 1.95f, 284.5f);
            Solid("Panels", 45.10f, 47.48f, 0.39f, 2.0f, 284.5f, 284.84f); Solid("Panels", 47.98f, 50.50f, 0.59f, 1.95f, 284.5f, 284.79f);
            Put("Store_Frame", 51.75f, 0, 284.5f, 0, Gi.Map, 1f); var store = new GameObject("StoreDoor"); store.transform.SetParent(group, false); store.transform.position = new Vector3(52.7f, 1.2f, 284.45f); var sd = store.AddComponent<SwingDoor>(); sd.reach = 2.4f; storeDoor = sd;
            var leaves = new List<Transform>();
            for (int i = 0; i < 2; i++)     // leaf 0 hangs on the east jamb, leaf 1 on the west one; both swing into the store
            {
                var l = Put("Store_Leaf_" + i, i == 0 ? 53.577f : 51.823f, 0, 284.426f, 0, Gi.None); l.transform.SetParent(store.transform, true); GameObjectUtility.SetStaticEditorFlags(l, 0); var c = l.AddComponent<BoxCollider>(); c.center = new Vector3(i == 0 ? -0.437f : 0.437f, 1.12f, 0.022f); c.size = new Vector3(0.872f, 2.21f, 0.044f); leaves.Add(l.transform);
            }
            sd.leaves = leaves.ToArray(); sd.angles = new[] { -96f, 96f };
        }

        /// The wet floor sign: a light folding board. Its body is the two leaning panels and the grip on top; what may push it is in StationPlayer.
        static Rigidbody sign;
        static void Loose(GameObject g)
        {
            GameObjectUtility.SetStaticEditorFlags(g, 0); g.layer = StationPlayer.LooseLayer;
            const string path = Mats + "Sta_Plastic.physicMaterial"; var slip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path); if (!slip) { slip = new PhysicsMaterial("Sta_Plastic"); AssetDatabase.CreateAsset(slip, path); }
            slip.staticFriction = 0.5f; slip.dynamicFriction = 0.42f; slip.bounciness = 0.08f; slip.bounceCombine = PhysicsMaterialCombine.Minimum; EditorUtility.SetDirty(slip);
            void Part(string n, Vector3 a, Vector3 b, float wide, float thick)
            {
                var o = new GameObject(n) { layer = StationPlayer.LooseLayer }; o.transform.SetParent(g.transform, false); o.transform.localPosition = (a + b) / 2; o.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                var c = o.AddComponent<BoxCollider>(); c.size = new Vector3(wide, Vector3.Distance(a, b), thick); c.sharedMaterial = slip;
            }
            Part("Panel_A", new Vector3(0, 0.002f, 0.171f), new Vector3(0, 0.585f, 0.022f), 0.30f, 0.016f); Part("Panel_B", new Vector3(0, 0.002f, -0.171f), new Vector3(0, 0.585f, -0.022f), 0.30f, 0.016f); Part("Grip", new Vector3(0, 0.57f, 0), new Vector3(0, 0.63f, 0), 0.25f, 0.05f);
            sign = g.AddComponent<Rigidbody>(); sign.mass = 0.9f; sign.linearDamping = 0.1f; sign.angularDamping = 0.35f; sign.interpolation = RigidbodyInterpolation.Interpolate; sign.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        static NumberedDoor[] doors;
        static void Doors()
        {
            Group("Doors"); var list = new List<NumberedDoor>();
            foreach (var (n, x, z, yaw) in new[] { (378, 64.8f, 291.5f, 0f), (379, 70.6f, 291.5f, 0f), (380, 75f, 287.5f, 90f), (381, 70.6f, 283.5f, 180f), (382, 64.8f, 283.5f, 180f) })
            {
                var d = new GameObject("Door_" + n).transform; d.SetParent(group, false); d.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); bool open = n == 380; var keep = group; group = d;
                GameObject Local(string part, Vector3 at, Gi gi) { var g = Put(part, 0, 0, 0, 0, gi); g.transform.SetParent(d, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.identity; return g; }
                { var fr = Local("Door_Frame", Vector3.zero, Gi.Map); fr.GetComponent<MeshRenderer>().scaleInLightmap = open ? 3f : 1.6f; } Local("Plate_Top_" + n, Vector3.zero, Gi.Probe); Local(open ? "Bulkhead_On" : "Bulkhead_Off", new Vector3(0, 2.80f, 0), Gi.None); Local(open ? "DoorBox_On" : "DoorBox_Off", new Vector3(1.15f, 1.15f, 0), Gi.None);
                var pivot = new GameObject("Leaf").transform; pivot.SetParent(d, false); pivot.localPosition = new Vector3(-0.56f, 0, -0.075f);
                foreach (var q in new[] { "Door_Leaf", "Plate_Leaf_" + n }) { var g = Single(q, pivot, Gi.None, 1f); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
                var col = pivot.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0.56f, 1.13f, 0.04f); col.size = new Vector3(1.11f, 2.24f, 0.07f);
                var focus = new GameObject("Focus").transform; focus.SetParent(d, false); focus.localPosition = new Vector3(0.2f, 1.25f, -0.15f);
                var nd = d.gameObject.AddComponent<NumberedDoor>(); nd.number = n; nd.accessible = open; nd.leaf = pivot; nd.focus = focus; nd.reach = 2.6f; nd.openAngle = 100f; list.Add(nd); group = keep;
            }
            foreach (var z in new[] { 286.30f, 288.70f }) { Put("Bollard", 73.55f, 0, z); Solid("Bollard", 73.49f, 73.61f, 0, 1, z - 0.06f, z + 0.06f); }
            doors = list.ToArray();
        }

        static void Props()
        {
            Group("Props");
            GameObject Prop(string n, float x, float y, float z, float yaw, bool solid = true) { var g = Put("Prop_" + n, x, y, z, yaw); if (solid) { var b = g.AddComponent<BoxCollider>(); var m = g.GetComponent<MeshFilter>().sharedMesh.bounds; b.center = m.center; b.size = m.size; } return g; }
            Prop("Extinguisher", 50.98f, 0, 284.92f, 184f, false); Put("Sign_Fire", 51.0f + 0.25f, 1.75f, 284.5f, 0f);
            Prop("Cart", 55.75f, 0, 285.28f, 92f); Prop("Toolbox", 55.55f, 0.995f, 285.30f, 20f, false); Prop("UtilityBox1", 58.75f, 0, 284.78f, 180f); Prop("UtilityBox2", 59.75f, 0, 284.78f, 180f); Prop("CardBox", 57.05f, 0, 284.92f, 12f);
            Loose(Prop("WetSign", 49.95f, 0, 286.02f, 62f, false)); Prop("Broom", 53.95f, 0, 284.72f, 0f, false); Prop("Rack", 74.55f, 0, 284.75f, 90f); Prop("Stool", 72.2f, 0, 284.4f, 30f); Prop("Camera", 74.93f, 2.55f, 289.35f, 90f, false);
        }

        static void Stains()
        {
            Group("Stains"); Vector3 S = Vector3.back, N = Vector3.forward, E = Vector3.right, D = Vector3.down, U = Vector3.up;
            Stain("Sta_D_Stencil", new Vector3(47.6f, 0, 289.15f), D, N, 1.00f, 0.75f, 0.1f, Cell(1204, 1160, 400, 300)); Stain("Sta_D_Stencil", new Vector3(53.0f, 0, 289.15f), D, N, 1.00f, 0.75f, 0.1f, Cell(1204, 1160, 400, 300));
            Stain("Sta_D_Stencil", new Vector3(75f, 3.0f, 289.9f), E, U, 1.25f, 0.82f, 0.1f, Cell(736, 1160, 460, 300), 0.8f);
            Stain("Sta_D_LeakA", new Vector3(49.3f, 3.35f, 284.5f), S, U, 1.2f, 2.4f, 0.12f, Full); Stain("Sta_D_LeakC", new Vector3(56.6f, 3.3f, 284.5f), S, U, 1.1f, 2.2f, 0.12f, Full); Stain("Sta_D_LeakB", new Vector3(46.3f, 3.5f, 290.5f), N, U, 1.1f, 2.2f, 0.12f, Full); Stain("Sta_D_LeakA", new Vector3(52.8f, 3.5f, 290.5f), N, U, 1.0f, 2.0f, 0.12f, Full, 0.8f);
            Stain("Sta_D_LeakB", new Vector3(63.0f, 3.4f, 291.5f), N, U, 1.0f, 2.0f, 0.12f, Full); Stain("Sta_D_LeakC", new Vector3(75f, 3.6f, 284.6f), E, U, 1.2f, 2.0f, 0.12f, Full, 0.9f);
            Stain("Sta_D_Crack", new Vector3(55.6f, 2.7f, 284.5f), S, U, 1.6f, 1.6f, 0.12f, Quarter(0)); Stain("Sta_D_Crack", new Vector3(48.6f, 2.7f, 284.5f), S, U, 1.5f, 1.5f, 0.12f, Quarter(1)); Stain("Sta_D_Crack", new Vector3(49.6f, 3.5f, 290.5f), N, U, 1.6f, 1.6f, 0.12f, Quarter(2)); Stain("Sta_D_Crack", new Vector3(59.9f, 2.6f, 290.5f), N, U, 1.7f, 1.7f, 0.12f, Quarter(3));
            Stain("Sta_D_Crack", new Vector3(49.1f, 4.6f, 286.9f), U, N, 1.8f, 1.8f, 0.12f, Quarter(3)); Stain("Sta_D_Crack", new Vector3(64.7f, 4.6f, 287.6f), U, N, 2.0f, 2.0f, 0.12f, Quarter(0)); Stain("Sta_D_Crack", new Vector3(67.0f, 0, 285.2f), D, N, 1.8f, 1.8f, 0.1f, Quarter(1)); Stain("Sta_D_Crack", new Vector3(58.6f, 0, 289.2f), D, N, 1.8f, 1.8f, 0.1f, Quarter(2));
            // the other rooms. Run-off starts where something goes through the wall, or at a crack
            var W = Vector3.left; void Leak(char k, Vector3 at, Vector3 dir, float w, float h, float fade = 1f) => Stain("Sta_D_Leak" + k, at, dir, U, w, h, 0.12f, Full, fade); void Crack(int k, Vector3 at, Vector3 dir, float w) => Stain("Sta_D_Crack", at, dir, Mathf.Abs(dir.y) > 0.5f ? N : U, w, w, 0.12f, Quarter(k));
            Leak('A', new Vector3(44.5f, 0.62f, 277f), N, 0.75f, 1.2f); Leak('C', new Vector3(31f, 1.45f, 277f), N, 0.7f, 1.7f); Leak('B', new Vector3(37.8f, 2.2f, 277f), N, 0.95f, 2.4f, 0.8f); Leak('B', new Vector3(33.4f, 2.3f, 272.8f), S, 1.0f, 2.2f); Leak('A', new Vector3(46.7f, 2.4f, 272.8f), S, 1.1f, 2.1f, 0.9f); Leak('C', new Vector3(40.7f, 2.4f, 272.8f), S, 0.9f, 2.0f, 0.8f); Leak('C', new Vector3(26f, 2.0f, 275.1f), W, 1.2f, 2.6f);
            Crack(0, new Vector3(37.4f, 1.6f, 272.8f), S, 1.7f); Crack(1, new Vector3(49.7f, 1.9f, 272.8f), S, 1.6f); Crack(2, new Vector3(41.2f, 3.5f, 274.4f), U, 2.0f); Crack(3, new Vector3(49.4f, 0, 274.2f), D, 1.9f); Crack(0, new Vector3(34.6f, 0, 274.7f), D, 1.8f); Crack(1, new Vector3(40.6f, 0, 275.4f), D, 1.7f);
            Leak('B', new Vector3(61.5f, 2.3f, 272.6f), E, 1.2f, 2.4f); Leak('A', new Vector3(57.4f, 2.4f, 277f), N, 1.1f, 2.2f, 0.8f); Crack(2, new Vector3(54.6f, 2.2f, 271.8f), W, 1.6f); Crack(3, new Vector3(59.2f, 0, 274.6f), D, 1.9f);
            Leak('A', new Vector3(42.6f, 1.55f, 297f), N, 1.0f, 2.4f); Leak('C', new Vector3(43.4f, 2.3f, 297f), N, 0.9f, 2.4f, 0.9f); Leak('B', new Vector3(22f, 2.3f, 291.9f), W, 1.0f, 2.4f); Leak('C', new Vector3(24.1f, 3.9f, 279f), S, 1.6f, 3.6f); Leak('B', new Vector3(33.1f, 4.4f, 297f), N, 1.8f, 3.6f); Leak('A', new Vector3(28.2f, 4.6f, 297f), N, 1.6f, 3.2f, 0.8f); Leak('B', new Vector3(44f, 4.6f, 293.6f), E, 1.6f, 3.4f); Leak('A', new Vector3(22f, 4.6f, 285.2f), W, 1.7f, 3.2f, 0.9f); Leak('C', new Vector3(38.7f, 4.6f, 279f), S, 1.7f, 3.2f, 0.8f); Leak('A', new Vector3(44f, 4.9f, 281.4f), E, 1.5f, 2.8f, 0.8f);
            Crack(0, new Vector3(22f, 2.4f, 287.4f), W, 2.3f); Crack(1, new Vector3(38.7f, 4.1f, 297f), N, 2.3f); Crack(2, new Vector3(27.9f, 4.2f, 279f), S, 2.2f); Crack(2, new Vector3(41.1f, 0, 288.0f), D, 2.2f); Crack(3, new Vector3(27.4f, 0, 290.9f), D, 2.1f); Crack(0, new Vector3(35.4f, 0, 282.7f), D, 2.0f); Crack(1, new Vector3(44f, 1.6f, 291.6f), E, 1.6f);
            Leak('C', new Vector3(30.2f, -1.38f, 284f), S, 0.45f, 0.60f); Leak('A', new Vector3(34.6f, -0.85f, 284f), S, 1.3f, 1.6f); Leak('B', new Vector3(36.1f, -0.85f, 291f), N, 1.2f, 1.6f); Leak('C', new Vector3(29.5f, -0.85f, 287.5f), W, 1.2f, 1.6f); Leak('A', new Vector3(38.5f, -0.85f, 289.2f), E, 1.2f, 1.6f);
            Leak('A', new Vector3(47f, 1.8f, 281.3f), W, 1.0f, 2.2f, 0.8f); Crack(0, new Vector3(54f, 1.6f, 281.9f), E, 1.5f); Leak('B', new Vector3(55.8f, 2.4f, 293f), W, 1.0f, 2.2f, 0.8f); Crack(3, new Vector3(59.8f, 2.2f, 294.2f), E, 1.6f);
            Stain("Sta_D_Stencil", new Vector3(52.6f, 1.95f, 272.8f), S, U, 1.10f, 0.72f, 0.1f, Cell(736, 1160, 460, 300), 0.8f);
        }

        static void Lamps()
        {
            Group("Lamps");
            foreach (var (x, z, state) in new[] { (46.9f, 286.95f, 2), (46.9f, 288.15f, 2), (49.8f, 286.95f, 2), (49.8f, 288.15f, 0), (52.7f, 286.95f, 0), (52.7f, 288.15f, 2), (55.6f, 286.95f, 2), (55.6f, 288.15f, 1), (58.7f, 286.95f, 2), (58.7f, 288.15f, 3), (64.5f, 286.95f, 2), (69.6f, 288.15f, 3) })
            {
                var fit = Put(state >= 2 ? "Batten_On" : state == 1 ? "Batten_Half" : "Batten_Off", x, 2.92f, z, 0, Gi.None); if (state == 3) Relit(fit); if (state == 0 || state == 3) continue; float k = LampPower * (state == 2 ? 1f : 0.55f);
                Area("Lamp_Down", new Vector3(x, 2.915f, z), Vector3.down, Vector3.forward, 1.42f, 0.17f, Tube, k); foreach (var s in new[] { -1f, 1f }) Area("Lamp_Side", new Vector3(x, 2.935f, z + s * 0.13f), Vector3.forward * s, Vector3.up, 1.42f, 0.085f, Tube, k);
            }
            // the other rooms: height of the tubes, kind of fitting (its rods reach the ceiling), power relative to the gallery
            void Batten(float x, float y, float z, string part, float power)
            {
                Put(part, x, y, z, 0, Gi.None); if (power <= 0f) return; float k = LampPower * power; Area("Lamp_Down", new Vector3(x, y - 0.005f, z), Vector3.down, Vector3.forward, 1.42f, 0.17f, Tube, k); foreach (var s in new[] { -1f, 1f }) Area("Lamp_Side", new Vector3(x, y + 0.015f, z + s * 0.13f), Vector3.forward * s, Vector3.up, 1.42f, 0.085f, Tube, k);
            }
            Batten(56.9f, 3.30f, 274.85f, "Batten_On_S", 1.5f); Batten(59.4f, 3.30f, 272.2f, "Batten_Half_S", 0.8f);
            foreach (var (x, z, p) in new[] { (28.6f, 286.7f, 1f), (32.9f, 286.7f, 0.5f), (37.2f, 286.7f, 1f), (42.2f, 286.7f, 1f) }) Batten(x, 3.55f, z, p < 1f ? "Batten_Half_M" : "Batten_On_M", p * HallPower);
            foreach (var (x, z, p) in new[] { (27.0f, 293.1f, 1f), (38.8f, 293f, 1f), (24.2f, 290.2f, 0f), (41.3f, 294f, 1f) }) Batten(x, 3.85f, z, p == 0f ? "Batten_Off_H" : "Batten_On_H", p * HallPower);
            foreach (var (x, z) in new[] { (25f, 284.4f), (31.4f, 282.35f), (37f, 282.35f), (42.3f, 282.35f) }) Batten(x, 3.10f, z, "Batten_On_HH", HallPower);
            // the one tube in the station that is not steady. Its light is live, so it is not in the baked light
            var sick = Put("Batten_On_H", 33f, 3.85f, 293f, 0, Gi.None); GameObjectUtility.SetStaticEditorFlags(sick, 0); var tl = new GameObject("Light").AddComponent<Light>(); tl.transform.SetParent(sick.transform, false); tl.transform.localPosition = new Vector3(0, -0.12f, 0); tl.type = LightType.Point; tl.range = 7.5f; tl.intensity = 3.2f; tl.color = Tube; tl.shadows = LightShadows.None; tl.lightmapBakeType = LightmapBakeType.Realtime;
            var tf = sick.AddComponent<TubeFlicker>(); tf.lamp = tl; tf.tube = sick.GetComponent<MeshRenderer>(); tf.slot = System.Array.FindIndex(tf.tube.sharedMaterials, q => q && q.name == "Sta_tube");
            Batten(50.5f, 2.70f, 281.6f, "Batten_On_S", 1f); Batten(58.2f, 3.30f, 292f, "Batten_Half_S", 0.5f);
            foreach (var (x, z, p) in new[] { (81f, 283.4f, 1f), (81f, 291.6f, 1f), (89f, 283.4f, 1f), (89f, 291.6f, 0f), (97f, 283.4f, 0f), (97f, 291.6f, 1f) }) Batten(x, 4.32f, z, p == 0f ? "Batten_Off" : "Batten_On", p * HallPower * 2.4f);
            // guarded lamps on the corridor walls (two are dead) and in the pit
            void Guarded(float x, float y, float z, float s, bool on, float power)
            {
                var g = Put(on ? "Corr_Lamp_On" : "Corr_Lamp_Off", x, y, z, s > 0 ? 180f : 0f, Gi.None); if (!on) return; var c = new Color(1f, 0.95f, 0.84f); float k = LampPower * power; Vector3 at = new Vector3(x, y, z + s * 0.215f), f = Vector3.forward * s;
                Area("Guard_Front", at + f * 0.075f, f, Vector3.up, 0.58f, 0.10f, c, k); Area("Guard_Up", at + Vector3.up * 0.075f, Vector3.up, f, 0.5f, 0.07f, c, k * 0.5f); Area("Guard_Down", at + Vector3.down * 0.075f, Vector3.down, f, 0.5f, 0.07f, c, k * 0.5f);
            }
            foreach (var (x, on) in new[] { (51.5f, true), (43.6f, true), (35.6f, true), (28.6f, false) }) Guarded(x, 2.02f, 272.8f, 1f, on, CorrPower); foreach (var (x, on) in new[] { (47.6f, true), (39.6f, true), (31.6f, false) }) Guarded(x, 1.98f, 277f, -1f, on, CorrPower);
            foreach (var x in new[] { 31.4f, 36.4f }) Guarded(x, -0.55f, 284f, 1f, true, CorrPower * 0.35f); foreach (var x in new[] { 33.9f, 37.6f }) Guarded(x, -0.55f, 291f, -1f, true, CorrPower * 0.35f);
            Area("Lamp_380", new Vector3(74.86f, 2.79f, 287.5f), new Vector3(-0.35f, -1f, 0f).normalized, Vector3.forward, 0.09f, 0.62f, new Color(1f, 0.92f, 0.76f), LampPower * 8f);
        }

        static void Probes()
        {
            Group("Probes"); var at = new List<Vector3>();
            void Grid(float x0, float x1, float[] zs, float[] ys)
            {
                int n = Mathf.RoundToInt((x1 - x0) / 1.1f);
                for (int i = 0; i <= n; i++) foreach (var z in zs) foreach (var y in ys)
                {
                    var p = new Vector3(Mathf.Lerp(x0, x1, i / (float)n), y, z);
                    if (new Vector2(y - 3.72f, z - 285.22f).magnitude < 0.46f || new Vector2(y - 3.78f, z - 289.80f).magnitude < 0.37f) continue;   // inside a duct
                    if (p.x > 45.3f && p.x < 55.1f && z > 289.6f && y < 2.5f) continue;                                                          // inside the switchgear
                    at.Add(p);
                }
            }
            var ys0 = new[] { 0.25f, 1.1f, 2.0f, 2.8f, 3.05f, 3.4f, 3.95f, 4.45f };
            Grid(44.8f, 60.8f, new[] { 284.72f, 285.7f, 286.35f, 287.5f, 288.65f, 289.45f, 290.25f }, ys0); Grid(61.6f, 74.7f, new[] { 283.8f, 285.2f, 286.35f, 287.5f, 288.65f, 289.8f, 291.2f }, ys0);
            var low = new[] { 0.25f, 1.1f, 2.0f, 2.8f, 3.3f };
            void Room(float x0, float x1, float z0, float z1, float step, float[] ys, params Bounds[] solid)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step));
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) foreach (var y in ys) { var p = new Vector3(Mathf.Lerp(x0, x1, i / (float)nx), y, Mathf.Lerp(z0, z1, j / (float)nz)); if (!solid.Any(b => b.Contains(p))) at.Add(p); }
            }
            Room(54.9f, 61.2f, 270.9f, 276.7f, 1.5f, low); Room(56.4f, 59.6f, 269.8f, 270.4f, 1.6f, new[] { 0.3f, 1.6f, 3f }); Room(26.3f, 54.3f, 273.15f, 276.4f, 1.55f, low); Room(30.6f, 61.2f, 276.84f, 276.84f, 1.5f, low); Room(26.4f, 29.8f, 277.4f, 278.75f, 1.4f, new[] { 0.25f, 1.1f, 2f, 2.8f });
            Room(22.4f, 43.7f, 279.5f, 296.6f, 1.7f, new[] { 0.25f, 1.1f, 2f, 3.2f, 4.4f, 6.2f }, Box(24.9f, 29.7f, -1, 3, 293.3f, 295.8f), Box(32.6f, 38.2f, -1, 3, 293.3f, 295.8f), Box(30.9f, 43.3f, -1, 2.6f, 279.2f, 281.4f), Box(21.9f, 23.4f, -1, 2.3f, 289.4f, 296.1f), Box(29.5f, 32.8f, -1, 3, 292.95f, 295.7f));
            Room(29.8f, 38.2f, 284.3f, 285.9f, 1.6f, new[] { -1.3f, -0.6f }); Room(29.8f, 38.2f, 286.8f, 288f, 1.6f, new[] { -1.4f, -0.5f }); Room(29.8f, 38.2f, 290.5f, 290.7f, 1.6f, new[] { -1.4f, -0.6f }); foreach (var x in new[] { 31.6f, 33.9f, 36.3f, 38.2f }) Room(x, x + 0.1f, 288.5f, 289.6f, 1.1f, new[] { -1.4f, -0.6f });
            Room(47.3f, 53.7f, 279.5f, 283.7f, 1.5f, new[] { 0.25f, 1.1f, 2f, 2.7f }); Room(56f, 59.6f, 291.2f, 295.7f, 1.6f, new[] { 0.25f, 1.1f, 2.2f, 3.3f }, Box(56.35f, 57.55f, -1, 2, 292.4f, 294.4f), Box(58.05f, 59.25f, -1, 2, 292.4f, 294.4f));
            PowerProbes(at);
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); g.transform.SetParent(group, false); Physics.SyncTransforms();
            // a run ends at a wall: its last probe would sit in the crack behind the seal and hold no light, or that of the next room
            Vector3 Off(Vector3 p) { foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) if (Physics.Raycast(p, d, out var h, 0.3f, ~0, QueryTriggerInteraction.Ignore)) p -= d * (0.3f - h.distance); return p; }
            at.AddRange(under.Select(Off)); at.RemoveAll(InsideRun); g.probePositions = at.ToArray();
            void Refl(string n, Vector3 pos, Vector3 lo, Vector3 hi, int importance, float blend, int size = 512, bool openTop = false) { var r = new GameObject("Reflection_" + n).AddComponent<ReflectionProbe>(); r.transform.SetParent(group, false); r.transform.position = pos; r.mode = ReflectionProbeMode.Baked; r.resolution = size; r.hdr = true; r.boxProjection = true; var e = Vector3.one * blend; lo -= e; hi += new Vector3(blend, openTop ? 0.05f : blend, blend); r.center = (lo + hi) / 2 - pos;   // a probe fades out inside its own faces, so they lie just behind the walls
                r.size = hi - lo; r.importance = importance; r.blendDistance = blend; r.nearClipPlane = 0.05f; r.farClipPlane = 40f; r.clearFlags = ReflectionProbeClearFlags.SolidColor; r.backgroundColor = Color.black; r.shadowDistance = 0; }
            // the lower boxes end at the tubes, so the lamps are mirrored where they really hang; the tall ones serve what is above them
            Refl("GalleryLow", new Vector3(52.7f, 1.5f, 287.3f), new Vector3(44.5f, -0.02f, 284.5f), new Vector3(61.2f, 2.93f, 290.5f), 2, 0.45f, 512, true); Refl("HallLow", new Vector3(68f, 1.5f, 287.5f), new Vector3(60.8f, -0.02f, 283.5f), new Vector3(75.05f, 2.93f, 291.5f), 2, 0.45f, 512, true);
            Refl("GalleryHigh", new Vector3(51.2f, 3.45f, 288.2f), new Vector3(44.5f, -0.05f, 284.5f), new Vector3(61.2f, 4.62f, 290.5f), 1, 0.45f); Refl("HallHigh", new Vector3(67.1f, 3.45f, 288.2f), new Vector3(60.8f, -0.05f, 283.5f), new Vector3(75.05f, 4.62f, 291.5f), 1, 0.45f);
            Refl("Lock", new Vector3(58f, 1.6f, 274.4f), new Vector3(54.6f, -0.02f, 270.5f), new Vector3(61.5f, 3.6f, 277f), 1, 0.3f, 256); Refl("CorridorE", new Vector3(48f, 1.5f, 274.9f), new Vector3(41.5f, -0.02f, 272.8f), new Vector3(54.7f, 3.5f, 277f), 1, 0.45f); Refl("CorridorW", new Vector3(33.5f, 1.5f, 274.9f), new Vector3(26f, -0.02f, 272.8f), new Vector3(41.5f, 3.5f, 278.6f), 1, 0.45f);
            Refl("PumpLow", new Vector3(33f, 1.7f, 283.2f), new Vector3(22f, -0.02f, 279f), new Vector3(44.1f, 3.87f, 297f), 2, 0.45f, 512, true); Refl("PumpHigh", new Vector3(34f, 4.4f, 288.9f), new Vector3(22f, -0.05f, 279f), new Vector3(44.1f, 6.5f, 297f), 1, 0.45f); Refl("Pit", new Vector3(34f, -0.65f, 285.3f), new Vector3(29.5f, -1.72f, 284f), new Vector3(38.5f, -0.06f, 291f), 3, 0.3f, 256, true);
            Refl("Store", new Vector3(50.5f, 1.4f, 281.6f), new Vector3(47f, -0.02f, 279.2f), new Vector3(54f, 3f, 284.05f), 1, 0.2f, 256); Refl("Room380", new Vector3(89f, 1.7f, 287.5f), new Vector3(75.5f, -0.02f, 277.6f), new Vector3(102.4f, 6f, 297.4f), 1, 0.45f, 512); Refl("Office", new Vector3(79.4f, 1.55f, 295.2f), new Vector3(75.6f, -0.02f, 292.6f), new Vector3(82.8f, 2.9f, 297.4f), 2, 0.25f, 256, true); Refl("Lift", new Vector3(104.2f, 1.3f, 287.5f), new Vector3(102.93f, -0.02f, 286.2f), new Vector3(105.38f, 2.42f, 288.8f), 3, 0.12f, 128); Refl("Stairs", new Vector3(104.6f, 1.6f, 292.6f), new Vector3(102.74f, -3.4f, 291.4f), new Vector3(108.5f, 6.2f, 295.2f), 2, 0.15f, 128);
        }

        static void Systems()
        {
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(world, false); v.isGlobal = true; v.sharedProfile = Post();
            // everything below is only for playing this scene alone. It is saved switched off: beside the chase it must never wake up
            var preview = new GameObject("Preview"); preview.SetActive(false);
            var cp = new GameObject("SCP0_Station").AddComponent<Checkpoint>(); cp.transform.SetParent(preview.transform, false); cp.transform.SetPositionAndRotation(LockSpawn, Quaternion.Euler(0, LockYaw, 0)); cp.index = 0; cp.volumeSize = new Vector3(2, 3, 2); cp.glowRenderers = new Renderer[0];
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(preview.transform, false); player.transform.SetPositionAndRotation(cp.transform.position, cp.transform.rotation);
            var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(); var pivot = player.transform.Find("CameraPivot");
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(4); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(preview.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = new[] { cp }; mgr.fallHeight = -5f; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>();
            var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false); var sound = audio.AddComponent<VanthAudio>(); sound.windScale = 0f; sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var held = new GameObject("AmberHeld"); held.transform.SetParent(pivot, false); held.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f); var amber = held.AddComponent<AmberHeld>(); amber.coreMaterial = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Sta_amber.mat"); amber.haloMaterial = Find("V_LightColumn"); StationRoot.Dim(amber, pivot);
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = sound; flow.amber = amber; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = new Vector3(53f, 1.7f, 274.9f); flow.menuLookAt = new Vector3(30f, 1.6f, 274.9f);
            var it = cam.gameObject.AddComponent<Interactor>(); it.cam = cam; systems.AddComponent<StationPreview>().interactor = it;
            var root = world.gameObject.AddComponent<StationRoot>(); root.preview = preview; root.steelDoor = steelDoor; root.doors = doors; root.lockRoom = LockRoom; root.room380 = Room380; root.volume = v; root.fogColor = RenderSettings.fogColor; root.fogDensity = RenderSettings.fogDensity; root.cameraRenderer = 4; root.heldAmber = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Sta_amber.mat");
            // how the player moves and sounds in here, and only in here
            var feel = new GameObject("StationPlayer"); feel.transform.SetParent(world, false); var sp = feel.AddComponent<StationPlayer>(); sp.inside = Box(21.5f, 106f, -3f, 8f, LockRoom.min.z, 298f); sp.sign = sign;
            var st = feel.AddComponent<StationFootsteps>(); st.station = sp; StationSound.Wire(doors, storeDoor, st); st.wetArea = new Rect(21.5f, 270f, 81f, 28f); st.wetMap = StationSound.WetMap(st.wetArea);
        }
        static Material Find(string name) => AssetDatabase.FindAssets(name + " t:Material").Select(id => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id))).FirstOrDefault(m => m && m.name == name);

        // ================================================================== light
        public static string StartBake(bool final)
        {
            var scene = EditorSceneManager.GetActiveScene(); if (scene.path != ScenePath) return "[station] open the station scene first";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightPath); if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, LightPath); }
            s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.directionalityMode = LightmapsMode.CombinedDirectional; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapResolution = final ? 34f : 14f; s.lightmapMaxSize = 2048; s.lightmapPadding = 4; s.lightmapCompression = LightmapCompression.HighQuality; s.ao = false;
            s.directSampleCount = final ? 128 : 32; s.indirectSampleCount = final ? 768 : 128; s.environmentSampleCount = 16; s.maxBounces = 5; s.minBounces = 2; s.lightProbeSampleCountMultiplier = 4f; s.prioritizeView = false; s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1f; s.indirectScale = 1f; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            Lightmapping.SetLightingSettingsForScene(scene, s); Lightmapping.ClearLightingDataAsset();
            Lightmapping.bakeCompleted -= AfterBake; Lightmapping.bakeCompleted += AfterBake; if (Lightmapping.BakeAsync()) return "bake started"; return "bake REFUSED";
        }
        static void AfterBake() { Lightmapping.bakeCompleted -= AfterBake; Debug.Log(RunLight()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
        /// After a bake: the light under every tray, conduit and small duct, read from the probes that follow them, as a volume with 55 cm steps along
        /// and 30 cm across. The materials of those pieces read it (StationSurface), so the light has no step from one piece to the next.
        public static string RunLight()
        {
            if (!LightmapSettings.lightProbes || LightmapSettings.lightProbes.count == 0) return "[station] no probes"; const int X = 147, Y = 9, Z = 89; var min = new Vector3(22f, 2.55f, 270.5f); var size = new Vector3(54f * X / 99f, 3.9f, 26.6f);      // to the lift wall of Room 380
            var runsOf = Object.FindObjectsByType<Transform>().Where(t => t.name == "LightFrom" && t.gameObject.scene.path == ScenePath).Select(t => { var b = t.parent.GetComponentInChildren<Renderer>().bounds; return (at: t.position, b, bend: t.parent.name.StartsWith("TrayBend_"), alongX: b.size.x >= b.size.z); }).ToArray(); if (runsOf.Length == 0) return "[station] no runs";
            var px = new[] { new Color[X * Y * Z], new Color[X * Y * Z], new Color[X * Y * Z] };
            for (int z = 0; z < Z; z++) for (int y = 0; y < Y; y++) for (int x = 0; x < X; x++)
            {
                var p = min + Vector3.Scale(size, new Vector3((x + 0.5f) / X, (y + 0.5f) / Y, (z + 0.5f) / Z)); float best = 1e9f; var q = p;
                foreach (var r in runsOf) { float d = r.b.SqrDistance(p); if (d >= best) continue; best = d; var c = r.b.ClosestPoint(p); q = new Vector3(r.bend || r.alongX ? c.x : r.at.x, r.at.y, r.bend || !r.alongX ? c.z : r.at.z); }
                LightProbes.GetInterpolatedProbe(q, null, out var sh); int i = x + X * (y + Y * z); for (int k = 0; k < 3; k++) px[k][i] = new Color(sh[k, 3], sh[k, 1], sh[k, 2], sh[k, 0]);
            }
            var tex = new Texture3D[3];
            for (int k = 0; k < 3; k++)
            {
                string path = Root + "/Sta_RunLight_" + "RGB"[k] + ".asset"; var t = AssetDatabase.LoadAssetAtPath<Texture3D>(path); if (t && (t.width != X || t.height != Y || t.depth != Z)) { AssetDatabase.DeleteAsset(path); t = null; }
                bool made = !t; if (made) t = new Texture3D(X, Y, Z, TextureFormat.RGBAHalf, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(px[k]); t.Apply(false); if (made) AssetDatabase.CreateAsset(t, path); else EditorUtility.SetDirty(t); tex[k] = t;
            }
            foreach (var n in RunMats) { var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat"); if (!m) { Debug.LogWarning("[station] no material " + n); continue; } for (int k = 0; k < 3; k++) m.SetTexture("_Run" + "RGB"[k], tex[k]); m.SetVector("_RunMin", new Vector4(min.x, min.y, min.z, 1f)); m.SetVector("_RunSize", size); EditorUtility.SetDirty(m); }
            AssetDatabase.SaveAssets(); return $"[station] light along {runsOf.Length} pieces";
        }
        static readonly string[] RunMats = { "Sta_cable", "Sta_conduit", "Sta_galv", "Sta_duct", "Sta_steel" };

        public static string BakeState()
        {
            if (Lightmapping.isRunning) return $"running {Lightmapping.buildProgress:0.00}";
            var maps = LightmapSettings.lightmaps; return $"idle, {maps.Length} maps: " + string.Join(" ", maps.Select(m => m.lightmapColor ? m.lightmapColor.width + "x" + m.lightmapColor.height : "-")) + $", probes {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}";
        }
    }
}
