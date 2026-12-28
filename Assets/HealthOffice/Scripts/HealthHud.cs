using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Vanth.Citadel;
using Vanth.Flow;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>The few words on the screen in this chapter, drawn as in the earlier ones, and the paper that is held before the eyes while it is read.</summary>
    public class HealthHud : MonoBehaviour
    {
        static HealthHud me; Interactor interactor; GUIStyle small, line; float styledFor = -1f, look; bool styledKa; string message; float until, alpha;
        Texture paper; Rect cell; float ratio, shown, turn; bool open; int openedAt; Parkour.Player.PlayerInputReader reader; float volume;
        public AudioClip take, put;
        /// <summary>A paper is being read.</summary>
        public static bool Reading => me && (me.open || me.shown > 0.02f);
        public static bool SimulateClose;
        void Awake() => me = this;
        void OnDestroy() { if (me == this) me = null; }
        public static void Tell(string text, float seconds = 2.2f) { if (!me) return; me.message = text; me.until = Time.time + seconds; }
        /// <summary>What was said last (for tests).</summary>
        public static string Last => me ? me.message : null;

        public static void Read(Texture sheet, Rect uv, float widthToHeight)
        {
            if (!me || me.open) return; me.paper = sheet; me.cell = uv; me.ratio = widthToHeight; me.open = true; me.openedAt = Time.frameCount; me.turn = Random.Range(-1.6f, 1.6f); var s = HealthStage.Instance; me.reader = s && s.Player ? s.Player.GetComponent<Parkour.Player.PlayerInputReader>() : null; if (me.reader) me.reader.enabled = false; if (s && s.Look) s.Look.enabled = false; if (me.interactor) me.interactor.enabled = false; me.Rustle(me.take);
        }
        void Rustle(AudioClip c) { var s = HealthStage.Instance; if (c && s && s.Look) ThresholdSfx.At(c, s.Look.playerCamera.transform.position + s.Look.playerCamera.transform.forward * 0.4f, 0.5f, 1f, 12f, Random.Range(0.94f, 1.06f)); }
        void Close() { if (!open) return; open = false; Rustle(put); Free(); }
        static bool Paused => GameFlow.Instance && GameFlow.Instance.Current != GameFlow.State.Playing;
        void Free() { if (reader) { reader.enabled = true; reader.ConsumeStation(); } var s = HealthStage.Instance; if (s && s.Look) s.Look.enabled = true; if (interactor) interactor.enabled = true; reader = null; }

        void Update()
        {
            alpha = Mathf.MoveTowards(alpha, Time.time < until ? 1f : 0f, Time.deltaTime * 4f); shown = Mathf.MoveTowards(shown, open ? 1f : 0f, Time.unscaledDeltaTime / 0.28f);
            if (!interactor && Time.unscaledTime > look) { look = Time.unscaledTime + 0.5f; interactor = FindAnyObjectByType<Interactor>(); }
            if (open && Time.frameCount > openedAt + 2 && !Paused)
            {
                bool shut = SimulateClose; SimulateClose = false;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current; var m = Mouse.current; var pad = Gamepad.current; shut |= kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) || m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) || pad != null && (pad.buttonWest.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
#endif
                if (shut) Close();
            }
            if (open && !Paused && reader && reader.enabled) Close();      // back from the pause menu: it has given everything back already
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; if (Paused) return; var focus = interactor && interactor.isActiveAndEnabled ? interactor.Focus : null; if (focus == null && alpha < 0.004f && shown < 0.004f) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f; bool ka = Loc.IsGeorgian;
            if (small == null || !Mathf.Approximately(styledFor, s) || styledKa != ka)
            {
                styledFor = s; styledKa = ka; small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter }; line = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter };
            }
            GUI.depth = -60; var old = GUI.color; string E(string v) => (ka ? v : v.ToUpperInvariant()) + "   ·   E";
            if (shown > 0.004f && paper)
            {
                float k = 1f - (1f - shown) * (1f - shown); GUI.color = new Color(0f, 0f, 0f, 0.80f * k); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); float ph = Mathf.Min(h * 0.86f, w * 0.80f / ratio), pw = ph * ratio; var r = new Rect((w - pw) / 2f, (h - ph) / 2f - 10f * s + (1f - k) * h * 0.35f, pw, ph);
                var m = GUI.matrix; GUIUtility.RotateAroundPivot(turn + (1f - k) * 7f, r.center); GUI.color = new Color(0f, 0f, 0f, 0.5f * k); GUI.DrawTexture(new Rect(r.x + 10f * s, r.y + 14f * s, r.width, r.height), Texture2D.whiteTexture); GUI.color = new Color(0.80f, 0.78f, 0.72f, k); GUI.DrawTextureWithTexCoords(r, paper, cell); GUI.matrix = m;
                GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.7f * k); GUI.Label(new Rect(w * 0.5f - 300f * s, h - 46f * s, 600f * s, 26f * s), E(HealthText.Verb("act.put")), small);
            }
            else if (focus != null) { GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.8f); GUI.Label(new Rect(w * 0.5f - 300f * s, h * 0.5f + 44f * s, 600f * s, 26f * s), E(HealthText.Verb(focus.Verb)), small); }
            if (alpha > 0.004f) { GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.95f * alpha); GUI.Label(new Rect(w * 0.15f, h * 0.72f - 45f * s, w * 0.7f, 90f * s), message, line); } GUI.color = old;
        }
    }
}
