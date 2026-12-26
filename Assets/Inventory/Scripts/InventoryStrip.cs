using UnityEngine;
using Vanth.Flow;

namespace Vanth.Carry
{
    /// <summary>
    /// The nine places, small, in the lower left corner: only for a moment after something was chosen or found, then it is gone. Same letters and
    /// the same pale grey as the game's other words. Draws nothing before the first item is found.
    /// </summary>
    public class InventoryStrip : MonoBehaviour
    {
        const float Stay = 2.2f, Fade = 0.5f;
        Inventory bag; float shown = -99f, slide; GUIStyle number, title; float styledFor = -1f; bool styledKa;
        /// <summary>For tests: how visible it is now.</summary>
        public float Alpha { get; private set; }

        void OnEnable() { bag = GetComponent<Inventory>(); bag.Changed += Show; }
        void OnDisable() { if (bag) bag.Changed -= Show; }
        void Show() { if (!bag.Empty) shown = Time.unscaledTime; }

        void Update()
        {
            float t = Time.unscaledTime - shown; Alpha = bag.Empty || !Inventory.Playing ? 0f : Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((Stay + Fade - t) / Fade); slide = Mathf.Lerp(slide, bag.Selected, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
        }

        void OnGUI()
        {
            if (Alpha <= 0.003f || Event.current.type != EventType.Repaint) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f; bool ka = Loc.IsGeorgian;
            if (number == null || !Mathf.Approximately(styledFor, s) || styledKa != ka)
            {
                styledFor = s; styledKa = ka; number = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(11 * s), alignment = TextAnchor.UpperCenter };
                title = new GUIStyle(number) { fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleLeft };
            }
            var old = GUI.color; GUI.depth = -59; const int n = Inventory.Slots + 1; float cell = 46f * s, gap = 6f * s, x0 = 48f * s, y = h - 92f * s; var pale = new Color(0.86f, 0.88f, 0.9f);
            void Box(Rect r, float a) { GUI.color = new Color(pale.r, pale.g, pale.b, a * Alpha); GUI.DrawTexture(r, Texture2D.whiteTexture); }
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (cell + gap), y, cell, cell); var item = bag[i]; bool on = i == bag.Selected; GUI.color = new Color(0.02f, 0.025f, 0.03f, 0.42f * Alpha); GUI.DrawTexture(r, Texture2D.whiteTexture); Box(new Rect(r.x, r.yMax - s, r.width, s), item || i == 0 ? 0.38f : 0.14f);
                GUI.color = new Color(pale.r, pale.g, pale.b, (on ? 0.95f : item || i == 0 ? 0.55f : 0.25f) * Alpha); GUI.Label(new Rect(r.x + 3f * s, r.y + 1f * s, 12f * s, 16f * s), (i + 1).ToString(), number);
                if (item && item.icon) GUI.DrawTexture(new Rect(r.x + 9f * s, r.y + 9f * s, cell - 14f * s, cell - 14f * s), item.icon, ScaleMode.ScaleToFit, true);
                else if (i == 0) Box(new Rect(r.center.x - 5f * s, r.center.y + 2f * s, 10f * s, 1.5f * s), on ? 0.9f : 0.4f);
            }
            Box(new Rect(x0 + slide * (cell + gap), y + cell - 2f * s, cell, 2.5f * s), 0.95f);      // the mark runs to the chosen one
            GUI.color = new Color(pale.r, pale.g, pale.b, 0.85f * Alpha); string name = bag.Equipped ? bag.Equipped.Title : bag.Selected == 0 ? (ka ? "ცარიელი ხელები" : "empty hands") : (ka ? "ცარიელი" : "empty"); GUI.Label(new Rect(x0, y - 27f * s, 600f * s, 24f * s), ka ? name : name.ToUpperInvariant(), title); GUI.color = old;
        }
    }
}
