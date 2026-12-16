using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Relay;

namespace Vanth.Flow
{
    /// <summary>
    /// The frame around play: title menu → introduction → play, plus the pause menu.
    /// The menu is drawn over the living world: a slow camera drifts at the Threshold, looking out past the
    /// first amber beacon toward the distant citadel. Starting a new passage plays the introduction, during
    /// which the camera glides down into the soul's own eyes and the amber light ignites.
    /// Settings (mouse sensitivity, language) are saved in PlayerPrefs through Loc.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public class GameFlow : MonoBehaviour
    {
        public enum State { Menu, Intro, Playing, Paused, Leaving, Questions }
        public enum Page { Main, Settings, Language }

        [Header("Scene references")]
        public PlayerMovement player;
        public PlayerInputReader input;
        public PlayerCameraController cameraController;
        public Camera playerCamera;
        public RelayRun relay;
        public VanthAudio sound;
        public AmberHeld amber;
        [Tooltip("Optional: the opening questionnaire, asked before the first passage.")]
        public Questionnaire questionnaire;

        [Header("Stage scenes (the Citadel)")]
        [Tooltip("Skip the title and introduction: play starts as soon as the scene loads (stage scenes such as the Citadel).")]
        public bool startPlaying;
        [Tooltip("Scene to load for 'Return to title' (empty = reload this scene, which holds the title).")]
        public string titleScene = "";

        [Header("Menu shot (world space)")]
        public Vector3 menuPosition = new Vector3(-26f, 306.5f, 44f);
        public Vector3 menuLookAt = new Vector3(-669f, 362f, 810f);
        public float menuFov = 56f;

        [Header("Look")]
        public Color amberColor = new Color(1f, 0.6f, 0.26f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);

        public static GameFlow Instance { get; private set; }
        /// <summary>Set before reloading the scene to skip the menu (e.g. "walk it again" after the ending).</summary>
        public static bool QuickStartNextLoad;
        /// <summary>Tests set this so Exit does not stop play mode.</summary>
        public static bool SuppressQuit;
        public static int QuitRequests;

        public State Current { get; private set; } = State.Menu;
        public Page CurrentPage { get; private set; } = Page.Main;
        public bool HideHud => Current != State.Playing;
        public int Selected => selected;
        public float IntroProgress { get; private set; }

        Camera menuCamera;
        float fade = 1f;          // black overlay
        float stateTime;          // time in the current state (unscaled)
        float pageAlpha = 1f;     // page cross-fade
        int selected;
        float markerY = -1f;      // smoothed y of the amber marker
        float skipHold;
        bool draggingSlider;
        int introLinesShown;
        float[] introLineAlpha = new float[6];
        float introTextAlpha = 1f, introVeil;
        Texture2D leftShade, vignetteTex;

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            if (relay != null) relay.enabled = false;           // play starts after the menu/intro
            if (input != null) input.enabled = false;
            if (cameraController != null) cameraController.enabled = false;

            // The menu camera is a twin of the player camera (same post-processing, fog, far plane).
            var go = new GameObject("MenuCamera");
            menuCamera = go.AddComponent<Camera>();
            menuCamera.CopyFrom(playerCamera);
            var src = playerCamera.GetUniversalAdditionalCameraData();
            var dst = menuCamera.GetUniversalAdditionalCameraData();
            dst.renderPostProcessing = src.renderPostProcessing;
            dst.antialiasing = src.antialiasing;
            dst.renderShadows = src.renderShadows;
            menuCamera.fieldOfView = menuFov;
            playerCamera.enabled = false;
            PlaceMenuCamera(0f);

            ApplySensitivity(Loc.Sensitivity);
            Loc.SensitivityChanged += ApplySensitivity;
            leftShade = Gradient(256, x => Mathf.Pow(1f - Mathf.Clamp01(x / 0.62f), 1.6f) * 0.86f, true);
            vignetteTex = Gradient(128, y => Mathf.Pow(Mathf.Abs(y * 2f - 1f), 3f) * 0.55f, false);

            if (amber != null) amber.reveal = 0f;
        }

        void Start()
        {
            // Until play begins, the world shows its resting state: the first beacon burning, the second calling.
            if (relay != null && relay.vessels != null)
                for (int i = 0; i < relay.vessels.Length; i++)
                    if (relay.vessels[i] != null) relay.vessels[i].SetState(i == 0 ? Vessel.State.Lit : i == 1 ? Vessel.State.Target : Vessel.State.Dormant);
            if (QuickStartNextLoad || startPlaying)
            {
                QuickStartNextLoad = false;
                EnterPlay(0);
                fade = 1f;
            }
            else
            {
                SetState(State.Menu);
                if (sound) sound.SetMood(VanthAudio.Mood.Menu);
                ShowCursor(true);
            }
        }

        void OnDestroy()
        {
            Loc.SensitivityChanged -= ApplySensitivity;
            if (Instance == this) Instance = null;
            if (leftShade) Destroy(leftShade);
            if (vignetteTex) Destroy(vignetteTex);
        }

