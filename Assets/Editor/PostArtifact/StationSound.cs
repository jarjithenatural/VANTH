using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The sound side of the Memory Station's builder: import settings of its clips, its small mixer, and the map that tells the
    /// footsteps where the floor is wet. Everything lies in Assets/Audio/MemoryStation.
    /// </summary>
    public static class StationSound
    {
        const string Dir = "Assets/Audio/MemoryStation", MixerPath = Dir + "/Station.mixer", WetPath = Dir + "/Station_WetFloor.png";

        public static AudioClip[] Clips(string start, string sub = "")
        {
            var all = Directory.GetFiles(Dir + sub, start + "*.wav").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
            foreach (var p in all)
            {
                var i = (AudioImporter)AssetImporter.GetAtPath(p); var s = i.defaultSampleSettings; if (i.forceToMono && s.loadType == AudioClipLoadType.DecompressOnLoad && s.compressionFormat == AudioCompressionFormat.PCM) continue;
                i.forceToMono = true; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.PCM; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = true; i.defaultSampleSettings = s;
                var so = new SerializedObject(i); var n = so.FindProperty("m_Normalize"); if (n != null) { n.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } i.SaveAndReimport();       // the script levels them against each other
            }
            if (all.Length == 0) Debug.LogWarning("[station] no clips " + start); return all.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        }

        /// Gives the doors and the footsteps their clips.
        public static void Wire(NumberedDoor[] doors, SwingDoor store, StationFootsteps st)
        {
            var open = Clips("Door_380_Open")[0]; var locked = Clips("Door_Locked_");
            foreach (var d in doors) { if (d.accessible) d.openClip = open; else d.lockedClips = locked; d.output = Group("Doors"); EditorUtility.SetDirty(d); }
            if (store) { store.openClip = open; store.output = Group("Doors"); store.seconds = 1.4f; EditorUtility.SetDirty(store); }      // turns as long as door 380, so the stop is heard when the leaves stop
            st.concreteWalk = Clips("Step_Concrete_Walk_"); st.concreteRun = Clips("Step_Concrete_Run_"); st.metal = Clips("Step_Metal_"); st.puddle = Clips("Wet_Puddle_"); st.damp = Clips("Wet_Damp_"); st.shoeLand = Clips("Shoe_On_Metal_Land_"); st.shoe = Clips("Shoe_On_Metal_0");
            st.hall = Group("Steps Hall"); st.room = Group("Steps Room"); EditorUtility.SetDirty(st);
        }

        /// After the sounds were made anew: only the clips in the open station scene. Keeps the baked light.
        public static string Rewire()
        {
            var st = UnityEngine.Object.FindAnyObjectByType<StationFootsteps>(FindObjectsInactive.Include); if (!st) return "open Memory_Station first"; AssetDatabase.Refresh();
            var doors = UnityEngine.Object.FindObjectsByType<NumberedDoor>(FindObjectsInactive.Include).Where(d => d.gameObject.scene == st.gameObject.scene).ToArray(); Wire(doors, UnityEngine.Object.FindObjectsByType<SwingDoor>(FindObjectsInactive.Include).FirstOrDefault(d => d.gameObject.scene == st.gameObject.scene), st);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(st.gameObject.scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(st.gameObject.scene);
            return $"{doors.Length} doors, steps {st.concreteWalk.Length}/{st.concreteRun.Length}, steel {st.metal.Length} + shoe {st.shoe.Length}/{st.shoeLand.Length}, water {st.puddle.Length}/{st.damp.Length}, lightmaps {LightmapSettings.lightmaps.Length}";
        }

        public static AudioMixerGroup Group(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ?? MakeMixer(); var g = m ? m.FindMatchingGroups("Master/Station/" + name).FirstOrDefault(q => q.name == name) : null;
            if (!g) Debug.LogWarning("[station] no mixer group " + name); return g;
        }

        /// The Editor has no public way to make a mixer, so this goes through the class behind its own window. Once; then the asset is just an asset.
        static AudioMixer MakeMixer()
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            var asm = typeof(AudioImporter).Assembly; var tMix = asm.GetType("UnityEditor.Audio.AudioMixerController"); var tFx = asm.GetType("UnityEditor.Audio.AudioMixerEffectController");
            object Call(object on, Type t, string name, params object[] a) => t.GetMethods(any).First(q => q.Name == name && q.GetParameters().Length == a.Length).Invoke(on, a);
            var mix = Call(null, tMix, "CreateMixerControllerAtPath", MixerPath); object master = tMix.GetProperty("masterGroup", any).GetValue(mix), snap = tMix.GetProperty("TargetSnapshot", any).GetValue(mix);
            object New(string name, object parent) { var g = Call(mix, tMix, "CreateNewGroup", name, false); Call(mix, tMix, "AddChildToParent", g, parent); return g; }
            void Reverb(object g, params (string, float)[] v)
            {
                var fx = Activator.CreateInstance(tFx, "SFX Reverb"); ((UnityEngine.Object)fx).hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset((UnityEngine.Object)fx, (UnityEngine.Object)mix); Call(fx, tFx, "PreallocateGUIDs");
                Call(g, g.GetType(), "InsertEffect", fx, ((Array)g.GetType().GetProperty("effects", any).GetValue(g)).Length); foreach (var (n, x) in v) Call(fx, tFx, "SetValueForParameter", mix, snap, n, x);
            }
            var station = New("Station", master); object hall = New("Steps Hall", station), room = New("Steps Room", station), doors = New("Doors", station);
            // bare concrete, but far under the dry sound: heard as a place, not as an effect
            Reverb(hall, ("Dry Level", 0f), ("Room", -1500f), ("Room HF", -1100f), ("Decay Time", 2.1f), ("Decay HF Ratio", 0.5f), ("Reflections", -900f), ("Reflect Delay", 0.014f), ("Reverb", -500f), ("Reverb Delay", 0.026f), ("Diffusion", 95f), ("Density", 95f), ("Room LF", -600f));
            Reverb(room, ("Dry Level", 0f), ("Room", -1700f), ("Room HF", -900f), ("Decay Time", 1.0f), ("Decay HF Ratio", 0.55f), ("Reflections", -600f), ("Reflect Delay", 0.006f), ("Reverb", -700f), ("Reverb Delay", 0.012f), ("Diffusion", 95f), ("Density", 95f), ("Room LF", -800f));
            Reverb(doors, ("Dry Level", 0f), ("Room", -1300f), ("Room HF", -900f), ("Decay Time", 1.5f), ("Decay HF Ratio", 0.5f), ("Reflections", -700f), ("Reflect Delay", 0.010f), ("Reverb", -500f), ("Reverb Delay", 0.018f), ("Diffusion", 95f), ("Density", 95f), ("Room LF", -400f));
            // what the mixer window shows when it is opened
            var tView = asm.GetType("UnityEditor.Audio.MixerGroupView"); var view = Activator.CreateInstance(tView); var ids = new[] { master, station, hall, room, doors }.Select(g => (GUID)g.GetType().GetProperty("groupID", any).GetValue(g)).ToArray();
            tView.GetField("guids", any).SetValue(view, ids); tView.GetField("name", any).SetValue(view, "Station"); var views = Array.CreateInstance(tView, 1); views.SetValue(view, 0); tMix.GetProperty("views", any).SetValue(mix, views);
            EditorUtility.SetDirty((UnityEngine.Object)mix); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(MixerPath); return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        /// The same water the floor shader draws (StationSurface, FLOOR), at 10 cm: red the floor, green the pit. 0 dry, up to 0.6 damp, 1 puddle.
        public static Texture2D WetMap(Rect area)
        {
            var wear = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); wear.LoadImage(File.ReadAllBytes(StationBuilder.Root + "/Textures/Sta_Wear.png")); var px = wear.GetPixels32(); int n = wear.width; UnityEngine.Object.DestroyImmediate(wear);
            float Blue(float u, float v, int half) { int cx = Mathf.FloorToInt(u * n), cy = Mathf.FloorToInt(v * n), c = 0; float s = 0; for (int y = -half; y <= half; y += Mathf.Max(1, half / 3)) for (int x = -half; x <= half; x += Mathf.Max(1, half / 3)) { s += px[((cy + y) % n + n) % n * n + ((cx + x) % n + n) % n].b; c++; } return s / c / 255f; }
            float Out(Vector2 p, Vector4 r) => r.y > r.x ? new Vector2(Mathf.Max(0, r.x - p.x, p.x - r.y), Mathf.Max(0, r.z - p.y, p.y - r.w)).magnitude : 100f;
            float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
            float At(Material m, Vector2 p)
            {
                float wd = Mathf.Min(Out(p, m.GetVector("_W0")), Out(p, m.GetVector("_W1")), Out(p, m.GetVector("_W2"))), dd = Mathf.Min(Out(p, m.GetVector("_D0")), Out(p, m.GetVector("_D1"))); if (Mathf.Min(wd, dd) >= 2.5f) return 0f;
                float wl = Blue(p.x * 0.21f + 0.13f, p.y * 0.21f + 0.13f, 6), k = 1f / m.GetFloat("_WearMeters"), w = Blue(p.x * k + 0.31f, p.y * k + 0.31f, 30), h = wd * 0.9f + (wl - 0.42f) * 1.5f + (w - 0.5f) * 0.25f - 0.06f;
                float damp = Mathf.Max(Step(0.80f, 0.18f, h), Step(0.62f, 0.12f, dd * 1.5f + (wl - 0.42f) * 1.3f + (w - 0.5f) * 0.3f) * 0.85f); return Mathf.Max(damp * 0.6f, Step(0.36f, 0.27f, h));
            }
            var floor = AssetDatabase.LoadAssetAtPath<Material>(StationBuilder.Root + "/Materials/Sta_floor.mat"); var pit = AssetDatabase.LoadAssetAtPath<Material>(StationBuilder.Root + "/Materials/Sta_pitfloor.mat"); var room = AssetDatabase.LoadAssetAtPath<Material>(StationBuilder.Root + "/Materials/Sta_floor380.mat");
            int W = Mathf.RoundToInt(area.width * 10), H = Mathf.RoundToInt(area.height * 10); var c = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                { var p = new Vector2(area.x + (x + 0.5f) * 0.1f, area.y + (y + 0.5f) * 0.1f); c[y * W + x] = new Color32((byte)(At(p.x > 75.6f ? room : floor, p) * 255), p.x > 29.5f && p.x < 38.5f && p.y > 284f && p.y < 291f ? p.y < 286.2f ? (byte)255 : (byte)(At(pit, p) * 255) : (byte)0, 0, 255); }
            var t = new Texture2D(W, H, TextureFormat.RGB24, false, true); t.SetPixels32(c); var png = t.EncodeToPNG(); UnityEngine.Object.DestroyImmediate(t);
            if (!File.Exists(WetPath) || !File.ReadAllBytes(WetPath).SequenceEqual(png)) { File.WriteAllBytes(WetPath, png); AssetDatabase.ImportAsset(WetPath); }
            var i = (TextureImporter)AssetImporter.GetAtPath(WetPath);
            if (!i.isReadable) { i.isReadable = true; i.sRGBTexture = false; i.mipmapEnabled = false; i.npotScale = TextureImporterNPOTScale.None; i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(WetPath);
        }
    }
}
