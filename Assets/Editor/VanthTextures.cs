using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Generates tileable PBR-style textures as PNG files (board-marked concrete, weathered concrete,
    /// dark steel, cloud noise). Seamless because all noise is periodic.
    /// If you drop real CC0 concrete textures into Assets/Art/Textures/External
    /// (any file names containing "Color" and "NormalGL", e.g. from ambientCG), those are used instead.
    /// </summary>
    public static class VanthTextures
    {
        public const string TexDir = "Assets/Art/Textures";
        public const string ExternalDir = TexDir + "/External";

        // ---------------- periodic noise ----------------
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        static int Wrap(int v, int p) { int r = v % p; return r < 0 ? r + p : r; }

        /// <summary>Value noise, periodic with (px, py) cells.</summary>
        static float Noise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, px), xb = Wrap(x0 + 1, px), ya = Wrap(y0, py), yb = Wrap(y0 + 1, py);
            float a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Fractal noise on u,v in [0,1), tileable. fx/fy = base cell counts.</summary>
        static float Fbm(float u, float v, int fx, int fy, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Noise(u * fx, v * fy, fx, fy, seed + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                fx *= 2; fy *= 2;
            }
            return sum / norm;
        }

        // ---------------- concrete ----------------
        public struct ConcreteParams
        {
            public Color baseColor;
            public float blotch, grain, streaks, seams, tieHoles, stains;
            public int seed;
        }

        public static void Concrete(string name, int size, ConcreteParams p, out Texture2D albedo, out Texture2D normal)
        {
            var col = new Color32[size * size];
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float blotch = Fbm(u, v, 3, 3, 5, p.seed);
                    float tint = Fbm(u, v, 2, 2, 3, p.seed + 500);
                    float grain = Fbm(u, v, 48, 48, 3, p.seed + 100);
                    float pores = Fbm(u, v, 96, 96, 2, p.seed + 150);
                    // Vertical rain streaks: stretched noise, stronger near panel tops.
                    float streak = Fbm(u, v, 40, 2, 3, p.seed + 200);
                    streak = Mathf.Clamp01((streak - 0.45f) * 2.2f);
                    float stain = Mathf.Clamp01((Fbm(u, v, 4, 4, 4, p.seed + 300) - 0.55f) * 3f);

                    // Formwork panel seams every half tile, tie holes at quarter points.
                    float su = Mathf.Abs((u * 2f) - Mathf.Round(u * 2f)) * 0.5f * size;
                    float sv = Mathf.Abs((v * 2f) - Mathf.Round(v * 2f)) * 0.5f * size;
                    float seam = Mathf.Max(1f - Mathf.Clamp01(su / 1.5f), 1f - Mathf.Clamp01(sv / 1.5f));
                    float hu = (u * 4f) - Mathf.Floor(u * 4f) - 0.5f;
                    float hv = (v * 4f) - Mathf.Floor(v * 4f) - 0.5f;
                    float holeDist = Mathf.Sqrt(hu * hu + hv * hv) * size / 4f;
                    float hole = 1f - Mathf.Clamp01((holeDist - 6f) / 2f); // ~3 cm tie holes

                    float shade = 1f
                        + (blotch - 0.5f) * p.blotch
                        + (grain - 0.5f) * p.grain
                        - streak * p.streaks
                        - stain * p.stains
                        - seam * p.seams
                        - hole * p.tieHoles
                        - Mathf.Clamp01(0.45f - pores) * 0.25f;

                    Color c = p.baseColor * shade;
                    // Subtle warm/cool variation.
                    c.r *= 1f + (tint - 0.5f) * 0.06f;
                    c.b *= 1f - (tint - 0.5f) * 0.06f;
                    c.a = 1f;
                    col[y * size + x] = c;

                    height[y * size + x] = grain * 0.5f + pores * 0.35f + blotch * 0.15f - seam * 0.6f - hole * 0.8f;
                }
            }
            albedo = SavePng($"{TexDir}/Concrete/{name}_Albedo.png", size, col, false, true, TextureWrapMode.Repeat);
            normal = SavePng($"{TexDir}/Concrete/{name}_Normal.png", size, NormalFromHeight(height, size, 2.2f), true, false, TextureWrapMode.Repeat);
        }

        public static void Metal(string name, int size, int seed, out Texture2D albedo, out Texture2D normal)
        {
            var col = new Color32[size * size];
            var height = new float[size * size];
            var steel = new Color(0.22f, 0.225f, 0.235f);
            var rust = new Color(0.32f, 0.2f, 0.14f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float n = Fbm(u, v, 4, 4, 5, seed);
                float fine = Fbm(u, v, 64, 64, 2, seed + 7);
                float r = Mathf.Clamp01((n - 0.55f) * 3.5f);
                Color c = Color.Lerp(steel, rust, r * 0.7f) * (0.9f + fine * 0.2f);
                c.a = 1f;
                col[y * size + x] = c;
                height[y * size + x] = fine * 0.4f + r * 0.4f;
            }
            albedo = SavePng($"{TexDir}/Metal/{name}_Albedo.png", size, col, false, true, TextureWrapMode.Repeat);
            normal = SavePng($"{TexDir}/Metal/{name}_Normal.png", size, NormalFromHeight(height, size, 1.5f), true, false, TextureWrapMode.Repeat);
        }

        /// <summary>Tileable cloud noise (R channel).</summary>
        public static Texture2D CloudSheet(string name, int size, int seed)
        {
            var col = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float n = Fbm(u, v, 4, 4, 6, seed);
                n = Mathf.Clamp01((n - 0.2f) / 0.6f);
                byte b = (byte)(n * 255f);
                col[y * size + x] = new Color32(b, b, b, 255);
            }
            return SavePng($"{TexDir}/Clouds/{name}.png", size, col, false, false, TextureWrapMode.Repeat);
        }

        /// <summary>Single soft cloud puff: noise multiplied by a radial falloff (R channel).</summary>
        public static Texture2D CloudPuff(string name, int size, int seed)
        {
            var col = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size, v = (float)y / size;
                float dx = u - 0.5f, dy = (v - 0.45f) * 1.4f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float n = Fbm(u, v, 3, 3, 5, seed);
                // Real 0..1 smoothstep (Mathf.SmoothStep interpolates between its first two arguments,
                // which left the edges grey and made every puff a visible rectangle).
                // Noise distorts the edge so the silhouette is lumpy, like a cloud.
                float edge = Mathf.Clamp01((r + (n - 0.5f) * 0.38f - 0.08f) / 0.4f);
                float fall = 1f - edge * edge * (3f - 2f * edge);
                float val = Mathf.Clamp01(fall * (0.55f + n * 0.9f) - 0.05f);
                byte b = (byte)(val * 255f);
                col[y * size + x] = new Color32(b, b, b, 255);
            }
            return SavePng($"{TexDir}/Clouds/{name}.png", size, col, false, false, TextureWrapMode.Clamp);
        }

        // ---------------- helpers ----------------
        static Color32[] NormalFromHeight(float[] h, int size, float strength)
        {
            var o = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float l = h[y * size + (x - 1 + size) % size];
                float r = h[y * size + (x + 1) % size];
                float d = h[((y - 1 + size) % size) * size + x];
                float u = h[((y + 1) % size) * size + x];
                Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                o[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            return o;
        }

        static Texture2D SavePng(string path, int size, Color32[] px, bool isNormal, bool sRGB, TextureWrapMode wrap)
        {
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply(false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !isNormal && sRGB;
            imp.wrapMode = wrap;
            imp.mipmapEnabled = true;
            imp.anisoLevel = isNormal ? 4 : 8;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Looks for user-supplied CC0 textures (ambientCG naming) in External/.</summary>
        public static bool TryFindExternal(out Texture2D albedo, out Texture2D normal)
        {
            albedo = null; normal = null;
            if (!AssetDatabase.IsValidFolder(ExternalDir)) return false;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ExternalDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (albedo == null && (n.Contains("_color") || n.Contains("albedo") || n.Contains("diff"))) albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (normal == null && (n.Contains("normalgl") || n.Contains("nor_gl") || n.EndsWith("_normal")))
                {
                    var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                    if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        imp.SaveAndReimport();
                    }
                    normal = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                }
            }
            return albedo != null;
        }
    }
}
