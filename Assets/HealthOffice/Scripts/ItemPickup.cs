using UnityEngine;
using Vanth.Carry;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>A thing that is taken into the inventory (the folded plan on the reception desk).</summary>
    public class ItemPickup : Interactable
    {
        public ItemDefinition item; public AudioClip sound; public HealthSave.Flag flag; public GameObject shown; [Tooltip("Comes into the hand at once.")] public bool show = true;
        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => item && Inventory.Instance && !Inventory.Instance.Has(item.id);
        void Start() { if (Inventory.Instance && item && Inventory.Instance.Has(item.id)) Gone(); }
        void Gone() { if (shown) shown.SetActive(false); enabled = false; }
        public override void Interact() { var i = Inventory.Instance; int slot = i.Add(item); if (slot == 0) return; if (show) i.Select(slot); if (flag != 0) HealthSave.Add(flag); if (sound) ThresholdSfx.At(sound, FocusPoint, 0.6f, 1.2f, 15f, 1f); Gone(); }
    }
}
