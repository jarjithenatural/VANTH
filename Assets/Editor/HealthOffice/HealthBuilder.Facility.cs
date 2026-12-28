using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Facility;
using Vanth.Flow;
using Vanth.Health;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Research facility, main laboratory: one corner at final quality, the rest of the room still bare. Uses the methods of the office's builder and
    /// writes only into Assets/Facility and its own scene. FacSetup after new textures or models, then FacBuild, then FacBake.
    /// </summary>
    public static partial class HealthBuilder
    {
        const string Fac = "Assets/Facility/", FacMats = Fac + "Materials/", FacTex = Fac + "Textures/", FacModels = Fac + "Models/";
        public const string FacScene = "Assets/Scenes/Facility/Facility_Laboratories.unity";
        static readonly Color Cool = new Color(1f, 0.965f, 0.905f), Corridor = new Color(0.86f, 0.94f, 1f), Warm = new Color(1f, 0.86f, 0.68f);      // 4000 K under the shelves; the corridor is colder, the one lamp on the desk warmer

        // ------------------------------------------------------------------ materials
        static string kitMats = FacMats, kitTex = FacTex, kitPre = "Fac_", kitModels = FacModels, kitCells = "ArtSource/Blender/Facility/fcells.json";      // the Plant uses the same recipes in a folder of its own
        static void Kit(bool plant) { kitMats = plant ? PlaMats : FacMats; kitTex = plant ? PlaTex : FacTex; kitPre = plant ? "Pla_" : "Fac_"; kitModels = plant ? PlaModels : FacModels; kitCells = "ArtSource/Blender/Facility/" + (plant ? "pcells.json" : "fcells.json"); facCells = null; }
        static Material FA(string name, string shader) { string p = kitMats + kitPre + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Shader.Find(shader); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s; EditorUtility.SetDirty(m); return m; }
        static Material FS(string name, int kind, Color tint, float smooth, params (string, float)[] f)
        {
            var m = FA(name, "VANTH/Health Surface"); m.SetFloat("_Kind", kind); for (int i = 0; i < 5; i++) if (i == kind) m.EnableKeyword("_KIND_" + Kinds[i]); else m.DisableKeyword("_KIND_" + Kinds[i]);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smooth", smooth); m.SetTexture("_WearMap", T("Sta_Wear.png")); m.SetTexture("_WearNormal", T("Sta_WearN.png")); m.SetTexture("_StreakMap", T("Sta_Streak.png")); m.SetTexture("_PeelNormal", T("Sta_PeelN.png")); m.SetFloat("_BakedSpec", 0.25f); foreach (var (k, v) in f) m.SetFloat(k, v); return m;
        }
        static Material FM(Material m, string stem) { string F(string k) { foreach (var e in new[] { ".png", ".jpg" }) { if (File.Exists(kitTex + stem + k + e)) return kitTex + stem + k + e; if (File.Exists(FacTex + stem + k + e)) return FacTex + stem + k + e; } return kitTex + stem + k; } return Maps(m, F("_Color"), F("_Normal"), F("_Mask")); }
        static Material FLaid(string name, string stem, float tile, Color tint, float smooth, float sat, float grime, float low, float tone, float bump, float anti = 0f, Vector4? joint = null)
        { var m = FS(name, 0, tint, smooth, ("_TileMeters", tile), ("_AntiTile", anti), ("_Sat", sat), ("_Grime", grime), ("_FloorDirt", low), ("_Tone", tone), ("_Pour", 0f), ("_Tie", 0f), ("_PaintTop", 0f), ("_NormalStrength", bump)); m.SetVector("_Joint", joint ?? new Vector4(400f, 400f, 0f, 7f)); return FM(m, stem); }
        static Material FPaint(string name, Color c, float smooth, float grime = 0.2f, float dust = 0.3f, float edge = 0.3f) => FS(name, 2, c, smooth, ("_Chip", edge > 0f ? 0.004f : 0f), ("_Rust", 0.15f), ("_EdgeWear", edge), ("_Grime", grime), ("_Dust", dust), ("_FloorDirt", 0.3f), ("_Peel", 0.2f), ("_Tone", 0.08f));
        static Material FZinc(string name, Color tint, float smooth, float grime, float ring = 0f, float sat = 0.35f, float metal = 0.55f) { var m = FS(name, 3, tint, smooth, ("_TileMeters", 1f), ("_Grime", grime), ("_Dust", 0.35f), ("_EdgeWear", 0.4f), ("_RingPitch", ring), ("_FloorDirt", 0f), ("_Tone", 0.10f), ("_Sat", sat), ("_Metal", metal)); return Maps(m, "Sta_Galv_Color.png", "Sta_Galv_Normal.png", "Sta_Galv_Mask.png"); }
        static void FGlass(string name, Color left, float stops, bool body, float lens, float rough, float haze)
        {
            string p = FacMats + "Fac_" + name + ".mat"; var sh = A<Shader>(Fac + "Shaders/FacGlass.shader"); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) AssetDatabase.CreateAsset(m = new Material(sh), p); m.shader = sh; m.shaderKeywords = new string[0]; m.SetOverrideTag("RenderType", ""); m.renderQueue = -1;
            m.SetColor("_Absorb", left); m.SetColor("_BaseColor", new Color(left.r, left.g, left.b, stops)); m.SetFloat("_Body", body ? 1f : 0f); m.SetFloat("_Lens", lens); m.SetFloat("_Rough", rough); m.SetFloat("_Haze", haze); m.enableInstancing = false; EditorUtility.SetDirty(m);
        }
        static Material FLit(string name, Color c, float metal, float smooth, Color? glow = null)
        { var m = FA(name, "Universal Render Pipeline/Lit"); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value); } else m.DisableKeyword("_EMISSION"); m.globalIlluminationFlags = glow.HasValue ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack; return m; }
        static void FacMaterials()
        {
            FLaid("tilew", "Fac_Tiles", 1.27f, Color.white, 1f, 1f, 0.18f, 0.25f, 0.06f, 1f); FLaid("plast", "Fac_Plaster", 2f, Color.white, 0.62f, 1f, 0.16f, 0f, 0.06f, 0.8f, 1f); FLaid("ceil", "Fac_Ceiling", 1.6f, Color.white, 1f, 1f, 0.12f, 0f, 0.07f, 0.7f, 1f);
            FLaid("floor", "Fac_Floor", 2f, Color.white, 1.75f, 1f, 0.25f, 0f, 0.10f, 0.6f, 1f, new Vector4(3.6f, 3.6f, 0.004f, 0.2f));
            var beam = FS("beam", 0, C(0.92f, 0.92f, 0.90f), 0.8f, ("_TileMeters", 3.2f), ("_AntiTile", 1f), ("_Sat", 0.15f), ("_Grime", 0.25f), ("_FloorDirt", 0f), ("_Tone", 0.10f), ("_Pour", 0f), ("_Tie", 0f), ("_PaintTop", 0f), ("_NormalStrength", 0.7f)); beam.SetVector("_Joint", new Vector4(400f, 400f, 0f, 7f)); Maps(beam, "Sta_Wall_Color.jpg", "Sta_Wall_Normal.jpg", "Sta_Wall_Mask.png");
            FPaint("cove", C(0.050f, 0.056f, 0.056f), 0.55f, 0.15f, 0.4f, 0f); FPaint("white", C(0.52f, 0.53f, 0.50f), 0.6f); FPaint("cabp", C(0.165f, 0.192f, 0.190f), 0.6f); FPaint("pipeg", C(0.50f, 0.325f, 0.050f), 0.62f); FPaint("black", C(0.018f, 0.018f, 0.019f), 0.45f, 0.1f, 0.4f, 0f); FPaint("cgrey", C(0.17f, 0.175f, 0.175f), 0.45f, 0.1f, 0.4f, 0f); FPaint("cblue", C(0.022f, 0.085f, 0.25f), 0.45f, 0.1f, 0.4f, 0f); FPaint("cgreen", C(0.022f, 0.14f, 0.05f), 0.45f, 0.1f, 0.4f, 0f);
            FZinc("steelz", C(1.35f, 1.35f, 1.33f), 1.1f, 0.08f); FZinc("galv", C(1.35f, 1.35f, 1.35f), 0.95f, 0.10f); FZinc("duct", C(1.30f, 1.31f, 1.32f), 0.92f, 0.12f, 0.11f); FZinc("copper", C(1.35f, 0.66f, 0.40f), 1.0f, 0.15f, 0f, 0f, 0.7f); FLit("void", C(0.003f, 0.003f, 0.003f), 0f, 0.1f);
            foreach (var n in new[] { "Fume", "Island", "Fittings", "Kit", "Small" }) FM(FS(n, 4, Color.white, 1f, ("_Grime", 0.10f), ("_Dust", 0.16f), ("_Tone", 0.04f), ("_EdgeWear", 0.3f), ("_FloorDirt", 0.2f)), "Fac_" + n);
            var sheet = FS("sheet", 4, C(0.86f, 0.86f, 0.84f), 0.62f, ("_Grime", 0.12f), ("_Dust", 0f), ("_Tone", 0.04f)); sheet.SetTexture("_BaseMap", T(FacTex + "Fac_Labels.png")); sheet.SetTexture("_NormalMap", null); sheet.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            foreach (var n in new[] { "industrial_microscope", "industrial_storage_cart", "worn_metal_rack", "industrial_pastic_container", "medical_box", "binder_notebook", "bunsen_burner", "chemistry_set", "industrial_caged_sconce" }) FM(FS("P_" + n, 4, Color.white, 1f, ("_Grime", 0.08f), ("_Dust", 0.2f), ("_Tone", 0.04f), ("_OwnShade", 0f)), "Fac_P_" + n);
            var on = FLit("P_sconce_on", Color.white, 1f, 1f, Cool * 9f); on.SetTexture("_BaseMap", T(FacTex + "Fac_P_industrial_caged_sconce_Color.jpg")); on.SetTexture("_BumpMap", T(FacTex + "Fac_P_industrial_caged_sconce_Normal.jpg")); on.EnableKeyword("_NORMALMAP"); on.SetTexture("_MetallicGlossMap", T(FacTex + "Fac_P_industrial_caged_sconce_Mask.png")); on.EnableKeyword("_METALLICSPECGLOSSMAP"); on.SetTexture("_OcclusionMap", T(FacTex + "Fac_P_industrial_caged_sconce_Mask.png")); on.EnableKeyword("_OCCLUSIONMAP"); on.SetTexture("_EmissionMap", T(FacTex + "Fac_P_industrial_caged_sconce_Glow.jpg"));
            var cg = FLit("P_chemistry_set_glass", new Color(0.55f, 0.50f, 0.45f, 0.86f), 0f, 0.92f); cg.SetTexture("_BaseMap", T(FacTex + "Fac_P_chemistry_set_Color.jpg")); Transparent(cg);
            // glass and liquids: what one thickness leaves of the light, what the light bake sees, bent light, film of dust
            FGlass("glass", C(0.955f, 0.976f, 0.968f), 0.10f, false, 0f, 0.04f, 0.012f); FGlass("liqw", C(0.80f, 0.86f, 0.84f), 0.22f, true, 0.30f, 0.05f, 0.004f); FGlass("liqb", C(0.045f, 0.27f, 0.70f), 0.55f, true, 0.38f, 0.05f, 0.010f); FGlass("liqp", C(0.62f, 0.095f, 0.110f), 0.50f, true, 0.28f, 0.05f, 0.010f); FGlass("liqa", C(0.62f, 0.27f, 0.035f), 0.55f, true, 0.38f, 0.05f, 0.010f);
            FLit("tube", C(0.8f, 0.8f, 0.78f), 0f, 0.8f, Cool * 26f); FLit("tubec", C(0.8f, 0.8f, 0.78f), 0f, 0.8f, Corridor * 26f); FLit("tubew", C(0.8f, 0.78f, 0.7f), 0f, 0.8f, Warm * 5f); FLit("lens", C(0.8f, 0.8f, 0.78f), 0f, 0.7f, Cool * 7f); FLit("lensx", C(0.42f, 0.42f, 0.40f), 0f, 0.7f); FLit("tubex", C(0.42f, 0.42f, 0.40f), 0f, 0.8f); FLit("bulb", C(0.8f, 0.78f, 0.7f), 0f, 0.7f, Warm * 34f);
            FLit("ledg", C(0.02f, 0.12f, 0.03f), 0f, 0.8f, new Color(0.10f, 1f, 0.28f) * 3.4f); FLit("ledr", C(0.14f, 0.012f, 0.010f), 0f, 0.8f, new Color(1f, 0.07f, 0.04f) * 3.4f); FLit("ledx", C(0.10f, 0.035f, 0.03f), 0f, 0.8f);
        }
        static string FacImport()
        {
            int linked = 0; var missing = new HashSet<string>(); foreach (var p in Directory.GetFiles(kitModels, "*.fbx").Select(q => q.Replace('\\', '/')))
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(p); bool dirty = false; if (i.importAnimation || !i.isReadable || i.importTangents != ModelImporterTangents.CalculateMikk) { i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importBlendShapes = i.importVisibility = false; i.isReadable = true; i.generateSecondaryUV = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.useFileScale = true; dirty = true; }
                var map = i.GetExternalObjectMap(); foreach (var n in map.Keys.Where(k => k.type == typeof(Material)).Select(k => k.name).Concat(AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(m => m.name)).Distinct().ToList()) { var m = AssetDatabase.LoadAssetAtPath<Material>(kitMats + n.Split('.')[0] + ".mat"); if (!m) { missing.Add(n); continue; } var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n); if (map.TryGetValue(id, out var had) && had == m) continue; i.AddRemap(id, m); dirty = true; linked++; }
                if (dirty) i.SaveAndReimport();
            }
            return linked + " materials linked" + (missing.Count > 0 ? ", MISSING " + string.Join(", ", missing) : "");
        }
        public static string FacSetup() { if (!AssetDatabase.IsValidFolder(Fac + "Materials")) AssetDatabase.CreateFolder("Assets/Facility", "Materials"); FacMaterials(); AssetDatabase.SaveAssets(); string s = FacImport(); AssetDatabase.SaveAssets(); return "[facility] setup: " + s; }

        // ------------------------------------------------------------------ the scene. Plan metres: x to the right, y towards the fume cupboards, z height; world = (x, z, y)
        static Vector3 F(float x, float y, float z) => new Vector3(x, z, y);
        /// Can be pushed about like the chairs of the office and of Underground: same weight, same floor, same script.
        static void FChair(GameObject g, float kilos)
        {
            foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = StationPlayer.LooseLayer; var hull = g.AddComponent<MeshCollider>(); hull.convex = true; hull.sharedMesh = g.GetComponentsInChildren<MeshFilter>().OrderBy(f => f.sharedMesh.vertexCount).First().sharedMesh;
            var body = g.AddComponent<Rigidbody>(); body.interpolation = RigidbodyInterpolation.Interpolate; body.mass = kilos; body.linearDamping = 0.4f; body.angularDamping = 1.6f; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; var c = g.AddComponent<LooseChair>(); c.pushSpeed = 2.5f; c.pushForce = 24f;      // on wheels: rolls away a little easier than a wooden chair, else the player only slips round it
        }
        static void FSolid(string n, float x0, float x1, float y0, float y1, float z0, float z1) { var g = new GameObject("Solid_" + n); g.transform.SetParent(group, false); g.transform.localPosition = F((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); g.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, z1 - z0, y1 - y0); }
        static GameObject Glow(string part, Transform on, Vector3 at, string mat, float yaw = 0f) { var g = On(part, on, at, "none").gameObject; g.transform.localRotation = Turn(yaw); if (mat != null) g.GetComponent<MeshRenderer>().sharedMaterial = A<Material>(kitMats + kitPre + mat + ".mat"); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic); return g; }
        /// Glass gets its light from the probes. What stands on a bench also counts in the light bake: a coloured liquid throws a soft shadow, clear glass almost none.
        static GameObject Glass(string part, float x, float y, float z, float yaw = 0f, float scale = 1f)
        {
            var g = Put(part, x, y, z, yaw, "probe", null, 0f, 0f, scale); bool stands = part.StartsWith("Flask") || part.StartsWith("Beaker") || part.StartsWith("Still") || part.StartsWith("Petri");
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { r.shadowCastingMode = stands ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(r.gameObject, stands ? StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI : StaticEditorFlags.OccludeeStatic); if (part == "Still_Glass") r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "Fac_liqp" ? A<Material>(FacMats + "Fac_black.mat") : m).ToArray(); }
            return g;
        }
        static Mesh labelMesh(string cell, float w)
        {
            string p = kitModels + "Labels/L_" + cell + "_" + Mathf.RoundToInt(w * 1000f) + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (m) return m; if (!AssetDatabase.IsValidFolder(kitModels + "Labels")) AssetDatabase.CreateFolder(kitModels.TrimEnd('/'), "Labels");
            var c = FacCell(cell); float h = w * c.height / c.width, e = 1.5f; float u0 = (c.x + e) / 2048f, u1 = (c.x + c.width - e) / 2048f, v0 = 1f - (c.y + c.height - e) / 2048f, v1 = 1f - (c.y + e) / 2048f, t = 0.0012f; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var f = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 g, Vector3 no, bool edge) { int i = v.Count; v.AddRange(new[] { a, b, d, g }); for (int k = 0; k < 4; k++) n.Add(no); uv.AddRange(edge ? new[] { new Vector2(u0, v0), new Vector2(u0, v0), new Vector2(u0, v0), new Vector2(u0, v0) } : new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) }); f.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 }); }
            Vector3 P(float x, float y, float z) => new Vector3(x * w / 2f, y * h / 2f, z); Quad(P(-1, -1, -t), P(1, -1, -t), P(1, 1, -t), P(-1, 1, -t), Vector3.back, false); Quad(P(1, -1, -t), P(1, -1, 0), P(1, 1, 0), P(1, 1, -t), Vector3.right, true); Quad(P(-1, -1, 0), P(-1, -1, -t), P(-1, 1, -t), P(-1, 1, 0), Vector3.left, true); Quad(P(-1, 1, -t), P(1, 1, -t), P(1, 1, 0), P(-1, 1, 0), Vector3.up, true); Quad(P(-1, -1, 0), P(1, -1, 0), P(1, -1, -t), P(-1, -1, -t), Vector3.down, true);
            m = new Mesh { name = "L_" + cell }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, v.Select((_, i) => i < 4 ? new Vector2(i == 1 || i == 2 ? 0.95f : 0.05f, i > 1 ? 0.95f : 0.05f) : new Vector2(0.01f, 0.01f)).ToList()); m.SetColors(v.Select(_ => new Color(0f, 1f, 0.5f, 0f)).ToList()); m.SetTriangles(f, 0); m.RecalculateTangents(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, p); return m;
        }
        static Dictionary<string, Rect> facCells;
        static Rect FacCell(string n)
        {
            if (facCells == null) { facCells = new Dictionary<string, Rect>(); foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(kitCells), "\"([^\"]+)\"\\s*:\\s*\\[\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)")) { float G(int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture); facCells[m.Groups[1].Value] = new Rect(G(2), G(3), G(4), G(5)); } }
            return facCells.TryGetValue(n, out var r) ? r : throw new System.Exception("[facility] no cell " + n);
        }
        /// A printed plate on a wall or a machine: the middle of its back, turned like the parts (yaw 0 looks to smaller y).
        static void Plate(string cell, float x, float y, float z, float yaw, float w, float tilt = 0f) { var g = new GameObject("Plate_" + cell); g.transform.SetParent(group, false); g.transform.localPosition = F(x, y, z); g.transform.localRotation = Turn(yaw) * Quaternion.AngleAxis(tilt, Vector3.forward); g.AddComponent<MeshFilter>().sharedMesh = labelMesh(cell, w); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = A<Material>(kitMats + kitPre + "sheet.mat"); r.receiveGI = ReceiveGI.Lightmaps; r.scaleInLightmap = 2f; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic); }

        public static float FumePower = 3.6f, ShelfPower = 46f, ArmPower = 2.4f, DoorPower = 90f, RowPower = 95f, DoorLampPower = 0.95f;
        static readonly float[] FumeX = { 2.0f, 3.6f, 5.2f, 6.8f, 8.4f, 10.0f }, Sash = { 1.21f, 0.935f, 1.30f, 0.935f, 1.02f, 0.935f }; static readonly bool[] FumeOn = { true, true, true, false, true, true };
        const float FumeY = 13.06f;
        static void FacFumes()
        {
            var cup = Group("Fume cupboards");
            for (int i = 0; i < 6; i++)
            {
                group = cup; float x = FumeX[i]; var b = Put("Fume_Body", x, FumeY, 0f, 0f, "map", "Fume_" + (i + 1)); b.GetComponentInChildren<MeshRenderer>().scaleInLightmap = 1.6f; var s = Put("Fume_Sash", x, FumeY + 0.070f, Sash[i], 0f); Glow("Fume_Pane", s.transform, Vector3.zero, null); if (i < 5) Put("Fume_Fill", x + 0.8f, FumeY, 0f, 0f, "map");
                Glow("Fume_Lens", b.transform, new Vector3(0f, 2.3205f, 0.4350f), FumeOn[i] ? "lens" : "lensx").transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); Glow("Led_g", b.transform, new Vector3(0.38f, 2.352f, -0.0088f), FumeOn[i] ? "ledg" : "ledx"); Glow("Led_r", b.transform, new Vector3(0.44f, 2.352f, -0.0088f), i == 3 ? "ledr" : "ledx");
                Plate("fume_" + (i + 1), x - 0.52f, FumeY, 2.36f, 0f, 0.30f); Plate(i % 2 == 0 ? "solv" : "acid", x - 0.60f, FumeY, 0.60f, 0f, 0.105f); Plate(i % 2 == 0 ? "solvt" : "acidt", x - 0.60f, FumeY, 0.530f, 0f, 0.105f);
                group = lampsGroup; if (FumeOn[i]) AreaLight("L_Fume_" + (i + 1), F(x, FumeY + 0.375f, 2.312f), Vector3.down, Vector3.forward, 0.90f, 0.11f, Cool, FumePower * (i > 3 ? 0.8f : 1f) * 10f);
            }
            group = cup; FSolid("Fumes", 1.25f, 10.75f, FumeY - 0.02f, 14f, 0f, 2.55f);
            // the first four are in use
            Glass("Still_Glass", 1.86f, FumeY + 0.44f, 0.886f); Glass("Still_Liquid", 1.86f, FumeY + 0.44f, 0.886f); Glass("Still_Receiver", 1.86f, FumeY + 0.44f, 0.858f); Put("Still_Base", 1.86f, FumeY + 0.44f, 0.886f, 0f); Put("Bottle_1", 2.40f, FumeY + 0.36f, 0.886f, 14f); Put("Bottle_10", 2.47f, FumeY + 0.55f, 0.886f, -20f); Glass("Beaker_400", 1.52f, FumeY + 0.34f, 0.886f, 40f);
            Put("Hotplate", 3.42f, FumeY + 0.42f, 0.886f, 6f); Glass("Flask_500", 3.42f, FumeY + 0.435f, 0.984f); Put("Hotplate", 3.80f, FumeY + 0.45f, 0.886f, -5f); Glass("Beaker_1000", 3.80f, FumeY + 0.46f, 0.984f); Put("Bottle_5", 4.12f, FumeY + 0.55f, 0.886f, -15f); Put("Bottle_6", 3.05f, FumeY + 0.68f, 0.886f, 10f, "probe");
            Put("P_Clamp_Stand", 5.02f, FumeY + 0.50f, 0.886f, 160f); Glass("Flask_Round", 5.36f, FumeY + 0.42f, 0.886f, 0f); Put("P_Tube_Stand", 5.34f, FumeY + 0.56f, 0.886f, 8f); Glass("Flask_250", 5.62f, FumeY + 0.40f, 0.886f); Glass("Flask_250", 5.73f, FumeY + 0.47f, 0.886f, 40f); Put("Bottle_0", 4.74f, FumeY + 0.44f, 0.886f, 22f); Put("Tray", 5.18f, FumeY + 0.25f, 0.8865f, 4f);
            Put("Bottle_3", 8.05f, FumeY + 0.50f, 0.886f, 10f); Glass("Beaker_1000", 8.5f, FumeY + 0.45f, 0.886f);
        }
        static void FacBenches()
        {
            var b = Group("Benches"); float[] cx = { 4.0f, 7.6f, 11.2f, 14.8f };
            for (int i = 0; i < 4; i++)      // from the south: sink, then three pieces of 1.8 m
            {
                group = b; var set = i == 0 ? new[] { "Bench_A", "Bench_B", "Bench_A" } : i == 1 ? new[] { "Bench_B", "Bench_A", "Bench_B" } : new[] { "Bench_A", "Bench_B", "Bench_A" }; Put("Bench_S", cx[i], 5.2f, 0f, 90f, "map"); for (int k = 0; k < 3; k++) { Put(set[k], cx[i], 6.7f + 1.8f * k, 0f, 90f, "map"); Put("Shelf", cx[i], 6.7f + 1.8f * k, 0f, 90f, "map"); } Put("Bench_End", cx[i], 11.2f, 0f, 180f, "map"); float fine = i == 0 ? 1.5f : i == 1 ? 1.15f : 0.5f; for (int c = b.childCount - 8; c < b.childCount; c++) if (c >= 0) foreach (var q in b.GetChild(c).GetComponentsInChildren<MeshRenderer>()) q.scaleInLightmap = fine;
                FSolid("Island_" + i, cx[i] - 0.75f, cx[i] + 0.75f, 4.6f, 11.2f, 0f, 0.90f); FSolid("Shelves_" + i, cx[i] - 0.17f, cx[i] + 0.17f, 5.8f, 11.2f, 0.90f, 1.86f); FSolid("Pegs_" + i, cx[i] - 0.36f, cx[i] + 0.36f, 5.63f, 5.74f, 0.90f, 1.5f);
                for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2)
                {
                    bool on = i == 0 && (k < 2 || s > 0) || i == 1 && (k == 1 || k == 2 && s < 0) || i == 2 && k == 0 && s < 0; var q = Put("Shelf_Tube", cx[i] + s * 0.112f, 6.7f + 1.8f * k, 1.363f, 90f, "none"); var r = q.GetComponentInChildren<MeshRenderer>(); r.sharedMaterial = A<Material>(FacMats + (on ? "Fac_tube.mat" : "Fac_tubex.mat")); r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic);
                    if (on) { group = lampsGroup; AreaLight($"L_Shelf_{i}{k}{(s > 0 ? "E" : "W")}", F(cx[i] + s * 0.112f, 6.7f + 1.8f * k, 1.352f), new Vector3(s * 0.62f, -1f, 0f), Vector3.right, 1.42f, 0.05f, Cool, ShelfPower * (i == 0 ? 1f : i == 1 ? 0.8f : 0.5f)); group = b; }
                }
            }
            for (int k = 0; k < 4; k++)      // along the west wall
            {
                float y = 6.5f + 1.8f * k; Put("Bench_W", 0f, y, 0f, 90f, "map"); Put("Wall_Shelf", 0f, y, 0f, 90f, "map"); for (int c = b.childCount - 2; c < b.childCount; c++) foreach (var q in b.GetChild(c).GetComponentsInChildren<MeshRenderer>()) q.scaleInLightmap = 1.4f; bool on = k == 1 || k == 3; var r = Put("Shelf_Tube", 0.235f, y, 1.458f, 90f, "none").GetComponentInChildren<MeshRenderer>(); r.sharedMaterial = A<Material>(FacMats + (on ? "Fac_tube.mat" : "Fac_tubex.mat")); r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic);
                if (on) { group = lampsGroup; AreaLight("L_Wall_" + k, F(0.235f, y, 1.446f), new Vector3(0.30f, -1f, 0f), Vector3.right, 1.42f, 0.05f, Cool, ShelfPower * 0.7f); group = b; }
            }
            FSolid("WallBench", 0f, 0.80f, 5.6f, 12.8f, 0f, 0.90f); FSolid("WallShelves", 0f, 0.30f, 5.6f, 12.8f, 1.44f, 1.86f); foreach (var (x, y, w) in new[] { (5.05f, 8.75f, 20f), (5.25f, 7.9f, 70f), (1.20f, 6.55f, 10f), (2.80f, 8.7f, 40f), (1.15f, 10.15f, 100f), (6.55f, 6.95f, 0f), (8.75f, 10.6f, 30f) }) FChair(Put("Stool", x, y, 0f, w, "none"), 8f);
        }
        /// What stands on the first island and on the wall bench: this is the finished corner.
        static void FacThings()
        {
            var things = Group("Things"); var rr = new System.Random(5); float R(float a, float b) => a + (float)rr.NextDouble() * (b - a);
            // reagents on the shelves of the first island, in loose rows, labels to the aisle
            foreach (var (z, side, y0, y1, step) in new[] { (1.403f, 1, 5.95f, 11.0f, 0.135f), (1.403f, -1, 6.05f, 10.9f, 0.15f), (1.718f, 1, 6.2f, 10.6f, 0.22f), (1.718f, -1, 6.3f, 10.4f, 0.27f) })
                for (float y = y0; y < y1; y += step * R(0.85f, 1.5f)) { if (rr.NextDouble() < 0.16) continue; if (Mathf.Abs((y - 5.8f) % 1.8f) < 0.09f || Mathf.Abs((y - 5.8f) % 1.8f) > 1.71f) continue; int n = rr.Next(12); if (z > 1.5f && rr.NextDouble() < 0.4) n = rr.NextDouble() < 0.5 ? 6 : 10; bool big = n == 6 || n == 10; Put("Bottle_" + n, 4f + side * (big ? 0.085f : R(0.085f, 0.108f)), y, z, (side > 0 ? 90f : -90f) + R(-16f, 16f)); if (big) y += 0.06f; }
            // east side of the island: the microscope with its own lamp, the place where somebody was working
            Put("P_Microscope", 4.44f, 8.62f, 0.90f, 90f); Put("Lamp_Arm", 4.24f, 8.98f, 0.90f, 62f, "probe", "Desk_Lamp"); Put("Clipboard", 4.60f, 8.22f, 0.90f, 78f); Put("P_Book_Open", 4.58f, 7.84f, 0.90f, 95f); Glass("Petri", 4.33f, 8.36f, 0.90f); Glass("Petri", 4.33f, 8.36f, 0.9148f); Glass("Petri", 4.42f, 8.33f, 0.90f); Put("P_Dropper_a", 4.30f, 8.24f, 0.90f, 0f);
            Put("Pipettes", 4.40f, 7.42f, 0.90f, 20f); Put("Tube_Rack", 4.42f, 7.10f, 0.90f, 84f); Glass("Flask_250", 4.36f, 6.82f, 0.90f); Glass("Flask_500", 4.52f, 6.72f, 0.90f); Glass("Flask_Empty", 4.36f, 6.62f, 0.90f); Glass("Flask_Vol", 4.30f, 6.45f, 0.90f); Put("Gloves", 4.38f, 6.15f, 0.90f, 96f); Put("P_Burner", 4.45f, 9.52f, 0.90f, 60f); Put("P_Tripod", 4.45f, 9.52f, 0.90f, 60f); Glass("Beaker_400", 4.45f, 9.52f, 1.074f); Put("P_Tube_Stand", 4.38f, 9.95f, 0.90f, 82f); Put("Tray", 4.45f, 10.40f, 0.9005f, 87f); Put("P_Book", 4.40f, 10.82f, 0.90f, 60f);
            // west side
            Put("Balance", 3.58f, 7.30f, 0.90f, -90f); Glow("Balance_Glass", Named("Balance").transform, Vector3.zero, null); Put("Hotplate", 3.60f, 8.05f, 0.90f, -86f); Glass("Flask_1000", 3.605f, 8.05f, 0.998f); Put("P_Vial_b", 3.56f, 7.66f, 0.90f, 0f); Put("P_Vial_a", 3.50f, 7.72f, 0.90f, 30f); Glass("Beaker_100", 3.62f, 6.85f, 0.90f); Glass("Beaker_1000", 3.60f, 6.60f, 0.90f); Put("P_Book", 3.52f, 8.60f, 0.90f, -70f); Glass("Flask_Vol", 3.62f, 9.1f, 0.90f); Glass("Flask_Vol", 3.55f, 9.2f, 0.90f); Put("Tube_Rack", 3.58f, 9.6f, 0.90f, -92f); Put("P_Crate_Open", 3.62f, 10.55f, 0.90f, 4f);
            for (int i = 0; i < 6; i++) for (int j = 0; j < 5; j++) if (rr.NextDouble() < 0.34) { float px = -0.30f + i * 0.12f + (j % 2 == 1 ? 0.03f : 0f), pz = 1.03f + j * 0.098f; string k = rr.NextDouble() < 0.6 ? "Flask_Empty" : "Beaker_100"; var g = Glass(k, 4f + px, 5.2f, 0f); var d = new Vector3(0f, 0.42f, -1f).normalized; g.transform.rotation = Quaternion.FromToRotation(Vector3.up, -d); g.transform.position = F(4f - px, 5.64f, pz) + d * (k == "Flask_Empty" ? 0.135f : 0.098f); }
            // the wall bench: machines
            Put("Incubator", 0.0f, 6.55f, 0.90f, 90f, "map"); Glow("Incubator_Glass", Named("Incubator").transform, Vector3.zero, null); Glow("Led_g", Named("Incubator").transform, new Vector3(0.02f, 0.705f, -0.587f), "ledg"); group = lampsGroup; Glow("Shelf_Tube", Named("Incubator").transform, new Vector3(0f, 0.592f, -0.485f), "tubew").transform.localScale = new Vector3(0.24f, 0.7f, 0.7f); AreaLight("L_Incubator", F(0.47f, 6.55f, 1.484f), Vector3.down, Vector3.forward, 0.34f, 0.05f, Warm, 26f); group = things; Put("Spinner", 0.42f, 7.55f, 0.90f, 90f); Put("Spinner", 0.42f, 12.25f, 0.90f, 88f); Put("P_Aid_Box", 0.30f, 5.88f, 0.90f, 84f); Put("Pipettes", 0.42f, 8.10f, 0.90f, 50f); Put("Tube_Rack", 0.40f, 8.45f, 0.90f, 90f); Put("P_Book", 0.50f, 8.85f, 0.90f, 110f); Put("Clipboard", 0.52f, 9.35f, 0.90f, 95f); Put("Hotplate", 0.40f, 10.6f, 0.90f, 90f); Put("Gloves", 0.35f, 11.2f, 0.90f, 88f); Put("P_Crate", 0.38f, 11.68f, 0.90f, 92f, "probe", null, 0f, 0f, 0.8f);
            foreach (var (z, y0, y1) in new[] { (1.502f, 5.8f, 12.7f), (1.842f, 5.9f, 12.4f) }) for (float y = y0; y < y1; y += R(0.12f, 0.34f)) { if (Mathf.Abs((y - 5.6f) % 1.8f) < 0.06f) continue; double q = rr.NextDouble(); if (q < 0.62) Put("Bottle_" + (q < 0.12 ? 6 : rr.Next(12)), 0.15f, y, z, 90f + R(-14f, 14f)); else if (q < 0.74) Glass("Flask_1000", 0.15f, y, z); else if (q < 0.84) Glass("Beaker_1000", 0.15f, y, z); }
            // corner with the cylinders, the shower by the door, a cart, the bin
            Put("Cyl_Bracket", 0.62f, 14f, 0f, 0f); Put("Cyl_N2", 0.465f, 13.835f, 0f, 0f, "probe", null); Put("Cyl_CO2", 0.775f, 13.835f, 0f, 0f, "probe", null); FSolid("Cylinders", 0.33f, 0.91f, 13.70f, 14f, 0f, 1.6f); Put("Shower", 0f, 4.6f, 0f, 90f, "map"); FSolid("Shower", 0f, 0.48f, 4.52f, 4.68f, 0f, 1.02f); Put("Glass_Bin", 0.28f, 5.30f, 0f, 90f); FSolid("Bin", 0.12f, 0.44f, 5.14f, 5.46f, 0f, 0.48f);
            Put("P_Cart", 4.05f, 3.98f, 0f, 2f, "probe", null, 0f, 0f, 0.74f); FSolid("Cart", 3.44f, 4.66f, 3.56f, 4.40f, 0f, 1.02f);
            // plates and papers
            Plate("shower", 0.0015f, 4.98f, 1.95f, 90f, 0.24f); Plate("showert", 0.0015f, 4.98f, 1.775f, 90f, 0.24f); Plate("rules", 0.0015f, 4.02f, 1.55f, 90f, 0.36f); Plate("chart", 1.08f, 13.998f, 1.62f, 0f, 0.22f); Plate("plug", 0.0015f, 7.55f, 1.30f, 90f, 0.26f);
            Plate("tape_0", 4.1725f, 8.05f, 1.394f, 90f, 0.085f, 1.5f); Plate("tape_4", 4.1725f, 6.55f, 1.394f, 90f, 0.080f, -1f); Plate("tape_3", 3.8275f, 9.75f, 1.394f, -90f, 0.080f, 1f); Plate("tape_1", 3.42f, FumeY, 2.165f, 0f, 0.115f, -1.5f); Plate("tape_2", 3.60f, FumeY + 0.2965f, 0.945f, 0f, 0.075f, 2f);
        }
        static void FacDoorsAndRest()
        {
            Group("Doors"); foreach (var (x, yaw, n) in new[] { (0f, 90f, "Door_West"), (20f, -90f, "Door_East") }) { var d = Put("Lab_Door", x, 2.8f, 0f, yaw, "map", n); Glow("Door_Glass_L", d.transform, Vector3.zero, null); Glow("Door_Glass_R", d.transform, Vector3.zero, null); }
            FSolid("DoorW", -0.30f, -0.06f, 1.9f, 3.7f, 0f, 2.2f); FSolid("DoorE", 20.06f, 20.3f, 1.9f, 3.7f, 0f, 2.2f);
            var hall = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(hall.GetComponent<Collider>()); hall.name = "Corridor_Wall"; hall.transform.SetParent(group, false); hall.transform.localPosition = F(-1.55f, 2.8f, 1.35f); hall.transform.localRotation = Quaternion.Euler(0f, -90f, 0f); hall.transform.localScale = new Vector3(5.2f, 2.7f, 1f); var hr = hall.GetComponent<MeshRenderer>(); hr.shadowCastingMode = ShadowCastingMode.Off; hr.lightProbeUsage = LightProbeUsage.Off; hr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var hm = FLit("corridor", Color.black, 0f, 0f, Corridor * 0.42f); hm.SetTexture("_EmissionMap", T(FacTex + "Fac_Plaster_Color.jpg")); hm.SetTextureScale("_BaseMap", new Vector2(2.6f, 1.35f)); hr.sharedMaterial = hm;
            // the caged lamp over the entrance: it burns day and night, and the signs can be read
            var cage = Put("P_Sconce", 0.103f, 2.8f, 2.36f, 90f, "none", "Door_Lamp"); foreach (var q in cage.GetComponentsInChildren<MeshRenderer>()) { q.sharedMaterial = A<Material>(FacMats + "Fac_P_sconce_on.mat"); q.shadowCastingMode = ShadowCastingMode.Off; } var under = group; group = lampsGroup; BulbLight("L_Door", F(0.46f, 2.8f, 2.56f), Cool, DoorLampPower, 14f, 0.05f); group = under;
            Group("Ceiling lamps"); foreach (float x in new[] { 2.0f, 5.8f, 9.4f, 13.0f, 17.4f }) foreach (float y in new[] { 1.8f, 6.7f, 10.9f }) { bool far = x > 17f && y < 2f, on = far || x < 3f && y > 10f; var row = Put("Lamp_Row", x, y, 4.4f, 90f, "probe", on ? far ? "Lamp_Row_Far" : "Lamp_Row_West" : null); if (!on) continue; var keep = group; group = lampsGroup; foreach (int s in far ? new[] { -1, 1 } : new[] { 1 }) Glow("Shelf_Tube", row.transform, new Vector3(0f, -0.992f, s * 0.062f), far ? "tubec" : "tube").transform.localScale = new Vector3(1.012f, 1.68f, 1.68f); AreaLight(far ? "L_Row_Far" : "L_Row_West", F(far ? x : x - 0.062f, y, 3.385f), Vector3.down, Vector3.right, 1.42f, far ? 0.10f : 0.05f, far ? Corridor : Cool, RowPower); group = keep; }
            // still bare: some racks along the east wall
            Group("Bare part"); foreach (float y in new[] { 6.4f, 7.4f, 10.2f }) { Put("P_Rack", 19.66f, y, 0f, 90f); FSolid("Rack", 19.35f, 20f, y - 0.47f, y + 0.47f, 0f, 1.9f); }
        }
        static Transform lampsGroup;
        static void FacLight()
        {
            // the desk lamp and the corridor's light through the panes of the door: these two throw live shadows
            Light Live(string n, Vector3 at, Vector3 to, float angle, Color c, float power, float range, float radius) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(lampsGroup, false); l.type = LightType.Spot; l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); l.spotAngle = angle; l.innerSpotAngle = angle * 0.55f; l.color = c; l.intensity = power; l.range = range; l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; l.shapeRadius = radius; l.shadowNearPlane = 0.02f; var a = l.gameObject.AddComponent<UniversalAdditionalLightData>(); a.usePipelineSettings = false; l.shadowBias = 0.02f; l.shadowNormalBias = 0.2f; var so = new SerializedObject(a); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh; so.ApplyModifiedPropertiesWithoutUndo(); return l; }
            var lamp = Named("Desk_Lamp").transform; var head = new Vector3(0f, 0.40f, -0.36f); var up = (new Vector3(0f, 0.50f, -0.27f) - head).normalized; var bulb = Glow("Arm_Bulb", lamp, head + up * 0.030f, "bulb"); bulb.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up); var at = lamp.TransformPoint(head + up * 0.012f); Live("Live_Desk", at, at - lamp.TransformDirection(up), 118f, Warm, ArmPower, 5f, 0.03f);
            Live("Live_Corridor", F(-2.2f, 2.45f, 2.75f), F(1.9f, 3.0f, 0.25f), 46f, Corridor, DoorPower, 12f, 0.05f);
        }
        static void FacProbes()
        {
            Group("Probes"); Physics.SyncTransforms(); var at = new List<Vector3>(); foreach (var h in new[] { 0.15f, 0.75f, 1.02f, 1.35f, 1.62f, 2.1f, 2.9f, 3.9f }) for (float x = 0.35f; x < 19.9f; x += x < 9.5f ? 0.62f : 1.3f) for (float y = 0.4f; y < 13.95f; y += x < 9.5f && y > 4f ? 0.62f : 1.2f) { var p = F(x, y, h); if (!Physics.CheckSphere(p, 0.05f, ~0, QueryTriggerInteraction.Ignore)) at.Add(p); }
            foreach (var x in FumeX) foreach (var dx in new[] { -0.5f, 0f, 0.5f }) foreach (var dy in new[] { 0.28f, 0.62f }) foreach (var h in new[] { 0.94f, 1.25f, 1.8f }) at.Add(F(x + dx, FumeY + dy, h));      // inside the cupboards
            for (float y = 5.7f; y < 12.7f; y += 0.6f) { at.Add(F(0.15f, y, 1.56f)); at.Add(F(0.15f, y, 1.95f)); at.Add(F(0.35f, y, 1.0f)); } for (int i = 0; i < 2; i++) for (float y = 5.95f; y < 11.1f; y += 0.6f) foreach (var h in new[] { 1.46f, 1.60f, 1.80f }) foreach (var s in new[] { -0.1f, 0.1f }) at.Add(F(4f + 3.6f * i + s, y, h));
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); g.transform.SetParent(group, false); g.probePositions = at.ToArray();
            void Refl(string n, float x0, float x1, float y0, float y1, float z1, Vector3 eye, int imp, int size, float blend, float z0 = -0.02f) { var p = new GameObject("Reflection_" + n).AddComponent<ReflectionProbe>(); p.transform.SetParent(group, false); var b = new Bounds(); b.SetMinMax(F(x0, y0, z0), F(x1, y1, z1)); p.transform.position = eye; p.mode = ReflectionProbeMode.Baked; p.resolution = size; p.hdr = true; p.boxProjection = true; b.Expand(blend * 2f); p.center = b.center - eye; p.size = b.size; p.importance = imp; p.blendDistance = blend; p.nearClipPlane = 0.05f; p.farClipPlane = 40f; p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = Color.black; p.shadowDistance = 0f; }
            Refl("Room", 0f, 20f, 0f, 14f, 4.4f, F(9.4f, 4.0f, 1.7f), 1, 256, 0.3f); Refl("West_Aisle", 0f, 4.0f, 4.2f, 13.06f, 4.4f, F(2.0f, 8.6f, 1.55f), 2, 512, 0.3f); Refl("East_Aisle", 4.0f, 7.6f, 4.2f, 13.06f, 4.4f, F(5.8f, 8.6f, 1.55f), 2, 512, 0.3f); Refl("Fronts", 1.0f, 11f, 11.2f, 13.3f, 4.4f, F(5.4f, 12.1f, 1.55f), 3, 512, 0.25f); Refl("Entry", 0f, 7.4f, 0f, 4.2f, 4.4f, F(3.2f, 2.4f, 1.6f), 2, 256, 0.3f);
            foreach (int i in new[] { 0, 1, 2 }) Refl("Fume_" + (i + 1), FumeX[i] - 0.63f, FumeX[i] + 0.63f, FumeY + 0.12f, FumeY + 0.84f, 2.32f, F(FumeX[i], FumeY + 0.25f, 1.45f), 5, 128, 0.02f, 0.88f); Debug.Log("[facility] " + at.Count + " light probes");
        }
        static void FacPlay()
        {
            var g = new GameObject("FacilityStage"); g.transform.SetParent(null); g.AddComponent<FacilityStage>(); g.AddComponent<HealthPlayer>(); stageRoot = g.transform;
            feet = new GameObject("Feet").AddComponent<HealthFootsteps>(); feet.transform.SetParent(g.transform, false); const string M = "Assets/Audio/MemoryStation"; feet.walk = Files(M, "Step_Concrete_Walk_"); feet.run = Files(M, "Step_Concrete_Run_"); feet.metal = Files(M, "Step_Metal_"); feet.shoe = Files(M, "Shoe_On_Metal_0"); feet.damp = Files(M, "Wet_Damp_"); feet.stones = Files("Assets/Audio/Footsteps/Gravel", "Gravel_");
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(g.transform, false); v.isGlobal = true; v.sharedProfile = FacPost();
            var c = new GameObject("Start").AddComponent<Checkpoint>(); c.transform.SetParent(g.transform, false); c.transform.SetPositionAndRotation(F(0.85f, 2.8f, 0.02f), Quaternion.Euler(0f, 62f, 0f)); c.index = 900; c.volumeSize = new Vector3(2f, 3f, 2f); c.glowRenderers = new Renderer[0];
            var player = (GameObject)PrefabUtility.InstantiatePrefab(A<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(g.transform, false); player.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation);
            var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(); var pivot = player.transform.Find("CameraPivot"); cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(4); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(g.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = new[] { c }; mgr.fallHeight = -4f; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>();
            var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false); var snd = audio.AddComponent<VanthAudio>(); snd.windScale = 0f; snd.droneScale = 0f; snd.menuMusic = A<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var ember = pivot.Find("EmberLight"); if (ember) ember.gameObject.SetActive(false);      // nobody carries the amber light in the facility (the owner, 28 December): neither the crystal nor its glow
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = snd; flow.amber = null; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = F(1.4f, 5.5f, 1.7f); flow.menuLookAt = F(6f, 12f, 1.4f); cam.gameObject.AddComponent<Interactor>().cam = cam;
            // the air that the cupboards draw, and the quiet of the room
            AudioSource Loop(string n, string clip, Vector3 at, float vol, float near, float far, float spread, float blend) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(g.transform, false); s.transform.position = at; s.clip = S(clip); s.loop = true; s.playOnAwake = true; s.volume = vol; s.spatialBlend = blend; s.minDistance = near; s.maxDistance = far; s.spread = spread; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Logarithmic; return s; }
            Loop("Sound_Extract", "Air_Vent", F(4.4f, 13.4f, 2.4f), 0.34f, 1.8f, 26f, 120f, 1f); Loop("Sound_Room", "Room_Tone", F(6f, 7f, 2f), 0.20f, 5f, 50f, 0f, 0f); Loop("Sound_Incubator", "Fridge_Hum", F(0.3f, 6.55f, 1.2f), 0.16f, 0.7f, 12f, 30f, 1f);
            var z = new GameObject("Echo").AddComponent<AudioReverbZone>(); z.transform.SetParent(g.transform, false); z.transform.position = F(10f, 7f, 1.6f); z.minDistance = 24f; z.maxDistance = 30f; z.reverbPreset = AudioReverbPreset.User; z.room = -1000; z.roomHF = -350; z.roomLF = 0; z.decayTime = 1.35f; z.decayHFRatio = 0.62f; z.reflections = -1100; z.reflectionsDelay = 0.012f; z.reverb = -350; z.reverbDelay = 0.022f; z.diffusion = 90f; z.density = 95f;
        }
        static Transform stageRoot;
        static VolumeProfile FacPost()
        {
            const string path = Fac + "Fac_Post.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (!p) { AssetDatabase.CopyAsset(Root + "Hea_Post.asset", path); p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); }
            if (p.TryGet<ColorAdjustments>(out var a)) { a.postExposure.Override(1.10f); a.contrast.Override(14f); a.saturation.Override(-2f); } if (p.TryGet<WhiteBalance>(out var w)) { w.temperature.Override(-4f); w.tint.Override(-2f); } if (p.TryGet<Bloom>(out var b)) { b.intensity.Override(0.12f); b.threshold.Override(1.5f); } foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return p;
        }
        static void FacDust()
        {
            // a few specks, only where the two strong beams are; outside of the light nobody sees them
            void Specks(string n, Vector3 at, Vector3 size, int count, Vector3 turn) { var g = new GameObject(n); g.transform.SetParent(group, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(turn)); var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.loop = true; m.prewarm = true; m.startLifetime = 14f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.0011f, 0.0026f); m.maxParticles = count; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 0.97f, 0.92f, 0.55f); var e = p.emission; e.rateOverTime = count / 14f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = size; var no = p.noise; no.enabled = true; no.strength = 0.022f; no.frequency = 0.35f; no.scrollSpeed = 0.05f; var col = p.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }); col.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = FacSpeck(); r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.maxParticleSize = 0.01f; }
            Specks("Dust_Desk", F(4.60f, 8.75f, 1.12f), new Vector3(0.42f, 0.36f, 0.42f), 46, Vector3.zero); Specks("Dust_Door", F(1.0f, 2.85f, 0.95f), new Vector3(1.9f, 0.5f, 0.9f), 60, new Vector3(0f, 0f, -30f));
        }
        static Material FacSpeck() { var m = FA("speck", "Universal Render Pipeline/Particles/Simple Lit"); m.SetTexture("_BaseMap", T("Hea_Puff.png")); m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.8f)); Transparent(m); m.SetFloat("_Smoothness", 0f); return m; }

        [MenuItem("VANTH/Facility/Build the laboratory")] public static void FacMenu() => Debug.Log(FacBuild());
        public static string FacBuild()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != FacScene) return $"[facility] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Nothing was touched.";
            parts.Clear(); named.Clear(); swaps.Clear(); foreach (var p in Directory.GetFiles(FacModels, "*.fbx")) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshFilter>(true)) parts[f.name] = f.gameObject;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); world = new GameObject("World").transform; lampsGroup = Group("Lamps");
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 1f; RenderSettings.fog = false;
            Group("Room"); foreach (var file in new[] { "Fac_Room", "Fac_Services" }) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(FacModels + file + ".fbx").GetComponentsInChildren<MeshFilter>(true))
            { bool probe = f.name == "Hangers" || f.name == "Cables" || f.name == "Drain"; var g = Single(f.name, group, probe ? "probe" : "map"); bool big = f.name.StartsWith("Wall_") || f.name == "Floor" || f.name == "Ceiling" || f.name == "Beams" || f.name == "Columns"; if (big) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic); var r = g.GetComponent<MeshRenderer>(); if (big) r.shadowCastingMode = ShadowCastingMode.TwoSided; if (f.name == "Tray" || f.name == "Trim") r.scaleInLightmap = 0.5f; if (probe && f.name != "Drain") r.shadowCastingMode = ShadowCastingMode.Off; }
            Group("Solids"); FSolid("Floor_Tile", -1f, 21f, -1f, 15f, -0.5f, 0f); FSolid("Ceiling", -1f, 21f, -1f, 15f, 4.4f, 4.9f); FSolid("WallN", -1f, 21f, 14f, 14.5f, 0f, 4.4f); FSolid("WallS", -1f, 21f, -0.5f, 0f, 0f, 4.4f); FSolid("WallW1", -0.5f, 0f, -1f, 1.9f, 0f, 4.4f); FSolid("WallW2", -0.5f, 0f, 3.7f, 15f, 0f, 4.4f); FSolid("WallW3", -0.5f, 0f, 1.9f, 3.7f, 2.15f, 4.4f); FSolid("WallE1", 20f, 20.5f, -1f, 1.9f, 0f, 4.4f); FSolid("WallE2", 20f, 20.5f, 3.7f, 15f, 0f, 4.4f); FSolid("WallE3", 20f, 20.5f, 1.9f, 3.7f, 2.15f, 4.4f); foreach (var x in new[] { 7.6f, 14.8f }) FSolid("Column", x - 0.2f, x + 0.2f, 3.4f, 3.8f, 0f, 4.4f);
            FacFumes(); FacBenches(); FacThings(); FacDoorsAndRest(); FacLight(); Group("Dust"); FacDust(); FacProbes(); FacPlay();
            EditorSceneManager.SaveScene(scene, FacScene); AssetDatabase.SaveAssets(); return $"[facility] built: {Object.FindObjectsByType<MeshRenderer>().Length} renderers, {named.Count} kinds, {Object.FindObjectsByType<Light>().Length} lights";
        }

        // ------------------------------------------------------------------ light
        public static string FacBake(bool final)
        {
            var scene = EditorSceneManager.GetActiveScene(); if (scene.path != FacScene) return "[facility] open the laboratory first"; const string path = Fac + "Fac_Lighting.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.directionalityMode = LightmapsMode.CombinedDirectional; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapResolution = final ? 34f : 14f; s.lightmapMaxSize = 2048; s.lightmapPadding = 4; s.lightmapCompression = LightmapCompression.HighQuality; s.ao = false; s.directSampleCount = final ? 160 : 32; s.indirectSampleCount = final ? 1024 : 128; s.environmentSampleCount = 16; s.maxBounces = 6; s.minBounces = 2; s.lightProbeSampleCountMultiplier = 4f; s.prioritizeView = false; s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1f; s.indirectScale = 1f; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            Lightmapping.SetLightingSettingsForScene(scene, s); Lightmapping.ClearLightingDataAsset(); Lightmapping.bakeCompleted -= FacBaked; Lightmapping.bakeCompleted += FacBaked; return Lightmapping.BakeAsync() ? "bake started" : "bake REFUSED";
        }
        static void FacBaked() { Lightmapping.bakeCompleted -= FacBaked; if (EditorSceneManager.GetActiveScene().path == FacScene) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
    }
}
