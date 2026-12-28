using UnityEngine;
using Vanth.Citadel;
using Vanth.Flow;

namespace Vanth.Facility
{
    /// <summary>Only for the grey version: says which room this is and what will come here, and what E does.</summary>
    public class GreyGuide : MonoBehaviour
    {
        Interactor hands; Transform who; SectionStage.Zone now; float since, styled = -1f; GUIStyle small, big; public static string Room { get; private set; }
        void Update()
        {
            if (!hands) hands = FindAnyObjectByType<Interactor>(); if (!who && hands) who = hands.GetComponentInParent<Parkour.Player.PlayerMovement>()?.transform; var s = SectionStage.Instance; if (!who || !s) return;
            var z = s.At(who.position); if (z == null || z == now) return; if (now == null || z.name != now.name) since = Time.time; now = z; Room = z.name;
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || GameFlow.Instance && GameFlow.Instance.Current != GameFlow.State.Playing) return; float w = Screen.width, h = Screen.height, s = h / 1080f;
            if (small == null || !Mathf.Approximately(styled, s)) { styled = s; small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(15 * s) }; big = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(27 * s) }; }
            GUI.depth = -60; var old = GUI.color; void Label(Rect r, string t, GUIStyle st, float a, TextAnchor at) { st.alignment = at; GUI.color = new Color(0f, 0f, 0f, a * 0.7f); GUI.Label(new Rect(r.x + 1.5f * s, r.y + 1.5f * s, r.width, r.height), t, st); GUI.color = new Color(0.88f, 0.9f, 0.92f, a); GUI.Label(r, t, st); }
            if (now != null && SectionStage.Instance) { float a = Mathf.Lerp(0.38f, 1f, Mathf.Clamp01(7f - (Time.time - since))); float x = 48f * s, y = 40f * s; Label(new Rect(x, y, w * 0.7f, 30f * s), "GREY VERSION   ·   " + SectionStage.Instance.title.ToUpperInvariant(), small, a * 0.7f, TextAnchor.UpperLeft); Label(new Rect(x, y + 24f * s, w * 0.7f, 44f * s), now.name.ToUpperInvariant(), big, a, TextAnchor.UpperLeft); Label(new Rect(x, y + 64f * s, w * 0.7f, 30f * s), now.note, small, a * 0.85f, TextAnchor.UpperLeft); }
            var f = hands && hands.isActiveAndEnabled ? hands.Focus : null; if (f) Label(new Rect(w * 0.1f, h * 0.5f + 40f * s, w * 0.8f, 40f * s), "OPEN   ·   E", small, 0.85f, TextAnchor.UpperCenter); if (SectionRide.Riding) Label(new Rect(w * 0.1f, h * 0.5f + 40f * s, w * 0.8f, 40f * s), "ONE MOMENT", small, 0.6f, TextAnchor.UpperCenter); GUI.color = old;
        }
    }
}
