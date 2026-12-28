using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Facility;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Research facility, the Plant: machine hall with the main blower in its pit, switch room, workshop, pipe gallery, and the lift to the laboratories. Writes only into Assets/Facility/Plant
    /// and its own scene. PlaSetup after new textures, sounds or models, then PlaBuild, then PlaBake (twice: without and with current).
    /// Plan metres as everywhere here: x to the right, y ahead, z up; a part looks to smaller y at yaw 0.
    /// </summary>
    public static partial class HealthBuilder
    {
        const string Pla = "Assets/Facility/Plant/", PlaMats = Pla + "Materials/", PlaTex = Pla + "Textures/", PlaModels = Pla + "Models/", PlaSnd = Pla + "Audio/";
        public const string PlaScene = "Assets/Scenes/Facility/Facility_Plant.unity";
        static readonly Color Sodium = new Color(1f, 0.83f, 0.64f), Work = new Color(1f, 0.80f, 0.58f), Tube40 = new Color(1f, 0.955f, 0.87f), Emerg = new Color(0.90f, 0.97f, 1f);      // 3000 K, 3000 K, 4000 K; the battery lamps are colder than all of them
        static AudioClip K(string n) => A<AudioClip>(PlaSnd + "Pla_" + n + ".wav");
        static AudioClip[] Ks(string n) => Files(PlaSnd, "Pla_" + n + "_");
        static Material PM(string n) => A<Material>(PlaMats + "Pla_" + n + ".mat");

        // ------------------------------------------------------------------ materials
        static Material FMetal(string name, string stem, float tile, Color tint, float smooth, float metal, float grime = 0.12f, float bump = 1f) { var m = FS(name, 3, tint, smooth, ("_TileMeters", tile), ("_Grime", grime), ("_Dust", 0.30f), ("_EdgeWear", 0.4f), ("_RingPitch", 0f), ("_FloorDirt", 0f), ("_Tone", 0.10f), ("_Sat", 1f), ("_Metal", metal), ("_NormalStrength", bump)); return FM(m, stem); }
        static Material Dado(Material m, float top, Color c, float gone) { m.SetFloat("_PaintTop", top); m.SetColor("_WallPaint", c); m.SetFloat("_PaintGone", gone); return m; }
        static void PlaMaterials()
        {
            // walls, floors, ceilings: scans at their true size
            Dado(FLaid("hallw", "Pla_Board", 2.0f, C(0.80f, 0.79f, 0.76f), 0.9f, 0.85f, 0.32f, 0.45f, 0.14f, 1f, 0.6f), 1.62f, C(0.105f, 0.150f, 0.140f), 0.10f); FLaid("hallc", "Pla_Cast", 2.71f, C(0.50f, 0.49f, 0.47f), 0.7f, 0.7f, 0.15f, 0f, 0.12f, 0.9f, 1f);
            FLaid("hallf", "Fac_Floor", 2f, C(0.50f, 0.49f, 0.47f), 1.45f, 0.9f, 0.40f, 0f, 0.18f, 0.7f, 1f, new Vector4(4.5f, 4.0f, 0.006f, 0f)); FLaid("pitw", "Pla_Cast", 2.71f, C(0.52f, 0.50f, 0.46f), 1.0f, 0.8f, 0.60f, 0f, 0.16f, 1f, 1f); FLaid("pitf", "Fac_Floor", 2f, C(0.36f, 0.35f, 0.32f), 2.1f, 0.8f, 0.6f, 0f, 0.2f, 0.8f, 1f);
            Dado(FLaid("swallw", "Fac_Plaster", 2f, C(0.78f, 0.79f, 0.76f), 0.55f, 0.8f, 0.18f, 0.2f, 0.08f, 0.8f, 1f), 1.40f, C(0.20f, 0.245f, 0.235f), 0.02f); FLaid("shopw", "Pla_Brick", 1.8f, C(0.84f, 0.82f, 0.77f), 1f, 0.8f, 0.25f, 0.45f, 0.08f, 1f); FLaid("galw", "Pla_Cast", 2.71f, C(0.78f, 0.77f, 0.73f), 0.9f, 0.8f, 0.42f, 0.5f, 0.12f, 1f, 1f);
            FLaid("swf", "Pla_Rubber", 1.0f, C(0.70f, 0.70f, 0.70f), 1f, 0.6f, 0.25f, 0f, 0.06f, 1f); FLaid("shopf", "Fac_Floor", 2f, C(0.56f, 0.53f, 0.48f), 1.3f, 1f, 0.45f, 0f, 0.2f, 0.7f, 1f, new Vector4(3.85f, 4.85f, 0.006f, 0f)); FLaid("galf", "Fac_Floor", 2f, C(0.50f, 0.49f, 0.46f), 1.75f, 0.9f, 0.45f, 0f, 0.2f, 0.7f, 1f, new Vector4(4f, 400f, 0.006f, 0f)); FLaid("sidec", "Pla_Cast", 2.71f, C(0.68f, 0.67f, 0.64f), 0.7f, 0.7f, 0.15f, 0f, 0.10f, 0.9f, 1f);
            // paints
            FPaint("frame", C(0.070f, 0.098f, 0.092f), 0.60f, 0.25f, 0.4f, 0.5f); var mk = FPaint("mark", C(0.52f, 0.335f, 0.035f), 0.55f, 0.6f, 0.2f, 0f); mk.SetFloat("_Chip", 0.17f); mk.SetFloat("_Rust", 0f); FPaint("yellow", C(0.56f, 0.335f, 0.028f), 0.55f, 0.35f, 0.4f, 0.8f); FPaint("mach", C(0.085f, 0.125f, 0.118f), 0.72f, 0.28f, 0.55f, 0.55f); FPaint("canvas", C(0.085f, 0.080f, 0.070f), 0.10f, 0.2f, 0.6f, 0f);
            FPaint("cabd", C(0.050f, 0.058f, 0.058f), 0.55f, 0.15f, 0.5f, 0.4f); FPaint("cabg", C(0.225f, 0.245f, 0.235f), 0.62f, 0.20f, 0.45f, 0.45f); FPaint("cabl", C(0.46f, 0.47f, 0.44f), 0.62f, 0.25f, 0.2f, 0.3f); FPaint("alup", C(0.43f, 0.44f, 0.44f), 0.60f, 0.25f, 0.45f, 0.3f); FPaint("tankp", C(0.135f, 0.185f, 0.195f), 0.68f, 0.35f, 0.55f, 0.5f);
            FPaint("pipew", C(0.075f, 0.205f, 0.120f), 0.66f, 0.30f, 0.55f, 0.5f); FPaint("pipea", C(0.105f, 0.225f, 0.33f), 0.66f, 0.30f, 0.55f, 0.5f); FPaint("pipeo", C(0.185f, 0.085f, 0.030f), 0.66f, 0.35f, 0.55f, 0.5f); FPaint("pred", C(0.30f, 0.026f, 0.018f), 0.66f, 0.2f, 0.4f, 0.6f);
            FPaint("railp", C(0.47f, 0.285f, 0.028f), 0.58f, 0.25f, 0.4f, 0.9f); FPaint("steelp", C(0.080f, 0.092f, 0.100f), 0.58f, 0.25f, 0.55f, 0.6f); FPaint("cagep", C(0.105f, 0.120f, 0.120f), 0.55f, 0.15f, 0.4f, 0.6f); FPaint("black", C(0.017f, 0.017f, 0.018f), 0.5f, 0.1f, 0.4f, 0f); FPaint("rubber", C(0.018f, 0.018f, 0.018f), 0.30f, 0.1f, 0.4f, 0f); FPaint("cablg", C(0.075f, 0.078f, 0.080f), 0.45f, 0.1f, 0.5f, 0f); FPaint("cablo", C(0.34f, 0.085f, 0.012f), 0.45f, 0.1f, 0.5f, 0f);
            // metals
            FMetal("steel", "Pla_Alu", 0.6f, C(0.95f, 0.93f, 0.90f), 0.95f, 0.95f); FMetal("cast", "Pla_Iron", 0.8f, C(0.75f, 0.74f, 0.72f), 0.85f, 0.75f, 0.25f); FMetal("steelw", "Pla_Iron", 1.0f, C(1.05f, 1.02f, 0.97f), 0.95f, 0.8f, 0.30f); FMetal("alu", "Pla_Alu", 1.0f, C(1.02f, 1.02f, 1.02f), 0.82f, 0.9f, 0.18f); FMetal("step", "Pla_Tread", 0.5f, C(0.92f, 0.92f, 0.92f), 1f, 0.8f, 0.25f); FMetal("plate", "Pla_Tread", 0.5f, C(0.80f, 0.79f, 0.76f), 1f, 0.8f, 0.35f);
            FZinc("steelz", C(1.35f, 1.35f, 1.33f), 1.1f, 0.10f); FZinc("galv", C(1.30f, 1.30f, 1.30f), 0.95f, 0.18f); FZinc("galvg", C(1.05f, 1.05f, 1.03f), 0.85f, 0.4f); FZinc("duct", C(1.22f, 1.23f, 1.24f), 0.92f, 0.22f, 0.11f); FLit("brass", C(0.50f, 0.345f, 0.13f), 1f, 0.66f); FLit("void", C(0.003f, 0.003f, 0.003f), 0f, 0.1f); FWire("wire", C(0.105f, 0.120f, 0.120f), 0.1f, 0.5f, 0.0024f); FWire("wireg", C(0.42f, 0.42f, 0.41f), 0.55f, 0.45f, 0.0040f); FWire("gutfar", C(0.34f, 0.34f, 0.33f), 0.5f, 0.5f, 0f, true);
            var w = FS("wood", 0, C(0.60f, 0.52f, 0.44f), 0.85f, ("_TileMeters", 1.2f), ("_AntiTile", 0f), ("_Sat", 1f), ("_Grime", 0.35f), ("_FloorDirt", 0f), ("_Tone", 0.14f), ("_Pour", 0f), ("_Tie", 0f), ("_PaintTop", 0f)); w.SetVector("_Joint", new Vector4(400f, 400f, 0f, 7f)); Maps(w, "Hea_Wood_Color.jpg", "Hea_Wood_Normal.png", "Hea_Wood_Mask.png");
            // glass, lenses, lamps: one that burns and one that does not
            var pane = FLit("pane", new Color(0.80f, 0.86f, 0.84f, 0.10f), 0f, 0.96f); Transparent(pane); FLit("lensd", C(0.010f, 0.012f, 0.012f), 0f, 0.92f); foreach (var n in new[] { "lensg", "lensr", "lensa", "lensw" }) FLit(n, C(0.11f, 0.11f, 0.105f), 0f, 0.86f, Color.black);
            FLit("lens", C(0.46f, 0.44f, 0.38f), 0f, 0.88f); FLit("lens_on", C(0.8f, 0.72f, 0.55f), 0f, 0.8f, Sodium * 42f); FLit("lens_work", C(0.8f, 0.74f, 0.6f), 0f, 0.8f, Work * 30f); FLit("bat_on", C(0.8f, 0.8f, 0.8f), 0f, 0.8f, Emerg * 15f); FLit("bat_off", C(0.42f, 0.43f, 0.43f), 0f, 0.8f); FLit("car", C(0.4f, 0.4f, 0.38f), 0f, 0.7f, Color.black);
            var water = FLit("water", new Color(0.055f, 0.062f, 0.052f, 0.42f), 0f, 0.965f); Transparent(water); water.SetTexture("_BumpMap", T("Sta_WearN.png")); var pit = FLit("pitwater", new Color(0.030f, 0.037f, 0.030f, 0.80f), 0f, 0.97f); Transparent(pit);
            // printed plates, baked sets, the scanned crane and tubes
            var sheet = FS("sheet", 4, C(0.88f, 0.88f, 0.86f), 0.72f, ("_Grime", 0.22f), ("_Dust", 0.05f), ("_Tone", 0.05f)); sheet.SetTexture("_BaseMap", T(PlaTex + "Pla_Labels.png")); sheet.SetTexture("_NormalMap", null); sheet.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            foreach (var n in new[] { "Drive", "Ctrl", "Doors" }) FM(FS(n, 4, Color.white, 1f, ("_Grime", 0.12f), ("_Dust", 0.22f), ("_Tone", 0.04f), ("_EdgeWear", 0.3f), ("_FloorDirt", 0.2f)), "Pla_" + n);
            foreach (var n in new[] { "P_crane", "P_crane_trim", "P_tubes" }) FM(FS(n, 4, n == "P_tubes" ? Color.white : C(0.80f, 0.78f, 0.74f), 1f, ("_Grime", 0.12f), ("_Dust", 0.30f), ("_Tone", 0.04f), ("_OwnShade", 0f)), "Pla_" + n);
            foreach (var on in new[] { true, false }) { var g = FLit(on ? "P_tubes_on" : "P_tubes_glass", on ? Color.white : C(0.55f, 0.55f, 0.53f), 0f, 0.8f, on ? Tube40 * 20f : (Color?)null); g.SetTexture("_BaseMap", T(PlaTex + "Pla_P_tubes_Color.jpg")); if (on) g.SetTexture("_EmissionMap", T(PlaTex + "Pla_P_tubes_Emission.jpg")); }
            // things out of Underground, drawn with this building's shader in copies of their own
            foreach (var n in StaUsed()) { string p = PlaMats + "Pla_S_" + n.name.Substring(4) + ".mat"; var s = AssetDatabase.LoadAssetAtPath<Material>(p); if (!s) { s = new Material(n); AssetDatabase.CreateAsset(s, p); } else s.CopyPropertiesFromMaterial(n); if (n.shader.name == "VANTH/Station Surface") { s.shader = Shader.Find("VANTH/Health Surface"); s.shaderKeywords = n.shaderKeywords; } EditorUtility.SetDirty(s); }
        }
        /// The materials of all parts taken from Underground.
        static readonly string[] StaParts = { "Prop_Barrel", "Prop_Bin", "Prop_Broom", "Prop_CardBox", "Prop_Compressor", "Prop_Crate", "Prop_DrillPress", "Prop_Extinguisher", "Prop_Hacksaw", "Prop_Hammer", "Prop_HandTruck", "Prop_Jerrycan", "Prop_Ladder", "Prop_Meter", "Prop_OilCan", "Prop_OilTin", "Prop_PowerBox", "Prop_Rack", "Prop_Screwdriver", "Prop_Stool", "Prop_Thermos", "Prop_Toolbox", "Prop_ToolCart", "Prop_ToolChest", "Prop_UtilityBox1", "Prop_UtilityBox2", "Prop_Vice", "Prop_Wrench", "Prop_Wrench2", "Prop_Wrench3", "Prop_DeskLamp", "Bulkhead_On", "Bulkhead_Off" };
        static IEnumerable<Material> StaUsed() => Directory.GetFiles("Assets/PostArtifact/Station/Models/", "*.fbx").SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshRenderer>(true)).Where(r => StaParts.Any(n => r.name == n || r.name == n + "_LOD0" || r.name == n + "_LOD1")).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct();
        static void PlaMaps()
        {
            foreach (var p in Directory.GetFiles(PlaTex).Select(q => q.Replace('\\', '/')).Where(q => q.EndsWith(".png") || q.EndsWith(".jpg")))
            {
                string n = Path.GetFileNameWithoutExtension(p); int kind = n.EndsWith("_Normal") ? 1 : n.EndsWith("_Mask") ? 2 : 0; bool small = n.StartsWith("Pla_Tread") || n.StartsWith("Pla_Alu") || n.StartsWith("Pla_Iron") || n.StartsWith("Pla_Rubber"), wall = n.StartsWith("Pla_Board") || n.StartsWith("Pla_Cast") || n.StartsWith("Pla_Brick"); int size = small || wall && kind == 2 || n.StartsWith("Pla_P_tubes") ? 2048 : 4096;      // those patterns are half a metre to a metre wide: 2K is already finer than the eye sees from a hand away
                var i = (TextureImporter)AssetImporter.GetAtPath(p); var type = kind == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default; if (i.maxTextureSize == size && i.anisoLevel == 8 && i.textureType == type && i.sRGBTexture == (kind == 0) && i.textureCompression == TextureImporterCompression.CompressedHQ && i.streamingMipmaps) continue;
                i.textureType = type; i.sRGBTexture = kind == 0; i.maxTextureSize = size; i.anisoLevel = 8; i.mipmapEnabled = true; i.streamingMipmaps = true; i.wrapMode = TextureWrapMode.Repeat; i.textureCompression = TextureImporterCompression.CompressedHQ; i.alphaIsTransparency = false; i.SaveAndReimport();
            }
        }
        static void PlaSounds()
        {
            foreach (var p in Directory.GetFiles(PlaSnd, "*.wav").Select(q => q.Replace('\\', '/'))) { var a = (AudioImporter)AssetImporter.GetAtPath(p); var s = a.defaultSampleSettings; bool bed = p.Contains("_Tone"), loop = bed || p.Contains("_Loop") || p.Contains("_Hum") || p.Contains("_Buzz"); var type = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (a.forceToMono == !bed && s.loadType == type && s.quality == 0.9f) continue; a.forceToMono = !bed; s.loadType = type; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.9f; a.defaultSampleSettings = s; a.SaveAndReimport(); }
        }
        public static string PlaSetup()
        {
            AssetDatabase.Refresh(); if (!AssetDatabase.IsValidFolder(Pla + "Materials")) AssetDatabase.CreateFolder(Pla.TrimEnd('/'), "Materials"); Kit(true); try { PlaMaps(); PlaSounds(); PlaMaterials(); AssetDatabase.SaveAssets(); string s = FacImport(); AssetDatabase.SaveAssets(); return "[plant] setup: " + s; } finally { Kit(false); }
        }

        /// Wires that stay calm far away (FacWire.shader); cover: the strip that stands for a grating in the distance.
        static void FWire(string name, Color c, float metal, float rough, float radius, bool cover = false) { var m = FA(name, "VANTH/Facility Wire"); m.SetColor("_BaseColor", c); m.SetFloat("_Metal", metal); m.SetFloat("_Rough", rough); m.SetFloat("_Radius", radius); m.SetFloat("_Cover", cover ? 1f : 0f); m.renderQueue = -1; }

        // ------------------------------------------------------------------ solids
        /// A wall with openings: along x or along y, from a0 to a1, b0 to b1 thick; each opening from, to, height.
        static void PWall(string n, bool alongX, float a0, float a1, float b0, float b1, float h, params (float u0, float u1, float top)[] gaps)
        {
            void B(float u0, float u1, float z0, float z1) { if (u1 - u0 < 0.01f || z1 - z0 < 0.01f) return; if (alongX) FSolid(n, u0, u1, b0, b1, z0, z1); else FSolid(n, b0, b1, u0, u1, z0, z1); } float at = a0; foreach (var (u0, u1, top) in gaps) { B(at, u0, 0f, h); B(u0, u1, top, h); at = u1; } B(at, a1, 0f, h);
        }
        /// A slab that climbs along x: what the feet feel on a stair.
        static void PRamp(string n, float x0, float z0, float x1, float z1, float y0, float y1, float thick = 0.12f)
        {
            var a = F(x0, (y0 + y1) / 2f, z0); var b = F(x1, (y0 + y1) / 2f, z1); var d = b - a; var g = new GameObject("Solid_" + n); g.transform.SetParent(group, false); g.transform.localPosition = (a + b) / 2f; g.transform.localRotation = Quaternion.FromToRotation(Vector3.right, d); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(d.magnitude, thick, y1 - y0); c.center = new Vector3(0f, -thick / 2f, 0f);
        }
        /// The unseen wall over a stair's railing: upright pieces, so that it does not lean out over the foot of the stair.
        static void PSlant(string n, float x0, float z0, float x1, float z1, float y0, float y1, float up) { const int k = 7; for (int i = 0; i < k; i++) { float a = Mathf.Lerp(x0, x1, i / (float)k), b = Mathf.Lerp(x0, x1, (i + 1f) / k), za = Mathf.Lerp(z0, z1, i / (float)k), zb = Mathf.Lerp(z0, z1, (i + 1f) / k); PFence(n, Mathf.Min(a, b), Mathf.Max(a, b), y0, y1, Mathf.Min(za, zb) - 0.1f, Mathf.Max(z0, z1) + up); } }
        static void PRound(string n, float x, float y, float r, float z0, float z1) { var g = new GameObject("Solid_" + n); g.transform.SetParent(group, false); g.transform.localPosition = F(x, y, (z0 + z1) / 2f); g.transform.localScale = new Vector3(r * 2f, (z1 - z0) / 2f, r * 2f); var c = g.AddComponent<MeshCollider>(); c.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); c.convex = true; }
        /// Higher than the railing that is seen: nobody climbs over it. On a layer of its own, sound does not take it for a wall.
        /// Posts in a walking way are round to the player: the motor can stop dead on a square corner met at an angle.
        static void PPost(float x, float y) { var g = new GameObject("Solid_Post"); g.transform.SetParent(group, false); g.transform.localPosition = F(x, y, 1.7f); var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.11f; c.height = 3.62f; }
        /// The two shapes above, put into the finished scene without a new build (light and occlusion stay).
        public static string PlaEaseSolids()
        {
            group = GameObject.Find("Solids").transform; int n = 0; foreach (var g in group.Cast<Transform>().Where(q => q.name == "Solid_Post" || q.name == "Solid_Stair_Metal").Select(q => q.gameObject).ToList()) { Object.DestroyImmediate(g); n++; }
            PRamp("Stair_Metal", 3.05f, 0f, 7.585f, 3.605f, 14.57f, 15.71f); PlaPosts(); var s = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(s); return $"{n} away, {group.Cast<Transform>().Count(q => q.name == "Solid_Post" || q.name == "Solid_Stair_Metal")} new, saved {EditorSceneManager.SaveScene(s)}";
        }
        static void PlaPosts() { foreach (var (x, y) in new[] { (7.70f, 14.55f), (11.15f, 14.55f), (14.6f, 14.55f), (16.45f, 14.55f), (15.50f, 7.66f), (15.50f, 10.34f), (16.45f, 12.55f), (17.64f, 7.66f) }) PPost(x, y); }
        static void PFence(string n, float x0, float x1, float y0, float y1, float z0, float z1) { FSolid(n, x0, x1, y0, y1, z0, z1); group.GetChild(group.childCount - 1).gameObject.layer = 1; }
        static GameObject Box(GameObject g, float less = 0f) { var b = MeshBox(g); var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size - Vector3.one * less; return g; }
        static void PlaSolids()
        {
            Group("Solids"); FSolid("Floor_Concrete", -0.5f, 6f, -0.5f, 20.5f, -0.5f, 0f); FSolid("Floor_Concrete", 12f, 18.3f, -0.5f, 20.5f, -0.5f, 0f); FSolid("Floor_Concrete", 6f, 12f, -0.5f, 5.5f, -0.5f, 0f); FSolid("Floor_Concrete", 6f, 12f, 10.5f, 20.5f, -0.5f, 0f); FSolid("Floor_Lino", 18.3f, 26.5f, -0.5f, 6.15f, -0.5f, 0f); FSolid("Floor_Shop_Concrete", 18.3f, 26.5f, 6.15f, 20.5f, -0.5f, 0f);
            FSolid("Trench_Metal", 9f, 18f, 4.6f, 5.2f, -0.05f, 0.002f); FSolid("Gutter_Metal", 0.4f, 24.9f, 18.98f, 19.16f, -0.05f, 0.002f);
            FSolid("Pit_Floor", 5.5f, 12.5f, 5f, 11f, -2.3f, -1.8f); FSolid("Pit_W", 5.5f, 6f, 5f, 11f, -2.3f, -0.5f); FSolid("Pit_E", 12f, 12.5f, 5f, 11f, -2.3f, -0.5f); FSolid("Pit_S", 5.5f, 12.5f, 5f, 5.5f, -2.3f, -0.5f); FSolid("Pit_N", 5.5f, 12.5f, 10.5f, 11f, -2.3f, -0.5f); FSolid("Sump", 6.2f, 7.1f, 5.7f, 6.62f, -1.8f, -1.35f);
            PWall("Wall_W", false, -0.5f, 20.5f, -0.5f, 0f, 8f, (3.0f, 4.4f, 2.3f), (17.35f, 18.95f, 2.25f)); PWall("Wall_S", true, -0.5f, 26.5f, -0.5f, 0f, 8f); PWall("Wall_E", false, 0f, 16f, 18f, 18.3f, 8f, (2.35f, 3.65f, 2.2f), (10.1f, 11.9f, 2.4f)); PWall("Wall_N", true, 0f, 26f, 16f, 16.3f, 8f, (12.2f, 13.8f, 2.3f), (21.4f, 22.6f, 2.2f), (24.6f, 24.96f, 0.31f));
            PWall("Wall_Mid", true, 18.3f, 26f, 6f, 6.3f, 4f); PWall("Wall_Far", false, -0.5f, 20.5f, 26f, 26.5f, 4f); PWall("Wall_Gallery", true, -0.5f, 26.5f, 20f, 20.5f, 4f); FSolid("Roof", 0f, 18f, 0f, 16f, 8f, 8.4f); FSolid("Roof_Shop", 18.3f, 26f, 6.3f, 16f, 3.6f, 4f); FSolid("Roof_Switch", 18.3f, 26f, 0f, 6f, 3.2f, 3.6f); FSolid("Roof_Gallery", 0f, 26f, 16.3f, 20f, 3.2f, 3.6f); FSolid("Entrance", -0.3f, -0.05f, 3f, 4.4f, 0f, 2.3f);
            Named("Hall_Columns").AddComponent<MeshCollider>();
            // pit: railing, stair, machines
            PFence("Rail", 12.06f, 12.14f, 6.46f, 8.30f, 0f, 2.2f); PFence("Rail", 12.06f, 12.14f, 8.90f, 10.64f, 0f, 2.2f); PFence("Rail", 5.86f, 12.14f, 10.56f, 10.64f, 0f, 2.2f); PFence("Rail", 5.86f, 5.94f, 5.36f, 10.64f, 0f, 2.2f); PFence("Rail", 5.86f, 12.14f, 5.36f, 5.44f, 0f, 2.2f); PRamp("Stair_Pit_Metal", 12f, 0f, 9.54f, -1.8f, 5.5f, 6.40f); PSlant("Stair_Rail", 11.95f, 0f, 9.62f, -1.72f, 6.40f, 6.44f, 1.9f);
            FSolid("Casing", 7.05f, 8.37f, 7.2f, 10.35f, -1.8f, 2.64f); FSolid("Inlet", 6.82f, 7.05f, 7.62f, 9.58f, -1.8f, 0.83f); FSolid("Plinth", 8.37f, 11.62f, 8.08f, 9.12f, -1.8f, -0.72f); FSolid("Motor", 9.46f, 11.12f, 8.02f, 9.10f, -0.72f, 0.50f); FSolid("Motor_Box", 9.7f, 10.9f, 7.65f, 8.02f, -0.72f, 0.15f); FSolid("Pedestal", 8.66f, 8.90f, 8.17f, 9.03f, -0.72f, 0.13f); FSolid("Starter", 11.1f, 13.80f, 8.24f, 8.96f, 0f, 1.12f); PRound("Riser", 7.7f, 9.69f, 0.70f, 2.6f, 8f);
            // tanks, air handlers, pipes near the floor
            PRound("Tank_A", 1.55f, 8.1f, 1.06f, 0f, 4.4f); PRound("Tank_B", 1.55f, 11.0f, 1.07f, 0f, 4.4f); FSolid("Tank_Pipe", 3.30f, 3.54f, 6.9f, 11.44f, 0f, 0.42f); FSolid("Tank_Front", 2.4f, 3.2f, 7.6f, 8.6f, 0f, 1.2f); FSolid("Tank_Front", 2.4f, 3.2f, 10.5f, 11.5f, 0f, 1.2f); FSolid("Handler_A", 12.68f, 17.12f, 0f, 1.79f, 0f, 2.5f); FSolid("Handler_B", 3.18f, 6.22f, 0f, 1.59f, 0f, 2.2f);
            // stair, platform, their rails and posts
            PRamp("Stair_Metal", 3.05f, 0f, 7.585f, 3.605f, 14.57f, 15.71f); /* ends just above the slab: a lip of 1.6 cm here stopped the player */ foreach (float y in new[] { 14.545f, 15.665f }) PSlant("Stair_Rail", 3.15f, 0.05f, 7.62f, 3.6f, y - 0.03f, y + 0.03f, 2.1f); FSolid("Platform_Metal", 7.6f, 17.7f, 14.5f, 15.7f, 3.39f, 3.6f); FSolid("Platform_Metal", 16.4f, 17.7f, 7.6f, 14.5f, 3.39f, 3.6f); FSolid("Platform_Metal", 15.45f, 16.4f, 7.6f, 10.4f, 3.39f, 3.6f);
            PFence("Rail", 7.6f, 16.44f, 14.50f, 14.55f, 3.6f, 5.8f); PFence("Rail", 16.40f, 16.45f, 10.36f, 14.55f, 3.6f, 5.8f); PFence("Rail", 15.45f, 16.45f, 10.36f, 10.41f, 3.6f, 5.8f); PFence("Rail", 15.45f, 15.50f, 7.6f, 10.4f, 3.6f, 5.8f); PFence("Rail", 15.45f, 18f, 7.60f, 7.65f, 3.6f, 5.8f); PFence("Rail", 17.70f, 18f, 7.6f, 16f, 3.6f, 5.8f); PFence("Rail", 7.6f, 18f, 15.70f, 16f, 3.6f, 5.8f);
            PlaPosts();
            // tool store: steel mesh all round, open at the south end
            PFence("Cage", 22.86f, 22.94f, 9.2f, 16f, 0f, 3.6f); PFence("Cage", 24.05f, 26f, 9.16f, 9.24f, 0f, 3.6f); PFence("Cage", 22.9f, 24.05f, 9.16f, 9.24f, 2.15f, 3.6f);
            // gallery: the main and its feet
            FSolid("Main", 4.9f, 26f, 19.28f, 20f, 0f, 1.36f); FSolid("Valve", 18.25f, 18.95f, 18.98f, 19.3f, 0.7f, 1.4f);
            // the lift's car
            FSolid("Car_LiftFloor", -2.4f, 0.0f, 17.1f, 19.2f, -0.5f, 0.002f); FSolid("Car", -2.4f, -2.08f, 17f, 19.3f, 0f, 2.4f); FSolid("Car", -2.4f, -0.02f, 16.9f, 17.20f, 0f, 2.4f); FSolid("Car", -2.4f, -0.02f, 19.10f, 19.4f, 0f, 2.4f); FSolid("Car", -2.4f, -0.2f, 17f, 19.3f, 2.30f, 2.6f);
        }

        // ------------------------------------------------------------------ rooms, machines, things
        static void PlaRooms()
        {
            Group("Rooms"); foreach (var file in new[] { "Pla_Room", "Pla_Mach", "Pla_Steel" }) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(PlaModels + file + ".fbx").GetComponentsInChildren<MeshFilter>(true))
            {
                string n = f.name; bool probe = f.sharedMesh.uv2.Length == 0; var g = Single(n, group, probe ? "probe" : "map"); named[n] = new List<GameObject> { g }; var r = g.GetComponent<MeshRenderer>(); bool big = file == "Pla_Room" && n != "Marks" && n != "Frames" || n == "Casing" || n == "Tank_A" || n == "Tank_B" || n == "Handler_A" || n == "Handler_B";
                if (big) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic); if (file == "Pla_Room" && n != "Marks") r.shadowCastingMode = ShadowCastingMode.TwoSided; if (n == "Marks" || n.StartsWith("Gutter") || n == "Cage_Mesh" || n == "Inlet_Guard" || n == "Duct_Hangers") r.shadowCastingMode = ShadowCastingMode.Off;
                if (n == "Platform_Rail" || n == "Stair_Rail" || n == "Pit_Rail" || n == "Trays" || n == "Hall_Pipes" || n == "Gallery_Lines" || n == "Gallery_Brackets" || n == "Pipe_Brackets" || n == "Tank_Pipes" || n == "Crane_Rails") r.scaleInLightmap = 0.55f; if (n == "Hall_Ceiling" || n == "Hall_Beams" || n == "Shaft_Wall" || n == "Riser" || n == "Hall_Ducts") r.scaleInLightmap = 0.5f; if (n == "Hall_Floor" || n == "Pit" || n == "Gallery_Floor") r.scaleInLightmap = 1.25f;
            }
        }
        static GameObject Still(string part, float x, float y, float z, float yaw, string name = null, float pitch = 0f, float roll = 0f) => Put(part, x, y, z, yaw, "map", name, pitch, roll);
        static GameObject Prop(string part, float x, float y, float z, float yaw, bool solid = false, string name = null, float pitch = 0f, float roll = 0f) { var g = Put("Prop_" + part + "@Sta", x, y, z, yaw, "probe", name, pitch, roll); if (solid) Box(g, 0.02f); if (x > 25.4f || x > 18.3f && x < 18.7f) { var e = new GameObject("Light_From").transform; e.SetParent(g.transform, false); e.position = F(x > 22f ? 24.9f : 19.4f, y, z + 0.25f); foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.probeAnchor = e; } return g; }   // on a shelf: the light in front of it, not the shade between two boards
        static void PlaThings()
        {
            Group("Machines"); Still("Motor", 9.62f, 8.6f, -0.15f, 0f); Still("Pedestal", 8.78f, 8.6f, -0.15f, 0f); Still("Starter_Body", 12.95f, 8.6f, 0f, 0f); Still("Pit_Pump", 6.6f, 6.1f, -2.5f, 0f);
            Plate("starter", 12.45f, 8.236f, 0.62f, 0f, 0.24f); Plate("maker", 7.7f, 7.225f, -0.35f, 0f, 0.34f);
            Group("Crane"); Put("P_Crane_Bridge", 12.75f, 8f, 6.30f, 0f); Put("P_Crane_Winch", 13.5f, 10.8f, 6.30f, 0f);
            Group("Water"); foreach (var (p, x, y, z, m) in new[] { ("Pit_Water", 0f, 0f, -1.745f, "pitwater"), ("Puddle_A", 20.15f, 18.72f, 0.0015f, "water"), ("Puddle_B", 15.1f, 18.55f, 0.0015f, "water"), ("Puddle_B", 13.0f, 6.2f, 0.0015f, "water") }) { var g = Put(p, x, y, z, 0f, "none"); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = PM(m); r.shadowCastingMode = ShadowCastingMode.Off; }

            // hall: only what a hall like this holds
            Group("Hall"); Still("Pipe_Stock", 9.6f, 15.62f, 0f, 0f); FSolid("Pipe_Stock", 8.1f, 11.1f, 15.4f, 16f, 0f, 0.35f); Prop("HandTruck", 17.55f, 13.6f, 0f, -90f, true); Prop("Barrel", 17.5f, 7.2f, 0f, 20f, true); Prop("Barrel", 17.45f, 6.45f, 0f, 75f, true); Prop("OilCan", 17.5f, 7.15f, 0.935f, 130f); Prop("Extinguisher", 17.86f, 4.35f, 0.62f, -90f); Prop("Extinguisher", 0.16f, 2.55f, 0.62f, 90f); Prop("Ladder", 4.9f, 15.86f, 0f, 0f, true); Prop("Toolbox", 13.1f, 7.86f, 0f, 24f, true); Prop("Crate", 5.2f, 12.4f, 0f, 80f, true); Prop("ToolCart", 13.4f, 12.0f, 0f, -12f, true);

            // workshop: the bench with the arm, shelves, the drill, the compressor
            Group("Workshop"); var bench = Still("Bench", 20.7f, 7.05f, 0f, 180f); FSolid("Bench", 19.6f, 21.8f, 6.3f, 7.08f, 0f, 0.905f); Still("Perfo", 20.7f, 6.302f, 1.05f, 180f); Prop("Vice", 21.45f, 6.92f, 0.905f, 180f); Prop("Wrench", 21.2f, 6.335f, 1.32f, 180f); Prop("Wrench2", 21.05f, 6.335f, 1.40f, 180f); Prop("Hammer", 20.35f, 6.335f, 1.36f, 180f); Prop("Hacksaw", 20.0f, 6.34f, 1.58f, 180f); Prop("Screwdriver", 20.88f, 6.33f, 1.44f, 180f); Prop("OilTin", 19.75f, 6.45f, 0.905f, 160f); Prop("Thermos", 19.95f, 6.52f, 0.905f, 40f); Prop("Wrench3", 20.05f, 6.90f, 0.905f, 70f);
            Prop("DrillPress", 24.9f, 6.68f, 0.90f, 180f); Still("Bench", 24.6f, 7.05f, 0f, 180f); FSolid("Bench", 23.5f, 25.7f, 6.3f, 7.08f, 0f, 0.905f); Prop("PowerBox", 23.9f, 6.62f, 0.905f, 175f); Prop("ToolChest", 25.68f, 8.35f, 0f, -90f, true); Prop("Compressor", 18.72f, 13.9f, 0f, 0f, true);
            Still("Shelf_Rack", 18.80f, 8.0f, 0f, 90f); FSolid("Shelf", 18.3f, 18.82f, 7.0f, 9.0f, 0f, 2.1f); Prop("CardBox", 18.58f, 7.5f, 0.52f, 88f); Prop("CardBox", 18.56f, 8.1f, 0.52f, 95f); Prop("Jerrycan", 18.56f, 8.6f, 0.52f, 20f); Prop("Toolbox", 18.57f, 7.6f, 1.02f, 92f); Prop("OilTin", 18.5f, 8.3f, 1.02f, 60f); Prop("OilTin", 18.6f, 8.5f, 1.02f, 100f); Prop("CardBox", 18.58f, 8.5f, 1.52f, 84f); Prop("Meter", 18.55f, 7.6f, 1.52f, 90f);
            Prop("Bin", 22.35f, 6.75f, 0f, 180f, true); Prop("Broom", 25.75f, 9.0f, 0f, -90f); var stool = Put("Prop_Stool@Sta", 21.75f, 7.75f, 0f, 30f, "none"); FChair(stool, 6f);
            // the tool store
            Still("Shelf_Rack", 25.50f, 11.0f, 0f, -90f); FSolid("Shelf", 25.48f, 26f, 10.0f, 12.0f, 0f, 2.1f); Still("Shelf_Rack", 25.50f, 13.1f, 0f, -90f); FSolid("Shelf", 25.48f, 26f, 12.1f, 14.1f, 0f, 2.1f); Prop("Toolbox", 25.73f, 10.5f, 0.52f, -88f); Prop("Meter", 25.72f, 11.2f, 1.02f, -90f); Prop("CardBox", 25.74f, 11.6f, 0.52f, -93f); Prop("PowerBox", 25.72f, 12.6f, 0.52f, -90f); Prop("CardBox", 25.74f, 13.5f, 1.02f, -86f); Prop("Jerrycan", 25.72f, 13.0f, 0.52f, -70f); Prop("OilCan", 25.7f, 12.7f, 1.52f, -40f); Prop("CardBox", 25.74f, 10.7f, 1.52f, -92f); Still("Cable_Drum", 25.2f, 9.75f, 0f, 60f); PRound("Drum", 25.2f, 9.75f, 0.34f, 0f, 0.66f);
            // the iron bar that lies where it slid to
            Still("Iron_Bar", 18.95f, 12.35f, 0f, 74f, "Iron_Bar");

            // gallery
            Group("Gallery"); Prop("Barrel", 25.4f, 17.0f, 0f, 45f, true); Prop("Extinguisher", 11.6f, 16.46f, 0.62f, 180f); Prop("Toolbox", 17.4f, 18.55f, 0f, 200f, true); Prop("Wrench", 17.75f, 18.42f, 0.02f, 40f, false, null, 90f);
        }
        static void PlaSigns()
        {
            Group("Signs"); const float e = 0.0015f;
            // names over the doors: dark green, the same on both sides
            Plate("hall", e, 4.95f, 1.90f, 90f, 0.62f); Plate("switch", 18f - e, 1.92f, 1.90f, -90f, 0.52f); Plate("shop", 18f - e, 9.35f, 1.90f, -90f, 0.52f); Plate("gallery", 14.35f, 16f - e, 1.90f, 0f, 0.52f); Plate("gallery", 20.85f, 16f - e, 1.90f, 0f, 0.52f); Plate("lab", e, 16.83f, 1.86f, 90f, 0.70f); Plate("store", 22.858f, 10.4f, 1.95f, -90f, 0.42f); Plate("hall", 14.5f, 16.3f + e, 1.60f, 180f, 0.52f); Plate("keepshut", 13f, 16.3f + e, 2.52f, 180f, 0.44f);
            // what a thing is and how it is worked
            Plate("shutter2", 18f - e, 12.35f, 1.55f, -90f, 0.34f); Plate("shutter", 23.95f, 16f - e, 1.62f, 0f, 0.30f); Plate("shutter", 20.93f, 16f - e, 1.50f, 0f, 0.30f); Plate("volt", 18f - e, 1.92f, 1.52f, -90f, 0.24f); Plate("volt_t", 18f - e, 1.92f, 1.36f, -90f, 0.24f); Plate("ears", 18f - e, 13.0f, 1.62f, -90f, 0.22f); Plate("ears_t", 18f - e, 13.0f, 1.475f, -90f, 0.22f);
            Plate("c_main", 22.45f, 0.7518f, 2.075f, 180f, 0.32f); for (int i = 0; i < 4; i++) Plate("feed_" + (i + 1), FeedX(i), 0.7518f, 1.77f, 180f, 0.36f); Plate("tape_0", FeedX(2) + 0.01f, 0.7518f, 1.43f, 180f, 0.17f, 2f); Plate("tape_1", 22.62f, 0.7518f, 1.545f, 180f, 0.12f, -2f);
            Plate("c_water", 16.45f, 20f - e, 1.60f, 0f, 0.40f); Plate("water", 18.60f, 20f - e, 1.62f, 0f, 0.34f); Plate("drain", 15.0f, 20f - e, 1.62f, 0f, 0.32f); Plate("nostep", 9.5f, 19.345f, 1.12f, 0f, 0.26f); Plate("p_water", 12.6f, 19.345f, 1.12f, 0f, 0.30f);
            Plate("spin", 12.45f, 8.236f, 0.32f, 0f, 0.16f); Plate("floor3", 12.0f, 16f - e, 5.15f, 0f, 0.30f); Plate("rot", 10.6f, 5.376f, 0.72f, 0f, 0.32f); Plate("rot", 5.876f, 8.0f, 0.72f, -90f, 0.32f);
        }
        static float FeedX(int i) => 21.70f - 0.60f * i;

        [MenuItem("VANTH/Facility/Build the plant")] public static void PlaMenu() => Debug.Log(PlaBuild());
        public static string PlaBuild()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != PlaScene) return $"[plant] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Nothing was touched.";
            Kit(true); try
            {
                parts.Clear(); named.Clear(); swaps.Clear(); void From(string dir, string end) { foreach (var p in Directory.GetFiles(dir, "*.fbx")) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshFilter>(true)) parts[f.name + end] = f.gameObject; } From(PlaModels, ""); From("Assets/PostArtifact/Station/Models/", "@Sta"); From(FacModels, "@Fac"); foreach (var m in StaUsed()) swaps[m] = A<Material>(PlaMats + "Pla_S_" + m.name.Substring(4) + ".mat");
                foreach (var (a, b) in new[] { ("Sta_bulb", "bat_on"), ("Sta_tubeoff", "bat_off") }) foreach (var m in StaUsed().Where(q => q.name == a).ToList()) swaps[m] = PM(b);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); world = new GameObject("World").transform; darkLamps = Group("Lamps_Dark"); powerLamps = Group("Lamps_Power"); bothLamps = Group("Lamps_Both");
                RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 1f; RenderSettings.fog = false;
                PlaRooms(); PlaSolids(); PlaThings(); PlaSigns(); PlaPlay(); PlaLamps(); PlaProbeGroups(); PlaAir(); Group("Rest"); int lighter = PlaSimpler(); PlaRoomsOfLight(); PlaShow(true);
                Directory.CreateDirectory("Assets/Scenes/Facility"); EditorSceneManager.SaveScene(scene, PlaScene); AssetDatabase.SaveAssets(); return $"[plant] built: {Object.FindObjectsByType<MeshRenderer>().Length} renderers, {named.Count} kinds, {Object.FindObjectsByType<Light>().Length} lights";
            }
            finally { Kit(false); }
        }
    }
}
