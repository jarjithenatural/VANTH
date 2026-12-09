using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The seven fragments' outlines (front view, metres, up is +Y). Each is a different piece broken off the same
    /// carved stone: none of them a triangle, ring or square. The builder extrudes them into meshes; the HUD
    /// rasterizes the same outlines as its small marks, so the mark always matches the piece.
    /// </summary>
    public static class FragmentShapes
    {
        public static readonly string[] Names = { "Tine", "Crook", "Stair", "Key", "Spine", "Kink", "Crown" };

        public static readonly Vector2[][] Outlines =
        {
            // 0 Tine: a two-pronged fork, prongs of uneven length.
            new[] { V(-0.07f,-0.34f), V(0.07f,-0.34f), V(0.06f,0.02f), V(0.15f,0.10f), V(0.13f,0.38f), V(0.08f,0.38f), V(0.07f,0.13f), V(0.01f,0.08f),
                    V(-0.05f,0.12f), V(-0.06f,0.30f), V(-0.11f,0.30f), V(-0.12f,0.07f), V(-0.06f,0.01f) },
            // 1 Crook: a shepherd's hook bent back on itself, broken at the end.
            new[] { V(-0.05f,-0.36f), V(0.04f,-0.36f), V(0.04f,0.18f), V(0.08f,0.27f), V(0.15f,0.27f), V(0.17f,0.18f), V(0.13f,0.12f), V(0.17f,0.09f),
                    V(0.23f,0.17f), V(0.21f,0.31f), V(0.13f,0.36f), V(0.03f,0.34f), V(-0.04f,0.25f) },
            // 2 Stair: a shard stepped on one side like a flight of steps.
            new[] { V(-0.16f,-0.30f), V(0.17f,-0.30f), V(0.17f,-0.17f), V(0.09f,-0.17f), V(0.09f,-0.03f), V(0.01f,-0.03f), V(0.01f,0.11f), V(-0.07f,0.11f),
                    V(-0.07f,0.26f), V(-0.12f,0.33f), V(-0.17f,0.24f) },
            // 3 Key: a bar with a notched bit and a broken bow.
            new[] { V(-0.04f,-0.34f), V(0.12f,-0.34f), V(0.12f,-0.26f), V(0.06f,-0.26f), V(0.06f,-0.21f), V(0.11f,-0.21f), V(0.11f,-0.14f), V(0.04f,-0.14f),
                    V(0.04f,0.16f), V(0.12f,0.20f), V(0.13f,0.33f), V(0.02f,0.38f), V(-0.10f,0.33f), V(-0.11f,0.21f), V(-0.04f,0.16f) },
            // 4 Spine: a long blade with barbs down one edge.
            new[] { V(0.00f,-0.40f), V(0.06f,-0.30f), V(0.05f,-0.16f), V(0.12f,-0.12f), V(0.05f,-0.06f), V(0.05f,0.06f), V(0.12f,0.10f), V(0.05f,0.16f),
                    V(0.04f,0.30f), V(0.00f,0.42f), V(-0.05f,0.30f), V(-0.06f,-0.28f) },
            // 5 Kink: a sliver bent sharply twice, like a lightning-struck rod.
            new[] { V(-0.12f,-0.36f), V(-0.04f,-0.36f), V(0.06f,-0.05f), V(-0.02f,0.00f), V(0.12f,0.38f), V(0.04f,0.38f), V(-0.10f,0.06f), V(-0.02f,0.01f) },
            // 6 Crown: three uneven spikes on a broken base.
            new[] { V(-0.18f,-0.22f), V(0.18f,-0.20f), V(0.16f,0.02f), V(0.13f,0.26f), V(0.08f,0.04f), V(0.03f,0.36f), V(-0.03f,0.06f), V(-0.10f,0.22f),
                    V(-0.13f,0.00f), V(-0.20f,-0.06f) },
        };

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        static float EdgeDistance(Vector2[] poly, Vector2 p)
        {
            float d = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(p, a + ab * t));
            }
            return d;
        }

        /// <summary>The outline as a small white mark (antialiased), for the HUD.</summary>
        public static Texture2D Glyph(int k, int n = 64)
        {
            var poly = Outlines[k];
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            float span = 0.88f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(((x + 0.5f) / n - 0.5f) * span, ((y + 0.5f) / n - 0.5f) * span);
                    float d = EdgeDistance(poly, p) * n / span;
                    float a = Inside(poly, p) ? Mathf.Clamp01(0.5f + d) : Mathf.Clamp01(0.5f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }
    }
}
