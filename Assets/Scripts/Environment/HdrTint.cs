using UnityEngine;

namespace Vanth.Environment
{
    /// <summary>
    /// Applies an HDR _BaseColor to this renderer through a MaterialPropertyBlock when the scene loads
    /// (property blocks are not saved with the scene). Used for glowing seams on shared unlit materials.
    /// Other scripts may override the colour later (e.g. the citadel seam brightening at the end).
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class HdrTint : MonoBehaviour
    {
        [ColorUsage(false, true)] public Color color = new Color(2.6f, 1.05f, 0.3f);

        void Awake()
        {
            var r = GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            r.SetPropertyBlock(block);
        }
    }
}
