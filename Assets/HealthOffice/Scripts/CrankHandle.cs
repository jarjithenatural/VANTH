using UnityEngine;
using Vanth.Citadel;

namespace Vanth.Health
{
    /// <summary>The handle of a CrankDoor, one on each side. It works only as long as the key is held.</summary>
    public class CrankHandle : Interactable
    {
        public CrankDoor door; public Transform arm; [Tooltip("1 or -1: the two handles sit on one shaft and turn opposite ways.")] public float turns = 1f;
        public override string Verb => "act.crank";
        public override bool CanInteract(Vector3 eye) => !door.Caught;
        public override void Interact() => door.Grip(this);
        /// <summary>Still close enough, and still looking there.</summary>
        public bool Within(HealthStage s) { var c = s.Look ? s.Look.playerCamera.transform : null; if (!c) return false; var d = FocusPoint - c.position; return d.magnitude < reach + 0.35f && Vector3.Angle(c.forward, d) < 58f; }
    }
}
