using UnityEngine;
using Vanth.Flow;

namespace Vanth.Relay
{
    /// <summary>
    /// Minimal HUD: one thin amber line, the leg clock, beacon and echo counts, centred messages
    /// (inscriptions, grades) and the end-of-passage results. Everything else is told by the world
    /// (light columns, the held amber light, colour draining from the screen). All text is localized.
    /// </summary>
    public class RelayHUD : MonoBehaviour
    {
        public RelayRun run;
        public Color ember = new Color(1f, 0.64f, 0.32f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);

        GUIStyle small, smallRight, message, sub, results;
        float scale;
        Language styledFor = (Language)(-1);

        void Styles()
        {
            float s = Screen.height / 1080f;
            if (small != null && Mathf.Approximately(s, scale) && styledFor == Loc.Current) return;
            scale = s;
            styledFor = Loc.Current;
            Font display = VanthType.Get(VanthType.Kind.Display), text = VanthType.Get(VanthType.Kind.Text);
            bool ka = Loc.IsGeorgian;
            small = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(15 * s), alignment = TextAnchor.MiddleLeft };
            smallRight = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            message = new GUIStyle(GUI.skin.label) { font = text, fontSize = Mathf.RoundToInt((ka ? 27 : 30) * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = ka ? FontStyle.Normal : FontStyle.Italic };
            sub = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(17 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true };
            results = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.UpperCenter, richText = true };
        }

        static Texture2D band;
        /// <summary>A soft horizontal shade behind centred text, so pale words still read against bright sky.</summary>
        static void Band(float y, float height, float alpha)
        {
            if (band == null)
            {
                band = new Texture2D(64, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int j = 0; j < 32; j++)
                    for (int i = 0; i < 64; i++)
                    {
                        float u = Mathf.Abs(i / 63f * 2f - 1f), v = Mathf.Abs(j / 31f * 2f - 1f);
                        band.SetPixel(i, j, new Color(0f, 0f, 0f, (1f - u * u) * (1f - v * v)));
                    }
                band.Apply();
            }
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * 0.42f);
            GUI.DrawTexture(new Rect(Screen.width * 0.08f, y, Screen.width * 0.84f, height), band);
            GUI.color = old;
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
            if (run == null || run.player == null || !run.isActiveAndEnabled || run.LegTimes == null) return;
            if (GameFlow.Instance != null && GameFlow.Instance.HideHud) return;
            Styles();
            float w = Screen.width, h = Screen.height, s = scale;
            GUI.depth = 10;

            // ---- amber line (bottom centre) ----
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
                Shadowed(new Rect(x, y - 26 * s, bw, 22 * s), Loc.T("hud.amber"), small, new Color(ember.r, ember.g, ember.b, 0.8f));
                Shadowed(new Rect(x, y - 26 * s, bw, 22 * s), RelayRun.FormatTime(run.LegTime), smallRight, new Color(pale.r, pale.g, pale.b, 0.8f));
            }

            // ---- beacons lit (top left) and echoes (top right) ----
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
            // The objective: one quiet line under the beacons, for as long as the way is still ahead.
            if (!run.Finished)
                Shadowed(new Rect(32 * s, 52 * s, 420 * s, 22 * s), Loc.T("obj.citadel"), small, new Color(pale.r, pale.g, pale.b, 0.62f));
            Shadowed(new Rect(w - 360 * s, 26 * s, 328 * s, 26 * s), Loc.F("hud.echoes", run.EchoesFound, run.EchoCount), smallRight, new Color(pale.r, pale.g, pale.b, 0.7f));

            // ---- centred message ----
            float a = run.MessageAlpha;
            if (a > 0f)
            {
                if (!string.IsNullOrEmpty(run.Message) || !string.IsNullOrEmpty(run.SubMessage))
                    Band(h * 0.36f - 10 * s, 175 * s, a);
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
                GUI.DrawTexture(new Rect(w * 0.3f, h * 0.2f, w * 0.4f, h * 0.6f), Texture2D.whiteTexture);
                GUI.color = old;
                string hex = ColorUtility.ToHtmlStringRGB(ember);
                var sb = new System.Text.StringBuilder();
                sb.Append("<size=" + Mathf.RoundToInt(32 * s) + ">" + Loc.T("results.title") + "</size>\n\n");
                for (int i = 0; i < run.LegTimes.Length; i++)
                    sb.Append($"{RelayRun.VesselName(i + 1)}    {RelayRun.FormatTime(run.LegTimes[i])}    <color=#{hex}>{RelayRun.GradeName(run.LegGradeIndex[i])}</color>    <color=#888888>{Loc.F("msg.best", RelayRun.FormatTime(run.LegBests[i]))}</color>\n");
                sb.Append($"\n{Loc.T("results.run")}    <color=#{hex}>{RelayRun.FormatTime(run.RunTime)}</color>" + (run.NewBestRun ? $"    {Loc.T("msg.newbest")}" : $"    {Loc.F("msg.best", RelayRun.FormatTime(run.BestRun))}") + "\n");
                sb.Append($"{Loc.T("results.echoes")}    {run.EchoesFound} / {run.EchoCount}\n\n");
                sb.Append($"<color=#888888>{Loc.T("results.again")}</color>");
                GUI.Label(new Rect(w * 0.3f, h * 0.24f, w * 0.4f, h * 0.55f), sb.ToString(), results);
            }
            else if (run.Finished && run.MessageAlpha <= 0f)
            {
                // Results dismissed by walking away: a quiet footer while the player explores.
                Shadowed(new Rect(w * 0.15f, h - 60 * s, w * 0.7f, 30 * s), Loc.F("results.footer", RelayRun.FormatTime(run.RunTime)), sub, new Color(0.75f, 0.75f, 0.75f, 0.8f));
            }
        }
    }
}
