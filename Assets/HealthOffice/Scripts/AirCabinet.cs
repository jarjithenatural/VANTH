using UnityEngine;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>The cabinet of one wing: its lever lets the air in or out. Six small lamps show which wings hold air at this moment.</summary>
    public class AirCabinet : MonoBehaviour
    {
        [Tooltip("The wing its lever belongs to (0 = A).")] public int wing;
        public ThrowLever lever; public SignalLamp[] lamps = new SignalLamp[6]; public Transform needle;
        public AudioClip fill, release;
        public int Refusals { get; private set; }
        AudioSource voice; float shown;

        void Start()
        {
            var s = AirSystem.Instance; if (!s) return; shown = s.Level(wing); lever.verb = "fill." + AirSystem.Names[wing]; lever.verbBack = "empty." + AirSystem.Names[wing]; lever.SetInstant(s.Holds(wing));
            lever.Ready = () => lever.On ? s.Holds(wing) : s.CanFill(wing); lever.Thrown += on => { if (on) s.Fill(wing); else s.Release(wing); }; lever.Refused += () => { Refusals++; HealthHud.Tell(HealthText.T("full")); };
            s.Changed += Heard; for (int i = 0; i < lamps.Length; i++) lamps[i].SetInstant(s.Holds(i));
        }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Changed -= Heard; }
        void Heard(int w, bool on)
        {
            if (w != wing) return; if (!lever.Busy && lever.On != on) lever.SetInstant(on);
            Threshold.ThresholdSfx.At(on ? fill : release, transform.position + Vector3.up * 2.2f, 0.8f, 2.5f, 55f, Random.Range(0.97f, 1.03f));
        }
        void Update()
        {
            var s = AirSystem.Instance; if (!s) return; for (int i = 0; i < lamps.Length; i++) lamps[i].on = s.Holds(i); lever.locked = !s.Blower;
            shown = Mathf.Lerp(shown, s.Level(wing), 1f - Mathf.Exp(-Time.deltaTime * 5f)); if (needle) needle.localRotation = Quaternion.Euler(0f, 0f, -(Mathf.Lerp(-104f, 98f, shown) + Mathf.Sin(Time.time * 21f) * 0.6f * shown));
        }
    }
}