        void ApplySensitivity(float v) { if (cameraController != null) cameraController.sensitivity = v; }

        void SetState(State s)
        {
            Current = s;
            var dbg = player != null ? player.GetComponent<Parkour.DebugTools.MovementDebugHUD>() : null;
            if (dbg != null) dbg.showCrosshair = s == State.Playing;
            stateTime = 0f;
            CapturingRunKey = false;
            CurrentPage = Page.Main;
            selected = 0;
            markerY = -1f;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            stateTime += dt;
            pageAlpha = Mathf.MoveTowards(pageAlpha, 1f, dt / 0.35f);

            switch (Current)
            {
                case State.Menu:
                    fade = Mathf.MoveTowards(fade, 0f, dt / 2.5f);
                    PlaceMenuCamera(Time.unscaledTime);
                    MenuKeys();
                    break;
                case State.Intro:
                    UpdateIntroSkip(dt);
                    break;
                case State.Questions:
                    fade = Mathf.MoveTowards(fade, 0f, dt / 1.2f);
                    PlaceMenuCamera(Time.unscaledTime); // the title shot keeps breathing behind the veil
                    break;
                case State.Playing:
                    fade = Mathf.MoveTowards(fade, 0f, dt / 1.2f);
                    if (VanthInput.Back(false)) Pause();
                    break;
                case State.Paused:
                    MenuKeys();
                    break;
            }
        }

        void PlaceMenuCamera(float t)
        {
            // A slow, breathing drift: never still, never moving enough to notice.
            Vector3 p = menuPosition + new Vector3(Mathf.Sin(t * 0.05f) * 1.6f, Mathf.Sin(t * 0.071f) * 0.5f, Mathf.Sin(t * 0.037f) * 0.9f);
            Vector3 look = menuLookAt + new Vector3(Mathf.Sin(t * 0.031f) * 14f, Mathf.Sin(t * 0.043f) * 6f, 0f);
            menuCamera.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p));
        }

        // ------------------------------------------------------------------ menu model
        struct Item { public string key; public Action act; }

        List<Item> Items()
        {
            var list = new List<Item>();
            if (CurrentPage == Page.Main)
            {
                if (Current == State.Paused)
                {
                    list.Add(new Item { key = "menu.resume", act = Resume });
                    list.Add(new Item { key = "menu.settings", act = () => GoPage(Page.Settings) });
                    list.Add(new Item { key = "menu.language", act = () => GoPage(Page.Language) });
                    list.Add(new Item { key = "menu.totitle", act = LeaveToTitle });
                }
                else
                {
                    if (RelayRun.SavedLeg > 0 || Vanth.Citadel.CitadelSave.HasProgress)
                    {
                        list.Add(new Item { key = "menu.continue", act = ContinueJourney });
                        list.Add(new Item { key = "menu.anew", act = BeginJourney });
                    }
                    else list.Add(new Item { key = "menu.start", act = BeginJourney });
                    list.Add(new Item { key = "menu.settings", act = () => GoPage(Page.Settings) });
                    list.Add(new Item { key = "menu.language", act = () => GoPage(Page.Language) });
                    list.Add(new Item { key = "menu.exit", act = Quit });
                }
            }
            else if (CurrentPage == Page.Settings)
            {
                list.Add(new Item { key = "settings.sensitivity", act = null });
                list.Add(new Item { key = "settings.runkey", act = BeginRunKeyCapture });
                list.Add(new Item { key = "settings.runmode", act = () => PlayerInputReader.SetRunMode(PlayerInputReader.CurrentRunMode == PlayerInputReader.RunMode.Hold ? PlayerInputReader.RunMode.Toggle : PlayerInputReader.RunMode.Hold) });
                list.Add(new Item { key = "settings.doubletap", act = () => PlayerInputReader.SetDoubleTapRun(!PlayerInputReader.DoubleTapRun) });
                list.Add(new Item { key = "settings.language", act = () => Loc.SetLanguage(Loc.IsGeorgian ? Language.English : Language.Georgian) });
                list.Add(new Item { key = "menu.back", act = () => GoPage(Page.Main) });
            }
            else
            {
                list.Add(new Item { key = "lang.en", act = () => Loc.SetLanguage(Language.English) });
                list.Add(new Item { key = "lang.ka", act = () => Loc.SetLanguage(Language.Georgian) });
                list.Add(new Item { key = "menu.back", act = () => GoPage(Page.Main) });
            }
            return list;
        }

        /// <summary>Keys of the items on the current page (for tests).</summary>
        public string[] VisibleItems() { var it = Items(); var k = new string[it.Count]; for (int i = 0; i < k.Length; i++) k[i] = it[i].key; return k; }

        /// <summary>Activate an item by key, as a click would (for tests).</summary>
        public bool Choose(string key)
        {
            var it = Items();
            for (int i = 0; i < it.Count; i++)
                if (it[i].key == key) { selected = i; Activate(it[i]); return true; }
            return false;
        }

        void Activate(Item item)
        {
            if (item.act == null) return;
            if (sound) sound.Select();
            item.act();
        }

        void GoPage(Page p)
        {
            CapturingRunKey = false;
            CurrentPage = p;
            selected = p == Page.Language ? (Loc.IsGeorgian ? 1 : 0) : 0;
            pageAlpha = 0f;
            markerY = -1f;
        }

        // ------------------------------------------------------------------ run key capture (Settings)
        /// <summary>True while the Settings page waits for the key to bind run to.</summary>
        public bool CapturingRunKey { get; private set; }
        int captureFrame;
        float keyTakenUntil;

        void BeginRunKeyCapture() { CapturingRunKey = true; captureFrame = Time.frameCount; keyTakenUntil = 0f; }

        /// <summary>Waits for one key: binds it (keys already used in play are refused), Escape cancels.</summary>
        void RunKeyCapture()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null || Time.frameCount == captureFrame) return;   // not the key press that opened the capture
            if (kb.escapeKey.wasPressedThisFrame) { CapturingRunKey = false; return; }
            foreach (var k in kb.allKeys)
            {
                if (k == null || !k.wasPressedThisFrame) continue;
                if (PlayerInputReader.SetRunKey(k.keyCode)) { CapturingRunKey = false; if (sound) sound.Select(); }
                else { keyTakenUntil = Time.unscaledTime + 1.6f; if (sound) sound.Tick(); }
                return;
            }
