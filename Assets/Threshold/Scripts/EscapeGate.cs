using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>The way out: a slab in the north wall that sinks into the floor once all seven are taken.</summary>
    public class EscapeGate : MonoBehaviour
    {
        public Transform slab;
        public float sink = 13f;
        public float seconds = 9f;
        public bool IsOpen { get; private set; }
        Vector3 closed;
        void Awake() { if (slab) closed = slab.localPosition; }

        public void SetOpenInstant() { IsOpen = true; if (slab) { slab.localPosition = closed + Vector3.down * sink; slab.gameObject.SetActive(false); } }

        public IEnumerator Open()
        {
            if (IsOpen) yield break;
            IsOpen = true;
            var at = slab.position;
            CitadelSfx.At(CitadelSfx.Grind(seconds), at, 1f, 20f, 400f, 0.7f);
            Noise.Emit(at, 70f, NoiseKind.Object, false);           // the whole north end hears it go
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                slab.localPosition = closed + Vector3.down * (sink * Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            slab.localPosition = closed + Vector3.down * sink;
            CitadelSfx.At(CitadelSfx.Thud(), at, 1f, 20f, 400f, 0.6f);
            slab.gameObject.SetActive(false);
        }
    }
}
