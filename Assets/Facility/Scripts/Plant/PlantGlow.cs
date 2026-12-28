using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Facility
{
    /// <summary>Colours the small signal lamps. One material for all, the colour lies on each lamp.</summary>
    public class PlantGlow : MonoBehaviour
    {
        public static readonly Color Dark = Color.black, Weak = new Color(0.10f, 0.22f, 0.09f), Green = new Color(0.16f, 1.6f, 0.42f) * 2.2f, Red = new Color(1.7f, 0.11f, 0.05f) * 2.2f, White = new Color(1.3f, 1.2f, 0.95f) * 1.8f, Amber = new Color(1.7f, 0.72f, 0.12f) * 2f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor"); MaterialPropertyBlock block; readonly Dictionary<Renderer, Color> had = new Dictionary<Renderer, Color>();
        public void Set(Renderer r, Color c) { if (!r) return; if (had.TryGetValue(r, out var h) && h == c) return; had[r] = c; if (block == null) block = new MaterialPropertyBlock(); r.GetPropertyBlock(block); block.SetColor(Emission, c); float m = Mathf.Max(c.r, c.g, c.b); block.SetColor(Base, m > 0f ? c / m * 0.35f : new Color(0.11f, 0.11f, 0.105f)); r.SetPropertyBlock(block); }
        public Color Of(Renderer r) => had.TryGetValue(r, out var h) ? h : Color.black;
    }
}
