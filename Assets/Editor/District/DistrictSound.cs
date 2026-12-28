using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Vanth.District;

namespace Vanth.EditorTools
{
    /// <summary>The sound side of the district's builder: how its clips are imported, what is heard where, how each place answers, and the map for the feet.</summary>
    public static class DistrictSound
    {
        const string Dir = "Assets/District/Audio", Station = "Assets/Audio/MemoryStation", Citadel = "Assets/Audio/Citadel/Ambience";
        static AudioClip[] Clips(string dir, string start) => Directory.GetFiles(dir).Where(f => !f.EndsWith(".meta") && Path.GetFileName(f).StartsWith(start)).OrderBy(f => f).Select(f => AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'))).Where(c => c).ToArray();

        public static void Import()
        {
            AssetDatabase.StartAssetEditing(); try
            {
                foreach (var f in Directory.GetFiles(Dir, "*.wav"))
                {
                    var p = f.Replace('\\', '/'); if (!AssetImporter.GetAtPath(p)) AssetDatabase.ImportAsset(p); if (!(AssetImporter.GetAtPath(p) is AudioImporter i)) continue; bool bed = p.Contains("Wind_") || p.Contains("City_"); var s = i.defaultSampleSettings;
                    var load = bed || p.Contains("Far_Gun") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (s.loadType == load && s.compressionFormat == AudioCompressionFormat.Vorbis && i.loadInBackground == bed) continue;
                    s.loadType = load; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = bed ? 0.6f : 0.75f; s.preloadAudioData = true; i.defaultSampleSettings = s; i.loadInBackground = bed; i.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        public static string Build(DistrictStage stage, Transform world, System.Func<float, float, float, Vector3> W, IEnumerable<Transform> washing, Texture2D floor, Vector4 floorBox)
        {
            Import(); var g = new GameObject("Sound").transform; g.SetParent(stage.transform, false); var a = g.gameObject.AddComponent<DistrictAmbience>(); a.stage = stage; a.body = Clips(Dir, "Wind_Body")[0]; a.gust = Clips(Dir, "Wind_Gust")[0]; a.city = Clips(Dir, "City_Far")[0]; a.guns = Clips(Dir, "Far_Gun"); a.house = stage.air.hall; a.door = W(0, 118f, 0).x;
            float Top(float x, float y) => Physics.Raycast(W(x, y, 60), Vector3.down, out var h, 120f) ? h.point.y : 0f; Vector3 On(float x, float y, float up) { var p = W(x, y, 0); p.y = Top(x, y) + up; return p; }
            AudioClip[] cloth = Clips(Dir, "Cloth_"), sheet = Clips(Dir, "Sheet_"), drip = Clips(Dir, "Drip_"), creak = Clips(Citadel, "Creak_Kenney"), wood = Clips(Citadel, "Creak_rubberduck"), settle = Clips(Citadel, "Settle_"); var twigs = Clips(Dir, "Wind_Twigs")[0]; var hum = Clips(Dir, "Lamp_Hum")[0];
            var spots = new List<DistrictAmbience.Spot>(); void Spot(string n, Vector3 at, AudioClip[] c, float every, float v, float near, float far, float wind = 0, bool indoors = false, float pitch = 1f) => spots.Add(new DistrictAmbience.Spot { name = n, at = at, clips = c, every = every, volume = v, near = near, far = far, wind = wind, indoors = indoors, pitch = pitch });
            foreach (var t in washing) Spot("Washing", t.position + Vector3.down * 0.7f, cloth, 3.2f, 0.34f, 2f, 38f, 0.52f);
            foreach (var (x, y) in new[] { (59f, 46f), (71f, 46f) }) Spot("Garage roof", On(x, y, 0.1f), sheet, 11f, 0.26f, 3f, 60f, 0.66f);        // a loose sheet on two of the garages
            foreach (var (x, y) in new[] { (91f, 38.7f), (104f, 38.7f), (117f, 38.7f) }) Spot("Awning", On(x, y, -0.15f), cloth, 5f, 0.24f, 2f, 32f, 0.58f, false, 0.86f);
            Spot("Fence", On(140f, 88f, -0.5f), wood, 14f, 0.16f, 2.5f, 34f, 0.6f, false, 0.8f); Spot("Shelter", On(153f, 33f, 0f), creak, 17f, 0.14f, 2.5f, 34f, 0.62f, false, 0.72f); Spot("Broken house", W(150f, 118f, 9f), settle, 26f, 0.22f, 6f, 70f, 0f, false, 0.8f); Spot("Site", W(178f, 40f, 12f), creak, 30f, 0.30f, 14f, 150f, 0.6f, false, 0.42f);
            Spot("Cellar", W(66.3f, 125.4f, -1.55f), drip, 4.2f, 0.42f, 1.6f, 22f, 0f, true); Spot("Hall drip", W(72.3f, 119.3f, 0.05f), drip, 13f, 0.14f, 1.4f, 14f, 0f, true, 1.12f); Spot("House", W(68f, 121f, 6.4f), settle, 34f, 0.16f, 3f, 24f, 0f, true, 0.7f); a.spots = spots.ToArray();
            var beds = new List<DistrictAmbience.Bed>(); void Bed(string n, Vector3 at, AudioClip c, float v, float near, float far, bool indoors, bool wind) => beds.Add(new DistrictAmbience.Bed { name = n, at = at, clip = c, volume = v, near = near, far = far, indoors = indoors, wind = wind });
            Bed("Lamp_1", W(70.9f, 122.4f, 3.6f), hum, 0.085f, 0.8f, 8f, true, false); Bed("Lamp_2", W(70.9f, 119.5f, 3.6f), hum, 0.05f, 0.7f, 7f, true, false); Bed("Lamp_3", W(66.95f, 125.1f, 5.95f), hum, 0.06f, 0.7f, 7f, true, false);
            // where the trees stand closest: the gust is heard to come through them
            foreach (var (x, y) in Crowns(world, W)) Bed("Trees", On(x, y, 0f) + Vector3.up * 1f, twigs, 0.20f, 5f, 34f, false, true); a.beds = beds.ToArray();
            // how each place answers. Only what stands in it is heard with it; the wind has no echo
            void Place(string n, Vector3 at, float min, float max, int room, int bright, float decay, float ratio, int first, float gap, int tail, float after) { var z = new GameObject("Reverb_" + n).AddComponent<AudioReverbZone>(); z.transform.SetParent(g, false); z.transform.position = at; z.minDistance = min; z.maxDistance = max; z.reverbPreset = AudioReverbPreset.User; z.room = room; z.roomHF = bright; z.roomLF = 0; z.decayTime = decay; z.decayHFRatio = ratio; z.reflections = first; z.reflectionsDelay = gap; z.reverb = tail; z.reverbDelay = after; z.diffusion = 100; z.density = 100; z.HFReference = 5000; z.LFReference = 250; }
            Place("Hall", W(70.9f, 122.2f, 1.7f), 3.6f, 5.4f, -900, -350, 1.35f, 0.72f, -350, 0.009f, 150, 0.014f); Place("Stairs", W(67f, 122.4f, 2.6f), 3.2f, 5.2f, -750, -500, 1.9f, 0.66f, -500, 0.012f, 250, 0.020f);
            Place("Courtyard", W(80f, 82f, 2f), 34f, 58f, -1900, -900, 1.7f, 0.55f, -500, 0.085f, -500, 0.10f); Place("School_Street", W(157f, 84f, 2f), 18f, 46f, -1650, -700, 1.5f, 0.6f, -350, 0.045f, -400, 0.06f);
            var f = g.gameObject.AddComponent<DistrictFootsteps>(); f.walk = Clips(Station, "Step_Concrete_Walk_"); f.run = Clips(Station, "Step_Concrete_Run_"); f.grassWalk = Clips(Dir, "Step_Grass_Walk"); f.grassRun = Clips(Dir, "Step_Grass_Run"); f.stones = Clips("Assets/Audio/Footsteps/Gravel", "Gravel_"); f.puddle = Clips(Station, "Wet_Puddle_"); f.damp = Clips(Station, "Wet_Damp_"); f.metal = Clips(Station, "Step_Metal_"); f.shoe = Clips(Station, "Shoe_On_Metal_0"); f.map = Map(world, out f.mapBox); stage.feet = f;
            return $"{spots.Count} spots, {beds.Count} beds";
        }

        /// The middle of the five densest groups of trees near the player's way.
        static IEnumerable<(float, float)> Crowns(Transform world, System.Func<float, float, float, Vector3> W)
        {
            var o = W(0, 0, 0); var t = world.Find("Trees").Cast<Transform>().Select(q => new Vector2(o.z - q.position.z, q.position.x - o.x)).Where(q => q.x > 25 && q.x < 178 && q.y > 24 && q.y < 145).ToList(); var got = new List<Vector2>();
            for (int k = 0; k < 6; k++) { var best = t.Where(q => got.All(u => (u - q).magnitude > 24f)).OrderByDescending(q => t.Count(u => (u - q).magnitude < 13f)).FirstOrDefault(); if (best == default) break; var near = t.Where(u => (u - best).magnitude < 13f).ToList(); var mid = new Vector2(near.Average(u => u.x), near.Average(u => u.y)); got.Add(mid); yield return (mid.x, mid.y); }
        }

        /// What is drawn where on the ground, worked out as its shader does it (DistrictGround): grass and earth, standing water, rubble.
        static Texture2D Map(Transform world, out Vector4 box)
        {
            const string path = "Assets/District/Materials/District_Steps.asset"; const int w = 560, h = 800; const float step = 0.25f; var lo = new Vector2(-5f, 165f); box = new Vector4(lo.x, lo.y, 1f / (w * step), 1f / (h * step)); var ground = world.GetComponentsInChildren<MeshCollider>().First(c => c.name == "Ground_C"); var mesh = ground.sharedMesh; var tri = mesh.triangles; var col = mesh.colors; var mat = ground.GetComponent<MeshRenderer>().sharedMaterials[0]; float puddle = mat.GetFloat("_Puddle");
            var src = mat.GetTexture("_DisNoise"); var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(src, rt); var was = RenderTexture.active; RenderTexture.active = rt; var noise = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Repeat }; noise.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); noise.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            var o = new Color32[w * h]; for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
            {
                var p = new Vector2(lo.x + (i + 0.5f) * step, lo.y + (j + 0.5f) * step); if (!ground.Raycast(new Ray(new Vector3(p.x, 60, p.y), Vector3.down), out var hit, 140)) continue; int t = hit.triangleIndex * 3; var b = hit.barycentricCoordinate; var c = col[tri[t]] * b.x + col[tri[t + 1]] * b.y + col[tri[t + 2]] * b.z;
                Color slow = noise.GetPixelBilinear(p.x * 0.021f, p.y * 0.021f), mid = noise.GetPixelBilinear(p.x * 0.13f + 0.3f, p.y * 0.13f + 0.3f); float low = slow.r * 0.62f + mid.g * 0.24f + 0.0275f + 0.05f, grass = Mathf.Clamp01(1 - c.r - c.g), hard = c.r + c.g * 0.9f, wet = puddle * hard * (hit.normal.y > 0.98f ? 1f : 0f), damp = Mathf.Clamp01(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.50f, 0.66f, low)) * wet * 1.2f), pool = low > 0.657f && wet > 0.2f ? 1f : 0f;
                float stones = c.b * 1.45f - 0.12f, mud = c.g * 1.2f; bool loose = stones > Mathf.Max(c.r, Mathf.Max(mud, grass)); o[j * w + i] = new Color32((byte)(!loose && Mathf.Max(grass, mud) > c.r ? 255 : 0), (byte)(255 * Mathf.Max(damp * 0.6f, pool)), (byte)(loose ? 255 : 0), 255);
            }
            Object.DestroyImmediate(noise); var m = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!m) { m = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp }; AssetDatabase.CreateAsset(m, path); } m.SetPixels32(o); m.Apply(false, false); EditorUtility.SetDirty(m); return m;
        }
    }
}
