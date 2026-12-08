using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// The suspended formations and the great wheels of the hall: they turn very slowly about any axis and
    /// breathe up and down, never fast enough to watch, always enough to notice they are not where they were.
    /// </summary>
    public class CitadelDrift : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 1f;
        public float bobAmplitude = 0f;
        public float bobPeriod = 30f;
        public float phase;

        Vector3 restPos; Quaternion restRot;

        void Awake() { restPos = transform.localPosition; restRot = transform.localRotation; }

        void Update()
        {
            float t = Time.time + phase;
            transform.localRotation = restRot * Quaternion.AngleAxis(t * degreesPerSecond, axis);
            if (bobAmplitude > 0f) transform.localPosition = restPos + Vector3.up * bobAmplitude * Mathf.Sin(t * 2f * Mathf.PI / Mathf.Max(1f, bobPeriod));
        }
    }
}
