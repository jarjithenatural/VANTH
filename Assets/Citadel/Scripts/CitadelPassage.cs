using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Flow;
using Vanth.Relay;

namespace Vanth.Citadel
{
    /// <summary>
    /// Lives on the Firmament's citadel. Nothing changes until the passage is complete: then, after the closing
    /// lines at the sealed gate, the two doors grind apart into the blade walls and the seam of light goes out,
    /// leaving a tall slot of black. Walking into it carries the player into the Citadel (its own scene).
    /// </summary>
    public class CitadelPassage : MonoBehaviour
    {
        public RelayRun relay;
        public PlayerMovement player;
        public Transform doorL, doorR;
        [Tooltip("Local (citadel space) offsets the doors slide by when the gate opens.")]
        public Vector3 openL = new Vector3(-16f, 0f, 0f), openR = new Vector3(16f, 0f, 0f);
        public Renderer[] seams;
        [Tooltip("The black behind the doors, revealed as they part.")]
        public GameObject darkness;
        [Tooltip("Local (citadel space) box in the doorway: entering it goes inside.")]
        public Vector3 thresholdCentre = new Vector3(0f, 186.5f, 89f), thresholdSize = new Vector3(34f, 5f, 6f);
        public float openDuration = 14f;
        public string scene = CitadelSave.SceneName;

        public bool Opened { get; private set; }
        public float OpenProgress { get; private set; }
        bool leaving;
        Vector3 restL, restR;
        string message; float messageUntil, messageAlpha;

        void Awake()
        {
            if (doorL) restL = doorL.localPosition;
            if (doorR) restR = doorR.localPosition;
            if (darkness) darkness.SetActive(false);
        }

        void Update()
        {
            if (relay == null || player == null) return;
            if (!Opened && relay.Finished && relay.ShowResults) StartCoroutine(Open());

            messageAlpha = Mathf.MoveTowards(messageAlpha, Time.time < messageUntil ? 1f : 0f, Time.unscaledDeltaTime / 1.2f);
            if (!Opened || leaving || OpenProgress < 0.6f) return;
            Vector3 local = transform.InverseTransformPoint(player.SimulatedPosition + Vector3.up * 0.9f) - thresholdCentre;
            if (Mathf.Abs(local.x) <= thresholdSize.x * 0.5f && Mathf.Abs(local.y) <= thresholdSize.y * 0.5f && Mathf.Abs(local.z) <= thresholdSize.z * 0.5f)
                Enter();
        }

        /// <summary>Open the gate now (tests; the ending calls it through Update).</summary>
        public void OpenNow() { if (!Opened) StartCoroutine(Open()); }

        IEnumerator Open()
        {
            Opened = true;
            yield return new WaitForSeconds(2.5f);
            if (darkness) darkness.SetActive(true);
            Vector3 mid = doorL ? (doorL.position + doorR.position) * 0.5f : transform.position;
            CitadelSfx.At(CitadelSfx.Grind(openDuration), mid + Vector3.up * 30f, 1f, 40f, 1200f, 0.5f);
            message = Loc.T("cit.gate.open"); messageUntil = Time.time + 7f;
            for (float t = 0f; t < openDuration; t += Time.deltaTime)
            {
                OpenProgress = Mathf.SmoothStep(0f, 1f, t / openDuration);
                Pose(OpenProgress);
                if (seams != null) foreach (var r in seams) if (r) r.enabled = OpenProgress < 0.04f;
                yield return null;
            }
            OpenProgress = 1f; Pose(1f);
            CitadelSfx.At(CitadelSfx.Boom(), mid, 1f, 40f, 1500f, 0.7f);
        }

        void Pose(float k)
        {
            if (doorL) doorL.localPosition = restL + openL * k;
            if (doorR) doorR.localPosition = restR + openR * k;
            Physics.SyncTransforms();
        }

        void Enter()
        {
            leaving = true;
            // The seal would turn the player back while the screen fades: it has done its work.
            var seal = GetComponent<Vanth.Checkpoints.SealedVolume>();
            if (seal) seal.enabled = false;
            CitadelSave.Enter();
            if (GameFlow.Instance) GameFlow.Instance.TravelTo(scene);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        }

        void OnGUI()
        {
            if (messageAlpha <= 0.003f || string.IsNullOrEmpty(message)) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            var st = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((Loc.IsGeorgian ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = Loc.IsGeorgian ? FontStyle.Normal : FontStyle.Italic };
            var o = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f * messageAlpha); GUI.Label(new Rect(w * 0.15f + 1.5f, h * 0.30f + 1.5f, w * 0.7f, 80f * s), message, st);
            GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.95f * messageAlpha); GUI.Label(new Rect(w * 0.15f, h * 0.30f, w * 0.7f, 80f * s), message, st);
            GUI.color = o;
        }
    }
}
