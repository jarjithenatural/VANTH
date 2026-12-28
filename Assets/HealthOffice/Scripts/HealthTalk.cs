using System;
using UnityEngine;
using Vanth.Messaging;

namespace Vanth.Health
{
    /// <summary>
    /// When the friend writes during this chapter. Each talk waits until the one before is finished and until the player is where it belongs. Without the
    /// device (it stayed in the station) nobody writes, and the chapter works all the same.
    /// </summary>
    public class HealthTalk : MonoBehaviour
    {
        [Serializable] public struct Talk { [Tooltip("Name of the text file in the messenger's list.")] public string name; [Tooltip("Not before this has happened.")] public HealthSave.Flag after; public string done; [Tooltip("One of these rooms (empty: anywhere).")] public string[] rooms; [Tooltip("Seconds after all of that.")] public float wait; }
        public Talk[] talks = new Talk[0]; float held;
        /// <summary>Which talk comes next (for tests).</summary>
        public int Next { get { for (int i = 0; i < talks.Length; i++) if (!HealthSave.Did("talk." + talks[i].name)) return i; return talks.Length; } }
        void Update()
        {
            var m = Messenger.Instance; var s = HealthStage.Instance; if (!m || !m.Lit || !s || !s.Player || Time.deltaTime <= 0f) return; int i = Next; if (i >= talks.Length) return; var t = talks[i];
            bool ready = m.Finished && !HealthHud.Reading && (t.after == 0 || HealthSave.Has(t.after)) && (string.IsNullOrEmpty(t.done) || HealthSave.Did(t.done)) && (t.rooms == null || t.rooms.Length == 0 || Array.IndexOf(t.rooms, s.RoomName) >= 0); if (!ready) { held = 0f; return; }
            held += Time.deltaTime; if (held < t.wait) return; held = 0f; HealthSave.Do("talk." + t.name); m.Begin(t.name);
        }
        /// <summary>Talks that no longer fit are left out (the chapter has gone past them).</summary>
        public void SkipTo(string name) { foreach (var t in talks) { if (t.name == name) return; HealthSave.Do("talk." + t.name); } }
    }
}
