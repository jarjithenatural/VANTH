using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>What the district's surfaces are made of: texture import and one line per material. Colours are linear and multiply the scan.</summary>
    public static class DistrictLook
    {
        const string Tex = "Assets/District/Textures/", Mats = "Assets/District/Materials/";
        const string List = "Assets/Editor/District/DistrictMaterials.txt";
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Texture2D T(string n) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n); if (!t) Debug.LogError("[district] no texture " + n); return t; }
        public static Material Mat(string name, string shader)
        {
            var s = Shader.Find(shader); if (!s) { Debug.LogError("[district] no shader " + shader); return null; } var p = Mats + "District_" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) { var fresh = new Material(s) { name = m.name }; EditorUtility.CopySerialized(fresh, m); Object.DestroyImmediate(fresh); } if (m.HasProperty("_DisNoise")) m.SetTexture("_DisNoise", T("Dis_Noise.png")); EditorUtility.SetDirty(m); return m;
        }
        static void Scan(Material m, string name, string suffix = "") { m.SetTexture("_BaseMap" + suffix, T($"Dis_{name}_Color.jpg")); m.SetTexture("_NormalMap" + suffix, T($"Dis_{name}_Normal.jpg")); m.SetTexture("_MaskMap" + suffix, T($"Dis_{name}_Mask.jpg")); }

        public static string Materials()
        {
            int n = 0; char[] sp = { ' ' };
            foreach (var line in File.ReadAllLines(List))
            {
                var c = line.Trim().Split('|'); if (c.Length < 5 || line[0] == '#') continue; string[] P(int i) => c[i].Split(sp, System.StringSplitOptions.RemoveEmptyEntries);
                var m = Mat(c[0].Trim(), "Vanth/DistrictSurface"); var a = P(1); Scan(m, a[0]); m.SetFloat("_Tile", F(a[1])); var t = P(2); m.SetVector("_Tint", new Vector4(F(t[0]), F(t[1]), F(t[2]), 1)); var u = P(3); bool under = u.Length > 0; m.SetFloat("_Under", under ? 1 : 0); SetKey(m, "_UNDER", under);
                if (under) { Scan(m, u[0], "2"); m.SetFloat("_Tile2", F(u[1])); m.SetVector("_Tint2", new Vector4(F(u[2]), F(u[3]), F(u[4]), 1)); }
                var k = P(4).Select(F).ToArray(); string[] names = { "_Loss", "_Streak", "_Grime", "_Wet", "_Vary", "_Keep", "_Rough", "_Metal" }; for (int i = 0; i < names.Length; i++) m.SetFloat(names[i], k[i]);
                bool joints = c.Length > 5; m.SetFloat("_Joints", joints ? 1 : 0); SetKey(m, "_JOINTS", joints); if (joints) { var j = P(5).Select(F).ToArray(); m.SetVector("_Block", new Vector4(j[0], j[1], j[2], j[3])); }
                m.enableInstancing = true; if (c[0].Trim() is "sheet" or "tape" or "paper" or "green" or "white" or "charred" or "car_burnt" or "awning_a" or "awning_b" or "awning_c" or "leaf" or "laundry" or "laundry2") m.SetFloat("_Cull", 0); SetKey(m, "_SWAY_CLOTH", c[0].StartsWith("laundry")); SetKey(m, "_SWAY_TREE", c[0].Trim() == "bark"); int slabs = c[0].Trim() switch { "pave" => 6, "in_floor" => 4, _ => 0 }; m.SetFloat("_Slabs", slabs); SetKey(m, "_SLABS", slabs > 0); n++;
            }
            var g = Mat("ground", "Vanth/DistrictGround"); foreach (var (slot, name) in new[] { ("_A", "Asphalt"), ("_B", "RoadBroken"), ("_M", "Mud"), ("_G", "Grass"), ("_D", "Debris") }) { g.SetTexture(slot + "0", T($"Dis_{name}_Color.jpg")); g.SetTexture(slot + "1", T($"Dis_{name}_Normal.jpg")); g.SetTexture(slot + "2", T($"Dis_{name}_Mask.jpg")); } g.SetTexture("_L0", T("Dis_Litter_Color.jpg")); g.SetVector("_TintA", new Vector4(0.31f, 0.31f, 0.318f, 1));
            // downloaded pieces have their own unwrap; the blue of their mask says what is metal
            foreach (var f in Directory.GetFiles(Tex, "Dis_P_*_Color.jpg"))
            {
                var k = Path.GetFileName(f); k = k.Substring(4, k.Length - 14); var m = Mat(k, "Vanth/DistrictSurface"); Scan(m, k); m.SetFloat("_Tile", 1); m.SetFloat("_OwnMask", 1); SetKey(m, "_OWNMASK", true); m.SetFloat("_Metal", 1); m.SetFloat("_Vary", 0.12f); m.SetFloat("_Streak", 0); m.SetFloat("_Grime", 0.25f); m.SetFloat("_Wet", 0.15f); m.SetFloat("_Loss", 0); m.SetFloat("_Keep", 0.8f); if (k.Contains("shelves")) m.SetVector("_Tint", new Vector4(0.52f, 0.47f, 0.43f, 1)); m.enableInstancing = true; if (k.Contains("weed") || k.Contains("shrub") || k.Contains("trash") || k.Contains("branch")) m.SetFloat("_Cull", 0); n++;
            }
            // what lies on other surfaces: kind, tint, wear, smoothness
            foreach (var (k, kind, tint, wear, smooth) in new[] { ("posters", 0, new Vector4(0.80f, 0.78f, 0.74f, 1), 0.5f, 0.12f), ("roadpaint", 1, new Vector4(0.36f, 0.35f, 0.32f, 1), 0.80f, 0.2f), ("blood", 2, new Vector4(0.050f, 0.0060f, 0.0045f, 1), 0f, 0.62f), ("scorch", 3, new Vector4(0.012f, 0.0115f, 0.011f, 0.9f), 0f, 0.05f), ("shade", 3, new Vector4(0.006f, 0.006f, 0.006f, 0.85f), 0f, 0f), ("patch", 4, new Vector4(0.20f, 0.20f, 0.21f, 1), 0f, 0.2f) })
            {
                var m = Mat(k, "Vanth/DistrictDecal"); string[] kinds = { "SHEET", "PAINT", "SPLAT", "STAIN", "PATCH" }; m.SetFloat("_Kind", kind); for (int i = 0; i < kinds.Length; i++) SetKey(m, "_KIND_" + kinds[i], i == kind); m.SetVector("_Tint", tint); m.SetFloat("_Wear", wear); m.SetFloat("_Smooth", smooth); m.SetTexture("_BaseMap", kind == 0 ? T("Dis_Posters.png") : kind == 4 ? T("Dis_Asphalt_Color.jpg") : null); m.renderQueue = kind == 4 ? 2485 : kind == 3 ? 2492 : kind == 1 ? 2488 : 2490; n++;
            }
            foreach (var (k, crack, dust) in new[] { ("glass_car", 0, 0.55f), ("glass_crack", 1, 0.5f), ("glass", 1, 0.4f) }) { var m = Mat(k, "Vanth/DistrictGlass"); m.SetFloat("_Cracked", crack); SetKey(m, "_CRACKED", crack == 1); m.SetFloat("_Dust", dust); n++; }
            var modes = new[] { ("city", "HOUSES"), ("far_ground", "GROUND"), ("city_water", "WATER"), ("city_tree", "TREES") }; for (int k = 0; k < modes.Length; k++) { var m = Mat(modes[k].Item1, "Vanth/DistrictCity"); m.SetFloat("_Mode", k); m.SetFloat("_Valley", 0.72f); foreach (var q in modes) SetKey(m, "_MODE_" + q.Item2, q.Item2 == modes[k].Item2); n++; }
            Mat("ash", "Vanth/DistrictSurface"); Mat("ashfall", "Vanth/DistrictAsh");
            Mat("grassblade", "Vanth/DistrictGrass"); { var m = Mat("twig", "Vanth/DistrictGrass"); m.SetVector("_ColA", new Vector4(0.105f, 0.092f, 0.078f, 1)); m.SetVector("_ColB", new Vector4(0.052f, 0.045f, 0.039f, 1)); m.SetFloat("_Width", 0.0030f); m.SetFloat("_Near", 600); m.SetFloat("_Far", 1200); m.SetFloat("_Wind", 1); } Mat("lamp_lit", "Vanth/DistrictSurface").SetVector("_Emit", new Vector4(5f, 4.1f, 2.7f, 0)); Mat("lampface", "Vanth/DistrictSurface").SetVector("_Emit", new Vector4(3.4f, 3.8f, 4f, 0)); Mat("lamp_dim", "Vanth/DistrictSurface").SetVector("_Emit", new Vector4(1.7f, 1.35f, 0.85f, 0));
            var w = Mat("window", "Vanth/DistrictWindow"); w.SetTexture("_Inside", T("Dis_PlasterOld_Color.jpg")); foreach (var q in new[] { g, w }) EditorUtility.SetDirty(q);
            AssetDatabase.SaveAssets(); return n + 2 + " materials";
        }
        static void SetKey(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

        /// Texture import, a few at a time: the high-quality compression of a 4K picture takes several seconds.
        public static string Import(int part, int parts)
        {
            var all = Directory.GetFiles(Tex).Where(f => f.EndsWith(".jpg") || f.EndsWith(".png")).OrderBy(f => f).ToArray(); int n = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (i % parts != part) continue; var p = all[i].Replace('\\', '/'); if (!AssetImporter.GetAtPath(p)) AssetDatabase.ImportAsset(p); var t = (TextureImporter)AssetImporter.GetAtPath(p); bool normal = p.Contains("_Normal"), mask = p.Contains("_Mask") || p.Contains("_Noise"); if (t.userData == "district 1") continue;
                t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = !normal && !mask; t.mipmapEnabled = true; t.streamingMipmaps = true; t.wrapMode = p.Contains("Posters") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.alphaIsTransparency = p.Contains("Posters"); t.anisoLevel = 8; t.maxTextureSize = 4096; t.textureCompression = mask && !p.Contains("_Noise") ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ; t.userData = "district 1"; t.SaveAndReimport(); n++;
            }
            return $"part {part}: {n} imported";
        }
    }
}
