using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Parkour.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.District;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds Residential_District from the Blender blocks (ArtSource/Blender/District). Materials and textures: DistrictLook.
    /// Setup imports, Build makes the scene. Both can be run again at any time; neither writes to another scene.
    /// </summary>
    public static class DistrictBuilder
    {
        const string Root = "Assets/District", Mats = Root + "/Materials/", Models = Root + "/Models/", StationPath = "Assets/Scenes/Citadel/Memory_Station.unity", PostPath = Root + "/District_Post.asset";
        // Blender (x east, y north, z up) to the world: the district's lift car then stands exactly where the station's car stands
        static readonly Vector3 Origin = new Vector3(-23.8f, -0.9f, 358.4f); static readonly Quaternion Turn = Quaternion.Euler(0, 90, 0);
        static Vector3 W(float x, float y, float z) => Origin + Turn * new Vector3(x, z, y);
        static readonly Color Haze = new Color(0.565f, 0.580f, 0.592f);

        class Places { public List<float[]> trees = new List<float[]>(), smoke = new List<float[]>(), lit = new List<float[]>(); public Dictionary<string, Vector3> points = new Dictionary<string, Vector3>(); public List<Vector3> slide = new List<Vector3>(); public List<(string name, Vector3 at, char face)> locks = new List<(string, Vector3, char)>(); }
        static float[] Floats(string s) => Regex.Matches(s, @"-?\d+\.?\d*(?:[eE][-+]?\d+)?").Cast<Match>().Select(m => float.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        static Places Read()
        {
            var t = File.ReadAllText(Models + "District_Places.json"); var p = new Places();
            string Part(string key) { int a = t.IndexOf("\"" + key + "\""); int b = t.IndexOf('\n', a); int e = new[] { "trees", "smoke", "lit", "points", "slide", "locks" }.Select(k => t.IndexOf("\"" + k + "\"")).Where(i => i > a).DefaultIfEmpty(t.Length).Min(); return t.Substring(a + key.Length + 3, e - a - key.Length - 3); }
            foreach (var (k, list) in new[] { ("trees", p.trees), ("smoke", p.smoke), ("lit", p.lit) }) foreach (Match m in Regex.Matches(Part(k), @"\[([^\[\]]+)\]")) list.Add(Floats(m.Groups[1].Value));
            foreach (Match m in Regex.Matches(Part("points"), "\"(\\w+)\":\\s*\\[([^\\]]+)\\]")) { var f = Floats(m.Groups[2].Value); p.points[m.Groups[1].Value] = W(f[0], f[1], f[2]); }
            foreach (Match m in Regex.Matches(Part("slide"), @"\[([^\[\]]+)\]")) { var f = Floats(m.Groups[1].Value); p.slide.Add(W(f[0], f[1], f[2])); }
            foreach (Match m in Regex.Matches(Part("locks"), "\"(\\w+)\",\\s*\\[([^\\[\\]]+)\\],\\s*\"(\\w)\"")) { var f = Floats(m.Groups[2].Value); p.locks.Add((m.Groups[1].Value, W(f[0], f[1], f[2]), m.Groups[3].Value[0])); }
            return p;
        }

        // ================================================================== materials and models
        static readonly string[] Files = { "District_Blocks0", "District_Blocks1", "District_Blocks2", "District_Blocks3", "District_CityA", "District_CityB", "District_CityC", "District_CityD", "District_Props", "District_Trees" };
        public static string Setup()
        {
            foreach (var d in new[] { "Materials", "Models", "Textures" }) if (!AssetDatabase.IsValidFolder(Root + "/" + d)) AssetDatabase.CreateFolder(Root, d);
            AssetDatabase.Refresh(); string said = DistrictLook.Materials(); 
            var sky = Mat("District_Sky", Shader.Find("Vanth/DistrictSky")); sky.SetColor("_Haze", Haze); sky.SetColor("_Pale", new Color(0.64f, 0.652f, 0.665f)); sky.SetColor("_Dark", new Color(0.375f, 0.388f, 0.408f)); sky.SetColor("_Soot", new Color(0.40f, 0.385f, 0.37f)); sky.SetVector("_City", new Vector4(-1, 0, 0, 0)); EditorUtility.SetDirty(sky);
            AssetDatabase.SaveAssets();
            foreach (var f in Files)
            {
                var i = (ModelImporter)AssetImporter.GetAtPath(Models + f + ".fbx"); i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importBlendShapes = i.importVisibility = false; i.isReadable = false; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.indexFormat = ModelImporterIndexFormat.Auto; i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                i.SaveAndReimport(); foreach (var k in AssetDatabase.LoadAllAssetsAtPath(Models + f + ".fbx").OfType<Material>().Select(q => q.name).Concat(i.GetExternalObjectMap().Keys.Select(q => q.name)).Distinct().ToList()) { var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + "District_" + k + ".mat"); if (m) i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), k), m); else if (k != "col") Debug.LogError("[district] no material " + k); }
                i.SaveAndReimport();
            }
            Post(); AssetDatabase.SaveAssets(); return $"[district] {said}; models imported";
        }
        static Material Mat(string name, Shader s) { var p = Mats + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s; return m; }
        static VolumeProfile Post()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath); if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, PostPath); }
            T Get<T>() where T : VolumeComponent { if (p.TryGet<T>(out var c)) return c; c = p.Add<T>(); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            Get<Tonemapping>().mode.Override(TonemappingMode.ACES); var a = Get<ColorAdjustments>(); a.postExposure.Override(1.55f); a.contrast.Override(-5f); a.saturation.Override(-12f);
            var w = Get<WhiteBalance>(); w.temperature.Override(-4f); w.tint.Override(-1f); var b = Get<Bloom>(); b.threshold.Override(1.2f); b.intensity.Override(0.07f); b.scatter.Override(0.6f); var v = Get<Vignette>(); v.intensity.Override(0.2f); v.smoothness.Override(0.45f); var g = Get<FilmGrain>(); g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.16f); g.response.Override(0.8f);
            foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return p;
        }

        // ================================================================== the scene
        static Transform world; static Transform Group(string n) { var t = new GameObject(n).transform; t.SetParent(world, false); return t; }

        public static string Build()
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) return "[district] an open scene has unsaved changes: nothing done";
            var places = Read(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var stage = new GameObject("District").AddComponent<DistrictStage>(); stage.gameObject.AddComponent<DistrictPlayer>(); stage.gameObject.AddComponent<DistrictHud>(); world = new GameObject("World").transform; world.SetParent(stage.transform, false); stage.world = world.gameObject;

            // blocks: one object per building or group, colliders beside them
            var blocks = Group("Blocks"); blocks.SetPositionAndRotation(Origin, Turn); var solids = Group("Solids"); solids.SetPositionAndRotation(Origin, Turn); int drawn = 0, solid = 0; var free = Group("Movable"); free.SetPositionAndRotation(Origin, Turn);
            foreach (var mf in Files.Where(f => f != "District_Trees").SelectMany(f => AssetDatabase.LoadAssetAtPath<GameObject>(Models + f + ".fbx").GetComponentsInChildren<MeshFilter>()))
            {
                if (Regex.IsMatch(mf.name, "^(Loose|Swing|Sway)_")) { Single(mf, free); drawn++; continue; }
                bool only = mf.name.StartsWith("COL_"); var g = new GameObject(mf.name.Replace("COL_", "Solid_")); g.transform.SetParent(only ? solids : blocks, false); g.isStatic = true; GameObjectUtility.SetStaticEditorFlags(g, only ? 0 : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.ReflectionProbeStatic);
                if (only || mf.name.EndsWith("_C")) { g.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; solid++; }
                if (only) continue; g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials; r.lightProbeUsage = LightProbeUsage.Off; drawn++;
                bool far = Regex.IsMatch(mf.name, "^(City|Hill|L\\d|D9|Tower|Boiler)"), flat = Regex.IsMatch(mf.name, "^(Blood|Marks|Paper|Weeds_|Grass_)"); if (flat || Regex.IsMatch(mf.name, "^(Props|Small|Wires)")) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                float cut = Regex.IsMatch(mf.name, "_Fine$") ? 150 : mf.name.StartsWith("Small") ? 110 : mf.name.StartsWith("Weeds") ? 60 : mf.name.StartsWith("Grass") ? 48 : 0; if (cut > 0 && !far) { var lod = g.AddComponent<LODGroup>(); var b = mf.sharedMesh.bounds.size; float size = Mathf.Max(b.x, b.y, b.z); lod.SetLODs(new[] { new LOD(Mathf.Min(0.9f, size / (2f * (cut + size * 0.5f) * Mathf.Tan(35f * Mathf.Deg2Rad)) * QualitySettings.lodBias), new Renderer[] { r }) }); lod.RecalculateBounds(); }
                r.shadowCastingMode = far || flat ? ShadowCastingMode.Off : ShadowCastingMode.On; if (mf.name.StartsWith("City")) { r.receiveShadows = false; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
            }
            var kinds = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "District_Trees.fbx").GetComponentsInChildren<MeshFilter>().ToDictionary(m => m.name); var trees = Group("Trees");
            foreach (var t in places.trees)
            {
                string k = "TREE_" + (int)t[3]; var g = new GameObject("Tree"); g.transform.SetParent(trees, false); g.transform.SetPositionAndRotation(W(t[0], t[1], t[2]), Quaternion.Euler(0, 90f - t[4] * Mathf.Rad2Deg, 0)); g.transform.localScale = Vector3.one * t[5]; bool near = t[1] > 20 && t[1] < 150 && t[0] > 0 && t[0] < 190, two = kinds.ContainsKey(k + "_L1");
                MeshRenderer Part(string name, bool shadow) { var o = new GameObject(name); o.transform.SetParent(g.transform, false); o.AddComponent<MeshFilter>().sharedMesh = kinds[name].sharedMesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = kinds[name].GetComponent<MeshRenderer>().sharedMaterials; r.lightProbeUsage = LightProbeUsage.Off; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r; }
                if (!two) Part(k, near); else if (!near) Part(k + "_L1", false); else { var a = Part(k, t[3] != 3); var b = Part(k + "_L1", false); var lod = g.AddComponent<LODGroup>(); var size = kinds[k].sharedMesh.bounds.size; float big = Mathf.Max(size.x, size.y, size.z) * t[5]; lod.SetLODs(new[] { new LOD(big / (2f * (t[3] == 3 ? 16f : 34f) * Mathf.Tan(35f * Mathf.Deg2Rad)) * QualitySettings.lodBias, new Renderer[] { a }), new LOD(0.002f, new Renderer[] { b }) }); lod.RecalculateBounds(); }
                if (near && t[3] == 3) { var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.16f; c.height = 1.7f; c.center = Vector3.up * 0.6f; }
                if (near && t[3] == 4)      // the trunk that broke: a stump, and the rest leaning from it
                {
                    var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.2f; c.height = 2.7f; c.center = Vector3.up * 1.15f; Vector3 p0 = new Vector3(0.3f, 2.05f, 0.05f), p1 = new Vector3(3.9f, 0.25f, 1.0f); var log = new GameObject("Log").transform; log.SetParent(g.transform, false); log.localPosition = (p0 + p1) / 2; log.localRotation = Quaternion.LookRotation(p1 - p0); log.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.28f, 0.28f, (p1 - p0).magnitude);
                }
                if (near && t[3] != 3 && t[3] != 4) { var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.2f; c.height = 3f; c.center = Vector3.up * 1.4f; }
            }
            Uses(places); Light(places); Smoke(places); Ash(); var car = Car(stage); Systems(stage, places); Air(stage); Mirrors(); Physics.SyncTransforms(); var heard = DistrictSound.Build(stage, world, W, free.Cast<Transform>().Where(t => t.name.StartsWith("Sway_")).ToList(), stage.air.floor, stage.air.floorBox);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Mats + "District_Sky.mat"); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.655f, 0.685f, 0.725f); RenderSettings.ambientEquatorColor = new Color(0.53f, 0.55f, 0.57f); RenderSettings.ambientGroundColor = new Color(0.30f, 0.295f, 0.28f); RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.00034f; RenderSettings.fogColor = Haze; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = SkyCube(); RenderSettings.reflectionIntensity = 0.8f;
            EditorSceneManager.SaveScene(scene, DistrictStage.ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); if (!list.Exists(s => s.path == DistrictStage.ScenePath)) { int at = list.FindIndex(s => s.path == StationPath); list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(DistrictStage.ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            AssetDatabase.SaveAssets(); return $"[district] {drawn} drawn, {solid} solid, {places.trees.Count} trees, {car}, sound: {heard}";
        }

        /// Light things that can be pushed, the swing's seat, the washing: each one an object of its own, turning about its own middle.
        static void Single(MeshFilter mf, Transform group)
        {
            var g = new GameObject(mf.name); g.transform.SetParent(group, false); g.transform.localPosition = mf.transform.position; g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials; r.lightProbeUsage = LightProbeUsage.Off; r.shadowCastingMode = ShadowCastingMode.On;
            if (mf.name.StartsWith("Swing")) { g.AddComponent<SwingSeat>(); return; } if (mf.name.StartsWith("Sway")) return;
            var c = g.AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = mf.sharedMesh; var b = g.AddComponent<Rigidbody>(); b.interpolation = RigidbodyInterpolation.Interpolate; b.isKinematic = true; var t = g.AddComponent<LooseThing>();
            void Is(float mass, float speed, float force, float hop, int sound) { b.mass = mass; t.pushSpeed = speed; t.pushForce = force; t.hop = hop; t.sound = sound; }
            switch (mf.name.Split('_')[1]) { case "Trashbag": Is(5, 4.2f, 34, 0.22f, 0); break; case "PlasticCrate": Is(2.5f, 4.4f, 36, 0.20f, 2); break; case "WoodCrate": Is(9, 2.8f, 24, 0.06f, 1); break; case "Chair": Is(4, 3.8f, 30, 0.12f, 2); break; case "Tyre": Is(9, 2.7f, 24, 0.05f, 4); break; case "Rim": Is(8, 2.8f, 24, 0.05f, 5); break; case "Wheelchair": Is(15, 2.6f, 20, 0.0f, 5); t.grip = 0.16f; break; default: Is(8, 3.0f, 26, 0.10f, 3); break; }
            var lod = g.AddComponent<LODGroup>(); var s = mf.sharedMesh.bounds.size; float size = Mathf.Max(s.x, s.y, s.z); lod.SetLODs(new[] { new LOD(size / (2f * 110f * Mathf.Tan(35f * Mathf.Deg2Rad)) * QualitySettings.lodBias, new Renderer[] { r }) }); lod.RecalculateBounds();
        }

        /// What answers to the E key: the slide, and the doors and gates that stay shut.
        static void Uses(Places p)
        {
            var g = Group("Uses"); var s = new GameObject("Slide").AddComponent<PlaygroundSlide>(); s.transform.SetParent(g, false); s.up = p.slide.Take(4).ToArray(); s.down = p.slide.Skip(4).ToArray(); s.transform.position = Vector3.Lerp(p.slide[0], p.slide[2], 0.45f) + Vector3.up * 0.55f; s.reach = 2.4f;
            var clips = Enumerable.Range(1, 5).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/MemoryStation/Door_Locked_0{i}.wav")).Where(c => c).ToArray();
            foreach (var (name, at, face) in p.locks) { var d = new GameObject(name).AddComponent<LockedDoor>(); d.transform.SetParent(g, false); d.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Turn * (face == 'N' ? Vector3.forward : face == 'S' ? Vector3.back : face == 'E' ? Vector3.right : Vector3.left))); d.gate = name.StartsWith("Gate"); d.clips = clips; d.reach = 2.3f; }
        }

        static void Light(Places p)
        {
            var g = Group("Light"); var sun = new GameObject("Daylight").AddComponent<Light>(); sun.transform.SetParent(g, false); sun.type = LightType.Directional; sun.color = new Color(1f, 0.965f, 0.915f); sun.intensity = 0.95f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.72f; sun.shadowNormalBias = 0.6f;
            sun.transform.rotation = Quaternion.LookRotation(-(Turn * new Vector3(-0.72f, 0.62f, -0.46f)).normalized); RenderSettings.sun = sun;      // low in the south-west, behind the cloud
            Light Lamp(string n, Vector3 at, LightType t, float power, float range, Color c, bool shadow) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = at; l.type = t; l.intensity = power; l.range = range; l.color = c; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; if (t == LightType.Spot) { l.transform.rotation = Quaternion.Euler(90, 0, 0); l.spotAngle = 165; l.innerSpotAngle = 90; } return l; }
            var cold = new Color(0.86f, 0.95f, 1f); Lamp("Hall_1", W(70.9f, 122.4f, 3.62f), LightType.Spot, 9f, 7.5f, cold, true); Lamp("Hall_1_Fill", W(70.9f, 122.4f, 2.6f), LightType.Point, 0.8f, 5f, cold, false); Lamp("Hall_2", W(70.9f, 119.5f, 3.62f), LightType.Spot, 5f, 6f, cold, true); Lamp("Stairs", W(66.95f, 125.1f, 5.98f), LightType.Spot, 4.5f, 6.5f, new Color(1f, 0.93f, 0.8f), true);
            // behind the two gates: one old lamp each, so the stairs can be seen to go on and the bars throw their shadow
            Aim(Lamp("Stairs_Upper", W(67.9f, 118.45f, 6.72f), LightType.Spot, 3.2f, 9f, new Color(1f, 0.86f, 0.62f), true), W(67.5f, 124.3f, 4.3f)); Aim(Lamp("Stairs_Cellar", W(66.3f, 118.25f, 1.52f), LightType.Spot, 2.2f, 8f, new Color(1f, 0.82f, 0.56f), true), W(66.2f, 124.4f, 1.1f)); void Aim(Light l, Vector3 to) { l.transform.rotation = Quaternion.LookRotation(to - l.transform.position); l.spotAngle = 150f; l.innerSpotAngle = 70f; } Lamp("Stairs_Fill", W(66.9f, 122.6f, 2.0f), LightType.Point, 0.35f, 4f, cold, false);
            foreach (var q in p.lit) Lamp("Street", W(q[0], q[1], q[2] - 0.05f), LightType.Spot, 4f, 13f, new Color(1f, 0.9f, 0.74f), false);
        }

        /// The height of the ground as a picture, for dirt that splashes up the walls, and where the hall is.
        static void Air(DistrictStage stage)
        {
            const string path = Root + "/Materials/District_Floor.asset"; const int w = 280, h = 400; var lo = new Vector2(-5f, 165f); const float step = 0.5f; Physics.SyncTransforms(); var ground = world.GetComponentsInChildren<MeshCollider>().First(c => c.name == "Ground_C");
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!t) { t = new Texture2D(w, h, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; AssetDatabase.CreateAsset(t, path); }
            var f = new ushort[w * h]; for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) f[j * w + i] = Mathf.FloatToHalf(ground.Raycast(new Ray(new Vector3(lo.x + (i + 0.5f) * step, 60, lo.y + (j + 0.5f) * step), Vector3.down), out var hit, 140) ? hit.point.y : -60f); t.SetPixelData(f, 0); t.Apply(false); EditorUtility.SetDirty(t);
            var a = stage.gameObject.AddComponent<DistrictAir>(); a.floor = t; a.floorBox = new Vector4(lo.x, lo.y, 1f / (w * step), 1f / (h * step)); var b = new Bounds(); b.SetMinMax(Vector3.Min(W(65.4f, 117.95f, -2f), W(73.25f, 126.35f, 8f)), Vector3.Max(W(65.4f, 117.95f, -2f), W(73.25f, 126.35f, 8f))); a.hall = b; stage.air = a; a.enabled = false; a.enabled = true;
        }

        // ---- pictures of the surroundings for glass, puddles, paint and metal: each fitted to the street or room it was taken in
        static readonly (string n, float x, float y, float z, float x0, float y0, float z0, float x1, float y1, float z1, int size, int weight, float blend)[] Views =
        {
            ("Yard_West", 58, 84, 3.2f, 27.8f, 42, -8, 82, 118, 17, 512, 1, 6), ("Yard_East", 106, 88, 3.4f, 82, 42, -8, 134.2f, 118, 17, 512, 1, 6),
            ("Linden_West", 50, 31, -3.2f, 3, 20, -12, 92, 42, 14, 512, 2, 4), ("Linden_East", 122, 32, -3.6f, 92, 20, -12, 146, 43, 14, 512, 2, 4),
            ("School_South", 157, 62, 1.0f, 146, 20, -12, 178, 92, 16, 512, 2, 4), ("School_North", 157, 116, 4.2f, 145.8f, 92, -6, 178, 147, 18, 512, 2, 4),
            ("Entrance", 71, 114.2f, 2.1f, 60, 108, -1, 82, 118, 14, 512, 3, 2), ("Hall", 70.9f, 122.2f, 1.75f, 68.62f, 118.05f, 0.1f, 73.2f, 126.3f, 3.75f, 256, 5, 0.15f), ("Stairs", 67.0f, 125.1f, 4.6f, 65.4f, 118.05f, -2, 68.62f, 126.3f, 7.6f, 256, 4, 0.15f)
        };
        static void Mirrors()
        {
            var g = Group("Mirrors"); foreach (var v in Views)
            {
                var r = new GameObject("Mirror_" + v.n).AddComponent<ReflectionProbe>(); r.transform.SetParent(g, false); r.transform.position = W(v.x, v.y, v.z); r.mode = ReflectionProbeMode.Custom; r.resolution = v.size; r.hdr = true; r.boxProjection = true; Vector3 a = W(v.x0, v.y0, v.z0), b = W(v.x1, v.y1, v.z1), lo = Vector3.Min(a, b) - Vector3.one * v.blend, hi = Vector3.Max(a, b) + Vector3.one * v.blend;
                r.center = (lo + hi) / 2 - r.transform.position; r.size = hi - lo; r.importance = v.weight; r.blendDistance = v.blend; r.nearClipPlane = 0.1f; r.farClipPlane = 6000f; r.clearFlags = ReflectionProbeClearFlags.Skybox; r.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(Root + "/Mirrors/Mirror_" + v.n + ".exr");
            }
        }
        /// Takes the pictures anew, in the open scene, with the renderer the game uses. After Build, when walls, light or materials have changed. Which: numbers of Views, all if none.
        /// They are kept as panoramas; the import makes blurred copies of them for rough surfaces.
        public static string Mirror(params int[] which)
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Mirrors")) AssetDatabase.CreateFolder(Root, "Mirrors"); var list = Object.FindObjectsByType<ReflectionProbe>().Where(r => r.name.StartsWith("Mirror_")).ToDictionary(r => r.name.Substring(7)); var ash = GameObject.Find("Ash"); if (ash) ash.SetActive(false); var stage = Object.FindAnyObjectByType<DistrictStage>(); float car = stage.liftAir.weight; stage.liftAir.weight = 0f; DistrictAir.NearShadows = false; int n = 0;
            foreach (var i in which.Length > 0 ? which : Enumerable.Range(0, Views.Length).ToArray())
            {
                var v = Views[i]; var r = list[v.n]; var path = Root + "/Mirrors/Mirror_" + v.n + ".exr"; var c = new GameObject("cube").AddComponent<Camera>(); c.enabled = false; c.transform.position = r.transform.position; c.nearClipPlane = 0.1f; c.farClipPlane = 6500f; c.clearFlags = CameraClearFlags.Skybox; var d = c.GetUniversalAdditionalCameraData(); d.SetRenderer(4); d.renderPostProcessing = false;
                var cube = new RenderTexture(v.size, v.size, 24, RenderTextureFormat.ARGBHalf) { dimension = TextureDimension.Cube }; c.RenderToCubemap(cube); var flat = new RenderTexture(v.size * 4, v.size * 2, 0, RenderTextureFormat.ARGBHalf); cube.ConvertToEquirect(flat); RenderTexture.active = flat; var t = new Texture2D(flat.width, flat.height, TextureFormat.RGBAHalf, false, true); t.ReadPixels(new Rect(0, 0, flat.width, flat.height), 0, 0); t.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(path, t.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); Object.DestroyImmediate(c.gameObject); Object.DestroyImmediate(cube); Object.DestroyImmediate(flat); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path);
                if (im.textureShape != TextureImporterShape.TextureCube) { im.textureShape = TextureImporterShape.TextureCube; im.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; im.sRGBTexture = false; im.mipmapEnabled = true; im.maxTextureSize = v.size; im.wrapMode = TextureWrapMode.Clamp; im.filterMode = FilterMode.Trilinear; im.textureCompression = TextureImporterCompression.CompressedHQ; var q = new TextureImporterSettings(); im.ReadTextureSettings(q); q.cubemapConvolution = TextureImporterCubemapConvolution.Specular; q.seamlessCubemap = true; im.SetTextureSettings(q); im.SaveAndReimport(); }
                r.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(path); EditorUtility.SetDirty(r); n++;
            }
            DistrictAir.NearShadows = true; stage.liftAir.weight = car; if (ash) ash.SetActive(true); EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); return n + " pictures of the surroundings";
        }

        static void Smoke(Places p)
        {
            var g = Group("Smoke"); var q = new GameObject("q").AddComponent<MeshFilter>(); var path = Root + "/Models/District_SmokeCard.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); Object.DestroyImmediate(q.gameObject);
            if (!m) { m = new Mesh { name = "District_SmokeCard" }; const int N = 12; var v = new List<Vector3>(); var uv = new List<Vector2>(); var f = new List<int>(); for (int i = 0; i <= N; i++) for (int k = 0; k < 2; k++) { v.Add(new Vector3(k - 0.5f, i / (float)N, 0)); uv.Add(new Vector2(k, i / (float)N)); } for (int i = 0; i < N; i++) { int a = i * 2; f.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); } m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(f, 0); m.bounds = new Bounds(new Vector3(0, 0.5f, 0), new Vector3(8, 1.2f, 8)); AssetDatabase.CreateAsset(m, path); }
            int n = 0; foreach (var s in p.smoke) Column(s[0], s[1], s[2], s[3], s[3] * 0.24f, 0.8f); Column(128, -30, -26, 70, 11, 0.6f); Column(196, 172, 30, 55, 7, 0.55f);     // two fires close by: the block below the street, the torn nine-storey one
            void Column(float x, float y, float z, float h, float w, float d) { var t = new GameObject("Smoke_" + n); t.transform.SetParent(g, false); t.transform.position = W(x, y, z); t.transform.localScale = new Vector3(w, h, w); t.AddComponent<MeshFilter>().sharedMesh = m; var r = t.AddComponent<MeshRenderer>(); var mat = Mat("District_Smoke_" + n, Shader.Find("Vanth/DistrictSmoke")); mat.SetFloat("_Seed", n * 3.7f); mat.SetFloat("_Density", d); mat.SetFloat("_Rise", h > 150 ? 0.010f : 0.045f); mat.SetFloat("_Lean", 1.3f + 0.3f * (n % 3)); EditorUtility.SetDirty(mat); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; n++; }
        }

        /// Ash that hangs in the air round the camera: one mesh of flakes, wrapped and moved by its shader, never inside a house.
        static void Ash()
        {
            var path = Root + "/Models/District_Ash.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!m) { m = new Mesh { name = "District_Ash" }; var r = new System.Random(4); var v = new List<Vector3>(); var uv = new List<Vector2>(); var seed = new List<Vector2>(); var f = new List<int>(); for (int i = 0; i < 700; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); var s = new Vector2((float)r.NextDouble(), (float)r.NextDouble()); for (int k = 0; k < 4; k++) { v.Add(p); uv.Add(new Vector2(k % 2 * 2 - 1, k / 2 * 2 - 1)); seed.Add(s); } int a = i * 4; f.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); } m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, seed); m.SetTriangles(f, 0); AssetDatabase.CreateAsset(m, path); }
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f); var g = new GameObject("Ash"); g.transform.SetParent(world, false); g.AddComponent<MeshFilter>().sharedMesh = m; var q = g.AddComponent<MeshRenderer>(); var mat = AssetDatabase.LoadAssetAtPath<Material>(Mats + "District_ashfall.mat"); q.sharedMaterial = mat; q.shadowCastingMode = ShadowCastingMode.Off; q.receiveShadows = false; q.lightProbeUsage = LightProbeUsage.Off; q.reflectionProbeUsage = ReflectionProbeUsage.Off;
            void Inside(string n, float x0, float y0, float x1, float y1) { var a = W(x0, y0, 0); var b = W(x1, y1, 0); mat.SetVector(n, new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z))); } Inside("_In0", 39, 117.7f, 123, 131); Inside("_In1", 132, 43.5f, 148, 56.2f); Inside("_In2", 43, 41.5f, 85, 48f); EditorUtility.SetDirty(mat);
        }

        static Cubemap SkyCube()
        {
            const string path = Root + "/Materials/District_SkyCube.asset"; var c = AssetDatabase.LoadAssetAtPath<Cubemap>(path); if (!c) { c = new Cubemap(128, TextureFormat.RGBAHalf, true); AssetDatabase.CreateAsset(c, path); }
            var g = new GameObject("cube").AddComponent<Camera>(); g.cullingMask = 0; g.clearFlags = CameraClearFlags.Skybox; g.transform.position = Vector3.up * 5000; g.RenderToCubemap(c); c.Apply(true); c.SmoothEdges(); Object.DestroyImmediate(g.gameObject); EditorUtility.SetDirty(c); return c;
        }

        // ------------------------------------------------------------------ the lift car, copied piece by piece from the station
        static string Car(DistrictStage stage)
        {
            var here = stage.gameObject.scene; var there = EditorSceneManager.OpenScene(StationPath, OpenSceneMode.Additive); var src = there.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ServiceLift>(true)).First(); LightProbes.Tetrahedralize();
            var maps = LightmapSettings.lightmaps; var lift = Object.Instantiate(src.gameObject); var solids = src.transform.parent.GetComponentsInChildren<Collider>(true).Where(c => Regex.IsMatch(c.name, "^Solid_(LiftFloor|Car_)")).Select(c => { var k = Object.Instantiate(c.gameObject); k.name = c.name; k.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); k.transform.localScale = c.transform.lossyScale; return k; }).ToList();
            lift.name = "ArrivalLift"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lift, here); lift.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation); var old = lift.GetComponent<ServiceLift>(); var a = lift.AddComponent<ArrivalLift>();
            a.upper = old.upper; a.lower = old.lower; a.travel = old.travel; a.seconds = old.seconds; a.lamps = old.lamps; a.lampFaces = old.lampFaces; a.shakes = old.shakes; a.relay = old.relay; a.brake = old.brake; a.openClip = old.openClip; a.output = old.output; a.doorway = old.doorway.center;
            // the light baked on the station's car goes with the copy
            var from = src.GetComponentsInChildren<Renderer>(true); var to = lift.GetComponentsInChildren<Renderer>(true); var mapped = new List<Renderer>(); var place = new List<Vector4>(); var probed = new List<Renderer>(); LightmapData used = null;
            for (int i = 0; i < from.Length; i++) { if (from[i].lightmapIndex >= 0 && from[i].lightmapIndex < maps.Length) { mapped.Add(to[i]); place.Add(from[i].lightmapScaleOffset); if (!from[i].name.StartsWith("Lift_Front")) used = maps[from[i].lightmapIndex]; } else probed.Add(to[i]); }
            var lights = new Dictionary<Renderer, float[]>(); for (int i = 0; i < from.Length; i++) { LightProbes.GetInterpolatedProbe(from[i].probeAnchor ? from[i].probeAnchor.position : from[i].bounds.center, from[i].lightProbeUsage == LightProbeUsage.Off ? null : from[i], out var sh); var f = new float[27]; for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) f[c * 9 + k] = sh[c, k]; lights[to[i]] = f; }
            var refl = there.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ReflectionProbe>(true)).First(r => r.name == "Reflection_Lift"); var probe = Object.Instantiate(refl.gameObject); probe.name = "Reflection_Lift"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(probe, here); probe.transform.SetPositionAndRotation(refl.transform.position, refl.transform.rotation); var rp = probe.GetComponent<ReflectionProbe>(); rp.mode = ReflectionProbeMode.Custom; rp.customBakedTexture = refl.bakedTexture;
            // what belongs to Room 380 stays there: the front, the call button, the needle, the lamps over the doors
            var inside = new Bounds(new Vector3(104.3f, 1.3f, 287.5f), new Vector3(3.4f, 3.2f, 3f)); var motor = lift.GetComponentInChildren<LoopSound>(true).gameObject;
            foreach (Transform t in lift.transform.Cast<Transform>().ToList()) if (t.gameObject != motor && (t.name == "Lift_Front" || t.name == "Lift_Needle" || t.name == "Call" || t.name == "Panel" || !t.name.StartsWith("Lift_") && !inside.Contains(t.position) || t.name == "Lift_Button" && !inside.Contains(t.position))) { mapped.RemoveAll(r => r && r.transform.IsChildOf(t)); probed.RemoveAll(r => r && r.transform.IsChildOf(t)); Object.DestroyImmediate(t.gameObject); }
            place = place.Where((_, i) => true).ToList(); a.mapped = mapped.Where(r => r).ToArray(); a.mapPlace = a.mapped.Select(r => { int i = System.Array.IndexOf(to, r); return from[i].lightmapScaleOffset; }).ToArray(); a.probed = probed.Where(r => r && !r.GetComponent<Light>()).ToArray(); a.probe = a.probed.SelectMany(r => lights[r]).ToArray(); if (used != null) { a.map = used.lightmapColor; a.mapDirection = used.lightmapDir; }
            a.ready = old.ready.Where(l => l).ToArray(); a.dark = old.moving.Concat(old.dead).Where(l => l).ToArray(); foreach (var l in a.lamps) l.enabled = true; Object.DestroyImmediate(old);
            foreach (var t in lift.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            motor.transform.SetParent(stage.transform, true); a.motor = motor.GetComponent<LoopSound>(); a.motor.room = new Bounds(); lift.transform.SetParent(world, true); probe.transform.SetParent(lift.transform, true); foreach (var s in solids) { UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(s, here); s.transform.SetParent(lift.transform, true); }
            EditorSceneManager.CloseScene(there, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(here); stage.lift = a; return $"car: {a.mapped.Length} mapped, {a.probed.Length} probed, {solids.Count} solids, map {(a.map ? a.map.name : "none")}";
        }

        // ------------------------------------------------------------------ volumes, places to begin again, the preview player
        static void Systems(DistrictStage stage, Places p)
        {
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(world, false); v.isGlobal = true; v.sharedProfile = Post(); var lv = new GameObject("PostProcessVolume_Car").AddComponent<Volume>(); lv.transform.SetParent(world, false); lv.isGlobal = true; lv.priority = 10; lv.weight = 0f; lv.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/PostArtifact/Station/Station_Post.asset"); stage.liftAir = lv;
            var marks = Group("Checkpoints"); Checkpoint Mark(string n, int i, Vector3 at, float yaw, Vector3 size) { var c = new GameObject(n).AddComponent<Checkpoint>(); c.transform.SetParent(marks, false); c.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); c.index = i; c.volumeSize = size; c.glowRenderers = new Renderer[0]; return c; }
            // yaw -90 looks down to the city (south)
            stage.checkpoints = new[] { Mark("DCP100_Lift", 100, new Vector3(104.15f, 0f, 287.5f), -90, new Vector3(2.6f, 3, 2.6f)), Mark("DCP101_Entrance", 101, W(70.9f, 114.5f, 0.02f), -90, new Vector3(8, 4, 4)), Mark("DCP102_LindenStreet", 102, W(125.5f, 36.5f, p.points["street"].y + 0.9f), 0, new Vector3(14, 5, 12)), Mark("DCP103_SchoolStreet", 103, W(152.6f, 60f, 0) + Vector3.up * (p.points["school"].y + 1.2f), 90, new Vector3(26, 6, 6)) };
            foreach (var c in stage.checkpoints.Skip(1)) if (Physics.Raycast(c.transform.position + Vector3.up * 6, Vector3.down, out var hit, 20)) c.transform.position = hit.point + Vector3.up * 0.02f;
            var preview = new GameObject("Preview"); preview.transform.SetParent(stage.transform, false); preview.SetActive(false); stage.preview = preview; var cp = stage.checkpoints[0];
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(preview.transform, false); player.transform.SetPositionAndRotation(cp.transform.position, cp.transform.rotation);
            var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(); var pivot = player.transform.Find("CameraPivot"); cam.farClipPlane = stage.farClip; cam.clearFlags = CameraClearFlags.Skybox; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(stage.cameraRenderer); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(preview.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = stage.checkpoints; mgr.fallHeight = stage.fallHeight; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>();
            var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false); var sound = audio.AddComponent<VanthAudio>(); sound.windScale = 0f; sound.droneScale = 0f; sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var held = new GameObject("AmberHeld"); held.transform.SetParent(pivot, false); held.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f); var amber = held.AddComponent<AmberHeld>(); amber.coreMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/PostArtifact/Station/Materials/Sta_amber.mat"); amber.haloMaterial = Find("V_LightColumn"); StationRoot.Dim(amber, pivot); stage.heldAmber = amber.coreMaterial;
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = sound; flow.amber = amber; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = W(80, 25, -4f); flow.menuLookAt = W(120, -300, -60);
            cam.gameObject.AddComponent<Interactor>().cam = cam;
        }
        static Material Find(string name) => AssetDatabase.FindAssets(name + " t:Material").Select(id => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id))).FirstOrDefault(m => m && m.name == name);
    }
}
