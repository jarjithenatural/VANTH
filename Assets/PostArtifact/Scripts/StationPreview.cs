using UnityEngine;
using Vanth.Citadel;
using Vanth.Flow;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// Only in the Memory Station's own preview scene: shows the "open" prompt, because the chase's stage script is not there.
    /// Writes no save.
    /// </summary>
    public class StationPreview : MonoBehaviour
    {
        public Interactor interactor;
        GUIStyle small; float styledFor = -1f;

        void Start() { if (StationRoot.Instance && StationRoot.Instance.steelDoor) StationRoot.Instance.steelDoor.SetShutInstant(); }   // nothing lies behind it here

        void OnGUI()
        {
            var flow = GameFlow.Instance; if (flow != null && flow.HideHud) return;
            var focus = interactor ? interactor.Focus : null; if (focus == null) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            if (small == null || !Mathf.Approximately(styledFor, s))
            {
                styledFor = s; small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter };
            }
            string verb = PostArtifactText.Verb(focus.Verb); var old = GUI.color; GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.8f);
            GUI.Label(new Rect(w * 0.5f - 300f * s, h * 0.5f + 44f * s, 600f * s, 26f * s), (Loc.IsGeorgian ? verb : verb.ToUpperInvariant()) + "   ·   E", small);
            GUI.color = old;
        }
    }
}