#else
            CapturingRunKey = false;
#endif
        }

        /// <summary>How the run key reads in the menu.</summary>
        static string RunKeyName()
        {
#if ENABLE_INPUT_SYSTEM
            var k = PlayerInputReader.RunKey;
            if (k == Key.None) return Loc.T("settings.nokey");
            var kb = Keyboard.current;
            if (kb != null && (int)k - 1 < kb.allKeys.Count) { var c = kb[k]; if (c != null && !string.IsNullOrEmpty(c.displayName)) return c.displayName; }
            return k.ToString();
#else
            return "Left Alt";
#endif
        }

        void MenuKeys()
        {
            if (Current == State.Menu && stateTime < 1.2f) return; // let the title arrive first
            if (CapturingRunKey) { RunKeyCapture(); return; }      // the next key binds run (Escape cancels)
            var items = Items();
            int prev = selected;
            if (Pressed(KeyKind.Down)) selected = (selected + 1) % items.Count;
            if (Pressed(KeyKind.Up)) selected = (selected - 1 + items.Count) % items.Count;
            if (selected != prev && sound) sound.Tick();
            string selKey = items[selected].key;

            if (CurrentPage == Page.Settings && selKey == "settings.sensitivity")
            {
                float step = 0f;
                if (Pressed(KeyKind.Left)) step = -0.1f;
                if (Pressed(KeyKind.Right)) step = 0.1f;
                if (step != 0f) { Loc.SetSensitivity(Mathf.Round((Loc.Sensitivity + step) * 10f) / 10f); if (sound) sound.Tick(); }
            }
            // Two-way rows flip with left / right as well as confirm.
            if (CurrentPage == Page.Settings && (selKey == "settings.language" || selKey == "settings.runmode" || selKey == "settings.doubletap")
                && (Pressed(KeyKind.Left) || Pressed(KeyKind.Right)))
                Activate(items[selected]);

            if (Pressed(KeyKind.Confirm)) Activate(items[selected]);
            if (VanthInput.Back(true))
            {
                if (CurrentPage != Page.Main) GoPage(Page.Main);
                else if (Current == State.Paused) Resume();
            }
        }

        // ------------------------------------------------------------------ transitions
        public void BeginJourney()
        {
            if (Current != State.Menu) return;
            PlayerPrefs.DeleteKey(RelayRun.ProgressKey);
            Vanth.Citadel.CitadelSave.Clear(); // a new passage starts outside again
            PlayerPrefs.Save();
            if (questionnaire != null && questionnaire.ShouldAsk) StartCoroutine(QuestionsThenIntro());
            else StartCoroutine(IntroSequence());
        }

        /// The questionnaire first (in the dark, over the title), then the introduction as usual.
        /// Backing out of the first question returns to the title.
        IEnumerator QuestionsThenIntro()
        {
            SetState(State.Questions);
            bool backToTitle = false;
            yield return questionnaire.Run(cancelled => backToTitle = cancelled);
            if (backToTitle)
            {
                SetState(State.Menu);
                stateTime = 2f; // the title is already there: no second arrival
                if (sound) sound.SetMood(VanthAudio.Mood.Menu);
                yield break;
            }
            yield return IntroSequence();
        }

        public void ContinueJourney()
        {
            if (Current != State.Menu) return;
            // Inside the Citadel already: continue there (its own scene keeps its own checkpoint and puzzles).
            if (Vanth.Citadel.CitadelSave.HasProgress) { TravelTo(Vanth.Threshold.ThresholdSave.ContinueScene); return; }
            StartCoroutine(ContinueSequence(RelayRun.SavedLeg));
        }

        /// <summary>Fade to black and load another scene (the Citadel gate, stage exits).</summary>
        public void TravelTo(string scene)
        {
            if (Current == State.Leaving) return;
            Time.timeScale = 1f;
            StartCoroutine(Travel(scene));
        }

        IEnumerator Travel(string scene)
        {
            SetState(State.Leaving);
            if (input != null) input.enabled = false;
            if (sound) sound.SetMood(VanthAudio.Mood.Intro);
            for (float t = fade; t < 1f; t += Time.unscaledDeltaTime / 1.6f) { fade = t; yield return null; }
            fade = 1f;
            SceneManager.LoadScene(scene);
        }

        IEnumerator ContinueSequence(int leg)
        {
            SetState(State.Leaving);
            if (sound) sound.SetMood(VanthAudio.Mood.Intro);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.1f) { fade = t; yield return null; }
            fade = 1f;
            EnterPlay(leg);
        }

        void EnterPlay(int leg)
        {
            if (relay != null) { relay.startLeg = leg; relay.enabled = true; }
            menuCamera.enabled = false;
            playerCamera.enabled = true;
            cameraController.enabled = true;
            input.enabled = true;
            if (amber != null) amber.reveal = 1f;
            ApplySensitivity(Loc.Sensitivity);
            ShowCursor(false);
            if (sound) sound.SetMood(VanthAudio.Mood.Play);
            SetState(State.Playing);
        }

        public void Pause()
        {
            if (Current != State.Playing) return;
            SetState(State.Paused);
            Time.timeScale = 0f;
            input.enabled = false;
            cameraController.enabled = false;
            ShowCursor(true);
            if (sound) sound.SetMood(VanthAudio.Mood.Pause);
        }

        public void Resume()
        {
            if (Current != State.Paused) return;
            Time.timeScale = 1f;
            input.enabled = true;
            cameraController.enabled = true;
            ShowCursor(false);
            if (sound) sound.SetMood(VanthAudio.Mood.Play);
            SetState(State.Playing);
            fade = 0f;
        }

        void LeaveToTitle()
        {
            Time.timeScale = 1f;
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            SetState(State.Leaving);
            if (sound) sound.SetMood(VanthAudio.Mood.Menu);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f) { fade = t; yield return null; }
            if (!string.IsNullOrEmpty(titleScene)) SceneManager.LoadScene(titleScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        void Quit()
        {
            QuitRequests++;
            if (SuppressQuit) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void ShowCursor(bool show)
        {
            Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = show;
        }

        // ------------------------------------------------------------------ introduction
        public const int IntroLines = 6;
        static float LineHold(string s) => 1.6f + s.Length * 0.052f; // enough time to read, in either language

        IEnumerator IntroSequence()
        {
            SetState(State.Intro);
            if (sound) sound.SetMood(VanthAudio.Mood.Intro);
            introLinesShown = 0;
            for (int i = 0; i < introLineAlpha.Length; i++) introLineAlpha[i] = 0f;
            introTextAlpha = 1f;
            skipHold = 0f;

            // Where the soul will stand: the player camera's pose at the spawn.
            Transform pc = playerCamera.transform;
            Vector3 fromPos = menuCamera.transform.position; Quaternion fromRot = menuCamera.transform.rotation;
            Vector3 toPos = pc.position; Quaternion toRot = pc.rotation;
            float fromFov = menuCamera.fieldOfView, toFov = playerCamera.fieldOfView;

            float total = 2.2f;
            for (int i = 0; i < IntroLines; i++) total += LineHold(Loc.T($"intro.{i}"));
            total += 3.5f;
            float glideStart = 1.5f, glide = total - glideStart;

            float t = 0f, nextLine = 2.2f;
            while (t < total && skipHold < 0.8f)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                IntroProgress = t / total;
                introVeil = Mathf.Clamp01(t / 1.5f) * Mathf.Clamp01((total - t) / 2f);

                if (introLinesShown < IntroLines && t >= nextLine)
                {
                    introLinesShown++;
                    nextLine += LineHold(Loc.T($"intro.{introLinesShown - 1}"));
                    if (introLinesShown == 4 && amber != null) StartCoroutine(Ignite()); // "You hold one amber light."
                }
                for (int i = 0; i < introLinesShown; i++) introLineAlpha[i] = Mathf.MoveTowards(introLineAlpha[i], 1f, dt / 1.6f);
                introTextAlpha = Mathf.Clamp01((total - 1.6f - t) / 1.4f);

                // The camera glides down from the overlook into the soul's eyes.
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - glideStart) / glide));
                Vector3 pos = Vector3.Lerp(fromPos, toPos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f;
                menuCamera.transform.SetPositionAndRotation(pos, Quaternion.Slerp(fromRot, toRot, k));
                menuCamera.fieldOfView = Mathf.Lerp(fromFov, toFov, k);
                yield return null;
            }

            if (t < total)
            {
                // Skipped: a short dip to black instead of the glide.
                for (float u = 0f; u < 1f; u += Time.unscaledDeltaTime / 0.6f) { fade = u; introTextAlpha = 1f - u; yield return null; }
                fade = 1f;
            }
            if (amber != null) amber.reveal = 1f;
            IntroProgress = 1f;
            EnterPlay(0);
        }

        IEnumerator Ignite()
        {
            for (float u = 0f; u < 1f; u += Time.unscaledDeltaTime / 3f)
            {
                amber.reveal = Mathf.SmoothStep(0f, 1f, u);
                yield return null;
            }
            amber.reveal = 1f;
        }

        void UpdateIntroSkip(float dt)
        {
            bool held = VanthInput.ConfirmHeld();
            skipHold = held && stateTime > 1f ? skipHold + dt : Mathf.MoveTowards(skipHold, 0f, dt * 2f);
        }

        /// <summary>For tests: skip the introduction as if SPACE were held.</summary>
        public void SkipIntro() { skipHold = 10f; }

        // ------------------------------------------------------------------ input helpers
        enum KeyKind { Up, Down, Left, Right, Confirm }

        /// Keyboard and gamepad (see VanthInput).
        static bool Pressed(KeyKind k)
        {
            switch (k)
            {
                case KeyKind.Up: return VanthInput.Pressed(VanthInput.Dir.Up);
                case KeyKind.Down: return VanthInput.Pressed(VanthInput.Dir.Down);
                case KeyKind.Left: return VanthInput.Pressed(VanthInput.Dir.Left);
                case KeyKind.Right: return VanthInput.Pressed(VanthInput.Dir.Right);
                case KeyKind.Confirm: return VanthInput.Confirm();
            }
            return false;
        }

        // ------------------------------------------------------------------ drawing
        GUIStyle sDisplay, sText, sSmall;
        float styledScale; Language styledLang = (Language)(-1);

        void Styles(float s)
        {
            if (sDisplay != null && Mathf.Approximately(s, styledScale) && styledLang == Loc.Current) return;
            styledScale = s; styledLang = Loc.Current;
            sDisplay = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), alignment = TextAnchor.MiddleLeft, padding = new RectOffset(), margin = new RectOffset(), clipping = TextClipping.Overflow, wordWrap = false };
            sText = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), alignment = TextAnchor.UpperCenter, wordWrap = true, padding = new RectOffset() };
            sSmall = new GUIStyle(sDisplay) { fontSize = Mathf.RoundToInt(13 * s) };
        }

        /// The display font for a specific language (the language list shows each name in its own script).
        static Font DisplayFontFor(Language l) => VanthType.Get(VanthType.Kind.Display, l == Language.Georgian);

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            Styles(s);
            GUI.depth = -50;

            if (Current == State.Menu || Current == State.Paused || (Current == State.Leaving && CurrentPage == Page.Main)
                || (Current == State.Questions && questionnaire != null && questionnaire.Veil < 1f))
                DrawMenu(w, h, s);
            if (Current == State.Intro) DrawIntro(w, h, s);

            if (fade > 0.001f)
            {
                var old = GUI.color;
                GUI.color = new Color(0, 0, 0, fade);
                GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        static float Ease(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f);

        void DrawMenu(float w, float h, float s)
        {
            bool paused = Current == State.Paused;
            bool ka = Loc.IsGeorgian;
            float appear = paused ? 1f : Ease((stateTime - 0.3f) / 1.6f);
            if (Current == State.Leaving) appear = 1f - fade;
            if (Current == State.Questions) appear = questionnaire != null ? 1f - questionnaire.Veil : 0f;

            // Shade the left of the frame for the text; keep the right open to the world.
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, paused ? 1f : appear);
            GUI.DrawTexture(new Rect(0, 0, w, h), leftShade);
            GUI.DrawTexture(new Rect(0, 0, w, h), vignetteTex);
            if (paused) { GUI.color = new Color(0, 0, 0, 0.35f); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); }
            GUI.color = old;

            float x0 = w * 0.085f;
            // ---- title: wide, quiet, architectural ----
            float ta = paused ? 1f : Ease((stateTime - 0.5f) / 2.2f);
            var title = new GUIStyle(sDisplay) { font = DisplayFontFor(Language.English), fontSize = Mathf.RoundToInt(96 * s) };
            float tY = h * 0.17f;
            DrawTracked(x0, tY, 120 * s, "VANTH", title, 0.42f * title.fontSize, new Color(pale.r, pale.g, pale.b, 0.94f * ta));
            float ruleW = 230 * s * ta;
            Rect(x0 + 3 * s, tY + 128 * s, ruleW, Mathf.Max(1f, 1.2f * s), new Color(amberColor.r, amberColor.g, amberColor.b, 0.85f * ta));
            var tag = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt((ka ? 18 : 20) * s), fontStyle = ka ? FontStyle.Normal : FontStyle.Italic, wordWrap = false };
            Label(new Rect(x0 + 3 * s, tY + 140 * s, w * 0.5f, 34 * s), Loc.T("tagline"), tag, new Color(amberColor.r, amberColor.g, amberColor.b, 0.8f * Ease((stateTime - 1.4f) / 1.8f + (paused ? 1 : 0))));

            // ---- items ----
            var items = Items();
            float rowH = 50 * s;
            float y0 = h * 0.47f;
            float pa = Ease(pageAlpha);
            float slide = (1f - pa) * 10f * s;

            if (CurrentPage != Page.Main)
            {
                var head = new GUIStyle(sDisplay) { fontSize = Mathf.RoundToInt(15 * s) };
                string ht = Loc.T(CurrentPage == Page.Settings ? "settings.title" : "language.title");
                DrawTracked(x0, y0 - 62 * s + slide, 30 * s, Up(ht), head, (ka ? 0.06f : 0.38f) * head.fontSize, new Color(amberColor.r, amberColor.g, amberColor.b, 0.75f * pa));
            }

            var item = new GUIStyle(sDisplay) { fontSize = Mathf.RoundToInt((ka ? 21 : 19) * s) };
            Event e = Event.current;
            bool interactive = (Current == State.Menu && stateTime > 1.2f) || Current == State.Paused;

            for (int i = 0; i < items.Count; i++)
            {
                float ia = paused ? 1f : Ease((stateTime - 1.2f - i * 0.12f) / 1.2f);
                float a = Mathf.Min(ia, pa) * (Current == State.Leaving ? 1f - fade : 1f);
                float y = y0 + i * rowH + slide;
                bool sel = i == selected;
                string key = items[i].key;

                var st = item;
                string text = Loc.T(key);
                if (CurrentPage == Page.Language && (key == "lang.en" || key == "lang.ka"))
                {
                    st = new GUIStyle(item) { font = DisplayFontFor(key == "lang.ka" ? Language.Georgian : Language.English), fontSize = Mathf.RoundToInt((key == "lang.ka" ? 21 : 19) * s) };
                    text = key == "lang.ka" ? Loc.T("lang.ka") : "ENGLISH";
                }
                else text = Up(text);
                bool georgianScript = key == "lang.ka" || (ka && key != "lang.en");
                float track = (georgianScript ? 0.05f : 0.3f) * st.fontSize;

                bool current = CurrentPage == Page.Language && ((key == "lang.en" && !ka) || (key == "lang.ka" && ka));
                float bright = sel ? 1f : current ? 0.75f : 0.42f;
                float dx = sel ? 8 * s : 0f;
                float labelW = DrawTracked(x0 + dx, y, rowH, text, st, track, new Color(pale.r, pale.g, pale.b, bright * a));

                // Settings rows carry their controls to the right.
                float cx = x0 + 380 * s;
                if (CurrentPage == Page.Settings && key == "settings.sensitivity")
                    DrawSlider(new Rect(cx, y, 300 * s, rowH), s, a, sel, e);
                if (CurrentPage == Page.Settings && key == "settings.language")
                {
                    var en = new GUIStyle(item) { font = DisplayFontFor(Language.English) };
                    var kaS = new GUIStyle(item) { font = DisplayFontFor(Language.Georgian), fontSize = Mathf.RoundToInt(21 * s) };
                    float wEn = DrawTracked(cx, y, rowH, "ENGLISH", en, 0.3f * en.fontSize, new Color(pale.r, pale.g, pale.b, (!ka ? 0.95f : 0.35f) * a));
                    DrawTracked(cx + wEn + 34 * s, y, rowH, Loc.T("lang.ka"), kaS, 0.05f * kaS.fontSize, new Color(pale.r, pale.g, pale.b, (ka ? 0.95f : 0.35f) * a));
                    if (interactive && e.type == EventType.MouseDown && e.button == 0)
                    {
                        if (new Rect(cx - 6 * s, y, wEn + 12 * s, rowH).Contains(e.mousePosition)) { selected = i; Loc.SetLanguage(Language.English); if (sound) sound.Select(); e.Use(); }
                        else if (new Rect(cx + wEn + 28 * s, y, 160 * s, rowH).Contains(e.mousePosition)) { selected = i; Loc.SetLanguage(Language.Georgian); if (sound) sound.Select(); e.Use(); }
                    }
                }
                if (CurrentPage == Page.Settings && key == "settings.runkey")
                {
                    var vs = new GUIStyle(item) { font = DisplayFontFor(Loc.Current) };
                    string v; float va = 0.95f;
                    if (CapturingRunKey && Time.unscaledTime < keyTakenUntil) v = Loc.T("settings.keytaken");
                    else if (CapturingRunKey) { v = Loc.T("settings.presskey"); va = 0.55f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)); }
                    else v = RunKeyName();
                    DrawTracked(cx, y, rowH, ka ? v : Up(v), vs, (ka ? 0.05f : 0.3f) * vs.fontSize, new Color(pale.r, pale.g, pale.b, va * a));
                }
                if (CurrentPage == Page.Settings && (key == "settings.runmode" || key == "settings.doubletap"))
                {
                    // Two choices side by side, the current one bright (like the language row); click either.
                    bool mode = key == "settings.runmode";
                    bool firstOn = mode ? PlayerInputReader.CurrentRunMode == PlayerInputReader.RunMode.Hold : PlayerInputReader.DoubleTapRun;
                    string o1 = Loc.T(mode ? "settings.hold" : "settings.on"), o2 = Loc.T(mode ? "settings.toggle" : "settings.off");
                    var vs = new GUIStyle(item) { font = DisplayFontFor(Loc.Current) };
                    float tr = (ka ? 0.05f : 0.3f) * vs.fontSize;
                    float w1 = DrawTracked(cx, y, rowH, ka ? o1 : Up(o1), vs, tr, new Color(pale.r, pale.g, pale.b, (firstOn ? 0.95f : 0.35f) * a));
                    float w2 = DrawTracked(cx + w1 + 34 * s, y, rowH, ka ? o2 : Up(o2), vs, tr, new Color(pale.r, pale.g, pale.b, (!firstOn ? 0.95f : 0.35f) * a));
                    if (interactive && e.type == EventType.MouseDown && e.button == 0)
                    {
                        bool pick1 = new Rect(cx - 6 * s, y, w1 + 12 * s, rowH).Contains(e.mousePosition);
                        bool pick2 = new Rect(cx + w1 + 28 * s, y, w2 + 12 * s, rowH).Contains(e.mousePosition);
                        if (pick1 || pick2)
                        {
                            selected = i;
                            if (mode) PlayerInputReader.SetRunMode(pick1 ? PlayerInputReader.RunMode.Hold : PlayerInputReader.RunMode.Toggle);
                            else PlayerInputReader.SetDoubleTapRun(pick1);
                            if (sound) sound.Select(); e.Use();
                        }
                    }
                }

                // Mouse: hover selects, click activates.
                var hit = new Rect(x0 - 36 * s, y, Mathf.Max(labelW, 200 * s) + 60 * s, rowH);
                if (interactive && a > 0.5f)
                {
                    if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.Repaint)
                        if (hit.Contains(e.mousePosition) && selected != i && !draggingSlider) { selected = i; if (sound) sound.Tick(); }
                    if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition) && items[i].act != null && !(CurrentPage == Page.Settings && key == "settings.language"))
                    { selected = i; Activate(items[i]); e.Use(); }
                }

                if (CurrentPage == Page.Main && Current == State.Menu && key == "menu.continue" && (RelayRun.SavedLeg > 0 || Vanth.Citadel.CitadelSave.HasProgress))
                {
                    var sub = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(14 * s), wordWrap = false, fontStyle = ka ? FontStyle.Normal : FontStyle.Italic };
                    string where = Vanth.Citadel.CitadelSave.HasProgress ? Loc.T("menu.continue.citadel") : Loc.F("menu.continue.at", RelayRun.VesselName(RelayRun.SavedLeg));
                    Label(new Rect(x0 + labelW + 30 * s + dx, y, 600 * s, rowH), where, sub, new Color(amberColor.r, amberColor.g, amberColor.b, 0.55f * a));
                }
            }

            // ---- the amber marker: the light moves between choices, like between beacons ----
            if (items.Count > 0)
            {
                float targetY = y0 + selected * rowH + slide + rowH * 0.5f;
                markerY = markerY < 0f ? targetY : Mathf.Lerp(markerY, targetY, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
                float ma = paused ? 1f : Ease((stateTime - 1.4f) / 1.2f);
                // the faint column the marker travels on
                Rect(x0 - 24 * s, y0 - 8 * s, Mathf.Max(1f, s), items.Count * rowH + 16 * s, new Color(1f, 1f, 1f, 0.1f * ma * pa));
                float m = 7 * s, glow = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.1f);
                Rect(x0 - 24 * s - m * 0.5f + 0.5f * s, markerY - m * 0.5f, m, m, new Color(amberColor.r, amberColor.g, amberColor.b, glow * ma));
                Rect(x0 - 24 * s - m * 1.5f + 0.5f * s, markerY - m * 1.5f, m * 3f, m * 3f, new Color(amberColor.r, amberColor.g, amberColor.b, 0.08f * glow * ma));
            }

            // ---- footer ----
            float fa = (paused ? 1f : Ease((stateTime - 2.4f) / 2f)) * 0.5f;
            Label(new Rect(x0, h - 56 * s, w * 0.6f, 24 * s), Loc.T("menu.credit"), sSmall, new Color(pale.r, pale.g, pale.b, fa * 0.8f));
            var right = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleRight };
            Label(new Rect(w * 0.5f, h - 56 * s, w * 0.5f - x0, 24 * s), Loc.T("menu.hint"), right, new Color(pale.r, pale.g, pale.b, fa));
        }

        void DrawSlider(Rect r, float s, float a, bool sel, Event e)
        {
            float v = Mathf.InverseLerp(Loc.MinSensitivity, Loc.MaxSensitivity, Loc.Sensitivity);
            float lineY = r.y + r.height * 0.5f;
            float barW = r.width - 70 * s;
            Rect(r.x, lineY, barW, Mathf.Max(1f, s), new Color(1, 1, 1, 0.22f * a));
            Rect(r.x, lineY - 0.5f * s, barW * v, Mathf.Max(1f, 2f * s), new Color(amberColor.r, amberColor.g, amberColor.b, (sel ? 0.95f : 0.6f) * a));
            float hs = 9 * s;
            Rect(r.x + barW * v - hs * 0.5f, lineY - hs * 0.5f + 0.5f * s, hs, hs, new Color(pale.r, pale.g, pale.b, (sel ? 1f : 0.6f) * a));
            var val = new GUIStyle(sDisplay) { fontSize = Mathf.RoundToInt(16 * s) };
            Label(new Rect(r.x + barW + 22 * s, r.y, 60 * s, r.height), Loc.Sensitivity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), val, new Color(pale.r, pale.g, pale.b, 0.8f * a));

            var hit = new Rect(r.x - 10 * s, r.y, barW + 20 * s, r.height);
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) { draggingSlider = true; selected = 0; }
            if (draggingSlider && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                float k = Mathf.Clamp01((e.mousePosition.x - r.x) / barW);
                Loc.SetSensitivity(Mathf.Round(Mathf.Lerp(Loc.MinSensitivity, Loc.MaxSensitivity, k) * 10f) / 10f, false);
                e.Use();
            }
            if (draggingSlider && e.rawType == EventType.MouseUp) { draggingSlider = false; Loc.SetSensitivity(Loc.Sensitivity, true); if (sound) sound.Tick(); }
        }

        void DrawIntro(float w, float h, float s)
        {
            bool ka = Loc.IsGeorgian;
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.58f * introVeil);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = old;

            var st = new GUIStyle(sText) { fontSize = Mathf.RoundToInt((ka ? 25 : 28) * s), fontStyle = FontStyle.Normal, alignment = TextAnchor.UpperCenter };
            float colW = Mathf.Min(w * 0.58f, 1100 * s);
            float x = (w - colW) * 0.5f;
            // Measure the whole paragraph so it stays centred as lines arrive.
            float[] hs = new float[IntroLines];
            float gap = 20 * s, total = 0f;
            for (int i = 0; i < IntroLines; i++) { hs[i] = st.CalcHeight(new GUIContent(Loc.T($"intro.{i}")), colW); total += hs[i] + (i > 0 ? gap : 0); }
            float y = (h - total) * 0.47f;
            for (int i = 0; i < IntroLines; i++)
            {
                float a = Ease(introLineAlpha[i]) * introTextAlpha;
                bool last = i == IntroLines - 1;
                Color c = last ? new Color(amberColor.r, amberColor.g, amberColor.b, a) : new Color(pale.r, pale.g, pale.b, 0.93f * a);
                float rise = (1f - Ease(introLineAlpha[i])) * 8f * s;
                if (a > 0.003f) Label(new Rect(x, y + rise, colW, hs[i] + 4 * s), Loc.T($"intro.{i}"), st, c);
                y += hs[i] + gap;
            }

            float ha = Mathf.Clamp01((stateTime - 3f) / 2f) * introTextAlpha * 0.5f;
            var hint = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter };
            Label(new Rect(0, h - 64 * s, w, 24 * s), Loc.T("intro.skip"), hint, new Color(pale.r, pale.g, pale.b, ha));
            if (skipHold > 0.01f)
                Rect(w * 0.5f - 60 * s, h - 40 * s, 120 * s * Mathf.Clamp01(skipHold / 0.8f), Mathf.Max(1f, 1.5f * s), new Color(amberColor.r, amberColor.g, amberColor.b, 0.8f));
        }

        // ------------------------------------------------------------------ primitives
        static string Up(string s) => Loc.IsGeorgian ? s : s.ToUpperInvariant(); // never upper-case Georgian

        static void Rect(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Label(Rect r, string text, GUIStyle st, Color c)
        {
            if (c.a <= 0.003f) return;
            var old = GUI.color; GUI.color = c;
            GUI.Label(r, text, st);
            GUI.color = old;
        }

        static float CharAdvance(char c, GUIStyle st)
        {
            var f = st.font;
            if (f != null)
            {
                f.RequestCharactersInTexture(c.ToString(), st.fontSize, st.fontStyle);
                if (f.GetCharacterInfo(c, out var ci, st.fontSize, st.fontStyle)) return ci.advance;
            }
            return st.CalcSize(new GUIContent(c.ToString())).x;
        }

        /// Draws letter-spaced text (IMGUI has no tracking). Returns the drawn width.
        static float DrawTracked(float x, float y, float h, string text, GUIStyle st, float track, Color c)
        {
            float start = x;
            var old = GUI.color; GUI.color = c;
            foreach (char ch in text)
            {
                float adv = CharAdvance(ch, st);
                if (c.a > 0.003f && !char.IsWhiteSpace(ch)) GUI.Label(new Rect(x, y, adv + 40f, h), ch.ToString(), st);
                x += adv + track;
            }
            GUI.color = old;
            return x - track - start;
        }

        static Texture2D Gradient(int n, Func<float, float> alpha, bool horizontal)
        {
            var t = new Texture2D(horizontal ? n : 1, horizontal ? 1 : n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < n; i++)
            {
                var c = new Color(0.02f, 0.022f, 0.026f, alpha(i / (float)(n - 1)));
                if (horizontal) t.SetPixel(i, 0, c); else t.SetPixel(0, i, c);
            }
            t.Apply();
            return t;
        }
    }
}
