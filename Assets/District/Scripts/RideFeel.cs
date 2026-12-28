using Parkour.Player;
using UnityEngine;

namespace Vanth.District
{
    /// <summary>
    /// What a body feels in a lift: a little weight when it starts, a tremble while it runs, lightness when it slows, and floors going by as
    /// a light that falls in through the crack of the doors and sinks along the walls. Only the camera moves, by millimetres. Lives on the camera for the ride.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class RideFeel : MonoBehaviour
    {
        /// <summary>Metres the eyes are pushed up (+) or down (-).</summary>
        [System.NonSerialized] public float lift;
        [System.NonSerialized] public float shake;
        /// <summary>0 = stands, 1 = full speed: how fast the floors go by.</summary>
        [System.NonSerialized] public float speed;
        Vector3 rest; float knock, rate, floor = 0.45f, now; Light crack;
        const float DoorX = 102.9f, DoorZ = 287.5f;     // the world place of the doors, the same in both scenes

        public static RideFeel On(PlayerCameraController look)
        {
            if (!look || !look.playerCamera) return null; var f = look.playerCamera.GetComponent<RideFeel>(); return f ? f : look.playerCamera.gameObject.AddComponent<RideFeel>();
        }
        void Awake() { rest = transform.localPosition; }
        public void Knock(float metresPerFrame) => rate += metresPerFrame * 14f;

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; dt = Mathf.Min(dt, 0.05f);
            rate += (-220f * knock - 18f * rate) * dt; knock += rate * dt; now = Mathf.Lerp(now, lift, 1f - Mathf.Exp(-dt * 5f));
            float a = 0.0011f * shake, t = Time.time; transform.localPosition = rest + new Vector3((Mathf.PerlinNoise(t * 17f, 3f) - 0.5f) * a, now + Mathf.Clamp(knock, -0.05f, 0.05f) + (Mathf.PerlinNoise(5f, t * 19f) - 0.5f) * 2f * a, 0f);
            if (!crack)
            {
                crack = new GameObject("RideCrack").AddComponent<Light>(); crack.type = LightType.Spot; crack.spotAngle = 168f; crack.innerSpotAngle = 60f; crack.transform.rotation = Quaternion.Euler(0f, 90f, 0f); crack.color = new Color(1f, 0.93f, 0.8f); crack.range = 3.4f; crack.shadows = LightShadows.None; crack.intensity = 0f; crack.transform.SetParent(null); DontDestroyOnLoad(crack.gameObject);
            }
            floor += dt * speed / 2.1f; float f = Mathf.Repeat(floor, 1f), p = Mathf.Clamp01(f / 0.42f); crack.intensity = p < 1f ? 1.1f * Mathf.Sin(p * Mathf.PI) * Mathf.Clamp01(speed * 3f) : 0f; crack.transform.position = new Vector3(DoorX, Mathf.Lerp(2.5f, 0f, p), DoorZ);
        }
        void OnDestroy() { transform.localPosition = rest; if (crack) Destroy(crack.gameObject); }
    }
}
