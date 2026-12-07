using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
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
        return $"{Ok(ok && g.Current == GameFlow.State.Intro)} intro started, state={g.Current}";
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
}
