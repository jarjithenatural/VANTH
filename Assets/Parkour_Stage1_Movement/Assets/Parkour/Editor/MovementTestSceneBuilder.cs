using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Parkour.Level;
using Parkour.DebugTools;

namespace Parkour.EditorTools
{
    /// <summary>
    /// Menu: Parkour > Build Movement Test Scene.
    /// Generates a greybox physics playground plus a fully wired player.
    /// Safe to run again: it rebuilds the scene and generated assets (your MovementSettings asset is kept).
    /// </summary>
    public static class MovementTestSceneBuilder
    {
        const string Root = "Assets/Parkour";
        const string MeshDir = Root + "/Generated/Meshes";
        const string MatDir = Root + "/Generated/Materials";
        const string SceneDir = Root + "/Scenes";
        const string SettingsDir = Root + "/Settings";
        const string SettingsPath = SettingsDir + "/MovementSettings_Default.asset";

        static Material floorMat, wallMat, rampMat, surfMat, accentMat;
        static Transform geo;
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        [MenuItem("Parkour/Build Movement Test Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(MeshDir);
            EnsureFolder(MatDir);
            EnsureFolder(SceneDir);
            EnsureFolder(SettingsDir);
            meshCache.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateMaterials();
            CreateLighting();

            geo = new GameObject("Geometry").transform;
            var stationRoot = new GameObject("TestStations").transform;
            var stations = new List<Transform>();
            BuildCourse(stationRoot, stations);

            var settings = LoadOrCreateSettings();
            var player = CreatePlayer(settings, stations[0]);

            var tp = stationRoot.gameObject.AddComponent<TestTeleporter>();
            tp.player = player.GetComponent<PlayerMovement>();
            tp.input = player.GetComponent<PlayerInputReader>();
            tp.stations = stations.ToArray();

            string path = SceneDir + "/MovementTest.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Parkour] Movement test scene built: {path}. Press Play. Keys 1-7 jump between test areas.");
        }

        // =====================================================================
        // Course layout. Spawn faces +Z. Units: metres.
        // =====================================================================
        static void BuildCourse(Transform stationRoot, List<Transform> stations)
        {
            // Ground: top surface at y = 0
            Place("Floor", Box("Floor", 400, 1, 500), floorMat, new Vector3(0, -1, 100)); // x -200..200, z -150..350

            // ---- 1: Speed lane (straight 200 m runway with posts every 10 m) ----
            stations.Add(Station(stationRoot, "1_SpeedLane", new Vector3(0, 0.05f, 0), 0));
            var post = Box("Post", 0.3f, 2.5f, 0.3f);
            for (int z = 10; z <= 200; z += 10)
            {
                Place($"Post_L_{z}", post, accentMat, new Vector3(-5, 0, z));
                Place($"Post_R_{z}", post, accentMat, new Vector3(5, 0, z));
            }

            // ---- 2: Slope lab (walkable limit is 45°) ----
            stations.Add(Station(stationRoot, "2_SlopeLab", new Vector3(-41, 0.05f, 2), 0));
            float[] angles = { 15, 25, 35, 44, 46, 55, 65 };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i], h = 4f;
                float len = h / Mathf.Tan(a * Mathf.Deg2Rad);
                var mat = a <= 45 ? rampMat : surfMat;
                Place($"Slope_{a}deg", Ramp($"Ramp_{a}", 5, len, h), mat, new Vector3(-20 - i * 7, 0, 10));
            }

            // ---- 3: Bhop gaps (raised blocks with growing gaps) ----
            stations.Add(Station(stationRoot, "3_BhopGaps", new Vector3(0, 0.05f, 205), 0));
            Place("Gaps_OnRamp", Ramp("Ramp_Gaps", 6, 4, 0.8f), rampMat, new Vector3(0, 0, 214));
            var block = Box("GapBlock", 6, 0.8f, 4);
            float zc = 218f;
            float[] gaps = { 2, 3, 4, 5, 6, 7, 8 };
            Place("GapBlock_0", block, wallMat, new Vector3(0, 0, zc + 2));
            zc += 4;
            for (int i = 0; i < gaps.Length; i++)
            {
                zc += gaps[i];
                Place($"GapBlock_{i + 1}", block, wallMat, new Vector3(0, 0, zc + 2));
                zc += 4;
            }

            // ---- 4: Surf (start tower + two floating ridges) ----
            stations.Add(Station(stationRoot, "4_SurfStart", new Vector3(40, 16.05f, 0), 0));
            Place("SurfTower", Box("Tower", 6, 16, 6), wallMat, new Vector3(40, 0, 0));
            Place("SurfRidge_A_60deg", Ridge("Ridge_A", 60, 10, 90), surfMat, new Vector3(40, 5, 53));
            Place("SurfRidge_B_55deg", Ridge("Ridge_B", 55, 8, 90), surfMat, new Vector3(40, 3, 153));

            // ---- 5: Surf practice (low ridge on the floor; jump onto its side) ----
            stations.Add(Station(stationRoot, "5_SurfPractice", new Vector3(63, 0.05f, 8), 0));
            Place("SurfPractice_60deg", Ridge("Ridge_Practice", 60, 4, 60), surfMat, new Vector3(70, 0, 40));

