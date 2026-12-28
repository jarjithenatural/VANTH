using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The rotary handle of one feeder: up is on, to the right is off.</summary>
    public class FeederHandle : Interactable
    {
        public MainSwitch main; public int index; public Transform handle; public AudioClip throwOn, throwOff; [SerializeField] bool on = true; public bool On => on; float a = 1f;
        public override string Verb => on ? "pla.off" : "pla.on"; public override bool CanInteract(Vector3 eye) => Mathf.Abs(a - (on ? 1f : 0f)) < 0.05f;
        public override void Interact() { on = !on; PlantStage.Busy(); var c = on ? throwOn : throwOff; if (c) ThresholdSfx.At(c, FocusPoint, 0.6f, 1.8f, 34f, Random.Range(0.97f, 1.03f)); main.Switched(index); }
        void Update() { a = Mathf.MoveTowards(a, on ? 1f : 0f, Time.deltaTime * 5.5f); handle.localRotation = Quaternion.Euler(0f, 0f, -90f * Mathf.SmoothStep(0f, 1f, 1f - a)); }
    }
}
