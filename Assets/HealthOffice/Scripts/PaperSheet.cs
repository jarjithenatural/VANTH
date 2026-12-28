using UnityEngine;
using Vanth.Citadel;

namespace Vanth.Health
{
    /// <summary>A paper, a book or a board that can be read: its picture is held before the eyes.</summary>
    public class PaperSheet : Interactable
    {
        public Texture picture; [Tooltip("Its place in the picture (0..1).")] public Rect cell = new Rect(0, 0, 1, 1); public float widthToHeight = 0.75f; [Tooltip("Remembered under this name once it was read.")] public string id = "";
        [Tooltip("Can only be read from its front (-z).")] public bool standing;
        public int Read { get; private set; }
        public override string Verb => "msg.read";
        public override bool CanInteract(Vector3 eye) => !standing || transform.InverseTransformPoint(eye).z < -0.15f;
        public override void Interact() { Read++; HealthHud.Read(picture, cell, widthToHeight); if (id != "") HealthSave.Do("read." + id); }
    }
}
