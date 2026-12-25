using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// A lever, switch or button with two ends. One press throws it. Whoever owns it decides whether it may go (Ready): if not, it goes part
    /// of the way, meets something, and springs back. Nothing can be broken with it.
    /// </summary>
    public class ThrowLever : Interactable
    {
        [Serializable] public struct Mover { public Transform what; public Vector3 off, on; [Tooltip("A button: how far it goes in (metres).")] public Vector3 slide; }
        [Tooltip("What turns, from one end to the other (local angles).")] public Mover[] movers = new Mover[0];
        public float seconds = 0.35f;
        [Tooltip("A button: comes back by itself.")] public bool button;
        [Tooltip("Can be thrown back by hand.")] public bool bothWays;
        [Tooltip("How far it goes when it is not allowed to.")] public float refusal = 0.3f;
        public string verb = "act.pull", verbBack = "act.pull";
        public AudioClip throwClip, backClip, refuseClip;
        public float volume = 0.8f;
        public AudioMixerGroup output;

        /// <summary>May it go to the other end now? Empty: always.</summary>
        public Func<bool> Ready;
        /// <summary>Called when it has arrived (on = the new end).</summary>
        public event Action<bool> Thrown;
        /// <summary>Called when it was stopped.</summary>
        public event Action Refused;
        public bool On { get; private set; }
        public bool Busy { get; private set; }
        /// <summary>0 = off, 1 = on, as it moves.</summary>
        public float Position { get; private set; }
        /// <summary>Out of use: no prompt.</summary>
        [NonSerialized] public bool locked;

        public override string Verb => On ? verbBack : verb;
        public override bool CanInteract(Vector3 eye) => !Busy && !locked && (bothWays || button || !On);
        public override void Interact() { if (CanInteract(Vector3.zero)) StartCoroutine(Ready == null || Ready() ? Go() : Refuse()); }

        Vector3[] rest;
        void Awake() => Show(Position);
        public void SetInstant(bool on) { StopAllCoroutines(); Busy = false; On = on; Show(on ? 1f : 0f); }

        IEnumerator Go()
        {
            Busy = true; bool to = !On; Play(to ? throwClip : backClip ? backClip : throwClip);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { float k = t * t * (3f - 2f * t); Show(to ? k : 1f - k); yield return null; }
            Show(to ? 1f : 0f); if (!button) On = to; Thrown?.Invoke(to);
            if (button) { for (float t = 0f; t < 1f; t += Time.deltaTime / (seconds * 1.5f)) { Show(1f - t); yield return null; } Show(0f); }
            Busy = false;
        }

        IEnumerator Refuse()
        {
            Busy = true; Play(refuseClip); Refused?.Invoke(); float from = On ? 1f : 0f, way = On ? -refusal : refusal;
            for (float t = 0f; t < 1f; t += Time.deltaTime / (seconds * 0.6f)) { Show(from + way * Mathf.Sin(t * Mathf.PI * 0.5f)); yield return null; }
            yield return new WaitForSeconds(0.12f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / (seconds * 0.8f)) { Show(from + way * (1f - t * t)); yield return null; }
            Show(from); Busy = false;
        }

        void Show(float k)
        {
            Position = k; if (rest == null) { rest = new Vector3[movers.Length]; for (int i = 0; i < rest.Length; i++) if (movers[i].what) rest[i] = movers[i].what.localPosition; }
            for (int i = 0; i < movers.Length; i++) { var m = movers[i]; if (!m.what) continue; m.what.localRotation = Quaternion.Euler(Vector3.LerpUnclamped(m.off, m.on, k)); if (m.slide != Vector3.zero) m.what.localPosition = rest[i] + m.slide * k; }
        }
        void Play(AudioClip c) { if (!c) return; var s = ThresholdSfx.At(c, FocusPoint, volume, 1.6f, 35f, UnityEngine.Random.Range(0.97f, 1.03f)); if (s) s.outputAudioMixerGroup = output; }
    }
}
