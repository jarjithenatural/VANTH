using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>An ordinary door with one or two leaves (the cleaner's store). It opens and stays open.</summary>
    public class SwingDoor : Interactable
    {
        public Transform[] leaves = new Transform[0];
        public float[] angles = new float[0];
        public float seconds = 1.2f;
        [Tooltip("Lock, leaf and stop: the same sound as door 380. Empty: a plain clank.")]
        public AudioClip openClip;
        public AudioMixerGroup output;
        public bool IsOpen { get; private set; }

        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => !IsOpen;
        public override void Interact() { if (!IsOpen) StartCoroutine(Open()); }

        IEnumerator Open()
        {
            IsOpen = true;
            if (openClip) { var s = ThresholdSfx.At(openClip, FocusPoint, 0.85f, 2.2f, 45f, 1f); if (s) s.outputAudioMixerGroup = output; }
            else CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.35f, 2f, 30f, 1.5f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { Set(Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Set(1f);
        }

        void Set(float k) { for (int i = 0; i < leaves.Length; i++) leaves[i].localRotation = Quaternion.Euler(0f, angles[i] * k, 0f); }
    }
}
