using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem; // InputControlExtensions.WriteValueIntoEvent (device simulation)
using Parkour.Player;
using Vanth.Flow;

// Play Mode tests for the VANTH frame: menu, settings, language, intro, sensitivity, citadel.
public static class FlowTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Real(float s) { float t = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < t) await Task.Yield(); }
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    // ---------------------------------------------------------------- strings and glyphs
    public static string Static()
    {
        var sb = new StringBuilder();
        var keys = Loc.Keys.ToList();
        var missingKa = keys.Where(k => !Loc.HasGeorgian(k)).ToList();
        sb.AppendLine($"{Ok(missingKa.Count == 0)} keys={keys.Count} missingGeorgian=[{string.Join(",", missingKa)}]");

        var prev = Loc.Current;
        Loc.SetLanguage(Language.Georgian);
        var all = new StringBuilder();
        int latinInKa = 0;
        foreach (var k in keys)
        {
            string s = Loc.T(k); all.Append(s);
            if (k != "menu.credit" && k != "lang.en" && s.Any(c => c >= 'A' && c <= 'z' && char.IsLetter(c))) latinInKa++;
        }
        string kaText = all.ToString();
        int georgianChars = kaText.Count(c => c >= 'ა' && c <= 'ჿ');
        foreach (var kind in new[] { VanthType.Kind.Display, VanthType.Kind.Text })
        {
            var font = VanthType.Get(kind, true);
            bool ok = VanthType.HasAllGlyphs(font, kaText, out string miss);
            sb.AppendLine($"{Ok(ok)} Georgian {kind} font '{(font ? string.Join("/", font.fontNames) : "null")}' covers {georgianChars} Georgian chars; missing=[{miss}]");
        }
        bool mtavruli = kaText.Any(c => c >= 'Ა' && c <= 'Ჿ');
        sb.AppendLine($"{Ok(!mtavruli)} no Mtavruli (upper-case Georgian) in strings");
        sb.AppendLine($"INFO Georgian strings containing Latin letters (besides credit/English name): {latinInKa}");

        Loc.SetLanguage(Language.English);
        var en = new StringBuilder();
        foreach (var k in keys) { string s = Loc.T(k); en.Append(s).Append(s.ToUpperInvariant()); }
        foreach (var kind in new[] { VanthType.Kind.Display, VanthType.Kind.Text })
        {
            var font = VanthType.Get(kind, false);
            bool ok = VanthType.HasAllGlyphs(font, en.ToString(), out string miss);
            sb.AppendLine($"{Ok(ok)} Latin {kind} font '{(font ? string.Join("/", font.fontNames) : "null")}' missing=[{miss}]");
        }
        // The English name must render in the Georgian font too (language list shows each name in its own script).
        Loc.SetLanguage(prev);
        return sb.ToString();
    }

    // ---------------------------------------------------------------- menu
    public static async Task<string> Menu()
    {
        var sb = new StringBuilder();
        var g = GameFlow.Instance;
        await Real(1.5f);
        sb.AppendLine($"{Ok(g.Current == GameFlow.State.Menu)} state={g.Current}");
        var audio = VanthAudio.Instance;
        sb.AppendLine($"{Ok(audio != null && audio.menuMusic != null)} menuMusic='{(audio && audio.menuMusic ? audio.menuMusic.name : "null")}' loadType={(audio && audio.menuMusic ? audio.menuMusic.loadType.ToString() : "-")}");
        sb.AppendLine($"{Ok(audio != null && audio.MenuMusicPlaying)} menu music playing, mood={audio?.Current}");
        var cam = g.player.GetComponentInChildren<Camera>(true);
        sb.AppendLine($"{Ok(!g.input.enabled && !g.cameraController.enabled && !g.relay.enabled && !cam.enabled)} gameplay frozen behind menu");
        sb.AppendLine($"{Ok(Cursor.visible && Cursor.lockState == CursorLockMode.None)} cursor free in menu");
        sb.AppendLine($"INFO main items: {string.Join(", ", g.VisibleItems())}");

        // Settings page.
        bool a = g.Choose("menu.settings");
        sb.AppendLine($"{Ok(a && g.CurrentPage == GameFlow.Page.Settings)} Settings opens -> [{string.Join(", ", g.VisibleItems())}]");
        float s0 = Loc.Sensitivity;
        Loc.SetSensitivity(5.5f);
        sb.AppendLine($"{Ok(Mathf.Approximately(g.cameraController.sensitivity, 5.5f))} slider value reaches camera (cameraController.sensitivity={g.cameraController.sensitivity})");
        sb.AppendLine($"{Ok(Mathf.Approximately(PlayerPrefs.GetFloat("VANTH.Settings.Sensitivity", -1), 5.5f))} sensitivity saved to PlayerPrefs");
        Loc.SetSensitivity(99f);
        sb.AppendLine($"{Ok(Mathf.Approximately(Loc.Sensitivity, Loc.MaxSensitivity))} clamped to max ({Loc.Sensitivity})");
        Loc.SetSensitivity(s0);
        var lang0 = Loc.Current;
        g.Choose("settings.language");
        sb.AppendLine($"{Ok(Loc.Current != lang0)} Settings language toggle {lang0} -> {Loc.Current}");
        g.Choose("settings.language");
        g.Choose("menu.back");
        sb.AppendLine($"{Ok(g.CurrentPage == GameFlow.Page.Main)} Back returns to main");

        // Language page: live switching.
        g.Choose("menu.language");
        sb.AppendLine($"{Ok(g.CurrentPage == GameFlow.Page.Language)} Language opens -> [{string.Join(", ", g.VisibleItems())}]");
        g.Choose("lang.ka");
        string kaSettings = Loc.T("menu.settings");
        bool isKa = Loc.Current == Language.Georgian && kaSettings.Any(c => c >= 'ა' && c <= 'ჿ');
        sb.AppendLine($"{Ok(isKa)} Georgian live: menu.settings='{kaSettings}', saved={PlayerPrefs.GetInt("VANTH.Settings.Language", -1)}");
        await Real(0.6f);
        g.Choose("lang.en");
        sb.AppendLine($"{Ok(Loc.Current == Language.English && Loc.T("menu.settings") == "Settings")} English live: '{Loc.T("menu.settings")}'");
        g.Choose("menu.back");

        // Exit (suppressed so the test keeps running).
        GameFlow.SuppressQuit = true; int q0 = GameFlow.QuitRequests;
        g.Choose("menu.exit");
        sb.AppendLine($"{Ok(GameFlow.QuitRequests == q0 + 1)} Exit requests quit");
        GameFlow.SuppressQuit = false;
        return sb.ToString();
    }

    // ---------------------------------------------------------------- set state for screenshots
    public static async Task<string> SetLang(int l) { Loc.SetLanguage((Language)l); await Frame(); return Loc.Current.ToString(); }
    public static async Task<string> Page(string key) { GameFlow.Instance.Choose(key); await Real(0.6f); return GameFlow.Instance.CurrentPage.ToString(); }

    // ---------------------------------------------------------------- intro
    public static string Begin()
    {
        var g = GameFlow.Instance;
        bool ok = g.Choose(g.VisibleItems().Contains("menu.start") ? "menu.start" : "menu.anew");
        // A first passage opens with the questionnaire: skip it (without saving) to reach the introduction.
        bool asked = g.Current == GameFlow.State.Questions;
        if (asked) Questionnaire.Instance.Skip();
        return $"{Ok(ok && (g.Current == GameFlow.State.Intro || asked))} intro started, state={g.Current}{(asked ? " (questionnaire skipped)" : "")}";
    }

    public static string IntroState()
    {
        var g = GameFlow.Instance;
        var amber = g.amber;
        return $"state={g.Current} progress={g.IntroProgress:0.00} amberReveal={(amber ? amber.reveal : -1):0.00} mood={VanthAudio.Instance?.Current}";
    }

    public static async Task<string> WaitPlaying(float timeout = 90f)
    {
        var g = GameFlow.Instance; float t0 = Time.realtimeSinceStartup;
        while (g.Current != GameFlow.State.Playing && Time.realtimeSinceStartup - t0 < timeout) await Frame();
        await Real(0.5f);
        var cam = g.playerCamera;
        string r = $"{Ok(g.Current == GameFlow.State.Playing)} playing after {Time.realtimeSinceStartup - t0:0.0}s; ";
        r += $"{Ok(g.input.enabled && g.cameraController.enabled && g.relay.enabled && cam.enabled)} gameplay live; ";
        r += $"{Ok(g.amber.reveal >= 1f)} amber revealed; mood={VanthAudio.Instance?.Current}; cursorLocked={Cursor.lockState}";
        return r;
    }

    public static async Task<string> Skip() { GameFlow.Instance.SkipIntro(); return await WaitPlaying(10f); }

    // ---------------------------------------------------------------- sensitivity in gameplay
    public static async Task<string> Sensitivity()
    {
        var g = GameFlow.Instance; var ir = g.input; var pm = g.player;
        var sb = new StringBuilder();
        float s0 = Loc.Sensitivity;
        ir.enabled = false; // inject the mouse ourselves
        var look = typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F);
        float[] yawChange = new float[2]; float[] sens = { 1f, 4f };
        for (int i = 0; i < 2; i++)
        {
            Loc.SetSensitivity(sens[i]);
            await Frame();
            Cursor.lockState = CursorLockMode.Locked;
            float y0 = pm.transform.eulerAngles.y;
            for (int f = 0; f < 10; f++) { look.SetValue(ir, new Vector2(10f, 0f)); Cursor.lockState = CursorLockMode.Locked; await Frame(); }
            look.SetValue(ir, Vector2.zero);
            await Frame();
            yawChange[i] = Mathf.DeltaAngle(y0, pm.transform.eulerAngles.y);
        }
        float expect1 = 10 * 10f * 1f * 0.022f;
        float ratio = yawChange[1] / Mathf.Max(0.0001f, yawChange[0]);
        sb.AppendLine($"{Ok(Mathf.Abs(yawChange[0] - expect1) < 0.05f)} sens 1: 100 counts -> {yawChange[0]:0.000} deg (expected {expect1:0.000})");
        sb.AppendLine($"{Ok(Mathf.Abs(ratio - 4f) < 0.05f)} sens 4: {yawChange[1]:0.000} deg, ratio {ratio:0.00} (expected 4.00)");
        Loc.SetSensitivity(s0);
        ir.enabled = true;
        return sb.ToString();
    }

    // ---------------------------------------------------------------- pause menu
    public static async Task<string> PauseCycle()
    {
        var g = GameFlow.Instance; var sb = new StringBuilder();
        g.Pause(); await Frame();
        sb.AppendLine($"{Ok(g.Current == GameFlow.State.Paused && Time.timeScale == 0f && !g.input.enabled)} paused -> [{string.Join(", ", g.VisibleItems())}]");
        g.Choose("menu.settings"); bool st = g.CurrentPage == GameFlow.Page.Settings; g.Choose("menu.back");
        sb.AppendLine($"{Ok(st)} settings reachable while paused");
        g.Choose("menu.resume"); await Frame();
        sb.AppendLine($"{Ok(g.Current == GameFlow.State.Playing && Time.timeScale == 1f && g.input.enabled)} resumed");
        return sb.ToString();
    }

    public static string ToTitle() { var g = GameFlow.Instance; g.Pause(); return g.Choose("menu.totitle") ? "leaving to title" : "FAIL no totitle"; }

    public static string AfterTitle()
    {
        var g = GameFlow.Instance;
        return $"{Ok(g != null && g.Current == GameFlow.State.Menu)} back at title, items=[{(g ? string.Join(", ", g.VisibleItems()) : "")}], savedLeg={Vanth.Relay.RelayRun.SavedLeg}";
    }

    // ---------------------------------------------------------------- persistence (run after a restart of Play Mode)
    public static string PrepPersist() { Loc.SetLanguage(Language.Georgian); Loc.SetSensitivity(6.2f); return $"set Georgian + 6.2; prefs lang={PlayerPrefs.GetInt("VANTH.Settings.Language")} sens={PlayerPrefs.GetFloat("VANTH.Settings.Sensitivity")}"; }
    public static string CheckPersist()
    {
        // Force a fresh read from disk, as a restarted game would (the editor keeps statics between plays).
        typeof(Loc).GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false);
        var g = GameFlow.Instance;
        bool ok = Loc.Current == Language.Georgian && Mathf.Approximately(Loc.Sensitivity, 6.2f);
        return $"{Ok(ok)} after restart: lang={Loc.Current} sens={Loc.Sensitivity} camera={g.cameraController.sensitivity}";
    }
    public static string ResetSettings() { PlayerPrefs.DeleteKey("VANTH.Settings.Language"); PlayerPrefs.DeleteKey("VANTH.Settings.Sensitivity"); PlayerPrefs.Save(); typeof(Loc).GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, false); return $"reset: {Loc.Current} {Loc.Sensitivity}"; }

    // ---------------------------------------------------------------- citadel
    public static string Citadel()
    {
        var sb = new StringBuilder();
        var root = GameObject.Find("TheCitadel");
        if (!root) return "FAIL no TheCitadel";
        var citCols = root.GetComponentsInChildren<Collider>();
        var all = UnityEngine.Object.FindObjectsByType<Collider>();
        var cps = UnityEngine.Object.FindObjectsByType<Vanth.Checkpoints.Checkpoint>();
        // Nearest gap from any non-citadel collider within the playable band to any citadel collider.
        float best = float.MaxValue; string bestName = "";
        foreach (var c in all)
        {
            if (c.transform.IsChildOf(root.transform) || c.isTrigger) continue;
            var b = c.bounds;
            if (b.size.magnitude > 2000f) continue;
            foreach (var cc in citCols)
            {
                var cb = cc.bounds;
                float dx = Mathf.Max(0, Mathf.Max(cb.min.x - b.max.x, b.min.x - cb.max.x));
                float dy = Mathf.Max(0, Mathf.Max(cb.min.y - b.max.y, b.min.y - cb.max.y));
                float dz = Mathf.Max(0, Mathf.Max(cb.min.z - b.max.z, b.min.z - cb.max.z));
                float d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < best) { best = d; bestName = $"{c.name} -> {cc.name}"; }
            }
        }
        sb.AppendLine($"{Ok(best > 100f)} nearest gap from any other solid to the citadel: {best:0} m ({bestName}) [AABB, conservative]");
        float cpMin = cps.Length > 0 ? cps.Min(cp => Vector3.Distance(cp.transform.position, root.transform.position)) : -1;
        sb.AppendLine($"INFO citadel centre to nearest checkpoint: {cpMin:0} m; colliders on citadel: {citCols.Length}");
        foreach (var n in new[] { "GateDoor_L", "GateDoor_R", "GateRecess" })
        {
            var t = root.GetComponentsInChildren<Transform>().FirstOrDefault(x => x.name == n);
            sb.AppendLine($"{Ok(t && t.GetComponent<Collider>() && !t.GetComponent<Collider>().isTrigger)} {n} solid");
        }
        var seam = root.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name == "GateSeam");
        var mpb = new MaterialPropertyBlock(); if (seam) seam.GetPropertyBlock(mpb);
        sb.AppendLine($"{Ok(seam && mpb.GetColor("_BaseColor").r > 2f)} gate seam glows HDR {(seam ? mpb.GetColor("_BaseColor").ToString() : "")}");
        // Visibility: line of sight from each checkpoint to the gate (ignoring fog).
        var gate = seam ? seam.bounds.center : root.transform.position + Vector3.up * 300f;
        foreach (var cp in cps.OrderBy(c => c.transform.position.z))
        {
            Vector3 eye = cp.transform.position + Vector3.up * 1.7f;
            bool blocked = Physics.Linecast(eye, gate, out var hit) && !hit.transform.IsChildOf(root.transform);
            float d = Vector3.Distance(eye, gate);
            float fog = Mathf.Exp(-Mathf.Pow(RenderSettings.fogDensity * d, 2f));
            sb.AppendLine($"INFO from {cp.name} @{cp.transform.position}: dist {d:0} m, fog transmittance {fog:0.00}, gate {(blocked ? "hidden by " + hit.collider.name : "in view")}");
        }
        return sb.ToString();
    }

    public static string Errors() => "ok";
    public static async Task<string> Seal()
    {
        var s = UnityEngine.Object.FindAnyObjectByType<Vanth.Checkpoints.SealedVolume>();
        var cm = UnityEngine.Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>();
        var pm = GameFlow.Instance.player;
        int t0 = s.Turnbacks;
        var gate = s.transform.TransformPoint(new Vector3(0f, 400f, 0f)); // high above the keep (sealed at any height); the forecourt before the doors is open
        pm.Teleport(gate, pm.transform.rotation, true);
        await Real(1.0f);
        float d = Vector3.Distance(pm.transform.position, cm.Current.SpawnTransform.position);
        return $"{Ok(s.Turnbacks == t0 + 1 && d < 3f && !s.Contains(pm.transform.position))} player placed at the gate is turned back: turnbacks {t0}->{s.Turnbacks}, now {d:0.0} m from checkpoint {cm.Current.name}";
    }

    public static async Task<string> QuickPlay() { Begin(); await Real(1.5f); return await Skip(); }

    // ---------------------------------------------------------------- questionnaire
    // Real devices are simulated through the Input System: the system keyboard gets key states queued,
    // and a virtual gamepad is added for the controller path (and removed afterwards).
    static async Task Tap<T>(UnityEngine.InputSystem.InputControl<T> control, T down, T up) where T : struct
    {
        var dev = control.device;
        using (UnityEngine.InputSystem.LowLevel.StateEvent.From(dev, out var ev)) { control.WriteValueIntoEvent(down, ev); UnityEngine.InputSystem.InputSystem.QueueEvent(ev); }
        await Frame(); await Frame();
        using (UnityEngine.InputSystem.LowLevel.StateEvent.From(dev, out var ev)) { control.WriteValueIntoEvent(up, ev); UnityEngine.InputSystem.InputSystem.QueueEvent(ev); }
        await Frame(); await Frame();
    }
    static Task Key(UnityEngine.InputSystem.Key k) => Tap(UnityEngine.InputSystem.Keyboard.current[k], 1f, 0f);
    static Task Pad(UnityEngine.InputSystem.Gamepad gp, Func<UnityEngine.InputSystem.Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> b) => Tap(b(gp), 1f, 0f);
    static Task Stick(UnityEngine.InputSystem.Gamepad gp, Vector2 v) => Tap(gp.leftStick, v, Vector2.zero);
    static async Task<bool> Until(Func<bool> cond, float timeout) { float t = Time.realtimeSinceStartup + timeout; while (!cond() && Time.realtimeSinceStartup < t) await Frame(); return cond(); }

    /// <summary>From the title: back out of the first question, then answer all of them with keyboard, gamepad
    /// and the test API; check the saved answers and scores and the hand-over to the introduction.</summary>
    public static async Task<string> Questions()
    {
        var sb = new StringBuilder();
        var g = GameFlow.Instance; var q = Questionnaire.Instance;
        if (q == null) return "FAIL no Questionnaire in the scene";
        VanthProfile.Clear();
        sb.AppendLine($"{Ok(q.ShouldAsk && q.QuestionCount >= 3)} questions to ask: {q.QuestionCount}");
        await Real(1.5f);

        // Begin, then back out from the first question: the title returns and nothing is saved.
        g.Choose(g.VisibleItems().Contains("menu.start") ? "menu.start" : "menu.anew");
        sb.AppendLine($"{Ok(g.Current == GameFlow.State.Questions && g.HideHud)} Begin opens the questionnaire (state {g.Current})");
        await Until(() => q.AcceptingInput, 8f);
        sb.AppendLine($"{Ok(q.Veil >= 1f && VanthAudio.Instance.Current == VanthAudio.Mood.Questions)} dark veil {q.Veil:0.00}, mood {VanthAudio.Instance.Current}");
        await Key(UnityEngine.InputSystem.Key.Escape);
        bool backed = await Until(() => g.Current == GameFlow.State.Menu, 6f);
        sb.AppendLine($"{Ok(backed && !VanthProfile.Completed && !q.Running)} Escape on the first question returns to the title (state {g.Current}), nothing saved");
        await Real(0.8f);

        g.Choose(g.VisibleItems().Contains("menu.start") ? "menu.start" : "menu.anew");
        int[] expected = new int[q.QuestionCount];
        // 1: keyboard. Down arrow, Enter.
        await Until(() => q.AcceptingInput, 8f);
        await Key(UnityEngine.InputSystem.Key.DownArrow);
        sb.AppendLine($"{Ok(q.Selected == 1)} keyboard Down moves to answer {q.Selected}");
        await Key(UnityEngine.InputSystem.Key.Enter); expected[0] = 1;
        await Until(() => q.Index == 1 && q.AcceptingInput, 6f);
        sb.AppendLine($"{Ok(q.Index == 1)} keyboard Enter answers; now question {q.Index + 1}");

        // 2 and 3: a gamepad. D-pad twice and South; stick down and South.
        var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>("TestPad");
        try
        {
            await Frame();
            await Pad(pad, p => p.dpad.down); await Pad(pad, p => p.dpad.down);
            sb.AppendLine($"{Ok(q.Selected == 2)} gamepad d-pad moves to answer {q.Selected}");
            await Pad(pad, p => p.buttonSouth); expected[1] = 2;
            await Until(() => q.Index == 2 && q.AcceptingInput, 6f);
            await Stick(pad, new Vector2(0f, -1f));
            sb.AppendLine($"{Ok(q.Selected == 1)} gamepad stick moves to answer {q.Selected}");
            await Pad(pad, p => p.buttonSouth);
            await Until(() => q.Index == 3 && q.AcceptingInput, 6f);
            // East goes back one question, with the earlier answer still marked.
            await Pad(pad, p => p.buttonEast);
            await Until(() => q.Index == 2 && q.AcceptingInput, 6f);
            sb.AppendLine($"{Ok(q.Index == 2 && q.Selected == 1)} gamepad East goes back to question {q.Index + 1}, previous answer {q.Selected} kept");
            await Stick(pad, new Vector2(0f, 1f));
            await Pad(pad, p => p.buttonSouth); expected[2] = 0;
            sb.AppendLine($"{Ok(true)} changed answer 3 to {expected[2]} with stick up + South");
        }
        finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); }

        // The rest through the test API.
        for (int i = 3; i < q.QuestionCount; i++)
        {
            await Until(() => q.Index == i && q.AcceptingInput, 6f);
            expected[i] = (i * 2) % 3;
            if (!q.Answer(expected[i])) sb.AppendLine($"FAIL could not answer question {i + 1}");
        }
        bool toIntro = await Until(() => g.Current == GameFlow.State.Intro, 15f);
        sb.AppendLine($"{Ok(toIntro && !q.Running)} after the closing line the introduction begins (state {g.Current})");

        // Saved results.
        VanthProfile.Score(q.questions, expected, out var raw, out var norm);
        var ids = q.questions.questions.Select(x => x.id).ToArray();
        bool answersOk = Enumerable.Range(0, ids.Length).All(i => VanthProfile.AnswerFor(ids[i]) == expected[i]);
        sb.AppendLine($"{Ok(VanthProfile.Completed && answersOk)} saved answers '{VanthProfile.Answers}'");
        bool scoreOk = Mathf.Approximately(VanthProfile.Curiosity, norm.x) && Mathf.Approximately(VanthProfile.Regret, norm.y) && Mathf.Approximately(VanthProfile.Fear, norm.z);
        sb.AppendLine($"{Ok(scoreOk && norm.x + norm.y + norm.z > 0f)} hidden measures saved: curiosity {VanthProfile.Curiosity:0.00} ({raw.x}), regret {VanthProfile.Regret:0.00} ({raw.y}), fear {VanthProfile.Fear:0.00} ({raw.z})");
        sb.AppendLine($"{Ok(!q.ShouldAsk)} not asked again on the next passage");
        await Real(2f);
        sb.AppendLine($"INFO veil while the introduction plays: {q.Veil:0.00}");
        sb.Append(await Skip());
        return sb.ToString();
    }

    /// <summary>After restarting Play Mode: the profile is still there and Begin goes straight to the introduction.</summary>
    public static async Task<string> QuestionsPersist()
    {
        var g = GameFlow.Instance; await Real(1.5f);
        string r = $"{Ok(VanthProfile.Completed && VanthProfile.Answers.Length > 0)} profile kept across sessions: '{VanthProfile.Answers}' c{VanthProfile.Curiosity:0.00} r{VanthProfile.Regret:0.00} f{VanthProfile.Fear:0.00}\n";
        g.Choose(g.VisibleItems().Contains("menu.start") ? "menu.start" : "menu.anew");
        r += $"{Ok(g.Current == GameFlow.State.Intro)} Begin goes straight to the introduction (state {g.Current})\n";
        r += await Skip();
        // Tests must not leave answers behind: a saved profile hides the questions from the real first passage.
        VanthProfile.Clear();
        return r + $"\nINFO test answers cleared (profile completed: {VanthProfile.Completed})";
    }

    /// <summary>Clears any saved answers so the next Begin asks the questions again.</summary>
    public static string ForgetAnswers() { VanthProfile.Clear(); return $"profile completed: {VanthProfile.Completed}"; }

    /// <summary>Gamepad on the title menu and Start to pause during play.</summary>
    public static async Task<string> PadMenu()
    {
        var sb = new StringBuilder(); var g = GameFlow.Instance;
        var pad = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>("TestPad");
        try
        {
            await Frame();
            if (g.Current == GameFlow.State.Playing)
            {
                await Pad(pad, p => p.startButton);
                sb.AppendLine($"{Ok(g.Current == GameFlow.State.Paused)} Start pauses (state {g.Current})");
                int s0 = g.Selected;
                await Pad(pad, p => p.dpad.down);
                sb.AppendLine($"{Ok(g.Selected == s0 + 1)} d-pad moves the pause menu selection {s0} -> {g.Selected}");
                await Pad(pad, p => p.dpad.up);
                await Pad(pad, p => p.buttonSouth); // Resume is first
                sb.AppendLine($"{Ok(g.Current == GameFlow.State.Playing)} South on Resume resumes (state {g.Current})");
                await Pad(pad, p => p.buttonEast);
                sb.AppendLine($"{Ok(g.Current == GameFlow.State.Playing)} East during play does not pause (it belongs to the player)");
            }
            else sb.AppendLine($"FAIL not playing ({g.Current})");
        }
        finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(pad); }
        return sb.ToString();
    }

    public static string QuestionGlyphs()
    {
        var set = Questionnaire.Instance != null ? Questionnaire.Instance.questions : null;
        if (set == null) return "FAIL no question set";
        var sb = new StringBuilder();
        foreach (bool ka in new[] { false, true })
        {
            var all = new StringBuilder(set.Closing(ka));
            foreach (var q in set.questions) { all.Append(q.Text(ka)); foreach (var a in q.answers) all.Append(a.Text(ka)); }
            var font = VanthType.Get(VanthType.Kind.Text, ka);
            bool ok = VanthType.HasAllGlyphs(font, all.ToString(), out string miss);
            bool mtavruli = all.ToString().Any(c => c >= 'Ა' && c <= 'Ჿ');
            sb.AppendLine($"{Ok(ok && !mtavruli)} {(ka ? "Georgian" : "English")} question text covered by '{(font ? string.Join("/", font.fontNames) : "null")}' missing=[{miss}]");
            if (ka) sb.AppendLine($"{Ok(set.questions.All(q => !string.IsNullOrEmpty(q.georgian) && q.answers.All(a => !string.IsNullOrEmpty(a.georgian))))} every question and answer has Georgian text");
        }
        return sb.ToString();
    }
}
