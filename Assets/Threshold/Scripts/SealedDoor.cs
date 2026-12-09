using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>One of the five doors in room 380: fixed shut. Trying it rattles the handle, nothing more.</summary>
    public class SealedDoor : Interactable
    {
        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => true;
        public override void Interact() { ThresholdSfx.At(ThresholdSfx.Rattle(), FocusPoint, 0.55f, 1.5f, 25f, Random.Range(0.9f, 1.1f)); }
    }
}
