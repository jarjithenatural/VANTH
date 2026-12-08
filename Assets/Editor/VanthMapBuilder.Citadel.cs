using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Flow;
using Vanth.Relay;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// THE CITADEL: the dark destination of VANTH, seen but not reached.
    /// A monumental brutalist keep rises out of the cloud sea to the left of the route and vanishes into the
    /// overcast. Its single sealed gate holds a thin seam of amber light: the promise of the last threshold.
    /// A broken causeway reaches out from the gate toward the route and stops in the air, hundreds of metres
    /// short. There is no interior and no way in; it belongs to a later act.
    ///
    /// Also wires the frame around play: GameFlow (menu, intro, pause), VanthAudio, VanthType, AmberHeld.
    /// </summary>
    public static partial class VanthMapBuilder
    {
        static Material mCitadel;
        static Renderer[] citadelSeams;
        static Transform citadelRoot;
        // Left of the route, ~1.1 km from the Threshold, ~0.5 km from the fins and the Sanctum:
        // a pale ghost at the start that becomes a dark, overwhelming presence as the passage goes on.
        public static readonly Vector3 CitadelCentre = new Vector3(-470f, 0f, 1080f);
        const float CitadelClearRadius = 380f;
        const string MenuMusicPath = "Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3";

        static void BuildCitadel()
        {
            var root = Group("TheCitadel", tDistant.parent);
            root.position = CitadelCentre;
            citadelRoot = root;
            // The front faces back along the route, so the gate is seen from the whole journey.
            Vector3 toRoute = new Vector3(-10f, 0f, 330f) - CitadelCentre;
            root.rotation = Quaternion.LookRotation(new Vector3(toRoute.x, 0f, toRoute.z).normalized);
            var M = mCitadel != null ? mCitadel : mDark;
            var R = mRecess;

            // ---- foundation: an immense mass rising out of the cloud sea ----
            Block(root, "Podium", new Vector3(420, 450, 420), new Vector3(0, -320, 0), M, 1.5f, true, default, true);
            Block(root, "Podium_Under", new Vector3(280, 320, 280), new Vector3(0, -640, 0), M, 1.5f, false, default, true);
            Block(root, "Terrace", new Vector3(340, 55, 330), new Vector3(0, 130, 0), M, 1f, true, default, true);

            // ---- the keep: one sheer wall of a building that vanishes into the overcast ----
            Block(root, "Keep", new Vector3(260, 760, 170), new Vector3(0, 185, 0), M, 2f, true, default, true);
            Block(root, "Keep_Rear", new Vector3(200, 640, 120), new Vector3(0, 185, -150), M, 2f, false, default, true);
            // Flanking buttress walls: thick, windowless, stepping down toward the front.
            foreach (float sx in new[] { -1f, 1f })
            {
                string s = sx < 0 ? "L" : "R";
                Block(root, $"Buttress_{s}_0", new Vector3(34, 520, 230), new Vector3(sx * 147f, 185, -20), M, 1f, true, default, true);
                Block(root, $"Buttress_{s}_1", new Vector3(26, 330, 120), new Vector3(sx * 147f, 185, 150), M, 1f, true, default, true);
                Block(root, $"Buttress_{s}_2", new Vector3(20, 160, 60), new Vector3(sx * 147f, 185, 240), M, 0.8f, true, default, true);
            }
            // Scale lines on the keep's face: deep vertical shadows and three horizontal bands.
            for (int i = 0; i < 6; i++)
            {
                float x = (i < 3 ? -1f : 1f) * (52f + (i % 3) * 26f);
                float len = 520f - (i % 3) * 60f;
                Block(root, $"KeepSlot_{i}", new Vector3(4f, len, 3f), new Vector3(x, 230f + (i % 3) * 25f, 85.6f), R, 0.1f, false, default, true);
            }
            foreach (float yb in new[] { 300f, 420f, 540f })
                Block(root, $"KeepBand_{yb}", new Vector3(250f, 2.2f, 3f), new Vector3(0, yb, 85.6f), R, 0.05f, false, default, true);

            // ---- the gate: two blade walls, a lintel, a tall recess, sealed doors, one seam of amber ----
            foreach (float sx in new[] { -1f, 1f })
                Block(root, $"GateBlade_{(sx < 0 ? "L" : "R")}", new Vector3(20, 470, 46), new Vector3(sx * 44f, 185, 108), M, 0.8f, true, default, true);
            Block(root, "GateLintel", new Vector3(108, 40, 40), new Vector3(0, 470, 108), M, 0.8f, false, default, true);
            Block(root, "GateRecess", new Vector3(46, 280, 6), new Vector3(0, 185, 84), R, 0.2f, true, default, true);
            Block(root, "GateDoor_L", new Vector3(17, 260, 3), new Vector3(-11f, 185, 88.5f), M, 0.15f, true, default, true);
            Block(root, "GateDoor_R", new Vector3(17, 260, 3), new Vector3(11f, 185, 88.5f), M, 0.15f, true, default, true);
            // The seam is wide enough (5 m) to read as a line of light from a kilometre away.
            var seam = Block(root, "GateSeam", new Vector3(5f, 256, 1.5f), new Vector3(0, 187, 88.2f), mEmber, 0f, false, default, true);
            var seamTop = Block(root, "GateSeam_Lintel", new Vector3(40f, 1.6f, 1.5f), new Vector3(0, 446, 88.2f), mEmber, 0f, false, default, true);
            citadelSeams = new[] { seam.GetComponent<Renderer>(), seamTop.GetComponent<Renderer>() };
            // A restrained warm line in the dark stone. RelayRun brightens it at the end of the passage.
            foreach (var r in citadelSeams)
            {
                r.gameObject.AddComponent<Vanth.Environment.HdrTint>().color = new Color(3.6f, 1.45f, 0.4f);
                r.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            }

            // ---- the broken causeway: it reaches toward the route and stops in the air, far short ----
            float zc = 131f;
            float[] seg = { 52, 34, 20 };
            float[] gap = { 0, 10, 18 };
            for (int i = 0; i < seg.Length; i++)
            {
                zc += gap[i];
                Block(root, $"Causeway_{i}", new Vector3(28, 5, seg[i]), new Vector3(0, 180 - i * 2.5f, zc + seg[i] * 0.5f), M, 0.3f, true, new Vector3(0, i * 1.5f, i * 0.8f), true);
                Block(root, $"Causeway_{i}_Under", new Vector3(18, 26 + i * 6, seg[i] * 0.6f), new Vector3(0, 154 - i * 8f, zc + seg[i] * 0.5f), M, 0.3f, false, new Vector3(0, i * 3f, 0), true);
                zc += seg[i];
            }

            // ---- a hovering slab between the blades, under the overcast: the world's signature at the citadel's scale ----
            var crown = Block(root, "HoveringCrown", new Vector3(120, 14, 46), new Vector3(0, 528, 150), M, 0.6f, false, default, true);
            GameObjectUtility.SetStaticEditorFlags(crown, 0); // it moves: never static-batched
            var sf = crown.AddComponent<Vanth.Environment.SlowFloat>();
            sf.spinDegreesPerSecond = 0f; sf.bobAmplitude = 2.5f; sf.bobPeriod = 46f;

            ClearAroundCitadel();
        }

        /// <summary>Removes distant megastructures that would stand inside the citadel (keeps all others exactly as before).</summary>
        static void ClearAroundCitadel()
        {
            var doomed = new List<GameObject>();
            foreach (Transform t in tDistant)
            {
                var p = t.position;
                Vector2 d = new Vector2(p.x - CitadelCentre.x, p.z - CitadelCentre.z);
                if (d.magnitude < CitadelClearRadius) doomed.Add(t.gameObject);
                else
                {
                    // Also anything whose renderers overlap the footprint (ziggurats/slab clusters are positioned by children).
                    foreach (var r in t.GetComponentsInChildren<Renderer>())
                    {
                        var b = r.bounds;
                        Vector2 c = new Vector2(b.center.x - CitadelCentre.x, b.center.z - CitadelCentre.z);
                        if (c.magnitude < CitadelClearRadius) { doomed.Add(t.gameObject); break; }
                    }
                }
            }
            foreach (var g in doomed) Object.DestroyImmediate(g);
            if (doomed.Count > 0) Debug.Log($"[VANTH] Citadel: removed {doomed.Count} distant structures inside its footprint.");
        }

        // =====================================================================
        // FLOW: menu, introduction, audio, typography, the held amber light
        // =====================================================================
        static void BuildFlowSystems(GameObject systems, GameObject player, RelayRun run)
        {
            run.citadelSeams = citadelSeams;

            // The seal: whatever speed the player reaches, the citadel cannot be entered or stood on yet.
            var seal = citadelRoot.gameObject.AddComponent<SealedVolume>();
            seal.checkpoints = Object.FindAnyObjectByType<CheckpointManager>();
            seal.player = player.transform;
            // Sealed: the keep (and everything behind its front face) and the podium below the terrace.
            // Open: the terrace forecourt in front of the doors, and the causeway that leads to it.
            seal.boxes = new[]
            {
                new SealedVolume.Box { centre = new Vector3(0f, 0f, -86.5f), halfExtents = new Vector3(215f, 1000f, 173.5f) },
                new SealedVolume.Box { centre = new Vector3(0f, -411.5f, 151f), halfExtents = new Vector3(215f, 588.5f, 64f) },
            };

            systems.AddComponent<VanthType>();

            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(systems.transform, false);
            var sound = audioGo.AddComponent<VanthAudio>();
            ConfigureMusicImport(MenuMusicPath);
            sound.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusicPath);
            if (sound.menuMusic == null) Debug.LogWarning($"[VANTH] Menu music not found at {MenuMusicPath}: the menu will use the generated ambience only.");

            var pivot = player.transform.Find("CameraPivot");
            var amberGo = new GameObject("AmberHeld");
            amberGo.transform.SetParent(pivot, false);
            amberGo.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f);
            var amber = amberGo.AddComponent<AmberHeld>();
            amber.relay = run;
            amber.coreMaterial = mEmber;
            amber.haloMaterial = mBeam;
            amber.pointLight = pivot.Find("EmberLight")?.GetComponent<Light>();

            var flow = systems.AddComponent<GameFlow>();
            flow.player = player.GetComponent<PlayerMovement>();
            flow.input = player.GetComponent<PlayerInputReader>();
            flow.cameraController = player.GetComponent<PlayerCameraController>();
            flow.playerCamera = player.GetComponentInChildren<Camera>();
            flow.relay = run;
            flow.sound = sound;
            flow.amber = amber;

            // The opening questionnaire: its content asset is created once and never overwritten here.
            var questionnaire = systems.AddComponent<Questionnaire>();
            questionnaire.questions = QuestionSetSeed.LoadOrCreate();
            questionnaire.sound = sound;
            flow.questionnaire = questionnaire;

            // After the ending, the gate opens onto the Citadel (its own scene).
            CitadelGateInstaller.Install(citadelRoot, run, player.GetComponent<PlayerMovement>());
        }

        static void ConfigureMusicImport(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) return;
            var s = imp.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.Streaming && s.compressionFormat == AudioCompressionFormat.Vorbis) return;
            s.loadType = AudioClipLoadType.Streaming; // long track: stream it, don't hold it decoded in memory
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
            imp.defaultSampleSettings = s;
            imp.loadInBackground = true;
            imp.SaveAndReimport();
        }
    }
}
