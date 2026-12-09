using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>One of the seven fragments: a sliver of the Citadel's pale stone with the amber light inside,
    /// each broken to its own shape. Taken with the usual "take".</summary>
    public class ThresholdFragment : Interactable
    {
        public int index;
        public Transform visual;
        public Light glow;
        public ThresholdStage stage;
        Vector3 baseLocal;

        void Awake() { if (visual) baseLocal = visual.localPosition; }
        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => true;
        public override void Interact() { if (stage) stage.Take(this); }

        void Update()
        {
            if (!visual) return;
            float t = Time.time + index * 1.3f;
            visual.localPosition = baseLocal + Vector3.up * (0.05f * Mathf.Sin(t * 0.8f));
            visual.localRotation = Quaternion.Euler(0f, t * 11f, 6f * Mathf.Sin(t * 0.5f));
            if (glow) glow.intensity = 1.6f + 0.35f * Mathf.Sin(t * 1.2f);
        }
    }
}
