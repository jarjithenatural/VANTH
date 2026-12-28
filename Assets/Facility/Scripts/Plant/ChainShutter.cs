using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The first shutter: an endless chain over a wheel. One pull after the other, and it stays where it is, its gear does not run back.</summary>
    public class ChainShutter : HandWork
    {
        public Transform leaf, wheel, chainA, chainB; [Tooltip("Metres; seconds of pulling to get there.")] public float most = 2.34f, seconds = 6.5f; public AudioClip[] links = new AudioClip[0], slats = new AudioClip[0]; public AudioClip stop;
        /// <summary>0 shut, 1 up.</summary>
        public float Open { get; private set; }
        Vector3 rest, a0, b0; float beat, run, click, shake; const float Pitch = 0.08f;
        void Awake() { rest = leaf.localPosition; a0 = chainA.localPosition; b0 = chainB.localPosition; }
        protected override bool Usable => Open < 1f;
        /// <summary>Something heavy strikes it from behind.</summary>
        public void Shake() => shake = 1f;
        protected override void Work(float dt, bool on)
        {
            if (shake > 0f) { shake = Mathf.Max(0f, shake - dt * 1.9f); leaf.localPosition = rest + Vector3.up * (most * Open) + leaf.parent.InverseTransformDirection(transform.forward) * (0.021f * shake * shake * Mathf.Sin(Time.time * 78f)); }
            if (!on) { beat = 0f; return; } beat = Mathf.Repeat(beat + dt / 0.86f, 1f); float pull = Mathf.Max(0f, Mathf.Sin(beat * Mathf.PI * 2f * 0.72f)); if (beat > 0.70f) pull = 0f; float d = pull * dt / seconds * 2.05f; if (d <= 0f) return;
            Open = Mathf.Min(1f, Open + d); leaf.localPosition = rest + Vector3.up * (most * Open); run += d * 7.4f; wheel.localRotation = Quaternion.Euler(0f, 0f, run / 0.1f * Mathf.Rad2Deg); chainA.localPosition = a0 - Vector3.up * Mathf.Repeat(run, Pitch); chainB.localPosition = b0 + Vector3.up * Mathf.Repeat(run, Pitch);
            click += d * 7.4f; if (click > 0.17f) { click = 0f; if (links.Length > 0) ThresholdSfx.At(links[Random.Range(0, links.Length)], FocusPoint, Random.Range(0.34f, 0.46f), 1.6f, 30f, Random.Range(0.94f, 1.06f)); if (slats.Length > 0) ThresholdSfx.At(slats[Random.Range(0, slats.Length)], leaf.position + Vector3.up * 1.2f, Random.Range(0.40f, 0.55f), 2.4f, 40f, Random.Range(0.94f, 1.05f)); }
            if (Open >= 1f && stop) ThresholdSfx.At(stop, leaf.position + Vector3.up * 0.4f, 0.6f, 2.4f, 45f);
        }
    }
}
