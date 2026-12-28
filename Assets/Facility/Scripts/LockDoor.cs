using UnityEngine;
using Vanth.Citadel;

namespace Vanth.Facility
{
    /// <summary>One of the two doors of a lock: look at it and use it.</summary>
    public class LockDoor : Interactable
    {
        public SectionLock of; public bool far;
        public override string Verb => "lock.open";
        public override bool CanInteract(Vector3 eye) => of && of.Can(far);
        public override void Interact() => of.Use(far);
    }
}
