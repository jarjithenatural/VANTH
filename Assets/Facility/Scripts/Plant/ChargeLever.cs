using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The lever that winds up the switch's spring: five strokes, each one tooth further.</summary>
    public class ChargeLever : HandWork
    {
        public MainSwitch main; public Transform arm; public int strokes = 5; public AudioClip[] tooth = new AudioClip[0]; float beat; int done; bool down; protected override bool Usable => !main.Charged && !main.Live;
        protected override void Work(float dt, bool on)
        {
            float to = 0f; if (on) { beat += dt / 0.62f; to = beat % 1f < 0.55f ? 1f : 0f; bool d = to > 0f; if (d != down) { down = d; if (d && tooth.Length > 0) ThresholdSfx.At(tooth[done % tooth.Length], FocusPoint, 0.42f, 1.4f, 26f, 0.92f + 0.035f * done); if (!d) done++; } if (done >= strokes) { done = 0; beat = 0f; down = false; main.Charge(); } } else { beat = 0f; down = false; }
            arm.localRotation = Quaternion.Slerp(arm.localRotation, Quaternion.Euler(to * -62f, 0f, 0f), 1f - Mathf.Exp(-13f * dt));
        }
    }
}
