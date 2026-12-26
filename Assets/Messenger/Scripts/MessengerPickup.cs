using UnityEngine;
using Vanth.Carry;
using Vanth.Citadel;
using Vanth.PostArtifact;

namespace Vanth.Messaging
{
    /// <summary>
    /// The device where it lies in Room 380. Dark and dead until the generator set gives power; then it lights up and calls, and can be
    /// taken. It is gone for good once it is in the inventory. It only looks at StationPower and changes nothing there.
    /// </summary>
    public class MessengerPickup : Interactable
    {
        public MessengerDevice device;
        [Tooltip("The talk that begins here (name of the file).")] public string talk = "Message_Dialogue_1";
        [Tooltip("Seconds between the generator running steadily and the first call.")] public float after = 1.6f;
        float since; bool calls;

        bool Running { get { var p = StationPower.Instance; return p && p.Now >= StationPower.Step.GeneratorOn && (!p.generator || p.generator.Ready); } }

        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => calls && Messenger.Instance;

        void Update()
        {
            var m = Messenger.Instance; var bag = Inventory.Instance; if (!m || !bag) return; var item = m.Settings.item;
            if (bag.Has(item.id)) { gameObject.SetActive(false); return; }
            if (!calls) { since = Running ? since + Time.deltaTime : 0f; if (since < after) return; calls = true; m.SoundsFrom(device.transform, false); m.Begin(talk); }
        }

        public override void Interact()
        {
            var m = Messenger.Instance; var bag = Inventory.Instance; int slot = bag.Add(m.Settings.item); if (slot == 0) return;      // eight things already: it stays where it is
            m.Hush(); m.Tap(m.Settings.take, 0.8f); bag.Select(slot); gameObject.SetActive(false);
        }
    }
}
