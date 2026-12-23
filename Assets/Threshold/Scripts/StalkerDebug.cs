using System.Text;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// Seeing what the stalker thinks. In the Scene view (select it, or tick alwaysGizmos): its path, its guess of where
    /// you are (red), where it last saw you (orange), where it thinks you were going (magenta), its sight cone, and its
    /// memory of clues (one sphere each, coloured by kind, fading with confidence; crossed when checked). In play, F9
    /// toggles an overlay with its mode, evidence, speed, clues and counters. Costs nothing while hidden.
    /// </summary>
    public class StalkerDebug : MonoBehaviour
    {
        public Stalker stalker;
        public bool overlay;
        public bool alwaysGizmos;
        readonly StringBuilder sb = new StringBuilder(512);
        float nextText; string text = "";
        GUIStyle style;

        void Awake() { if (stalker == null) stalker = GetComponent<Stalker>(); }

        void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame) overlay = !overlay;
            if (!overlay || !stalker || Time.unscaledTime < nextText) return;
            nextText = Time.unscaledTime + 0.1f;
            sb.Clear();
            sb.Append("STALKER  ").Append(stalker.CurrentMode).Append("  (").Append(stalker.Current).Append(")\n");
            if (stalker.body) { var bd = stalker.body; sb.Append("body ").Append(bd.CurrentPosture).Append(bd.Flipping ? " (rolling)" : "").Append("   on ").Append(bd.CurrentRoute.HasValue ? bd.CurrentRoute.Value.ToString() : "floor").Append(bd.Perched ? " (perched)" : "").Append("   walls ").Append(bd.WallRuns).Append(" perches ").Append(bd.Perches).Append(" drops ").Append(bd.Drops).Append('\n'); }
            sb.Append("evidence ").Append(stalker.Evidence.ToString("0.00")).Append("   speed ").Append(stalker.Speed.ToString("0.0")).Append(" m/s");
            if (stalker.Calm) sb.Append("   calm ").Append((stalker.CalmUntil - Time.time).ToString("0"));
            sb.Append('\n');
            sb.Append("heard ").Append((Time.time - stalker.LastHeardTime).ToString("0.0")).Append(" s ago   search points ").Append(stalker.SearchPointsLeft).Append('\n');
            sb.Append("sightings ").Append(stalker.Sightings).Append("  losses ").Append(stalker.Losses).Append("  props ").Append(stalker.PropsInspected).Append('/').Append(stalker.PropsOpened)
              .Append("  objects ").Append(stalker.ObjectsInspected).Append("  wrong turns ").Append(stalker.WrongTurns).Append("  double-backs ").Append(stalker.DoubleBacks).Append("  false leads ").Append(stalker.FalseLeads).Append('\n');
            if (HideProp.Occupied) sb.Append("player inside ").Append(HideProp.Occupied.name).Append('\n');
            sb.Append("clues:\n");
            foreach (var l in stalker.memory.leads)
                sb.Append("  ").Append(l.kind).Append(" conf ").Append(stalker.memory.Confidence(l).ToString("0.00")).Append(" age ").Append(l.Age.ToString("0")).Append(l.checkedOut ? " checked" : "").Append('\n');
            text = sb.ToString();
        }

        void OnGUI()
        {
            if (!overlay || !stalker) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = false, normal = { textColor = new Color(0.85f, 1f, 0.85f) } };
            var r = new Rect(12, 12, 560, 26 + 16 * (8 + stalker.memory.leads.Count));
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, r.height), text, style);
        }

        static Color KindColour(LeadKind k) => k switch
        {
            LeadKind.Sight => Color.red, LeadKind.Trail => new Color(1f, 0.4f, 1f), LeadKind.Object => Color.yellow,
            LeadKind.HideEntry => new Color(1f, 0.5f, 0f), LeadKind.Ring => Color.cyan, LeadKind.Settling => Color.grey, _ => new Color(0.4f, 0.7f, 1f)
        };

        void OnDrawGizmos() { if (alwaysGizmos) Draw(); }
        void OnDrawGizmosSelected() { if (!alwaysGizmos) Draw(); }

        void Draw()
        {
            if (!stalker) return;
            var p = stalker.transform.position + Vector3.up * 0.2f;
            if (Application.isPlaying)
            {
                Gizmos.color = Color.white;
                var pts = stalker.PathPoints; Vector3 a = p;
                if (pts != null) foreach (var q in pts) { Gizmos.DrawLine(a, q + Vector3.up * 0.2f); a = q + Vector3.up * 0.2f; }
                Gizmos.color = Color.red; Gizmos.DrawWireSphere(stalker.Estimate, 0.6f);
                Gizmos.color = new Color(1f, 0.55f, 0f); Gizmos.DrawWireCube(stalker.LastSeenPosition, Vector3.one * 0.5f);
                Gizmos.color = Color.magenta; Gizmos.DrawLine(stalker.LastSeenPosition, stalker.Prediction); Gizmos.DrawWireSphere(stalker.Prediction, 0.4f);
                foreach (var l in stalker.memory.leads)
                {
                    var c = KindColour(l.kind); c.a = Mathf.Clamp(stalker.memory.Confidence(l), 0.15f, 1f); Gizmos.color = c;
                    Gizmos.DrawSphere(l.at + Vector3.up * 0.3f, 0.25f);
                    if (l.checkedOut) { Gizmos.DrawLine(l.at + new Vector3(-0.4f, 0.3f, -0.4f), l.at + new Vector3(0.4f, 0.3f, 0.4f)); Gizmos.DrawLine(l.at + new Vector3(-0.4f, 0.3f, 0.4f), l.at + new Vector3(0.4f, 0.3f, -0.4f)); }
                    if (l.heading.sqrMagnitude > 0.01f) Gizmos.DrawRay(l.at + Vector3.up * 0.3f, l.heading.normalized * 2f);
                }
            }
            // sight cone (flat)
            Gizmos.color = new Color(1f, 1f, 0.3f, 0.5f);
            var f = stalker.transform.forward; float half = stalker.sightHalfAngle, range = stalker.sightRange;
            var eye = p + Vector3.up * 1.4f;
            var l1 = Quaternion.AngleAxis(-half, Vector3.up) * f * range; var r1 = Quaternion.AngleAxis(half, Vector3.up) * f * range;
            Gizmos.DrawLine(eye, eye + l1); Gizmos.DrawLine(eye, eye + r1);
            Vector3 prev = eye + l1;
            for (int i = 1; i <= 12; i++) { var q = eye + Quaternion.AngleAxis(Mathf.Lerp(-half, half, i / 12f), Vector3.up) * f * range; Gizmos.DrawLine(prev, q); prev = q; }
        }
    }
}
