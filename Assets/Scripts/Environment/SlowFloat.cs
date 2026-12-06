using UnityEngine;

namespace Vanth.Environment
{
    /// <summary>
    /// Very slow bob and turn for decorative floating fragments (no colliders).
    /// Gives the suspended world a faint, unsettling sense of life. One transform write per frame.
    /// </summary>
    public class SlowFloat : MonoBehaviour
    {
        public float bobAmplitude = 1.5f;
        public float bobPeriod = 16f;
        public float spinDegreesPerSecond = 0.5f;
        [Range(0f, 1f)] public float phase;

        Vector3 basePosition;

        void Start()
        {
            basePosition = transform.position;
        }

        void Update()
        {
            float y = Mathf.Sin((Time.time / Mathf.Max(bobPeriod, 0.1f) + phase) * Mathf.PI * 2f) * bobAmplitude;
            transform.position = basePosition + Vector3.up * y;
            if (spinDegreesPerSecond != 0f)
                transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
