using System.Linq;
using UnityEditor;
using UnityEngine;
using Vanth.Citadel;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The Citadel interior's audio upgrade: surface footsteps and the layered soundscape, both under
    /// CitadelAtmosphere/Audio in Stage 01 (the player object itself is not touched). Every recorded clip is CC0;
    /// see Assets/Audio/Citadel/CREDITS.md. The existing drone, booms, puzzle, gate and door sounds are unchanged.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string CitAudioDir = "Assets/Audio/Citadel";

        static AudioClip[] CitClips(string folder, string prefix) =>
            AssetDatabase.FindAssets("t:AudioClip", new[] { $"{CitAudioDir}/{folder}" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => System.IO.Path.GetFileName(p).StartsWith(prefix))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .ToArray();

        static string ImportCitadelAudio()
        {
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { CitAudioDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = imp.defaultSampleSettings;
                bool changed = !imp.forceToMono || s.loadType != AudioClipLoadType.DecompressOnLoad
                    || s.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Abs(s.quality - 0.6f) > 0.01f;
                if (!changed) continue;
                imp.forceToMono = true;                       // all of these play as 3D sources
                s.loadType = AudioClipLoadType.DecompressOnLoad; // short clips: no decode cost per play
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                s.preloadAudioData = true;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
                n++;
            }
            return $"[citadel] audio import: {n} clips set (mono, Vorbis 0.6, decompress on load)";
        }

        static string ApplyCitadelAudio()
        {
            var log = ImportCitadelAudio();
            var root = GameObject.Find("CitadelAtmosphere") ?? new GameObject("CitadelAtmosphere");
            var t = root.transform.Find("Audio");
            var go = t ? t.gameObject : new GameObject("Audio");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;

            var ambience = Object.FindAnyObjectByType<CitadelAmbience>();

            var feet = Ensure<CitadelFootsteps>(go);
            feet.concrete = CitClips("Footsteps", "Concrete_");
            // stone floors: the same dull shoe steps, darkened and set on a synthesized solid-ground body at runtime
            // (the gritty Fantozzi steps sounded like gravel; they are kept in Assets/Audio/Footsteps/Gravel for other terrain)
            feet.stone = feet.concrete;
            feet.volume = 0.38f;
            feet.stoneCutoff = 1500f;
            feet.metalLayer = CitClips("Footsteps", "MetalLayer_");
            feet.ambience = ambience;
            EditorUtility.SetDirty(feet);

            var scape = Ensure<CitadelSoundscape>(go);
            scape.creaks = CitClips("Ambience", "Creak_");
            scape.settles = CitClips("Ambience", "Settle_");
            scape.resonances = CitClips("Ambience", "Resonance_");
            scape.ambience = ambience;
            // the openings in the hall ceiling, where outside air moves through
            string[] holes = { "Citadel/Hall/Ceiling/Shaft_Opening", "Citadel/Hall/Ceiling/Ceiling_Opening_L", "Citadel/Hall/Ceiling/Ceiling_Opening_R",
                               "Citadel/Hall/Ceiling/Shaft_225_-30", "Citadel/Hall/Ceiling/Shaft_225_+30", "Citadel/Hall/Ceiling/Shaft_405_-30", "Citadel/Hall/Ceiling/Shaft_405_+30" };
            scape.openings = holes.Select(h => GameObject.Find(h)).Where(o => o != null).Select(o => o.transform).ToArray();
            EditorUtility.SetDirty(scape);

            return $"{log}\n[citadel] audio: footsteps concrete {feet.concrete.Length}, stone {feet.stone.Length}, metal layer {feet.metalLayer.Length}; "
                 + $"soundscape creaks {scape.creaks.Length}, settles {scape.settles.Length}, resonances {scape.resonances.Length}, openings {scape.openings.Length}; ambience {(ambience ? "linked" : "MISSING")}";
        }
    }
}
