using System.Collections;
using UnityEngine;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>
    /// The main switch, as such switches are: a spring closes it, and a small coil holds it, fed by the control voltage. While the building is dead that voltage comes only from
    /// a hand dynamo on the other wall, and only while it turns. With an earth fault on a feeder it trips at once.
    /// </summary>
    public class MainSwitch : MonoBehaviour
    {
        public HandCrank dynamo; public FeederHandle[] feeders = new FeederHandle[0]; [Tooltip("Which feeder has the fault.")] public int faulty = 2; public Transform needle, flagSpring, flagMain; public Renderer dynamoLamp; public Renderer[] earth = new Renderer[0], run = new Renderer[0]; public PlantGlow glow; public WorkValue volts = new WorkValue { rise = 0.75f, fall = 1.5f, hang = 0.30f, most = 1f };
        public AudioClip closes, drops, bang, spring, relay; public Light flash;
        public bool Live { get; private set; } public bool Charged { get; private set; } public float Volts => Live ? 1f : volts.Value; public bool Control => Volts > 0.62f;
        /// <summary>How often it was tried, and what became of it (for tests).</summary>
        public int Tries { get; private set; } public string Last { get; private set; } = "";
        public event System.Action Changed; float shown, a, b; bool control, busy;
        public void Charge() { if (Charged) return; Charged = true; if (spring) ThresholdSfx.At(spring, transform.position + Vector3.up, 0.6f, 1.8f, 30f); }
        public void Close() { if (Live || busy) return; if (!Charged) { Last = "slack"; DoubleHud.Say("pla.spring"); return; } StartCoroutine(Closing()); }
        public void Trip() { if (!Live) return; Live = false; Last = "tripped"; if (drops) ThresholdSfx.At(drops, transform.position + Vector3.up, 0.8f, 3f, 60f); Changed?.Invoke(); }
        IEnumerator Closing()
        {
            busy = true; Charged = false; Tries++; if (closes) ThresholdSfx.At(closes, transform.position + Vector3.up, 0.95f, 3.5f, 70f); yield return new WaitForSeconds(0.09f); if (!Control) { Last = "novolt"; yield return new WaitForSeconds(0.10f); if (drops) ThresholdSfx.At(drops, transform.position + Vector3.up, 0.7f, 3f, 60f); DoubleHud.Say("pla.novolt"); busy = false; yield break; }
            if (feeders[faulty].On) { yield return Fault(); busy = false; yield break; } Live = true; Last = "closed"; busy = false; Changed?.Invoke();
        }
        IEnumerator Fault() { Last = "earth"; if (bang) ThresholdSfx.At(bang, transform.position + Vector3.up * 1.4f, 0.9f, 4f, 80f); if (flash) for (int i = 0; i < 5; i++) { flash.enabled = i % 2 == 0; yield return new WaitForSeconds(0.035f); } if (flash) flash.enabled = false; if (drops) ThresholdSfx.At(drops, transform.position + Vector3.up, 0.8f, 3f, 60f); DoubleHud.Say("pla.earth"); }
        /// <summary>A feeder was switched. The faulty one takes everything down again.</summary>
        public void Switched(int i) { if (Live && i == faulty && feeders[i].On) { Live = false; StartCoroutine(Fault()); } Changed?.Invoke(); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; volts.Step(dynamo && dynamo.Speed > 0.7f, dt); float to = Volts * 0.75f; if (!Live && Volts > 0.9f) to += Mathf.Sin(Time.time * 6.1f) * 0.012f; shown = Mathf.Lerp(shown, to, 1f - Mathf.Exp(-7f * dt)); needle.localRotation = Dial.Turn(shown);
            if (Control != control) { control = Control; if (relay) ThresholdSfx.At(relay, transform.position + Vector3.up * 1.6f, 0.36f, 1.4f, 20f, control ? 1f : 0.86f); }
            a = Mathf.MoveTowards(a, Charged ? 1f : 0f, dt * 9f); b = Mathf.MoveTowards(b, Live ? 1f : 0f, dt * 11f); flagSpring.localRotation = Quaternion.Euler(180f * a, 0f, 0f); flagMain.localRotation = Quaternion.Euler(180f * b, 0f, 0f);
            glow.Set(dynamoLamp, volts.Value > 0.62f ? PlantGlow.Green : volts.Value > 0.1f ? PlantGlow.Weak : PlantGlow.Dark); for (int i = 0; i < feeders.Length; i++) { glow.Set(earth[i], Control && i == faulty && feeders[i].On ? PlantGlow.Red : PlantGlow.Dark); glow.Set(run[i], Live && feeders[i].On ? PlantGlow.White : PlantGlow.Dark); }
        }
    }
}
