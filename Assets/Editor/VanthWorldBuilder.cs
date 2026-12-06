using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Parkour.EditorTools;
using Parkour.DebugTools;
using Vanth.Checkpoints;
using Vanth.Environment;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Menu: VANTH > Build Floating World.
    /// Generates textures, materials, meshes, prefabs and the playable scene Assets/Scenes/VANTH_World.unity:
    /// a route of brutalist floating structures and surf geometry above a sea of clouds.
    /// Re-running rebuilds the scene and generated assets. Nothing outside the generated folders is touched.
    /// </summary>
    public static class VanthWorldBuilder
    {
        const string ArtDir = "Assets/Art";
        const string MeshDir = ArtDir + "/Architecture/Meshes";
        const string MatDir = ArtDir + "/Materials";
        const string CloudDir = ArtDir + "/Clouds";
        const string PrefabDir = "Assets/Prefabs";
        const string SceneDir = "Assets/Scenes";
        const string ScenePath = SceneDir + "/VANTH_World.unity";
        const string SettingsPath = "Assets/Parkour/Settings/MovementSettings_Default.asset";
        const string CloudShaderPath = CloudDir + "/CloudLayer.shader";

        // Materials
        static Material concreteLight, concreteDark, concreteWarm, concretePale, metal, glow, cloudSea, cloudLow, cloudWisp, cloudPuff;

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static readonly List<Vector3> routePoints = new List<Vector3>();
        static readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
        static GameObject checkpointPrefab;

        static Transform worldRoot, archRoot, surfRoot, distantRoot, cloudRoot, cpRoot;

        [MenuItem("VANTH/Build Floating World")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath) == null)
            {
                EditorUtility.DisplayDialog("VANTH", $"Movement settings not found at {SettingsPath}.", "OK");
                return;
            }

            try
            {
                meshes.Clear(); prefabs.Clear(); routePoints.Clear(); checkpoints.Clear();
                foreach (var f in new[] { MeshDir, MatDir, CloudDir, PrefabDir + "/Architecture", PrefabDir + "/SurfGeometry",
                                          PrefabDir + "/Checkpoints", PrefabDir + "/Player", SceneDir, "Assets/Settings" })
                    EnsureFolder(f);

                EditorUtility.DisplayProgressBar("VANTH", "Generating textures and materials...", 0.1f);
                CreateMaterials();

                EditorUtility.DisplayProgressBar("VANTH", "Building scene...", 0.4f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                worldRoot = new GameObject("World").transform;
                archRoot = Group("Architecture", worldRoot);
                surfRoot = Group("SurfGeometry", worldRoot);
                distantRoot = Group("DistantStructures", worldRoot);
                cloudRoot = Group("Clouds", worldRoot);
                cpRoot = new GameObject("Checkpoints").transform;

                checkpointPrefab = BuildCheckpointPrefab();
                BuildRoute();
                EditorUtility.DisplayProgressBar("VANTH", "Distant architecture and clouds...", 0.7f);
                BuildDistant();
                BuildClouds();
                BuildAtmosphere();
                BuildPlayerAndSystems();

                EditorSceneManager.SaveScene(scene, ScenePath);
                AddSceneToBuildSettings(ScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[VANTH] World built: {ScenePath}. Press Play. R = respawn at last checkpoint.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // =====================================================================
        // ROUTE (all heights in metres; cloud sea at y = 0, wisp layer at y = 45)
        // =====================================================================
        static void BuildRoute()
        {
            // ---------- A: Arrival (spawn) ----------
            var a = Group("A_Arrival", archRoot);
            Platform(a, "Arrival_Slab", new Vector3(0, 220, 0), 40, 40, 4, concreteLight, 4);
            Instance("Architecture", "MonolithWall_40x28", () => WallWithOpenings(40, 28, 3, 3, 6, 12, 5, concreteDark),
                a, new Vector3(0, 220, -21.5f), Quaternion.identity);
            Instance("Architecture", "Frame_14x12", () => Frame(14, 12, 1.6f, 3, concreteDark), a, new Vector3(0, 220, 14), Quaternion.identity);
            Instance("Architecture", "HollowTower_16x110", () => HollowTower(16, 16, 110, 7, concreteWarm), a, new Vector3(-36, 160, -5), Quaternion.identity);
            AddCheckpoint(0, new Vector3(0, 220, -10), 0, new Vector3(30, 8, 12), "CP0_Spawn");

            // ---------- B: Bridge with bhop gaps ----------
            var b = Group("B_Bridge", archRoot);
            float[,] segs = { { 20, 44 }, { 47, 65 }, { 69, 85 }, { 90, 101 } };
            for (int i = 0; i < segs.GetLength(0); i++)
            {
                float z0 = segs[i, 0], z1 = segs[i, 1];
                Platform(b, $"Bridge_{i}", new Vector3(0, 220, (z0 + z1) * 0.5f), 6, z1 - z0, 1.6f, concreteLight, 0);
                routePoints.Add(new Vector3(0, 220, (z0 + z1) * 0.5f));
            }
            foreach (float z in new[] { 30f, 56f, 77f })
                Instance("Architecture", "BridgeFrame_10x17", () => Frame(10, 17, 1.2f, 1.6f, concreteDark), b, new Vector3(0, 212, z), Quaternion.identity);
            Platform(b, "Platform_B", new Vector3(0, 220, 115), 30, 30, 4, concreteLight, 3);
            // Large sloped wedge building beside B (surfable optional face, 53°)
            Instance("SurfGeometry", "Wedge_20x18x24", () => Solid(null, "Wedge", Cached("Wedge_20x18x24", () => GreyboxMesh.Ramp("Wedge_20x18x24", 20, 18, 24)), concreteWarm),
                b, new Vector3(28, 198, 105), Quaternion.identity);
            AddCheckpoint(1, new Vector3(0, 220, 107), 0, new Vector3(30, 8, 14), "CP1_PlatformB");

            // ---------- C: First descent (easy surf, connected sections) ----------
            SurfRidge("Surf_C_Descent", 57, 8, new[]
            {
                new Vector3(0, 205, 138), new Vector3(0, 197, 170), new Vector3(0, 186, 205),
                new Vector3(0, 174, 240), new Vector3(0, 163, 275), new Vector3(0, 156, 300)
            }, concretePale);

            // ---------- D: Platform C + Hall (slide slots) ----------
            var c = Group("C_Hall", archRoot);
            Platform(c, "Platform_C", new Vector3(0, 150, 390), 50, 150, 5, concreteLight, 6);
            Instance("Architecture", "HallWall_70x14", () => WallWithOpenings(70, 14, 2, 5, 8, 7, 2.5f, concreteDark), c,
                new Vector3(-11, 150, 420), Quaternion.Euler(0, 90, 0));
            Instance("Architecture", "HallWall_70x14", () => WallWithOpenings(70, 14, 2, 5, 8, 7, 2.5f, concreteDark), c,
                new Vector3(11, 150, 420), Quaternion.Euler(0, 90, 0));
            Block(c, "Hall_Roof", new Vector3(24, 1.5f, 70), concreteDark, new Vector3(0, 164, 420));
            // Slide slots: 1.25 m clearance (standing 1.8 m does not fit)
            foreach (float z in new[] { 410f, 435f })
                Block(c, $"SlideSlot_{z}", new Vector3(20, 12.75f, 1.5f), concreteWarm, new Vector3(0, 151.25f, z));
            Instance("Architecture", "HollowTower_20x240", () => HollowTower(20, 20, 240, 8, concreteWarm), c, new Vector3(-70, 20, 420), Quaternion.identity);
            Instance("Architecture", "HollowTower_18x210", () => HollowTower(18, 18, 210, 8, concreteLight), c, new Vector3(68, 10, 360), Quaternion.identity);
            MetalBeam(c, new Vector3(-60, 205, 420), new Vector3(59, 190, 360), 1.2f);
            AddCheckpoint(2, new Vector3(0, 150, 325), 0, new Vector3(50, 10, 20), "CP2_PlatformC");

            // Optional hard shortcut: jump off C's left edge onto a steep narrow ridge straight to D.
            SurfRidge("Surf_Shortcut_68deg", 68, 7, new[]
            {
                new Vector3(-34, 138, 385), new Vector3(-34, 128, 450), new Vector3(-34, 118, 520),
                new Vector3(-33, 110, 585), new Vector3(-30, 106, 630)
            }, concretePale);

            // ---------- E: Intermediate surf transfer (left ridge -> right ridge) ----------
            SurfRidge("Surf_E1", 60, 9, new[] { new Vector3(-6, 140, 478), new Vector3(-6, 135, 510), new Vector3(-6, 129, 545) }, concretePale);
            SurfRidge("Surf_E2", 60, 9, new[] { new Vector3(8, 124, 560), new Vector3(8, 118, 600), new Vector3(8, 113, 635) }, concretePale);

            // ---------- F: Platform D, pillar hops, technical ridge ----------
            var d = Group("D_Technical", archRoot);
            Platform(d, "Platform_D", new Vector3(-10, 105, 675), 60, 50, 4, concreteLight, 4);
            Instance("Architecture", "Frame_22x16", () => Frame(22, 16, 2f, 3f, concreteDark), d, new Vector3(-10, 105, 694), Quaternion.identity);
            AddCheckpoint(3, new Vector3(0, 105, 662), 0, new Vector3(60, 10, 26), "CP3_PlatformD");
            float[] px = { 0, 2, -1, 1 };
            float[] pz = { 706, 713, 721, 730 };
            for (int i = 0; i < pz.Length; i++)
                Instance("Architecture", "HopPillar_3x60", () => Pillar(3, 60, concreteWarm), d, new Vector3(px[i], 45, pz[i]), Quaternion.identity);
            SurfRidge("Surf_F_Narrow_66deg", 66, 4, new[] { new Vector3(0, 99, 742), new Vector3(0, 97, 770), new Vector3(0, 95, 800) }, concretePale);

            var e = Group("E_Monolith", archRoot);
            Platform(e, "Platform_E", new Vector3(0, 95, 820), 30, 30, 4, concreteLight, 2);
            Instance("Architecture", "Monolith_8x40", () => Pillar(8, 40, concreteDark), e, new Vector3(-11, 95, 829), Quaternion.Euler(0, 12, 0));
            AddCheckpoint(4, new Vector3(0, 95, 810), 0, new Vector3(30, 10, 12), "CP4_PlatformE");

            // ---------- G: Long high-speed descent with a curving bend ----------
            SurfRidge("Surf_G_LongDescent", 58, 8, new[]
            {
                new Vector3(0, 87, 848), new Vector3(6, 80, 890), new Vector3(20, 72, 935),
                new Vector3(42, 64, 975), new Vector3(70, 57, 1010), new Vector3(102, 52, 1040)
            }, concretePale);

            // ---------- Terminus ----------
            var t = Group("T_Terminus", archRoot);
            Platform(t, "Platform_Terminus", new Vector3(135, 55, 1071), 60, 60, 5, concreteLight, 4);
            Instance("Architecture", "Frame_30x26", () => Frame(30, 26, 3f, 4f, concreteDark), t, new Vector3(140, 55, 1090), Quaternion.Euler(0, 43, 0));
            Instance("Architecture", "HollowTower_24x160", () => HollowTower(24, 24, 160, 9, concreteWarm), t, new Vector3(190, -40, 1120), Quaternion.identity);
            AddCheckpoint(5, new Vector3(125, 55, 1060), 43, new Vector3(60, 10, 60), "CP5_Terminus");

            // ---------- Floating fragments near the route (physical, give depth and vertical variety) ----------
            var frag = Group("Fragments", archRoot);
            Fragment(frag, new Vector3(-45, 185, 230), new Vector3(18, 3, 30), 8, 15);
            Fragment(frag, new Vector3(40, 170, 260), new Vector3(14, 3, 24), -6, -20);
            Fragment(frag, new Vector3(-50, 125, 560), new Vector3(20, 3, 20), 4, 35);
            Fragment(frag, new Vector3(45, 130, 690), new Vector3(16, 3, 36), -10, -10);
            Fragment(frag, new Vector3(-40, 90, 900), new Vector3(24, 3, 18), 6, 25);
            Fragment(frag, new Vector3(80, 95, 920), new Vector3(12, 3, 30), -5, 40);
        }

        // =====================================================================
        // DISTANT SILHOUETTES (no colliders)
        // =====================================================================
        static void BuildDistant()
        {
            var rnd = new System.Random(7);
            Vector3 centre = new Vector3(60, 0, 550);
            for (int i = 0; i < 34; i++)
            {
                float ang = (float)(i / 34.0 * Math.PI * 2 + rnd.NextDouble() * 0.15);
                float rad = 650f + (float)rnd.NextDouble() * 750f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * rad;
                float w = 20 + (float)rnd.NextDouble() * 45;
                float dpt = 20 + (float)rnd.NextDouble() * 45;
                float top = 120 + (float)rnd.NextDouble() * 300;
                float yaw = (float)rnd.NextDouble() * 90f;
                var root = new GameObject($"Distant_{i:00}").transform;
                root.SetParent(distantRoot, false);
                root.SetPositionAndRotation(new Vector3(pos.x, -200, pos.z), Quaternion.Euler(0, yaw, 0));
                var mat = i % 3 == 0 ? concreteWarm : concreteDark;
                Block(root, "Mass", R(w, top + 200, dpt), mat, Vector3.zero, false, true);
                int kind = rnd.Next(4);
                if (kind == 0) Block(root, "Offset", R(w * 0.5f, 60, dpt * 1.3f), mat, new Vector3(w * 0.6f, top + 140, 0), false, true);
                if (kind == 1)
                {
                    Block(root, "LegL", R(4, 40, 4), mat, new Vector3(-w * 0.4f, top + 200, 0), false, true);
                    Block(root, "LegR", R(4, 40, 4), mat, new Vector3(w * 0.4f, top + 200, 0), false, true);
                    Block(root, "Lintel", R(w, 5, 5), mat, new Vector3(0, top + 240, 0), false, true);
                }
                if (kind == 2) Block(root, "Slab", R(w * 1.8f, 4, dpt * 1.6f), mat, new Vector3(0, top + 120, 0), false, true);
            }
            // A few giant floating slabs at mid distance
            for (int i = 0; i < 8; i++)
            {
                float ang = (float)(rnd.NextDouble() * Math.PI * 2);
                float rad = 320f + (float)rnd.NextDouble() * 220f;
                Vector3 pos = centre + new Vector3(Mathf.Cos(ang) * rad, 60 + (float)rnd.NextDouble() * 180, Mathf.Sin(ang) * rad);
                var go = Block(distantRoot, $"FloatingSlab_{i}", R(40 + (float)rnd.NextDouble() * 50, 5, 25 + (float)rnd.NextDouble() * 40),
                    concreteDark, pos, false, true);
                go.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 8 - 4, (float)rnd.NextDouble() * 180, (float)rnd.NextDouble() * 8 - 4);
            }
        }

        // =====================================================================
        // CLOUDS
        // =====================================================================
        static void BuildClouds()
        {
            var seaMesh = Cached("CloudPlane_8000", () => VanthMeshes.Quad("CloudPlane_8000", 8000, 8000, false));
            CloudPlane("CloudSea_Main", seaMesh, cloudSea, new Vector3(60, 0, 550));
            CloudPlane("CloudSea_Under", seaMesh, cloudLow, new Vector3(60, -30, 550));
            CloudPlane("CloudWisps", seaMesh, cloudWisp, new Vector3(60, 45, 550));

            var puffMesh = Cached("CloudPuff_Quad", () => VanthMeshes.Quad("CloudPuff_Quad", 1, 1, true));
            var rnd = new System.Random(21);
            int placed = 0, tries = 0;
            while (placed < 45 && tries < 2000)
            {
                tries++;
                var p = new Vector3(-350 + (float)rnd.NextDouble() * 800, 25 + (float)rnd.NextDouble() * 170, -250 + (float)rnd.NextDouble() * 1550);
                bool tooClose = false;
                foreach (var r in routePoints)
                    if ((r - p).sqrMagnitude < 70f * 70f) { tooClose = true; break; }
                if (tooClose) continue;
                float size = 70 + (float)rnd.NextDouble() * 120;
                var go = new GameObject($"CloudPuff_{placed:00}");
                go.transform.SetParent(cloudRoot, false);
                go.transform.position = p;
                go.transform.localScale = new Vector3(size, size * 0.45f, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = puffMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = cloudPuff;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var bb = go.AddComponent<CloudBillboard>();
                bb.drift = new Vector3(0.4f + (float)rnd.NextDouble() * 0.6f, 0, 0.2f);
                placed++;
            }
        }

        static void CloudPlane(string name, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(cloudRoot, false);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // =====================================================================
        // SKY, LIGHT, FOG, POST
        // =====================================================================
        static void BuildAtmosphere()
        {
            var lights = new GameObject("Lighting").transform;

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(lights, false);
            sunGo.transform.rotation = Quaternion.Euler(32f, -48f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            var sky = LoadOrCreateMaterial($"{MatDir}/Sky_Overcast.mat", Shader.Find("Skybox/Procedural"));
            if (sky != null)
            {
                SetF(sky, "_SunDisk", 1f); // simple
                SetF(sky, "_SunSize", 0.025f);
                SetF(sky, "_SunSizeConvergence", 6f);
                SetF(sky, "_AtmosphereThickness", 0.75f);
                SetC(sky, "_SkyTint", new Color(0.56f, 0.6f, 0.66f));
                SetC(sky, "_GroundColor", new Color(0.62f, 0.65f, 0.69f));
                SetF(sky, "_Exposure", 1.05f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.63f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.53f, 0.57f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.47f); // light bounced up from the clouds

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0016f;
            RenderSettings.fogColor = new Color(0.66f, 0.7f, 0.75f);

            // Shadow distance on the active URP asset (affects only shadow range, not other settings).
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 220f;
                EditorUtility.SetDirty(urp);
            }

            // Subtle, cheap post-processing.
            string profPath = "Assets/Settings/VANTH_PostProfile.asset";
            var old = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (old != null) AssetDatabase.DeleteAsset(profPath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profPath);
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.16f); vig.smoothness.Override(0.5f);
            var ca = profile.Add<ColorAdjustments>(true); ca.saturation.Override(-12f); ca.contrast.Override(6f);
            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("PostProcessVolume");
            volGo.transform.SetParent(lights, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        // =====================================================================
        // PLAYER + SYSTEMS
        // =====================================================================
        static void BuildPlayerAndSystems()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            var prefab = BuildPlayerPrefab(settings);
            var spawn = checkpoints.Find(c => c.index == 0).SpawnTransform;
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            var systems = new GameObject("GameSystems");
            var fader = systems.AddComponent<RespawnFader>();
            var mgr = systems.AddComponent<CheckpointManager>();
            mgr.player = player.GetComponent<PlayerMovement>();
            mgr.input = player.GetComponent<PlayerInputReader>();
            mgr.fader = fader;
            mgr.checkpoints = checkpoints.ToArray();
            mgr.fallHeight = 20f;
        }

        static GameObject BuildPlayerPrefab(MovementSettings settings)
        {
            var root = new GameObject("VANTH_Player");
            root.AddComponent<CapsuleCollider>();
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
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
            cam.farClipPlane = 4000f;
            cam.fieldOfView = 74f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var look = root.AddComponent<PlayerCameraController>();
            look.movement = movement;
            look.input = input;
            look.cameraPivot = pivot;
            look.playerCamera = cam;
            look.sensitivity = 3f;

            var hud = root.AddComponent<MovementDebugHUD>();
            hud.movement = movement;
            hud.input = input;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Player/VANTH_Player.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // =====================================================================
        // CHECKPOINTS
        // =====================================================================
        static GameObject BuildCheckpointPrefab()
        {
            var root = new GameObject("Checkpoint");
            var cp = root.AddComponent<Checkpoint>();
            var renderers = new List<Renderer>();

            // Thin pale frame: two posts and a lintel, plus a low base line.
            float w = 5f, h = 4.2f, t = 0.09f;
            renderers.Add(GlowBar(root.transform, "PostL", new Vector3(t, h, t), new Vector3(-w / 2, 0, 0)));
            renderers.Add(GlowBar(root.transform, "PostR", new Vector3(t, h, t), new Vector3(w / 2, 0, 0)));
            renderers.Add(GlowBar(root.transform, "Lintel", new Vector3(w + t, t, t), new Vector3(0, h, 0)));
            renderers.Add(GlowBar(root.transform, "Base", new Vector3(w + t, t * 0.6f, t), new Vector3(0, 0.02f, 0)));

            // Floating marker: small rotated cube.
            var markerPivot = new GameObject("Marker").transform;
            markerPivot.SetParent(root.transform, false);
            markerPivot.localPosition = new Vector3(0, h + 1.1f, 0);
            var cube = GlowBar(markerPivot, "Core", new Vector3(0.45f, 0.45f, 0.45f), new Vector3(0, -0.225f, 0));
            cube.transform.localRotation = Quaternion.Euler(45f, 0f, 35f);
            renderers.Add(cube);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0, 0.1f, 0);

            cp.glowRenderers = renderers.ToArray();
            cp.marker = markerPivot;
            cp.spawnPoint = spawn;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Checkpoints/Checkpoint.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Renderer GlowBar(Transform parent, string name, Vector3 size, Vector3 bottomCentre)
        {
            var mesh = Cached(BoxKey(size), () => GreyboxMesh.Box(BoxKey(size), size.x, size.y, size.z));
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = bottomCentre;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return mr;
        }

        /// <summary>Places a checkpoint on a surface. pos = feet position (surface top).</summary>
        static void AddCheckpoint(int index, Vector3 pos, float yaw, Vector3 volume, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(checkpointPrefab, cpRoot);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var cp = go.GetComponent<Checkpoint>();
            cp.index = index;
            cp.volumeSize = volume;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cp);
            checkpoints.Add(cp);
            routePoints.Add(pos);
        }

        // =====================================================================
        // ARCHITECTURE MODULES (built once, saved as prefabs, then instanced)
        // =====================================================================

        /// <summary>Slab with its TOP at topCentre, optional support pillars descending into the clouds.</summary>
        static void Platform(Transform parent, string name, Vector3 topCentre, float w, float d, float thick, Material mat, int pillars)
        {
            string key = $"Platform_{w}x{d}x{thick}_{mat.name}_p{pillars}";
            Instance("Architecture", key, () =>
            {
                var root = new GameObject(key);
                Block(root.transform, "Slab", R(w, thick, d), mat, new Vector3(0, -thick, 0));
                // Downstand edge beams under the slab: heavier, more architectural silhouette.
                if (w >= 10 && d >= 10)
                {
                    Block(root.transform, "BeamL", R(1.5f, 2.5f, d * 0.9f), concreteDark, new Vector3(-w * 0.5f + 2f, -thick - 2.5f, 0));
                    Block(root.transform, "BeamR", R(1.5f, 2.5f, d * 0.9f), concreteDark, new Vector3(w * 0.5f - 2f, -thick - 2.5f, 0));
                }
                // Pillars plunging into the cloud sea.
                for (int i = 0; i < pillars; i++)
                {
                    float fx = (i % 2 == 0 ? -1 : 1) * w * 0.28f;
                    float fz = ((i / 2) % 2 == 0 ? -1 : 1) * d * 0.28f * (pillars > 2 ? 1 : 0);
                    float ph = topCentre.y + 60f;
                    Block(root.transform, $"Pillar_{i}", R(4.5f, ph, 4.5f), concreteDark, new Vector3(fx, -thick - ph, fz), true, false);
                }
                return root;
            }, parent, topCentre, Quaternion.identity).name = name;
            routePoints.Add(topCentre);
        }

        static GameObject Frame(float innerW, float height, float thick, float depth, Material mat)
        {
            var root = new GameObject("Frame");
            Block(root.transform, "LegL", R(thick, height, depth), mat, new Vector3(-(innerW + thick) * 0.5f, 0, 0));
            Block(root.transform, "LegR", R(thick, height, depth), mat, new Vector3((innerW + thick) * 0.5f, 0, 0));
            Block(root.transform, "Lintel", R(innerW + thick * 2f, thick * 1.4f, depth), mat, new Vector3(0, height, 0));
            return root;
        }

        /// <summary>Wall along local X with rectangular window openings. Bottom at y = 0.</summary>
        static GameObject WallWithOpenings(float length, float height, float thick, int count, float openW, float openH, float sill, Material mat)
        {
            var root = new GameObject("Wall");
            float pier = (length - count * openW) / (count + 1);
            float x = -length * 0.5f;
            for (int i = 0; i <= count; i++)
            {
                Block(root.transform, $"Pier_{i}", R(pier, height, thick), mat, new Vector3(x + pier * 0.5f, 0, 0));
                x += pier;
                if (i == count) break;
                float cx = x + openW * 0.5f;
                if (sill > 0.01f) Block(root.transform, $"Sill_{i}", R(openW, sill, thick), mat, new Vector3(cx, 0, 0));
                float top = sill + openH;
                if (top < height) Block(root.transform, $"Head_{i}", R(openW, height - top, thick), mat, new Vector3(cx, top, 0));
                x += openW;
            }
            return root;
        }

        /// <summary>Open-frame tower: corner columns, floor slabs, partial walls, unfinished top.</summary>
        static GameObject HollowTower(float w, float d, float h, float floorH, Material mat)
        {
            var root = new GameObject("Tower");
            float c = 1.6f;
            float hx = w * 0.5f - c * 0.5f, hz = d * 0.5f - c * 0.5f;
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Block(root.transform, $"Column_{sx}_{sz}", R(c, h, c), mat, new Vector3(sx * hx, 0, sz * hz));
            int floors = Mathf.FloorToInt((h - 10f) / floorH);
            for (int i = 1; i <= floors; i++)
            {
                float y = i * floorH;
                Block(root.transform, $"Floor_{i}", R(w, 0.8f, d), concreteDark, new Vector3(0, y, 0));
                // Partial walls on alternating faces: hollow but heavy.
                if (i % 3 == 0) Block(root.transform, $"WallN_{i}", R(w, floorH * 0.6f, 0.8f), mat, new Vector3(0, y + 0.8f, d * 0.5f - 0.4f));
                if (i % 4 == 1) Block(root.transform, $"WallE_{i}", R(0.8f, floorH - 0.8f, d * 0.6f), mat, new Vector3(w * 0.5f - 0.4f, y + 0.8f, -d * 0.15f));
            }
            // Unfinished crown: columns continue past the last floor, a lone steel beam.
            float topY = floors * floorH + 0.8f;
            Block(root.transform, "CrownBeam", R(w * 1.2f, 0.5f, 0.5f), metal, new Vector3(w * 0.1f, h - 2f, -hz));
            Block(root.transform, "CrownSlab", R(w * 0.5f, 0.8f, d), concreteDark, new Vector3(-w * 0.25f, Mathf.Min(topY + floorH, h - 1f), 0));
            return root;
        }

        static GameObject Pillar(float size, float height, Material mat)
        {
            var root = new GameObject("Pillar");
            Block(root.transform, "Body", R(size, height, size), mat, Vector3.zero);
            return root;
        }

        static void Fragment(Transform parent, Vector3 centre, Vector3 size, float pitch, float yaw)
        {
            var go = Block(parent, "Fragment", size, concreteWarm, centre);
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            routePoints.Add(centre);
        }

        static void MetalBeam(Transform parent, Vector3 from, Vector3 to, float thickness)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            var go = Block(parent, "SteelBeam", R(thickness, thickness, len), metal, Vector3.zero);
            go.transform.SetPositionAndRotation((from + to) * 0.5f - Vector3.up * thickness * 0.5f, Quaternion.LookRotation(dir.normalized, Vector3.up));
        }

        /// <summary>Connected surf ridge swept along a path (world points). Saved as a SurfGeometry prefab.</summary>
        static void SurfRidge(string name, float sideAngle, float height, Vector3[] worldPath, Material mat)
        {
            Vector3 origin = worldPath[0];
            var local = new Vector3[worldPath.Length];
            for (int i = 0; i < local.Length; i++) local[i] = worldPath[i] - origin;
            Instance("SurfGeometry", name, () =>
            {
                var mesh = Cached(name, () => VanthMeshes.Sweep(name, local, VanthMeshes.RidgeSection(sideAngle, height)));
                return Solid(null, name, mesh, mat);
            }, surfRoot, origin, Quaternion.identity);
            foreach (var p in worldPath) routePoints.Add(p + Vector3.up * height);
        }

        // =====================================================================
        // LOW-LEVEL HELPERS
        // =====================================================================
        static Vector3 R(float x, float y, float z) => new Vector3(Round(x), Round(y), Round(z));
        static float Round(float v) => Mathf.Round(v * 100f) / 100f;
        static string BoxKey(Vector3 s) => $"Box_{s.x:0.##}x{s.y:0.##}x{s.z:0.##}".Replace(',', '.');

        /// <summary>Box with pivot at bottom centre.</summary>
        static GameObject Block(Transform parent, string name, Vector3 size, Material mat, Vector3 localBottomCentre, bool collider = true, bool distant = false)
        {
            var mesh = Cached(BoxKey(size), () => GreyboxMesh.Box(BoxKey(size), size.x, size.y, size.z));
            var go = Solid(parent, name, mesh, mat, collider);
            go.transform.localPosition = localBottomCentre;
            if (distant)
            {
                var mr = go.GetComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off; // far beyond shadow distance anyway
                mr.receiveShadows = false;
            }
            return go;
        }

        static GameObject Solid(Transform parent, string name, Mesh mesh, Material mat, bool collider = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation
                                  | MeshColliderCookingOptions.EnableMeshCleaning
                                  | MeshColliderCookingOptions.WeldColocatedVertices
                                  | MeshColliderCookingOptions.UseFastMidphase;
                mc.sharedMesh = mesh;
            }
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static GameObject Instance(string folder, string key, Func<GameObject> build, Transform parent, Vector3 pos, Quaternion rot)
        {
            if (!prefabs.TryGetValue(key, out var prefab))
            {
                var temp = build();
                temp.name = key;
                prefab = PrefabUtility.SaveAsPrefabAsset(temp, $"{PrefabDir}/{folder}/{Safe(key)}.prefab");
                Object.DestroyImmediate(temp);
                prefabs[key] = prefab;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        /// <summary>Creates or updates a mesh asset (keeps the asset GUID stable across rebuilds).</summary>
        static Mesh Cached(string key, Func<Mesh> build)
        {
            if (meshes.TryGetValue(key, out var m)) return m;
            var fresh = build();
            fresh.name = key;
            string path = $"{MeshDir}/{Safe(key)}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(fresh, existing);
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(existing);
                m = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(fresh, path);
                m = fresh;
            }
            meshes[key] = m;
            return m;
        }

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_');
        }

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // =====================================================================
        // MATERIALS
        // =====================================================================
        static void CreateMaterials()
        {
            Texture2D concA, concAN, concB, concBN, metA, metN;
            if (!VanthTextures.TryFindExternal(out concA, out concAN))
            {
                VanthTextures.Concrete("Concrete_BoardFormed", 1024, new VanthTextures.ConcreteParams
                {
                    baseColor = new Color(0.6f, 0.6f, 0.59f), blotch = 0.28f, grain = 0.22f, streaks = 0.14f,
                    seams = 0.1f, tieHoles = 0.25f, stains = 0.08f, seed = 11
                }, out concA, out concAN);
            }
            VanthTextures.Concrete("Concrete_Weathered", 1024, new VanthTextures.ConcreteParams
            {
                baseColor = new Color(0.5f, 0.5f, 0.5f), blotch = 0.4f, grain = 0.25f, streaks = 0.28f,
                seams = 0.06f, tieHoles = 0f, stains = 0.2f, seed = 47
            }, out concB, out concBN);
            VanthTextures.Metal("Steel_Weathered", 512, 5, out metA, out metN);
            var cloudTex = VanthTextures.CloudSheet("CloudSheet", 512, 3);
            var puffTex = VanthTextures.CloudPuff("CloudPuff", 256, 9);

            var lit = LitShader();
            concreteLight = Lit("Concrete_Light", lit, concA, concAN, new Color(1f, 1f, 1f), 0.25f, 0.12f);
            concretePale = Lit("Concrete_Pale_Surf", lit, concA, concAN, new Color(1.08f, 1.09f, 1.1f), 0.25f, 0.18f);
            concreteWarm = Lit("Concrete_Warm", lit, concB, concBN, new Color(1.05f, 1.0f, 0.94f), 0.2f, 0.1f);
            concreteDark = Lit("Concrete_Dark", lit, concB, concBN, new Color(0.78f, 0.8f, 0.83f), 0.2f, 0.08f);
            metal = Lit("Steel_Dark", lit, metA, metN, Color.white, 0.5f, 0.35f);
            if (metal.HasProperty("_Metallic")) metal.SetFloat("_Metallic", 0.6f);

            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            glow = LoadOrCreateMaterial($"{MatDir}/Checkpoint_Glow.mat", unlit);
            SetC(glow, "_BaseColor", new Color(0.55f, 0.62f, 0.7f));
            glow.enableInstancing = true;

            var cloudShader = AssetDatabase.LoadAssetAtPath<Shader>(CloudShaderPath);
            if (cloudShader == null) cloudShader = Shader.Find("VANTH/CloudLayer");
            cloudSea = Cloud("Cloud_Sea", cloudShader, cloudTex, 16f, 0.36f, 0.38f, 1f, new Color(0.88f, 0.9f, 0.93f), new Color(0.55f, 0.6f, 0.67f), true);
            cloudLow = Cloud("Cloud_Under", cloudShader, cloudTex, 9f, 0.15f, 0.4f, 1f, new Color(0.66f, 0.7f, 0.76f), new Color(0.45f, 0.5f, 0.57f), true);
            cloudWisp = Cloud("Cloud_Wisps", cloudShader, cloudTex, 22f, 0.58f, 0.3f, 0.55f, new Color(0.9f, 0.92f, 0.95f), new Color(0.7f, 0.74f, 0.8f), true);
            cloudPuff = Cloud("Cloud_Puff", cloudShader, puffTex, 1f, 0.12f, 0.45f, 0.85f, new Color(0.9f, 0.92f, 0.95f), new Color(0.6f, 0.65f, 0.72f), false);
            AssetDatabase.SaveAssets();
        }

        static Shader LitShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            Shader s = rp != null ? rp.defaultShader : null;
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            return s;
        }

        static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader)
            {
                m.shader = shader;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float tiling, float smoothness)
        {
            var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat", shader);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", albedo); m.SetTextureScale("_MainTex", Vector2.one * tiling); }
            SetC(m, "_BaseColor", tint);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                SetF(m, "_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            SetF(m, "_Smoothness", smoothness);
            SetF(m, "_Metallic", 0f);
            m.enableInstancing = true;
            return m;
        }

        static Material Cloud(string name, Shader shader, Texture2D tex, float tiling, float coverage, float softness, float opacity, Color lit, Color shadow, bool scroll)
        {
            var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat", shader);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", Vector2.one * tiling);
            SetF(m, "_Coverage", coverage);
            SetF(m, "_Softness", softness);
            SetF(m, "_Opacity", opacity);
            SetC(m, "_Color", lit);
            SetC(m, "_ShadowColor", shadow);
            if (!scroll)
            {
                m.SetVector("_Scroll1", Vector4.zero);
                m.SetVector("_Scroll2", Vector4.zero);
                SetF(m, "_Scale2", 1f);
                SetF(m, "_CameraFade", 40f);
            }
            m.renderQueue = (int)RenderQueue.Transparent;
            m.enableInstancing = true;
            return m;
        }

        static void SetF(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        static void SetC(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }

        // =====================================================================
        static void AddSceneToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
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
