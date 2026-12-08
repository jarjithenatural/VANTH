using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>The sealed door: three recesses at the height of a hand. Using it sets every fragment carried.</summary>
    public class FragmentDoor : Interactable
    {
        public CitadelStage stage;
        public Transform[] sockets = new Transform[3];
        public Renderer[] socketGlows = new Renderer[3];
        public GameObject[] setVisuals = new GameObject[3];
        public Transform slab;
        public float sinkDepth = 60f;
        public float sinkDuration = 16f;
        public bool IsOpen { get; private set; }

        public override string Verb => "act.place";
        public override bool CanInteract(Vector3 eye) => !IsOpen && stage != null && !stage.AllSet;
        public override void Interact() { if (stage != null) stage.UseDoor(); }

        public void SetOpenInstant()
        {
            IsOpen = true;
            if (slab) { slab.position += Vector3.down * sinkDepth; slab.gameObject.SetActive(false); }
            Physics.SyncTransforms();
        }

        public IEnumerator Open()
        {
            IsOpen = true;
            if (!slab) yield break;
            Vector3 from = slab.position;
            CitadelSfx.At(CitadelSfx.Grind(sinkDuration), from + Vector3.up * 10f, 1f, 30f, 600f, 0.55f);
            for (float t = 0f; t < sinkDuration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / sinkDuration);
                slab.position = from + Vector3.down * sinkDepth * k + new Vector3(Mathf.Sin(t * 31f), 0f, 0f) * 0.01f * (1f - k);
                Physics.SyncTransforms();
                yield return null;
            }
            slab.position = from + Vector3.down * sinkDepth;
            Physics.SyncTransforms();
            CitadelSfx.At(CitadelSfx.Boom(), from, 1f, 30f, 900f, 0.8f);
            slab.gameObject.SetActive(false);
        }
    }
}
