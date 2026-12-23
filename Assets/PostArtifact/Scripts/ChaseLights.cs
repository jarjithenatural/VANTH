using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>The lights of the long hall go out one after another behind the player, never ahead. They come back only when a respawn puts the player behind them again.</summary>
    public class ChaseLights : MonoBehaviour
    {
        public Light[] lights = new Light[0];
        public Renderer[] slits = new Renderer[0];
        public float[] atS = new float[0];
        [Tooltip("How far past a light the player is when it dies, and how long it takes.")]
        public float behind = 5f, seconds = 0.35f;
        float[] full, now;
        MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        Color emission;

        void Awake()
        {
            full = new float[lights.Length]; now = new float[lights.Length]; block = new MaterialPropertyBlock();
            for (int i = 0; i < lights.Length; i++) { full[i] = lights[i].intensity; now[i] = 1f; }
            if (slits.Length > 0 && slits[0]) emission = slits[0].sharedMaterial.GetColor(Emission);
        }

        void Update()
        {
            var s = PostArtifactStage.Instance; if (!s) return;
            for (int i = 0; i < lights.Length; i++)
            {
                float want = s.PlayerS > atS[i] + behind ? 0f : 1f;
                if (Mathf.Approximately(now[i], want)) continue;
                now[i] = Mathf.MoveTowards(now[i], want, Time.deltaTime / seconds);
                lights[i].intensity = full[i] * now[i] * now[i];
                block.SetColor(Emission, emission * (now[i] * now[i])); slits[i].SetPropertyBlock(block);
            }
        }
    }
}
