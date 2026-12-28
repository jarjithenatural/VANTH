using Parkour.Player;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>A swing's seat on its two chains: a pendulum that the wind keeps going a little and that a passer-by pushes aside.</summary>
    public class SwingSeat : MonoBehaviour
    {
        public float length = 1.8f, damping = 0.16f, wind = 0.10f;
        public float Angle { get; private set; }
        float rate, look, creaked; PlayerMovement player; Quaternion rest;
        void Awake() { rest = transform.localRotation; Angle = 0.05f; }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), t = Time.time; if (dt <= 0f) return; float was = rate;
            rate += (-9.81f / length * Mathf.Sin(Angle) - damping * rate + wind * (Mathf.PerlinNoise(t * 0.21f, 4.4f) - 0.42f) * (1f + Mathf.Sin(t * 2.2f))) * dt; Angle += rate * dt;
            if (!player && Time.unscaledTime > look) { look = Time.unscaledTime + 0.5f; player = FindAnyObjectByType<PlayerMovement>(); }
            if (player)
            {
                // in the swing's own measure: x along the bar, z the way it swings
                var q = transform.parent.InverseTransformPoint(player.SimulatedPosition) - transform.localPosition; float seat = length * Mathf.Sin(Angle), high = -length * Mathf.Cos(Angle);
                if (Mathf.Abs(q.x) < 0.62f && high > q.y && high < q.y + 1.85f) { float gap = seat - q.z, side = gap >= 0f ? 1f : -1f; if (Mathf.Abs(gap) < 0.50f) { float to = Mathf.Clamp((q.z + side * 0.50f) / length, -0.95f, 0.95f); Angle = Mathf.Asin(to); float v = transform.parent.InverseTransformDirection(player.Velocity).z / length * 1.1f; rate = side > 0f ? Mathf.Max(rate, v) : Mathf.Min(rate, v); } }
            }
            Angle = Mathf.Clamp(Angle, -1.25f, 1.25f); transform.localRotation = rest * Quaternion.Euler(-Angle * Mathf.Rad2Deg, 0f, 0f);
            if (was * rate < 0f && Mathf.Abs(Angle) > 0.06f && t - creaked > 0.7f) { creaked = t; ThresholdSfx.At(DistrictSfx.Creak(Random.Range(0, 3)), transform.position, Mathf.Clamp(Mathf.Abs(Angle) * 0.9f, 0.05f, 0.4f), 2f, 40f, Random.Range(0.9f, 1.08f)); }
        }
    }
}
