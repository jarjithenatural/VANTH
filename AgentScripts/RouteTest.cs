using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Facility;
using Vanth.Health;
using Vanth.TheDouble;

/// The way from the lift through the reception into the Plant, and the task of the laboratory, on foot. Results: Temp/route_test.txt
public static class RouteTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; static PlayerMovement pm; static PlayerInputReader ir; static StringBuilder log; static int bad; static float t00;
    static readonly FieldInfo Pitch = typeof(PlayerCameraController).GetField("pitch", F); static Vector3 P => pm.SimulatedPosition;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float t) { t += Time.time; while (Time.time < t) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float most) { float t = Time.time + most; while (Time.time < t) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + $"[{Time.time - t00:0}s] " + s); File.WriteAllText("Temp/route_test.txt", log.ToString()); }
    static void Press(Vector2 m) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, m);
    static void Find() { pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); ir.enabled = false; }
    static void Look(Vector3 at) { var d = at - (pm.transform.position + Vector3.up * 1.62f); pm.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z)); Pitch.SetValue(pm.GetComponent<PlayerCameraController>(), -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
    static async Task<bool> To(float x, float z, float secs = 16f, float near = 0.3f, System.Func<bool> stop = null) { float t0 = Time.time; while (Time.time - t0 < secs) { if (stop != null && stop()) { return true; } var d = new Vector3(x - P.x, 0f, z - P.z); if (d.magnitude < near) { Press(Vector2.zero); return true; } pm.transform.rotation = Quaternion.LookRotation(d); Pitch.SetValue(pm.GetComponent<PlayerCameraController>(), 4f); Press(new Vector2(0f, d.magnitude < 0.8f ? 0.4f : 1f)); await Frame(); } Press(Vector2.zero); Say(false, $"did not reach ({x},{z}), stands at {P}"); return false; }
    static async Task Use(Interactable w) { Look(w.FocusPoint); await Secs(0.15f); Interactor.SimulatePress = true; await Secs(0.12f); }
    static async Task<bool> Do(Interactable w, System.Func<bool> done, float most) { Look(w.FocusPoint); await Secs(0.15f); HoldKey.Simulate = true; Interactor.SimulatePress = true; bool ok = await Until(done, most); HoldKey.Simulate = false; await Frame(); return ok; }
    static async Task Hold(Interactable w, float secs) { Look(w.FocusPoint); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(secs); HoldKey.Simulate = false; await Frame(); }
    static async Task<string> Play(System.Func<Task> what) { log = new StringBuilder(); bad = 0; t00 = Time.time; Find(); try { await what(); } catch (System.Exception e) { Say(false, e.ToString()); } finally { HoldKey.Simulate = false; DoubleTool.SimulateF = DoubleTool.SimulateQ = false; if (ir) { Press(Vector2.zero); ir.enabled = true; } } string end = (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log; File.WriteAllText("Temp/route_test.txt", end + "\nEND"); return end; }

    public static Task<string> Hall() => Play(async () =>
    {
        await Until(() => HealthStage.Instance && HealthStage.Instance.lift && Time.timeSinceLevelLoad > 13f, 20f); Say(true, $"in the lift at {P}"); await To(100f, 287.5f); await To(95f, 290.6f); await To(89f, 291.5f); Say(true, "at the door of the hall");
        bool Gone() => SceneManager.GetActiveScene().name != "Health_Office"; await To(80f, 291.5f, 12f, 0.3f, Gone); await Until(Gone, 12f); await Secs(1.5f); Find(); Say(SceneManager.GetActiveScene().name == "Facility_Plant", $"now in {SceneManager.GetActiveScene().name}, stands at {P}"); await Secs(1.5f); Say(P.y > -0.1f && P.y < 0.2f && Mathf.Abs(AudioListener.volume - 1f) < 0.01f, $"height {P.y:0.00}, sound {AudioListener.volume:0.00}, dark left {Object.FindObjectsByType<PlantDark>().Length}, ember {(GameObject.Find("EmberLight") ? "ON" : "off")}");
    });
    public static Task<string> Lab() => Play(async () =>
    {
        var st = LabStage.Now; var tool = st.tool; st.stay = true; await Secs(1f); Say(!st.Shut && tool.Is == DoubleTool.Where.Back, $"{st.sashes.Length} open cupboards, the arm is on the back");
        await To(5.8f, 3.2f); await To(12f, 2.6f); await To(18.9f, 2.8f); await Use(st.door); await Secs(0.3f); Say(!st.Over && DoubleHud.Last != null, "door: " + DoubleHud.Last);
        await To(18.6f, 1.3f); await Hold(st.b, 2.6f); Say(!st.Free, "handle B alone: " + DoubleHud.Last); await To(17.5f, 2.6f); await To(9.4f, 2.6f); await To(9.4f, 4.4f);
        await To(9.4f, 12.3f); foreach (var s in st.sashes.OrderByDescending(q => q.FocusPoint.x)) { await To(s.FocusPoint.x, 12.35f); Say(await Do(s, () => s.Down, 5f), $"sash at {s.FocusPoint.x:0.0} is down"); } Say(await Until(() => st.Air, 4f), "the extract runs");
        await To(9.4f, 12.3f); await To(9.4f, 4.4f); await To(8.7f, 1.35f); Look(st.a.FocusPoint + Vector3.down * 0.5f); await Secs(0.2f); DoubleTool.SimulateF = true; await Secs(0.1f); DoubleTool.SimulateF = false; Say(await Until(() => tool.Is == DoubleTool.Where.Out, 4f), "the arm is set down"); await Secs(0.8f);
        Look(st.a.FocusPoint); await Secs(0.1f); DoubleTool.SimulateF = true; await Secs(1.0f); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(2.6f); DoubleTool.SimulateF = false; await Secs(0.06f); HoldKey.Simulate = false; Say(await Until(() => st.a.ByDouble, 9f), "the arm pulls handle A"); float r0 = Time.time; await Until(() => !st.a.ByDouble, 6f); await Until(() => st.a.ByDouble, 9f); Say(true, $"again after {Time.time - r0:0.0} s"); Say(!st.Free, "the arm alone releases nothing");
        await To(9.4f, 2.6f); await To(17.5f, 2.6f); await To(18.7f, 1.3f); Look(st.b.FocusPoint);
        await Until(() => !st.a.Down, 6f); await Until(() => st.a.Down, 9f); await Secs(1.1f); await Hold(st.b, 1.2f); await Secs(0.6f); Say(!st.Free, "pulled too late: " + DoubleHud.Last);
        await Until(() => !st.a.Down, 6f); await Until(() => st.a.Down, 9f); await Secs(0.35f); await Hold(st.b, 2.4f); await Secs(0.2f); Say(st.Free, "pulled 0.4 s after the arm: " + DoubleHud.Last);
        await To(18.9f, 2.8f); await Use(st.door); Say(await Until(() => st.Over, 2f), "the door is used"); st.stay = false; await Until(() => SceneManager.GetActiveScene().name == "VANTH_Suspended", 16f); ir = null; Say(SceneManager.GetActiveScene().name == "VANTH_Suspended", "after the last words: " + SceneManager.GetActiveScene().name);
    });
    /// Can the arm be cheated: overdrive makes its pulls short.
    public static Task<string> Fast() => Play(async () =>
    {
        var st = LabStage.Now; var tool = st.tool; st.stay = true; await Secs(0.5f); foreach (var s in st.sashes) { var p = s.sash.localPosition; p.y = s.shut; s.sash.localPosition = p; } await Until(() => st.Air, 4f); await To(5.8f, 3.2f); await To(8.7f, 1.35f); Look(st.a.FocusPoint + Vector3.down * 0.5f); await Secs(0.2f); DoubleTool.SimulateF = true; await Secs(0.1f); DoubleTool.SimulateF = false; await Until(() => tool.Is == DoubleTool.Where.Out, 4f); await Secs(0.8f);
        Look(st.a.FocusPoint); await Secs(0.1f); DoubleTool.SimulateF = true; await Secs(0.5f); HoldKey.Simulate = true; Interactor.SimulatePress = true; await Secs(2.4f); DoubleTool.SimulateF = false; await Secs(0.06f); HoldKey.Simulate = false; await To(9.4f, 2.6f); await To(17.5f, 2.6f); await To(18.7f, 1.3f); DoubleTool.SimulateQ = true; await Secs(1f); await Hold(st.b, 6f); DoubleTool.SimulateQ = false; Say(!st.Free, "overdrive and a long pull release nothing: " + DoubleHud.Last);
        await To(17.5f, 2.6f); DoubleTool.SimulateF = true; await Secs(0.1f); DoubleTool.SimulateF = false; float t0 = Time.time; Say(await Until(() => tool.Is == DoubleTool.Where.Back, 60f), $"the arm comes home in {Time.time - t0:0} s");
    });
}
