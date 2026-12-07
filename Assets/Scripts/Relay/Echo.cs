using UnityEngine;

namespace Vanth.Relay
{
    /// <summary>
    /// An Echo: a small cast-concrete tablet with a cold light, hidden off the main line.
    /// Collecting one reveals one line of the world's story and permanently lengthens the ember's life.
    /// Collection is saved (PlayerPrefs), so echoes are a meta-progression across runs.
    /// Pickup is detected by RelayRun with a swept test, so it works at any speed.
    /// </summary>
    public class Echo : MonoBehaviour
    {
        [Tooltip("Unique, stable id (save key). 0..N-1.")]
        public int id;
        [TextArea(2, 4)] public string inscription;
        [Tooltip("Pickup radius around the player's centre (m).")]
        public float radius = 1.8f;
        public Transform visual;
        public Light glow;
        public float spinSpeed = 25f;

        public bool Collected { get; private set; }
        string Key => $"VANTH.Echo.{id}";

        Vector3 basePos;
        float collectTime = -1f;

        void Awake()
        {
            Collected = PlayerPrefs.GetInt(Key, 0) == 1;
            if (visual != null) basePos = visual.localPosition;
            ApplyCollectedLook(true);
        }

        void Update()
        {
            if (visual == null) return;
            float t = Time.time;
            visual.localRotation = Quaternion.Euler(0f, t * spinSpeed + id * 40f, 0f);
            visual.localPosition = basePos + Vector3.up * (Mathf.Sin(t * 1.3f + id) * 0.12f);
            if (collectTime > 0f)
            {
                // Dissolve upward after pickup.
                float k = (t - collectTime) / 1.2f;
                visual.localScale = Vector3.one * Mathf.Max(0f, 1f - k);
                if (glow != null) glow.intensity = Mathf.Lerp(glow.intensity, 0f, Time.deltaTime * 3f);
                if (k >= 1f) { collectTime = -1f; ApplyCollectedLook(false); }
            }
        }

        public void Collect()
        {
            if (Collected) return;
            Collected = true;
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
            collectTime = Time.time;
        }

        void ApplyCollectedLook(bool instant)
        {
            if (!Collected) return;
            if (instant || collectTime < 0f)
            {
                if (visual != null) visual.gameObject.SetActive(false);
                if (glow != null) glow.enabled = false;
            }
        }

        public static void ResetAllSaved(int count)
        {
            for (int i = 0; i < count; i++) PlayerPrefs.DeleteKey($"VANTH.Echo.{i}");
            PlayerPrefs.Save();
        }
    }
}
