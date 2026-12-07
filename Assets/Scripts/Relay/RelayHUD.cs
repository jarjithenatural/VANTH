using UnityEngine;

namespace Vanth.Relay
{
    /// <summary>
    /// Minimal diegetic-leaning HUD: one thin ember line, the leg clock, vessel and echo counts,
    /// centred messages (inscriptions, grades), the title card and the end-of-run results.
    /// Everything else is told by the world (light columns, colour draining from the screen).
    /// </summary>
    public class RelayHUD : MonoBehaviour
    {
        public RelayRun run;
        public Color ember = new Color(1f, 0.64f, 0.32f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);

        GUIStyle small, message, sub, title, titleSub, results;
        float scale;

        void Styles()
        {
            float s = Screen.height / 1080f;
            if (small != null && Mathf.Approximately(s, scale)) return;
            scale = s;
            small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15 * s), alignment = TextAnchor.MiddleLeft };
            message = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
            sub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(110 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            titleSub = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.MiddleCenter };
            results = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.UpperCenter, richText = true };
        }

        static void Shadowed(Rect r, string text, GUIStyle st, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, c.a * 0.55f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = c;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (run == null || run.player == null) return;
            Styles();
            float w = Screen.width, h = Screen.height, s = scale;
            GUI.depth = 10;

            // ---- title card ----
            if (run.TitleAlpha > 0f)
            {
                Shadowed(new Rect(0, h * 0.30f, w, 140 * s), "V A N T H", title, new Color(pale.r, pale.g, pale.b, run.TitleAlpha));
                Shadowed(new Rect(0, h * 0.30f + 130 * s, w, 40 * s), "carry the light", titleSub, new Color(ember.r, ember.g, ember.b, run.TitleAlpha));
            }

            // ---- ember line (bottom centre) ----
            if (!run.Finished)
            {
                float f = run.EmberFraction;
                float bw = 420 * s, bh = Mathf.Max(2f, 3 * s);
                float x = (w - bw) * 0.5f, y = h - 70 * s;
                float flick = f < 0.25f ? 0.55f + 0.45f * Mathf.PerlinNoise(Time.time * 18f, 0f) : 1f;
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.16f);
                GUI.DrawTexture(new Rect(x, y, bw, bh), Texture2D.whiteTexture);
                GUI.color = new Color(ember.r, ember.g, ember.b, 0.95f * flick);
                float fw = bw * f;
                GUI.DrawTexture(new Rect(x + (bw - fw) * 0.5f, y, fw, bh), Texture2D.whiteTexture); // burns in from both ends
                GUI.color = old;
                Shadowed(new Rect(x, y - 26 * s, bw, 22 * s), "EMBER", small, new Color(ember.r, ember.g, ember.b, 0.8f));
                var right = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
                Shadowed(new Rect(x, y - 26 * s, bw, 22 * s), RelayRun.FormatTime(run.LegTime), right, new Color(pale.r, pale.g, pale.b, 0.8f));
            }

            // ---- vessels lit (top left) and echoes (top right) ----
            int nV = run.vessels.Length;
            for (int i = 0; i < nV; i++)
            {
                bool lit = run.vessels[i].Current == Vessel.State.Lit;
                bool target = run.vessels[i].Current == Vessel.State.Target;
                var old = GUI.color;
                GUI.color = lit ? ember : target ? new Color(ember.r, ember.g, ember.b, 0.35f + 0.3f * Mathf.Sin(Time.time * 2.2f)) : new Color(1, 1, 1, 0.18f);
                GUI.DrawTexture(new Rect(32 * s + i * 22 * s, 34 * s, 10 * s, 10 * s), Texture2D.whiteTexture);
                GUI.color = old;
            }
            var rs = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            Shadowed(new Rect(w - 260 * s, 26 * s, 228 * s, 26 * s), $"ECHOES  {run.EchoesFound} / {run.EchoCount}", rs, new Color(pale.r, pale.g, pale.b, 0.7f));

            // ---- centred message ----
            float a = run.MessageAlpha;
            if (a > 0f)
            {
                if (!string.IsNullOrEmpty(run.Message))
                    Shadowed(new Rect(w * 0.15f, h * 0.36f, w * 0.7f, 110 * s), run.Message, message, new Color(pale.r, pale.g, pale.b, a));
                if (!string.IsNullOrEmpty(run.SubMessage))
                    Shadowed(new Rect(w * 0.2f, h * 0.36f + 105 * s, w * 0.6f, 50 * s), run.SubMessage, sub, new Color(ember.r, ember.g, ember.b, a));
            }

            // ---- results ----
            if (run.ShowResults)
            {
                var old = GUI.color;
                GUI.color = new Color(0.05f, 0.055f, 0.06f, 0.72f);
                GUI.DrawTexture(new Rect(w * 0.32f, h * 0.2f, w * 0.36f, h * 0.6f), Texture2D.whiteTexture);
                GUI.color = old;
                string hex = ColorUtility.ToHtmlStringRGB(ember);
                var sb = new System.Text.StringBuilder();
                sb.Append("<size=" + Mathf.RoundToInt(34 * s) + ">THE RELAY IS COMPLETE</size>\n\n");
                for (int i = 0; i < run.LegTimes.Length; i++)
                    sb.Append($"{run.vessels[i + 1].displayName}    {RelayRun.FormatTime(run.LegTimes[i])}    <color=#{hex}>{run.LegGrades[i]}</color>    <color=#888888>best {RelayRun.FormatTime(run.LegBests[i])}</color>\n");
                sb.Append($"\nRUN    <color=#{hex}>{RelayRun.FormatTime(run.RunTime)}</color>" + (run.NewBestRun ? "    NEW BEST" : $"    best {RelayRun.FormatTime(run.BestRun)}") + "\n");
                sb.Append($"ECHOES    {run.EchoesFound} / {run.EchoCount}\n\n");
                sb.Append("<color=#888888>R  —  carry the light again</color>");
                GUI.Label(new Rect(w * 0.32f, h * 0.24f, w * 0.36f, h * 0.55f), sb.ToString(), results);
            }
            else if (run.Finished && run.MessageAlpha <= 0f)
            {
                // Results dismissed by walking away: a quiet footer while the player explores.
                Shadowed(new Rect(w * 0.2f, h - 60 * s, w * 0.6f, 30 * s), $"THE RELAY IS COMPLETE   ·   {RelayRun.FormatTime(run.RunTime)}   ·   R  —  carry the light again", sub, new Color(0.75f, 0.75f, 0.75f, 0.8f));
            }
        }
    }
}
