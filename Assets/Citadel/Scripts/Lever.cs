using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// FRAGMENT TWO. A lever on a gallery high on the wall. Thrown, it releases a counterweight mechanism:
    /// the great wheel under the ceiling turns, the weight climbs, and the cage holding the fragment comes down.
    /// </summary>
    public class Lever : Interactable
    {
        public Transform arm;
        public Vector3 armAxis = Vector3.right;
        public float fromAngle = -40f, toAngle = 40f;
        public CounterweightLift lift;
        public bool Pulled { get; private set; }
        public event Action Thrown;

        void Awake() { if (arm != null) arm.localRotation = Quaternion.AngleAxis(fromAngle, armAxis); }

        public override string Verb => "act.pull";
        public override bool CanInteract(Vector3 eye) => !Pulled;
        public override void Interact() { if (!Pulled) StartCoroutine(Throw()); }

        public void SetPulledInstant()
        {
            Pulled = true;
            if (arm != null) arm.localRotation = Quaternion.AngleAxis(toAngle, armAxis);
            if (lift != null) lift.SetLoweredInstant();
        }

        IEnumerator Throw()
        {
            Pulled = true;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                if (arm != null) arm.localRotation = Quaternion.AngleAxis(Mathf.Lerp(fromAngle, toAngle, k), armAxis);
                yield return null;
            }
            if (arm != null) arm.localRotation = Quaternion.AngleAxis(toAngle, armAxis);
            CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 1f, 6f, 200f);
            Thrown?.Invoke();
            yield return new WaitForSeconds(1.2f);
            if (lift != null) lift.Lower();
        }
    }

}
