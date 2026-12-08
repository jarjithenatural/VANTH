using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: a polished stone-and-silver panel on a turntable. Each use turns it one notch (22.5°, so the
    /// reflected light swings 45°) within the range cut into its plinth; past the last notch it grinds back to the
    /// first. Only the polished face reflects: light striking the stone back stops there.
    /// </summary>
    public class RelayMirror : Interactable
    {
        [Tooltip("Turns about world Y. Its forward (+Z) is the polished face's outward normal.")]
        public Transform turntable;
        [Tooltip("The polished plate. A beam hitting this collider from the front is reflected.")]
        public Collider plate;
        [Tooltip("World yaw of the face normal at each notch, in turning order.")]
        public float[] yaws = { 0f };
        public int startIndex;
        public float stepSeconds = 0.85f, returnSeconds = 1.9f;
        [Tooltip("The old corner mirrors: they reflect, but nothing turns them.")]
        public bool fixedInPlace;

        public int Index { get; private set; }
        public bool Moving { get; private set; }
        public bool Locked { get; set; }
        public Vector3 Normal => turntable != null ? turntable.forward : transform.forward;
        public event Action Turned;
        float yaw;

        void Awake() { SetIndexInstant(startIndex); }

        public override string Verb => "act.turn";
        public override bool CanInteract(Vector3 eye) => !Locked && !Moving && !fixedInPlace;
        public override void Interact() { if (!Locked && !Moving && !fixedInPlace) StartCoroutine(Turn((Index + 1) % yaws.Length)); }

        public void SetIndexInstant(int i)
        {
            StopAllCoroutines(); Moving = false;
            Index = Mathf.Clamp(i, 0, yaws.Length - 1);
            yaw = yaws[Index];
            Apply();
        }

        /// <summary>Turn (animated) to a notch, e.g. when the chamber is reset.</summary>
        public void TurnTo(int i)
        {
            i = Mathf.Clamp(i, 0, yaws.Length - 1);
            if (i == Index && !Moving) return;
            StopAllCoroutines();
            StartCoroutine(Turn(i));
        }

        void Apply()
        {
            if (turntable != null) turntable.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
        }

        IEnumerator Turn(int next)
        {
            Moving = true;
            float from = yaw, delta = Mathf.DeltaAngle(from, yaws[next]);
            bool back = Mathf.Abs(delta) > 30f;
            float dur = back ? returnSeconds : stepSeconds;
            Vector3 at = FocusPoint;
            CitadelSfx.At(CitadelSfx.Clank(), at, 0.35f, 5f, 90f, back ? 0.62f : 0.85f);
            if (back) CitadelSfx.At(CitadelSfx.Grind(1.9f), at, 0.55f, 6f, 120f, 1.25f);
            int ticks = back ? 0 : 3, ticked = 0;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                float e = back ? Mathf.SmoothStep(0f, 1f, k) : 1f - Mathf.Pow(1f - Mathf.SmoothStep(0f, 1f, k), 1.6f);
                yaw = from + delta * e;
                Apply();
                // The ratchet clicks as each tooth passes.
                if (ticked < ticks && k > (ticked + 0.5f) / (ticks + 0.5f)) { ticked++; CitadelSfx.At(CitadelSfx.Ratchet(), at, 0.5f, 4f, 60f, 0.9f + 0.08f * ticked); }
                yield return null;
            }
            Index = next;
            yaw = yaws[next];
            Apply();
            CitadelSfx.At(CitadelSfx.Thud(), at, 0.28f, 5f, 80f, 2.6f);
            Moving = false;
            Turned?.Invoke();
        }
    }
}
