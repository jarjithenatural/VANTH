using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>One of the five numbered doors. Only the one marked accessible opens; the others are locked and only sound like it.</summary>
    public class NumberedDoor : Interactable
    {
        public int number;
        public bool accessible;
        public Transform leaf;
        public float openAngle = 100f;
        public PostArtifactStage stage;
        [Tooltip("A locked door being tried: handle, latch, the leaf against its frame. Empty: the plain rattle.")]
        public AudioClip[] lockedClips = new AudioClip[0];
        [Tooltip("The door that opens: lock, leaf, and the stop after the 1.4 s it takes to turn. Empty: a plain clank.")]
        public AudioClip openClip;
        public AudioMixerGroup output;
        public bool IsOpen { get; private set; }
        /// <summary>For tests: how often a locked door has been heard.</summary>
        public int Tried { get; private set; }
        static int lastClip = -1; float triedAt = -9f;     // shared, so two doors in a row differ too

        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => !IsOpen;
        public override void Interact()
        {
            if (accessible) { StartCoroutine(Open()); return; }
            Refuse();
            if (stage) stage.Say(PostArtifactText.T("locked"), 1.6f);
        }

        /// <summary>One attempt is one sound: pressing again while the door still shakes adds nothing.</summary>
        void Refuse()
        {
            if (Time.time - triedAt < 0.75f) return; triedAt = Time.time; Tried++;
            if (lockedClips.Length == 0) { ThresholdSfx.At(ThresholdSfx.Rattle(), FocusPoint, 0.6f, 1.5f, 25f, Random.Range(0.9f, 1.1f)); return; }
            int i = Random.Range(0, lockedClips.Length); if (i == lastClip) i = (i + 1) % lockedClips.Length; lastClip = i;
            var s = ThresholdSfx.At(lockedClips[i], FocusPoint, Random.Range(0.62f, 0.72f), 1.8f, 28f, Random.Range(0.95f, 1.05f)); if (s) s.outputAudioMixerGroup = output;
        }

        public void SetOpenInstant() { IsOpen = true; leaf.localRotation = Quaternion.Euler(0f, openAngle, 0f); }

        IEnumerator Open()
        {
            IsOpen = true;
            if (openClip) { var s = ThresholdSfx.At(openClip, FocusPoint, 0.85f, 2.2f, 45f, 1f); if (s) s.outputAudioMixerGroup = output; }
            else CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.5f, 3f, 50f, 1.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
            {
                leaf.localRotation = Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, t), 0f);
                yield return null;
            }
            leaf.localRotation = Quaternion.Euler(0f, openAngle, 0f);
        }
    }
}