            // ---- 6: Slide hill (downhill -> kicker -> low tunnel) ----
            stations.Add(Station(stationRoot, "6_SlideHill", new Vector3(-30, 10.05f, 58), 0));
            Place("SlideHill_Top", Box("SlideTop", 10, 10, 8), wallMat, new Vector3(-30, 0, 60));
            Place("SlideHill_Ramp", Ramp("Ramp_SlideHill", 10, 40, 10), rampMat, new Vector3(-30, 0, 104), 180);
            Place("SlideHill_Kicker", Ramp("Ramp_Kicker", 6, 3, 1.2f), accentMat, new Vector3(-30, 0, 110));
            // Tunnel: 1.25 m clearance (crouch/slide fits, standing does not)
            Place("Tunnel_WallL", Box("TunnelWall", 0.6f, 1.25f, 15), wallMat, new Vector3(-32.9f, 0, 135));
            Place("Tunnel_WallR", Box("TunnelWall", 0.6f, 1.25f, 15), wallMat, new Vector3(-27.1f, 0, 135));
            Place("Tunnel_Roof", Box("TunnelRoof", 6.4f, 0.4f, 15), wallMat, new Vector3(-30, 1.25f, 135));

            // ---- 7: Collision tests (V-corner crease, low curb) ----
            stations.Add(Station(stationRoot, "7_CollisionTests", new Vector3(-80, 0.05f, 2), 0));
            var wall = Box("CornerWall", 0.5f, 4, 10);
            Vector3 apex = new Vector3(-80, 0, 22);
            Place("Corner_A", wall, wallMat, apex + Quaternion.Euler(0, 30, 0) * Vector3.back * 5f, 30);
            Place("Corner_B", wall, wallMat, apex + Quaternion.Euler(0, -30, 0) * Vector3.back * 5f, -30);
            Place("Curb_25cm", Box("Curb", 6, 0.25f, 2), accentMat, new Vector3(-70, 0, 10));
        }

        // =====================================================================
        static GameObject CreatePlayer(MovementSettings settings, Transform spawn)
        {
            var root = new GameObject("Player");
            root.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            root.AddComponent<CapsuleCollider>();
            var rb = root.AddComponent<Rigidbody>(); // kinematic: lets triggers (checkpoints) detect the player later
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;

            var input = root.AddComponent<PlayerInputReader>();
            var motor = root.AddComponent<PlayerMotor>();
            motor.SetShape(settings.radius, settings.standingHeight);
            var movement = root.AddComponent<PlayerMovement>();
            movement.settings = settings;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0, settings.standingEyeHeight, 0);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = 74f;
            camGo.AddComponent<AudioListener>();

            var look = root.AddComponent<PlayerCameraController>();
            look.movement = movement;
            look.input = input;
            look.cameraPivot = pivot;
            look.playerCamera = cam;

            var hud = root.AddComponent<MovementDebugHUD>();
            hud.movement = movement;
            hud.input = input;

            return root;
        }

        static MovementSettings LoadOrCreateSettings()
        {
            var s = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<MovementSettings>();
            AssetDatabase.CreateAsset(s, SettingsPath);
            return s;
        }

        // ---- Lighting -------------------------------------------------------
        static void CreateLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.6f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.45f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.23f, 0.22f);

            var sky = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            if (sky != null) RenderSettings.skybox = sky;

            // Light fog: gives depth and a sense of speed on long lines.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.62f, 0.66f, 0.72f);
        }

        // ---- Materials ------------------------------------------------------
        static void CreateMaterials()
        {
            var grid = GridTexture();
            floorMat = Mat("Grey_Floor", new Color(0.42f, 0.43f, 0.45f), grid);
            wallMat = Mat("Grey_Wall", new Color(0.66f, 0.66f, 0.64f), grid);
            rampMat = Mat("Grey_Ramp", new Color(0.78f, 0.75f, 0.68f), grid);
            surfMat = Mat("Grey_Surf", new Color(0.44f, 0.6f, 0.68f), grid);
            accentMat = Mat("Grey_Accent", new Color(0.86f, 0.46f, 0.2f), grid);
        }

        static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            Shader s = rp != null ? rp.defaultShader : null; // URP/HDRP Lit
            return s != null ? s : Shader.Find("Standard");
        }

        static Material Mat(string name, Color color, Texture2D tex)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(LitShader());
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = LitShader();
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>1 m tile: thick line at the metre edge, thin lines every 25 cm.</summary>
        static Texture2D GridTexture()
        {
            string path = $"{MatDir}/GreyboxGrid.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "GreyboxGrid" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool major = x < 3 || y < 3;
                bool minor = x % 64 == 0 || y % 64 == 0;
                byte v = major ? (byte)150 : minor ? (byte)212 : (byte)236;
                px[y * size + x] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        // ---- Geometry helpers -------------------------------------------------
        static Mesh Box(string key, float x, float y, float z) => Cached(key, () => GreyboxMesh.Box(key, x, y, z));
        static Mesh Ramp(string key, float w, float l, float h) => Cached(key, () => GreyboxMesh.Ramp(key, w, l, h));
        static Mesh Ridge(string key, float angle, float h, float l) => Cached(key, () => GreyboxMesh.Ridge(key, angle, h, l));

        static Mesh Cached(string key, System.Func<Mesh> build)
        {
            if (meshCache.TryGetValue(key, out var m)) return m;
            m = build();
            string path = $"{MeshDir}/{key}.asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            meshCache[key] = m;
            return m;
        }

        static GameObject Place(string name, Mesh mesh, Material mat, Vector3 pos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(geo, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Transform Station(Transform parent, string name, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return t;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
