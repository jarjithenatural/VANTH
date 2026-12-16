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
using Vanth.Threshold;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Builds CITADEL, STAGE II: THE THRESHOLD (Assets/Scenes/Citadel/Citadel_Stage_02.unity), the maze below the
    /// Citadel, reached through the door at the top of the Lantern Well (CitadelStage.nextScene). Same rules as the
    /// first stage's builder: it refuses to run over unsaved changes, writes only its own scene, then reopens what
    /// was open. Reuses the player prefab, checkpoints, GameFlow, audio, the Citadel's materials and helpers.
    ///
    /// Layout (metres; +Z is the way in):
    ///   ENTRANCE HALL  z -110..0     a brutalist hall after reference A: a raised terrace and broad shallow steps,
    ///                                colossal diagonal beams and tapered piers in cold fog, a bright opening far off.
    ///   THE MAZE       z 0..168      a 17 x 14 grid of 12 m cells (x -102..102). Generated from a fixed seed:
    ///                                a spanning tree, then every dead end braided into a loop, then extra loops;
    ///                                eight merged halls; cell heights, opening widths and heights varied by region.
    ///   THE WAY OUT    z 168..230    behind a slab that sinks when all seven are taken: a corridor that narrows
    ///                                and lowers in steps from the maze's scale to a person's, ending at one door.
    ///   ROOM 380       z 240..248    after reference B: white painted brick, five teal doors, 380, a fluorescent
    ///                                batten, a polished floor.
    /// </summary>
    public static partial class VanthCitadelBuilder
    {
        const string ThrRoot = "Assets/Threshold";
        const string ThrMatDir = ThrRoot + "/Materials";
        const string ThrProbeDir = ThrRoot + "/Probes";
        const string ThrPostPath = ThrRoot + "/VANTH_Threshold_Post.asset";
        const string ThrRoomPostPath = ThrRoot + "/VANTH_Room380_Post.asset";

        // The maze grid
        const int MW = 17, MD = 14;
        const float Cell = 12f, WallT = 1.6f, PierS = 2.4f;
        static readonly Vector3 MOrigin = new Vector3(-102f, 0f, 0f);
        const int EntranceX = 8, ExitX = 8;

        struct Hall { public int x, z, w, d; public float h; public Hall(int x, int z, int w, int d, float h) { this.x = x; this.z = z; this.w = w; this.d = d; this.h = h; } }
        // Merged halls: the colonnade inside the entrance, halls west and east, the long middle hall, the north halls.
        static readonly Hall[] halls =
        {
            new Hall(7, 0, 3, 3, 30f),   // 0 colonnade (reference A carried in)
            new Hall(1, 2, 2, 3, 22f),   // 1 west hall (the raised walk)
            new Hall(12, 3, 3, 2, 26f),  // 2 east hall
            new Hall(5, 6, 4, 2, 34f),   // 3 the long middle hall (crawl space)
            new Hall(13, 8, 2, 3, 20f),  // 4 the iron platform
            new Hall(1, 9, 3, 2, 18f),   // 5 north-west (the climb)
            new Hall(6, 11, 3, 2, 40f),  // 6 the canyon hall before the way out
            new Hall(12, 11, 2, 2, 24f), // 7 north-east
        };

        static int[] cellHall; static float[] cellH; static bool[] openX, openZ;
        static float[] gateWX, gateHX, gateWZ, gateHZ;   // opening width/height per open side (+X, +Z of each cell)
        static Material tFloor, tFloorRoom, tWallA, tWallB, tPierM, tCeil, tBrick, tBlock, tWall380, tTeal, tSteel, tHousing, tTube, tRoomCeil, tSkin, tIronT;
        static Transform thrWorld;
        static readonly List<HidingSpot> thrSpots = new List<HidingSpot>();
        static readonly List<LooseSlab> thrSlabs = new List<LooseSlab>();
        static readonly List<ReflectionProbe> thrProbes = new List<ReflectionProbe>();
        static readonly ThresholdFragment[] thrFrags = new ThresholdFragment[ThresholdSave.FragmentCount];
        static System.Random thrRng;

        static int CI(int x, int z) => x + z * MW;
        static Vector3 CellMin(int x, int z) => MOrigin + new Vector3(x * Cell, 0f, z * Cell);
        static Vector3 CellCentre(int x, int z) => MOrigin + new Vector3((x + 0.5f) * Cell, 0f, (z + 0.5f) * Cell);
        static float TR() => (float)thrRng.NextDouble();

        [MenuItem("VANTH/Citadel/Build Stage 02 - The Threshold (maze)")]
        public static void BuildThresholdMenu() => Debug.Log(BuildThreshold());

        public static string BuildThreshold() => BuildThreshold(true);

        public static string BuildThreshold(bool bakeProbes)
        {
            var active = EditorSceneManager.GetActiveScene();
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != ThresholdSave.ScenePath)
                    return $"[threshold] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Save it first; nothing was touched.";
            string previous = active.path;

            EnsureFolder(ThrRoot); EnsureFolder(ThrMatDir); EnsureFolder(ThrProbeDir); EnsureFolder(MeshDir); EnsureFolder(MatDir);
            meshCache.Clear(); checkpoints.Clear(); thrSpots.Clear(); thrSlabs.Clear(); thrProbes.Clear();
            for (int i = 0; i < thrFrags.Length; i++) thrFrags[i] = null;
            thrRng = new System.Random(380);
            Materials();          // the Citadel's (fragment stone, iron, shafts, motes)
            ThresholdMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            thrWorld = new GameObject("Threshold").transform;
            world = thrWorld;

            ThresholdEnvironment();
            GenerateMaze();
            BuildEntranceHall();
            var graph = BuildMaze();
            BuildHallFeatures();
            BuildHidingAlcoves();
            BuildLooseSlabs();
            var gate = BuildWayOut();
            var door = BuildEscapeDoor(out Bounds room);
            BuildRoom380();
            BuildThresholdCheckpoints();
            var stalker = BuildStalker(CellCentre(8, 12));
            BuildThresholdSystems(graph, stalker, gate, door, room);

            const string lightingPath = ThrRoot + "/Threshold_Lighting.lighting";
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(lightingPath);
            if (lighting == null) { lighting = new LightingSettings { name = "Threshold_Lighting", bakedGI = false, realtimeGI = false }; AssetDatabase.CreateAsset(lighting, lightingPath); }
            Lightmapping.lightingSettings = lighting;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ThresholdSave.ScenePath);
            AddToBuildAfter(ThresholdSave.ScenePath, CitadelSave.ScenePath);
            // the light and grade upgrade (VANTH/Apply Threshold Visual Upgrade) on top of the build; it bakes the probes itself
            string look = VanthEnvironmentArt.ApplyThresholdUpgrade(false, bakeProbes);
            look += "\n" + VanthEnvironmentArt.ApplyStalkerScream(false);   // the Scream redesign of the stalker (no-op message if its model is missing)
            EditorSceneManager.SaveScene(scene, ThresholdSave.ScenePath);
            AssetDatabase.SaveAssets();

            int colliders = Object.FindObjectsByType<Collider>().Length, renderers = Object.FindObjectsByType<Renderer>().Length;
            int dead = 0; for (int i = 0; i < graph.Count; i++) if (graph.Degree(i) < 2) dead++;
            string report = $"[threshold] built {ThresholdSave.ScenePath}: {renderers} renderers, {colliders} colliders, {checkpoints.Count} checkpoints, " +
                            $"{thrSpots.Count} hiding spots, {thrSlabs.Count} loose slabs, {thrProbes.Count} probes, dead ends {dead}\n" + look;
            if (!string.IsNullOrEmpty(previous) && previous != ThresholdSave.ScenePath) EditorSceneManager.OpenScene(previous);
            return report;
        }

        static void AddToBuildAfter(string path, string after)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            int at = list.FindIndex(s => s.path == after);
            list.Insert(at >= 0 ? at + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        // =====================================================================
        // materials
        // =====================================================================
        static Material ThrMat(string name, System.Action<Material> setup)
        {
            string path = $"{ThrMatDir}/{name}.mat";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            setup(m);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Surface(Material m, Texture2D albedo, Texture2D normal, Texture2D mask, Color tint, Vector2 tiling, float smooth, float bump, Texture2D variation, float variationScale)
        {
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", tiling);
            if (normal) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); } else m.DisableKeyword("_NORMALMAP");
            if (mask)
            {
                m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_SmoothnessTextureChannel", 0f); m.SetFloat("_Smoothness", smooth);
            }
            else { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", smooth); }
            m.SetFloat("_Metallic", 0f);
            if (variation)
            {
                m.SetTexture("_DetailAlbedoMap", variation); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * variationScale);
                m.SetFloat("_DetailAlbedoMapScale", 1f); m.EnableKeyword("_DETAIL_MULX2");
            }
            else m.DisableKeyword("_DETAIL_MULX2");
            m.SetFloat("_EnvironmentReflections", 1f); m.SetFloat("_SpecularHighlights", 1f);
        }

        static void ThresholdMaterials()
        {
            ThresholdTextures.Polished(2048, out var pa, out var pn, out var pm);
            ThresholdTextures.PaintedBrick(2048, out var ba, out var bn, out var bm);
            ThresholdTextures.TealPaint(512, out var ta, out var tn, out var tm);
            ThresholdTextures.Skin(512, out var sa, out var sn);
            var vari = ThresholdTextures.Variation(1024);
            Texture2D T(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            var boardA = T("Assets/Art/Textures/Concrete/VANTH_BoardFormed_Albedo.png"); var boardN = T("Assets/Art/Textures/Concrete/VANTH_BoardFormed_Normal.png");
            var weathA = T("Assets/Art/Textures/Concrete/VANTH_Weathered_Albedo.png"); var weathN = T("Assets/Art/Textures/Concrete/VANTH_Weathered_Normal.png");
            var smoothA = T("Assets/Art/Textures/Concrete/VANTH_Smooth_Albedo.png"); var smoothN = T("Assets/Art/Textures/Concrete/VANTH_Smooth_Normal.png");

            // The maze floor: dark polished concrete, 4 m slabs, wet-looking but not a mirror.
            tFloor = ThrMat("Thr_Floor_Polished", m => Surface(m, pa, pn, pm, new Color(0.42f, 0.45f, 0.44f), Vector2.one * 0.25f, 0.92f, 0.5f, vari, 1f / 37f));
            tFloorRoom = ThrMat("Thr_Floor_Room", m => Surface(m, pa, pn, pm, new Color(0.93f, 0.93f, 0.92f), Vector2.one * 0.42f, 0.9f, 0.45f, vari, 1f / 9f));
            tWallA = ThrMat("Thr_Concrete_Board", m => Surface(m, boardA, boardN, null, new Color(0.6f, 0.65f, 0.64f), Vector2.one * 0.07f, 0.16f, 0.9f, vari, 1f / 29f));
            tWallB = ThrMat("Thr_Concrete_Weathered", m => Surface(m, weathA, weathN, null, new Color(0.55f, 0.6f, 0.6f), Vector2.one * 0.06f, 0.12f, 1f, vari, 1f / 31f));
            tPierM = ThrMat("Thr_Concrete_Smooth", m => Surface(m, smoothA, smoothN, null, new Color(0.58f, 0.62f, 0.61f), Vector2.one * 0.08f, 0.22f, 0.8f, vari, 1f / 23f));
            tCeil = ThrMat("Thr_Concrete_Ceiling", m => Surface(m, boardA, boardN, null, new Color(0.44f, 0.48f, 0.48f), Vector2.one * 0.06f, 0.1f, 0.8f, vari, 1f / 41f));
            tBrick = ThrMat("Thr_Brick_White", m => Surface(m, ba, bn, bm, Color.white, new Vector2(1f / ThresholdTextures.BrickTileW, 1f / ThresholdTextures.BrickTileH), 1f, 1f, null, 1f));
            tBlock = ThrMat("Thr_Block_Painted", m => Surface(m, ba, bn, bm, new Color(0.83f, 0.84f, 0.83f), new Vector2(0.62f / ThresholdTextures.BrickTileW, 0.38f / ThresholdTextures.BrickTileH), 1f, 0.7f, vari, 1f / 7f));
            tTeal = ThrMat("Thr_Teal_Paint", m => Surface(m, ta, tn, tm, Color.white, Vector2.one * 1.5f, 1f, 0.4f, null, 1f));
            tSteel = ThrMat("Thr_Stainless", m => { Surface(m, null, null, null, new Color(0.78f, 0.78f, 0.77f), Vector2.one, 0.74f, 0f, null, 1f); m.SetFloat("_Metallic", 1f); });
            tHousing = ThrMat("Thr_Housing", m => Surface(m, null, null, null, new Color(0.88f, 0.88f, 0.86f), Vector2.one, 0.48f, 0f, null, 1f));
            tTube = ThrMat("Thr_Tube", m =>
            {
                Surface(m, null, null, null, new Color(0.95f, 0.97f, 1f), Vector2.one, 0.8f, 0f, null, 1f);
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(5.2f, 5.5f, 5.8f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            tRoomCeil = ThrMat("Thr_Room_Ceiling", m => Surface(m, boardA, boardN, null, new Color(0.7f, 0.7f, 0.68f), Vector2.one * 0.16f, 0.12f, 0.7f, vari, 1f / 6f));
            tSkin = ThrMat("Thr_Stalker_Skin", m => Surface(m, sa, sn, null, Color.white, new Vector2(3f, 1f), 0.4f, 0.8f, null, 1f));
            tIronT = ThrMat("Thr_Iron_Plate", m => { Surface(m, T("Assets/Art/Textures/Metal/VANTH_Steel_Albedo.png"), T("Assets/Art/Textures/Metal/VANTH_Steel_Normal.png"), null, new Color(0.55f, 0.56f, 0.57f), Vector2.one * 0.5f, 0.42f, 1f, vari, 1f / 9f); m.SetFloat("_Metallic", 0.85f); });
        }

        // =====================================================================
        // environment: light, fog, grade (cold, green-grey, as reference A)
        // =====================================================================
        static void ThresholdEnvironment()
        {
            RenderSettings.skybox = Map("V_Sky_Overcast");
            var sunGo = new GameObject("Sun");
            sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.84f, 0.93f, 0.92f);
            sun.intensity = 2.4f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 1f;
            // Steep, from ahead and to the right: light falls through slits in the ceilings and the opening in the hall.
            sunGo.transform.rotation = Quaternion.Euler(72f, 205f, 0f);
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.4f, 0.395f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.28f, 0.275f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.145f, 0.14f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.25f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0105f;
            RenderSettings.fogColor = new Color(0.19f, 0.215f, 0.21f);

            var profile = ClonePost(ThrPostPath);
            if (profile != null)
            {
                if (profile.TryGet<Vignette>(out var v)) { v.intensity.Override(0.38f); v.smoothness.Override(0.5f); }
                if (profile.TryGet<ColorAdjustments>(out var ca))
                {
                    ca.postExposure.Override(1.1f); ca.saturation.Override(-38f); ca.contrast.Override(12f);
                    ca.colorFilter.Override(new Color(0.93f, 1f, 0.98f));
                }
                if (profile.TryGet<Bloom>(out var bl)) { bl.threshold.Override(1.1f); bl.intensity.Override(0.32f); bl.scatter.Override(0.72f); }
                EditorUtility.SetDirty(profile);
                var volGo = new GameObject("PostProcessVolume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true; vol.sharedProfile = profile;
            }
        }

        static VolumeProfile ClonePost(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null && AssetDatabase.CopyAsset(SourcePostPath, path)) profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            return profile;
        }

        // =====================================================================
        // the maze: generation
        // =====================================================================
        /// <summary>
        /// A spanning tree over the cells (halls count as one room each), then every dead end opened into a
        /// neighbour (a braid: no conventional dead ends), then a scattering of extra openings so routes loop and
        /// cross. A straight axis runs up the middle (rows 3..10 of column 8): the long view where the stalker is first
        /// seen far off. Heights and openings vary by region: the south is wide and tall (the hall carried in), the
        /// middle low and close, the north tall and narrow, like canyons.
        /// </summary>
        static void GenerateMaze()
        {
            int n = MW * MD;
            cellHall = new int[n]; cellH = new float[n]; openX = new bool[n]; openZ = new bool[n];
            gateWX = new float[n]; gateHX = new float[n]; gateWZ = new float[n]; gateHZ = new float[n];
            for (int i = 0; i < n; i++) cellHall[i] = -1;
            for (int h = 0; h < halls.Length; h++)
                for (int x = halls[h].x; x < halls[h].x + halls[h].w; x++)
                    for (int z = halls[h].z; z < halls[h].z + halls[h].d; z++) cellHall[CI(x, z)] = h;

            for (int z = 0; z < MD; z++)
                for (int x = 0; x < MW; x++)
                {
                    int i = CI(x, z);
                    if (cellHall[i] >= 0) { cellH[i] = halls[cellHall[i]].h; continue; }
                    float r = TR();
                    cellH[i] = z <= 3 ? Mathf.Lerp(16f, 22f, r)
                             : z <= 8 ? (r < 0.25f ? 24f : Mathf.Lerp(7f, 11f, r))                 // low and close, now and then a tall slot
                             : Mathf.Lerp(26f, 36f, r);                                             // canyons
                    cellH[i] = Mathf.Round(cellH[i] * 2f) / 2f;
                }

            // union-find
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { parent[Find(a)] = Find(b); }

            // halls: no walls inside
            for (int z = 0; z < MD; z++)
                for (int x = 0; x < MW; x++)
                {
                    int i = CI(x, z);
                    if (x + 1 < MW && cellHall[i] >= 0 && cellHall[i] == cellHall[CI(x + 1, z)]) { openX[i] = true; Union(i, i + 1); }
                    if (z + 1 < MD && cellHall[i] >= 0 && cellHall[i] == cellHall[CI(x, z + 1)]) { openZ[i] = true; Union(i, i + MW); }
                }
            // the long axis
            for (int z = 3; z < 10; z++) { int i = CI(8, z); openZ[i] = true; Union(i, i + MW); }

            // spanning tree (Kruskal over shuffled sides)
            var sides = new List<(int cell, bool x)>();
            for (int z = 0; z < MD; z++) for (int x = 0; x < MW; x++) { if (x + 1 < MW) sides.Add((CI(x, z), true)); if (z + 1 < MD) sides.Add((CI(x, z), false)); }
            for (int i = sides.Count - 1; i > 0; i--) { int j = thrRng.Next(i + 1); var t = sides[i]; sides[i] = sides[j]; sides[j] = t; }
            foreach (var (c, isX) in sides)
            {
                int o = isX ? c + 1 : c + MW;
                if (Find(c) == Find(o)) continue;
                if (isX) openX[c] = true; else openZ[c] = true;
                Union(c, o);
            }

            // braid: no dead ends
            int Degree(int i)
            {
                int x = i % MW, z = i / MW, d = 0;
                if (x + 1 < MW && openX[i]) d++; if (x > 0 && openX[i - 1]) d++;
                if (z + 1 < MD && openZ[i]) d++; if (z > 0 && openZ[i - MW]) d++;
                return d;
            }
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++)
                {
                    if (Degree(i) >= 2) continue;
                    int x = i % MW, z = i / MW;
                    var cand = new List<(int side, bool isX, int other)>();
                    if (x + 1 < MW && !openX[i]) cand.Add((i, true, i + 1));
                    if (x > 0 && !openX[i - 1]) cand.Add((i - 1, true, i - 1));
                    if (z + 1 < MD && !openZ[i]) cand.Add((i, false, i + MW));
                    if (z > 0 && !openZ[i - MW]) cand.Add((i - MW, false, i - MW));
                    if (cand.Count == 0) continue;
                    cand.Sort((a, b) => Degree(a.other).CompareTo(Degree(b.other)));   // join two dead ends when possible
                    var pick = cand[0];
                    if (pick.isX) openX[pick.side] = true; else openZ[pick.side] = true;
                }
            // extra loops
            foreach (var (c, isX) in sides)
            {
                if ((isX ? openX[c] : openZ[c]) || TR() > 0.09f) continue;
                if (isX) openX[c] = true; else openZ[c] = true;
            }

            // openings: widths and heights (halls have no sides inside them)
            for (int i = 0; i < n; i++)
            {
                int x = i % MW, z = i / MW;
                if (x + 1 < MW && openX[i]) Opening(i, i + 1, out gateWX[i], out gateHX[i]);
                if (z + 1 < MD && openZ[i]) Opening(i, i + MW, out gateWZ[i], out gateHZ[i]);
            }
        }

        static void Opening(int a, int b, out float w, out float h)
        {
            float lo = Mathf.Min(cellH[a], cellH[b]);
            if (cellHall[a] >= 0 && cellHall[a] == cellHall[b]) { w = Cell; h = lo; return; }
            float r = TR();
            w = r < 0.3f ? 3.6f : r < 0.6f ? 5.2f : r < 0.85f ? 7.2f : Cell - PierS - 0.01f;
            float hr = TR();
            // strange proportions: tall narrow slots, low wide mouths
            h = w < 4f ? Mathf.Min(lo, Mathf.Lerp(9f, 18f, hr)) : Mathf.Min(lo, hr < 0.35f ? Mathf.Lerp(4.5f, 6f, TR()) : Mathf.Lerp(7f, lo, TR()));
            h = Mathf.Max(4.2f, Mathf.Round(h * 2f) / 2f);
            if (h > lo - 0.4f) h = lo - 0.4f;   // a lintel always shows under the ceiling (never flush with it)
        }

        // =====================================================================
        // the maze: stone
        // =====================================================================
        static Material RegionWall(int z, int x) => ((x * 7 + z * 3) % 5 == 0) ? tWallB : (z >= 9 ? tWallB : tWallA);

        static MazeGraph BuildMaze()
        {
            var g = Group("Maze", thrWorld);
            var graph = g.gameObject.AddComponent<MazeGraph>();
            graph.width = MW; graph.depth = MD; graph.cell = Cell; graph.origin = MOrigin;
            graph.openX = (bool[])openX.Clone(); graph.openZ = (bool[])openZ.Clone();
            graph.room = (int[])cellHall.Clone();

            // Floor: one polished slab under the whole maze, the way out and the room's approach.
            BX(g, "Floor", new Vector3(MOrigin.x - 2f, -1f, -0.8f), new Vector3(-MOrigin.x + 2f, 0f, MD * Cell + 0.8f), tFloor, true, 0.02f);   // meets the hall floor and the way out edge to edge

            var walls = Group("Walls", g); var piers = Group("Piers", g); var ceil = Group("Ceilings", g); var lights = Group("Light", g);

            // Sides: walls where closed, wings and a lintel around each opening.
            for (int z = 0; z <= MD; z++)
                for (int x = 0; x < MW; x++)
                {
                    // the side along X at z (between cell (x, z-1) and (x, z))
                    int below = z > 0 ? CI(x, z - 1) : -1, above = z < MD ? CI(x, z) : -1;
                    bool open = below >= 0 && above >= 0 ? openZ[below] : (z == 0 && x == EntranceX) || (z == MD && x == ExitX);
                    float hA = below >= 0 ? cellH[below] : 0f, hB = above >= 0 ? cellH[above] : 0f, hMax = Mathf.Max(hA, hB);
                    if (z == 0 && x == EntranceX) hMax = Mathf.Max(hMax, 24f);
                    bool inHall = below >= 0 && above >= 0 && cellHall[below] >= 0 && cellHall[below] == cellHall[above];
                    if (inHall) continue;
                    float w = open ? (below >= 0 && above >= 0 ? gateWZ[below] : 8f) : 0f;
                    float oh = open ? (below >= 0 && above >= 0 ? gateHZ[below] : z == 0 ? 16f : 14f) : 0f;
                    Vector3 c = MOrigin + new Vector3((x + 0.5f) * Cell, 0f, z * Cell);
                    Side(walls, $"SideZ_{x}_{z}", c, true, open, w, oh, hMax + 1.2f, RegionWall(z, x));
                }
            for (int x = 0; x <= MW; x++)
                for (int z = 0; z < MD; z++)
                {
                    int left = x > 0 ? CI(x - 1, z) : -1, right = x < MW ? CI(x, z) : -1;
                    bool open = left >= 0 && right >= 0 && openX[left];
                    float hMax = Mathf.Max(left >= 0 ? cellH[left] : 0f, right >= 0 ? cellH[right] : 0f);
                    bool inHall = left >= 0 && right >= 0 && cellHall[left] >= 0 && cellHall[left] == cellHall[right];
                    if (inHall) continue;
                    Vector3 c = MOrigin + new Vector3(x * Cell, 0f, (z + 0.5f) * Cell);
                    Side(walls, $"SideX_{x}_{z}", c, false, open, open ? gateWX[left] : 0f, open ? gateHX[left] : 0f, hMax + 1.2f, RegionWall(z, x));
                }

            // Vertices: piers at the joints; inside a hall, tapered columns (narrow at the foot, wide under the roof).
            for (int x = 0; x <= MW; x++)
                for (int z = 0; z <= MD; z++)
                {
                    int a = x > 0 && z > 0 ? CI(x - 1, z - 1) : -1, b = x < MW && z > 0 ? CI(x, z - 1) : -1;
                    int c = x > 0 && z < MD ? CI(x - 1, z) : -1, d = x < MW && z < MD ? CI(x, z) : -1;
                    float hMax = 0f; foreach (int k in new[] { a, b, c, d }) if (k >= 0) hMax = Mathf.Max(hMax, cellH[k]);
                    Vector3 p = MOrigin + new Vector3(x * Cell, 0f, z * Cell);
                    bool inside = a >= 0 && b >= 0 && c >= 0 && d >= 0 && cellHall[a] >= 0 && cellHall[a] == cellHall[b] && cellHall[a] == cellHall[c] && cellHall[a] == cellHall[d];
                    if (inside)
                    {
                        if (HallGapVertex(x, z)) continue;            // the twin piers (hiding gaps) are built with the hall
                        var m = ThresholdMeshes.Frustum($"Thr_Column_{hMax:0}_r", 3.0f, 3.0f, 7.62f, 7.62f, hMax + 0.3f);   // into the roof
                        var go = new GameObject($"Column_{x}_{z}"); go.transform.SetParent(piers, false); go.transform.localPosition = p;
                        go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = tPierM;
                        var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(3f, hMax + 0.3f, 3f); bc.center = new Vector3(0f, (hMax + 0.3f) * 0.5f, 0f);
                        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                        continue;
                    }
                    if (a < 0 && b < 0 && c < 0 && d < 0) continue;
                    B(piers, $"Pier_{x}_{z}", new Vector3(PierS, hMax + 1.45f, PierS), p + Vector3.down * 0.1f, tPierM);
                }

            // Ceilings: per cell, or one roof per hall; some with a slit for the sky (and a shaft of light under it).
            for (int z = 0; z < MD; z++)
                for (int x = 0; x < MW; x++)
                {
                    int i = CI(x, z);
                    if (cellHall[i] >= 0) continue;
                    Vector3 mn = CellMin(x, z);
                    float h = cellH[i];
                    bool slit = TR() < (z <= 3 ? 0.45f : z <= 8 ? 0.3f : 0.6f);
                    if (!slit) { BX(ceil, $"Ceil_{x}_{z}", mn + new Vector3(0.3f, h, 0.3f), mn + new Vector3(Cell - 0.3f, h + 1.1f, Cell - 0.3f), tCeil, false, 0.05f); continue; }
                    bool alongX = TR() < 0.5f;
                    float off = Mathf.Lerp(3.5f, 8.5f, TR()), sw = z >= 9 ? 0.9f : 1.5f;
                    if (alongX)
                    {
                        BX(ceil, $"Ceil_{x}_{z}_a", mn + new Vector3(0.3f, h, 0.3f), mn + new Vector3(Cell - 0.3f, h + 1.1f, off - sw * 0.5f), tCeil, false, 0.05f);
                        BX(ceil, $"Ceil_{x}_{z}_b", mn + new Vector3(0.3f, h, off + sw * 0.5f), mn + new Vector3(Cell - 0.3f, h + 1.1f, Cell - 0.3f), tCeil, false, 0.05f);
                        SlitLight(lights, mn + new Vector3(Cell * 0.5f, h, off), true, Cell, sw, h);
                    }
                    else
                    {
                        BX(ceil, $"Ceil_{x}_{z}_a", mn + new Vector3(0.3f, h, 0.3f), mn + new Vector3(off - sw * 0.5f, h + 1.1f, Cell - 0.3f), tCeil, false, 0.05f);
                        BX(ceil, $"Ceil_{x}_{z}_b", mn + new Vector3(off + sw * 0.5f, h, 0.3f), mn + new Vector3(Cell - 0.3f, h + 1.1f, Cell - 0.3f), tCeil, false, 0.05f);
                        SlitLight(lights, mn + new Vector3(off, h, Cell * 0.5f), false, Cell, sw, h);
                    }
                }
            for (int k = 0; k < halls.Length; k++) HallRoof(ceil, lights, k);

            // Reflection probes: one per hall, then one per 3 x 3 block of cells (box-projected to its own walls).
            var probes = Group("ReflectionProbes", g);
            for (int k = 0; k < halls.Length; k++)
            {
                var hh = halls[k]; Vector3 mn = CellMin(hh.x, hh.z);
                Probe(probes, $"Probe_Hall{k}", mn + new Vector3(hh.w * Cell * 0.5f, 0f, hh.d * Cell * 0.5f), new Vector3(hh.w * Cell, hh.h, hh.d * Cell), 128, 2);
            }
            for (int bx = 0; bx < MW; bx += 3)
                for (int bz = 0; bz < MD; bz += 3)
                {
                    int w = Mathf.Min(3, MW - bx), d = Mathf.Min(3, MD - bz);
                    float h = 0f; for (int x = bx; x < bx + w; x++) for (int z = bz; z < bz + d; z++) h = Mathf.Max(h, cellH[CI(x, z)]);
                    Vector3 mn = CellMin(bx, bz);
                    Probe(probes, $"Probe_{bx}_{bz}", mn + new Vector3(w * Cell * 0.5f, 0f, d * Cell * 0.5f), new Vector3(w * Cell, Mathf.Min(h, 20f), d * Cell), 128, 1);
                }

            var rv = new GameObject("Reverb_Maze"); rv.transform.SetParent(g, false); rv.transform.position = MOrigin + new Vector3(MW * Cell * 0.5f, 10f, MD * Cell * 0.5f);
            var rz = rv.AddComponent<AudioReverbZone>(); rz.minDistance = 120f; rz.maxDistance = 160f; rz.reverbPreset = AudioReverbPreset.StoneCorridor;
            return graph;
        }

        /// <summary>One side of a cell: a wall from pier to pier, or two wings, an opening and a lintel.</summary>
        static void Side(Transform parent, string name, Vector3 mid, bool alongX, bool open, float openW, float openH, float h, Material mat)
        {
            // No two faces share a plane (the user notices flicker): walls start 5 cm into the floor (piers 10 cm),
            // stop 15 cm under the piers' tops, and a lintel stands 2 cm back from the wings' faces and tops.
            float span = Cell - PierS;                         // between the piers
            Vector3 low = mid + Vector3.down * 0.05f; float hw = h + 0.05f;
            if (!open)
            {
                Vector3 size = alongX ? new Vector3(span, hw, WallT) : new Vector3(WallT, hw, span);
                B(parent, name, size, low, mat);
                return;
            }
            float wing = (span - openW) * 0.5f;
            Vector3 axis = alongX ? Vector3.right : Vector3.forward;
            if (wing > 0.05f)
            {
                Vector3 size = alongX ? new Vector3(wing, hw, WallT) : new Vector3(WallT, hw, wing);
                B(parent, name + "_L", size, low - axis * (openW * 0.5f + wing * 0.5f), mat);
                B(parent, name + "_R", size, low + axis * (openW * 0.5f + wing * 0.5f), mat);
            }
            if (h - openH > 0.05f)
            {
                float t = WallT - 0.04f, lh = h - 0.02f - openH;
                Vector3 size = alongX ? new Vector3(openW, lh, t) : new Vector3(t, lh, openW);
                B(parent, name + "_Lintel", size, mid + Vector3.up * openH, mat);
            }
        }

        /// <summary>Light falling through a slit: the shaft itself (visible in the fog), and the glow it leaves on the floor.</summary>
        static void SlitLight(Transform parent, Vector3 top, bool alongX, float length, float width, float h)
        {
            Vector3 dir = Quaternion.Euler(72f, 205f, 0f) * Vector3.forward;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n - 0.5f;
                Vector3 p = top + (alongX ? Vector3.right : Vector3.forward) * (t * (length - 2f));
                Shaft(parent, "Shaft", p, dir, width * 0.55f, h / Mathf.Max(0.3f, -dir.y) * 1.02f, 1f);
            }
            Vector3 floor = top + dir * (h / -dir.y);
            var l = PointLight(parent, "SlitGlow", new Vector3(floor.x, Mathf.Min(h * 0.4f, 6f), floor.z), new Color(0.78f, 0.88f, 0.87f), 4.5f, Mathf.Clamp(h * 1.1f, 12f, 26f));
            l.shadows = LightShadows.None;
        }

        /// <summary>A hall's roof: one slab with two slits, deep beams across, and for the tall ones a diagonal brace (reference A).</summary>
        static void HallRoof(Transform ceil, Transform lights, int k)
        {
            var hh = halls[k];
            Vector3 mn = CellMin(hh.x, hh.z), mx = mn + new Vector3(hh.w * Cell, 0f, hh.d * Cell);
            float h = hh.h;
            bool alongX = hh.w >= hh.d;
            float len = alongX ? mx.z - mn.z : mx.x - mn.x;
            float s1 = len * 0.33f, s2 = len * 0.7f, sw = 1.6f;
            float[] cuts = { 0f, s1 - sw / 2, s1 + sw / 2, s2 - sw / 2, s2 + sw / 2, len };
            for (int i = 0; i < 6; i += 2)
            {
                float c0 = cuts[i] + (i == 0 ? 0.3f : 0f), c1 = cuts[i + 1] - (i + 1 == 5 ? 0.3f : 0f);   // 0.3 m inside the walls all round
                Vector3 a = alongX ? new Vector3(mn.x + 0.3f, h, mn.z + c0) : new Vector3(mn.x + c0, h, mn.z + 0.3f);
                Vector3 b = alongX ? new Vector3(mx.x - 0.3f, h + 1.6f, mn.z + c1) : new Vector3(mn.x + c1, h + 1.6f, mx.z - 0.3f);
                BX(ceil, $"HallRoof{k}_{i}", a, b, tCeil, false, 0.05f);
            }
            foreach (float s in new[] { s1, s2 })
            {
                Vector3 top = alongX ? new Vector3((mn.x + mx.x) * 0.5f, h, mn.z + s) : new Vector3(mn.x + s, h, (mn.z + mx.z) * 0.5f);
                SlitLight(lights, top, alongX, alongX ? mx.x - mn.x : mx.z - mn.z, sw, h);
            }
            // beams under the roof, every 6 m across the hall
            for (float s = 6f; s < len - 1f; s += 6f)
            {
                if (Mathf.Abs(s - s1) < 2f || Mathf.Abs(s - s2) < 2f) continue;
                Vector3 a = alongX ? new Vector3(mn.x + 0.3f, h - 2.2f, mn.z + s - 0.6f) : new Vector3(mn.x + s - 0.6f, h - 2.2f, mn.z + 0.3f);
                Vector3 b = alongX ? new Vector3(mx.x - 0.3f, h, mn.z + s + 0.6f) : new Vector3(mn.x + s + 0.6f, h, mx.z - 0.3f);
                BX(ceil, $"HallBeam{k}_{s:0}", a, b, tCeil, false, 0.08f);
            }
            if (h >= 26f)
            {
                // a colossal brace leaning across the hall, high above the floor
                Vector3 p0 = new Vector3(mn.x + 3f, h * 0.42f, mn.z + 4f), p1 = new Vector3(mx.x - 3f, h - 1f, mx.z - 4f);
                Brace(ceil, $"HallBrace{k}", p0, p1, 3.2f, 2.6f, tPierM);
            }
            var fill = PointLight(lights, $"HallFill{k}", (mn + mx) * 0.5f + Vector3.up * (h * 0.55f), new Color(0.7f, 0.8f, 0.79f), 7f, Mathf.Max(hh.w, hh.d) * Cell * 0.8f);
            fill.shadows = LightShadows.None;
        }

        static void Brace(Transform parent, string name, Vector3 a, Vector3 b, float w, float t, Material mat)
        {
            Vector3 d = b - a; float len = d.magnitude;
            var go = B(parent, name, new Vector3(w, t, len), Vector3.zero, mat, true, 0.12f);
            go.transform.position = (a + b) * 0.5f - Quaternion.LookRotation(d) * new Vector3(0f, t * 0.5f, 0f);
            go.transform.rotation = Quaternion.LookRotation(d);
            // B builds from the bottom centre: shift so the beam's axis runs from a to b
            go.transform.position = (a + b) * 0.5f + go.transform.rotation * new Vector3(0f, -t * 0.5f, 0f);
        }

        static void Probe(Transform parent, string name, Vector3 bottomCentre, Vector3 size, int res, int importance)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.position = bottomCentre + Vector3.up * Mathf.Min(1.7f, size.y * 0.3f);
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Custom;
            p.boxProjection = true;
            p.size = size; p.center = new Vector3(0f, size.y * 0.5f - go.transform.localPosition.y + bottomCentre.y, 0f);
            p.resolution = res; p.importance = importance; p.blendDistance = 2f;
            p.hdr = true; p.shadowDistance = 60f; p.farClipPlane = Mathf.Max(60f, size.magnitude);
            p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = RenderSettings.fogColor;
            thrProbes.Add(p);
        }

        static void BakeProbes()
        {
            foreach (var p in thrProbes)
            {
                if (p == null) continue;
                string path = $"{ThrProbeDir}/{p.name}.exr";
                p.mode = ReflectionProbeMode.Baked;
                if (Lightmapping.BakeReflectionProbe(p, path))
                {
                    AssetDatabase.ImportAsset(path);
                    var tex = AssetDatabase.LoadAssetAtPath<Texture>(path);
                    p.mode = ReflectionProbeMode.Custom;
                    p.customBakedTexture = tex;
                }
                else p.mode = ReflectionProbeMode.Custom;
            }
        }

        // =====================================================================
        // the entrance hall (reference A)
        // =====================================================================
        static void BuildEntranceHall()
        {
            var g = Group("EntranceHall", thrWorld);
            const float x0 = -60f, x1 = 60f, z0 = -110f, z1 = -0.8f, H = 56f;
            // floor, terrace and its broad shallow steps
            BX(g, "Hall_Floor", new Vector3(x0, -1f, z0), new Vector3(x1, 0f, z1), tFloor, true, 0.02f);
            BX(g, "Terrace", new Vector3(x0, 0f, z0), new Vector3(x1, 3f, -90f), tPierM, true, 0.05f);
            Stair(g, "Terrace_Steps", 0f, x1 - x0, -90f, 3f, 6, 0.5f, 2f, 1, tPierM, false, 0f);
            // walls
            BX(g, "Hall_WallW", new Vector3(x0 - 3f, 0f, z0 - 3f), new Vector3(x0, H, z1), tWallA);
            BX(g, "Hall_WallE", new Vector3(x1, 0f, z0 - 3f), new Vector3(x1 + 3f, H, z1), tWallA);
            BX(g, "Hall_WallS", new Vector3(x0, 0f, z0 - 3f), new Vector3(x1, H, z0), tWallB);
            // north wall (shared plane with the maze's south side), with the way in: 8 x 16 m
            BX(g, "Hall_WallN_W", new Vector3(x0, 0f, -2.4f), new Vector3(-4f, H, z1), tWallA);
            BX(g, "Hall_WallN_E", new Vector3(4f, 0f, -2.4f), new Vector3(x1, H, z1), tWallA);
            BX(g, "Hall_WallN_Top", new Vector3(-4f, 16f, -2.4f), new Vector3(4f, H, z1), tWallA);
            // roofs at two levels; a great opening to the east lets the light in
            BX(g, "Roof_South", new Vector3(x0 - 1.5f, 44f, z0 - 1.5f), new Vector3(x1 + 1.5f, 47f, -62f), tCeil, false, 0.1f);
            BX(g, "Roof_North_W", new Vector3(x0 - 1.5f, 52f, -62f), new Vector3(18f, 55f, -1.6f), tCeil, false, 0.1f);
            BX(g, "Roof_North_E1", new Vector3(18f, 52f, -62f), new Vector3(x1 + 1.5f, 55f, -44f), tCeil, false, 0.1f);
            BX(g, "Roof_North_E2", new Vector3(18f, 52f, -14f), new Vector3(x1 + 1.5f, 55f, -1.6f), tCeil, false, 0.1f);
            BX(g, "Roof_Step", new Vector3(x0 - 1.5f, 47f, -64f), new Vector3(x1 + 1.5f, 52f, -60f), tCeil, false, 0.1f);
            // tapered piers (narrow at the foot, wide at the roof) and colossal diagonal braces
            foreach (var p in new[] { new Vector3(-32f, 0f, -70f), new Vector3(28f, 0f, -74f), new Vector3(-30f, 0f, -30f), new Vector3(34f, 0f, -26f) })
            {
                float h = p.z < -62f ? 44f : 52f;
                var m = ThresholdMeshes.Frustum($"Thr_HallPier_{h:0}", 4.5f, 5.5f, 11f, 12f, h);
                var go = new GameObject("HallPier"); go.transform.SetParent(g, false); go.transform.localPosition = p;
                go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = tPierM;
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(4.5f, h, 5.5f); bc.center = new Vector3(0f, h * 0.5f, 0f);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            Brace(g, "Brace_Great", new Vector3(-56f, 4f, -64f), new Vector3(34f, 51f, -8f), 8f, 6f, tPierM);
            Brace(g, "Brace_Cross", new Vector3(57f, 12f, -98f), new Vector3(-22f, 46f, -40f), 5.5f, 4.5f, tPierM);
            Brace(g, "Brace_High", new Vector3(-58f, 30f, -104f), new Vector3(58f, 42f, -30f), 3f, 2.6f, tWallA);
            Brace(g, "Brace_Low", new Vector3(58f, 3f, -40f), new Vector3(20f, 22f, -6f), 4f, 3.4f, tPierM);
            // a second, lower plaza of broad shallow steps toward the way in
            Stair(g, "Plaza_Steps", 0f, 70f, -44f, 1.5f, 3, 0.5f, 3f, 1, tPierM, false, 0f);
            BX(g, "Plaza", new Vector3(-35f, 0f, -54f), new Vector3(35f, 1.5f, -44f), tPierM, true, 0.05f);
            Stair(g, "Plaza_StepsUp", 0f, 70f, -54f, 1.5f, 3, 0.5f, 3f, -1, tPierM, false, 0f);

            // The light: a broad cold glow through the opening, shafts in the fog, a little fill, the way in faintly lit.
            var key = new GameObject("Hall_KeyLight").AddComponent<Light>();
            key.transform.SetParent(g, false);
            key.type = LightType.Spot; key.color = new Color(0.82f, 0.92f, 0.9f); key.intensity = 140f; key.range = 140f;
            key.spotAngle = 95f; key.innerSpotAngle = 40f; key.shadows = LightShadows.Soft;
            key.transform.position = new Vector3(40f, 54f, -28f); key.transform.rotation = Quaternion.LookRotation(new Vector3(-28f, -54f, -30f));
            for (int i = 0; i < 5; i++)
                Shaft(g, "Hall_Shaft", new Vector3(24f + i * 6f, 53f, -40f + i * 5f), new Vector3(-0.42f, -0.8f, -0.42f), 7f, 80f, 1f);
            var fill = PointLight(g, "Hall_Fill", new Vector3(0f, 18f, -60f), new Color(0.6f, 0.7f, 0.69f), 9f, 100f); fill.shadows = LightShadows.None;
            var way = PointLight(g, "Hall_WayIn", new Vector3(0f, 8f, -6f), new Color(0.75f, 0.84f, 0.83f), 1.6f, 26f); way.shadows = LightShadows.None;
            Probe(g, "Probe_EntranceHall", new Vector3(0f, 0f, -55f), new Vector3(120f, 52f, 110f), 256, 2);
            var rv = new GameObject("Reverb_Hall"); rv.transform.SetParent(g, false); rv.transform.position = new Vector3(0f, 20f, -55f);
            var rz = rv.AddComponent<AudioReverbZone>(); rz.minDistance = 70f; rz.maxDistance = 95f; rz.reverbPreset = AudioReverbPreset.Hangar;
        }

        // =====================================================================
        // the halls: what is in them (parkour, crawl spaces, hiding gaps, fragments)
        // =====================================================================
        static bool HallGapVertex(int x, int z) => (x == 8 && z == 1) || (x == 9 && z == 2) || (x == 13 && z == 12) || (x == 2 && z == 10);

        static void BuildHallFeatures()
        {
            var g = Group("HallFeatures", thrWorld);
            // Colonnade (hall 0): twin piers with a gap to stand in, and the first fragment in plain sight on a plinth.
            TwinPiers(g, 8, 1, true, halls[0].h);
            TwinPiers(g, 9, 2, false, halls[0].h);
            Plinth(g, CellMin(9, 1) + new Vector3(8.6f, 0f, 3.4f), 0);

            // West hall (hall 1): a raised walk along the west wall, reached by steps, broken by two gaps; the second
            // fragment at its far end.
            {
                Vector3 mn = CellMin(1, 2);
                float wx0 = mn.x + 1.3f, wx1 = mn.x + 4.1f;
                for (int s = 0; s < 3; s++)
                    BX(g, $"WestStep{s}", new Vector3(wx0, 0f, mn.z + 2.4f + s * 2.2f), new Vector3(wx1, 0.85f * (s + 1), mn.z + 4.6f + s * 2.2f), tPierM, true, 0.05f);
                float zStart = mn.z + 9f, zEnd = mn.z + 3 * Cell - 1.4f;
                float[] gaps = { zStart + 9f, zStart + 19f };
                float zc = zStart;
                foreach (float gp in gaps) { WalkSlab(g, wx0, wx1, zc, gp, 3.4f); zc = gp + 2.6f; }
                WalkSlab(g, wx0, wx1, zc, zEnd, 3.4f);
                Plinth(g, new Vector3((wx0 + wx1) * 0.5f, 3.4f, zEnd - 1.4f), 1, 0.6f);
                CrawlSpace(g, CellMin(2, 4), true, true);    // and a crawl space in its north-east corner
            }

            // East hall (hall 2): a crawl space in a corner.
            CrawlSpace(g, CellMin(14, 3), true, false);

            // The long middle hall (hall 3): two crawl spaces; the third fragment deep inside one of them.
            var crawl = CrawlSpace(g, CellMin(5, 6), false, false);
            CrawlSpace(g, CellMin(8, 7), true, true);
            if (crawl != null) Plinth(g, crawl.deep.position + new Vector3(0.6f, 0f, 0.6f), 2, 0.12f);

            // East (hall 4): a hollow iron plinth in the hall's far corner: loud to walk on, louder to land on.
            // Low enough to jump onto (0.9 m). The fifth fragment on top.
            {
                Vector3 mn = CellMin(14, 10);
                const float s = 4.4f, top = 0.9f;
                float x0 = mn.x + Cell - 1.3f - s, z0 = mn.z + Cell - 1.3f - s;
                var plate = BX(g, "IronPlinth_Top", new Vector3(x0, top - 0.08f, z0), new Vector3(x0 + s, top, z0 + s), tIronT, true, 0.015f);
                plate.AddComponent<SurfaceAcoustics>().loudness = 2.2f;
                BX(g, "IronPlinth_S", new Vector3(x0, 0f, z0), new Vector3(x0 + s, top - 0.08f, z0 + 0.04f), tIronT, true, 0.005f);
                BX(g, "IronPlinth_N", new Vector3(x0, 0f, z0 + s - 0.04f), new Vector3(x0 + s, top - 0.08f, z0 + s), tIronT, true, 0.005f);
                BX(g, "IronPlinth_W", new Vector3(x0, 0f, z0 + 0.04f), new Vector3(x0 + 0.04f, top - 0.08f, z0 + s - 0.04f), tIronT, true, 0.005f);
                BX(g, "IronPlinth_E", new Vector3(x0 + s - 0.04f, 0f, z0 + 0.04f), new Vector3(x0 + s, top - 0.08f, z0 + s - 0.04f), tIronT, true, 0.005f);
                foreach (var go in new[] { "IronPlinth_S", "IronPlinth_N", "IronPlinth_W", "IronPlinth_E" }) { var t = g.Find(go); if (t) t.gameObject.AddComponent<SurfaceAcoustics>().loudness = 2.2f; }
                Plinth(g, new Vector3(x0 + s * 0.5f, top, z0 + s * 0.5f), 4, 0.12f);
            }

            // North-west (hall 5): a climb of stone blocks rising round a point where a column would stand; the sixth
            // fragment at the top (4.25 m).
            {
                Vector3 v = MOrigin + new Vector3(2 * Cell, 0f, 10 * Cell);
                float[][] ledges = { new[] { 2.6f, -0.9f, 0.85f }, new[] { 2.6f, 1.6f, 1.7f }, new[] { 0.3f, 2.8f, 2.55f }, new[] { -2.2f, 2.6f, 3.4f }, new[] { -2.8f, 0.0f, 4.25f } };
                foreach (var l in ledges) B(g, "ClimbBlock", new Vector3(1.8f, l[2], 1.8f), v + new Vector3(l[0], 0f, l[1]), tPierM, true, 0.05f);
                Plinth(g, v + new Vector3(-2.8f, 4.25f, 0f), 5, 0.5f);
            }

            // North-east (hall 7): twin piers to hide between; the last fragment on a plinth behind them.
            TwinPiers(g, 13, 12, true, halls[7].h);
            Plinth(g, CellMin(12, 12) + new Vector3(Cell - 3.4f, 0f, 3.2f), 6);

            // The fourth fragment: at the back of a deep recess in the middle of the maze (made with the alcoves).
        }

        static GameObject WalkSlab(Transform g, float x0, float x1, float z0, float z1, float top)
        {
            var s = BX(g, "WestWalk", new Vector3(x0, top - 0.5f, z0), new Vector3(x1, top, z1), tPierM, true, 0.05f);
            B(g, "WestWalkPost", new Vector3(0.8f, top - 0.5f, 0.8f), new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), tPierM, true, 0.05f);
            return s;
        }

        /// <summary>A fragment on a low stone block (or on the given surface when `plinthH` is small).</summary>
        static void Plinth(Transform g, Vector3 at, int k, float plinthH = 0.9f)
        {
            if (plinthH > 0.2f) B(g, $"Plinth_{k}", new Vector3(0.7f, plinthH, 0.7f), at, tPierM, true, 0.04f);
            var f = new GameObject($"Fragment_{k}_{FragmentShapes.Names[k]}");
            f.transform.SetParent(g, false);
            f.transform.position = at + Vector3.up * plinthH;
            var vis = new GameObject("Visual"); vis.transform.SetParent(f.transform, false); vis.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            vis.AddComponent<MeshFilter>().sharedMesh = ThresholdMeshes.Fragment(k);
            var mr = vis.AddComponent<MeshRenderer>(); mr.sharedMaterial = mFrag;
            var lg = new GameObject("Glow"); lg.transform.SetParent(f.transform, false); lg.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 1.8f; l.range = 5f; l.shadows = LightShadows.None;
            var fr = f.AddComponent<ThresholdFragment>();
            fr.index = k; fr.visual = vis.transform; fr.glow = l; fr.focus = vis.transform; fr.reach = 3.2f;
            thrFrags[k] = fr;
        }

        /// <summary>
        /// Two massive piers with a gap between them a body wide, at a hall's vertex: stand in the middle and you are
        /// out of reach from either end. The stalker feels in from the end nearer its walk.
        /// </summary>
        static void TwinPiers(Transform g, int vx, int vz, bool alongX, float h)
        {
            Vector3 v = MOrigin + new Vector3(vx * Cell, 0f, vz * Cell);
            const float len = 5.2f, thick = 2.6f, gap = 1.25f;
            Vector3 along = alongX ? Vector3.right : Vector3.forward, across = alongX ? Vector3.forward : Vector3.right;
            Vector3 size = alongX ? new Vector3(len, h, thick) : new Vector3(thick, h, len);
            B(g, "TwinPier_A", size, v + across * (gap * 0.5f + thick * 0.5f), tPierM);
            B(g, "TwinPier_B", size, v - across * (gap * 0.5f + thick * 0.5f), tPierM);
            BX(g, "TwinPier_Lintel", v - across * (gap * 0.5f + 0.01f) - along * len * 0.5f + Vector3.up * 3.4f, v + across * (gap * 0.5f + 0.01f) + along * len * 0.5f + Vector3.up * (h + 0.3f), tPierM, true, 0.04f);
            var spot = MakeSpot(g, $"Gap_{vx}_{vz}", v - along * (len * 0.5f + 0.8f), v, along,
                new Bounds(v + Vector3.up * 1.4f, (alongX ? new Vector3(len, 2.8f, gap) : new Vector3(gap, 2.8f, len))), true);
        }

        /// <summary>
        /// A raised slab on four legs in a hall corner (the quadrant toward the hall's outer corner, clear of the
        /// cross the stalker walks): 1.2 m of clearance beneath, so only a crouching body fits. Its top is a step for
        /// the parkour. Returns the hiding spot under it.
        /// </summary>
        static HidingSpot CrawlSpace(Transform g, Vector3 cellMin, bool east, bool north)
        {
            const float size = 4.6f, clear = 1.2f;
            float x0 = east ? cellMin.x + Cell - 1.3f - size : cellMin.x + 1.3f, z0 = north ? cellMin.z + Cell - 1.3f - size : cellMin.z + 1.3f;
            Vector3 c = new Vector3(x0 + size * 0.5f, 0f, z0 + size * 0.5f);
            BX(g, "CrawlSlab", new Vector3(x0, clear, z0), new Vector3(x0 + size, clear + 0.35f, z0 + size), tPierM, true, 0.04f);
            foreach (var o in new[] { new Vector3(-1f, 0, -1f), new Vector3(1f, 0, -1f), new Vector3(-1f, 0, 1f), new Vector3(1f, 0, 1f) })
                B(g, "CrawlLeg", new Vector3(0.45f, clear, 0.45f), c + new Vector3(o.x * (size * 0.5f - 0.3f), 0f, o.z * (size * 0.5f - 0.3f)), tPierM, true, 0.03f);
            B(g, "CrawlStep", new Vector3(1.6f, 0.75f, 1.6f), c + new Vector3(east ? -size * 0.5f - 0.9f : size * 0.5f + 0.9f, 0f, north ? size * 0.5f - 1f : -size * 0.5f + 1f), tPierM, true, 0.04f);
            // the stalker comes at it from the side facing the cell's centre
            Vector3 toCentre = new Vector3(cellMin.x + Cell * 0.5f, 0f, cellMin.z + Cell * 0.5f) - c;
            Vector3 dir = Mathf.Abs(toCentre.x) > Mathf.Abs(toCentre.z) ? new Vector3(Mathf.Sign(toCentre.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(toCentre.z));
            Vector3 mouth = c + dir * (size * 0.5f + 0.6f);
            return MakeSpot(g, "CrawlSpace", mouth, c, -dir, new Bounds(c + Vector3.up * 0.6f, new Vector3(size - 0.4f, 1.2f, size - 0.4f)), false);
        }

        static HidingSpot MakeSpot(Transform g, string name, Vector3 mouth, Vector3 deep, Vector3 inward, Bounds inside, bool interactive)
        {
            var go = new GameObject(name); go.transform.SetParent(g, false); go.transform.position = mouth;
            var m = new GameObject("Mouth"); m.transform.SetParent(go.transform, false); m.transform.position = mouth;
            var d = new GameObject("Deep"); d.transform.SetParent(go.transform, false); d.transform.position = deep;
            var f = new GameObject("Focus"); f.transform.SetParent(go.transform, false); f.transform.position = mouth + inward.normalized * 0.9f + Vector3.up * 1.3f;
            var s = go.AddComponent<HidingSpot>();
            s.mouth = m.transform; s.deep = d.transform; s.inside = inside; s.interactive = interactive; s.focus = f.transform; s.reach = 2.6f;
            thrSpots.Add(s);
            return s;
        }

        // =====================================================================
        // alcoves (recesses to hide in) and the loose slabs
        // =====================================================================
        /// <summary>
        /// Recesses against closed walls in ordinary cells, spread over the maze: most deep enough to be out of
        /// reach at the back, some shallow (exposed if the stalker feels in). Off the walker's cross, between a pier
        /// and the middle of the side. One deep recess in the middle of the maze holds the fourth fragment.
        /// </summary>
        static void BuildHidingAlcoves()
        {
            var g = Group("Alcoves", thrWorld);
            int made = 0; bool keyPlaced = false;
            for (int z = 1; z < MD; z++)
                for (int x = 0; x < MW; x++)
                {
                    int i = CI(x, z);
                    if (cellHall[i] >= 0 || (x * 5 + z * 3) % 7 != 0) continue;
                    if (SlabCell(x, z)) continue;   // a loose slab leans here
                    // a closed side: south, north, west, east
                    var sides = new List<int>();
                    if (z > 0 && !openZ[i - MW]) sides.Add(0);
                    if (z < MD - 1 && !openZ[i]) sides.Add(1);
                    if (x > 0 && !openX[i - 1]) sides.Add(2);
                    if (x < MW - 1 && !openX[i]) sides.Add(3);
                    if (sides.Count == 0) continue;
                    int side = sides[(x + z) % sides.Count];
                    bool deep = made % 3 != 2;
                    var spot = Alcove(g, x, z, side, deep, (x + z) % 2 == 0 ? 1 : -1);
                    made++;
                    if (!keyPlaced && deep && z >= 6 && z <= 9 && x >= 2 && x <= 12)
                    {
                        Plinth(g, spot.deep.position - spot.Direction * 0.0f, 3, 0.12f);
                        keyPlaced = true;
                    }
                }
            if (!keyPlaced) Debug.LogError("[threshold] no deep alcove for the fourth fragment");
        }

        static HidingSpot Alcove(Transform g, int x, int z, int side, bool deep, int offsetSign)
        {
            Vector3 c = CellCentre(x, z);
            // inward = from the wall toward the cell centre; along = the wall direction
            Vector3 inward = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left;
            Vector3 along = new Vector3(inward.z, 0f, -inward.x);
            Vector3 wallFace = c - inward * (Cell * 0.5f - WallT * 0.5f);
            float D = deep ? 3.4f : 1.8f, inner = 1.5f, fin = 0.5f, roof = 2.7f;
            Vector3 mid = wallFace + along * (3.2f * offsetSign);
            Vector3 finA = mid + along * (inner * 0.5f + fin * 0.5f) + inward * (D * 0.5f), finB = mid - along * (inner * 0.5f + fin * 0.5f) + inward * (D * 0.5f);
            Vector3 finSize = side <= 1 ? new Vector3(fin, roof, D) : new Vector3(D, roof, fin);   // the roof sits on the fins, 2 cm proud all round
            var mat = RegionWall(z, x);
            B(g, $"AlcoveFin_{x}_{z}_a", finSize, finA, mat, true, 0.04f);
            B(g, $"AlcoveFin_{x}_{z}_b", finSize, finB, mat, true, 0.04f);
            Vector3 roofSize = side <= 1 ? new Vector3(inner + 2 * fin + 0.04f, 0.7f, D + 0.02f) : new Vector3(D + 0.02f, 0.7f, inner + 2 * fin + 0.04f);
            B(g, $"AlcoveRoof_{x}_{z}", roofSize, mid + inward * (D * 0.5f + 0.01f) + Vector3.up * roof, mat, true, 0.04f);
            Vector3 mouth = mid + inward * (D + 0.6f);
            Vector3 deepP = mid + inward * 0.5f;
            var box = new Bounds(mid + inward * (D * 0.5f) + Vector3.up * 1.3f, side <= 1 ? new Vector3(inner, 2.6f, D) : new Vector3(D, 2.6f, inner));
            var s = MakeSpot(g, $"Alcove_{x}_{z}{(deep ? "" : "_shallow")}", mouth, deepP, -inward, box, true);
            return s;
        }

        static readonly int[][] SlabCells = { new[] { 4, 4 }, new[] { 11, 6 }, new[] { 15, 10 }, new[] { 3, 12 }, new[] { 10, 1 } };
        static bool SlabCell(int x, int z) { foreach (var c in SlabCells) if (c[0] == x && c[1] == z) return true; return false; }

        static void BuildLooseSlabs()
        {
            var g = Group("LooseSlabs", thrWorld);
            var at = SlabCells;
            for (int k = 0; k < at.Length; k++)
            {
                int x = at[k][0], z = at[k][1], i = CI(x, z);
                int side = -1;
                if (z > 0 && !openZ[i - MW]) side = 0; else if (z < MD - 1 && !openZ[i]) side = 1; else if (x > 0 && !openX[i - 1]) side = 2; else if (x < MW - 1 && !openX[i]) side = 3;
                if (side < 0) continue;
                Vector3 inward = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.right : Vector3.left;
                Vector3 along = new Vector3(inward.z, 0f, -inward.x);
                Vector3 c = CellCentre(x, z);
                Vector3 foot = c - inward * (Cell * 0.5f - WallT * 0.5f - 0.6f) - along * 2.6f;
                var root = new GameObject($"LooseSlab_{k}"); root.transform.SetParent(g, false); root.transform.position = foot;
                root.transform.rotation = Quaternion.LookRotation(inward);
                var pivot = new GameObject("Pivot"); pivot.transform.SetParent(root.transform, false); pivot.transform.localPosition = new Vector3(0.55f, 0f, 0f);
                var slab = B(pivot.transform, "Slab", new Vector3(1.1f, 4.6f, 0.4f), new Vector3(-0.55f, 0f, 0f), RegionWall(z, x), true, 0.05f, default, true);
                pivot.transform.localRotation = Quaternion.Euler(0f, 0f, 3f);    // leaning, as if it could go
                var dust = MakeDust(root.transform, new Vector3(-2.3f, 0.2f, 0f));
                var ls = root.AddComponent<LooseSlab>();
                ls.index = k; ls.slab = pivot.transform; ls.fallAxis = Vector3.forward; ls.fallAngle = 84f; ls.reach = 3f;
                var f = new GameObject("Focus"); f.transform.SetParent(root.transform, false); f.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                ls.focus = f.transform;
                thrSlabs.Add(ls);
            }
        }

        static ParticleSystem MakeDust(Transform parent, Vector3 local)
        {
            var go = new GameObject("Dust"); go.transform.SetParent(parent, false); go.transform.localPosition = local;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 2.2f); main.startColor = new Color(0.62f, 0.64f, 0.62f, 0.18f);
            main.gravityModifier = -0.02f; main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(4.6f, 0.4f, 1.2f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mMote; r.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // =====================================================================
        // the way out: the gate, the narrowing corridor, the door
        // =====================================================================
        static EscapeGate BuildWayOut()
        {
            var g = Group("WayOut", thrWorld);
            float zN = MD * Cell;                 // 168: the maze's north side
            // the gate: a slab filling the opening (8 x 14 m) in the north side of cell (8, 13)
            var gateRoot = new GameObject("EscapeGate"); gateRoot.transform.SetParent(g, false);
            var slab = B(gateRoot.transform, "GateSlab", new Vector3(8.4f, 14.3f, 1.2f), new Vector3(0f, 0f, zN), tPierM, true, 0.06f, default, true);
            var gate = gateRoot.AddComponent<EscapeGate>(); gate.slab = slab.transform; gate.sink = 14.6f; gate.seconds = 9f;

            // the corridor: segments stepping down in width and height (from the maze's scale to a person's)
            float[] widths = { 8f, 6.4f, 5f, 3.8f, 2.8f, 2.2f }, heights = { 14f, 11f, 8.5f, 6.2f, 4.4f, 2.9f };
            float z = zN + 0.8f, segL = 10f;
            for (int s = 0; s < widths.Length; s++)
            {
                float w = widths[s], h = heights[s], zA = z, zB = z + segL;
                BX(g, $"WayFloor{s}", new Vector3(-w / 2 - 0.5f, -1f, zA), new Vector3(w / 2 + 0.5f, 0f, zB), tFloor, true, 0.02f);
                BX(g, $"WayWallW{s}", new Vector3(-w / 2 - 2f, -0.05f, zA), new Vector3(-w / 2, h + 0.9f, zB), tWallA);
                BX(g, $"WayWallE{s}", new Vector3(w / 2, -0.05f, zA), new Vector3(w / 2 + 2f, h + 0.9f, zB), tWallA);
                BX(g, $"WayCeil{s}", new Vector3(-w / 2 - 1.8f, h, zA + 0.02f), new Vector3(w / 2 + 1.8f, h + 1f, zB - 0.02f), tCeil, false, 0.05f);
                // the frame where it steps in: the next segment's face
                if (s + 1 < widths.Length)
                {
                    float w2 = widths[s + 1], h2 = heights[s + 1];
                    BX(g, $"WayStepW{s}", new Vector3(-w / 2 - 0.01f, 0f, zB - 0.8f), new Vector3(-w2 / 2, h + 0.01f, zB), tPierM, true, 0.03f);
                    BX(g, $"WayStepE{s}", new Vector3(w2 / 2, 0f, zB - 0.8f), new Vector3(w / 2 + 0.01f, h + 0.01f, zB), tPierM, true, 0.03f);
                    BX(g, $"WayStepTop{s}", new Vector3(-w2 / 2, h2, zB - 0.8f), new Vector3(w2 / 2, h + 0.01f, zB), tPierM, false, 0.03f);
                }
                z = zB;
            }
            // a last cold slit early on, then only the light from the door ahead
            var l = PointLight(g, "WayLight", new Vector3(0f, 9f, zN + 6f), new Color(0.7f, 0.8f, 0.8f), 1.2f, 22f); l.shadows = LightShadows.None;
            Probe(g, "Probe_WayOut", new Vector3(0f, 0f, zN + 30f), new Vector3(8f, 14f, 60f), 128, 1);
            return gate;
        }

        /// <summary>
        /// The door at the end of the way out (z 229.5): an ordinary steel door in teal, standing open into a narrow
        /// painted passage that turns into room 380. Out of place at the end of all that stone.
        /// </summary>
        static EscapeDoor BuildEscapeDoor(out Bounds room)
        {
            var g = Group("TheDoor", thrWorld);
            const float zW = 228.8f, zWall2 = 229.8f;     // the end wall
            const float dw = 1.0f, dh = 2.1f;
            // end wall with a door opening (1.1 x 2.18), and a stone sill under it
            BX(g, "DoorSill", new Vector3(-0.55f, -1f, zW), new Vector3(0.55f, 0f, zWall2), tFloor, true, 0.01f);
            BX(g, "EndWall_W", new Vector3(-3f, 0f, zW), new Vector3(-0.55f, 5f, zWall2), tWallA);
            BX(g, "EndWall_E", new Vector3(0.55f, 0f, zW), new Vector3(3f, 5f, zWall2), tWallA);
            BX(g, "EndWall_Top", new Vector3(-0.55f, 2.18f, zW), new Vector3(0.55f, 5f, zWall2), tWallA);
            // frame (teal steel), proud of the wall on the vestibule side
            DoorFrame(g, "EscapeFrame", new Vector3(0f, 0f, zWall2), 1.1f, 2.18f, true);
            // the leaf, hinged on the west jamb, standing open into the passage
            var hinge = new GameObject("Hinge"); hinge.transform.SetParent(g, false); hinge.transform.position = new Vector3(-0.53f, 0f, zWall2 - 0.06f);
            var leaf = Leaf(hinge.transform, dw, dh);
            var door = hinge.AddComponent<EscapeDoor>();
            door.leaf = hinge.transform; door.openAngle = -88f;
            var f = new GameObject("Focus"); f.transform.SetParent(g, false); f.transform.position = new Vector3(0.3f, 1.05f, zWall2 + 0.05f);
            door.focus = f.transform; door.reach = 2.6f;
            door.beyond = new Bounds(new Vector3(0f, 1.5f, zWall2 + 2.6f), new Vector3(2.2f, 3f, 2.6f));
            door.dust = MakeDust(g, Vector3.zero); door.dust.transform.position = new Vector3(0f, 2.2f, zWall2 + 0.3f);
            { var sh = door.dust.shape; sh.scale = new Vector3(1.2f, 0.2f, 0.3f); var main = door.dust.main; main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.7f); main.gravityModifier = 0.05f; }

            // the passage: painted block, ordinary, one fluorescent batten
            const float px = 1.1f, pz0 = zWall2, pz1 = 239.75f, ph = 2.9f;
            BX(g, "Passage_Floor", new Vector3(-px - 0.3f, -1f, pz0), new Vector3(px + 0.3f, 0f, pz1), tFloorRoom, true, 0.01f);
            BX(g, "Passage_WallW", new Vector3(-px - 0.25f, 0f, pz0), new Vector3(-px, ph + 0.25f, pz1), tBlock, true, 0.01f);
            BX(g, "Passage_WallE", new Vector3(px, 0f, pz0), new Vector3(px + 0.25f, ph + 0.25f, pz1), tBlock, true, 0.01f);
            BX(g, "Passage_Ceil", new Vector3(-px - 0.2f, ph, pz0 + 0.02f), new Vector3(px + 0.2f, ph + 0.3f, pz1 - 0.02f), tRoomCeil, false, 0.01f);
            BX(g, "Passage_DoorWall", new Vector3(-px, 2.18f, zWall2 - 0.01f), new Vector3(px, ph, zWall2 + 0.2f), tBlock, false, 0.01f);
            BX(g, "Passage_DoorWallW", new Vector3(-px, 0f, zWall2 - 0.01f), new Vector3(-0.61f, 2.18f, zWall2 + 0.2f), tBlock, true, 0.01f);
            BX(g, "Passage_DoorWallE", new Vector3(0.61f, 0f, zWall2 - 0.01f), new Vector3(px, 2.18f, zWall2 + 0.2f), tBlock, true, 0.01f);
            var lamp = Batten(g, "Passage_Batten", new Vector3(0f, ph, 235f), 1.2f, 0.75f, 5.5f);
            door.flicker = new[] { lamp };
            Probe(g, "Probe_Passage", new Vector3(0f, 0f, (pz0 + pz1) * 0.5f), new Vector3(px * 2f, ph, pz1 - pz0), 128, 2);

            room = new Bounds(new Vector3(0f, 1.6f, 244f), new Vector3(8.4f, 3.2f, 8f));
            return door;
        }

        static void DoorFrame(Transform g, string name, Vector3 bottomCentreFace, float outerW, float outerH, bool facePlusZ)
        {
            // jambs and head, 6 cm face, 12 cm deep, standing 2 cm proud of the wall face
            float face = 0.06f, depth = 0.12f, proud = 0.02f;
            float zc = bottomCentreFace.z + (facePlusZ ? proud - depth * 0.5f : -proud + depth * 0.5f);
            var root = new GameObject(name); root.transform.SetParent(g, false);
            B(root.transform, "JambL", new Vector3(face, outerH, depth), new Vector3(bottomCentreFace.x - outerW * 0.5f + face * 0.5f, 0f, zc), tTeal, true, 0.008f);
            B(root.transform, "JambR", new Vector3(face, outerH, depth), new Vector3(bottomCentreFace.x + outerW * 0.5f - face * 0.5f, 0f, zc), tTeal, true, 0.008f);
            B(root.transform, "Head", new Vector3(outerW - 2f * face, face, depth), new Vector3(bottomCentreFace.x, outerH - face, zc), tTeal, true, 0.008f);
        }

        /// <summary>A flush steel door leaf with a lever handle on the right and two hinges on the left (pivot at the hinge edge).</summary>
        static GameObject Leaf(Transform hinge, float w, float h)
        {
            var leaf = B(hinge, "Leaf", new Vector3(w, h, 0.045f), new Vector3(w * 0.5f + 0.015f, 0.008f, 0f), tTeal, true, 0.006f, default, true);
            // lever handles on both faces
            foreach (float side in new[] { 1f, -1f })
            {
                var rose = new GameObject("Rose"); rose.transform.SetParent(leaf.transform, false);
                rose.transform.localPosition = new Vector3(w * 0.5f - 0.08f, 1.04f - 0.008f, side * 0.0225f);
                rose.transform.localRotation = Quaternion.Euler(side * 90f, 0f, 0f);
                rose.AddComponent<MeshFilter>().sharedMesh = ThresholdMeshes.Cylinder("Thr_Rose", 0.028f, 0.012f);
                rose.AddComponent<MeshRenderer>().sharedMaterial = tSteel;
                var lever = B(leaf.transform, "Lever", new Vector3(0.13f, 0.018f, 0.018f), new Vector3(w * 0.5f - 0.08f - 0.06f, 1.04f - 0.017f, side * 0.06f), tSteel, false, 0.006f, default, true);
                var neck = B(leaf.transform, "LeverNeck", new Vector3(0.018f, 0.018f, 0.045f), new Vector3(w * 0.5f - 0.08f, 1.04f - 0.017f, side * 0.04f), tSteel, false, 0.005f, default, true);
            }
            foreach (float y in new[] { 0.25f, h - 0.3f })
            {
                var hg = new GameObject("Hinge"); hg.transform.SetParent(leaf.transform, false);
                hg.transform.localPosition = new Vector3(-w * 0.5f - 0.005f, y, 0.02f);
                hg.AddComponent<MeshFilter>().sharedMesh = ThresholdMeshes.Cylinder("Thr_HingeKnuckle", 0.011f, 0.11f);
                hg.AddComponent<MeshRenderer>().sharedMaterial = tSteel;
            }
            return leaf;
        }

        /// <summary>A twin-tube fluorescent batten under a ceiling (y = ceiling), running along Z. Returns its main light.</summary>
        static Light Batten(Transform g, string name, Vector3 ceilingCentre, float length, float lightIntensity, float range)
        {
            var root = new GameObject(name); root.transform.SetParent(g, false); root.transform.position = ceilingCentre;
            B(root.transform, "Housing", new Vector3(0.12f, 0.045f, length + 0.06f), new Vector3(0f, -0.045f, 0f), tHousing, false, 0.01f, default, false, false);
            foreach (float x in new[] { -0.03f, 0.03f })
            {
                var tube = new GameObject("Tube"); tube.transform.SetParent(root.transform, false);
                tube.transform.localPosition = new Vector3(x, -0.062f, -length * 0.5f);
                tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tube.AddComponent<MeshFilter>().sharedMesh = ThresholdMeshes.Cylinder("Thr_Tube", 0.0135f, length);
                var mr = tube.AddComponent<MeshRenderer>(); mr.sharedMaterial = tTube; mr.shadowCastingMode = ShadowCastingMode.Off;
                foreach (float e in new[] { -1f, 1f })
                    B(root.transform, "Holder", new Vector3(0.05f, 0.03f, 0.03f), new Vector3(x, -0.075f, e * (length * 0.5f + 0.015f)), tHousing, false, 0.005f, default, false, false);
            }
            var lgo = new GameObject("Light"); lgo.transform.SetParent(root.transform, false); lgo.transform.localPosition = new Vector3(0f, -0.09f, 0f);
            lgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Spot; l.spotAngle = 168f; l.innerSpotAngle = 110f; l.range = range; l.intensity = lightIntensity * 8f;
            l.color = new Color(0.94f, 0.97f, 1f); l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f; l.shadowNearPlane = 0.12f;
            root.AddComponent<FluorescentHum>();
            return l;
        }

        // =====================================================================
        // room 380 (reference B)
        // =====================================================================
        /// <summary>
        /// x -4.2..4.2, z 240..248, 3.3 m to the ceiling. Five teal doors in the back wall (z 248) left of centre,
        /// as in the reference; 380 painted across the right wall (x 4.2), the 3 nearest the back corner; one twin-tube
        /// batten down the middle of the ceiling; a polished floor; the passage comes in through the front wall
        /// (the one the reference is seen from). Nothing else.
        /// </summary>
        static void BuildRoom380()
        {
            var g = Group("Room380", thrWorld);
            const float x0 = -4.2f, x1 = 4.2f, z0 = 240f, z1 = 248f, H = 3.3f, T = 0.25f;
            BX(g, "Floor", new Vector3(x0 - T, -1f, z0 - T), new Vector3(x1 + T, 0f, z1 + T), tFloorRoom, true, 0.01f);
            BX(g, "Ceiling", new Vector3(x0 - T, H, z0 - T), new Vector3(x1 + T, H + 0.3f, z1 + T), tRoomCeil, false, 0.01f);
            BX(g, "Wall_Back", new Vector3(x0 - T, 0f, z1), new Vector3(x1 + T, H, z1 + T), tBrick, true, 0.005f);
            BX(g, "Wall_Left", new Vector3(x0 - T, 0f, z0), new Vector3(x0, H, z1), tBrick, true, 0.005f);
            // the right wall: its brick is the one textured wall (380); the box stands 1 cm behind that face
            BX(g, "Wall_Right", new Vector3(x1 + 0.01f, 0f, z0), new Vector3(x1 + T, H, z1), tBrick, true, 0.005f);
            {
                const float wallW = z1 - z0, wallH = H;
                ThresholdTextures.Wall380(wallW, wallH, 0.75f, 1.12f, 1.82f, out var a, out var n, out var m);
                tWall380 = ThrMat("Thr_Brick_380", mm => Surface(mm, a, n, m, Color.white, Vector2.one, 1f, 1f, null, 1f));
                var q = new GameObject("Wall_380"); q.transform.SetParent(g, false);
                q.transform.position = new Vector3(x1, 0f, (z0 + z1) * 0.5f);
                q.transform.rotation = Quaternion.Euler(0f, 90f, 0f);    // faces -X; its u runs from the back corner toward the front
                q.AddComponent<MeshFilter>().sharedMesh = ThresholdMeshes.WallQuad("Thr_Wall380_Quad", wallW, wallH);
                q.AddComponent<MeshRenderer>().sharedMaterial = tWall380;
                GameObjectUtility.SetStaticEditorFlags(q, StaticEditorFlags.BatchingStatic);
            }
            // the front wall, with the passage's opening (no door)
            BX(g, "Wall_Front_W", new Vector3(x0 - T, 0f, z0 - T), new Vector3(-1.1f, H, z0), tBrick, true, 0.005f);
            BX(g, "Wall_Front_E", new Vector3(1.1f, 0f, z0 - T), new Vector3(x1 + T, H, z0), tBrick, true, 0.005f);
            BX(g, "Wall_Front_Top", new Vector3(-1.1f, 2.4f, z0 - T), new Vector3(1.1f, H, z0), tBrick, true, 0.005f);
            // a thin skirting shadow line where wall meets floor is left to the light; the reference has none.

            // five doors, left of centre: frames 1.06 wide, 0.45 apart, the first 0.38 from the left corner
            float fw = 1.06f, gap = 0.45f, start = x0 + 0.38f;
            for (int k = 0; k < 5; k++)
            {
                float cx = start + fw * 0.5f + k * (fw + gap);
                var d = new GameObject($"Door_{k + 1}"); d.transform.SetParent(g, false);
                DoorFrame(d.transform, "Frame", new Vector3(cx, 0f, z1), fw, 2.2f, false);
                var hinge = new GameObject("Hinge"); hinge.transform.SetParent(d.transform, false);
                hinge.transform.position = new Vector3(cx - 0.47f, 0f, z1 - 0.012f);
                hinge.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.identity;
                // the leaf faces the room (-Z): built in the hinge's frame, mirrored so the handle is on the right as seen
                hinge.transform.rotation = Quaternion.identity;
                var leaf = Leaf(hinge.transform, 0.92f, 2.12f);
                leaf.transform.localPosition = new Vector3(0.475f, 0.008f, 0.0265f);   // leaf face 8 mm proud of the wall, 12 mm behind the frame
                var sd = d.AddComponent<SealedDoor>();
                var f = new GameObject("Focus"); f.transform.SetParent(d.transform, false); f.transform.position = new Vector3(cx + 0.38f, 1.04f, z1 - 0.06f);
                sd.focus = f.transform; sd.reach = 2.2f;
            }

            // the fluorescent batten: down the middle, toward the back
            var main = Batten(g, "Batten", new Vector3(0.35f, H, 243.2f), 1.5f, 1.7f, 10f);
            // the white brick throws the light back: a soft bounce, no shadows
            var b1 = PointLight(g, "Bounce", new Vector3(0.3f, 1.5f, 244.6f), new Color(0.97f, 0.97f, 0.95f), 1.3f, 9f); b1.shadows = LightShadows.None;
            var b2 = PointLight(g, "Bounce_Floor", new Vector3(0.4f, 0.4f, 243.4f), new Color(0.9f, 0.92f, 0.92f), 0.25f, 6f); b2.shadows = LightShadows.None;
            Probe(g, "Probe_Room380", new Vector3(0f, 0f, 244f), new Vector3(8.4f, H, 8f), 256, 3);
            var rv = new GameObject("Reverb_Room"); rv.transform.SetParent(g, false); rv.transform.position = new Vector3(0f, 1.6f, 244f);
            var rz = rv.AddComponent<AudioReverbZone>(); rz.minDistance = 6f; rz.maxDistance = 9f; rz.reverbPreset = AudioReverbPreset.Room;

            // its own grade: neutral, the teal and the white allowed their colour
            var profile = ClonePost(ThrRoomPostPath);
            if (profile != null)
            {
                if (profile.TryGet<Vignette>(out var v)) { v.intensity.Override(0.24f); }
                if (profile.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.Override(0.45f); ca.saturation.Override(-6f); ca.contrast.Override(6f); ca.colorFilter.Override(Color.white); }
                if (profile.TryGet<Bloom>(out var bl)) { bl.threshold.Override(1.15f); bl.intensity.Override(0.28f); }
                EditorUtility.SetDirty(profile);
                var volGo = new GameObject("Room380_Grade"); volGo.transform.SetParent(g, false); volGo.transform.position = new Vector3(0f, 1.6f, 238f);
                var col = volGo.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(9f, 3.4f, 20f);
                var vol = volGo.AddComponent<Volume>(); vol.isGlobal = false; vol.blendDistance = 1.5f; vol.priority = 5; vol.sharedProfile = profile;
            }
        }

        // =====================================================================
        // checkpoints, the stalker, systems
        // =====================================================================
        static void BuildThresholdCheckpoints()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefabPath);
            tCheckpoints = Group("Checkpoints", thrWorld);
            AddCheckpoint(prefab, 0, new Vector3(0f, 3f, -100f), 0f, new Vector3(30f, 6f, 14f), "TCP0_Terrace");
            AddCheckpoint(prefab, 1, CellCentre(8, 1) + new Vector3(0f, 0f, -3f), 0f, new Vector3(8f, 6f, 6f), "TCP1_Colonnade");
            AddCheckpoint(prefab, 2, CellCentre(2, 3), 0f, new Vector3(8f, 6f, 8f), "TCP2_WestHall");
            AddCheckpoint(prefab, 3, CellCentre(8, 6), 0f, new Vector3(8f, 6f, 8f), "TCP3_LongHall");
            AddCheckpoint(prefab, 4, CellCentre(13, 4), 0f, new Vector3(8f, 6f, 8f), "TCP4_EastHall");
            AddCheckpoint(prefab, 5, CellCentre(2, 10), 0f, new Vector3(8f, 6f, 8f), "TCP5_NorthWest");
            AddCheckpoint(prefab, 6, CellCentre(7, 12), 0f, new Vector3(8f, 6f, 8f), "TCP6_Canyon");
            AddCheckpoint(prefab, 7, new Vector3(0f, 0f, 175f), 0f, new Vector3(8f, 6f, 6f), "TCP7_WayOut");
            AddCheckpoint(prefab, 8, new Vector3(0f, 0f, 242.2f), 0f, new Vector3(8f, 3f, 3.6f), "TCP8_Room380");
            // No frames or markers here: nothing made by people in the maze, nothing extra in the room. The volumes
            // still save the place; the chime says it was saved.
            foreach (var cp in checkpoints)
            {
                foreach (var r in cp.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var l in cp.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var c in cp.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) c.enabled = false;
            }
        }

        /// <summary>
        /// The stalker: 3.4 m tall when it straightens, thin as a rail, arms hanging past its knees, a long smooth
        /// head with nothing on it. Dark, faintly sheened. Built from tapered limbs on plain bones (StalkerBody poses them).
        /// </summary>
        static Stalker BuildStalker(Vector3 at)
        {
            var root = new GameObject("Stalker");
            root.transform.SetParent(thrWorld, false);
            root.transform.position = at;
            var body = root.AddComponent<StalkerBody>();
            Transform Bone(string name, Transform parent, Vector3 local) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; return t; }
            void Skin(Transform bone, Mesh mesh, Vector3 local = default, Vector3 euler = default, Vector3 scale = default)
            {
                var go = new GameObject(bone.name + "_Mesh"); go.transform.SetParent(bone, false);
                go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = scale == default ? Vector3.one : scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = tSkin; mr.shadowCastingMode = ShadowCastingMode.On;
            }
            if (BuildStalkerSkinned(root, body, Bone)) { }
            else
            {
            body.hipHeight = 1.8f;
            body.hips = Bone("Hips", root.transform, new Vector3(0f, 1.8f, 0f));
            Skin(body.hips, ThresholdMeshes.Ovoid("Thr_S_Pelvis", 0.15f, 0.11f, 0.09f, 0.3f));
            body.spine = Bone("Spine", body.hips, new Vector3(0f, 0.06f, 0f));
            Skin(body.spine, ThresholdMeshes.Limb("Thr_S_Spine", 0.5f, 0.075f, 0.1f, 0.05f, 14, 12, 0.7f), new Vector3(0f, 0.5f, 0f));
            body.chest = Bone("Chest", body.spine, new Vector3(0f, 0.5f, 0f));
            Skin(body.chest, ThresholdMeshes.Ovoid("Thr_S_Ribs", 0.17f, 0.3f, 0.1f, 0.35f), new Vector3(0f, 0.24f, 0f));
            body.neck = Bone("Neck", body.chest, new Vector3(0f, 0.5f, 0.02f));
            Skin(body.neck, ThresholdMeshes.Limb("Thr_S_Neck", 0.36f, 0.035f, 0.045f, 0.02f), new Vector3(0f, 0.36f, 0f));
            body.head = Bone("Head", body.neck, new Vector3(0f, 0.36f, 0f));
            Skin(body.head, ThresholdMeshes.Ovoid("Thr_S_Head", 0.115f, 0.23f, 0.135f, 0.35f), new Vector3(0f, 0.2f, 0.02f));
            var upper = ThresholdMeshes.Limb("Thr_S_UpperArm", 0.96f, 0.04f, 0.03f, 0.18f);
            var fore = ThresholdMeshes.Limb("Thr_S_Forearm", 0.98f, 0.03f, 0.022f, 0.14f);
            var palm = ThresholdMeshes.Limb("Thr_S_Palm", 0.16f, 0.03f, 0.024f, 0.05f, 12, 6, 0.45f);
            var finger = ThresholdMeshes.Limb("Thr_S_Finger", 0.3f, 0.0105f, 0.006f, 0.1f, 8, 8);
            var thigh = ThresholdMeshes.Limb("Thr_S_Thigh", 0.92f, 0.07f, 0.045f, 0.16f);
            var shin = ThresholdMeshes.Limb("Thr_S_Shin", 0.86f, 0.045f, 0.03f, 0.12f);
            var foot = ThresholdMeshes.Limb("Thr_S_Foot", 0.3f, 0.035f, 0.02f, 0.05f, 10, 8, 0.55f);
            foreach (int side in new[] { -1, 1 })
            {
                bool L = side < 0;
                var sh = Bone(L ? "ShoulderL" : "ShoulderR", body.chest, new Vector3(side * 0.2f, 0.46f, 0f));
                var ua = Bone(L ? "UpperArmL" : "UpperArmR", sh, Vector3.zero); Skin(ua, upper);
                var fa = Bone(L ? "ForeArmL" : "ForeArmR", ua, new Vector3(0f, -0.96f, 0f)); Skin(fa, fore);
                var hd = Bone(L ? "HandL" : "HandR", fa, new Vector3(0f, -0.98f, 0f)); Skin(hd, palm);
                for (int k = 0; k < 4; k++) Skin(hd, finger, new Vector3((k - 1.5f) * 0.014f, -0.15f, 0f), new Vector3(0f, 0f, (k - 1.5f) * 4f));
                var th = Bone(L ? "ThighL" : "ThighR", body.hips, new Vector3(side * 0.1f, -0.03f, 0f)); Skin(th, thigh);
                var sn = Bone(L ? "ShinL" : "ShinR", th, new Vector3(0f, -0.92f, 0f)); Skin(sn, shin);
                var ft = Bone(L ? "FootL" : "FootR", sn, new Vector3(0f, -0.86f, 0f)); Skin(ft, foot, new Vector3(0f, -0.02f, -0.06f), new Vector3(-80f, 0f, 0f));
                if (L) { body.shoulderL = sh; body.upperArmL = ua; body.foreArmL = fa; body.handL = hd; body.thighL = th; body.shinL = sn; body.footL = ft; }
                else { body.shoulderR = sh; body.upperArmR = ua; body.foreArmR = fa; body.handR = hd; body.thighR = th; body.shinR = sn; body.footR = ft; }
            }
            }
            // footsteps (three voices, each muffled by its own filter) and a voice for the creak
            var srcs = new List<AudioSource>(); var filters = new List<AudioLowPassFilter>();
            for (int i = 0; i < 3; i++)
            {
                var sgo = new GameObject($"Step{i}"); sgo.transform.SetParent(root.transform, false);
                var s = sgo.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic;
                s.minDistance = 3.5f; s.maxDistance = 110f; s.dopplerLevel = 0f; s.volume = 1f;
                srcs.Add(s); filters.Add(sgo.AddComponent<AudioLowPassFilter>());
            }
            body.stepSources = srcs.ToArray(); body.stepFilters = filters.ToArray();
            var vgo = new GameObject("Voice"); vgo.transform.SetParent(body.head, false);
            var voice = vgo.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1f; voice.rolloffMode = AudioRolloffMode.Logarithmic; voice.minDistance = 3f; voice.maxDistance = 45f; voice.volume = 0.8f;
            body.voice = voice;
            var st = root.AddComponent<Stalker>();
            st.body = body;
            // its voice: breathing (heard close), growls, throat clicks, the scream (heard far down the corridors)
            AudioSource HeadSource(string n, float min, float max) { var g = new GameObject(n); g.transform.SetParent(body.head, false); g.transform.localPosition = new Vector3(0f, 0.15f, 0.12f); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Logarithmic; a.minDistance = min; a.maxDistance = max; a.dopplerLevel = 0f; return a; }
            var sv = root.AddComponent<StalkerVoice>();
            sv.stalker = st; sv.body = body;
            sv.breath = HeadSource("Breath", 1.2f, 16f);
            sv.voice = HeadSource("Growl", 4f, 70f);
            return st;
        }

        const string StalkerModelPath = "Assets/Art/Models/Threshold/VT_Stalker.fbx";

        /// <summary>
        /// The sculpted stalker (ArtSource/Blender/Threshold/vanth_stalker*.py): one continuous skinned body. The
        /// joints are made here, where the FBX's joints are, as plain transforms at rest rotation zero (what
        /// StalkerBody poses), and the mesh is re-bound to them, so nothing of Blender's bone axes reaches the game.
        /// False (and nothing made) when the model isn't in the project; the builder then falls back to the old
        /// procedural body.
        /// </summary>
        static bool BuildStalkerSkinned(GameObject root, StalkerBody body, System.Func<string, Transform, Vector3, Transform> bone)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(StalkerModelPath);
            var src = model ? model.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (src == null || src.sharedMesh == null) return false;
            var rest = new Dictionary<string, Vector3>();
            foreach (var b in src.bones) rest[b.name] = model.transform.InverseTransformPoint(b.position);
            string[] need = { "Hips", "Spine", "Chest", "Neck", "Head" };
            foreach (var n in need) if (!rest.ContainsKey(n)) return false;

            var made = new Dictionary<string, Transform>();
            Transform J(string name, string parent)
            {
                var p = parent == null ? root.transform : made[parent];
                Vector3 at = rest[name] - (parent == null ? Vector3.zero : rest[parent]);
                return made[name] = bone(name, p, at);
            }
            body.hips = J("Hips", null); body.hipHeight = rest["Hips"].y;
            body.spine = J("Spine", "Hips"); body.chest = J("Chest", "Spine"); body.neck = J("Neck", "Chest"); body.head = J("Head", "Neck");
            foreach (var s in new[] { "L", "R" })
            {
                var sh = J("Shoulder" + s, "Chest"); var ua = J("UpperArm" + s, "Shoulder" + s); var fa = J("ForeArm" + s, "UpperArm" + s); var hd = J("Hand" + s, "ForeArm" + s);
                var th = J("Thigh" + s, "Hips"); var sn = J("Shin" + s, "Thigh" + s); var ft = J("Foot" + s, "Shin" + s);
                if (s == "L") { body.shoulderL = sh; body.upperArmL = ua; body.foreArmL = fa; body.handL = hd; body.thighL = th; body.shinL = sn; body.footL = ft; }
                else { body.shoulderR = sh; body.upperArmR = ua; body.foreArmR = fa; body.handR = hd; body.thighR = th; body.shinR = sn; body.footR = ft; }
            }

            var skinGo = new GameObject("Stalker_Skin");
            skinGo.transform.SetParent(root.transform, false);
            var toModel = model.transform.worldToLocalMatrix * src.transform.localToWorldMatrix; // mesh space -> model space
            skinGo.transform.localPosition = toModel.GetColumn(3); skinGo.transform.localRotation = toModel.rotation; skinGo.transform.localScale = toModel.lossyScale;
            var bones = new Transform[src.bones.Length];
            var binds = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!made.TryGetValue(src.bones[i].name, out bones[i])) return false;
                binds[i] = bones[i].worldToLocalMatrix * skinGo.transform.localToWorldMatrix;
            }
            var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = ThresholdMeshes.Rebound(src.sharedMesh, "Thr_Stalker_Skinned", binds);
            smr.bones = bones;
            smr.rootBone = body.hips;
            smr.quality = SkinQuality.Bone4;
            smr.sharedMaterial = tSkin;
            smr.shadowCastingMode = ShadowCastingMode.On;
            // the bounds from the hips, wide enough for a lunge, a stride and an arm reaching out
            smr.localBounds = new Bounds(new Vector3(0f, 0f, 0.3f), new Vector3(2.6f, 4.2f, 3.0f));
            return true;
        }

        static void BuildThresholdSystems(MazeGraph graph, Stalker stalker, EscapeGate gate, EscapeDoor door, Bounds room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var spawn = checkpoints[0].SpawnTransform;
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var movement = player.GetComponent<PlayerMovement>();
            var input = player.GetComponent<PlayerInputReader>();
            var look = player.GetComponent<PlayerCameraController>();
            var cam = player.GetComponentInChildren<Camera>();
            var pivot = player.transform.Find("CameraPivot");
            player.AddComponent<PlayerNoise>();
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData) { camData.renderPostProcessing = true; camData.volumeLayerMask = ~0; }

            var systems = new GameObject("GameSystems");
            var fader = systems.AddComponent<RespawnFader>();
            var mgr = systems.AddComponent<CheckpointManager>();
            mgr.player = movement; mgr.input = input; mgr.fader = fader;
            mgr.checkpoints = checkpoints.ToArray();
            mgr.fallHeight = -60f; mgr.fallDepthBelowCheckpoint = 0f;
            systems.AddComponent<VanthType>();

            var audioGo = new GameObject("Audio"); audioGo.transform.SetParent(systems.transform, false);
            var sound = audioGo.AddComponent<VanthAudio>();
            sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusicPath);
            sound.windScale = 0f;

            var amberGo = new GameObject("AmberHeld"); amberGo.transform.SetParent(pivot, false);
            amberGo.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f);
            var amber = amberGo.AddComponent<AmberHeld>();
            amber.coreMaterial = mEmber; amber.haloMaterial = Map("V_LightColumn");
            amber.pointLight = pivot.Find("EmberLight")?.GetComponent<Light>();

            var flow = systems.AddComponent<GameFlow>();
            flow.player = movement; flow.input = input; flow.cameraController = look; flow.playerCamera = cam;
            flow.relay = null; flow.sound = sound; flow.amber = amber;
            flow.startPlaying = true; flow.titleScene = "VANTH_Suspended";
            flow.menuPosition = new Vector3(0f, 6f, -104f); flow.menuLookAt = new Vector3(0f, 20f, 0f);

            var interactor = cam.gameObject.AddComponent<Interactor>();
            interactor.cam = cam;

            stalker.graph = graph; stalker.player = movement;
            stalker.body.graph = graph; stalker.body.listener = cam.transform;

            var stage = systems.AddComponent<ThresholdStage>();
            stage.player = movement; stage.input = input; stage.checkpoints = mgr; stage.interactor = interactor;
            stage.graph = graph; stage.stalker = stalker;
            stage.fragments = (ThresholdFragment[])thrFrags.Clone();
            foreach (var f in thrFrags) if (f) f.stage = stage;
            stage.slabs = thrSlabs.ToArray();
            stage.gate = gate; stage.door = door; stage.room = room;
            stage.lairs = new[] { CI(16, 13), CI(0, 12), CI(16, 4), CI(0, 6) };
            door.shakeTarget = cam.transform;

            AirMotes();
        }
    }
}
