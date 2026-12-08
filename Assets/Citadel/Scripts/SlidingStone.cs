using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// FRAGMENT ONE. A monolith standing in a worn floor groove, flush against a niche in the wall.
    /// Pushed from its open end it grinds along the groove and uncovers the niche. It can only be pushed
    /// away from the player (the groove and the scrape marks show which way it has moved before).
    /// </summary>
    public class SlidingStone : Interactable
    {
        [Tooltip("World offset of the full slide.")]
        public Vector3 travel = new Vector3(0f, 0f, 13f);
        public float duration = 7f;
        public bool Moved { get; private set; }
        public event Action Finished;
        bool moving;
        Vector3 rest;

        void Awake() { rest = transform.position; }

        public override string Verb => "act.push";
        public override bool CanInteract(Vector3 eye) => !Moved && !moving && Vector3.Dot(eye - transform.position, travel) < 0f;
        public override void Interact() { if (!Moved && !moving) StartCoroutine(Slide()); }

        public void SetMovedInstant()
        {
            Moved = true;
            transform.position = rest + travel;
            Physics.SyncTransforms();
        }

        IEnumerator Slide()
        {
            moving = true;
            CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.5f, 6f, 120f, 0.55f);
            yield return new WaitForSeconds(0.5f);
            CitadelSfx.At(CitadelSfx.Grind(duration), transform.position + Vector3.up * 3f, 1f, 10f, 260f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                // Slow to start, a few catches in the groove, slow to stop: it is very heavy.
                float s = Mathf.SmoothStep(0f, 1f, k) + 0.004f * Mathf.Sin(t * 23f) * Mathf.Sin(k * Mathf.PI);
                transform.position = rest + travel * s;
                Physics.SyncTransforms();
                yield return null;
            }
            transform.position = rest + travel;
            Physics.SyncTransforms();
            CitadelSfx.At(CitadelSfx.Thud(), transform.position + Vector3.up * 2f, 1f, 10f, 300f);
            moving = false;
            Moved = true;
            Finished?.Invoke();
        }
    }

}
