using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds CITADEL, STAGE I: THE THRESHOLD as its own scene (Assets/Scenes/Citadel/Citadel_Stage_01_TheThreshold.unity).
    /// It never touches another scene: it refuses to run over unsaved changes, writes only its own scene file, and
    /// reopens whatever scene was open before. Reuses the player prefab, checkpoints, materials, the amber light,
    /// the pause menu (GameFlow) and the audio of the Firmament; adds the Citadel's own pieces (Assets/Citadel,
    /// Assets/Art/Models/Citadel from ArtSource/Blender/Citadel).
    ///
    /// Layout (metres; +Z is forward, the way in):
    ///   ENTRANCE   z -70..170   forecourt under the sky, the gate (36 x 260 m), five telescoping frames, the throat
    ///                           (ribs, ceiling slits, three floor voids: the last hard parkour).
    ///   HALL       z 170..466   120 x 310 x 160 m. Balcony and giant stair down, colossal pillars converging toward
    ///                           the far end, high walkways, suspended formations, the three fragments.
    ///   DOOR       z 420..476   a dais and the sealed door with three recesses.
    ///   DESCENT    z 476..766   behind the door: a stair of giant steps going down into the dark.
    /// </summary>
    public static partial class VanthCitadelBuilder
    {
        const string Root = "Assets/Citadel";
        const string MeshDir = Root + "/Meshes";
        const string MatDir = Root + "/Materials";
        const string KitDir = "Assets/Art/Models/Citadel";
        const string MapMatDir = "Assets/VANTH_Map/Materials";
        const string PlayerPrefabPath = "Assets/VANTH_Map/Prefabs/VANTH_Player.prefab";
        const string CheckpointPrefabPath = "Assets/VANTH_Map/Prefabs/Checkpoint.prefab";
        const string MenuMusicPath = "Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3";
        const string SourcePostPath = "Assets/VANTH_Map/VANTH_Suspended_Post.asset";
        const string PostPath = Root + "/VANTH_Citadel_Post.asset";
        const string ShaftShaderPath = "Assets/Art/Atmosphere/LightShaft.shader";

        // Materials
        static Material mCit, mDark, mWall, mFloor, mRecess, mSteel, mEmber, mGlow, mVoid, mWhite, mFrag, mSocket, mIron, mShaft, mMote;

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
        static readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
        static Transform world;

        [MenuItem("VANTH/Citadel/Build Stage 01 - The Threshold")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var active = EditorSceneManager.GetActiveScene();
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != CitadelSave.ScenePath)
                    return $"[citadel] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Save it first; nothing was touched.";
            string previous = active.path;

            EnsureFolder("Assets/Scenes/Citadel"); EnsureFolder(Root); EnsureFolder(MeshDir); EnsureFolder(MatDir);
            meshCache.Clear(); checkpoints.Clear(); killZones.Clear(); burnZones.Clear();
            stoneRef = null; frag1Ref = null; relayRef = null; wellRef = null;
            ImportKit();
            Materials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            world = new GameObject("Citadel").transform;

            Environment();
            BuildExterior();
            BuildEntrance();
            BuildHall();
            BuildFragmentOne();
            var (lever, lift, frag2) = BuildFragmentTwo();
            var (panel, frag3) = BuildFragmentThree();
            var door = BuildDoor();
            BuildDescent();
            relayRef = BuildRelay();
            wellRef = BuildWell(relayRef);
            BuildFormations();
            BuildCheckpoints();
            BuildSystems(stoneRef, lever, lift, panel, new[] { frag1Ref, frag2, frag3 }, door);

            // Realtime lighting only, nothing baked (as the Firmament).
            const string lightingPath = Root + "/Citadel_Lighting.lighting";
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(lightingPath);
            if (lighting == null)
            {
                lighting = new LightingSettings { name = "Citadel_Lighting", bakedGI = false, realtimeGI = false };
                AssetDatabase.CreateAsset(lighting, lightingPath);
            }
            Lightmapping.lightingSettings = lighting;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, CitadelSave.ScenePath);
            AddToBuild(CitadelSave.ScenePath);
            AssetDatabase.SaveAssets();

            int colliders = Object.FindObjectsByType<Collider>().Length, renderers = Object.FindObjectsByType<Renderer>().Length;
            string report = $"[citadel] built {CitadelSave.ScenePath}: {renderers} renderers, {colliders} colliders, {checkpoints.Count} checkpoints";
            if (!string.IsNullOrEmpty(previous) && previous != CitadelSave.ScenePath) EditorSceneManager.OpenScene(previous);
            return report;
        }

        // =====================================================================
        // helpers
        // =====================================================================
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : world, false);
            return t;
        }

        static Mesh BoxMesh(Vector3 size, float bevel)
        {
            size = new Vector3(Rd(size.x), Rd(size.y), Rd(size.z)); bevel = Rd(bevel);
            string key = $"CBox_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_b{bevel:0.##}".Replace(',', '.');
            if (meshCache.TryGetValue(key, out var m) && m != null) return m;
            string path = $"{MeshDir}/{key}.asset";
            m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                m = VanthMeshes.BevelBox(key, size.x, size.y, size.z, bevel);
                AssetDatabase.CreateAsset(m, path);
            }
            meshCache[key] = m;
            return m;
        }

        static float Rd(float v) => Mathf.Round(v * 100f) / 100f;
        static float AutoBevel(Vector3 s) => Mathf.Clamp(Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.06f, 0.02f, 0.6f);

        /// <summary>A block: pivot at its bottom centre. Static (batched) unless 'moving'. BoxCollider unless collider = false.</summary>
        static GameObject B(Transform parent, string name, Vector3 size, Vector3 bottomCentre, Material mat, bool collider = true,
            float bevel = -1f, Vector3 euler = default, bool moving = false, bool shadows = true)
        {
            if (bevel < 0f) bevel = AutoBevel(size);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = bottomCentre;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, bevel);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size; bc.center = new Vector3(0f, size.y * 0.5f, 0f);
            }
            if (!moving) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        /// <summary>Box between two world-space x/y/z extents (min, max), for walls and slabs.</summary>
        static GameObject BX(Transform parent, string name, Vector3 min, Vector3 max, Material mat, bool collider = true, float bevel = -1f)
        {
            var size = max - min;
            return B(parent, name, size, new Vector3((min.x + max.x) * 0.5f, min.y, (min.z + max.z) * 0.5f), mat, collider, bevel);
        }

        static Mesh Kit(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{KitDir}/{name}.fbx")) if (o is Mesh m) return m;
            Debug.LogError($"[citadel] kit mesh missing: {name} (run ArtSource/Blender/Citadel/vanth_citadel_kit.py)");
            return null;
        }

        static GameObject Piece(Transform parent, string name, string kit, Material mat, Vector3 pos, Vector3 euler, Vector3 scale, bool moving = false, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = Kit(kit);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!moving) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static void BoxCol(GameObject go, Vector3 size, Vector3 centre)
        {
            var bc = go.AddComponent<BoxCollider>(); bc.size = size; bc.center = centre;
        }

        /// <summary>
        /// A flight of giant steps (rise 'rise', run 'run' each) going down from a landing edge toward +Z (dir = 1)
        /// or -Z (dir = -1). Visual treads and a soffit; one smooth ramp collider (the player has no step-up), so it
        /// can be run, slid and walked both ways.
        /// </summary>
        static void Stair(Transform parent, string name, float x, float width, float zTop, float yTop, int steps, float rise, float run, int dir, Material mat, bool soffit = true, float solidTo = float.NaN, bool solidSoffit = true)
        {
            // The ramp runs from the landing edge (zTop, yTop) to the foot (zTop + dir*l, yTop - h). Each tread's top
            // sits on that line at the tread's middle, so the feet are never more than half a riser off the stone.
            // solidTo: build each step as a solid block down to that height (a stair standing on a floor).
            var g = Group(name, parent);
            float depth = rise + 0.8f;
            for (int i = 0; i < steps; i++)
            {
                float yt = yTop - rise * (i + 0.5f);
                if (!float.IsNaN(solidTo)) depth = yt - solidTo;
                float zc = zTop + dir * run * (i + 0.5f);
                var step = B(g, $"Step_{i:000}", new Vector3(width, depth, run), new Vector3(x, yt - depth, zc), mat, false, 0.05f);
                // The stone itself is solid (it can't be walked or jumped into from the side or below). Its collider
                // stops 2 cm under the tread, so the ramp (which is at or above every tread) stays the only thing walked on.
                var sc = step.AddComponent<BoxCollider>();
                sc.size = new Vector3(width, depth - 0.02f, run); sc.center = new Vector3(0f, (depth - 0.02f) * 0.5f, 0f);
            }
            float h = steps * rise, l = steps * run;
            float len = Mathf.Sqrt(h * h + l * l);
            float ang = Mathf.Atan2(h, l) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(dir * ang, 0f, 0f);
            Vector3 mid = new Vector3(x, yTop - h * 0.5f, zTop + dir * l * 0.5f);

            // Collision rests on the step nosings (as stair clips do in Source maps), never through the treads:
            // with 1 m risers a ramp through the tread middles left half a metre of stone above the feet, and a
            // crouched eye (0.6 m) sat inside the step ahead. Now no stone rises above the walkable surface.
            //  - Lip: from the landing edge (0, yTop) down to the first nosing (run, yTop - rise/2).
            //  - Main: through every nosing at the stair's own slope, on past the last nosing until it meets the
            //    floor half a run beyond the foot, then 0.3 m under it.
            StairRamp(g, "RampCollider_Lip", x, width, zTop, dir, 0f, yTop, run, yTop - rise * 0.5f, 0f);
            float zEnd = l + run * 0.5f;
            StairRamp(g, "RampCollider", x, width, zTop, dir, run, yTop - rise * 0.5f, zEnd, yTop - h, 0.3f);

            if (soffit)
            {
                // The underside, seen from below: a sloped slab under the treads, inset so no faces coincide.
                // The underside is solid too (it can be walked under and jumped into).
                var s = B(g, "Soffit", new Vector3(width - 0.3f, 2.4f, len - 1f), Vector3.zero, mat, solidSoffit, 0.2f);
                s.transform.localRotation = rot;
                s.transform.localPosition = mid + rot * new Vector3(0f, -(rise + 0.4f) - 2.4f, 0f);
            }
        }

        /// <summary>A 1 m thick box collider whose top face runs from (z0, y0) to (z1, y1), distances measured from
        /// zTop along dir. 'under' extends it past z1 (below the floor at the foot).</summary>
        static void StairRamp(Transform g, string name, float x, float width, float zTop, int dir, float z0, float y0, float z1, float y1, float under)
        {
            float dz = z1 - z0, dy = y0 - y1;
            float len = Mathf.Sqrt(dz * dz + dy * dy);
            var rot = Quaternion.Euler(dir * Mathf.Atan2(dy, dz) * Mathf.Rad2Deg, 0f, 0f);
            var ramp = new GameObject(name);
            ramp.transform.SetParent(g, false);
            ramp.transform.localPosition = new Vector3(x, (y0 + y1) * 0.5f, zTop + dir * (z0 + z1) * 0.5f);
            ramp.transform.localRotation = rot;
            var bc = ramp.AddComponent<BoxCollider>();
            bc.size = new Vector3(width, 1f, len + under);
            bc.center = new Vector3(0f, -0.5f, dir * under * 0.5f); // local +Z*dir is downhill
            GameObjectUtility.SetStaticEditorFlags(ramp, StaticEditorFlags.BatchingStatic);
        }

        static Light PointLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        static GameObject WhiteLine(Transform parent, string name, Vector3 size, Vector3 bottomCentre, float brightness = 1f, Vector3 euler = default)
        {
            var go = B(parent, name, size, bottomCentre, mWhite, false, 0f, euler, false, false);
            if (!Mathf.Approximately(brightness, 1f))
            {
                GameObjectUtility.SetStaticEditorFlags(go, 0); // per-object tint: not batched
                go.AddComponent<Vanth.Environment.HdrTint>().color = new Color(2.2f, 2.35f, 2.6f) * brightness;
            }
            return go;
        }

        static void Shaft(Transform parent, string name, Vector3 top, Vector3 dir, float radius, float length, float flatten = 1f)
        {
            var tube = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Models/Generated/ShaftTube.asset");
            if (tube == null || mShaft == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = top;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.down, dir.normalized);
            go.transform.localScale = new Vector3(radius, length, radius * flatten);
            go.AddComponent<MeshFilter>().sharedMesh = tube;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mShaft;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            int at = list.FindIndex(s => s.path == "Assets/Scenes/VANTH_Suspended.unity");
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // =====================================================================
        // assets
        // =====================================================================
        static void ImportKit()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { KitDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                bool dirty = imp.materialImportMode != ModelImporterMaterialImportMode.None || !imp.bakeAxisConversion || imp.addCollider || imp.importAnimation;
                if (!dirty) continue;
                imp.globalScale = 1f; imp.useFileScale = true; imp.bakeAxisConversion = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.addCollider = false; imp.importAnimation = false; imp.isReadable = false;
                imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.SaveAndReimport();
            }
        }

        static Material Map(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{MapMatDir}/{name}.mat");
            if (m == null) Debug.LogError($"[citadel] material missing: {name} (build the Firmament map first)");
            return m;
        }

        static Material Own(string name, Shader shader, System.Action<Material> setup)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            setup(m);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Materials()
        {
            mCit = Map("V_Concrete_Citadel"); mDark = Map("V_Concrete_Dark"); mWall = Map("V_Concrete_Wall"); mFloor = Map("V_Concrete_Floor");
            mRecess = Map("V_Recess"); mSteel = Map("V_Steel"); mEmber = Map("V_Ember"); mGlow = Map("V_CheckpointGlow");
            mMote = Map("V_AirMote");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            mVoid = Own("V_Cit_Void", unlit, m => m.SetColor("_BaseColor", new Color(0.004f, 0.005f, 0.006f)));
            mWhite = Own("V_Cit_WhiteLine", unlit, m => m.SetColor("_BaseColor", new Color(2.2f, 2.35f, 2.6f)));
            mSocket = Own("V_Cit_Socket", unlit, m => m.SetColor("_BaseColor", new Color(0.012f, 0.013f, 0.016f)));
            mFrag = Own("V_Cit_Fragment", lit, m =>
            {
                m.SetColor("_BaseColor", new Color(0.86f, 0.88f, 0.9f));
                m.SetFloat("_Smoothness", 0.62f); m.SetFloat("_Metallic", 0f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(1.1f, 0.62f, 0.3f) * 0.55f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            mIron = Own("V_Cit_Iron", lit, m =>
            {
                m.SetColor("_BaseColor", new Color(0.16f, 0.17f, 0.19f));
                m.SetFloat("_Smoothness", 0.38f); m.SetFloat("_Metallic", 0.75f);
            });
            var shaftShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaftShaderPath);
            if (shaftShader != null)
                mShaft = Own("V_Cit_LightShaft", shaftShader, m =>
                {
                    m.SetColor("_Color", new Color(0.8f, 0.86f, 0.96f)); m.SetFloat("_Intensity", 0.13f);
                    m.SetFloat("_EdgePower", 2.2f); m.SetFloat("_NearFade", 60f);
                });
        }

        // =====================================================================
        // environment: sky, sun, fog, ambient, grade
        // =====================================================================
        static Light sun;

        static void Environment()
        {
            RenderSettings.skybox = Map("V_Sky_Overcast");
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.9f, 0.94f, 1f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.92f;
            // High and from ahead (the far end of the hall): light falls steeply through slits in the ceilings and
            // leans back toward the way in.
            sunGo.transform.rotation = Quaternion.Euler(78f, 180f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.2f, 0.22f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.14f, 0.155f, 0.18f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.075f, 0.085f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.35f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0036f;
            RenderSettings.fogColor = new Color(0.27f, 0.29f, 0.33f);

            // The grade: the Firmament's, a little darker at the edges.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            if (profile == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SourcePostPath);
                if (src != null && AssetDatabase.CopyAsset(SourcePostPath, PostPath)) profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            }
            if (profile != null)
            {
                if (profile.TryGet<Vignette>(out var v)) { v.intensity.Override(0.34f); v.smoothness.Override(0.55f); }
                if (profile.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.Override(0.45f); ca.saturation.Override(-34f); }
                if (profile.TryGet<Bloom>(out var bl)) { bl.threshold.Override(1.05f); bl.intensity.Override(0.3f); }
                EditorUtility.SetDirty(profile);
                var volGo = new GameObject("PostProcessVolume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true; vol.sharedProfile = profile;
            }
        }
    }
}
