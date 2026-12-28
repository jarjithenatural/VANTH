using System;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// Overdrive. While it is wanted, the Double repeats what it knows several times as fast, and grows hot. Let go in time and it goes on at its own pace while it cools;
    /// hold on too long and it seizes: it drops what it holds and can do nothing until it has cooled. It never does anything new, only the same thing faster.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class DoubleHeat : MonoBehaviour
    {
        public DoubleArm arm; public DoubleVoice voice; [Tooltip("Times as fast at full overdrive.")] public float most = 5f; [Tooltip("Seconds to full overdrive, and back to its own pace.")] public float spool = 0.75f, unspool = 0.45f;
        [Tooltip("Seconds of full overdrive from cold until it seizes.")] public float burn = 6.5f; [Tooltip("Larger = cools more slowly. 12.7: eight seconds from seized to working again.")] public float cool = 12.7f;
        [Tooltip("After seizing it works again below this heat. Warmer than this it does not climb onto the player's back either.")] public float ready = 0.30f; [Tooltip("From here on it warns.")] public float warn = 0.76f;
        /// <summary>The player holds the key.</summary>
        public bool Wanted { get; set; }
        /// <summary>0 its own pace, 1 full overdrive.</summary>
        public float Drive { get; private set; }
        /// <summary>0 cold, 1 it seizes.</summary>
        public float Heat { get; private set; }
        public bool Seized { get; private set; } public bool Warning => !Seized && Heat >= warn; public bool TooHotToCarry => Heat > ready;
        /// <summary>How many times as fast as it was shown.</summary>
        public float Rate => 1f + (most - 1f) * Drive * Drive * (3f - 2f * Drive);
        /// <summary>It has something to repeat, stands, and is not seized.</summary>
        public bool Can => arm.Now == DoubleArm.State.Working && arm.Landed && !Seized;
        /// <summary>For tests: how often it has seized.</summary>
        public int Burnt { get; private set; }
        public event Action Seizes, Cooled; bool on;
        public void Set(float heat) => Heat = Mathf.Clamp01(heat);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; bool go = Wanted && Can; if (go && !on && voice) voice.Engage(arm.HandAt); on = go;
            Drive = arm.Now == DoubleArm.State.Working ? Mathf.MoveTowards(Drive, go ? 1f : 0f, dt / (go ? spool : unspool)) : 0f;
            // a body loses heat the faster the hotter it is
            Heat = Drive > 0.02f && go ? Heat + Drive * dt / burn : Mathf.Max(0f, Heat - (0.5f + Heat) * dt / cool); if (voice) voice.Whine(arm.HandAt, Drive, Heat, Warning);
            if (Heat >= 1f && !Seized) { Heat = 1f; Seized = true; Drive = 0f; Burnt++; if (voice) voice.Seize(arm.HandAt); arm.Seize(); Seizes?.Invoke(); }
            else if (Seized && Heat <= ready) { Seized = false; arm.Wake(); Cooled?.Invoke(); }
            if (voice && arm.Now != DoubleArm.State.Away) voice.Cooling(arm.HandAt, go ? 0f : Heat);
        }
    }
}
