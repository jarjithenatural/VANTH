using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>A geometric shard of pale stone with a light inside it. Taken, it is carried to the door.</summary>
    public class Fragment : Interactable
    {
        public int kind;
        public Transform visual;
        public Light glow;
        public CitadelStage stage;
        float baseY; Vector3 baseLocal;

        void Awake() { if (visual) baseLocal = visual.localPosition; }

        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => true;
        public override void Interact()
        {
            if (stage != null) stage.Take(this);
        }

        void Update()
        {
            if (!visual) return;
            float t = Time.time + kind * 1.7f;
            visual.localPosition = baseLocal + Vector3.up * (0.06f * Mathf.Sin(t * 0.9f));
            visual.localRotation = Quaternion.Euler(0f, t * 14f, 0f);
            if (glow) glow.intensity = 2.2f + 0.4f * Mathf.Sin(t * 1.3f);
        }
    }

}
