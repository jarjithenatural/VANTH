using UnityEngine;
using Vanth.Citadel;
using Vanth.Flow;

namespace Vanth.TheDouble
{
    /// <summary>The words on the screen of the hand test: what E does with the thing in view, what F does now, and while it is shown something, how much time is left.</summary>
    public class DoubleHud : MonoBehaviour
    {
        public DoubleTool tool; [Tooltip("The player does not have it yet: only the verbs of things are shown.")] public bool quiet; static DoubleHud me; Interactor hands; GUIStyle small, line; float styled = -1f, until, alpha; bool styledKa; string message;
        void Awake() => me = this;
        void OnDestroy() { if (me == this) me = null; }
        public static void Say(string key, float seconds = 2f) { if (!me) return; me.message = DoubleText.T(key); me.until = Time.time + seconds; }
        /// <summary>What was said last (for tests).</summary>
        public static string Last => me ? me.message : null;
        void Update() { alpha = Mathf.MoveTowards(alpha, Time.time < until ? 1f : 0f, Time.deltaTime * 4f); if (!hands) hands = FindAnyObjectByType<Interactor>(); }
        string Hint()
        {
            switch (tool.Is) { case DoubleTool.Where.Back: return "F   ·   " + DoubleText.T(tool.arm.tape.Empty ? "dbl.set" : "dbl.setknows"); case DoubleTool.Where.Coming: return DoubleText.T(tool.home.Resting ? "dbl.waits" : tool.home.AtStairs ? "pla.stairs" : "dbl.coming"); }
            if (tool.heat.Seized) return DoubleText.T("dbl.hot"); if (tool.heat.Warning && tool.heat.Wanted) return DoubleText.T("dbl.warn");
            if (tool.Showing) return DoubleText.T("dbl.showing"); string call = DoubleText.T("dbl.tap") + " F   ·   " + DoubleText.T("dbl.call"); if (!tool.arm.tape.Empty) call += "          " + DoubleText.T("dbl.showhold") + " Q   ·   " + DoubleText.T("dbl.fast"); return tool.Near ? DoubleText.T("dbl.showhold") + " F   ·   " + DoubleText.T("dbl.show") + "          " + call : call;
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !tool || GameFlow.Instance && GameFlow.Instance.Current != GameFlow.State.Playing) return; float w = Screen.width, h = Screen.height, s = h / 1080f; bool ka = Loc.IsGeorgian;
            if (small == null || !Mathf.Approximately(styled, s) || styledKa != ka) { styled = s; styledKa = ka; small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter }; line = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter }; }
            GUI.depth = -60; var old = GUI.color; string Up(string v) => ka ? v : v.ToUpperInvariant(); var pale = new Color(0.86f, 0.88f, 0.9f); void Label(float y, string t, GUIStyle st, float a) { GUI.color = new Color(pale.r, pale.g, pale.b, a); GUI.Label(new Rect(w * 0.1f, y, w * 0.8f, 44f * s), t, st); }
            var focus = hands && hands.isActiveAndEnabled ? hands.Focus : null; if (focus) Label(h * 0.5f + 40f * s, Up(DoubleText.T(focus.Verb)) + "   ·   E", small, 0.8f); if (!quiet) Label(h - 74f * s, Up(Hint()), small, 0.62f);
            if (tool.Showing) { float x0 = w * 0.5f - 8f * 19f * s, t = tool.Shown; for (int i = 0; i < 8; i++) { var r = new Rect(x0 + i * 38f * s, h - 92f * s, 32f * s, 3f * s); GUI.color = new Color(pale.r, pale.g, pale.b, 0.18f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = new Color(pale.r, pale.g, pale.b, 0.9f); r.width *= Mathf.Clamp01(t - i); GUI.DrawTexture(r, Texture2D.whiteTexture); } }
            else if (tool.heat.Heat > 0.02f && tool.Is != DoubleTool.Where.Back) { float x0 = w * 0.5f - 8f * 19f * s, t = tool.heat.Heat * 8f; for (int i = 0; i < 8; i++) { var r = new Rect(x0 + i * 38f * s, h - 92f * s, 32f * s, 3f * s); GUI.color = new Color(pale.r, pale.g, pale.b, 0.18f); GUI.DrawTexture(r, Texture2D.whiteTexture); var c = Color.Lerp(new Color(1f, 0.62f, 0.30f), new Color(1f, 0.14f, 0.07f), Mathf.InverseLerp(2f, 6f, i)); GUI.color = new Color(c.r, c.g, c.b, tool.heat.Warning && Mathf.Repeat(Time.time * 2.5f, 1f) > 0.6f ? 0.45f : 0.95f); r.width *= Mathf.Clamp01(t - i); GUI.DrawTexture(r, Texture2D.whiteTexture); } }
            if (alpha > 0.004f) Label(h * 0.72f, message, line, 0.95f * alpha); GUI.color = old;
        }
    }
}
