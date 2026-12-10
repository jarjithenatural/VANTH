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
    /// The Citadel interior visual upgrade (scene Citadel_Stage_01_TheThreshold only; the Stage II maze, the
    /// Threshold, is never opened or touched). Purely visual: it never moves, adds, removes or resizes anything with
    /// a collider, and it never edits a material, texture or renderer the outdoor world or the Threshold uses.
    ///
    ///  - Interior-only materials (V_CitIn_*) replace the shared concrete and the iron on the interior's renderers only
    ///    (the forecourt, causeway, facade and gate frames outside keep theirs). They use VANTH/Citadel Surface with
    ///    4K sets: the scanned concrete already in the project and new Blender-baked stone and iron
    ///    (ArtSource/Blender/Citadel/vanth_citadel_textures.py), interior seepage, the panel grid and micro detail.
    ///  - The Citadel camera gets its own renderer (PC_Renderer_Citadel, a copy of the shared one) with volumetric
    ///    air that catches the sun through the openings and the lamps, and ambient occlusion tuned for rooms.
    ///  - Baked, box-projected reflection probes for each room, dimmed at runtime with the Citadel's own darkening.
    ///  - Dust that shows only where light catches it.
    /// Puzzle pieces (mirrors, lenses, beams, lumen stones, white lines, checkpoints) keep their materials.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string CitScene = "Assets/Scenes/Citadel/Citadel_Stage_01_TheThreshold.unity";
        const string CitTexDir = "Assets/Art/Textures/Citadel";
        const string CitMatDir = "Assets/Citadel/Materials/Interior";
        const string CitadelRendererPath = "Assets/Settings/PC_Renderer_Citadel.asset";
        const string CitProbeDir = "Assets/Citadel/Probes";

        [MenuItem("VANTH/Apply Citadel Interior Upgrade")]
        static void CitadelMenu() => Debug.Log(ApplyCitadelUpgrade(true, true));

        struct CitSurface
        {
            public string src, dst, set, srcDir; public bool scan;
            public Color tint; public float tile, smooth, normal, metallic, pours, seep, grime, panels, micro; public bool straight;
        }

        static readonly CitSurface[] CitSurfaces =
        {
            // floors and treads: honed dark stone, foot-worn sheen
            new CitSurface { src = "V_Concrete_Floor", dst = "V_CitIn_Floor", set = "Cit_Stone", tint = new Color(0.98f, 1f, 1.03f), tile = 2.6f, smooth = 1f, normal = 1f, pours = 0.08f, seep = 0f, grime = 0.12f, panels = 0.35f, micro = 0.45f },
            // walls: board-formed concrete, seepage running down
            new CitSurface { src = "V_Concrete_Wall", dst = "V_CitIn_Wall", set = "Out_BoardFormed", scan = true, straight = true, tint = new Color(0.86f, 0.89f, 0.93f), tile = 3.6f, smooth = 0.85f, normal = 1.1f, pours = 0.12f, seep = 0.3f, grime = 0.18f, panels = 0.85f, micro = 0.5f },
            // the dark masses (stair blocks, terraces, frames)
            new CitSurface { src = "V_Concrete_Dark", dst = "V_CitIn_Dark", set = "Out_DarkSmooth", scan = true, tint = new Color(0.64f, 0.67f, 0.72f), tile = 4.2f, smooth = 0.85f, normal = 1f, pours = 0.12f, seep = 0.25f, grime = 0.2f, panels = 0.85f, micro = 0.5f },
            // the Citadel's own body: formwork concrete with tie holes
            new CitSurface { src = "V_Concrete_Citadel", dst = "V_CitIn_Mass", set = "Out_Formwork", scan = true, straight = true, tint = new Color(0.3f, 0.32f, 0.35f), tile = 4.8f, smooth = 0.75f, normal = 1f, pours = 0.08f, seep = 0.22f, grime = 0.15f, panels = 0.6f, micro = 0.4f },
            // recesses
            new CitSurface { src = "V_Recess", dst = "V_CitIn_Recess", set = "Out_Formwork", scan = true, straight = true, tint = new Color(0.14f, 0.15f, 0.17f), tile = 4f, smooth = 0.55f, normal = 0.8f, pours = 0.05f, seep = 0.1f, grime = 0.1f, panels = 0.4f, micro = 0.3f },
            // iron: levers, cage, chains, sheave, grilles
            new CitSurface { src = "V_Cit_Iron", srcDir = "Assets/Citadel/Materials", dst = "V_CitIn_Iron", set = "Cit_Iron", straight = true, tint = new Color(1f, 1f, 1f), tile = 1.4f, smooth = 1f, normal = 1f, metallic = 1f, pours = 0.04f, seep = 0f, grime = 0.15f, panels = 0f, micro = 0.25f },
        };

        /// <summary>Groups that are outside the Citadel's walls (they keep their materials).</summary>
        static readonly string[] CitExterior = { "Citadel/Exterior", "Citadel/Entrance/Facade", "Citadel/Entrance/Frames" };

        static bool IsInterior(Transform t)
        {
            string path = t.name; for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            if (!path.StartsWith("Citadel/")) return false;
            foreach (var e in CitExterior) if (path == e || path.StartsWith(e + "/")) return false;
            return true;
        }

        public static string ApplyCitadelUpgrade(bool save, bool bakeProbes)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != CitScene) return $"[citadel] skipped: active scene is {scene.path}, not the Citadel interior";
            var log = new System.Text.StringBuilder();
            log.AppendLine(ImportCitadelTextures());
            log.AppendLine(ApplyCitadelMaterials());
            log.AppendLine(ApplyCitadelRenderer());
            log.AppendLine(ApplyCitadelDust());
            log.AppendLine(ApplyCitadelProbes(bakeProbes));
            log.AppendLine(ApplyCitadelAudio());
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return log.ToString();
        }

        // ------------------------------------------------------------------ textures
        static string ImportCitadelTextures()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CitTexDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                bool normal = p.Contains("_Normal."), color = p.EndsWith("_Color.jpg");
                var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool dirty = imp.textureType != want || imp.sRGBTexture != color || imp.maxTextureSize != 4096 || !imp.mipmapEnabled
                             || imp.textureCompression != TextureImporterCompression.CompressedHQ || imp.anisoLevel != 8 || imp.wrapMode != TextureWrapMode.Repeat;
                if (!dirty) continue;
                imp.textureType = want;
                imp.sRGBTexture = color;
                imp.maxTextureSize = 4096;
                imp.mipmapEnabled = true;
                imp.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7 (BC5 for normals)
                imp.anisoLevel = 8;
                imp.filterMode = FilterMode.Trilinear;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.SaveAndReimport();
                n++;
            }
            return $"[citadel] textures: {n} (re)imported (max 4096, mipmapped, BC7/BC5, aniso 8)";
        }

        static Texture2D CT(string name, string ext = ".jpg") => AssetDatabase.LoadAssetAtPath<Texture2D>($"{CitTexDir}/{name}{ext}");

        // ------------------------------------------------------------------ materials
        static string ApplyCitadelMaterials()
        {
            if (!AssetDatabase.IsValidFolder(CitMatDir)) AssetDatabase.CreateFolder("Assets/Citadel/Materials", "Interior");
            var shader = Shader.Find("VANTH/Citadel Surface");
            if (shader == null) return "[citadel] materials: shader VANTH/Citadel Surface missing";
            var seep = CT("Cit_Seep", ".png");
            var micro = CT("Cit_Micro_Normal", ".png");
            var panelN = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/VANTH_Panels_DetailNormal.png");
            var swap = new Dictionary<Material, Material>();
            foreach (var s in CitSurfaces)
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>($"{s.srcDir ?? MatDir}/{s.src}.mat");
                if (src == null) continue;
                string path = $"{CitMatDir}/{s.dst}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader) { name = s.dst }; AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                Texture2D Tx(string suffix, string ext) => s.scan ? OT(s.set + suffix, ext) : CT(s.set + suffix, ext);
                m.SetTexture("_BaseMap", Tx("_Color", ".jpg"));
                m.SetTexture("_NormalMap", Tx("_Normal", ".jpg"));
                m.SetTexture("_MaskMap", Tx("_Mask", ".png"));
                m.SetTexture("_WeatherMap", seep);
                m.SetTexture("_PanelNormal", panelN);
                m.SetTexture("_DetailNormal", micro);
                m.SetColor("_BaseColor", s.tint);
                m.SetFloat("_TileMeters", s.tile);
                m.SetFloat("_SmoothScale", s.smooth);
                m.SetFloat("_NormalStrength", s.normal);
                m.SetFloat("_Metallic", s.metallic);
                m.SetFloat("_PourVariation", s.pours);
                m.SetFloat("_StreakStrength", s.seep);
                m.SetFloat("_GrimeStrength", s.grime);
                m.SetFloat("_PanelStrength", s.panels);
                m.SetFloat("_PanelMeters", PanelTileMetres);
                m.SetFloat("_WeatherMeters", 48f);
                m.SetFloat("_DetailStrength", s.micro);
                m.SetFloat("_DetailMeters", 0.7f);
                m.SetFloat("_AntiTileRotate", s.straight ? 0f : 1f);
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                swap[src] = m;
            }
            int renderers = 0, slots = 0, outside = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var mats = r.sharedMaterials; bool changed = false;
                bool inside = IsInterior(r.transform);
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !swap.TryGetValue(mats[i], out var o)) continue;
                    if (!inside) { outside++; continue; }
                    mats[i] = o; changed = true; slots++;
                }
                if (changed) { r.sharedMaterials = mats; EditorUtility.SetDirty(r); renderers++; }
            }
            return $"[citadel] materials: {swap.Count} interior-only materials; {slots} slots on {renderers} interior renderers switched; {outside} exterior slots left as they were";
        }

        // ------------------------------------------------------------------ renderer + air
        static string ApplyCitadelRenderer()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(CitadelRendererPath) == null)
                AssetDatabase.CopyAsset(SharedRendererPath, CitadelRendererPath);
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(CitadelRendererPath);
            if (data == null) return "[citadel] renderer: could not create " + CitadelRendererPath;

            var atmo = data.rendererFeatures.Find(x => x is Vanth.Environment.VanthAtmosphereFeature) as Vanth.Environment.VanthAtmosphereFeature;
            if (atmo == null)
            {
                atmo = ScriptableObject.CreateInstance<Vanth.Environment.VanthAtmosphereFeature>();
                atmo.name = "VanthCitadelAir";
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
            sAtmo.FindProperty("shader").objectReferenceValue = Shader.Find("Hidden/VANTH/CitadelAtmosphere");
            sAtmo.ApplyModifiedPropertiesWithoutUndo();
            atmo.settings = CitadelAir();
            atmo.SetActive(true);

            foreach (var feat in data.rendererFeatures)
            {
                if (feat == null || feat.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(feat);
                so.FindProperty("m_Settings.Radius").floatValue = 0.45f;
                so.FindProperty("m_Settings.Intensity").floatValue = 0.9f;
                so.FindProperty("m_Settings.Falloff").floatValue = 90f;
                so.ApplyModifiedPropertiesWithoutUndo();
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
                acd.SetRenderer(index); EditorUtility.SetDirty(acd); cams++;
            }
            return $"[citadel] renderer: {CitadelRendererPath} (index {index}) with volumetric air (sun shafts + lamps) and room-scale SSAO on {cams} camera(s); shared renderer untouched";
        }

        /// <summary>The air inside: nearly uniform with height, following the live fog (0.0036 at rest).</summary>
        public static Vanth.Environment.VanthAtmosphereFeature.Settings CitadelAir() => new Vanth.Environment.VanthAtmosphereFeature.Settings
        {
            steps = 16, maxDistance = 150f, density = 0.002f, baseHeight = 0f, falloff = 4000f,
            ambientScale = 0.55f, referenceFog = 0.0036f, sunStrength = 0.7f, anisotropy = 0.6f, pointStrength = 0.5f,
        };

        static T Ensure<T>(GameObject go) where T : Component { var c = go.GetComponent<T>(); return c ? c : go.AddComponent<T>(); }

        // ------------------------------------------------------------------ dust
        static string ApplyCitadelDust()
        {
            var shader = Shader.Find("VANTH/CitadelDust");
            if (shader == null) return "[citadel] dust: shader VANTH/CitadelDust missing";
            string mpath = $"{CitMatDir}/V_CitIn_Dust.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, mpath); }
            m.shader = shader;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Clouds/VANTH_Mote.png"));
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);

            var root = GameObject.Find("CitadelAtmosphere") ?? new GameObject("CitadelAtmosphere");
            var dustT = root.transform.Find("LitDust");
            var dust = dustT ? dustT.gameObject : new GameObject("LitDust");
            dust.transform.SetParent(root.transform, false);
            var ps = Ensure<ParticleSystem>(dust);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.035f);
            main.startColor = new Color(1f, 1f, 1f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 3500; main.gravityModifier = -0.0015f;
            var em = ps.emission; em.enabled = true; em.rateOverTime = 260f;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 14f, 26f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.12f; noise.frequency = 0.15f; noise.scrollSpeed = 0.05f; noise.quality = ParticleSystemNoiseQuality.Low;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var pr = dust.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = m; pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = ShadowCastingMode.Off; pr.receiveShadows = false; pr.maxParticleSize = 0.02f;
            Ensure<Vanth.Citadel.CitadelDust>(dust);
            EditorUtility.SetDirty(dust);
            return "[citadel] dust: camera-following lit dust (visible only where the sun or a lamp catches it), 3500 max";
        }

        // ------------------------------------------------------------------ reflection probes
        struct ProbeSpot { public string name; public Vector3 at, boxCentre, boxSize; }

        static readonly ProbeSpot[] CitProbes =
        {
            new ProbeSpot { name = "Throat",     at = new Vector3(0f, 4f, 117f),    boxCentre = new Vector3(0f, 10f, 117f),   boxSize = new Vector3(40f, 40f, 94f) },
            new ProbeSpot { name = "Hall_South", at = new Vector3(0f, -30f, 245f),  boxCentre = new Vector3(0f, 20f, 247f),   boxSize = new Vector3(120f, 130f, 150f) },
            new ProbeSpot { name = "Hall_North", at = new Vector3(0f, -30f, 395f),  boxCentre = new Vector3(0f, 20f, 395f),   boxSize = new Vector3(120f, 130f, 150f) },
            new ProbeSpot { name = "Door",       at = new Vector3(0f, -10f, 470f),  boxCentre = new Vector3(0f, 10f, 486f),   boxSize = new Vector3(28f, 60f, 22f) },
            new ProbeSpot { name = "Descent_Hi", at = new Vector3(0f, -40f, 560f),  boxCentre = new Vector3(0f, -25f, 570f),  boxSize = new Vector3(22f, 110f, 140f) },
            new ProbeSpot { name = "Descent_Lo", at = new Vector3(0f, -110f, 700f), boxCentre = new Vector3(0f, -95f, 700f),  boxSize = new Vector3(22f, 110f, 130f) },
            new ProbeSpot { name = "Relay",      at = new Vector3(0f, -128f, 817f), boxCentre = new Vector3(0f, -114f, 817f), boxSize = new Vector3(60f, 48f, 84f) },
            new ProbeSpot { name = "Well",       at = new Vector3(0f, -122f, 896f), boxCentre = new Vector3(0f, -103f, 896f), boxSize = new Vector3(50f, 70f, 62f) },
        };

        static string ApplyCitadelProbes(bool bake)
        {
            if (!AssetDatabase.IsValidFolder(CitProbeDir)) AssetDatabase.CreateFolder("Assets/Citadel", "Probes");
            var root = GameObject.Find("CitadelAtmosphere") ?? new GameObject("CitadelAtmosphere");
            var pRootT = root.transform.Find("ReflectionProbes");
            var pRoot = pRootT ? pRootT.gameObject : new GameObject("ReflectionProbes");
            pRoot.transform.SetParent(root.transform, false);
            if (pRoot.GetComponent<Vanth.Citadel.CitadelProbeDimmer>() == null) pRoot.AddComponent<Vanth.Citadel.CitadelProbeDimmer>();
            int baked = 0;
            foreach (var s in CitProbes)
            {
                var t = pRoot.transform.Find("Probe_" + s.name);
                var go = t ? t.gameObject : new GameObject("Probe_" + s.name);
                go.transform.SetParent(pRoot.transform, false);
                go.transform.position = s.at;
                var p = Ensure<ReflectionProbe>(go);
                p.mode = ReflectionProbeMode.Baked;
                p.boxProjection = true;
                p.center = s.boxCentre - s.at;
                p.size = s.boxSize;
                p.resolution = 256;
                p.hdr = true;
                p.blendDistance = 4f;
                p.importance = 1;
                p.nearClipPlane = 0.3f; p.farClipPlane = 400f;
                p.clearFlags = ReflectionProbeClearFlags.Skybox;
                EditorUtility.SetDirty(go);
                if (bake && Lightmapping.BakeReflectionProbe(p, $"{CitProbeDir}/Probe_{s.name}.exr")) baked++;
            }
            if (bake)   // assign the baked cubemaps explicitly (the scene has no lighting data asset to hold them)
                foreach (var s in CitProbes)
                {
                    var p = pRoot.transform.Find("Probe_" + s.name).GetComponent<ReflectionProbe>();
                    p.mode = ReflectionProbeMode.Custom;
                    p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>($"{CitProbeDir}/Probe_{s.name}.exr");
                }
            return $"[citadel] reflection probes: {CitProbes.Length} box-projected room probes ({baked} baked at 256, HDR)";
        }
    }
}
