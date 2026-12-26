using System;
using UnityEngine;

namespace Vanth.Messaging
{
    /// <summary>The picture of the device: 160 x 144 dots of one colour, and an own small alphabet of 5 x 7 dots. (0, 0) is the upper left dot.</summary>
    public class DotScreen : IDisposable
    {
        public const int W = 160, H = 144, Advance = 6, LineHeight = 9;
        public Texture2D Picture { get; }
        readonly byte[] dots = new byte[W * H], sent = new byte[W * H]; bool first = true;

        public DotScreen() { Picture = new Texture2D(W, H, TextureFormat.R8, true, true) { name = "Messenger", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave }; }
        public void Dispose() { if (Picture) UnityEngine.Object.Destroy(Picture); }

        public void Clear() => Array.Clear(dots, 0, dots.Length);
        public void Dot(int x, int y, byte v) { if (x >= 0 && x < W && y >= 0 && y < H) dots[(H - 1 - y) * W + x] = v; }
        public void Fill(int x, int y, int w, int h, byte v) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Dot(i, j, v); }
        public void Frame(int x, int y, int w, int h, byte v) { Fill(x, y, w, 1, v); Fill(x, y + h - 1, w, 1, v); Fill(x, y, 1, h, v); Fill(x + w - 1, y, 1, h, v); }

        /// <summary>on = false: dark letters, for lines that lie on a bright bar. top: nothing above this row is drawn.</summary>
        public void Text(int x, int y, string s, byte v, int top = 0, int big = 1)
        {
            foreach (char c in s)
            {
                int g = Index(c) * 8; for (int j = 0; j < 8; j++) for (int i = 0; i < 5; i++) if ((Glyphs[g + j] >> (4 - i) & 1) != 0) for (int b = 0; b < big; b++) for (int a = 0; a < big; a++) if (y + j * big + b >= top) Dot(x + i * big + a, y + j * big + b, v);
                x += Advance * big;
            }
        }

        /// <summary>Sends the picture to the graphics card, but only if it is another one.</summary>
        public bool Show()
        {
            if (!first && ((ReadOnlySpan<byte>)dots).SequenceEqual(sent)) return false; first = false; Buffer.BlockCopy(dots, 0, sent, 0, dots.Length); Picture.SetPixelData(dots, 0); Picture.Apply(true); return true;
        }

        const string Letters = " abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,?!'-:/><+_\"()";
        static int Index(char c) { int i = Letters.IndexOf(c); return i < 0 ? 0 : i; }
        public static bool Knows(char c) => Letters.IndexOf(c) >= 0;
        static readonly byte[] Glyphs = Read(
            "0 0 0 0 0 0 0 0;0 0 E 1 F 11 F 0;10 10 16 19 11 11 1E 0;0 0 E 10 10 11 E 0;1 1 D 13 11 11 F 0;0 0 E 11 1F 10 E 0;6 9 8 1C 8 8 8 0;0 0 F 11 11 F 1 E;10 10 16 19 11 11 11 0;4 0 C 4 4 4 E 0;2 0 6 2 2 2 12 C;10 10 12 14 18 14 12 0;C 4 4 4 4 4 E 0;0 0 1A 15 15 11 11 0;" +
            "0 0 16 19 11 11 11 0;0 0 E 11 11 11 E 0;0 0 1E 11 11 1E 10 10;0 0 D 13 11 F 1 1;0 0 16 19 10 10 10 0;0 0 E 10 E 1 1E 0;8 8 1C 8 8 9 6 0;0 0 11 11 11 13 D 0;0 0 11 11 11 A 4 0;0 0 11 11 15 15 A 0;0 0 11 A 4 A 11 0;0 0 11 11 11 F 1 E;0 0 1F 2 4 8 1F 0;" +
            "E 11 11 1F 11 11 11 0;1E 11 11 1E 11 11 1E 0;E 11 10 10 10 11 E 0;1C 12 11 11 11 12 1C 0;1F 10 10 1E 10 10 1F 0;1F 10 10 1E 10 10 10 0;E 11 10 17 11 11 F 0;11 11 11 1F 11 11 11 0;E 4 4 4 4 4 E 0;7 2 2 2 2 12 C 0;11 12 14 18 14 12 11 0;10 10 10 10 10 10 1F 0;11 1B 15 15 11 11 11 0;" +
            "11 11 19 15 13 11 11 0;E 11 11 11 11 11 E 0;1E 11 11 1E 10 10 10 0;E 11 11 11 15 12 D 0;1E 11 11 1E 14 12 11 0;F 10 10 E 1 1 1E 0;1F 4 4 4 4 4 4 0;11 11 11 11 11 11 E 0;11 11 11 11 11 A 4 0;11 11 11 15 15 15 A 0;11 11 A 4 A 11 11 0;11 11 11 A 4 4 4 0;1F 1 2 4 8 10 1F 0;" +
            "E 11 13 15 19 11 E 0;4 C 4 4 4 4 E 0;E 11 1 2 4 8 1F 0;1F 2 4 2 1 11 E 0;2 6 A 12 1F 2 2 0;1F 10 1E 1 1 11 E 0;6 8 10 1E 11 11 E 0;1F 1 2 4 8 8 8 0;E 11 11 E 11 11 E 0;E 11 11 F 1 2 C 0;" +
            "0 0 0 0 0 C C 0;0 0 0 0 0 C 4 8;E 11 1 2 4 0 4 0;4 4 4 4 4 0 4 0;C 4 8 0 0 0 0 0;0 0 0 1F 0 0 0 0;0 C C 0 C C 0 0;0 1 2 4 8 10 0 0;8 4 2 1 2 4 8 0;2 4 8 10 8 4 2 0;0 4 4 1F 4 4 0 0;0 0 0 0 0 0 1F 0;A A A 0 0 0 0 0;2 4 8 8 8 4 2 0;8 4 2 2 2 4 8 0");
        static byte[] Read(string s) { var o = new System.Collections.Generic.List<byte>(); foreach (var g in s.Split(';')) foreach (var r in g.Split(' ')) o.Add(Convert.ToByte(r, 16)); return o.ToArray(); }
    }
}
