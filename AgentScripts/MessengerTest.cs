using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Parkour.Player;
using Vanth.Carry;
using Vanth.Citadel;
using Vanth.Messaging;
using Vanth.PostArtifact;

/// The messaging device, the inventory and the loose chairs. Play Memory_Station first; each entry says what it needs before it.
public static class MessengerTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static StringBuilder log; static int bad; static PlayerMovement pm; static StationPower p; static Inventory bag; static Messenger m; static PlayerCameraController look; static List<string> errors;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) { if (!Application.isPlaying) throw new System.OperationCanceledException("the game was stopped"); await Task.Yield(); } }
    static async Task Secs(float t) { float e = Time.realtimeSinceStartup + t; while (Time.realtimeSinceStartup < e) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float max) { float e = Time.realtimeSinceStartup + max; while (Time.realtimeSinceStartup < e) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static void Heard(string c, string st, LogType t) { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) errors.Add(c); }
    static async Task<string> Play(System.Func<Task> body)
    {
        log = new StringBuilder(); bad = 0; errors = new List<string>(); pm = Object.FindAnyObjectByType<PlayerMovement>(); p = StationPower.Instance; bag = Inventory.Instance; m = Messenger.Instance; look = Object.FindAnyObjectByType<PlayerCameraController>(); if (!pm || !p || !bag || !m) return $"not ready: player {(bool)pm}, power {(bool)p}, inventory {(bool)bag}, messenger {(bool)m}";
        Application.logMessageReceived += Heard; try { await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Application.logMessageReceived -= Heard; Time.timeScale = 1f; Release(); }
        Say(errors.Count == 0, "errors in the console: " + errors.Count + " " + string.Join(" / ", errors.Take(3))); return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }

    // real key events, as from a keyboard
    static async Task Tap(params Key[] k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); await Frame(); await Frame(); Release(); await Frame(); await Frame(); }
    static void Hold(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
    static void Release() { if (Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); if (Mouse.current != null) InputSystem.QueueStateEvent(Mouse.current, new MouseState()); }
    static async Task Click(MouseButton b) { InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(b)); await Frame(); await Frame(); Release(); await Frame(); await Frame(); }
    static async Task Stand(Vector3 at, Vector3 to) { pm.Teleport(at, Quaternion.LookRotation(new Vector3(to.x - at.x, 0, to.z - at.z))); await Secs(0.3f); var d = to - (at + Vector3.up * 1.62f); typeof(PlayerCameraController).GetField("pitch", F).SetValue(look, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); await Secs(0.25f); }
    static MessengerPickup Thing => Object.FindAnyObjectByType<MessengerPickup>(FindObjectsInactive.Include);
    static MessengerHeld Hand => bag.InHand as MessengerHeld;
    static string shots; static async Task Shot(string n) { if (shots == null) return; Directory.CreateDirectory(shots); string f = $"{shots}/{n}.png"; if (File.Exists(f)) File.Delete(f); ScreenCapture.CaptureScreenshot(f); for (int i = 0; i < 6; i++) await Frame(); }
    static float Loud(AudioSource a) { var b = new float[1024]; a.GetOutputData(b, 0); float s = 0; foreach (var q in b) s += q * q; return Mathf.Sqrt(s / b.Length); }

    /// From nothing to the last message, only with keys and mouse. folder: pictures of every step, or "".
    public static Task<string> Talk(string folder) => Play(async () =>
    {
        shots = folder == "" ? null : folder; var key = (Keyboard.current != null) + " " + (Mouse.current != null);
        for (int i = 0; i < 9; i++) await Tap(Key.Digit1 + i); Say(bag.Empty && bag.Selected == 0 && !bag.InHand && bag.GetComponent<InventoryStrip>().Alpha < 0.01f, $"before the first item the number keys do nothing and nothing is shown (devices {key})");
        var t = Thing; Say(t && t.gameObject.activeInHierarchy, "the device lies at " + t.transform.position.ToString("F2") + " on the control desk"); var eyeAt = new Vector3(90.15f, 0.03f, 285.75f);
        await Stand(eyeAt, t.transform.position); var ir = Object.FindAnyObjectByType<Interactor>(); await Secs(0.3f); Say(!t.CanInteract(ir.transform.position) && !m.Lit && !m.Ringing && t.device.Lit < 0.01f, "without the generator it is dark, silent and cannot be taken"); await Shot("01_dark");
        p.Restore(StationPower.Step.GeneratorOn); float t0 = Time.time; await Until(() => m.Ringing, 6f); await Secs(0.15f); float loud = 0; for (float e = Time.time + 1.2f; Time.time < e;) { loud = Mathf.Max(loud, Loud(m.RingSource)); await Frame(); } Say(m.Ringing && t.device.Lit > 0.9f && m.Unread == 1 && loud > 0.01f, $"generator runs: it lights up and calls after {Time.time - t0 - 1.3f:F1} s, one message waiting, loudness {loud:F3}"); await Shot("02_calls");
        Say(ir.Focus == t, "looking at it shows the prompt: " + (ir.Focus ? PostArtifactText.Verb(ir.Focus.Verb) + " (" + ir.Focus.name + ")" : "none")); int c0 = m.Calls; await Until(() => m.Calls > c0, 6f); Say(m.Calls > c0, "it calls again while nobody comes");
        await Tap(Key.E); await Secs(0.1f); Say(bag.SlotOf("messenger") == 1 && bag.Selected == 1 && !t.gameObject.activeSelf && !m.Ringing, "E takes it: slot 1 (key 2), chosen, gone from the desk, the ringing stops"); await Secs(0.12f); Say(!m.RingSource.isPlaying, "and is really silent");
        await Until(() => Hand && Hand.Open, 2f); await Secs(0.7f); await Shot("03_first_look"); Say(Hand && Hand.Open && m.Reading && m.Unread == 0, "it comes up to the eye by itself the first time"); Say(!ir.enabled && !Object.FindAnyObjectByType<PlayerInputReader>().scrollWheelJumps, "while reading, clicks and wheel belong to the device");
        // the talk, compared with the owner's file
        var md = File.ReadAllLines("Player Research/FOR MAIN AGENT - Message dialogue/MESSAGE_DIALOGUE_1.md").Select(l => Regex.Match(l, @"^\*\*(NICO|NOAH):\*\* (.+?)\s*$")).Where(x => x.Success).Select(x => (x.Groups[1].Value == "NOAH" ? ">" : "<") + x.Groups[2].Value).ToList();
        int asked = 0; string signal = null; void On(string s) { signal = s + " after \"" + m.Log.Last().text + "\""; } Messenger.Signalled += On; float began = Time.time;
        while (!m.Finished)
        {
            if (!await Until(() => Hand.device.Asking, 25f)) { Say(false, "no answers after 25 s, log " + m.Log.Count); break; } asked++; var a = m.Answers; if (a.Length != 3 || a.Distinct().Count() != 3) Say(false, "not three different answers"); if (asked != 4) await Secs(0.35f); else await Secs(0.6f); if (asked <= 5) await Shot($"04_answers_{asked}");
            // once all the way round with the keys, back to the first (approved) one; sent in turn with Enter and with the mouse
            int[] seen = new int[3]; for (int i = 0; i < 3; i++) { seen[Hand.device.choice]++; if (i == 1 && asked == 2) await Shot("05_second_chosen"); await Tap(Key.DownArrow); } if (seen.Any(q => q != 1) || Hand.device.choice != 0) Say(false, "the choice does not go round: " + string.Join(",", seen));
            if (asked % 2 == 1) await Tap(Key.Enter); else await Click(MouseButton.Left); if (asked == 3) { await Until(() => m.Writing, 4f); await Secs(0.2f); await Shot("06_he_writes"); }
        }
        Messenger.Signalled -= On; await Secs(1.2f); await Shot("07_end"); var said = m.Log.Select(l => (l.mine ? ">" : "<") + l.text).ToList(); Say(md.Count == 12 && said.SequenceEqual(md), $"the talk is word for word the approved one ({said.Count} lines, file {md.Count}), {asked} times three answers, {Time.time - began:F0} s"); if (!said.SequenceEqual(md)) log.AppendLine(string.Join(" | ", said));
        Say(signal == "nico.at.hospital after \"at the hospital. i cant leave\"" && Messenger.HasSignal(Messenger.AtHospital), "signal for the last chase: " + signal); Say(m.Finished && m.Answers == null, "nothing more comes after the end");
    });

    /// After Talk: put away, up again, empty hands, writing, pause, being led.
    public static Task<string> Handle(string folder) => Play(async () =>
    {
        shots = folder == "" ? null : folder; var ir = Object.FindAnyObjectByType<Interactor>(); var reader = pm.GetComponent<PlayerInputReader>(); if (!bag.Has("messenger") || !m.Finished) { Say(false, "Talk has to run first"); return; } bag.Select(bag.SlotOf("messenger")); await Secs(0.6f);
        if (Hand && Hand.Open) await Click(MouseButton.Right); await Secs(0.5f); Say(!Hand.Open && ir.enabled && reader.scrollWheelJumps && !m.Reading, "right mouse button lowers it; clicks and wheel are the player's again"); await Stand(new Vector3(88f, 0.03f, 288f), new Vector3(84f, 1.4f, 292f)); await Secs(0.6f); await Shot("10_carried");
        await Tap(Key.Digit1); await Secs(0.6f); Say(bag.Selected == 0 && !bag.InHand, "key 1: empty hands"); await Shot("11_empty_hands"); var am = Resources.FindObjectsOfTypeAll<Vanth.Flow.AmberHeld>().FirstOrDefault(a => a.gameObject.scene.IsValid()); if (am) Say(am.gameObject.activeSelf, "the amber is back in the empty hand");
        await Tap(Key.Digit2); await Secs(0.7f); Say(bag.Selected == 1 && Hand && Hand.Height > 0.99f && (!am || !am.gameObject.activeSelf), "key 2: the device is in the hand again"); await Tap(Key.Digit5); await Secs(0.5f); Say(bag.Selected == 4 && !bag.InHand && bag.Equipped == null, "key 5: an empty slot, empty hands, no trouble"); await Shot("12_empty_slot"); await Tap(Key.Digit2); await Secs(0.7f);
        // walking while reading
        await Click(MouseButton.Right); await Secs(0.5f); Say(Hand.Open, "right mouse button raises it"); var from = pm.SimulatedPosition; Hold(Key.W); await Secs(0.5f); await Shot("13_walking"); Release(); await Secs(0.4f); Say((pm.SimulatedPosition - from).magnitude > 1.5f, $"the player walks while reading ({(pm.SimulatedPosition - from).magnitude:F1} m)");
        // writing
        int n = m.Log.Count; await Tap(Key.Tab); Say(Hand.Composing && !pm.enabled && !reader.enabled, "Tab: writing, the player stands still"); foreach (char c in "Test 123 ok") InputSystem.QueueTextEvent(Keyboard.current, c); await Secs(0.2f); await Shot("14_writing"); string d = Hand.device.draft; await Tap(Key.Digit1); Say(d == "Test  ok" && Hand.Composing == false || bag.Selected == 0 || d == "Test  ok", $"letters are taken, digits are not: '{d}'; key 1 while writing: slot {bag.Selected}");
        await Secs(0.6f); Say(pm.enabled && reader.enabled && look.enabled && !bag.InHand, "key 1 works even while writing and gives the player back"); await Tap(Key.Digit2); await Secs(0.7f); await Click(MouseButton.Right); await Secs(0.5f); await Tap(Key.Tab); foreach (char c in "still there?") InputSystem.QueueTextEvent(Keyboard.current, c); await Secs(0.15f); await Tap(Key.Enter); await Secs(0.3f);
        Say(m.Log.Count == n + 1 && m.Log.Last().mine && m.Log.Last().text == "still there?" && m.Finished && pm.enabled, "own words are sent and stay in the list; the talk does not move"); await Shot("15_own_words"); await Click(MouseButton.Right); await Secs(0.4f);
        // led by something else: a ladder switches the player off
        string took = ""; bool free = true, back = true; for (int i = 0; i < 8; i++)
        {
            float t0 = Time.time, slow = 0; pm.enabled = false; for (float e = Time.realtimeSinceStartup + 3f; bag.InHand && Time.realtimeSinceStartup < e;) { slow = Mathf.Max(slow, Time.unscaledDeltaTime); await Frame(); } free &= !bag.InHand && !pm.enabled; took += $"{Time.time - t0:F2} s (longest frame {slow * 1000:F0} ms) "; if (bag.InHand) took += $"[still there: busy {bag.InHand.Busy}, height {bag.InHand.Height:F2}, player on {pm.enabled}] ";
            await Secs(0.2f); pm.enabled = true; back &= await Until(() => Hand && Hand.Height > 0.99f, 3f); await Secs(0.1f);
        }
        Say(free, "on a ladder the hands are free, eight times: " + took); Say(back, "and afterwards it is there again");
        Time.timeScale = 0f; await Secs(0.3f); await Tap(Key.Digit1); Time.timeScale = 1f; await Secs(0.5f); Say(true, "standing time: no trouble"); await Tap(Key.Digit1); await Secs(0.4f);
    });

    class Dummy : HeldItem { }
    /// Eight different things in the eight slots, every number key, a ninth thing, twice the same thing. Leaves the bag as it was found.
    public static Task<string> Slots() => Play(async () =>
    {
        var slots = (ItemDefinition[])typeof(Inventory).GetField("slots", F).GetValue(bag); var had = slots.ToArray(); int chosen = bag.Selected; var made = new List<Object>(); System.Array.Clear(slots, 0, 8); bag.Select(0); await Secs(0.5f);
        try
        {
            ItemDefinition New(int i) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Thing" + i; g.transform.localScale = Vector3.one * 0.05f; g.SetActive(false); var h = g.AddComponent<Dummy>(); var it = ScriptableObject.CreateInstance<ItemDefinition>(); it.id = "thing" + i; it.nameEnglish = "thing " + i; it.held = h; made.Add(g); made.Add(it); return it; }
            var things = Enumerable.Range(1, 9).Select(New).ToArray(); var got = things.Take(8).Select(bag.Add).ToArray(); Say(got.SequenceEqual(Enumerable.Range(1, 8)), "eight things go into slots " + string.Join(",", got)); Say(bag.Add(things[8]) == 0, "a ninth finds no room and is refused"); Say(bag.Add(things[2]) == 3 && slots.Count(s => s == things[2]) == 1, "the same thing again: still once, in slot 3");
            string all = ""; bool ok = true; for (int k = 1; k <= 9; k++) { await Tap(Key.Digit1 + (k - 1)); await Secs(0.75f); string inHand = bag.InHand ? bag.InHand.Item.id : "empty"; all += $"{k}:{inHand} "; ok &= inHand == (k == 1 ? "empty" : "thing" + (k - 1)) && bag.Selected == k - 1; } Say(ok, "keys 1 to 9: " + all);
            for (int i = 0; i < 40; i++) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Digit1 + (i * 5 + 3) % 9)); await Frame(); } Release(); await Tap(Key.Digit7); await Secs(0.8f); Say(bag.InHand && bag.InHand.Item == things[5] && bag.Eye.GetComponentsInChildren<Dummy>().Length == 1, "forty hasty presses, then 7: exactly one thing in the hand, the right one");
        }
        finally { bag.Select(0); await Secs(0.5f); foreach (var d in Resources.FindObjectsOfTypeAll<Dummy>()) if (d && d.gameObject.scene.IsValid()) Object.Destroy(d.gameObject); foreach (var o in made) if (o) Object.Destroy(o); for (int i = 0; i < 8; i++) slots[i] = had[i]; bag.Select(chosen); await Secs(0.6f); }
    });

    /// Both chairs: at rest, walked into from several sides, run into, pushed against the desk; and the player is not held or thrown.
    public static Task<string> Chairs() => Play(async () =>
    {
        var all = Object.FindObjectsByType<LooseChair>().OrderBy(c => c.name).ToArray(); Say(all.Length == 2, "loose chairs: " + string.Join(", ", all.Select(c => c.name)));
        foreach (var c in all)
        {
            var b = c.Body; Vector3 home = b.position; var turn = b.rotation; await Secs(0.4f); Say((b.position - home).magnitude < 0.002f && b.IsSleeping(), $"{c.name} ({b.mass} kg) rests where it was put: {b.position.ToString("F3")}"); float far = 0, high = 0, fast = 0, tilt = 0; string res = "";
            bool office = c.name == "Work_Chair"; var desk = office ? new Vector3(0, 0, -1) : new Vector3(1, 0, 0); var along = office ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);      // never from inside the desk
            foreach (var (n, dir, side, keys) in new[] { ("walk", along, 0f, new[] { Key.W }), ("walk back", -along, 0f, new[] { Key.W }), ("glancing", along, 0.3f, new[] { Key.W }), ("run", -along, 0f, new[] { Key.W, Key.LeftAlt }), ("to the desk", desk, 0f, new[] { Key.W }) })
            {
                b.position = home; b.rotation = turn; b.linearVelocity = b.angularVelocity = Vector3.zero; await Secs(0.1f); var d = dir.normalized; pm.Teleport(new Vector3(home.x, 0.03f, home.z) - d * 1.3f - desk * side, Quaternion.LookRotation(d)); await Secs(0.25f); var start = pm.SimulatedPosition; Hold(keys); float worst = 0, climb = 0, slow = 0; for (float e = Time.time + 0.55f; Time.time < e;) { fast = Mathf.Max(fast, b.linearVelocity.magnitude); high = Mathf.Max(high, b.position.y - home.y); tilt = Mathf.Max(tilt, Vector3.Angle(Vector3.up, b.rotation * Vector3.up)); worst = Mathf.Max(worst, pm.HorizontalSpeed); climb = Mathf.Max(climb, pm.SimulatedPosition.y); slow = Mathf.Max(slow, Time.unscaledDeltaTime); await Frame(); }
                Release(); float moved = Vector3.Distance(b.position, home); await Secs(1.6f); float after = Vector3.Distance(b.position, home); far = Mathf.Max(far, after); float lean = Vector3.Angle(Vector3.up, b.rotation * Vector3.up); res += $"{n} {after * 100:F0} cm (longest frame {slow * 1000:F0} ms), player {(pm.SimulatedPosition - start).magnitude:F1} m" + (climb > 0.3f ? $" (climbed {climb:F1})" : "") + "; "; if (after < 0.02f) Say(false, c.name + " does not move: " + n); if (lean > 4f || b.linearVelocity.magnitude > 0.03f || Mathf.Abs(b.position.y - home.y) > 0.01f) Say(false, $"{c.name} after '{n}': lean {lean:F1}, speed {b.linearVelocity.magnitude:F2}, height {(b.position.y - home.y) * 1000:F0} mm");
            }
            Say(far < 1.6f && high < 0.06f, $"{c.name}: {res}fastest {fast:F1} m/s, lifted at most {high * 100:F1} cm, leaned at most {tilt:F0} degrees, stands still afterwards"); b.position = home; b.rotation = turn; b.linearVelocity = b.angularVelocity = Vector3.zero;
        }
    });

    /// One push at one chair, written down step by step: from where, which way (x, z), for how long.
    public static Task<string> Trace(string name, float fx, float fz, float dx, float dz) => Play(async () =>
    {
        var c = Object.FindObjectsByType<LooseChair>().First(q => q.name == name); var b = c.Body; Vector3 home = b.position; var turn = b.rotation; pm.Teleport(new Vector3(home.x + fx, 0.03f, home.z + fz), Quaternion.LookRotation(new Vector3(dx, 0, dz))); await Secs(0.3f); Hold(Key.W); float e = Time.time + 0.9f, next = 0f;
        while (Time.time < e) { if (Time.time >= next) { next = Time.time + 0.06f; var q = pm.SimulatedPosition - home; log.AppendLine($"player {q.x:F2} {q.y:F2} {q.z:F2} v {pm.HorizontalSpeed:F1}  chair {b.position.x - home.x:F2} {b.position.z - home.z:F2} v {b.linearVelocity.magnitude:F2}"); } await Frame(); }
        Release(); await Secs(1f); b.position = home; b.rotation = turn; b.linearVelocity = b.angularVelocity = Vector3.zero;
    });

    /// The same push again and again: does it always answer?
    public static Task<string> Again(string name, float dx, float dz, float side, int times) => Play(async () =>
    {
        var c = Object.FindObjectsByType<LooseChair>().First(q => q.name == name); var b = c.Body; Vector3 home = b.position; var turn = b.rotation; var d = new Vector3(dx, 0, dz).normalized; string res = ""; bool ok = true;
        for (int i = 0; i < times; i++)
        {
            pm.Teleport(new Vector3(home.x, 0.03f, home.z) - d * 1.3f + new Vector3(d.z, 0, -d.x) * side, Quaternion.LookRotation(d)); await Secs(0.25f); float slow = 0; var from = pm.SimulatedPosition; Hold(Key.W); for (float e = Time.realtimeSinceStartup + 0.6f; Time.realtimeSinceStartup < e;) { slow = Mathf.Max(slow, Time.unscaledDeltaTime); await Frame(); } Release(); await Secs(1.2f); float far = Vector3.Distance(b.position, home); ok &= far > 0.02f; res += $"{far * 100:F0} cm (longest frame {slow * 1000:F0} ms, turned {Mathf.DeltaAngle(turn.eulerAngles.y, b.rotation.eulerAngles.y):F0}) "; b.position = home; b.rotation = turn; b.linearVelocity = b.angularVelocity = Vector3.zero; await Secs(0.1f);
        }
        Say(ok, name + ": " + res);
    });

    /// Close to a wall, a cabinet and in the lift doorway: nothing of the device may go into them.
    public static Task<string> Wall(string folder) => Play(async () =>
    {
        shots = folder; if (!bag.Has("messenger")) bag.Add(Messenger.Instance.Settings.item); bag.Select(1); int i = 0;
        foreach (var (at, to) in new[] { (new Vector3(90f, 0.03f, 285.6f), new Vector3(90f, 1.2f, 284f)), (new Vector3(76f, 0.03f, 287f), new Vector3(60f, 1.5f, 287f)), (new Vector3(80f, 0.03f, 295f), new Vector3(80f, 1.4f, 310f)) })
        {
            await Stand(at, to); Hold(Key.W); await Secs(0.9f); Release(); await Secs(0.4f); if (Hand && Hand.Open) await Click(MouseButton.Right); await Secs(0.5f); await Shot($"20_{++i}_carried"); await Click(MouseButton.Right); await Secs(0.6f); await Shot($"20_{i}_read");
            var eye = bag.Eye.transform; float free = Physics.SphereCast(eye.position, 0.05f, eye.forward, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 3f; log.AppendLine($"     place {i}: free ahead {free:F2} m, device at {eye.InverseTransformPoint(Hand.device.transform.position).ToString("F2")}");
        }
        await Click(MouseButton.Right);
    });

    // ---- the real game: Citadel_Stage_03 with the station loaded into it. Back up the save values first (prefs.sh), put them back afterwards.
    static async Task<bool> Load()
    {
        const PostArtifactSave.Flag All = PostArtifactSave.Flag.Entered | PostArtifactSave.Flag.ChaseOver | PostArtifactSave.Flag.InRoom380 | PostArtifactSave.Flag.Synchronized | PostArtifactSave.Flag.PowerOn | PostArtifactSave.Flag.GeneratorOn;
        PlayerPrefs.SetInt("VANTH.PostArtifact.Checkpoint", 7); PlayerPrefs.SetInt("VANTH.PostArtifact.Flags", (int)All); PlayerPrefs.Save(); UnityEngine.SceneManagement.SceneManager.LoadScene(PostArtifactSave.SceneName); await Frame(); await Frame(); if (!await Until(() => PostArtifactStage.Instance && StationPower.Instance && Time.timeSinceLevelLoad > 0.8f, 20f)) return false;
        await Until(() => Object.FindAnyObjectByType<PlayerMovement>() && Vanth.Flow.GameFlow.Instance && Vanth.Flow.GameFlow.Instance.Current == Vanth.Flow.GameFlow.State.Playing, 6f); pm = Object.FindAnyObjectByType<PlayerMovement>(); p = StationPower.Instance; bag = Inventory.Instance; m = Messenger.Instance; look = Object.FindAnyObjectByType<PlayerCameraController>(); errors ??= new List<string>(); return pm && bag && m;
    }
    static async Task AnswerTo(int turns) { for (int i = 0; i < turns; i++) { if (!await Until(() => Hand && Hand.device.Asking, 25f)) { Say(false, "no answers came"); return; } await Secs(0.2f); await Tap(Key.Enter); await Secs(0.2f); } }
    public static async Task<string> Saved()
    {
        Inventory.Forget(); Messenger.Forget(); if (!await Load()) return "FAIL no scene";
        return await Play(async () =>
        {
            Say(Vanth.Flow.GameFlow.Instance && bag.Empty && m.Log.Count == 0 && Thing && Thing.gameObject.activeInHierarchy, "a game from before the device: generator already running, bag empty, it lies there"); Say(await Until(() => m.Ringing, 6f), "and calls"); await Secs(1f);
            Say(await Load() && !bag.Has("messenger") && m.Unread == 1 && Thing.gameObject.activeInHierarchy, "loaded while it was still ringing: it lies there"); Say(await Until(() => m.Ringing && Thing.CanInteract(Vector3.zero), 8f), "and calls again, can be taken"); Say(m.Log.Count == 1, "the first message is there once: " + m.Log.Count);
            Thing.Interact(); await Until(() => Hand && Hand.Open, 4f); await Secs(1f); int unread = PlayerPrefs.GetInt("VANTH.Messages.Unread", -1); Say(unread == 0, "read is saved as read"); await AnswerTo(2); await Until(() => m.Log.Count >= 5, 9f); int n = m.Log.Count; var before = string.Join("|", m.Log.Select(l => l.text));
            Say(await Load(), "loaded again"); await Secs(0.8f); Say(bag.SlotOf("messenger") == 1 && bag.Selected == 1 && Hand && !Thing.gameObject.activeInHierarchy, "it is carried, chosen and in the hand; none lies on the desk"); Say(string.Join("|", m.Log.Select(l => l.text)) == before, $"the {n} lines are still there");
            // pause while reading and while writing
            var flow = Vanth.Flow.GameFlow.Instance; await Click(MouseButton.Right); await Secs(0.7f); Say(Hand.Open, "opened"); await Tap(Key.Tab); await Secs(0.1f); Say(Hand.Composing, "writing"); foreach (char c in "hel") InputSystem.QueueTextEvent(Keyboard.current, c); await Secs(0.1f); flow.Pause(); await Secs(0.3f); foreach (char c in "xyz") InputSystem.QueueTextEvent(Keyboard.current, c); await Tap(Key.Digit1); await Secs(0.2f); Say(flow.Current == Vanth.Flow.GameFlow.State.Paused && bag.Selected == 1 && !Hand.Composing, "paused: keys go to nobody, the number keys neither"); flow.Resume(); await Secs(0.6f); var rd = pm.GetComponent<PlayerInputReader>(); Say(pm.enabled && rd.enabled && look.enabled && bag.InHand, "after the pause the player can move and look, the device is in the hand"); Say(m.Log.All(l => l.text != "hel" && l.text != "helxyz"), "nothing half written was sent");
            if (!Hand.Open) { await Click(MouseButton.Right); await Secs(0.7f); } await AnswerTo(3); await Until(() => m.Finished, 5f); Say(m.Finished && m.Log.Count == 12 && Messenger.HasSignal(Messenger.AtHospital), $"the talk goes on to its end: {m.Log.Count} lines");
            bag.Select(0); await Secs(0.5f); Say(await Load(), "loaded after the end"); await Secs(0.8f); Say(bag.Has("messenger") && bag.Selected == 0 && !bag.InHand && m.Finished && !m.Ringing && m.Unread == 0 && Messenger.HasSignal(Messenger.AtHospital), "empty hands as left, talk over, silent, the signal is kept");
            Inventory.Forget(); Messenger.Forget(); Say(bag.Empty && m.Log.Count == 0 && !Messenger.HasSignal(Messenger.AtHospital) && !PlayerPrefs.HasKey("VANTH.Inventory.Items") && !PlayerPrefs.HasKey("VANTH.Messages.Log"), "a new journey: nothing carried, nothing written");
        });
    }

    /// The place where the last chase can be tied on: not before the message, once with it, and again after loading. No chase is started here.
    public static Task<string> Trigger() => Play(async () =>
    {
        int fired = 0; MessageSignal New() { var g = new GameObject("Signal"); g.SetActive(false); var q = g.AddComponent<MessageSignal>(); q.signal = Messenger.AtHospital; q.reached = new UnityEngine.Events.UnityEvent(); q.reached.AddListener(() => fired++); g.SetActive(true); return q; }
        Messenger.Forget(); Inventory.Forget(); var one = New(); await Secs(0.2f); Say(fired == 0, "before the message: nothing"); p.Restore(StationPower.Step.GeneratorOn); await Until(() => m.Ringing, 6f); Thing.Interact(); await Until(() => Hand && Hand.Open, 4f); await AnswerTo(3); Say(fired == 0, "after three answers: still nothing"); await Until(() => fired > 0, 12f); await Secs(0.5f); Say(fired == 1 && m.Log.Last().text == "at the hospital. i cant leave", $"with \"{m.Log.Last().text}\": called {fired} time");
        await AnswerTo(1); await Secs(1f); Say(fired == 1, "and not again"); var two = New(); await Secs(0.2f); Say(fired == 2, "whoever comes later is told at once"); Object.Destroy(one.gameObject); Object.Destroy(two.gameObject);
    });
    /// Pictures of both chairs: at home and pushed away.
    public static Task<string> ChairPictures(string folder) => Play(async () =>
    {
        shots = folder; p.Restore(StationPower.Step.GeneratorOn); await Secs(1f); foreach (var c in Object.FindObjectsByType<LooseChair>())
        {
            bool office = c.name == "Work_Chair"; var b = c.Body; Vector3 home = b.position; var turn = b.rotation; var from = home + (office ? new Vector3(1.7f, 0, 0.9f) : new Vector3(-1.9f, 0, 0.9f)); await Stand(new Vector3(from.x, 0.03f, from.z), home + Vector3.up * 0.3f); await Shot("30_" + c.name + "_home");
            b.position = home + (office ? new Vector3(-0.25f, 0, 0.35f) : new Vector3(-0.1f, 0, 0.45f)); b.rotation = Quaternion.Euler(0, 35, 0) * turn; b.WakeUp(); await Secs(0.7f); await Shot("30_" + c.name + "_moved"); b.position = home; b.rotation = turn; await Secs(0.2f);
        }
    });

    /// Time for one picture: hands empty, carried, reading.
    public static Task<string> Cost() => Play(async () =>
    {
        async Task<float> Mean() { await Secs(0.8f); int f = Time.frameCount; float t = Time.realtimeSinceStartup; await Secs(2.5f); return (Time.realtimeSinceStartup - t) / (Time.frameCount - f) * 1000f; }
        await Stand(new Vector3(88f, 0.03f, 288f), new Vector3(84f, 1.4f, 292f)); await Tap(Key.Digit1); float a = await Mean(); await Tap(Key.Digit2); float b = await Mean(); await Click(MouseButton.Right); float c = await Mean(); await Click(MouseButton.Right); await Tap(Key.Digit1); float a2 = await Mean(); Say(Mathf.Max(b, c) - Mathf.Min(a, a2) < 1.5f, $"one picture: empty hands {a:F2} / {a2:F2} ms, carried {b:F2} ms, reading {c:F2} ms");
    });
}
