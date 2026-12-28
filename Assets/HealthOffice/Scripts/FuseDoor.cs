using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>One fuse, two places for it: the corridor's lamps or the motor of the door. Whoever wants to go on has to give up the light behind them.</summary>
    public class FuseDoor : Interactable
    {
        public Transform fuse; [Tooltip("Where the fuse sits for the door (local, beside its place for the lamps).")] public Vector3 other; public Transform leaf; public float travel = 2.22f, seconds = 4.2f; public HealthLamp[] lamps = new HealthLamp[0]; [Tooltip("Where the motor is.")] public Transform motor;
        public AudioClip pull, plug, start, run, stop; public string id = "fuse"; [Tooltip("Already open when a journey begins again at this checkpoint or later.")] public int openFrom = 113;
        public bool Moved { get; private set; }
        public float Open { get; private set; }
        Vector3 rest, home;
        void Awake() { rest = leaf.localPosition; home = fuse.localPosition; }
        void Start() { if (HealthSave.Did(id) || HealthSave.Checkpoint >= openFrom) { Moved = true; fuse.localPosition = other; foreach (var l in lamps) HealthLamps.Instance.Kill(l, false); Show(1f); } if (AirSystem.Instance) AirSystem.Instance.Died += Free; }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Free; }
        void Free() { Moved = true; Show(1f); }
        void Show(float k) { Open = k; leaf.localPosition = rest + Vector3.up * (travel * k); }
        public override string Verb => "act.fuse";
        public override bool CanInteract(Vector3 eye) => !Moved;
        public override void Interact() { if (!Moved) StartCoroutine(Go()); }
        IEnumerator Slide(Vector3 a, Vector3 b, float s) { for (float t = 0f; t < 1f; t += Time.deltaTime / s) { fuse.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; } fuse.localPosition = b; }
        IEnumerator Go()
        {
            Moved = true; HealthSave.Do(id); var out_ = Vector3.back * 0.13f; ThresholdSfx.At(pull, FocusPoint, 0.8f, 1.4f, 25f, 1f); yield return Slide(home, home + out_, 0.28f); foreach (var l in lamps) HealthLamps.Instance.Kill(l, false);
            yield return new WaitForSeconds(0.55f); yield return Slide(home + out_, other + out_, 0.6f); yield return Slide(other + out_, other, 0.22f); ThresholdSfx.At(plug, FocusPoint, 0.9f, 1.6f, 30f, 1f); yield return new WaitForSeconds(0.75f);
            var at = motor ? motor.position : leaf.position + Vector3.up * 2.4f; ThresholdSfx.At(start, at, 0.9f, 2f, 45f, 1f); var g = new GameObject("DoorMotor"); g.transform.position = at; var s = g.AddComponent<AudioSource>(); s.clip = run; s.loop = true; s.spatialBlend = 1f; s.dopplerLevel = 0f; s.minDistance = 2.2f; s.maxDistance = 45f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.volume = 0f; s.Play();
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { s.volume = 0.6f * Mathf.Clamp01(t * 8f); s.pitch = 0.78f + 0.16f * Mathf.Clamp01(t * 4f); Show(Mathf.Clamp01(t * 1.08f - 0.04f)); yield return null; }
            Show(1f); ThresholdSfx.At(stop, at, 0.8f, 2f, 45f, 1.05f); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { s.volume = 0.6f * (1f - t); yield return null; } Destroy(g);
        }
    }
}
