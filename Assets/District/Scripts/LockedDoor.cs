using UnityEngine;
using Vanth.Citadel;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>A door or a barred gate that stays shut. It can be tried: handle, latch, on a gate also the chain.</summary>
    public class LockedDoor : Interactable
    {
        public bool gate;
        [Tooltip("Handle and latch of a locked door (Assets/Audio/MemoryStation, own synthesis and CC0, see CREDITS there).")] public AudioClip[] clips = new AudioClip[0];
        /// <summary>For tests: how often it was tried.</summary>
        public int Tried { get; private set; }
        float at = -9f; int last = -1;

        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => Vector3.Dot(eye - FocusPoint, transform.forward) > 0.05f;      // only from the front
        public override void Interact()
        {
            if (Time.time - at < 0.8f) return; at = Time.time; Tried++;
            if (clips.Length > 0) { int i = Random.Range(0, clips.Length); if (i == last) i = (i + 1) % clips.Length; last = i; ThresholdSfx.At(clips[i], FocusPoint, gate ? 0.32f : 0.6f, 1.6f, 26f, gate ? Random.Range(0.82f, 0.9f) : Random.Range(0.96f, 1.05f)); }
            if (gate) ThresholdSfx.At(DistrictSfx.Chain(Random.Range(0, 3)), FocusPoint, 0.55f, 1.8f, 34f, Random.Range(0.94f, 1.05f));
            var hud = DistrictStage.Instance ? DistrictStage.Instance.GetComponent<DistrictHud>() : null; if (hud) hud.Say(PostArtifactText.T("locked"), 1.6f);
        }
    }
}
