using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The four conditions, on the wall by the entrance and on the console. They run from a battery: red, not yet; green, done.</summary>
    public class PlantLamps : MonoBehaviour
    {
        public PlantGlow glow; public Renderer[] lamps = new Renderer[0]; public AudioClip click; readonly bool[] was = new bool[4]; bool begun;
        void Update()
        {
            var s = PlantStage.Now; if (!s) return; for (int i = 0; i < 4; i++) { bool on = s.Condition(i); if (begun && on != was[i] && click) for (int k = i; k < lamps.Length; k += 4) ThresholdSfx.At(click, lamps[k].transform.position, 0.34f, 1.6f, 22f, on ? 1f : 0.85f); was[i] = on; for (int k = i; k < lamps.Length; k += 4) glow.Set(lamps[k], on ? PlantGlow.Green : PlantGlow.Red * 0.75f); } begun = true;
        }
    }
}
