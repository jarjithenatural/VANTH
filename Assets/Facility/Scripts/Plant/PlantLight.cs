using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanth.Facility
{
    /// <summary>
    /// The baked light of the Plant exists twice: with nothing but the emergency lamps, and with the current on. When the main switch closes the tubes catch one after the other and the whole
    /// building changes from one to the other: light maps, probes and reflections.
    /// </summary>
    public class PlantLight : MonoBehaviour
    {
        [System.Serializable] public class State { public Texture2D[] color = new Texture2D[0], dir = new Texture2D[0]; public Cubemap[] mirrors = new Cubemap[0]; public PlantProbes probes; }
        public State dark = new State(), lit = new State(); public ReflectionProbe[] mirrors = new ReflectionProbe[0]; [Tooltip("Live lamps and glowing glass that need the current, and those that burn only without it.")] public Light[] power = new Light[0], battery = new Light[0]; public Renderer[] tubes = new Renderer[0], cells = new Renderer[0]; [Tooltip("Pairs: the same glass glowing and dead.")] public Material[] glows = new Material[0], dead = new Material[0]; public AudioSource[] buzz = new AudioSource[0]; public AudioClip[] starts = new AudioClip[0];
        public bool On { get; private set; } float[] strong, weak; bool turning; State now;
        void Start() { strong = new float[power.Length]; for (int i = 0; i < strong.Length; i++) strong[i] = power[i].intensity; weak = new float[battery.Length]; for (int i = 0; i < weak.Length; i++) weak[i] = battery[i].intensity; Show(false); if (PlantStage.Now) PlantStage.Now.main.Changed += Look; }
        void Look() { if (PlantStage.Now.Light != On && !turning) StartCoroutine(Turn(PlantStage.Now.Light)); }
        IEnumerator Turn(bool on)
        {
            turning = true; if (on) { yield return new WaitForSeconds(0.35f); foreach (var (v, s) in new[] { (true, 0.05f), (false, 0.22f), (true, 0.08f), (false, 0.12f) }) { Show(v, 0.55f); yield return new WaitForSeconds(s); } for (int i = 0; i < starts.Length; i++) if (starts[i] && tubes.Length > 0) Vanth.Threshold.ThresholdSfx.At(starts[i], tubes[(i * 5) % tubes.Length].transform.position, 0.4f, 2.5f, 40f); } Show(on); turning = false; Look();
        }
        public void Dress(Renderer r, bool lit) { if (!r) return; var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) for (int k = 0; k < glows.Length; k++) if (m[i] == glows[k] || m[i] == dead[k]) { m[i] = lit ? glows[k] : dead[k]; break; } r.sharedMaterials = m; }
        /// <summary>Changes at once (also for tests and pictures).</summary>
        public void Show(bool on, float lamps = 1f)
        {
            On = on; if (strong != null) { for (int i = 0; i < power.Length; i++) if (power[i]) { power[i].enabled = on; power[i].intensity = strong[i] * lamps; } for (int i = 0; i < battery.Length; i++) if (battery[i]) battery[i].enabled = !on; } foreach (var t in tubes) Dress(t, on); foreach (var c in cells) Dress(c, !on);
            foreach (var b in buzz) if (b) { if (on && !b.isPlaying) b.Play(); else if (!on) b.Stop(); } var s = on ? lit : dark; if (s.color.Length == 0 || s == now) return; now = s; var maps = new LightmapData[s.color.Length]; for (int i = 0; i < maps.Length; i++) maps[i] = new LightmapData { lightmapColor = s.color[i], lightmapDir = i < s.dir.Length ? s.dir[i] : null }; LightmapSettings.lightmaps = maps;
            var p = LightmapSettings.lightProbes; if (p && s.probes && s.probes.values.Length == p.count * 27) { var h = new SphericalHarmonicsL2[p.count]; var v = s.probes.values; for (int i = 0, k = 0; i < h.Length; i++) for (int c = 0; c < 3; c++) for (int j = 0; j < 9; j++) h[i][c, j] = v[k++]; p.bakedProbes = h; }
            for (int i = 0; i < mirrors.Length && i < s.mirrors.Length; i++) if (mirrors[i]) { mirrors[i].mode = ReflectionProbeMode.Custom; mirrors[i].customBakedTexture = s.mirrors[i]; }
        }
    }
}
