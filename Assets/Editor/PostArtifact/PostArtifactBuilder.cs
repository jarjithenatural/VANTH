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
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds CITADEL, STAGE III in PLAIN BLOCKS (Assets/Scenes/Citadel/Citadel_Stage_03.unity). Writes only its own scene,
    /// its own materials (Assets/PostArtifact/Materials) and one added line in the build scene list.
    ///
    ///   opening hall   z -8..70    the Threshold hallway's steps in reverse, 2.2 x 2.9 m up to 8 x 14 m
    ///   pier hall      z 70..115   24 m wide: weave between leaning piers, slide under a fallen beam
    ///   canyon         z 115..157  3.5 m wide, 16 m high, two sharp turns
    ///   broken floor   z 157..195  a 4.5 m jump over black water
    ///   long hall      x 26..100   lights go out behind you; it runs along the wall
    ///   switchback     x 100..55   back the other way; it comes through the opening in the wall
    ///   last run       z 210..270  the first pipes and tubes, and the mechanical door
    ///   MEMORY STATION z 270..295  doors 378 379 380 381 382 (blocks; rebuilt in a later phase)
    ///   ROOM 380       z 296..322  behind the only door that opens
    /// </summary>
    public static class PostArtifactBuilder
    {
        const string Root = "Assets/PostArtifact", MatDir = Root + "/Materials";
        const float X = 58f;   // the centre line of the last run and the Memory Station
        const float Shift = 48f;   // the station was laid out with its door at z 222; it stands at z 270

        static Material floor, wall, ceil, block, metal, teal, white, black, lamp, slit, water;
        static Texture2D cookie;
        static readonly List<Light> hallSlits = new List<Light>();
        static Transform world;

        /// <summary>
        /// For playing it again. Puts the save back in the hallway behind the open gate, just before the Stalker appears, and
        /// starts Play Mode there. Fragments, checkpoint and everything else stay; without the seven fragments it starts in the chase itself.
        /// </summary>
        [MenuItem("VANTH/Citadel/Play the chase from the start")]
        public static void PlayFromStart()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(BackToHallway() ? Vanth.Threshold.ThresholdSave.ScenePath : PostArtifactSave.ScenePath);
            EditorApplication.isPlaying = true;
        }

        /// <summary>The save as it was in the hallway: gate open, steel door not yet crossed, chase not begun. False if the gate was never opened.</summary>
        public static bool BackToHallway()
        {
            PostArtifactSave.Clear();
            var f = Vanth.Threshold.ThresholdSave.Flags;
            if ((f & Vanth.Threshold.ThresholdSave.Flag.EscapeOpen) == 0) return false;
            f &= ~(Vanth.Threshold.ThresholdSave.Flag.DoorCrossed | Vanth.Threshold.ThresholdSave.Flag.InRoom380);
            PlayerPrefs.SetInt("VANTH.Threshold.Flags", (int)f); PlayerPrefs.SetInt("VANTH.Threshold.Checkpoint", 7);   // TCP7_WayOut
            PlayerPrefs.Save();
            return true;
        }

        [MenuItem("VANTH/Citadel/Build Stage 03 - Chase and Memory Section (blocks)")]
        public static void Menu() => Debug.Log(Build());

        public static string Build()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != PostArtifactSave.ScenePath)
                    return $"[stage 3] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Nothing was touched.";
            string previous = EditorSceneManager.GetActiveScene().path;
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
            floor = Mat("PA_Block_Floor", new Color(0.30f, 0.31f, 0.295f)); wall = Mat("PA_Block_Wall", new Color(0.42f, 0.435f, 0.415f));
            ceil = Mat("PA_Block_Ceiling", new Color(0.25f, 0.26f, 0.27f)); block = Mat("PA_Block_Obstacle", new Color(0.50f, 0.50f, 0.47f));
            metal = Mat("PA_Block_Metal", new Color(0.28f, 0.33f, 0.37f)); teal = Mat("PA_Block_Door", new Color(0.16f, 0.40f, 0.40f));
            white = Mat("PA_Block_White", new Color(0.82f, 0.82f, 0.79f)); black = Mat("PA_Block_Number", new Color(0.02f, 0.02f, 0.02f));
            lamp = Mat("PA_Block_Lamp", Color.white); lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor", new Color(3f, 3.1f, 3.2f));

            slit = Mat("PA_Block_Slit", Color.white); slit.EnableKeyword("_EMISSION"); slit.SetColor("_EmissionColor", new Color(9f, 10.4f, 10f)); slit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            cookie = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Threshold/Textures/Thr_SlitCookie.png");   // the Threshold's own slit of light, by reference
            water = Mat("PA_Block_Water", new Color(0.012f, 0.016f, 0.016f)); water.SetFloat("_Smoothness", 0.96f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // the Threshold's own air and grade (its values; its post profile by reference)
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.2f, 0.225f, 0.215f); RenderSettings.ambientEquatorColor = new Color(0.15f, 0.168f, 0.16f); RenderSettings.ambientGroundColor = new Color(0.085f, 0.094f, 0.088f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0105f; RenderSettings.fogColor = new Color(0.1f, 0.115f, 0.11f);
            var post = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Threshold/VANTH_Threshold_Post.asset");
            if (post) { var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = post; }
            string body = ChaserPrefab();

            world = new GameObject("Stage03").transform;
            var burst = Route();
            var memoryDoor = Facility(out var doors, out var memory);
            Room380();
            foreach (var part in new[] { "MemorySection", "Room380" }) world.Find(part).position += Vector3.forward * Shift;
            memory.center += Vector3.forward * Shift;
            Systems(burst, memoryDoor, doors, memory, Checkpoints());

            EditorSceneManager.SaveScene(scene, PostArtifactSave.ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == PostArtifactSave.ScenePath))
            {
                int at = list.FindIndex(s => s.path == Vanth.Threshold.ThresholdSave.ScenePath);
                list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(PostArtifactSave.ScenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
            AssetDatabase.SaveAssets();
            string z = VanthEnvironmentArt.Deflicker(false);
            if (!string.IsNullOrEmpty(previous) && previous != PostArtifactSave.ScenePath) EditorSceneManager.OpenScene(previous);
            return "[stage 3] built " + PostArtifactSave.ScenePath + ", " + body + "\n" + z;
        }

        // ------------------------------------------------------------------ helpers
        static Material Mat(string name, Color c)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.25f); EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Group(string name) { var g = new GameObject(name).transform; g.SetParent(world, false); return g; }

        static GameObject Box(Transform g, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool isStatic = true)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name; b.transform.SetParent(g, false);
            b.transform.position = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            b.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            b.GetComponent<Renderer>().sharedMaterial = m; b.isStatic = isStatic;
            return b;
        }

        /// <summary>A lit edge along the bottom of a pipe bank: from a distance it says "under here".</summary>
        static void Lip(Transform g, float x0, float x1, float z0, float z1) => Object.DestroyImmediate(Box(g, "Lip", x0, x1, 1.22f, 1.34f, z0, z1, lamp).GetComponent<Collider>());

        static void Lamp(Transform g, float x, float y, float z, bool alongZ, float intensity, float range)
        {
            float a = alongZ ? 0.08f : 0.8f, b = alongZ ? 0.8f : 0.08f;
            var box = Box(g, "Lamp", x - a, x + a, y - 0.08f, y - 0.02f, z - b, z + b, lamp);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(g, false); l.transform.position = new Vector3(x, y - 0.5f, z);
            l.type = LightType.Point; l.color = new Color(0.86f, 0.94f, 1f); l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ the chase
        static float A(ChaseLine l, float x, float z, float from = 0f) => l.Nearest(new Vector3(x, 0f, z), from, from + 200f);

        /// <summary>A narrow slit of light across a ceiling: the strip, and the light that falls from it.</summary>
        static Light Slit(Transform g, float x, float y, float z, bool alongZ, float length, float intensity, float angle = 75f)
        {
            float a = alongZ ? 0.2f : length / 2f, b = alongZ ? length / 2f : 0.2f;
            var strip = Box(g, "Slit", x - a, x + a, y - 0.06f, y - 0.01f, z - b, z + b, slit); Object.DestroyImmediate(strip.GetComponent<Collider>());
            var l = new GameObject("SlitLight").AddComponent<Light>();
            l.transform.SetParent(g, false); l.transform.position = new Vector3(x, y - 0.3f, z); l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.Cross(alongZ ? Vector3.forward : Vector3.right, Vector3.up));
            l.type = LightType.Spot; l.cookie = cookie; l.spotAngle = angle; l.innerSpotAngle = angle * 0.35f; l.range = y * 1.7f; l.intensity = intensity * y * y / 1.6f;
            l.color = new Color(0.8f, 0.9f, 0.88f); l.shadows = LightShadows.None;
            return l;
        }

        static GameObject Lean(GameObject b, float degrees, bool aboutZ = true) { b.transform.rotation = aboutZ ? Quaternion.Euler(0f, 0f, degrees) : Quaternion.Euler(degrees, 0f, 0f); return b; }

        static Transform Route()
        {
            // ---- the passage behind the steel door (2.2 x 2.9 m)
            var g = Group("1_OpeningHall");
            Box(g, "PassageFloor", -1.1f, 1.1f, -1f, 0f, -8f, 10f, floor); Box(g, "PassageCeil", -2.1f, 2.1f, 2.9f, 4.9f, -8f, 10f, ceil);
            Box(g, "PassageW", -2.1f, -1.1f, -1f, 2.9f, -8f, 10f, wall); Box(g, "PassageE", 1.1f, 2.1f, -1f, 2.9f, -8f, 10f, wall);
            Box(g, "PassageEnd", -2.1f, 2.1f, -1f, 4.9f, -9f, -8f, wall);
            Lamp(g, 0f, 2.9f, 6f, true, 3f, 7f);
            var hinge = new GameObject("BurstDoor").transform; hinge.SetParent(g, false);
            Box(hinge, "Leaf", -1.08f, 1.08f, 0.01f, 2.88f, -0.05f, 0.05f, teal, false);

            // ---- the hallway's own steps the other way round: 2.8 x 4.4 up to 8 x 14
            float[] zs = { 10f, 20f, 30f, 40f, 52f, 70f }, ws = { 2.8f, 3.8f, 5f, 6.4f, 8f }, hs = { 4.4f, 6.2f, 8.5f, 11f, 14f, 15.5f };
            for (int i = 0; i < 5; i++)
            {
                float w = ws[i] / 2f, h = hs[i], z0 = zs[i], z1 = zs[i + 1];
                Box(g, "Floor" + i, -w, w, -1f, 0f, z0, z1, floor);
                Box(g, "W" + i, -w - 1f, -w, -1f, h, z0, z1, wall); Box(g, "E" + i, w, w + 1f, -1f, h, z0, z1, wall);
                Box(g, "Ceil" + i, -w - 1f, w + 1f, h, hs[i + 1] + 0.4f, z0, z1, ceil);
                Slit(g, 0f, h, (z0 + z1) / 2f, false, ws[i] - 0.4f, 1.5f);
            }
            Slit(g, 0f, 14f, 66f, false, 7f, 1.5f);
            Box(g, "FallenSlab", -3.2f, 3.2f, 0f, 0.75f, 45.6f, 46.4f, block);
            Lean(Box(g, "BrokenPier", -4.4f, -0.6f, -0.4f, 9f, 60f, 62.2f, block), -4f);

            // ---- pier hall: 24 m wide, 18 m high
            g = Group("2_PierHall");
            Box(g, "Floor", -12f, 12f, -1f, 0f, 70f, 115f, floor); Box(g, "Ceil", -13f, 13f, 18f, 19f, 69f, 116f, ceil);
            Box(g, "W", -13f, -12f, -1f, 18f, 69f, 116f, wall); Box(g, "E", 12f, 13f, -1f, 18f, 69f, 116f, wall);
            Box(g, "SW", -12f, -5f, -1f, 18f, 69f, 70f, wall); Box(g, "SE", 5f, 12f, -1f, 18f, 69f, 70f, wall); Box(g, "STop", -5f, 5f, 15.9f, 18f, 69f, 70f, wall);
            Box(g, "NW", -12f, 5.25f, -1f, 18f, 115f, 116f, wall); Box(g, "NE", 10.75f, 12f, -1f, 18f, 115f, 116f, wall); Box(g, "NTop", 5.25f, 10.75f, 17f, 18f, 115f, 116f, wall);
            Lean(Box(g, "Pier1", -6f, 2.6f, -0.6f, 18.4f, 78f, 81f, block), 3f);
            Lean(Box(g, "Pier2", 1.6f, 12.4f, -0.6f, 18.4f, 88f, 91f, block), -3f);
            Lean(Box(g, "Pier3", -10.2f, -7.8f, -0.6f, 18.4f, 92f, 94.4f, block), 5f);
            Lean(Box(g, "Pier4", -5.5f, -1.2f, -0.6f, 18.4f, 107f, 110f, block), -5f, false);
            Box(g, "FallenBeam", -12f, 12f, 1.22f, 2.5f, 98.9f, 101.1f, block);
            Box(g, "BeamRestW", -12f, -6f, 0f, 1.22f, 98.4f, 101.6f, block); Box(g, "BeamRestE", 6f, 12f, 0f, 1.22f, 98.4f, 101.6f, block);
            Lip(g, -6f, 6f, 98.84f, 98.9f);
            Slit(g, 7f, 18f, 77f, true, 9f, 2.2f, 60f); Slit(g, -3f, 18f, 87f, false, 8f, 2.2f, 60f); Slit(g, 0f, 18f, 97f, false, 10f, 1.8f, 60f); Slit(g, 7.5f, 18f, 110f, true, 8f, 2.2f, 60f);

            // ---- canyon: 3.5 m wide, 16 m high, two turns
            g = Group("3_Canyon");
            Box(g, "Floor1", 6.25f, 9.75f, -1f, 0f, 115f, 137f, floor); Box(g, "Floor2", 9.75f, 28.25f, -1f, 0f, 133.5f, 137f, floor); Box(g, "Floor3", 28.25f, 31.75f, -1f, 0f, 133.5f, 157f, floor);
            Box(g, "W1", 5.25f, 6.25f, -1f, 16f, 116f, 138f, wall); Box(g, "E1", 9.75f, 10.75f, -1f, 16f, 116f, 133.5f, wall);
            Box(g, "W1a", 5.25f, 6.25f, -1f, 17f, 115f, 116f, wall); Box(g, "E1a", 9.75f, 10.75f, -1f, 17f, 115f, 116f, wall);
            Box(g, "S2", 10.75f, 32.75f, -1f, 16f, 132.5f, 133.5f, wall); Box(g, "N2", 6.25f, 28.25f, -1f, 16f, 137f, 138f, wall);
            Box(g, "E3", 31.75f, 32.75f, -1f, 16f, 133.5f, 156f, wall); Box(g, "W3", 27.25f, 28.25f, -1f, 16f, 138f, 156f, wall);
            Box(g, "Ceil1", 5.25f, 10.75f, 16f, 17f, 116f, 138f, ceil); Box(g, "Ceil1a", 6.25f, 9.75f, 16f, 17f, 115f, 116f, ceil);
            Box(g, "Ceil2", 10.75f, 32.75f, 16f, 17f, 132.5f, 138f, ceil); Box(g, "Ceil3", 27.25f, 32.75f, 16f, 17f, 138f, 156f, ceil);
            foreach (float z in new[] { 121f, 134.5f }) Slit(g, 8f, 16f, z, true, 5f, 2f, 48f);
            Slit(g, 19f, 16f, 135.25f, false, 6f, 2f, 48f); Slit(g, 30f, 16f, 136f, true, 4f, 2f, 48f); Slit(g, 30f, 16f, 149f, true, 7f, 2f, 48f);

            // ---- the broken floor over black water (a fall sends you back)
            g = Group("4_BrokenFloor");
            Box(g, "FloorA", 26f, 34f, -12f, 0f, 157f, 174f, floor); Box(g, "FloorB", 26f, 34f, -12f, 0f, 178.5f, 195f, floor);
            Box(g, "W", 25f, 26f, -12f, 16f, 157f, 203f, wall); Box(g, "E", 34f, 35f, -12f, 16f, 157f, 194f, wall);
            Box(g, "SW", 25f, 28.25f, -12f, 16f, 156f, 157f, wall); Box(g, "SE", 31.75f, 35f, -12f, 16f, 156f, 157f, wall); Box(g, "Sill", 28.25f, 31.75f, -12f, -1f, 156f, 157f, wall);
            Box(g, "Ceil", 25f, 35f, 16f, 17f, 156f, 195f, ceil);
            var w1 = Box(g, "Water", 26f, 34f, -4.4f, -4f, 174f, 178.5f, water); Object.DestroyImmediate(w1.GetComponent<Collider>());
            Slit(g, 30f, 16f, 165f, false, 7f, 1.9f); Slit(g, 30f, 16f, 180.5f, false, 7f, 2.4f); Slit(g, 30f, 16f, 191f, false, 7f, 1.9f);

            // ---- the long hall; its lights go out behind you
            g = Group("5_LongHall");
            Box(g, "Floor", 26f, 100f, -1f, 0f, 195f, 203f, floor);
            Box(g, "S", 35f, 100f, -1f, 14f, 194f, 195f, wall); Box(g, "SCorner", 34f, 35f, -1f, 14f, 194f, 195f, wall);
            Box(g, "N1", 25f, 86.5f, -1f, 14f, 203f, 204.6f, wall); Box(g, "N2", 89.5f, 94f, -1f, 14f, 203f, 204.6f, wall);
            Box(g, "NSill", 86.5f, 89.5f, -1f, 3f, 203f, 204.6f, wall); Box(g, "NOver", 86.5f, 89.5f, 6.6f, 14f, 203f, 204.6f, wall); Box(g, "NTurn", 94f, 100f, 7f, 14f, 203f, 204.6f, wall);
            Box(g, "E", 100f, 101f, -1f, 14f, 194f, 211f, wall);
            Box(g, "Ceil", 26f, 101f, 14f, 16.5f, 195f, 204.6f, ceil); Box(g, "CeilS", 35f, 101f, 14f, 15f, 194f, 195f, ceil);
            foreach (float x in new[] { 40f, 52f, 64f, 76f, 88f }) Box(g, "Pier", x - 0.8f, x + 0.8f, 0f, 14f, 195f, 195.9f, block);
            Box(g, "FallenSlab", 43.6f, 44.4f, 0f, 0.75f, 195f, 203f, block);
            hallSlits.Clear();
            foreach (float x in new[] { 35f, 46f, 57f, 68f, 79f }) hallSlits.Add(Slit(g, x, 14f, 199f, true, 7f, 1.7f, 66f));
            Slit(g, 97f, 14f, 201f, true, 7f, 2.6f, 60f);

            // ---- back the other way, beside the wall with the opening
            g = Group("6_Switchback");
            Box(g, "TurnFloor", 94f, 100f, -1f, 0f, 203f, 204.6f, floor); Box(g, "Floor", 55.5f, 100f, -1f, 0f, 204.6f, 210f, floor);
            Box(g, "N", 61.5f, 100f, -1f, 9f, 210f, 211f, wall); Box(g, "Ceil", 54.5f, 100f, 9f, 10f, 204.6f, 211f, ceil);
            Slit(g, 90f, 9f, 207.3f, true, 4.5f, 2f, 80f); Slit(g, 76f, 9f, 207.3f, true, 4.5f, 2f, 80f); Slit(g, 63f, 9f, 207.3f, true, 4.5f, 2.6f, 80f);

            // ---- the last run: the first pipes and tubes
            g = Group("7_LastRun");
            Box(g, "Floor", 55.5f, 60.5f, -1f, 0f, 210f, 270.5f, floor);
            Box(g, "W", 54.5f, 55.5f, -1f, 9f, 204.6f, 269.5f, wall); Box(g, "E", 60.5f, 61.5f, -1f, 9f, 210f, 269.5f, wall);
            Box(g, "Ceil", 55.5f, 60.5f, 6f, 9f, 210f, 269.5f, ceil);
            Box(g, "PipeBank", 55.5f, 60.5f, 1.22f, 2.1f, 235f, 237f, metal); Lip(g, 55.5f, 60.5f, 234.94f, 235f);
            Box(g, "Crate", 55.5f, 57.7f, 0f, 2.6f, 249f, 251f, metal);
            foreach (float y in new[] { 4.6f, 5.1f }) { var pipe = Box(g, "Pipe", 60.05f, 60.35f, y, y + 0.3f, 222f, 269.4f, metal); Object.DestroyImmediate(pipe.GetComponent<Collider>()); }
            Slit(g, X, 6f, 214f, false, 4f, 2.2f, 95f);
            foreach (float z in new[] { 226f, 238f, 250f }) Lamp(g, X, 6f, z, true, 9f, 12f);
            Lamp(g, X, 6f, 264f, true, 18f, 16f);
            return hinge;
        }

        /// <summary>The way through, with rounded corners; the pursuer goes over what the player slides under.</summary>
        static Vector3[] Line()
        {
            var p = new List<Vector3>(); var r = new List<float>();
            void At(float x, float z, float round = 1.5f, float y = 0f) { p.Add(new Vector3(x, y, z)); r.Add(round); }
            // over something: up, across, down (along Z, or along X)
            void Hop(float x, float z, float half, float y, float run, bool alongX = false)
            {
                foreach (var (d, h) in new[] { (-half - run, 0f), (-half - run * 0.35f, y * 0.75f), (-half * 0.3f, y), (half * 0.3f, y), (half + run * 0.35f, y * 0.75f), (half + run, 0f) })
                    if (alongX) At(x + d, z, 0f, h); else At(x, z + d, 0f, h);
            }
            At(0f, -4f, 0f); Hop(0f, 46f, 0.4f, 0.95f, 2.2f); At(0f, 54f); At(1.9f, 60f); At(1.9f, 62.4f); At(0.5f, 68f);
            At(5.6f, 77.5f); At(5.6f, 82f); At(-3f, 87.5f); At(-3f, 91.5f); At(0f, 95.6f, 1f); Hop(0f, 100f, 1.1f, 2.7f, 2.8f);
            At(1.5f, 106f); At(8f, 112f); At(8f, 135.25f, 2.6f); At(30f, 135.25f, 2.6f);
            Hop(30f, 176.25f, 2.25f, 0.9f, 1.2f); At(30f, 199f, 3.5f); Hop(44f, 199f, 0.4f, 0.95f, 2.2f, true);
            At(97f, 199f, 3.4f); At(97f, 207.3f, 3.4f); At(X, 207.3f, 2.6f);
            Hop(X, 236f, 1f, 2.3f, 2.8f); At(X, 244f); At(59.1f, 249f); At(59.1f, 251f); At(X, 256f); At(X, 274f, 0f);

            var o = new List<Vector3> { p[0] };
            for (int i = 1; i < p.Count - 1; i++)
            {
                if (r[i] <= 0f) { o.Add(p[i]); continue; }
                float cut = Mathf.Min(r[i], 0.45f * Mathf.Min(Vector3.Distance(p[i], p[i - 1]), Vector3.Distance(p[i], p[i + 1])));
                Vector3 a = Vector3.MoveTowards(p[i], p[i - 1], cut), b = Vector3.MoveTowards(p[i], p[i + 1], cut);
                for (int k = 0; k <= 6; k++) o.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], k / 6f), Vector3.Lerp(p[i], b, k / 6f), k / 6f));
            }
            o.Add(p[p.Count - 1]);
            return o.ToArray();
        }

        /// <summary>The distances, the wall run, the opening, the dying lights: everything measured along the finished line.</summary>
        static void Pacing(PostArtifactStage stage)
        {
            var l = new ChaseLine(stage.route);
            float longHall = A(l, 30f, 196f, 150f), laneB = A(l, 97f, 207.3f, longHall + 50f);
            ChaseSection C(string n, float s, float gap) => new ChaseSection { name = n, fromS = s, gap = gap };
            stage.sections = new[] {
                C("Opening hall", 0f, 18f), C("Pier hall", A(l, 0f, 70f), 12f), C("Canyon", A(l, 8f, 116f), 9f), C("Broken floor", A(l, 30f, 158f, 130f), 8f),
                C("Long hall", longHall, 7f), C("Switchback", laneB, 5f), C("Last run", A(l, X, 212f, laneB + 20f), 7.5f), C("The door", A(l, X, 256f, laneB + 60f), 6.5f) };
            stage.wallRun = new Vector2(A(l, 48f, 199f, longHall), A(l, 82f, 199f, longHall));
            stage.windowIn = A(l, 87f, 199f, longHall); stage.windowThrough = new Vector3(88f, 3.5f, 203.8f);
            stage.windowOut = new Vector2(A(l, 86.5f, 207.3f, laneB), A(l, 76f, 207.3f, laneB));
            var dying = stage.gameObject.AddComponent<ChaseLights>();
            dying.lights = hallSlits.ToArray();
            dying.slits = hallSlits.ConvertAll(x => x.transform.parent.GetChild(x.transform.GetSiblingIndex() - 1).GetComponent<Renderer>()).ToArray();
            dying.atS = hallSlits.ConvertAll(x => A(l, x.transform.position.x, 199f, longHall)).ToArray();
        }

        /// <summary>
        /// The maze's Stalker without its mind: the creature is copied out of the Threshold scene (opened beside the new one,
        /// never saved), its AI, AI voice, presence and debug components are left out, and the copy becomes our own prefab.
        /// </summary>
        static string ChaserPrefab()
        {
            const string dir = Root + "/Resources/PostArtifact";
            foreach (var (a, b) in new[] { (Root, "Resources"), (Root + "/Resources", "PostArtifact") }) if (!AssetDatabase.IsValidFolder(a + "/" + b)) AssetDatabase.CreateFolder(a, b);
            var here = EditorSceneManager.GetActiveScene();
            var maze = EditorSceneManager.OpenScene(Vanth.Threshold.ThresholdSave.ScenePath, OpenSceneMode.Additive);
            try
            {
                Vanth.Threshold.Stalker src = null;
                foreach (var root in maze.GetRootGameObjects()) if (!src) src = root.GetComponentInChildren<Vanth.Threshold.Stalker>(true);
                if (!src) return "no stalker in the Threshold scene";
                EditorSceneManager.SetActiveScene(here);
                var go = Object.Instantiate(src.gameObject); go.name = "PA_ChaseStalker";
                EditorSceneManager.MoveGameObjectToScene(go, here);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var old = go.GetComponent<Vanth.Threshold.StalkerVoice>(); var body = go.GetComponent<Vanth.Threshold.StalkerBody>();
                var voice = go.AddComponent<ChaserVoice>();
                voice.breath = old.breath; voice.voice = old.voice; voice.breathHunting = old.breathHunting; voice.breathClose = old.breathClose;
                voice.pursuit = old.pursuit; voice.scream = old.scream; voice.detect = old.detect;
                foreach (var t in new[] { typeof(Vanth.Threshold.StalkerDebug), typeof(Vanth.Threshold.StalkerPresence), typeof(Vanth.Threshold.StalkerVoice), typeof(Vanth.Threshold.Stalker) })
                { var c = go.GetComponent(t); if (c) Object.DestroyImmediate(c); }
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);   // it never pushes the player
                body.graph = null; body.listener = null; body.allowSurfaces = true; body.surfaceMaxSpeedHunt = 19f;
                var chaser = go.AddComponent<Chaser>(); chaser.body = body; chaser.voice = voice;
                go.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/PA_ChaseStalker.prefab", out bool ok);
                Object.DestroyImmediate(go);
                return ok ? "chase Stalker prefab saved" : "prefab not saved";
            }
            finally { EditorSceneManager.CloseScene(maze, true); }
        }

        // ------------------------------------------------------------------ the Memory Section
        static MechanicalDoor Facility(out NumberedDoor[] doors, out Bounds memory)
        {
            var g = Group("MemorySection");
            Box(g, "DoorWallW", 54.5f, 56f, 0f, 9.5f, 221.5f, 222.5f, metal); Box(g, "DoorWallE", 60f, 61.5f, 0f, 9.5f, 221.5f, 222.5f, metal);
            Box(g, "DoorWallTop", 56f, 60f, 3.6f, 9.5f, 221.5f, 222.5f, metal);
            var root = new GameObject("MechanicalDoor").transform; root.SetParent(g, false); root.position = new Vector3(X, 0f, 222f);
            var slab = Box(root, "Slab", 55.9f, 60.1f, 0.01f, 3.75f, 221.8f, 222.2f, teal, false);
            var door = root.gameObject.AddComponent<MechanicalDoor>(); door.slab = slab.transform; door.lift = 3.7f;

            Box(g, "Floor", 40f, 76f, -1f, 0f, 222.5f, 247f, floor); Box(g, "Ceil", 40f, 76f, 9f, 9.5f, 222.5f, 247f, ceil);
            Box(g, "S_W", 39.5f, 54.5f, -1f, 9.5f, 222f, 222.5f, metal); Box(g, "S_E", 61.5f, 76.5f, -1f, 9.5f, 222f, 222.5f, metal);
            Box(g, "W", 39.5f, 40f, -1f, 9.5f, 222.5f, 247f, metal); Box(g, "E", 76f, 76.5f, -1f, 9.5f, 222.5f, 247f, metal);
            Box(g, "BackW", 39.5f, 57f, -1f, 9.5f, 247f, 248f, metal); Box(g, "BackE", 59f, 76.5f, -1f, 9.5f, 247f, 248f, metal);
            Box(g, "BackTop", 57f, 59f, 2.8f, 9.5f, 247f, 248f, metal);
            // plain volumes standing for machinery along the sides
            foreach (float x in new[] { 40f, 73f }) foreach (float z in new[] { 226f, 233f, 240f }) Box(g, "MachineMass", x, x + 3f, 0f, 4.5f, z, z + 4f, wall);

            doors = new NumberedDoor[5];
            for (int i = 0; i < 5; i++)
            {
                float cx = 46f + 6f * i; int n = 378 + i;
                var d = new GameObject("Door_" + n).transform; d.SetParent(g, false); d.position = new Vector3(cx, 0f, 247f);
                Box(d, "JambW", cx - 1.15f, cx - 1f, 0f, 2.95f, 246.85f, 247f, white); Box(d, "JambE", cx + 1f, cx + 1.15f, 0f, 2.95f, 246.85f, 247f, white);
                Box(d, "Head", cx - 1f, cx + 1f, 2.8f, 2.95f, 246.85f, 247f, white);
                var hinge = new GameObject("Hinge").transform; hinge.SetParent(d, false); hinge.position = new Vector3(cx - 0.98f, 0f, 247.02f);
                Box(hinge, "Leaf", cx - 0.98f, cx + 0.98f, 0.01f, 2.79f, 246.93f, 247.05f, teal, false);
                var handle = Box(hinge, "Handle", cx + 0.65f, cx + 0.85f, 1.05f, 1.1f, 246.86f, 246.9f, white, false); Object.DestroyImmediate(handle.GetComponent<Collider>());
                Digits(d, n.ToString(), new Vector3(cx, 3.35f, 246.94f), Vector3.right, 1f, white);
                var focus = new GameObject("Focus").transform; focus.SetParent(d, false); focus.position = new Vector3(cx + 0.4f, 1.3f, 246.8f);
                var nd = d.gameObject.AddComponent<NumberedDoor>();
                nd.number = n; nd.accessible = n == 380; nd.leaf = hinge; nd.focus = focus; nd.reach = 3.2f; nd.openAngle = -100f;   // into the room behind
                doors[i] = nd;
                Lamp(g, cx, 9f, 243f, false, 14f, 14f);
            }
            Lamp(g, X, 9f, 231f, false, 22f, 20f);
            memory = new Bounds(new Vector3(X, 2.5f, 235.5f), new Vector3(36f, 5f, 23f));   // from z 224: clear of the falling slab
            return door;
        }

        static void Room380()
        {
            var g = Group("Room380");
            Box(g, "DoorFloor", 57f, 59f, -1f, 0f, 247f, 248f, floor);
            Box(g, "Floor", 48f, 68f, -1f, 0f, 248f, 274f, floor); Box(g, "Ceil", 48f, 68f, 6f, 6.5f, 248f, 274f, ceil);
            Box(g, "W", 47.5f, 48f, -1f, 6.5f, 248f, 274f, white); Box(g, "E", 68f, 68.5f, -1f, 6.5f, 248f, 274f, white); Box(g, "N", 47.5f, 68.5f, -1f, 6.5f, 274f, 274.5f, white);
            Digits(g, "380", new Vector3(67.98f, 1.6f, 261f), Vector3.back, 2.6f, black);
            foreach (float z in new[] { 254f, 261f, 268f }) { Lamp(g, 53f, 6f, z, true, 11f, 14f); Lamp(g, 63f, 6f, z, true, 11f, 14f); }
        }

        /// <summary>Seven-segment numbers from boxes; `right` is the reading direction as the player sees it.</summary>
        static void Digits(Transform g, string text, Vector3 bottomCentre, Vector3 right, float h, Material m)
        {
            string[] seg = { "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg" };
            float w = h * 0.5f, t = h * 0.12f, gap = h * 0.22f, total = text.Length * w + (text.Length - 1) * gap;
            Vector3 depth = Vector3.Cross(right, Vector3.up);
            for (int i = 0; i < text.Length; i++)
            {
                float cx = -total / 2f + w / 2f + i * (w + gap);
                foreach (char c in seg[text[i] - '0'])
                {
                    bool flat = c == 'a' || c == 'g' || c == 'd';
                    float x = flat ? 0f : (c == 'b' || c == 'c' ? 1f : -1f) * (w - t) / 2f;
                    float y = c == 'a' ? h - t / 2f : c == 'g' ? h / 2f : c == 'd' ? t / 2f : (c == 'b' || c == 'f' ? 0.75f : 0.25f) * h;
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = "Digit"; Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.transform.SetParent(g, false); b.transform.position = bottomCentre + right * (cx + x) + Vector3.up * y;
                    b.transform.rotation = Quaternion.LookRotation(depth, Vector3.up);
                    b.transform.localScale = flat ? new Vector3(w - 2f * t, t, 0.08f) : new Vector3(t, h / 2f - t * 0.1f, 0.08f);
                    b.GetComponent<Renderer>().sharedMaterial = m; b.isStatic = true;
                }
            }
        }

        // ------------------------------------------------------------------ checkpoints and systems
        static Checkpoint[] Checkpoints()
        {
            var g = Group("Checkpoints");
            var list = new List<Checkpoint>();
            void Add(string name, Vector3 at, float yaw, Vector3 size)
            {
                var c = new GameObject($"SCP{list.Count}_{name}").AddComponent<Checkpoint>();
                c.transform.SetParent(g, false); c.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                c.index = list.Count; c.volumeSize = size; c.glowRenderers = new Renderer[0];
                list.Add(c);
            }
            Add("OpeningHall", new Vector3(0f, 0f, 3f), 0f, new Vector3(2f, 3f, 2f));
            Add("PierHall", new Vector3(0f, 0f, 73f), 0f, new Vector3(20f, 6f, 3f));
            Add("Canyon", new Vector3(8f, 0f, 118f), 0f, new Vector3(3.4f, 6f, 3f));
            Add("BrokenFloor", new Vector3(30f, 0f, 160f), 0f, new Vector3(8f, 6f, 3f));
            Add("LongHall", new Vector3(35f, 0f, 199f), 90f, new Vector3(8f, 6f, 3f));
            Add("LastRun", new Vector3(X, 0f, 214f), 0f, new Vector3(5f, 5f, 3f));
            Add("MemoryStation", new Vector3(X, 0f, 228f + Shift), 0f, new Vector3(30f, 5f, 3f));
            Add("Room380", new Vector3(X, 0f, 252f + Shift), 0f, new Vector3(18f, 5f, 4f));
            return list.ToArray();
        }

        static void Systems(Transform burst, MechanicalDoor memoryDoor, NumberedDoor[] doors, Bounds memory, Checkpoint[] cps)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab"));
            player.transform.position = cps[0].transform.position;
            var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>();
            var cam = player.GetComponentInChildren<Camera>(); var pivot = player.transform.Find("CameraPivot");
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(3); look.renderPostProcessing = true; look.dithering = true;   // the Threshold's renderer, as it is

            var systems = new GameObject("GameSystems");
            var mgr = systems.AddComponent<CheckpointManager>();
            mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>();
            mgr.checkpoints = cps; mgr.fallHeight = -5f; mgr.fallDepthBelowCheckpoint = 0f;
            systems.AddComponent<VanthType>();

            var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false);
            var sound = audio.AddComponent<VanthAudio>(); sound.windScale = 0f;
            sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");

            var held = new GameObject("AmberHeld"); held.transform.SetParent(pivot, false); held.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f);
            var amber = held.AddComponent<AmberHeld>();
            // the same two materials the Threshold's amber uses (read from its scene file's builder: V_Ember, V_LightColumn)
            amber.coreMaterial = Find("V_Ember"); amber.haloMaterial = Find("V_LightColumn");
            amber.pointLight = pivot.Find("EmberLight")?.GetComponent<Light>();

            var flow = systems.AddComponent<GameFlow>();
            flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam;
            flow.relay = null; flow.sound = sound; flow.amber = amber; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended";
            flow.menuPosition = new Vector3(0f, 2f, 2f); flow.menuLookAt = new Vector3(0f, 2f, 20f);

            var interactor = cam.gameObject.AddComponent<Interactor>(); interactor.cam = cam;
            var stage = systems.AddComponent<PostArtifactStage>();
            stage.player = movement; stage.input = input; stage.checkpoints = mgr; stage.interactor = interactor;
            stage.route = Line(); stage.burstDoor = burst; stage.memoryDoor = memoryDoor; stage.memorySection = memory; stage.doors = doors;
            Pacing(stage);
            stage.room380 = new Bounds(new Vector3(X, 3f, 261.5f + Shift), new Vector3(20f, 6f, 25f));
        }

        static Material Find(string name)
        {
            foreach (var id in AssetDatabase.FindAssets(name + " t:Material"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));
                if (m && m.name == name) return m;
            }
            Debug.LogWarning("[stage 3] material not found: " + name);
            return null;
        }
    }
}
