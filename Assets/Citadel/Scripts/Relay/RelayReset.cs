using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: an iron lever by the way in. Pulled, it springs back, and every panel and monolith in the
    /// chamber grinds back to where it first stood. Nothing in the chamber can be broken for good.
    /// </summary>
    public class RelayReset : Interactable
    {
        public Transform arm;
        public Vector3 armAxis = Vector3.right;
        public float fromAngle = -40f, toAngle = 40f;
        public bool Locked { get; set; }
        public event Action Pulled;
        bool busy;

        void Awake() { if (arm != null) arm.localRotation = Quaternion.AngleAxis(fromAngle, armAxis); }

        public override string Verb => "act.pull";
        public override bool CanInteract(Vector3 eye) => !busy && !Locked;
        public override void Interact() { if (!busy && !Locked) StartCoroutine(Pull()); }

        IEnumerator Pull()
        {
            busy = true;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                if (arm != null) arm.localRotation = Quaternion.AngleAxis(Mathf.Lerp(fromAngle, toAngle, Mathf.SmoothStep(0f, 1f, t / 0.6f)), armAxis);
                yield return null;
            }
            if (arm != null) arm.localRotation = Quaternion.AngleAxis(toAngle, armAxis);
            CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 1f, 6f, 200f, 0.8f);
            Pulled?.Invoke();
            yield return new WaitForSeconds(1.2f);
            // The spring takes it home, slowly, tooth by tooth.
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                if (arm != null) arm.localRotation = Quaternion.AngleAxis(Mathf.Lerp(toAngle, fromAngle, Mathf.SmoothStep(0f, 1f, t / 2.4f)), armAxis);
                yield return null;
            }
            if (arm != null) arm.localRotation = Quaternion.AngleAxis(fromAngle, armAxis);
            CitadelSfx.At(CitadelSfx.Ratchet(), FocusPoint, 0.6f, 4f, 60f, 0.8f);
            busy = false;
        }
    }
}
