using UnityEngine;
using Vanth.Citadel;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The fire door to the gallery: bolted from there. Once the bar was pushed it stays open for the rest of the visit.</summary>
    public class PlantDoor : Interactable
    {
        public Transform left, right; public float angle = 96f, seconds = 1.5f; [Tooltip("The side of the bar lies along this object's z axis.")] public AudioClip bar, swing, hit, rattle; [Tooltip("Never opens; it only says so.")] public bool dead; public bool Open { get; private set; } float a; bool ended;
        bool Inside(Vector3 eye) => transform.InverseTransformPoint(eye).z > 0f; bool side; public override bool CanInteract(Vector3 eye) { side = Inside(eye); return !Open; } public override string Verb => dead || !side ? "pla.door" : "pla.push";
        public override void Interact() { if (dead || !side) { if (rattle) ThresholdSfx.At(rattle, FocusPoint, 0.5f, 1.6f, 28f); DoubleHud.Say(dead ? "pla.behind" : "pla.bolted"); return; } Open = true; PlantStage.Busy(); if (bar) ThresholdSfx.At(bar, FocusPoint, 0.75f, 2f, 40f); if (swing) ThresholdSfx.At(swing, FocusPoint, 0.5f, 2.2f, 40f); }
        void Update() { if (!Open || a >= 1f) return; a = Mathf.Min(1f, a + Time.deltaTime / seconds); float e = 1f - Mathf.Pow(1f - a, 2.4f); left.localRotation = Quaternion.Euler(0f, angle * e, 0f); right.localRotation = Quaternion.Euler(0f, -angle * e, 0f); if (a > 0.93f && !ended) { ended = true; if (hit) ThresholdSfx.At(hit, FocusPoint, 0.4f, 2f, 45f); } }
    }
}
