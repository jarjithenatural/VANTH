using UnityEngine;

namespace Vanth.Health
{
    /// <summary>Paper strips tied to every grille: they stand in the wind while the wing holds air and hang when it does not.</summary>
    public class AirStrips : MonoBehaviour
    {
        public Transform[] strips = new Transform[0]; public int[] wings = new int[0]; Quaternion[] rest; Transform eye; float look;
        void Awake() { rest = new Quaternion[strips.Length]; for (int i = 0; i < rest.Length; i++) rest[i] = strips[i].localRotation; }
        void Update()
        {
            var s = AirSystem.Instance; if (!s || Time.deltaTime <= 0f) return; if (!eye) { if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.5f; var c = Camera.main; if (c) eye = c.transform; return; }
            float t = Time.time; for (int i = 0; i < strips.Length; i++) { if ((strips[i].position - eye.position).sqrMagnitude > 340f) continue; float k = s.Level(wings[i]); float wind = k * (16f + 7f * Mathf.Sin(t * 9.1f + i * 1.7f) + 4f * Mathf.Sin(t * 23f + i)); strips[i].localRotation = rest[i] * Quaternion.Euler(wind, 0f, k * 5f * Mathf.Sin(t * 13f + i * 2.1f)); }
        }
    }
}
