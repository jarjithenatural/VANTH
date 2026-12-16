using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Parkour.Player;
using Vanth.Flow;

// The run-key rows of the Settings page, driven through the real menu and keyboard (VANTH_Suspended, Play Mode,
// in the menu or paused). Restores the run settings afterwards.
public static class RunKeyMenuTest
{
    static async Task Frames(int n, params Key[] keys) { for (int i = 0; i < n; i++) { InputSystem.QueueStateEvent(vk, new KeyboardState(keys)); int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); } }
    static async Task Tap(Key k) { await Frames(3, k); await Frames(3); }
    static Keyboard vk;
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    public static async Task<string> Run()
    {
        var g = GameFlow.Instance; var sb = new StringBuilder();
        Key keepKey = PlayerInputReader.RunKey; var keepMode = PlayerInputReader.CurrentRunMode; bool keepTap = PlayerInputReader.DoubleTapRun;
        var keepEIB = InputSystem.settings.editorInputBehaviorInPlayMode;   // test only: the Game view may not have focus
        var keepBG = InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        vk = InputSystem.AddDevice<Keyboard>("RunKeyMenuTestKeyboard"); vk.MakeCurrent();
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
            PlayerInputReader.SetRunKey(Key.LeftAlt); PlayerInputReader.SetRunMode(PlayerInputReader.RunMode.Hold); PlayerInputReader.SetDoubleTapRun(true);
            if (g.Current == GameFlow.State.Playing) { await Tap(Key.Escape); await Frames(10); }
            sb.AppendLine($"menu state: {g.Current}  {Ok(g.Current == GameFlow.State.Paused || g.Current == GameFlow.State.Menu)}");
            g.Choose("menu.settings"); await Frames(10);
            sb.AppendLine($"settings page: {g.CurrentPage}  {Ok(g.CurrentPage == GameFlow.Page.Settings)}");

            g.Choose("settings.runkey"); await Frames(3);
            bool cap = g.CapturingRunKey;
            await Tap(Key.W); bool stillCap = g.CapturingRunKey; Key afterW = PlayerInputReader.RunKey;
            sb.AppendLine($"choose the run key row: waiting for a key {cap}; W refused (still waiting {stillCap}, key {afterW})  {Ok(cap && stillCap && afterW == Key.LeftAlt)}");
            await Tap(Key.Escape); await Frames(5);
            sb.AppendLine($"Escape cancels: waiting {g.CapturingRunKey}, key {PlayerInputReader.RunKey}, still on {g.CurrentPage}  {Ok(!g.CapturingRunKey && PlayerInputReader.RunKey == Key.LeftAlt && g.CurrentPage == GameFlow.Page.Settings)}");

            g.Choose("settings.runkey"); await Frames(3);
            await Tap(Key.Q); await Frames(3);
            sb.AppendLine($"press Q: bound {PlayerInputReader.RunKey}, waiting {g.CapturingRunKey}, saved {PlayerPrefs.GetInt("VANTH.Settings.RunKey", -1) == (int)Key.Q}  {Ok(PlayerInputReader.RunKey == Key.Q && !g.CapturingRunKey)}");

            g.Choose("settings.runmode"); await Frames(3); var m1 = PlayerInputReader.CurrentRunMode;
            g.Choose("settings.runmode"); await Frames(3); var m2 = PlayerInputReader.CurrentRunMode;
            sb.AppendLine($"run mode row: Hold -> {m1} -> {m2}  {Ok(m1 == PlayerInputReader.RunMode.Toggle && m2 == PlayerInputReader.RunMode.Hold)}");
            g.Choose("settings.doubletap"); await Frames(3); bool d1 = PlayerInputReader.DoubleTapRun;
            g.Choose("settings.doubletap"); await Frames(3); bool d2 = PlayerInputReader.DoubleTapRun;
            sb.AppendLine($"double-tap row: on -> {d1} -> {d2}  {Ok(!d1 && d2)}");

            Loc.SetLanguage(Language.Georgian); await Frames(3);
            sb.AppendLine($"Georgian labels: '{Loc.T("settings.runkey")}', '{Loc.T("settings.runmode")}' ({Loc.T("settings.hold")}/{Loc.T("settings.toggle")}), '{Loc.T("settings.doubletap")}'  INFO");
            Loc.SetLanguage(Language.English); await Frames(3);
            g.Choose("menu.back"); await Frames(5);
            sb.AppendLine($"back: {g.CurrentPage}  {Ok(g.CurrentPage == GameFlow.Page.Main)}");
        }
        finally
        {
            PlayerInputReader.SetRunKey(keepKey); PlayerInputReader.SetRunMode(keepMode); PlayerInputReader.SetDoubleTapRun(keepTap);
            InputSystem.QueueStateEvent(vk, new KeyboardState()); InputSystem.RemoveDevice(vk);
            InputSystem.settings.editorInputBehaviorInPlayMode = keepEIB; InputSystem.settings.backgroundBehavior = keepBG;
        }
        return sb.ToString();
    }
}
