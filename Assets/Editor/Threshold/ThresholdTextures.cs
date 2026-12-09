using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The Threshold's surfaces, generated as tileable PBR maps (albedo, normal, and a mask whose alpha is
    /// smoothness): polished concrete for the floors (saw-cut joints, fine aggregate, soft wear), white painted brick
    /// and its one unique wall with 380 painted across it, teal painted steel for the doors, the stalker's dark skin,
    /// and a large soft variation map laid over everything at a different scale so no tile repeats visibly.
    /// Written once into Assets/Threshold/Textures (delete a file to regenerate it).
    /// </summary>
    public static class ThresholdTextures
    {
        public const string Dir = "Assets/Threshold/Textures";

        // ---------------- periodic noise (same scheme as VanthTextures) ----------------
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
        static int Wrap(int v, int p) { int r = v % p; return r < 0 ? r + p : r; }
        static float Noise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, px), xb = Wrap(x0 + 1, px), ya = Wrap(y0, py), yb = Wrap(y0 + 1, py);
            return Mathf.Lerp(Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx), Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx), fy);
        }
        static float Fbm(float u, float v, int fx, int fy, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++) { sum += Noise(u * fx, v * fy, fx, fy, seed + o * 31) * amp; norm += amp; amp *= 0.5f; fx *= 2; fy *= 2; }
            return sum / norm;
        }

        static bool Exists(string name) => File.Exists($"{Dir}/{name}.png");
        static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{name}.png");

        static Color32[] NormalFromHeight(float[] h, int w, int hgt, float strength, bool wrap = true)
        {
            var o = new Color32[w * hgt];
            for (int y = 0; y < hgt; y++)
                for (int x = 0; x < w; x++)
                {
                    int xl = wrap ? (x - 1 + w) % w : Mathf.Max(0, x - 1), xr = wrap ? (x + 1) % w : Mathf.Min(w - 1, x + 1);
                    int yd = wrap ? (y - 1 + hgt) % hgt : Mathf.Max(0, y - 1), yu = wrap ? (y + 1) % hgt : Mathf.Min(hgt - 1, y + 1);
                    Vector3 n = new Vector3((h[y * w + xl] - h[y * w + xr]) * strength, (h[yd * w + x] - h[yu * w + x]) * strength, 1f).normalized;
                    o[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return o;
        }

        static Texture2D Save(string name, int w, int h, Color32[] px, bool isNormal, bool sRGB, int maxSize = 2048, bool repeat = true)
        {
            if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
            string path = $"{Dir}/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply(false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !isNormal && sRGB;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.mipmapEnabled = true; imp.anisoLevel = 8;
            imp.maxTextureSize = maxSize;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.alphaIsTransparency = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------- polished concrete ----------------
        /// <summary>
        /// Ground and polished concrete, one tile = one 4 m slab with saw-cut joints at its edges. Albedo: a fine
        /// exposed aggregate in a smooth paste, soft cloudy variation. Mask alpha: smoothness, high, dulled along the
        /// joints and by faint wear. Normal: almost flat, a faint ripple from the trowel and the joints.
        /// </summary>
        public static void Polished(int size, out Texture2D albedo, out Texture2D normal, out Texture2D mask)
        {
            const string A = "Thr_Polished_Albedo", N = "Thr_Polished_Normal", M = "Thr_Polished_Mask";
            if (Exists(A) && Exists(N) && Exists(M)) { albedo = Load(A); normal = Load(N); mask = Load(M); return; }
            var col = new Color32[size * size]; var gloss = new Color32[size * size]; var hgt = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float cloud = Fbm(u, v, 3, 3, 5, 11);
                    float fine = Fbm(u, v, 64, 64, 2, 12);
                    // Aggregate: small stones cut flat by the grinding, each its own shade.
                    float cx = u * 180f, cy = v * 180f; int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
                    float stone = 0f, shade = 0.5f;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int gx = ix + ox, gy = iy + oy;
                            float px = gx + Hash(Wrap(gx, 180), Wrap(gy, 180), 21), py = gy + Hash(Wrap(gx, 180), Wrap(gy, 180), 22);
                            float r = 0.18f + 0.3f * Hash(Wrap(gx, 180), Wrap(gy, 180), 23);
                            float d = Mathf.Sqrt((cx - px) * (cx - px) + (cy - py) * (cy - py));
                            float s = Mathf.Clamp01((r - d) * 6f);
                            if (s > stone) { stone = s; shade = Hash(Wrap(gx, 180), Wrap(gy, 180), 24); }
                        }
                    stone *= Hash(ix, iy, 25) > 0.45f ? 1f : 0f;
                    float edgeU = Mathf.Min(u, 1f - u) * size, edgeV = Mathf.Min(v, 1f - v) * size;
                    float joint = 1f - Mathf.Clamp01((Mathf.Min(edgeU, edgeV) - 1.2f) / 1.6f);   // a 3 mm saw cut
                    float wear = Mathf.Clamp01((Fbm(u, v, 6, 6, 4, 31) - 0.58f) * 3f);
                    float b = 0.86f + (cloud - 0.5f) * 0.22f + (fine - 0.5f) * 0.05f;
                    b = Mathf.Lerp(b, 0.62f + shade * 0.55f, stone * 0.55f);
                    b *= 1f - joint * 0.55f;
                    var c = new Color(0.47f, 0.475f, 0.48f) * b;
                    c.r *= 1f + (cloud - 0.5f) * 0.05f; c.b *= 1f - (cloud - 0.5f) * 0.04f; c.a = 1f;
                    col[y * size + x] = c;
                    float sm = Mathf.Clamp01(0.86f - wear * 0.16f - joint * 0.5f - (fine - 0.5f) * 0.06f + stone * 0.04f);
                    gloss[y * size + x] = new Color(0f, 0f, 0f, sm);
                    hgt[y * size + x] = fine * 0.12f + cloud * 0.08f - joint * 1.2f;
                }
            albedo = Save(A, size, size, col, false, true);
            normal = Save(N, size, size, NormalFromHeight(hgt, size, size, 1.4f), true, false);
            mask = Save(M, size, size, gloss, false, false);
        }

        // ---------------- painted brick ----------------
        // One tile: 8 bricks across (0.25 m pitch) and 26 courses (0.075 m), 2.0 x 1.95 m, running bond.
        public const float BrickTileW = 2.0f, BrickTileH = 1.95f;
        const float Pitch = 0.25f, Course = 0.075f, Mortar = 0.011f;

        /// <summary>Brick field at wall position (metres): face (0..1 into the brick), brick id, mortar.</summary>
        static void Brick(float wx, float wy, out float face, out int idx, out int idy, out float edge)
        {
            int row = Mathf.FloorToInt(wy / Course);
            float off = (row & 1) == 1 ? Pitch * 0.5f : 0f;
            int col = Mathf.FloorToInt((wx + off) / Pitch);
            float lx = (wx + off) - col * Pitch, ly = wy - row * Course;
            float dx = Mathf.Min(lx, Pitch - lx), dy = Mathf.Min(ly, Course - ly);
            edge = Mathf.Min(dx, dy) - Mortar * 0.5f;         // < 0 in the mortar joint
            face = Mathf.Clamp01(edge / 0.006f);              // rounded arris over 6 mm
            idx = col; idy = row;
        }

        /// <summary>
        /// White painted brick: the paint pools in the joints (slightly greyer and rougher), each brick a hair
        /// different in tone, the surface pitted under the paint, a few bricks with old marks showing through.
        /// `digits` paints the 380 over it (the one wall that is unique).
        /// </summary>
        static void BrickPixels(int w, int h, float metresW, float metresH, bool wrap, System.Func<float, float, float> paint,
            out Color32[] col, out float[] hgt, out Color32[] gloss)
        {
            col = new Color32[w * h]; hgt = new float[w * h]; gloss = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float wx = (x + 0.5f) / w * metresW, wy = (y + 0.5f) / h * metresH;
                    Brick(wx, wy, out float face, out int bx, out int by, out float edge);
                    int hx = wrap ? Wrap(bx, Mathf.RoundToInt(metresW / Pitch)) : bx, hy = wrap ? Wrap(by, Mathf.RoundToInt(metresH / Course)) : by;
                    float tone = Hash(hx, hy, 41), mark = Hash(hx, hy, 42);
                    float u = wx / metresW, v = wy / metresH;
                    int fx = Mathf.Max(1, Mathf.RoundToInt(metresW * 40f)), fy = Mathf.Max(1, Mathf.RoundToInt(metresH * 40f));
                    float pit = Fbm(u, v, fx, fy, 3, 43);
                    float blot = Fbm(u, v, Mathf.Max(1, Mathf.RoundToInt(metresW * 3f)), Mathf.Max(1, Mathf.RoundToInt(metresH * 3f)), 4, 44);
                    float mortar = 1f - face;
                    float b = 0.9f + (tone - 0.5f) * 0.05f + (pit - 0.5f) * 0.06f - mortar * 0.09f + (blot - 0.5f) * 0.04f;
                    if (mark > 0.93f) b -= Mathf.Clamp01((Fbm(u, v, fx / 4 + 1, fy / 4 + 1, 3, 45) - 0.45f) * 2f) * 0.1f; // old marks under the paint
                    var c = new Color(0.93f, 0.925f, 0.905f) * b;
                    float p = paint != null ? paint(wx, wy) : 0f;     // black paint (the number)
                    float paintPit = 1f - Mathf.Clamp01((pit - 0.66f) * 5f) * 0.25f * face;    // a little white showing in the pits
                    c = Color.Lerp(c, new Color(0.028f, 0.028f, 0.03f) * (1f + (pit - 0.5f) * 0.4f), p * paintPit);
                    c.a = 1f;
                    col[y * w + x] = c;
                    hgt[y * w + x] = face * 1f - mortar * 0.4f + (pit - 0.5f) * 0.35f + (tone - 0.5f) * 0.1f;
                    float sm = Mathf.Lerp(0.36f + (pit - 0.5f) * 0.1f, 0.18f, mortar);
                    sm = Mathf.Lerp(sm, 0.52f, p * face);               // the black paint is a little glossier
                    gloss[y * w + x] = new Color(0f, 0f, 0f, sm);
                }
        }

        public static void PaintedBrick(int size, out Texture2D albedo, out Texture2D normal, out Texture2D mask)
        {
            const string A = "Thr_Brick_Albedo", N = "Thr_Brick_Normal", M = "Thr_Brick_Mask";
            if (Exists(A) && Exists(N) && Exists(M)) { albedo = Load(A); normal = Load(N); mask = Load(M); return; }
            BrickPixels(size, size, BrickTileW, BrickTileH, true, null, out var col, out var hgt, out var gloss);
            albedo = Save(A, size, size, col, false, true);
            normal = Save(N, size, size, NormalFromHeight(hgt, size, size, 5f), true, false);
            mask = Save(M, size, size, gloss, false, false);
        }

        /// <summary>
        /// The 380 wall: one texture for the whole wall (wallW x wallH metres), bricks continuing the same bond as the
        /// tiled walls, and the number painted on it in a heavy grotesque, as in the reference: "3" nearest the back
        /// corner. digitsLeft..: where the number sits on the wall (metres from the left edge as seen from inside).
        /// </summary>
        public static void Wall380(float wallW, float wallH, float left, float bottom, float digitH, out Texture2D albedo, out Texture2D normal, out Texture2D mask)
        {
            const string A = "Thr_Wall380_Albedo", N = "Thr_Wall380_Normal", M = "Thr_Wall380_Mask";
            if (Exists(A) && Exists(N) && Exists(M)) { albedo = Load(A); normal = Load(N); mask = Load(M); return; }
            int w = 4096, h = Mathf.RoundToInt(w * wallH / wallW);
            float dW = digitH * 0.62f, gap = digitH * 0.075f, stroke = digitH * 0.185f;
            System.Func<float, float, float> paint = (wx, wy) =>
            {
                float d = float.MaxValue;
                for (int k = 0; k < 3; k++)
                {
                    float ox = left + k * (dW + gap);
                    var p = new Vector2(wx - ox, wy - bottom);
                    if (p.x < -0.1f || p.x > dW + 0.1f || p.y < -0.1f || p.y > digitH + 0.1f) continue;
                    d = Mathf.Min(d, Digit(k == 0 ? 3 : k == 1 ? 8 : 0, p, dW, digitH, stroke));
                }
                return Mathf.Clamp01(0.5f - d / 0.0025f);
            };
            BrickPixels(w, h, wallW, wallH, false, paint, out var col, out var hgt, out var gloss);
            albedo = Save(A, w, h, col, false, true, 4096, false);
            normal = Save(N, w, h, NormalFromHeight(hgt, w, h, 5f * w / 2048f * BrickTileW / wallW, false), true, false, 4096, false);
            mask = Save(M, w, h, gloss, false, false, 4096, false);
        }

        // Signed distance to an ellipse outline (Newton on the angle), then the stroke.
        static float EllipseRing(Vector2 p, Vector2 c, float a, float b, float stroke, out float angle)
        {
            Vector2 q = p - c;
            angle = Mathf.Atan2(q.y / b, q.x / a) * Mathf.Rad2Deg;
            float t = Mathf.Atan2(q.y * a, q.x * b);
            for (int i = 0; i < 4; i++)
            {
                float ct = Mathf.Cos(t), st = Mathf.Sin(t);
                Vector2 e = new Vector2(a * ct, b * st), de = new Vector2(-a * st, b * ct), dde = new Vector2(-a * ct, -b * st);
                Vector2 r = e - q;
                float f = Vector2.Dot(r, de), df = Vector2.Dot(de, de) + Vector2.Dot(r, dde);
                if (Mathf.Abs(df) > 1e-6f) t -= f / df;
            }
            Vector2 n = new Vector2(a * Mathf.Cos(t), b * Mathf.Sin(t));
            return Vector2.Distance(q, n) - stroke * 0.5f;
        }

        /// <summary>Distance to a heavy sans-serif digit (3, 8 or 0) in a box w x h (origin bottom-left).</summary>
        static float Digit(int n, Vector2 p, float w, float h, float s)
        {
            float hs = s * 0.5f;
            if (n == 0) return EllipseRing(p, new Vector2(w * 0.5f, h * 0.5f), w * 0.5f - hs, h * 0.5f - hs, s, out _);
            // Bowls of 8 and 3: an upper one a little narrower than the lower, meeting at the waist.
            float upH = h * 0.47f, loH = h * 0.555f;
            var cu = new Vector2(w * 0.5f, h - upH * 0.5f); float au = w * 0.44f - hs, bu = upH * 0.5f - hs;
            var cl = new Vector2(w * 0.5f, loH * 0.5f); float al = w * 0.5f - hs, bl = loH * 0.5f - hs;
            float du = EllipseRing(p, cu, au, bu, s, out float angU);
            float dl = EllipseRing(p, cl, al, bl, s, out float angL);
            if (n == 8) return Mathf.Min(du, dl);
            // 3: both bowls open on the left; the upper ends at its terminal (upper left) and at the waist, the lower
            // starts at the waist and ends at its terminal (lower left).
            float cutU = OutsideArc(angU, -112f, 152f), cutL = OutsideArc(angL, -152f, 112f);
            float a = cutU > 0f ? Mathf.Max(du, cutU * h * 0.02f) : du;
            float b = cutL > 0f ? Mathf.Max(dl, cutL * h * 0.02f) : dl;
            // The waist: a short bar from the middle of the junction toward the left.
            Vector2 wa = new Vector2(w * 0.34f, h - upH + hs * 0.2f), wb = new Vector2(w * 0.6f, h - upH + hs * 0.2f);
            Vector2 ab = wb - wa; float tt = Mathf.Clamp01(Vector2.Dot(p - wa, ab) / ab.sqrMagnitude);
            float bar = Vector2.Distance(p, wa + ab * tt) - hs;
            return Mathf.Min(bar, Mathf.Min(a, b));
        }

        /// <summary>How far (degrees) an angle lies outside the kept arc [from, to] (0 inside).</summary>
        static float OutsideArc(float ang, float from, float to)
        {
            if (ang >= from && ang <= to) return 0f;
            return Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(ang, from)), Mathf.Abs(Mathf.DeltaAngle(ang, to)));
        }

        // ---------------- painted steel (teal) ----------------
        /// <summary>Teal enamel on steel: an even colour with a faint orange-peel texture and very light wear.</summary>
        public static void TealPaint(int size, out Texture2D albedo, out Texture2D normal, out Texture2D mask)
        {
            const string A = "Thr_Teal_Albedo", N = "Thr_Teal_Normal", M = "Thr_Teal_Mask";
            if (Exists(A) && Exists(N) && Exists(M)) { albedo = Load(A); normal = Load(N); mask = Load(M); return; }
            var col = new Color32[size * size]; var gloss = new Color32[size * size]; var hgt = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float peel = Fbm(u, v, 48, 48, 2, 61), cloud = Fbm(u, v, 3, 3, 4, 62), scuff = Mathf.Clamp01((Fbm(u, v, 24, 6, 3, 63) - 0.7f) * 4f);
                    var c = new Color(0.012f, 0.27f, 0.25f) * (0.97f + (cloud - 0.5f) * 0.06f) ; // linear-ish teal, read as sRGB below
                    c = new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b));
                    c = Color.Lerp(c, new Color(0.42f, 0.5f, 0.49f), scuff * 0.12f); c.a = 1f;
                    col[y * size + x] = c;
                    gloss[y * size + x] = new Color(0f, 0f, 0f, 0.58f - scuff * 0.15f + (peel - 0.5f) * 0.04f);
                    hgt[y * size + x] = peel * 0.5f;
                }
            albedo = Save(A, size, size, col, false, true);
            normal = Save(N, size, size, NormalFromHeight(hgt, size, size, 0.9f), true, false);
            mask = Save(M, size, size, gloss, false, false);
        }

        // ---------------- the stalker's skin ----------------
        /// <summary>Near-black skin, stretched lengthwise: long faint folds and a fine grain, a dull sheen.</summary>
        public static void Skin(int size, out Texture2D albedo, out Texture2D normal)
        {
            const string A = "Thr_Skin_Albedo", N = "Thr_Skin_Normal";
            if (Exists(A) && Exists(N)) { albedo = Load(A); normal = Load(N); return; }
            var col = new Color32[size * size]; var hgt = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float folds = Fbm(u, v, 24, 3, 3, 71), grain = Fbm(u, v, 128, 96, 2, 72), blot = Fbm(u, v, 4, 4, 3, 73);
                    float b = 0.045f + (blot - 0.5f) * 0.02f + (grain - 0.5f) * 0.01f;
                    col[y * size + x] = new Color(b, b * 0.98f, b * 1.04f, 1f);
                    hgt[y * size + x] = folds * 0.9f + grain * 0.25f;
                }
            albedo = Save(A, size, size, col, false, true);
            normal = Save(N, size, size, NormalFromHeight(hgt, size, size, 2.4f), true, false);
        }

        // ---------------- variation ----------------
        /// <summary>
        /// Soft large-scale variation around mid grey (for URP's detail albedo, x2 multiply): laid over walls and
        /// floors at an odd scale so the repeating tiles beneath never line up.
        /// </summary>
        public static Texture2D Variation(int size)
        {
            const string A = "Thr_Variation";
            if (Exists(A)) return Load(A);
            var col = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float n = Fbm(u, v, 4, 4, 6, 81);
                    float s = Mathf.Clamp01((Fbm(u, v, 3, 9, 4, 82) - 0.55f) * 2.5f);  // faint vertical staining
                    float g = Mathf.Clamp01(0.5f + (n - 0.5f) * 0.32f - s * 0.08f);
                    col[y * size + x] = new Color(g, g, g, 1f);
                }
            return Save(A, size, size, col, false, false, 1024);
        }
    }
}
