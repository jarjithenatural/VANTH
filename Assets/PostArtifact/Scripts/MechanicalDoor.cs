using System.Collections;
using UnityEngine;
using Vanth.Citadel;

namespace Vanth.PostArtifact
{
    /// <summary>The door into the Memory Section: it stands raised, and drops shut behind the player for good.</summary>
    public class MechanicalDoor : MonoBehaviour
    {
        public Transform slab;
        public float lift = 3.8f;
        public float seconds = 0.7f;
        public bool Shut { get; private set; }
        Vector3 down;

        void Awake() { down = slab.localPosition; slab.localPosition = down + Vector3.up * lift; }
        public void SetShutInstant() { Shut = true; slab.localPosition = down; }

        public IEnumerator Close()
        {
            if (Shut) yield break;
            Shut = true;
            CitadelSfx.At(CitadelSfx.Ratchet(), slab.position, 1f, 6f, 120f, 0.7f);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                slab.localPosition = down + Vector3.up * (lift * (1f - k * k));
                yield return null;
            }
            slab.localPosition = down;
            CitadelSfx.At(CitadelSfx.Clank(), slab.position, 1f, 6f, 150f, 0.6f);
            CitadelSfx.At(CitadelSfx.Thud(), slab.position, 1f, 6f, 150f, 0.8f);
        }
    }
}
