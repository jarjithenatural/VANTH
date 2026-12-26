using UnityEngine;
using UnityEngine.Events;

namespace Vanth.Messaging
{
    /// <summary>
    /// The join between the messages and what happens in a scene, for example the last chase in the hospital: put this on an object there,
    /// choose the signal and connect the existing trigger to "Reached". It fires once: at the moment the message comes in, or straight away
    /// when the talk had already got that far before this scene was loaded.
    /// </summary>
    public class MessageSignal : MonoBehaviour
    {
        public string signal = Messenger.AtHospital;
        public UnityEvent reached = new UnityEvent();
        bool done;

        void OnEnable() => Messenger.Signalled += On;
        void OnDisable() => Messenger.Signalled -= On;
        void Start() { if (Messenger.HasSignal(signal)) On(signal); }
        void On(string s) { if (done || s != signal) return; done = true; reached.Invoke(); }
    }
}
