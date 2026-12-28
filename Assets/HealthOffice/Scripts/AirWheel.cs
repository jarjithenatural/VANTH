using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// The valve on a riser pipe: opened, it lets its wing's air out, wherever that wing is. Without air behind it, it turns loosely and nothing
    /// happens.
    /// </summary>
    public class AirWheel : Interactable
    {
        public int wing; public Transform wheel; public AudioClip turn, loose;
        public int Turned { get; private set; }
        bool busy;
        public override string Verb => "act.turn";
        public override bool CanInteract(Vector3 eye) => !busy && AirSystem.Instance && AirSystem.Instance.Blower;
        public override void Interact()
        {
            if (busy) return;
            var s = AirSystem.Instance; bool air = s.Holds(wing); ThresholdSfx.At(air ? turn : loose, FocusPoint, 0.8f, 1.8f, 35f, Random.Range(0.96f, 1.04f)); StartCoroutine(Go(air ? 400f : 250f, air ? 1.9f : 0.9f)); Turned++;
        }
        IEnumerator Go(float degrees, float seconds)
        {
            busy = true; var from = wheel.localRotation; for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { float k = t * t * (3f - 2f * t); wheel.localRotation = from * Quaternion.Euler(0f, 0f, -degrees * k); if (t > 0.45f && AirSystem.Instance.Holds(wing)) AirSystem.Instance.Release(wing); yield return null; }
            wheel.localRotation = from * Quaternion.Euler(0f, 0f, -degrees); busy = false;
        }
    }
}
