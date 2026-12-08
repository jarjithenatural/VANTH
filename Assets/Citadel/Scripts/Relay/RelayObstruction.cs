using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: a carved monolith standing in a floor track. Pushed, it grinds along the track to its
    /// other stop; pushed again, it grinds back. It stops light (and people) like any wall.
    /// </summary>
    public class RelayObstruction : Interactable
    {
        [Tooltip("World offset from the first stop to the second.")]
        public Vector3 travel = new Vector3(-4.4f, 0f, 0f);
        public float duration = 3.6f;

        public bool Moved { get; private set; }
        public bool Moving { get; private set; }
        public bool Locked { get; set; }
        public event Action Shifted;
        Vector3 rest;

        void Awake() { rest = transform.position; }

        public override string Verb => "act.push";
        public override bool CanInteract(Vector3 eye) => !Locked && !Moving;
        public override void Interact() { if (!Locked && !Moving) StartCoroutine(Slide(!Moved)); }

        public void SetMovedInstant(bool moved)
        {
            StopAllCoroutines(); Moving = false;
            Moved = moved;
            transform.position = rest + (moved ? travel : Vector3.zero);
            Physics.SyncTransforms();
        }

        /// <summary>Grind (animated) to a stop, e.g. when the chamber is reset.</summary>
        public void SlideTo(bool moved)
        {
            if (moved == Moved && !Moving) return;
            StopAllCoroutines();
            StartCoroutine(Slide(moved));
        }

        IEnumerator Slide(bool toMoved)
        {
            Moving = true;
            Vector3 from = transform.position, to = rest + (toMoved ? travel : Vector3.zero);
            float dist = Vector3.Distance(from, to), dur = duration * Mathf.Clamp01(dist / Mathf.Max(0.01f, travel.magnitude));
            if (dur > 0.05f)
            {
                CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.4f, 6f, 120f, 0.5f);
                CitadelSfx.At(CitadelSfx.Grind(3.6f), transform.position + Vector3.up * 3f, 0.9f, 10f, 220f, 0.9f);
                for (float t = 0f; t < dur; t += Time.deltaTime)
                {
                    float k = t / dur;
                    float s = Mathf.SmoothStep(0f, 1f, k) + 0.003f * Mathf.Sin(t * 21f) * Mathf.Sin(k * Mathf.PI);
                    transform.position = Vector3.LerpUnclamped(from, to, s);
                    Physics.SyncTransforms();
                    yield return null;
                }
            }
            transform.position = to;
            Physics.SyncTransforms();
            CitadelSfx.At(CitadelSfx.Thud(), transform.position + Vector3.up * 2f, 0.8f, 10f, 260f, 1.1f);
            Moved = toMoved;
            Moving = false;
            Shifted?.Invoke();
        }
    }
}
