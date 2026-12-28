using UnityEngine;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>The enamel plan in the hall: a small lamp in each wing burns while that wing holds air. It shows what is, not what to do.</summary>
    public class WallPlan : MonoBehaviour
    {
        public SignalLamp[] lamps = new SignalLamp[6];
        void Start() { for (int i = 0; i < lamps.Length; i++) if (lamps[i] && AirSystem.Instance) lamps[i].SetInstant(AirSystem.Instance.Holds(i)); }
        void Update() { var a = AirSystem.Instance; if (!a) return; for (int i = 0; i < lamps.Length; i++) if (lamps[i]) lamps[i].on = a.Holds(i); }
    }
}
