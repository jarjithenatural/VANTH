using System.Collections;
using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The light of Room 380. It is baked with every lamp burning. Without power the shader of the station takes that light away again in
    /// this room (_Sta380Off), the tubes go dark, and two battery lamps are left. Nothing flickers when it comes back: the tubes catch
    /// one row after the other.
    /// </summary>
    public class Room380Light : MonoBehaviour
    {
        [Tooltip("Tubes and other lit faces, in the order in which they catch.")] public Renderer[] tubes = new Renderer[0];
        [Tooltip("The battery lamps.")] public Light[] battery = new Light[0]; public Renderer[] batteryLens = new Renderer[0];
        public ReflectionProbe[] mirrors = new ReflectionProbe[0];
        [Tooltip("Things in the room that use an ordinary material (mesh, glass, black plastic): they are dimmed one by one.")] public Renderer[] plain = new Renderer[0];
        [Tooltip("What is left of the baked light without power.")] public float rest = 0.035f;

        public float Level { get; private set; } = 1f;
        static readonly int Off = Shader.PropertyToID("_Sta380Off"), Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block; float[] power;

        void Awake() { block = new MaterialPropertyBlock(); power = new float[battery.Length]; for (int i = 0; i < battery.Length; i++) power[i] = battery[i] ? battery[i].intensity : 0f; }
        void OnDestroy() => Shader.SetGlobalFloat(Off, 0f);
        void OnDisable() => Shader.SetGlobalFloat(Off, 0f);

        public void SetInstant(bool on) { StopAllCoroutines(); if (block == null) Awake(); Show(on ? 1f : 0f); }
        public void PowerUp() { StopAllCoroutines(); StartCoroutine(Up()); }

        IEnumerator Up()
        {
            // three rows: each lifts the room by a step that takes a third of a second
            for (int i = 1; i <= 3; i++) { float a = Level, b = i / 3f; for (float t = 0f; t < 1f; t += Time.deltaTime / 0.32f) { Show(Mathf.Lerp(a, b, t * t * (3f - 2f * t))); yield return null; } Show(b); yield return new WaitForSeconds(0.28f); }
        }

        void Show(float k)
        {
            Level = k; Shader.SetGlobalFloat(Off, (1f - rest) * (1f - k)); foreach (var m in mirrors) if (m) m.intensity = Mathf.Lerp(rest, 1f, k);
            for (int i = 0; i < tubes.Length; i++)
            {
                if (!tubes[i]) continue; float at = tubes.Length < 2 ? 0f : i / (float)(tubes.Length - 1) * 0.66f, mine = Mathf.Clamp01((k - at) / 0.3f); var ms = tubes[i].sharedMaterials;
                for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].IsKeywordEnabled("_EMISSION")) { tubes[i].GetPropertyBlock(block, s); block.SetColor(Emission, ms[s].GetColor(Emission) * mine); var c = ms[s].GetColor(Base); block.SetColor(Base, new Color(c.r * Mathf.Lerp(rest, 1f, mine), c.g * Mathf.Lerp(rest, 1f, mine), c.b * Mathf.Lerp(rest, 1f, mine), c.a)); tubes[i].SetPropertyBlock(block, s); }
            }
            for (int i = 0; i < battery.Length; i++) if (battery[i]) { battery[i].intensity = power[i] * (1f - k); battery[i].enabled = k < 0.99f; if (i < batteryLens.Length && batteryLens[i]) { batteryLens[i].GetPropertyBlock(block); block.SetColor(Emission, new Color(1f, 0.86f, 0.62f) * (7f * (1f - k))); batteryLens[i].SetPropertyBlock(block); } }
            foreach (var r in plain) { if (!r) continue; var ms = r.sharedMaterials; for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].HasProperty(Base) && !ms[s].IsKeywordEnabled("_EMISSION")) { r.GetPropertyBlock(block, s); var c = ms[s].GetColor(Base); float d = Mathf.Lerp(rest * 2f, 1f, k); block.SetColor(Base, new Color(c.r * d, c.g * d, c.b * d, c.a)); r.SetPropertyBlock(block, s); } }
        }
    }
}
