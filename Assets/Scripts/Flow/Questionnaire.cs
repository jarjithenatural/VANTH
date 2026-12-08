using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Flow
{
    /// <summary>
    /// The opening questionnaire: before the first passage, a dark screen asks a few quiet questions about
    /// the life that was, one at a time, each with a handful of answers. The answers are saved and turned
    /// into three hidden measures (see VanthProfile); the player is never told what they mean.
    ///
    /// GameFlow starts it from "Begin" when no profile has been saved yet, and plays the introduction when
    /// it ends. Content lives in a QuestionSet asset (editable in the Inspector).
    /// Input: keyboard (W/S or arrows, Enter/Space, Escape), gamepad (d-pad or stick, South, East), mouse.
    /// Back on the first question returns to the title.
    /// </summary>
    [DefaultExecutionOrder(-290)]
    public class Questionnaire : MonoBehaviour
    {
        public QuestionSet questions;
        public VanthAudio sound;
        [Tooltip("Ask again on every new passage, not only the first.")]
        public bool askEveryNewPassage;

        [Header("Look")]
        public Color veilColor = new Color(0.018f, 0.02f, 0.024f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);
        public Color amber = new Color(1f, 0.6f, 0.26f, 1f);

        [Header("Timing (seconds)")]
        public float veilIn = 1.8f;
        public float questionIn = 1.2f;
        public float questionOut = 0.8f;
        public float between = 0.45f;
        public float closingHold = 2.6f;
        public float veilOut = 2.4f;

        public static Questionnaire Instance { get; private set; }

        public bool Running { get; private set; }
        public int Index { get; private set; }
        public int Selected { get; private set; }
        public int QuestionCount => questions != null && questions.questions != null ? questions.questions.Length : 0;
        /// <summary>Opacity of the dark veil (0..1). GameFlow fades the title out against it.</summary>
        public float Veil { get; private set; }
        public bool AcceptingInput => Running && phase == Phase.Asking && qAlpha > 0.55f;
        public bool ShouldAsk => questions != null && questions.IsUsable && (askEveryNewPassage || !VanthProfile.Completed);

        enum Phase { Idle, Opening, Asking, Leaving, Closing, Fading }
        Phase phase;
        int[] picks;
        float qAlpha, closingAlpha, hintAlpha, chosenGlow, markerY = -1f;
        int confirmed = -1;
        bool backRequested, skipRequested, clickConfirm;
        Vector2 lastMouse = new Vector2(-1, -1);
        Rect[] answerRects = new Rect[0];

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>For tests: end the questionnaire at once, without saving, and go on to the introduction.</summary>
        public void Skip() { if (Running) skipRequested = true; }

        /// <summary>For tests: answer the current question with the given index, as a confirm press would.</summary>
        public bool Answer(int index)
        {
            if (!AcceptingInput || index < 0 || index >= questions.questions[Index].answers.Length) return false;
            Selected = index; confirmed = index; return true;
        }

        /// <summary>For tests: go back one question (or to the title from the first), as Escape would.</summary>
        public bool Back() { if (!AcceptingInput) return false; backRequested = true; return true; }

        /// <summary>Runs the whole questionnaire. done(true) when the player backed out to the title.</summary>
        public IEnumerator Run(Action<bool> done)
        {
            Running = true; skipRequested = false; backRequested = false; confirmed = -1;
            int n = QuestionCount;
            picks = new int[n];
            for (int i = 0; i < n; i++) picks[i] = -1;
            Index = 0; Selected = 0; qAlpha = 0f; closingAlpha = 0f; hintAlpha = 0f; markerY = -1f;
            if (sound) sound.SetMood(VanthAudio.Mood.Questions);

            phase = Phase.Opening;
            while (Veil < 1f && !skipRequested) { Veil = Mathf.MoveTowards(Veil, 1f, Time.unscaledDeltaTime / veilIn); yield return null; }
            Veil = 1f;
            yield return Wait(0.6f);

            bool cancelled = false;
            while (Index < n && !skipRequested)
            {
                // Present.
                phase = Phase.Asking;
                confirmed = -1; backRequested = false; chosenGlow = 0f;
                if (picks[Index] >= 0) Selected = picks[Index]; else Selected = 0;
                markerY = -1f;
                while (confirmed < 0 && !backRequested && !skipRequested)
                {
                    qAlpha = Mathf.MoveTowards(qAlpha, 1f, Time.unscaledDeltaTime / questionIn);
                    hintAlpha = Mathf.MoveTowards(hintAlpha, Index == 0 ? 1f : 0.55f, Time.unscaledDeltaTime / 1.5f);
                    yield return null;
                }
                if (skipRequested) break;

                if (backRequested)
                {
                    if (sound) sound.Tick();
                    phase = Phase.Leaving;
                    yield return FadeQuestion(questionOut * 0.7f);
                    if (Index == 0) { cancelled = true; break; }
                    Index--;
                    continue;
                }

                // Chosen: the answer holds a moment, then everything falls away.
                picks[Index] = confirmed;
                if (sound) sound.Select();
                phase = Phase.Leaving;
                for (float t = 0f; t < 0.45f && !skipRequested; t += Time.unscaledDeltaTime) { chosenGlow = t / 0.45f; yield return null; }
                yield return FadeQuestion(questionOut);
                yield return Wait(between);
                Index++;
            }

            if (cancelled)
            {
                phase = Phase.Fading;
                if (sound) sound.SetMood(VanthAudio.Mood.Menu);
                while (Veil > 0f) { Veil = Mathf.MoveTowards(Veil, 0f, Time.unscaledDeltaTime / (veilOut * 0.6f)); yield return null; }
                Finish();
                done?.Invoke(true);
                yield break;
            }

            if (!skipRequested)
            {
                VanthProfile.Save(questions, picks);
                // One closing line, then the dark gives way to the introduction.
                phase = Phase.Closing;
                for (float t = 0f; t < 1.4f && !skipRequested; t += Time.unscaledDeltaTime) { closingAlpha = t / 1.4f; yield return null; }
                closingAlpha = 1f;
                yield return Wait(closingHold);
                for (float t = 0f; t < 1.2f && !skipRequested; t += Time.unscaledDeltaTime) { closingAlpha = 1f - t / 1.2f; yield return null; }
            }
            closingAlpha = 0f; qAlpha = 0f;
            phase = Phase.Fading;
            Running = false;
            done?.Invoke(false);
            // The veil lifts while the introduction begins underneath it.
            StartCoroutine(LiftVeil());
        }

        IEnumerator LiftVeil()
        {
            while (Veil > 0f && phase == Phase.Fading) { Veil = Mathf.MoveTowards(Veil, 0f, Time.unscaledDeltaTime / veilOut); yield return null; }
            if (phase == Phase.Fading) Finish();
        }

        void Finish()
        {
            Running = false; Veil = 0f; phase = Phase.Idle; qAlpha = 0f; hintAlpha = 0f;
        }

        IEnumerator FadeQuestion(float seconds)
        {
            while (qAlpha > 0f && !skipRequested) { qAlpha = Mathf.MoveTowards(qAlpha, 0f, Time.unscaledDeltaTime / seconds); hintAlpha = Mathf.Min(hintAlpha, qAlpha); yield return null; }
            qAlpha = 0f;
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !skipRequested; t += Time.unscaledDeltaTime) yield return null;
        }

        void Update()
        {
            if (!AcceptingInput || confirmed >= 0 || backRequested) { clickConfirm = false; return; }
            int count = questions.questions[Index].answers.Length;
            int prev = Selected;
            if (VanthInput.Pressed(VanthInput.Dir.Down)) Selected = (Selected + 1) % count;
            if (VanthInput.Pressed(VanthInput.Dir.Up)) Selected = (Selected - 1 + count) % count;
            if (Selected != prev && sound) sound.Tick();
            if (VanthInput.Confirm() || clickConfirm) confirmed = Selected;
            else if (VanthInput.Back(true)) backRequested = true;
            clickConfirm = false;
        }

        // ------------------------------------------------------------------ drawing
        GUIStyle sQuestion, sAnswer, sSmall;
        float styledScale; Language styledLang = (Language)(-1);
        static Texture2D vignette;

        void Styles(float s)
        {
            if (sQuestion != null && Mathf.Approximately(s, styledScale) && styledLang == Loc.Current) return;
            styledScale = s; styledLang = Loc.Current;
            bool ka = Loc.IsGeorgian;
            sQuestion = new GUIStyle(GUI.skin.label)
            {
                font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 31 : 35) * s),
                alignment = TextAnchor.LowerCenter, wordWrap = true, padding = new RectOffset(), fontStyle = ka ? FontStyle.Normal : FontStyle.Italic
            };
            sAnswer = new GUIStyle(GUI.skin.label)
            {
                font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 22 : 24) * s),
                alignment = TextAnchor.MiddleLeft, wordWrap = true, padding = new RectOffset()
            };
            sSmall = new GUIStyle(GUI.skin.label)
            {
                font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s),
                alignment = TextAnchor.MiddleCenter, padding = new RectOffset()
            };
        }

        static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int N = 64;
            vignette = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float u = i / (N - 1f) * 2f - 1f, v = j / (N - 1f) * 2f - 1f;
                    float r = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v) / 1.42f);
                    vignette.SetPixel(i, j, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, r) * 0.85f));
                }
            vignette.Apply();
            return vignette;
        }

        static void Label(Rect r, string text, GUIStyle st, Color c)
        {
            var old = GUI.color; GUI.color = c; GUI.Label(r, text, st); GUI.color = old;
        }

        void OnGUI()
        {
            if (Veil <= 0.001f && !Running) return;
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            Styles(s);
            GUI.depth = -40; // behind GameFlow's black fade and introduction text, in front of the world and HUD
            bool ka = Loc.IsGeorgian;

            var old = GUI.color;
            GUI.color = new Color(veilColor.r, veilColor.g, veilColor.b, Veil);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, Veil);
            GUI.DrawTexture(new Rect(0, 0, w, h), Vignette());
            GUI.color = old;

            if (questions == null || !questions.IsUsable) return;
            var e = Event.current;

            if (Index < QuestionCount && qAlpha > 0.001f)
            {
                var q = questions.questions[Index];
                float a = Mathf.SmoothStep(0f, 1f, qAlpha);
                float colW = Mathf.Min(w * 0.62f, 1100f * s), x = (w - colW) * 0.5f;

                // The question, settling down a few pixels as it appears.
                float drift = (1f - a) * 10f * s;
                Label(new Rect(x, h * 0.18f + drift, colW, h * 0.25f), q.Text(ka), sQuestion, new Color(pale.r, pale.g, pale.b, a * 0.96f));

                // The answers, each arriving a little after the last.
                int count = q.answers.Length;
                if (answerRects.Length != count) answerRects = new Rect[count];
                float ansW = Mathf.Min(w * 0.46f, 820f * s), ax = (w - ansW) * 0.5f + 20f * s;
                float y = h * 0.5f, line = 64f * s;
                for (int i = 0; i < count; i++)
                {
                    var r = new Rect(ax, y + i * line, ansW, line * 0.9f);
                    answerRects[i] = r;
                    float ai = Mathf.Clamp01((qAlpha * 1.7f - 0.35f - i * 0.2f) / 0.6f);
                    if (phase == Phase.Leaving) ai = a;
                    bool sel = i == Selected;
                    float lum = sel ? 1f : 0.42f;
                    if (phase == Phase.Leaving && confirmed >= 0 && !sel) lum *= 1f - chosenGlow * 0.7f;
                    var c = sel && confirmed == i ? Color.Lerp(pale, amber, 0.35f * chosenGlow) : pale;
                    Label(r, q.answers[i] != null ? q.answers[i].Text(ka) : "", sAnswer, new Color(c.r, c.g, c.b, ai * lum));
                }

                // A thin amber mark beside the selected answer, gliding between them.
                if (Selected < count)
                {
                    float target = answerRects[Selected].center.y;
                    markerY = markerY < 0f ? target : Mathf.Lerp(markerY, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 16f));
                    var mc = GUI.color;
                    GUI.color = new Color(amber.r, amber.g, amber.b, a * (0.75f + 0.25f * chosenGlow));
                    GUI.DrawTexture(new Rect(ax - 26f * s, markerY - 1f * s, 14f * s, Mathf.Max(1f, 2f * s)), Texture2D.whiteTexture);
                    GUI.color = mc;
                }

                // Where we are: a row of short marks, the current one warm.
                float dotW = 14f * s, gap = 10f * s, total = QuestionCount * dotW + (QuestionCount - 1) * gap;
                for (int i = 0; i < QuestionCount; i++)
                {
                    var mc = GUI.color;
                    GUI.color = i == Index ? new Color(amber.r, amber.g, amber.b, 0.7f * a) : new Color(pale.r, pale.g, pale.b, (i < Index ? 0.3f : 0.12f) * a);
                    GUI.DrawTexture(new Rect((w - total) * 0.5f + i * (dotW + gap), h * 0.85f, dotW, Mathf.Max(1f, 1.5f * s)), Texture2D.whiteTexture);
                    GUI.color = mc;
                }
                Label(new Rect(0, h * 0.89f, w, 24f * s), Loc.T("q.hint"), sSmall, new Color(pale.r, pale.g, pale.b, 0.3f * hintAlpha));

                // Mouse: hover selects (only when the mouse actually moves), click answers.
                if (AcceptingInput && confirmed < 0)
                {
                    bool moved = (e.mousePosition - lastMouse).sqrMagnitude > 1f;
                    for (int i = 0; i < count; i++)
                    {
                        if (!answerRects[i].Contains(e.mousePosition)) continue;
                        if (moved && Selected != i) { Selected = i; if (sound) sound.Tick(); }
                        if (e.type == EventType.MouseDown && e.button == 0) { Selected = i; clickConfirm = true; e.Use(); }
                    }
                }
                lastMouse = e.mousePosition;
            }

            if (closingAlpha > 0.001f)
            {
                float a = Mathf.SmoothStep(0f, 1f, closingAlpha);
                Label(new Rect(w * 0.15f, h * 0.36f, w * 0.7f, h * 0.12f), questions.Closing(ka), sQuestion, new Color(pale.r, pale.g, pale.b, a * 0.9f));
            }
        }
    }
}
