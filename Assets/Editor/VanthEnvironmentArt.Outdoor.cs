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
    /// The outdoor visual upgrade (VANTH_Suspended only). Purely visual: it never moves, adds, removes or resizes
    /// anything with a collider, and it never edits a material, renderer or setting the Citadel interior uses.
    ///
    ///  - Outdoor-only materials (V_Out_*) replace the shared concrete materials on the outdoor scene's renderers.
    ///    They use VANTH/Outdoor Concrete with scanned 4K sets (ambientCG, CC0) packed in Blender
    ///    (ArtSource/Blender/Outdoor/vanth_outdoor_textures.py), anti-tiling, world-space weathering and the
    ///    existing formwork panels. The shared V_Concrete_* materials (used inside the Citadel) are left as they are.
    ///  - Clouds get outdoor-only materials on a new cloud shader (sun-lit, depth-softened).
    ///  - The outdoor camera gets its own renderer (PC_Renderer_Outdoor, a copy of the shared one) carrying the
    ///    volumetric atmosphere and a wider ambient occlusion; the shared renderer and quality settings are not
    ///    changed, so the interior renders exactly as before.
    /// Runs at the end of the environment art pass (so a map rebuild keeps it), or on its own from the menu.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string OutTexDir = "Assets/Art/Textures/Outdoor";
        const string OutMatDir = MatDir + "/Outdoor";
        const string OutdoorScene = "Assets/Scenes/VANTH_Suspended.unity";
        const string SharedRendererPath = "Assets/Settings/PC_Renderer.asset";
        const string OutdoorRendererPath = "Assets/Settings/PC_Renderer_Outdoor.asset";
        const string PCAssetPath = "Assets/Settings/PC_RPAsset.asset";

        [MenuItem("VANTH/Apply Outdoor Visual Upgrade")]
        static void OutdoorMenu() => Debug.Log(ApplyOutdoorUpgrade(true));

        /// <summary>One outdoor surface: which shared material it replaces and how it looks.</summary>
        struct OutSurface
        {
            public string shared, outName, set;
            public Color tint; public float tile, smooth, normal, pours, streaks, grime, panels;
        }

        static readonly OutSurface[] OutSurfaces =
        {
            // the walkable floors: a smooth cast slab, a little sheen, the panel grid kept
            new OutSurface { shared = "V_Concrete_Floor", outName = "V_Out_Floor", set = "Out_CastSmooth", tint = new Color(1.02f, 1.04f, 1.07f), tile = 3.2f, smooth = 0.85f, normal = 1f, pours = 0.08f, streaks = 0.05f, grime = 0.14f, panels = 0.8f },
            // walls: board-formed bunker concrete
            new OutSurface { shared = "V_Concrete_Wall", outName = "V_Out_Wall", set = "Out_BoardFormed", tint = new Color(1.0f, 1.03f, 1.06f), tile = 3.6f, smooth = 0.8f, normal = 1.1f, pours = 0.12f, streaks = 0.3f, grime = 0.2f, panels = 0.85f },
            // the dark structures
            new OutSurface { shared = "V_Concrete_Dark", outName = "V_Out_Dark", set = "Out_DarkSmooth", tint = new Color(0.72f, 0.75f, 0.8f), tile = 4.2f, smooth = 0.8f, normal = 1f, pours = 0.12f, streaks = 0.3f, grime = 0.22f, panels = 0.85f },
            // the pale structures (were "warm"; pale cold grey since the art pass)
            new OutSurface { shared = "V_Concrete_Warm", outName = "V_Out_Pale", set = "Out_Pale", tint = new Color(0.86f, 0.9f, 0.95f), tile = 4f, smooth = 0.75f, normal = 1f, pours = 0.1f, streaks = 0.32f, grime = 0.2f, panels = 0.85f },
            // the citadel's outer shell: same dark identity, formwork concrete with tie holes
            new OutSurface { shared = "V_Concrete_Citadel", outName = "V_Out_CitadelShell", set = "Out_Formwork", tint = new Color(0.34f, 0.36f, 0.39f), tile = 4.8f, smooth = 0.7f, normal = 1f, pours = 0.08f, streaks = 0.22f, grime = 0.15f, panels = 0.6f },
            // recesses: deep and dark
            new OutSurface { shared = "V_Recess", outName = "V_Out_Recess", set = "Out_Formwork", tint = new Color(0.15f, 0.16f, 0.18f), tile = 4f, smooth = 0.5f, normal = 0.8f, pours = 0.05f, streaks = 0.1f, grime = 0.1f, panels = 0.4f },
            // surf fins: smoother poured concrete, pale
            new OutSurface { shared = "V_Concrete_SurfFin", outName = "V_Out_SurfFin", set = "Out_CastSmooth", tint = new Color(1.06f, 1.09f, 1.13f), tile = 2.8f, smooth = 1.05f, normal = 0.8f, pours = 0.06f, streaks = 0.15f, grime = 0.08f, panels = 0f },
        };

        public static string ApplyOutdoorUpgrade(bool save)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != OutdoorScene) return $"[outdoor] skipped: active scene is {scene.path}, not the outdoor world";
            var log = new System.Text.StringBuilder();
            log.AppendLine(ImportOutdoorTextures());
            log.AppendLine(ApplyOutdoorMaterials());
            log.AppendLine(ApplyOutdoorClouds());
            log.AppendLine(ApplyOutdoorRenderer());
            log.AppendLine(ApplyOutdoorLighting());
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        // ------------------------------------------------------------------ textures
        static string ImportOutdoorTextures()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { OutTexDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                bool normal = p.EndsWith("_Normal.jpg"), color = p.EndsWith("_Color.jpg");
                bool cloud = p.Contains("Cloud");
                var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool srgb = color || (cloud && false);
                int max = p.Contains("Weathering") ? 4096 : 4096;
                bool dirty = imp.textureType != want || imp.sRGBTexture != srgb || imp.maxTextureSize != max || !imp.mipmapEnabled
                             || imp.textureCompression != TextureImporterCompression.CompressedHQ || imp.anisoLevel != 8 || imp.wrapMode != (cloud && p.Contains("Puffs") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat);
                if (!dirty) continue;
                imp.textureType = want;
                imp.sRGBTexture = srgb;
                imp.maxTextureSize = max;
                imp.mipmapEnabled = true;
                imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7 on desktop (BC5 for normals)
                imp.anisoLevel = 8;
                imp.filterMode = FilterMode.Trilinear;
                imp.wrapMode = cloud && p.Contains("Puffs") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.alphaIsTransparency = cloud && p.Contains("Puffs");
                imp.SaveAndReimport();
                n++;
            }
            return $"[outdoor] textures: {n} (re)imported at 4096, mipmapped, BC7/BC5, aniso 8";
        }

        static Texture2D OT(string name, string ext = ".jpg") => AssetDatabase.LoadAssetAtPath<Texture2D>($"{OutTexDir}/{name}{ext}");

        // ------------------------------------------------------------------ concrete
        static string ApplyOutdoorMaterials()
        {
            if (!AssetDatabase.IsValidFolder(OutMatDir)) AssetDatabase.CreateFolder(MatDir, "Outdoor");
            var shader = Shader.Find("VANTH/Outdoor Concrete");
            if (shader == null) return "[outdoor] materials: shader VANTH/Outdoor Concrete missing";
            var weather = OT("Out_Weathering", ".png");
            var panelN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/VANTH_Panels_DetailNormal.png");
            var swap = new Dictionary<Material, Material>();
            foreach (var s in OutSurfaces)
            {
                var shared = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{s.shared}.mat");
                if (shared == null) continue;
                string path = $"{OutMatDir}/{s.outName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader) { name = s.outName }; AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetTexture("_BaseMap", OT(s.set + "_Color"));
                m.SetTexture("_NormalMap", OT(s.set + "_Normal"));
                m.SetTexture("_MaskMap", OT(s.set + "_Mask", ".png"));
                m.SetTexture("_WeatherMap", weather);
                m.SetTexture("_PanelNormal", panelN);
                m.SetColor("_BaseColor", s.tint);
                m.SetFloat("_TileMeters", s.tile);
                m.SetFloat("_SmoothScale", s.smooth);
                m.SetFloat("_NormalStrength", s.normal);
                m.SetFloat("_PourVariation", s.pours);
                m.SetFloat("_StreakStrength", s.streaks);
                m.SetFloat("_GrimeStrength", s.grime);
                m.SetFloat("_PanelStrength", s.panels);
                m.SetFloat("_PanelMeters", PanelTileMetres);
                m.SetFloat("_WeatherMeters", 64f);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                swap[shared] = m;
            }
            int renderers = 0, slots = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && swap.TryGetValue(mats[i], out var o)) { mats[i] = o; changed = true; slots++; }
                if (changed) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); renderers++; }
            }
            return $"[outdoor] materials: {swap.Count} outdoor-only 4K materials; {slots} material slots on {renderers} outdoor renderers switched (shared V_Concrete_* untouched)";
        }

        // ------------------------------------------------------------------ clouds
        static string ApplyOutdoorClouds()
        {
            var shader = Shader.Find("VANTH/OutdoorCloud");
            if (shader == null) return "[outdoor] clouds: shader VANTH/OutdoorCloud missing";
            var sheet = OT("Out_CloudSheet", ".png");
            var puffs = OT("Out_CloudPuffs", ".png");
            var swap = new Dictionary<Material, Material>();
            int slots = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (src.name.StartsWith("V_Out_Cloud_"))   // already upgraded: re-tune from its original
                        src = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_{src.name.Substring(6)}.mat");
                    if (src == null || !src.name.StartsWith("V_Cloud_") || src.shader == null || src.shader.name != "VANTH/CloudLayer") continue;
                    if (!swap.TryGetValue(src, out var m))
                    {
                        string path = $"{OutMatDir}/V_Out_{src.name.Substring(2)}.mat";
                        m = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                        m.shader = shader;
                        m.CopyMatchingPropertiesFromMaterial(src);   // place, size, colours, coverage, motion: as before
                        bool mass = src.name == "V_Cloud_Mass";
                        var scale = src.GetTextureScale("_BaseMap");
                        m.SetTexture("_BaseMap", mass ? puffs : sheet);
                        m.SetTextureScale("_BaseMap", scale);
                        m.SetTexture("_DetailMap", sheet);
                        m.SetFloat("_DetailScale", mass ? 1.3f : 3.5f);
                        m.SetFloat("_Erode", mass ? 0.4f : 0.3f);
                        m.SetFloat("_BaseShade", mass ? 0.7f : 1f);
                        m.SetFloat("_SoftDistance", mass ? 40f : 25f);
                        m.SetColor("_SunGlow", mass ? new Color(0.42f, 0.44f, 0.47f) : new Color(0.3f, 0.32f, 0.35f));
                        m.SetFloat("_SilverPower", mass ? 5f : 8f);
                        m.renderQueue = src.renderQueue;
                        m.enableInstancing = true;
                        EditorUtility.SetDirty(m);
                        swap[src] = m;
                    }
                    mats[i] = m; changed = true; slots++;
                }
                if (changed) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); }
            }
            return $"[outdoor] clouds: {swap.Count} outdoor cloud materials (2048 sheet, 1024 masses, sun-lit, depth-softened) on {slots} renderers";
        }

        // ------------------------------------------------------------------ renderer + atmosphere
        static string ApplyOutdoorRenderer()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(OutdoorRendererPath) == null)
                AssetDatabase.CopyAsset(SharedRendererPath, OutdoorRendererPath);
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(OutdoorRendererPath);
            if (data == null) return "[outdoor] renderer: could not create " + OutdoorRendererPath;

            // the volumetric atmosphere (only on this renderer)
            var atmo = data.rendererFeatures.Find(x => x is Vanth.Environment.VanthAtmosphereFeature) as Vanth.Environment.VanthAtmosphereFeature;
            if (atmo == null)
            {
                atmo = ScriptableObject.CreateInstance<Vanth.Environment.VanthAtmosphereFeature>();
                atmo.name = "VanthAtmosphere";
                AssetDatabase.AddObjectToAsset(atmo, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(atmo, out string _, out long id);
                var so = new SerializedObject(data);
                var list = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = atmo;
                map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var sAtmo = new SerializedObject(atmo);
            sAtmo.FindProperty("shader").objectReferenceValue = Shader.Find("Hidden/VANTH/OutdoorAtmosphere");
            sAtmo.ApplyModifiedPropertiesWithoutUndo();
            atmo.settings = new Vanth.Environment.VanthAtmosphereFeature.Settings();   // the tuned defaults
            atmo.SetActive(true);

            // ambient occlusion at the scale of the architecture (the interior keeps its own, on the shared renderer)
            foreach (var feat in data.rendererFeatures)
            {
                if (feat == null || feat.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(feat);
                so.FindProperty("m_Settings.Radius").floatValue = 0.6f;
                so.FindProperty("m_Settings.Intensity").floatValue = 0.6f;
                so.FindProperty("m_Settings.Falloff").floatValue = 160f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(data);

            // register it on the pipeline assets (appended: the default renderer, used everywhere else, stays index 0)
            int index = AddRenderer(PCAssetPath, data);
            // on the low quality level the outdoor camera keeps that level's own default renderer at the same index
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
                acd.SetRenderer(index);
                EditorUtility.SetDirty(acd);
                cams++;
            }
            return $"[outdoor] renderer: {OutdoorRendererPath} (index {index}) with volumetric atmosphere + wide SSAO on {cams} outdoor camera(s); shared renderer untouched";
        }

        static int AddRenderer(string assetPath, ScriptableRendererData data)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == data) return i;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return list.arraySize - 1;
        }

        // ------------------------------------------------------------------ lighting
        static string ApplyOutdoorLighting()
        {
            // The volumetric air now carries part of the distance haze, so the flat distance fog thins a little and
            // turns a shade colder. Sun, ambient and the amber puzzle lights are left exactly as they were.
            RenderSettings.fogDensity = 0.00085f;
            RenderSettings.fogColor = new Color(0.56f, 0.61f, 0.68f);
            return "[outdoor] lighting: distance fog 0.00095 -> 0.00085 (volumetric air takes the rest), colder fog colour";
        }
    }
}
