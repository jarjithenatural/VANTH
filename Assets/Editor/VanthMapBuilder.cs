using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Parkour.DebugTools;
using Vanth.Checkpoints;
using Vanth.Environment;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Menu: VANTH > Build Suspended Map.
    /// Generates the scene Assets/Scenes/VANTH_Suspended.unity: a brutalist megastructure suspended above
    /// an endless cloud sea, built around one continuous movement route:
    ///   0 Threshold (spawn hall) -> 1 Long Gallery (run) -> 2 Compression Hall (slide) ->
    ///   3 Broken Causeway (jump) -> 4 Plinth + stepped climb -> 5 The Fins (long surf) ->
    ///   6 Transfer Island -> 7 second surf -> 8 Sanctum (terminus).
    /// Everything it creates lives in Assets/VANTH_Map (plus generated textures in Assets/Art/Textures).
    /// Re-running rebuilds the scene; nothing else in the project is touched.
    /// </summary>
    public static partial class VanthMapBuilder
    {
        const string Root = "Assets/VANTH_Map";
        const string MeshDir = Root + "/Meshes";
        const string MatDir = Root + "/Materials";
        const string PrefabDir = Root + "/Prefabs";
        public const string ScenePath = "Assets/Scenes/VANTH_Suspended.unity";
        const string SettingsPath = "Assets/Parkour/Settings/MovementSettings_Default.asset";
        const string CloudShaderPath = "Assets/Art/Clouds/CloudLayer.shader";
        const string SkyShaderPath = "Assets/Art/Sky/VanthOvercastSky.shader";

        // Slide geometry: crouch/slide body is 0.9 m, standing is 1.8 m.
        const float SlideClearance = 1.2f;
        const float HallPitch = 8f;

        static Material mFloor, mWall, mDark, mWarm, mSurf, mRecess, mSteel, mGlow;
        static Material mCloudSea, mCloudUnder, mCloudMid, mCloudHigh, mCloudPuff, mDust, mSky;

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly List<Vector3> route = new List<Vector3>();
        static readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
        static GameObject checkpointPrefab;
        static Transform tRoute, tNear, tDistant, tFloating, tClouds, tCheckpoints;
        static System.Random rnd;
        static int uid;

        [MenuItem("VANTH/Build Suspended Map")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Build());
        }

        /// <summary>Builds everything without any dialog. Returns a short summary.</summary>
        public static string Build()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MovementSettings>(SettingsPath);
            if (settings == null) throw new Exception($"Movement settings not found at {SettingsPath}");

            try
            {
                meshes.Clear(); route.Clear(); checkpoints.Clear();
                rnd = new System.Random(1971);
                uid = 0;
                foreach (var f in new[] { MeshDir, MatDir, PrefabDir, "Assets/Scenes" }) EnsureFolder(f);

                EditorUtility.DisplayProgressBar("VANTH", "Textures and materials...", 0.1f);
                CreateMaterials();

                EditorUtility.DisplayProgressBar("VANTH", "Route architecture...", 0.35f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var world = new GameObject("World").transform;
                tRoute = Group("Route", world);
                tNear = Group("NearArchitecture", world);
                tFloating = Group("FloatingFragments", world);
                tDistant = Group("DistantMegastructures", world);
                tClouds = Group("Clouds", world);
                tCheckpoints = new GameObject("Checkpoints").transform;
                checkpointPrefab = BuildCheckpointPrefab();

                BuildThreshold();
                BuildGallery();
                BuildHall();
                BuildCauseway();
                BuildPlinth();
                BuildSurf();
                BuildSanctum();
                BuildRelay();

                EditorUtility.DisplayProgressBar("VANTH", "Megastructures...", 0.6f);
                BuildNearArchitecture();
                BuildFloatingFragments();
                BuildDistant();
                BuildCitadel();

                EditorUtility.DisplayProgressBar("VANTH", "Clouds and atmosphere...", 0.8f);
                BuildClouds();
                BuildAtmosphere();
                BuildApproach();
                BuildPlayerAndSystems(settings);
                EditorUtility.DisplayProgressBar("VANTH", "Environment art...", 0.9f);
                VanthEnvironmentArt.Apply(save: false); // lighting, grade, materials, far-field architecture (no colliders)

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddSceneToBuildSettings(ScenePath);
                AssetDatabase.SaveAssets();

                int renderers = Object.FindObjectsByType<MeshRenderer>().Length;
                int colliders = Object.FindObjectsByType<MeshCollider>().Length;
                return $"[VANTH] Built {ScenePath}: {renderers} renderers, {colliders} colliders, {checkpoints.Count} checkpoints, {meshes.Count} meshes.";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // =====================================================================
        // 0  THRESHOLD: spawn hall under a coffered canopy, floating on an inverted ziggurat
        // =====================================================================
        static void BuildThreshold()
        {
            var z = Group("0_Threshold", tRoute);
            Floor(z, "Threshold_Floor", new Vector3(0, 300, 0), 56, 70, 5, mFloor, 0.2f);
            // Inverted stepped mass underneath: the whole hall hangs in the air.
            Block(z, "Underside_1", new Vector3(48, 10, 62), new Vector3(0, 285, 0), mDark);
            Block(z, "Underside_2", new Vector3(36, 12, 46), new Vector3(0, 273, 0), mWarm);
            Block(z, "Underside_3", new Vector3(22, 14, 30), new Vector3(0, 259, 0), mDark);
            Block(z, "Underside_Spire", new Vector3(7, 70, 7), new Vector3(0, 189, 0), mDark);

            // Blade walls and coffered canopy.
            foreach (float sx in new[] { -1f, 1f })
                Block(z, $"Blade_{(sx < 0 ? "L" : "R")}", new Vector3(2.5f, 22, 44), new Vector3(sx * 20f, 300, -4), mWall);
            Block(z, "Canopy", new Vector3(46, 2.6f, 48), new Vector3(0, 322, -4), mWall);
            for (int i = -2; i <= 2; i++)
                Block(z, $"CanopyRib_{i}", new Vector3(1.2f, 1.8f, 48), new Vector3(i * 8f, 320.2f, -4), mDark, 0.1f);
            Block(z, "CanopyCrossBeam", new Vector3(46, 1.8f, 1.6f), new Vector3(0, 320.2f, 12), mDark, 0.1f);

            // Back monolith with tall slot windows.
            SlottedWall(z, "BackMonolith", new Vector3(0, 262, -38), 64, 76, 4, 5, 1.6f, 34, 26, mDark, 0f);
            // Low plinth benches (cover, rhythm), outside the running line.
            Block(z, "Bench_L", new Vector3(3, 0.9f, 16), new Vector3(-12, 300, -10), mWarm);
            Block(z, "Bench_R", new Vector3(3, 0.9f, 16), new Vector3(12, 300, -10), mWarm);

            AddCheckpoint(0, new Vector3(0, 300, -22), 0, new Vector3(40, 10, 14), "CP0_Threshold");
            RouteLine(new Vector3(0, 300, -30), new Vector3(0, 300, 35));
        }

        // =====================================================================
        // 1  LONG GALLERY: 200 m elevated walkway, rhythm of portal frames and roof bays (running)
        // =====================================================================
        static void BuildGallery()
        {
            var z = Group("1_LongGallery", tRoute);
            Floor(z, "Gallery_Walkway", new Vector3(0, 300, 135), 18, 204, 3, mFloor, 0.2f); // z 33..237
            Block(z, "Gallery_Downstand", new Vector3(7, 8, 204), new Vector3(0, 289, 135), mDark);
            foreach (float pz in new[] { 70f, 135f, 200f })
            {
                Block(z, $"Pylon_{pz}", new Vector3(6, 340, 6), new Vector3(0, -51, pz), mDark);
                if (pz == 135f)
                    // The middle pylon head juts out past the walkway (z 132..145): a secret ledge 11 m below
                    // the deck, seen by looking over the edge where the curb is missing. It holds an Echo.
                    Block(z, $"PylonHead_{pz}", new Vector3(24, 4, 13), new Vector3(0, 285, 138.5f), mWarm);
                else
                    Block(z, $"PylonHead_{pz}", new Vector3(16, 4, 10), new Vector3(0, 285, pz), mWarm);
            }
            // Curbs along both edges. The right curb has a gap above the secret ledge.
            Block(z, "Curb_L", new Vector3(0.6f, 0.5f, 204), new Vector3(-8.7f, 300, 135), mWarm, 0.08f);
            Block(z, "Curb_R_A", new Vector3(0.6f, 0.5f, 99), new Vector3(8.7f, 300, 82.5f), mWarm, 0.08f);   // z 33..132
            Block(z, "Curb_R_B", new Vector3(0.6f, 0.5f, 92), new Vector3(8.7f, 300, 191f), mWarm, 0.08f);    // z 145..237

            // Portal frames every 17 m. Legs stand outside the 18 m deck, so the lane stays clear.
            int bay = 0;
            for (float pz = 45f; pz <= 232f; pz += 17f, bay++)
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    Block(z, $"Leg_{bay}_{(sx < 0 ? "L" : "R")}", new Vector3(2.4f, 34, 3), new Vector3(sx * 10.4f, 284, pz), mWall);
                    Block(z, $"Corbel_{bay}_{(sx < 0 ? "L" : "R")}", new Vector3(3, 3, 3.6f), new Vector3(sx * 10.4f, 281, pz), mDark);
                }
                Block(z, $"Lintel_{bay}", new Vector3(23.2f, 2.6f, 3), new Vector3(0, 318, pz), mWall);
                // Roof bays on alternate spans: bands of light and shadow sweep past at speed.
                if (bay % 2 == 0 && pz + 17f <= 236f)
                    Block(z, $"RoofBay_{bay}", new Vector3(23.2f, 1.4f, 14), new Vector3(0, 320.6f, pz + 8.5f), mDark);
            }
            RouteLine(new Vector3(0, 300, 35), new Vector3(0, 300, 237));
        }

        // =====================================================================
        // 2  COMPRESSION HALL: 8° downhill hall, low slot walls, final 1.25 m tunnel (sliding)
        // =====================================================================
        static float HallFloorY(float zz) => zz <= 247f ? 300f : zz >= 347f ? 300f - 100f * Mathf.Tan(HallPitch * Mathf.Deg2Rad) : 300f - (zz - 247f) * Mathf.Tan(HallPitch * Mathf.Deg2Rad);

        static void BuildHall()
        {
            var z = Group("2_CompressionHall", tRoute);
            float yLow = HallFloorY(400f); // 285.95

            // Floors: flat entry (overlaps the gallery), 8° slope, flat exit. Plain edges at the slope joints.
            Floor(z, "Hall_EntryFloor", new Vector3(0, 300, 241), 14, 12, 2, mFloor, 0f);        // z 235..247
            var slope = SlopedSlab(z, "Hall_SlopeFloor", new Vector3(0, 300, 247), 0f, 100f, 14, 2, HallPitch, mFloor); // z 247..347
            Floor(z, "Hall_ExitFloor", new Vector3(0, yLow, 361), 14, 28, 2, mFloor, 0f);         // z 347..375

            // Pale floor-edge light lines: the only light in the hall besides the roof slits; they draw the slide line.
            float slopeLen = 100f / Mathf.Cos(HallPitch * Mathf.Deg2Rad);
            foreach (float sx in new[] { -1f, 1f })
            {
                string s = sx < 0 ? "L" : "R";
                GlowStrip(z, $"Strip_Entry_{s}", new Vector3(0.16f, 0.04f, 12), new Vector3(sx * 6.75f, 300, 241));
                GlowStrip(slope, $"Strip_Slope_{s}", new Vector3(0.16f, 0.04f, slopeLen), new Vector3(sx * 6.75f, 0, slopeLen * 0.5f));
                GlowStrip(z, $"Strip_Exit_{s}", new Vector3(0.16f, 0.04f, 28), new Vector3(sx * 6.75f, yLow, 361));
            }

            // Side walls, roof with skylight slits.
            foreach (float sx in new[] { -1f, 1f })
            {
                string s = sx < 0 ? "L" : "R";
                Block(z, $"HallWall_{s}", new Vector3(3, 46, 140), new Vector3(sx * 8.5f, 270, 305), mWall);
                for (float fz = 245f; fz <= 365f; fz += 15f)
                    Block(z, $"Buttress_{s}_{fz}", new Vector3(5, 52, 2.2f), new Vector3(sx * 12.5f, 264, fz), mDark);
            }
            for (float rz = 237f; rz < 375f; rz += 12.5f)
                Block(z, $"RoofSegment_{rz}", new Vector3(21, 2, 10), new Vector3(0, 316, rz + 5f), mDark);
            Block(z, "Hall_Underside", new Vector3(24, 26, 120), new Vector3(0, 244, 306), mDark);
            Block(z, "Hall_HangingSpire", new Vector3(8, 60, 8), new Vector3(0, 184, 330), mWarm);

            // Entry facade with a tall opening.
            Block(z, "EntryFacade_L", new Vector3(13, 52, 4), new Vector3(-13.5f, 270, 235), mWall);
            Block(z, "EntryFacade_R", new Vector3(13, 52, 4), new Vector3(13.5f, 270, 235), mWall);
            Block(z, "EntryFacade_Top", new Vector3(14, 8, 4), new Vector3(0, 314, 235), mWall);

            // Slot walls across the slope: a 1.2 m gap at floor level. Standing (1.8 m) does not fit; sliding does.
            int gate = 0;
            foreach (float gz in new[] { 264f, 282f, 300f, 318f, 334f })
            {
                float bottom = HallFloorY(gz - 1f) + SlideClearance;
                Block(z, $"SlideGate_{gate}", new Vector3(14, 316f - bottom, 2), new Vector3(0, bottom, gz), mDark, 0.12f);
                // Light lip on the gate's leading underside edge: marks the slot from far away.
                GlowStrip(z, $"SlideGate_{gate}_Lip", new Vector3(13.6f, 0.05f, 0.12f), new Vector3(0, bottom - 0.05f, gz - 0.85f));
                gate++;
            }

            // Final compression tunnel over the flat exit: 22 m long, 1.25 m clear.
            float tunnelBottom = yLow + 1.25f;
            Block(z, "CompressionTunnel", new Vector3(14, 316f - tunnelBottom, 22), new Vector3(0, tunnelBottom, 360), mDark, 0.1f); // z 349..371
            GlowStrip(z, "CompressionTunnel_Lip", new Vector3(13.6f, 0.05f, 0.12f), new Vector3(0, tunnelBottom - 0.05f, 349.15f));
            // Exit facade: a monolithic wall with a single thin slot the player shoots out of.
            Block(z, "ExitFacade", new Vector3(40, 322f - tunnelBottom, 4), new Vector3(0, tunnelBottom, 373), mWall);
            Block(z, "ExitFacade_L", new Vector3(13, tunnelBottom - 266f, 4), new Vector3(-13.5f, 266, 373), mWall);
            Block(z, "ExitFacade_R", new Vector3(13, tunnelBottom - 266f, 4), new Vector3(13.5f, 266, 373), mWall);

            // Launch deck and kicker.
            Floor(z, "LaunchDeck", new Vector3(0, yLow, 388), 30, 30, 4, mFloor, 0f);             // z 373..403
            Block(z, "LaunchDeck_Underside", new Vector3(20, 14, 24), new Vector3(0, yLow - 18, 388), mDark);
            SlopedSlab(z, "Kicker", new Vector3(0, yLow, 403), 0f, 8f, 12, 1.5f, -12f, mWarm);
            AddCheckpoint(1, new Vector3(0, yLow, 385), 0, new Vector3(30, 10, 16), "CP1_LaunchDeck");

            for (float rz = 237f; rz <= 410f; rz += 12f) route.Add(new Vector3(0, HallFloorY(rz), rz));
        }

        // =====================================================================
        // 3  BROKEN CAUSEWAY: floating slab fragments, growing gaps, stepping down (jumping)
        // =====================================================================
        static void BuildCauseway()
        {
            var z = Group("3_BrokenCauseway", tRoute);
            // (centre x, top y, start z, depth, width)
            float[,] f = { { 0, 285, 421, 14, 13 }, { 2, 282, 444, 12, 12 }, { -1.5f, 279, 465, 12, 11 }, { 1, 275, 487, 12, 12 } };
            for (int i = 0; i < f.GetLength(0); i++)
            {
                float x = f[i, 0], y = f[i, 1], z0 = f[i, 2], d = f[i, 3], w = f[i, 4];
                var top = new Vector3(x, y, z0 + d * 0.5f);
                Floor(z, $"Fragment_{i}", top, w, d, 3, mSurf, 0.15f); // pale tops: readable landing targets
                // Broken, heavy underside and hanging debris.
                Block(z, $"Fragment_{i}_Under", new Vector3(w * 0.7f, 6, d * 0.75f), top + new Vector3(0, -9, 0), mDark, -1f, true, new Vector3(0, 4 * i, 0));
                Block(z, $"Fragment_{i}_Debris", new Vector3(w * 0.3f, 3, d * 0.3f), top + new Vector3(w * 0.2f, -16 - i * 2, -d * 0.1f), mWarm, -1f, false, new Vector3(9, 20 * i, -7));
                route.Add(top);
            }
        }

        // =====================================================================
        // 4  PLINTH: big landing platform, blade walls, stepped climb to the surf drop
        // =====================================================================
        static void BuildPlinth()
        {
            var z = Group("4_Plinth", tRoute);
            Floor(z, "Plinth", new Vector3(0, 267, 542), 44, 60, 6, mFloor, 0.25f); // z 512..572
            Block(z, "Plinth_Under_1", new Vector3(36, 14, 50), new Vector3(0, 247, 542), mDark);
            Block(z, "Plinth_Under_2", new Vector3(22, 20, 32), new Vector3(0, 227, 545), mWarm);
            Block(z, "Plinth_Pylon", new Vector3(8, 230, 8), new Vector3(0, -3, 548), mDark);
            foreach (float sx in new[] { -1f, 1f })
                Block(z, $"PlinthBlade_{(sx < 0 ? "L" : "R")}", new Vector3(3, 26, 34), new Vector3(sx * 20.5f, 267, 532), mWall);
            Block(z, "PlinthCantilever", new Vector3(30, 3, 22), new Vector3(-6, 293, 530), mWall);

            // Stepped climb: six 1.2 m steps (jumpable), nested blocks running to the drop edge at z = 592.
            for (int i = 0; i < 6; i++)
            {
                float z0 = 545f + 5f * i, z1 = 592f;
                float top = 267f + 1.2f * (i + 1);
                Block(z, $"Step_{i}", new Vector3(16, top - 258f, z1 - z0), new Vector3(0, 258, (z0 + z1) * 0.5f), i % 2 == 0 ? mWarm : mFloor, 0.1f);
                route.Add(new Vector3(0, top, z0 + 2f));
            }
            Block(z, "DropTower_Body", new Vector3(16, 60, 20), new Vector3(0, 198, 582), mDark);
            AddCheckpoint(2, new Vector3(0, 267, 520), 0, new Vector3(40, 10, 14), "CP2_Plinth");
            RouteLine(new Vector3(0, 267, 512), new Vector3(0, 267, 572));
        }

        // =====================================================================
        // 5-7  THE FINS: two long, curving triangular surf ridges, a transfer island between them.
        // Fins are 16 m tall so a rider has a wide face to hold a line on; each landing target sits
        // well below the fin's end so a rider leaving low on the face clears the platform edge.
        // =====================================================================
        const float IslandY = 196f, SanctumY = 126f;

        static void BuildSurf()
        {
            var z = Group("5_TheFins", tRoute);
            fin1Path = SurfRidge(z, "Fin_1", 60f, 16f, new[]
            {
                new Vector3(0, 268, 600), new Vector3(0, 263, 640), new Vector3(-8, 255, 690), new Vector3(-24, 245, 740),
                new Vector3(-40, 235, 790), new Vector3(-48, 226, 835), new Vector3(-50, 220, 872)
            });

            var island = Group("6_TransferIsland", tRoute);
            Floor(island, "Island", new Vector3(-50, IslandY, 896), 60, 60, 5, mFloor, 0.2f); // z 866..926, overlaps the end of Fin 1
            Block(island, "Island_Under", new Vector3(44, 18, 44), new Vector3(-50, IslandY - 23, 896), mDark);
            Block(island, "Island_Spire", new Vector3(6, 90, 6), new Vector3(-50, IslandY - 113, 896), mWarm);
            Block(island, "Island_Monolith_A", new Vector3(5, 30, 2.5f), new Vector3(-74, IslandY, 910), mDark, -1f, true, new Vector3(0, 14, 0));
            Block(island, "Island_Monolith_B", new Vector3(4, 22, 2.5f), new Vector3(-26, IslandY, 914), mWall, -1f, true, new Vector3(0, -9, 0));
            AddCheckpoint(3, new Vector3(-50, IslandY, 884), 0, new Vector3(60, 14, 30), "CP3_TransferIsland");

            fin2Path = SurfRidge(z, "Fin_2", 58f, 16f, new[]
            {
                new Vector3(-50, 192, 936), new Vector3(-46, 185, 980), new Vector3(-30, 175, 1030), new Vector3(-5, 164, 1080),
                new Vector3(20, 153, 1130), new Vector3(32, 145, 1170), new Vector3(35, 140, 1200)
            });
        }

        // =====================================================================
        // 8  SANCTUM: terminus platform, colossal frame, hovering inverted monolith
        // =====================================================================
        static void BuildSanctum()
        {
            var z = Group("8_Sanctum", tRoute);
            float y = SanctumY;
            Floor(z, "Sanctum", new Vector3(35, y, 1232), 80, 80, 6, mFloor, 0.3f); // z 1192..1272: the end of Fin 2 runs into it
            Block(z, "Sanctum_Under_1", new Vector3(64, 16, 64), new Vector3(35, y - 22, 1232), mDark);
            Block(z, "Sanctum_Under_2", new Vector3(40, 22, 40), new Vector3(35, y - 44, 1232), mWarm);
            Block(z, "Sanctum_Under_3", new Vector3(18, 30, 18), new Vector3(35, y - 74, 1232), mDark);
            // Colossal frame at the far edge.
            Block(z, "Frame_L", new Vector3(6, 52, 6), new Vector3(15, y, 1264), mWall);
            Block(z, "Frame_R", new Vector3(6, 52, 6), new Vector3(55, y, 1264), mWall);
            Block(z, "Frame_Lintel", new Vector3(46, 7, 6), new Vector3(35, y + 52, 1264), mWall);
            // Hovering inverted monolith (no collider, drifts).
            var mono = Block(z, "HoveringMonolith", new Vector3(14, 64, 14), new Vector3(35, y + 62, 1236), mDark, -1f, false);
            AddFloat(mono, 2.5f, 22f, 1.2f, 0.3f);
            finaleMonolith = mono;
            // Low benches near the arrival edge.
            for (int i = 0; i < 4; i++)
                Block(z, $"SanctumBench_{i}", new Vector3(10, 0.9f, 2.4f), new Vector3(i < 2 ? -0f + i * 14 : 42 + (i - 2) * 14, y, 1250), mWarm);
            AddCheckpoint(4, new Vector3(35, y, 1214), 0, new Vector3(80, 20, 40), "CP4_Sanctum");
            RouteLine(new Vector3(35, y, 1192), new Vector3(35, y, 1272));
        }

        // =====================================================================
        // NEAR ARCHITECTURE (visible scale references beside the route; not reachable, no colliders)
        // =====================================================================
        static void BuildNearArchitecture()
        {
            var t = tNear;
            // A lower, parallel aqueduct beside the gallery.
            Block(t, "Aqueduct_Deck", new Vector3(12, 7, 320), new Vector3(-78, 252, 150), mWarm, -1f, false);
            for (float pz = 10f; pz <= 300f; pz += 40f)
                Block(t, $"Aqueduct_Pier_{pz}", new Vector3(5, 300, 9), new Vector3(-78, -48, pz), mDark, -1f, false);
            // Slab tower to the right of the gallery.
            SolidTower(t, new Vector3(95, 0, 120), 38, 30, 380, 12f, mDark);
            // Skeletal unfinished towers near the hall and plinth.
            HollowTower(t, new Vector3(-62, 120, 300), 22, 22, 230, 8, mWall);
            HollowTower(t, new Vector3(70, 60, 560), 26, 20, 250, 9, mDark);
            // "The Slab": a vast wall building that the first fin curves past.
            SolidTower(t, new Vector3(-150, 0, 760), 30, 180, 330, -8f, mWall);
            // Bridge between two towers framing the second fin.
            SolidTower(t, new Vector3(-120, 0, 1100), 26, 26, 300, 20f, mDark);
            SolidTower(t, new Vector3(130, 0, 1080), 28, 24, 280, -15f, mWarm);
            Block(t, "SkyBridge", new Vector3(250, 8, 10), new Vector3(5, 236, 1090), mWall, -1f, false, new Vector3(0, -2, 0));
            // Steel beam from the gallery roof to the slab tower (eerie, unfinished).
            Beam(t, new Vector3(11, 318, 180), new Vector3(77, 300, 120), 1.2f);
        }

        // =====================================================================
        // FLOATING FRAGMENTS: tilted slabs drifting at mid distance
        // =====================================================================
        static void BuildFloatingFragments()
        {
            int placed = 0, tries = 0;
            while (placed < 22 && tries < 3000)
            {
                tries++;
                Vector3 anchor = route[rnd.Next(route.Count)];
                float ang = R(0, Mathf.PI * 2), dist = R(110, 330);
                var p = anchor + new Vector3(Mathf.Cos(ang) * dist, R(-70, 80), Mathf.Sin(ang) * dist);
                if (!FarFromRoute(p, 95f)) continue;
                var g = Group($"Fragment_{placed:00}", tFloating);
                g.position = p;
                g.rotation = Quaternion.Euler(R(-12, 12), R(0, 360), R(-10, 10));
                float w = R(14, 40), d = R(10, 34);
                Block(g, "Slab", new Vector3(w, R(2.5f, 5), d), Vector3.zero, rnd.Next(2) == 0 ? mDark : mWarm, -1f, false);
                if (rnd.Next(3) > 0) Block(g, "Mass", new Vector3(w * R(0.3f, 0.6f), R(6, 18), d * R(0.3f, 0.7f)), new Vector3(R(-w * 0.2f, w * 0.2f), R(-18, -6), 0), mDark, -1f, false);
                if (rnd.Next(3) == 0) Block(g, "Fin", new Vector3(2, R(10, 24), d * 0.8f), new Vector3(w * 0.35f, 2, 0), mWall, -1f, false);
                AddFloat(g.gameObject, R(0.8f, 3f), R(14, 30), R(-0.8f, 0.8f), (float)rnd.NextDouble());
                placed++;
            }
        }

        // =====================================================================
        // DISTANT MEGASTRUCTURES: silhouettes rising from / floating above the cloud sea
        // =====================================================================
        static void BuildDistant()
        {
            Vector3 centre = new Vector3(0, 0, 650);
            int placed = 0, tries = 0;
            while (placed < 48 && tries < 4000)
            {
                tries++;
                float ang = R(0, Mathf.PI * 2), rad = R(420, 1700);
                var p = centre + new Vector3(Mathf.Cos(ang) * rad, 0, Mathf.Sin(ang) * rad);
                if (!FarFromRoute(new Vector3(p.x, 250, p.z), 260f)) continue;
                Material mat = rnd.Next(3) == 0 ? mWarm : mDark;
                switch (rnd.Next(5))
                {
                    case 0:
                    case 1: SolidTower(tDistant, p, R(30, 80), R(30, 70), R(180, 560), R(0, 90), mat, true); break;
                    case 2: Ziggurat(tDistant, new Vector3(p.x, R(140, 420), p.z), R(60, 140), 3 + rnd.Next(3), R(0, 90), mat); break;
                    case 3: Frame(tDistant, p, R(60, 160), R(200, 460), R(10, 22), R(0, 180), mat); break;
                    default: SlabCluster(tDistant, new Vector3(p.x, R(120, 380), p.z), 3 + rnd.Next(4), mat); break;
                }
                placed++;
            }
        }

        static void SolidTower(Transform parent, Vector3 basePos, float w, float d, float top, float yaw, Material mat, bool far = false)
        {
            var g = Group($"Tower_{uid++}", parent);
            g.position = new Vector3(basePos.x, 0, basePos.z);
            g.rotation = Quaternion.Euler(0, yaw, 0);
            const float bottom = -180f;
            Block(g, "Shaft", new Vector3(w, top - bottom, d), new Vector3(0, bottom, 0), mat, -1f, false, default, far);
            // Recessed vertical slots on two faces.
            int slots = 2 + rnd.Next(3);
            for (int i = 0; i < slots; i++)
            {
                float x = Mathf.Lerp(-w * 0.32f, w * 0.32f, slots == 1 ? 0.5f : i / (float)(slots - 1));
                float len = (top - bottom) * R(0.2f, 0.45f);
                Block(g, $"Slot_{i}", new Vector3(Mathf.Max(1.2f, w * 0.05f), len, 0.6f), new Vector3(x, top - len - R(10, 50), d * 0.5f), mRecess, 0.05f, false, default, far);
                Block(g, $"SlotB_{i}", new Vector3(0.6f, len * 0.8f, Mathf.Max(1.2f, d * 0.05f)), new Vector3(w * 0.5f, top - len - R(20, 60), Mathf.Lerp(-d * 0.3f, d * 0.3f, i / (float)Mathf.Max(1, slots - 1))), mRecess, 0.05f, false, default, far);
            }
            switch (rnd.Next(4))
            {
                case 0: Block(g, "Cantilever", new Vector3(w * 1.7f, R(10, 22), d * 0.7f), new Vector3(w * 0.45f, top - R(30, 70), 0), mat, -1f, false, default, far); break;
                case 1: Block(g, "Crown", new Vector3(w * 0.55f, R(18, 40), d * 0.6f), new Vector3(-w * 0.18f, top, 0), mat, -1f, false, default, far); break;
                case 2:
                    Block(g, "CrownLegL", new Vector3(3, 30, 3), new Vector3(-w * 0.4f, top, 0), mat, -1f, false, default, far);
                    Block(g, "CrownLegR", new Vector3(3, 30, 3), new Vector3(w * 0.4f, top, 0), mat, -1f, false, default, far);
                    Block(g, "CrownLintel", new Vector3(w * 0.8f + 3, 4, 3), new Vector3(0, top + 30, 0), mat, -1f, false, default, far);
                    break;
                default: Block(g, "Cap", new Vector3(w * 1.35f, 6, d * 1.35f), new Vector3(0, top, 0), mat, -1f, false, default, far); break;
            }
        }

        static void HollowTower(Transform parent, Vector3 basePos, float w, float d, float h, float floorH, Material mat)
        {
            var g = Group($"HollowTower_{uid++}", parent);
            g.position = basePos;
            float c = 3.2f, hx = w * 0.5f - c * 0.5f, hz = d * 0.5f - c * 0.5f;
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Block(g, $"Column_{sx}_{sz}", new Vector3(c, h, c), new Vector3(sx * hx, 0, sz * hz), mat, -1f, false);
            int floors = Mathf.FloorToInt((h - 12f) / floorH);
            for (int i = 1; i <= floors; i++)
            {
                float y = i * floorH;
                if (i % 5 == 3) continue; // missing floors: unfinished, unsettling
                Block(g, $"Floor_{i}", new Vector3(w, 1.8f, d), new Vector3(0, y, 0), mDark, -1f, false);
                if (i % 3 == 0) Block(g, $"Wall_{i}", new Vector3(w, floorH * 0.6f, 0.9f), new Vector3(0, y + 0.9f, d * 0.5f - 0.45f), mat, -1f, false);
                if (i % 4 == 1) Block(g, $"WallE_{i}", new Vector3(0.9f, floorH - 0.9f, d * 0.6f), new Vector3(w * 0.5f - 0.45f, y + 0.9f, -d * 0.15f), mat, -1f, false);
            }
            Block(g, "CrownBeam", new Vector3(w * 1.3f, 0.6f, 0.6f), new Vector3(w * 0.12f, h - 2f, -hz), mSteel, 0.05f, false);
        }

        static void Ziggurat(Transform parent, Vector3 topPos, float baseW, int tiers, float yaw, Material mat)
        {
            var g = Group($"Ziggurat_{uid++}", parent);
            g.position = topPos;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            float y = 0f, w = baseW;
            for (int i = 0; i < tiers; i++)
            {
                float th = R(10, 26);
                y -= th;
                Block(g, $"Tier_{i}", new Vector3(w, th, w * R(0.6f, 1f)), new Vector3(0, y, 0), i % 2 == 0 ? mat : mDark, -1f, false, default, true);
                w *= R(0.55f, 0.75f);
            }
            Block(g, "Spire", new Vector3(Mathf.Max(4, w * 0.4f), R(40, 120), Mathf.Max(4, w * 0.4f)), new Vector3(0, y - 80f, 0), mDark, -1f, false, default, true);
            AddFloat(g.gameObject, R(1f, 4f), R(30, 60), R(-0.3f, 0.3f), (float)rnd.NextDouble());
        }

        static void Frame(Transform parent, Vector3 basePos, float span, float height, float thick, float yaw, Material mat)
        {
            var g = Group($"Frame_{uid++}", parent);
            g.position = new Vector3(basePos.x, 0, basePos.z);
            g.rotation = Quaternion.Euler(0, yaw, 0);
            const float bottom = -180f;
            Block(g, "LegL", new Vector3(thick, height - bottom, thick * 1.4f), new Vector3(-span * 0.5f, bottom, 0), mat, -1f, false, default, true);
            Block(g, "LegR", new Vector3(thick, height - bottom, thick * 1.4f), new Vector3(span * 0.5f, bottom, 0), mat, -1f, false, default, true);
            Block(g, "Lintel", new Vector3(span + thick, thick * 1.3f, thick * 1.4f), new Vector3(0, height, 0), mat, -1f, false, default, true);
        }

        static void SlabCluster(Transform parent, Vector3 pos, int count, Material mat)
        {
            var g = Group($"SlabCluster_{uid++}", parent);
            g.position = pos;
            for (int i = 0; i < count; i++)
            {
                var s = Block(g, $"Slab_{i}", new Vector3(R(40, 110), R(5, 12), R(30, 80)), new Vector3(R(-60, 60), R(-60, 60), R(-60, 60)),
                    i % 2 == 0 ? mat : mDark, -1f, false, new Vector3(R(-8, 8), R(0, 180), R(-8, 8)), true);
                AddFloat(s, R(1f, 3.5f), R(25, 50), R(-0.4f, 0.4f), (float)rnd.NextDouble());
            }
        }

        static void SlottedWall(Transform parent, string name, Vector3 bottomCentre, float length, float height, float thick, int slots, float slotW, float slotH, float sill, Material mat, float yaw)
        {
            var g = Group(name, parent);
            g.position = bottomCentre;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            float pier = (length - slots * slotW) / (slots + 1);
            float x = -length * 0.5f;
            for (int i = 0; i <= slots; i++)
            {
                Block(g, $"Pier_{i}", new Vector3(pier, height, thick), new Vector3(x + pier * 0.5f, 0, 0), mat, -1f, false);
                x += pier;
                if (i == slots) break;
                float cx = x + slotW * 0.5f;
                Block(g, $"Sill_{i}", new Vector3(slotW, sill, thick), new Vector3(cx, 0, 0), mat, -1f, false);
                Block(g, $"Head_{i}", new Vector3(slotW, height - sill - slotH, thick), new Vector3(cx, sill + slotH, 0), mat, -1f, false);
                x += slotW;
            }
        }

        static void Beam(Transform parent, Vector3 from, Vector3 to, float thickness)
        {
            Vector3 dir = to - from;
            var piv = Group($"SteelBeam_{uid++}", parent);
            piv.SetPositionAndRotation(from, Quaternion.LookRotation(dir.normalized, Vector3.up));
            Block(piv, "Beam", new Vector3(thickness, thickness, dir.magnitude), new Vector3(0, -thickness * 0.5f, dir.magnitude * 0.5f), mSteel, 0.05f, false);
        }

        // =====================================================================
        // CLOUDS: cloud sea, under layer, mid wisps, high overcast ceiling, billboard cloud masses
        // =====================================================================
        static void BuildClouds()
        {
            var plane = CachedMesh("CloudPlane_9000", () => VanthMeshes.Quad("CloudPlane_9000", 9000, 9000, false));
            CloudPlane("CloudSea", plane, mCloudSea, new Vector3(0, 0, 650));
            CloudPlane("CloudSea_Under", plane, mCloudUnder, new Vector3(0, -40, 650));
            CloudPlane("CloudWisps_Mid", plane, mCloudMid, new Vector3(0, 105, 650));
            CloudPlane("Overcast_Ceiling", plane, mCloudHigh, new Vector3(0, 560, 650));

            var quad = CachedMesh("CloudPuff_Quad", () => VanthMeshes.Quad("CloudPuff_Quad", 1, 1, true));
            var masses = Group("CloudMasses", tClouds);
            int placed = 0, tries = 0;
            // Near masses: around and below the route, never on it.
            while (placed < 34 && tries < 4000)
            {
                tries++;
                Vector3 anchor = route[rnd.Next(route.Count)];
                float ang = R(0, Mathf.PI * 2), dist = R(90, 420), radius = R(40, 130);
                var c = anchor + new Vector3(Mathf.Cos(ang) * dist, R(-150, 40), Mathf.Sin(ang) * dist);
                if (c.y < 30f || !FarFromRoute(c, 70f + radius * 0.6f)) continue;
                CloudMass(masses, quad, c, radius, placed++);
            }
            // Far masses: enormous, eerie banks toward the horizon.
            int far = 0; tries = 0;
            while (far < 26 && tries < 4000)
            {
                tries++;
                float ang = R(0, Mathf.PI * 2), rad = R(800, 2300);
                var c = new Vector3(Mathf.Cos(ang) * rad, R(40, 380), 650 + Mathf.Sin(ang) * rad);
                if (!FarFromRoute(c, 400f)) continue;
                CloudMass(masses, quad, c, R(220, 520), 100 + far++);
            }
        }

        static void CloudMass(Transform parent, Mesh quad, Vector3 centre, float radius, int index)
        {
            var g = Group($"CloudMass_{index:000}", parent);
            g.position = centre;
            int puffs = 6 + rnd.Next(5);
            for (int i = 0; i < puffs; i++)
            {
                float size = radius * R(0.7f, 1.4f);
                var go = new GameObject($"Puff_{i}");
                go.transform.SetParent(g, false);
                go.transform.localPosition = new Vector3(R(-radius, radius) * 0.6f, R(-radius, radius) * 0.18f, R(-radius, radius) * 0.6f);
                go.transform.localScale = new Vector3(size, size * R(0.38f, 0.55f), 1f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mCloudPuff;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var bb = go.AddComponent<CloudBillboard>();
                bb.drift = new Vector3(R(0.3f, 0.9f), 0, R(0.05f, 0.3f));
            }
        }

        static void CloudPlane(string name, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(tClouds, false);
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
            var sunGo = new GameObject("Sun (low, through overcast)");
            sunGo.transform.SetParent(lights, false);
            sunGo.transform.rotation = Quaternion.Euler(22f, 120f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.96f, 0.94f, 0.9f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            RenderSettings.sun = sun;

            RenderSettings.skybox = mSky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.54f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.48f, 0.51f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.4f, 0.43f); // light bounced up from the cloud sea
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00085f;
            RenderSettings.fogColor = new Color(0.6f, 0.63f, 0.67f);

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = 300f;
                EditorUtility.SetDirty(urp);
            }

            string profPath = $"{Root}/VANTH_Suspended_Post.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath) != null) AssetDatabase.DeleteAsset(profPath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profPath);
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.25f); bloom.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.22f); vig.smoothness.Override(0.45f);
            var ca = profile.Add<ColorAdjustments>(true); ca.saturation.Override(-18f); ca.contrast.Override(10f); ca.colorFilter.Override(new Color(0.97f, 0.98f, 1f));
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.18f); grain.response.Override(0.8f);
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
        static void BuildPlayerAndSystems(MovementSettings settings)
        {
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
            mgr.fallHeight = 100f;
            mgr.fallDepthBelowCheckpoint = 75f;
            BuildRelaySystems(systems, player, mgr);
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
            cam.farClipPlane = 6000f;
            cam.fieldOfView = 74f;
            cam.allowHDR = true;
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
            look.baseFov = 74f;
            look.maxSpeedFovBoost = 14f;
            look.fovBoostStartSpeed = 13f;
            look.fovBoostFullSpeed = 40f;
            look.slideRollDegrees = 2.5f;

            var hud = root.AddComponent<MovementDebugHUD>();
            hud.movement = movement;
            hud.input = input;
            hud.visible = false; // F1 shows the tuning overlay
            AddEmberLight(pivot);

            BuildSpeedDust(camGo.transform);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/VANTH_Player.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Faint airborne dust around the camera, stretched by camera velocity: speed streaks at high speed.</summary>
        static void BuildSpeedDust(Transform cam)
        {
            var go = new GameObject("SpeedDust");
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(0, 0, 14f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startLifetime = 3.5f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = new Color(0.86f, 0.88f, 0.92f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;
            var em = ps.emission;
            em.rateOverTime = 200f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(50f, 24f, 60f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.cameraVelocityScale = 0.045f;
            r.velocityScale = 0f;
            r.lengthScale = 1f;
            r.sharedMaterial = mDust;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // =====================================================================
        // CHECKPOINTS
        // =====================================================================
        static GameObject BuildCheckpointPrefab()
        {
            var root = new GameObject("Checkpoint");
            var cp = root.AddComponent<Checkpoint>();
            var renderers = new List<Renderer>();
            float w = 5f, h = 4.2f, t = 0.09f;
            renderers.Add(GlowBar(root.transform, "PostL", new Vector3(t, h, t), new Vector3(-w / 2, 0, 0)));
            renderers.Add(GlowBar(root.transform, "PostR", new Vector3(t, h, t), new Vector3(w / 2, 0, 0)));
            renderers.Add(GlowBar(root.transform, "Lintel", new Vector3(w + t, t, t), new Vector3(0, h, 0)));
            renderers.Add(GlowBar(root.transform, "Base", new Vector3(w + t, t * 0.6f, t), new Vector3(0, 0.02f, 0)));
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
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Checkpoint.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Renderer GlowBar(Transform parent, string name, Vector3 size, Vector3 bottomCentre)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = bottomCentre;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, 0f);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mGlow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return mr;
        }

        static void AddCheckpoint(int index, Vector3 pos, float yaw, Vector3 volume, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(checkpointPrefab, tCheckpoints);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var cp = go.GetComponent<Checkpoint>();
            cp.index = index;
            cp.volumeSize = volume;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cp);
            checkpoints.Add(cp);
            route.Add(pos);
        }

        // =====================================================================
        // PRIMITIVES
        // =====================================================================
        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static float AutoBevel(Vector3 s) => Mathf.Clamp(Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.08f, 0.06f, 1.2f);

        static Mesh BoxMesh(Vector3 size, float bevel)
        {
            size = new Vector3(Rd(size.x), Rd(size.y), Rd(size.z));
            bevel = Rd(bevel);
            string key = $"Box_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}_b{bevel:0.##}".Replace(',', '.');
            return CachedMesh(key, () => VanthMeshes.BevelBox(key, size.x, size.y, size.z, bevel));
        }

        static float Rd(float v) => Mathf.Round(v * 100f) / 100f;

        /// <summary>Chamfered block, pivot at bottom centre (local to parent). bevel &lt; 0 = automatic.</summary>
        static GameObject Block(Transform parent, string name, Vector3 size, Vector3 bottomCentre, Material mat,
            float bevel = -1f, bool collider = true, Vector3 euler = default, bool far = false)
        {
            if (bevel < 0f) bevel = AutoBevel(size);
            var mesh = BoxMesh(size, bevel);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = bottomCentre;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (far)
            {
                mr.shadowCastingMode = ShadowCastingMode.Off; // far beyond shadow distance
                mr.receiveShadows = false;
            }
            if (collider)
            {
                // Convex = a SOLID volume (a chamfered box is convex, so the hull is exact).
                // Concave mesh colliders are hollow shells: a capsule that ever gets inside one
                // is invisible to sweeps and overlap tests and falls straight through.
                var mc = go.AddComponent<MeshCollider>();
                mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning
                                  | MeshColliderCookingOptions.WeldColocatedVertices;
                mc.sharedMesh = mesh;
                mc.convex = true;
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        /// <summary>Walkable slab with its TOP centred at topCentre.</summary>
        static GameObject Floor(Transform parent, string name, Vector3 topCentre, float w, float d, float thick, Material mat, float bevel)
        {
            return Block(parent, name, new Vector3(w, thick, d), topCentre - Vector3.up * thick, mat, bevel);
        }

        /// <summary>Slab whose top surface starts at topStart and runs 'horizontalLength' forward, pitched down by pitchDeg (negative = up).</summary>
        static Transform SlopedSlab(Transform parent, string name, Vector3 topStart, float yaw, float horizontalLength, float w, float thick, float pitchDeg, Material mat)
        {
            var pivot = Group(name, parent);
            pivot.SetPositionAndRotation(topStart, Quaternion.Euler(pitchDeg, yaw, 0f));
            float len = horizontalLength / Mathf.Cos(pitchDeg * Mathf.Deg2Rad);
            Block(pivot, "Slab", new Vector3(w, thick, len), new Vector3(0, -thick, len * 0.5f), mat, 0f);
            return pivot;
        }

        /// <summary>Thin pale light strip lying on a surface (no collider). Local to parent; bottomCentre is on the surface.</summary>
        static void GlowStrip(Transform parent, string name, Vector3 size, Vector3 bottomCentre)
        {
            var go = Block(parent, name, size, bottomCentre, mGlow, 0f, false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static Vector3[] SurfRidge(Transform parent, string name, float sideAngle, float height, Vector3[] apexPath)
        {
            var smooth = VanthMeshes.SmoothPath(apexPath, 24); // ~2 m segments: small joint angles, no velocity-eating creases on curves
            Vector3 origin = smooth[0] - Vector3.up * height;
            var local = smooth.Select(p => p - Vector3.up * height - origin).ToArray();
            var mesh = CachedMesh(name, () => VanthMeshes.Sweep(name, local, VanthMeshes.RidgeSection(sideAngle, height)));
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mSurf;
            // Riding surface: the exact (concave) swept mesh, so the ride is smooth along the whole curve.
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            // Designated surf surface: lighter gravity, surf boost, sticky contact (see SurfSurface).
            var surf = go.AddComponent<SurfSurface>();
            surf.gravityScale = 0.5f;
            surf.acceleration = 5f;
            surf.boostMaxSpeed = 32f;
            surf.adhesion = 18f;
            // Solid backstop: convex prisms 0.5 m inside the surface, every ~6 m. The rider never touches
            // them; they only guarantee that a capsule can't end up inside the hollow fin and drop through.
            float inset = 0.5f, slope = sideAngle * Mathf.Deg2Rad;
            float apexY = height - inset / Mathf.Cos(slope), baseY = inset;
            float halfW = (apexY - baseY) / Mathf.Tan(slope);
            var coreSection = new[] { new Vector2(-halfW, baseY), new Vector2(halfW, baseY), new Vector2(0f, apexY) };
            for (int i = 0, k = 0; i < local.Length - 1; i += 3, k++)
            {
                int end = Mathf.Min(i + 3, local.Length - 1);
                var sub = new Vector3[end - i + 1];
                for (int j = i; j <= end; j++) sub[j - i] = local[j];
                string coreName = $"{name}_Core_{k}";
                var coreMesh = CachedMesh(coreName, () => VanthMeshes.Sweep(coreName, sub, coreSection));
                var cgo = new GameObject(coreName);
                cgo.transform.SetParent(go.transform, false);
                var cmc = cgo.AddComponent<MeshCollider>();
                cmc.sharedMesh = coreMesh;
                cmc.convex = true;
                GameObjectUtility.SetStaticEditorFlags(cgo, StaticEditorFlags.BatchingStatic);
            }
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            // Underside keel beams make the fin read as a floating structure, not a floating triangle.
            for (int i = 0; i < smooth.Length - 1; i += 18)
            {
                Vector3 a = smooth[i] - Vector3.up * (height + 0.5f);
                Block(parent, $"{name}_Keel_{i}", new Vector3(2.2f, 7, 2.2f), a - Vector3.up * 7f, mDark, -1f, false);
            }
            foreach (var p in smooth) route.Add(p);
            return smooth;
        }

        static void AddFloat(GameObject go, float amp, float period, float spin, float phase)
        {
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            foreach (Transform c in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
            var f = go.AddComponent<SlowFloat>();
            f.bobAmplitude = amp;
            f.bobPeriod = period;
            f.spinDegreesPerSecond = spin;
            f.phase = phase;
        }

        static void RouteLine(Vector3 a, Vector3 b)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 15f));
            for (int i = 0; i <= n; i++) route.Add(Vector3.Lerp(a, b, i / (float)n));
        }

        static bool FarFromRoute(Vector3 p, float minDist)
        {
            float sq = minDist * minDist;
            foreach (var r in route) if ((r - p).sqrMagnitude < sq) return false;
            return true;
        }

        static Mesh CachedMesh(string key, Func<Mesh> build)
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

        // =====================================================================
        // MATERIALS
        // =====================================================================
        static void CreateMaterials()
        {
            VanthTextures.Concrete("VANTH_BoardFormed", 1024, new VanthTextures.ConcreteParams
            {
                baseColor = new Color(0.6f, 0.6f, 0.59f), blotch = 0.28f, grain = 0.22f, streaks = 0.16f, seams = 0.12f, tieHoles = 0.25f, stains = 0.1f, seed = 11
            }, out var texA, out var nA);
            VanthTextures.Concrete("VANTH_Weathered", 1024, new VanthTextures.ConcreteParams
            {
                baseColor = new Color(0.5f, 0.5f, 0.5f), blotch = 0.42f, grain = 0.25f, streaks = 0.32f, seams = 0.05f, tieHoles = 0f, stains = 0.24f, seed = 47
            }, out var texB, out var nB);
            VanthTextures.Concrete("VANTH_Smooth", 512, new VanthTextures.ConcreteParams
            {
                baseColor = new Color(0.64f, 0.64f, 0.64f), blotch = 0.18f, grain = 0.12f, streaks = 0.06f, seams = 0.03f, tieHoles = 0f, stains = 0.04f, seed = 83
            }, out var texC, out var nC);
            VanthTextures.Metal("VANTH_Steel", 512, 5, out var texM, out var nM);
            var cloudTex = VanthTextures.CloudSheet("VANTH_CloudSheet", 512, 3);
            var puffTex = VanthTextures.CloudPuff("VANTH_CloudPuff", 256, 9);
            var moteTex = VanthTextures.CloudPuff("VANTH_Mote", 32, 4);

            var lit = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.defaultShader : null;
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            mFloor = Lit("V_Concrete_Floor", lit, texA, nA, new Color(0.95f, 0.95f, 0.94f), 0.14f, 0.14f, 0.5f);
            mWall = Lit("V_Concrete_Wall", lit, texA, nA, new Color(0.84f, 0.85f, 0.86f), 0.1f, 0.1f, 0.45f);
            mDark = Lit("V_Concrete_Dark", lit, texB, nB, new Color(0.6f, 0.62f, 0.65f), 0.07f, 0.08f, 0.35f);
            mWarm = Lit("V_Concrete_Warm", lit, texB, nB, new Color(0.86f, 0.845f, 0.82f), 0.09f, 0.1f, 0.35f);
            mSurf = Lit("V_Concrete_SurfFin", lit, texC, nC, new Color(1.05f, 1.06f, 1.08f), 0.2f, 0.28f, 0.6f);
            mRecess = Lit("V_Recess", lit, texB, nB, new Color(0.16f, 0.17f, 0.18f), 0.2f, 0.05f, 0.3f);
            mCitadel = Lit("V_Concrete_Citadel", lit, texB, nB, new Color(0.3f, 0.31f, 0.33f), 0.07f, 0.08f, 0.35f);
            mSteel = Lit("V_Steel", lit, texM, nM, Color.white, 0.5f, 0.35f, 1f);
            if (mSteel.HasProperty("_Metallic")) mSteel.SetFloat("_Metallic", 0.6f);

            mGlow = LoadOrCreateMaterial($"{MatDir}/V_CheckpointGlow.mat", Shader.Find("Universal Render Pipeline/Unlit"));
            SetC(mGlow, "_BaseColor", new Color(0.78f, 0.82f, 0.88f));
            mGlow.enableInstancing = true;

            var cloudShader = AssetDatabase.LoadAssetAtPath<Shader>(CloudShaderPath);
            mCloudSea = Cloud("V_Cloud_Sea", cloudShader, cloudTex, 18f, 0.3f, 0.42f, 1f, new Color(0.82f, 0.84f, 0.87f), new Color(0.46f, 0.5f, 0.56f), true, 60f);
            mCloudUnder = Cloud("V_Cloud_Under", cloudShader, cloudTex, 10f, 0.1f, 0.4f, 1f, new Color(0.58f, 0.62f, 0.67f), new Color(0.38f, 0.42f, 0.48f), true, 60f);
            mCloudMid = Cloud("V_Cloud_MidWisps", cloudShader, cloudTex, 26f, 0.56f, 0.3f, 0.6f, new Color(0.86f, 0.88f, 0.91f), new Color(0.6f, 0.64f, 0.7f), true, 45f);
            mCloudHigh = Cloud("V_Cloud_Overcast", cloudShader, cloudTex, 9f, 0.38f, 0.45f, 0.85f, new Color(0.7f, 0.72f, 0.76f), new Color(0.34f, 0.37f, 0.42f), true, 60f);
            mCloudPuff = Cloud("V_Cloud_Mass", cloudShader, puffTex, 1f, 0.02f, 0.85f, 0.8f, new Color(0.84f, 0.86f, 0.89f), new Color(0.76f, 0.79f, 0.83f), false, 45f);

            mDust = LoadOrCreateMaterial($"{MatDir}/V_SpeedDust.mat", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mDust.SetTexture("_BaseMap", moteTex);
            SetC(mDust, "_BaseColor", new Color(1f, 1f, 1f, 0.6f));
            SetF(mDust, "_Surface", 1f);
            SetF(mDust, "_Blend", 0f);
            mDust.SetOverrideTag("RenderType", "Transparent");
            mDust.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mDust.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mDust.SetInt("_ZWrite", 0);
            mDust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mDust.renderQueue = (int)RenderQueue.Transparent;

            mSky = LoadOrCreateMaterial($"{MatDir}/V_Sky_Overcast.mat", AssetDatabase.LoadAssetAtPath<Shader>(SkyShaderPath));
            CreateRelayMaterials(lit);
            AssetDatabase.SaveAssets();
        }

        static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            if (shader == null) throw new Exception($"Shader missing for {path}");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader) m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Shader shader, Texture2D albedo, Texture2D normal, Color tint, float tiling, float smoothness, float bump)
        {
            var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat", shader);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            SetC(m, "_BaseColor", tint);
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", Vector2.one * tiling);
                SetF(m, "_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            SetF(m, "_Smoothness", smoothness);
            SetF(m, "_Metallic", 0f);
            m.enableInstancing = true;
            return m;
        }

        static Material Cloud(string name, Shader shader, Texture2D tex, float tiling, float coverage, float softness, float opacity, Color lit, Color shadow, bool scroll, float cameraFade)
        {
            var m = LoadOrCreateMaterial($"{MatDir}/{name}.mat", shader);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", Vector2.one * tiling);
            SetF(m, "_Coverage", coverage);
            SetF(m, "_Softness", softness);
            SetF(m, "_Opacity", opacity);
            SetC(m, "_Color", lit);
            SetC(m, "_ShadowColor", shadow);
            SetF(m, "_CameraFade", cameraFade);
            if (!scroll)
            {
                m.SetVector("_Scroll1", Vector4.zero);
                m.SetVector("_Scroll2", Vector4.zero);
                SetF(m, "_Scale2", 1f);
            }
            m.renderQueue = (int)RenderQueue.Transparent;
            m.enableInstancing = true;
            return m;
        }

        static void SetF(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        static void SetC(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }

        static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_');
        }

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
