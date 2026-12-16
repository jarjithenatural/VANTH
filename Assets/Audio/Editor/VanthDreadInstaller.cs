using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vanth.Audio;
using Vanth.Citadel;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Installs the Citadel's dread director (approved batch: M1 M2 M4 M5 M6 M9 M12, S1 S2, SP1 SP2, E2) in the open
    /// Stage 01 scene, under CitadelAtmosphere/Audio/Dread. Re-runnable. Nothing else in the scene changes: no geometry,
    /// no colliders, no gameplay objects. Clips come from Assets/Audio/Dread/&lt;Event&gt;/ (see CREDITS.md there);
    /// an event whose folder is empty simply never happens, except where an existing CC0 Citadel clip stands in.
    /// </summary>
    public static class VanthDreadInstaller
    {
        public const string Dir = "Assets/Audio/Dread";
        const string CitAmbience = "Assets/Audio/Citadel/Ambience";

        [MenuItem("VANTH/Audio/Install Dread Director (Citadel Stage 01)")]
        public static void InstallMenu()
        {
            Debug.Log(Install(true));
        }

        static AudioClip[] Clips(string folder, string prefix = "")
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileName(p).StartsWith(prefix))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToArray();
        }

        static AudioClip[] Or(AudioClip[] a, AudioClip[] fallback) => a.Length > 0 ? a : fallback;

        /// <summary>Mono, Vorbis 0.6, decompressed on load: like the Citadel's clips (all play as short 3D one-shots).</summary>
        static int ImportSettings()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) return 0;
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Dir }))
            {
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                var s = imp.defaultSampleSettings;
                if (imp.forceToMono && s.loadType == AudioClipLoadType.DecompressOnLoad && s.compressionFormat == AudioCompressionFormat.Vorbis
                    && Mathf.Abs(s.quality - 0.6f) < 0.01f) continue;
                imp.forceToMono = true;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                s.preloadAudioData = true;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
                n++;
            }
            return n;
        }

        static T Ensure<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static T InScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
        {
            foreach (var r in scene.GetRootGameObjects())
            {
                var c = r.GetComponentInChildren<T>(true);
                if (c != null) return c;
            }
            return null;
        }

        /// <summary>Install into Stage 01. If it is not open, it is opened additively (the active scene stays as it
        /// is) and closed again afterwards. save: save Stage 01.</summary>
        public static string Install(bool save)
        {
            var scene = EditorSceneManager.GetSceneByPath(CitadelSave.ScenePath);
            bool opened = false;
            if (!scene.isLoaded) { scene = EditorSceneManager.OpenScene(CitadelSave.ScenePath, OpenSceneMode.Additive); opened = true; }
            try { return InstallIn(scene, save) + (opened ? " (opened additively, closed again)" : ""); }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        static string InstallIn(UnityEngine.SceneManagement.Scene scene, bool save)
        {
            int imported = ImportSettings();

            var root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "CitadelAtmosphere");
            var audio = root ? root.transform.Find("Audio") : null;
            if (audio == null) return "[dread] CitadelAtmosphere/Audio not found in Stage 01: run VANTH/Apply Citadel Interior Upgrade first";
            var t = audio.Find("Dread");
            var go = t ? t.gameObject : new GameObject("Dread");
            if (!t) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.SetParent(audio, false);
            go.transform.localPosition = Vector3.zero;

            var settles = Clips(CitAmbience, "Settle_");          // CC0 cracking (rubberduck), already in the game
            var d = Ensure<DreadDirector>(go);
            d.ambience = InScene<CitadelAmbience>(scene);
            d.footsteps = InScene<CitadelFootsteps>(scene);
            d.soundscape = InScene<CitadelSoundscape>(scene);
            d.seal.clips = Clips(Dir + "/Seal");
            d.crack.clips = Or(Clips(Dir + "/Crack"), settles);
            d.grit.clips = Clips(Dir + "/Grit");
            d.shift.clips = Clips(Dir + "/Shift");
            d.stone.clips = Clips(Dir + "/Stone");
            d.spill.clips = Clips(Dir + "/Spill");
            d.dropOut.clips = Or(Clips(Dir + "/Grit"), settles);
            d.lateStep.clips = new AudioClip[0];                   // M9 uses the Citadel footsteps under the feet
            EditorUtility.SetDirty(d);

            var far = Clips(Dir + "/Far");
            if (d.ambience)
            {
                d.ambience.farClips = far;
                EditorUtility.SetDirty(d.ambience);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            string n(DreadDirector.Ev e) => $"{e.id} {e.clips.Length}";
            return $"[dread] installed in {scene.name} ({(save ? "saved" : "not saved")}); import {imported}; clips: "
                 + string.Join(", ", new[] { d.seal, d.crack, d.grit, d.shift, d.stone, d.spill, d.dropOut }.Select(n))
                 + $", M9 footsteps {(d.footsteps ? "linked" : "MISSING")}; E2 far {far.Length}; ambience {(d.ambience ? "linked" : "MISSING")}, soundscape {(d.soundscape ? "linked" : "MISSING")}";
        }
    }
}
