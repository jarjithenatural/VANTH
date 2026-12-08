using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// Something in the architecture the soul can act on: a stone to push, a lever, a panel, a fragment.
    /// The Interactor on the camera picks the one being looked at within reach; nothing is marked in the world.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        [Tooltip("Where the player must look and how close they must be (metres from the eye).")]
        public Transform focus;
        public float reach = 3.4f;

        public Vector3 FocusPoint => focus != null ? focus.position : transform.position;

        protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        /// <summary>Can it be used now, from this eye position?</summary>
        public abstract bool CanInteract(Vector3 eye);
        /// <summary>Localization key of the verb shown in the prompt.</summary>
        public abstract string Verb { get; }
        public abstract void Interact();
    }
}
