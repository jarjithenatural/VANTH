using System.Collections.Generic;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.District
{
    /// <summary>What can be done with the thing one looks at, and a short line when it cannot be done. Looks as in the scenes before.</summary>
    public class DistrictHud : MonoBehaviour
    {
        static readonly Dictionary<string, (string en, string ka)> own = new Dictionary<string, (string, string)> { ["act.slide"] = ("slide", "ჩამოსრიალდი") };
        static string Verb(string key) => own.TryGetValue(key, out var v) ? (Loc.IsGeorgian ? v.ka : v.en) : PostArtifactText.Verb(key);
        Interactor interactor; GUIStyle small, line; float styledFor = -1f, look; bool styledKa; string message; float until, alpha;

        public void Say(string text, float seconds) { message = text; until = Time.time + seconds; }
        void Update()
        {
            alpha = Mathf.MoveTowards(alpha, Time.time < until ? 1f : 0f, Time.deltaTime * 4f);
            if (!interactor && Time.unscaledTime > look) { look = Time.unscaledTime + 0.5f; interactor = FindAnyObjectByType<Interactor>(); }
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; var flow = GameFlow.Instance; if (flow != null && flow.HideHud) return; var focus = interactor && interactor.isActiveAndEnabled ? interactor.Focus : null; if (focus == null && alpha < 0.004f) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f; bool ka = Loc.IsGeorgian;
            if (small == null || !Mathf.Approximately(styledFor, s) || styledKa != ka)
            {
                styledFor = s; styledKa = ka; small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter };
                line = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter };
            }
            GUI.depth = -60; var old = GUI.color;
            if (focus != null) { string verb = Verb(focus.Verb); GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.8f); GUI.Label(new Rect(w * 0.5f - 300f * s, h * 0.5f + 44f * s, 600f * s, 26f * s), (ka ? verb : verb.ToUpperInvariant()) + "   ·   E", small); }
            if (alpha > 0.004f) { GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.95f * alpha); GUI.Label(new Rect(w * 0.15f, h * 0.72f - 45f * s, w * 0.7f, 90f * s), message, line); }
            GUI.color = old;
        }
    }
}
