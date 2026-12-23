using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>One of the five numbered doors. Only the one marked accessible opens; the others rattle.</summary>
    public class NumberedDoor : Interactable
    {
        public int number;
        public bool accessible;
        public Transform leaf;
        public float openAngle = 100f;
        public PostArtifactStage stage;
        public bool IsOpen { get; private set; }

        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => !IsOpen;
        public override void Interact()
        {
            if (accessible) { StartCoroutine(Open()); return; }
            ThresholdSfx.At(ThresholdSfx.Rattle(), FocusPoint, 0.6f, 1.5f, 25f, Random.Range(0.9f, 1.1f));
            if (stage) stage.Say(PostArtifactText.T("locked"), 1.6f);
        }

        public void SetOpenInstant() { IsOpen = true; leaf.localRotation = Quaternion.Euler(0f, openAngle, 0f); }

        IEnumerator Open()
        {
            IsOpen = true;
            CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.5f, 3f, 50f, 1.2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
            {
                leaf.localRotation = Quaternion.Euler(0f, openAngle * Mathf.SmoothStep(0f, 1f, t), 0f);
                yield return null;
            }
            leaf.localRotation = Quaternion.Euler(0f, openAngle, 0f);
        }
    }
}
