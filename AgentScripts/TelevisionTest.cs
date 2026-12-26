using System.Collections;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.PostArtifact;

/// The television in Room 380. Play Memory_Station first.
public static class TelevisionTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static StringBuilder log; static int bad; static Television tv; static PlayerMovement pm; static StationPower p;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) { if (!Application.isPlaying) throw new System.OperationCanceledException("the game was stopped"); await Task.Yield(); } }
    static async Task Secs(float t) { float e = Time.realtimeSinceStartup + t; while (Time.realtimeSinceStartup < e) await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float max) { float e = Time.realtimeSinceStartup + max; while (Time.realtimeSinceStartup < e) { if (ok()) return true; await Frame(); } return ok(); }
    static void Say(bool ok, string s) { if (!ok) bad++; log.AppendLine((ok ? "PASS " : "FAIL ") + s); }
    static async Task Stand(float x, float z) { pm.Teleport(new Vector3(x, 0.03f, z), Quaternion.LookRotation(new Vector3(79f - x, 0, 297.4f - z))); await Secs(0.9f); }
    static float Loud() { var b = new float[1024]; float s = 0; tv.Voice.GetOutputData(b, 0); foreach (var q in b) s += q * q; return Mathf.Sqrt(s / b.Length); }
    static async Task<float> Loudest(float secs) { float m = 0, e = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < e) { m = Mathf.Max(m, Loud()); await Frame(); } return m; }
    static Color Middle() { var small = RenderTexture.GetTemporary(16, 9, 0); Graphics.Blit(tv.Picture, small); var old = RenderTexture.active; RenderTexture.active = small; var t = new Texture2D(16, 9, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 16, 9), 0, 0); t.Apply(); RenderTexture.active = old; RenderTexture.ReleaseTemporary(small); Color c = Color.black; foreach (var q in t.GetPixels()) c += q / 144f; Object.DestroyImmediate(t); return c; }
    static async Task<string> Play(System.Func<Task> body)
    {
        log = new StringBuilder(); bad = 0; tv = Object.FindAnyObjectByType<Television>(); pm = Object.FindAnyObjectByType<PlayerMovement>(); p = StationPower.Instance; if (!tv || !pm || !p) return "not ready: tv " + (bool)tv + " player " + (bool)pm + " power " + (bool)p;
        try { await body(); } catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e); } finally { Time.timeScale = 1f; } return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }

    /// No power, power, sound near and far, waiting far away, the pause menu.
    public static Task<string> Main() => Play(async () =>
    {
        p.Restore(StationPower.Step.Coupled); await Stand(79.4f, 294.6f); await Secs(1f);
        Say(!tv.Showing && tv.Lit < 0.01f && !tv.glow.enabled && tv.Voice.volume < 0.001f, $"without power: showing {tv.Showing}, lit {tv.Lit:F2}, glow {tv.glow.enabled}, loudness {tv.Voice.volume:F2}, memory taken {(tv.Picture ? "yes" : "no")}");
        p.StartCoroutine((IEnumerator)typeof(StationPower).GetMethod("PowerOn", F).Invoke(p, null)); float t0 = Time.realtimeSinceStartup; bool on = await Until(() => tv.Showing && tv.Lit > 0.99f, 16f);
        Say(on, $"the power sequence switches it on after {Time.realtimeSinceStartup - t0:F1} s; trouble: '{tv.Trouble}'"); if (!on) return;
        var v = tv.Player; Say(v.width == 1920 && v.height == 1080 && Mathf.Abs(v.frameRate - 25f) < 0.01f && v.audioTrackCount == 1, $"film {v.width}x{v.height}, {v.frameRate} pictures a second, {v.length:F1} s, sound tracks {v.audioTrackCount}, loops {v.isLooping}");
        long f0 = v.frame; var c0 = Middle(); float loud = await Loudest(4f); var c1 = Middle(); float moved = Mathf.Abs(c0.r - c1.r) + Mathf.Abs(c0.g - c1.g) + Mathf.Abs(c0.b - c1.b); Say(v.frame - f0 > 70 && moved > 0.004f, $"it moves: {v.frame - f0} pictures in 4 s, colour change {moved:F3}"); Say(loud > 0.01f, $"it is heard: {loud:F3}");
        async Task<(float vol, float cut)> At(float x, float z) { await Stand(x, z); return (tv.Voice.volume, tv.Voice.GetComponent<AudioLowPassFilter>().cutoffFrequency); }
        float D(float x, float z) => Vector3.Distance(new Vector3(x, 1.65f, z), tv.transform.position); float Heard(float vol, float d) => vol * Mathf.Min(1f, tv.reach.x / d);
        var a = await At(79.0f, 295.9f); var b = await At(78.6f, 293.7f); var c = await At(81.5f, 290.2f); var e = await At(88f, 287.5f); var g = await At(98f, 287.5f); float ha = Heard(a.vol, D(79f, 295.9f)), hb = Heard(b.vol, D(78.6f, 293.7f)), hc = Heard(c.vol, D(81.5f, 290.2f)), he = Heard(e.vol, D(88f, 287.5f)), hg = Heard(g.vol, D(98f, 287.5f));
        Say(ha > hb && hb > hc && hc > he && he >= hg && hg < 0.005f, $"loudness: in front {ha:F2}, other side of the office {hb:F2}, outside the glass {hc:F2}, at the generator {he:F2}, at the lift {hg:F3}"); Say(a.cut > b.cut && b.cut > c.cut && c.cut < 1500f, $"brightness of the sound: {a.cut:F0}, {b.cut:F0}, {c.cut:F0} Hz");
        await Stand(40f, 288f); await Secs(0.5f); f0 = v.frame; await Secs(1f); Say(!tv.Showing && v.frame == f0, $"far away it waits (picture {v.frame})"); await Stand(79.4f, 294.6f); await Secs(1.2f); Say(tv.Showing && v.frame > f0, $"back again it goes on (picture {v.frame})");
        Time.timeScale = 0f; await Secs(0.5f); f0 = v.frame; float quiet = await Loudest(0.8f); Say(!v.isPlaying && v.frame == f0, $"in the pause menu it stands still; loudness {quiet:F4}"); Time.timeScale = 1f; await Secs(1f); Say(v.isPlaying && v.frame > f0, "after the pause it goes on");
    });

    /// The end of the film: does it begin again by itself, with other small print? Then: what does it cost?
    public static Task<string> Again() => Play(async () =>
    {
        p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); if (!await Until(() => tv.Showing && tv.Lit > 0.99f, 15f)) { Say(false, "does not come on: " + tv.Trouble); return; }
        var v = tv.Player; for (int n = 1; n <= 2; n++)
        {
            int r = tv.Round; v.time = v.length - 1.6; await Secs(0.5f); bool once = await Until(() => tv.Round > r, 6f); await Secs(1.5f); float gap = 0; double last = v.time; float still = 0; for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) { still = v.time == last ? still + Time.unscaledDeltaTime : 0; gap = Mathf.Max(gap, still); last = v.time; await Frame(); }
            var m = new MaterialPropertyBlock(); tv.screen.GetPropertyBlock(m); Say(once && v.isPlaying && v.time < 8, $"round {tv.Round + 1} begins by itself at {v.time:F1} s, longest standstill {gap * 1000:F0} ms, small print '{m.GetTexture("_Small").name}'");
        }
        async Task<float> Cost() { await Secs(0.7f); float s = 0; int k = 0; float e = Time.realtimeSinceStartup + 3f; while (Time.realtimeSinceStartup < e) { s += Time.unscaledDeltaTime; k++; await Frame(); } return s / k * 1000; }
        v.time = 30; await Secs(1f); float with = await Cost(); tv.enabled = false; v.Pause(); tv.screen.enabled = false; float without = await Cost(); tv.enabled = true; tv.screen.enabled = true; Say(with - without < 1.5f, $"cost: {with:F2} ms a picture with it, {without:F2} ms without"); await Secs(1f); Say(tv.Showing, "goes on");
    });

    /// The restart, reached by itself: jumps to well before the end, then notes every long frame and every standstill of the picture with the film's time.
    public static Task<string> Seam(float before) => Play(async () =>
    {
        p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); if (!await Until(() => tv.Showing && tv.Lit > 0.99f, 15f)) { Say(false, "does not come on"); return; }
        var v = tv.Player; for (int n = 0; n < 2; n++)
        {
            int r = tv.Round; v.time = v.length - before; float t0 = Time.realtimeSinceStartup, still = 0; long last = -1; var l = new StringBuilder(); bool said = false;
            while (Time.realtimeSinceStartup < t0 + before + 5f)
            {
                await Frame(); float dt = Time.unscaledDeltaTime, t = Time.realtimeSinceStartup - t0; if (dt > 0.1f) l.Append($"\n   {t:F2} s: frame of {dt * 1000:F0} ms, film at {v.time:F2}"); if (tv.Round > r && !said) { said = true; l.Append($"\n   {t:F2} s: RESTART, film at {v.time:F2}"); }
                if (v.frame == last) still += dt; else { if (still > 0.1f) l.Append($"\n   {t:F2} s: picture stood {still * 1000:F0} ms, film now at {v.time:F2}"); still = 0; last = v.frame; }
            }
            log.AppendLine($"jump to {before} s before the end:{l}");
        }
    });

    /// The game's own long frames, with the television and without it: when, how long.
    public static Task<string> Hitches() => Play(async () =>
    {
        p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); await Until(() => tv.Showing && tv.Lit > 0.99f, 15f); var root = tv.gameObject;
        async Task Watch(string name, float secs) { await Secs(1f); var l = new StringBuilder(); int n = 0; float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup < t0 + secs) { await Frame(); n++; if (Time.unscaledDeltaTime > 0.1f) l.Append($" {Time.realtimeSinceStartup - t0:F2}s:{Time.unscaledDeltaTime * 1000:F0}ms"); } log.AppendLine($"{name}: {n} pictures in {secs} s; long ones:{l}"); }
        log.AppendLine($"in front: {Application.isFocused}, runs in the background: {Application.runInBackground}"); await Watch("with it", 12f); root.SetActive(false); await Watch("without it", 12f); root.SetActive(true); await Watch("with it again", 6f);
    });

    /// Walking away and back over the distance at which the film waits: every long frame, with the television and without it.
    public static Task<string> Cross() => Play(async () =>
    {
        p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); await Until(() => tv.Showing && tv.Lit > 0.99f, 15f); var root = tv.gameObject;
        foreach (bool with in new[] { true, false, true })
        {
            root.SetActive(with); await Stand(79.4f, 294.6f); await Secs(1.5f); var l = new StringBuilder(); int n = 0; float t0 = Time.realtimeSinceStartup;
            foreach (var x in new[] { 60f, 40f, 60f, 46f, 70f, 30f, 66f }) { pm.Teleport(new Vector3(x, 0.03f, 287.5f), Quaternion.identity); float e = Time.realtimeSinceStartup + 1.6f; while (Time.realtimeSinceStartup < e) { await Frame(); n++; if (Time.unscaledDeltaTime > 0.06f) l.Append($"\n     x {x:F0}, {e - Time.realtimeSinceStartup:F2} s left: {Time.unscaledDeltaTime * 1000:F0} ms, film {(tv.Showing ? "runs" : "waits")}"); } }
            log.AppendLine($"{(with ? "with" : "without")} the television: {n / (Time.realtimeSinceStartup - t0):F0} pictures a second; long ones:{l}");
        }
        root.SetActive(true);
    });

    /// Long frames while standing still at several places, television off: who waits for whom.
    public static Task<string> Where() => Play(async () =>
    {
        var root = tv.gameObject; root.SetActive(false);
        foreach (var (n, x, z, tx, tz) in new[] { ("gallery", 47f, 287.5f, 60f, 287.5f), ("gallery, to the wall", 47f, 287.5f, 47f, 295f), ("hall", 64f, 287.5f, 75f, 287.5f), ("room 380", 78f, 287.5f, 90f, 287.5f), ("lock", 58f, 274.9f, 50f, 274.9f) })
        {
            pm.Teleport(new Vector3(x, 0.03f, z), Quaternion.LookRotation(new Vector3(tx - x, 0, tz - z))); await Secs(1f); var l = new StringBuilder(); int c = 0; float t0 = Time.realtimeSinceStartup; int gc = System.GC.CollectionCount(0);
            while (Time.realtimeSinceStartup < t0 + 5f) { await Frame(); c++; FrameTimingManager.CaptureFrameTimings(); if (Time.unscaledDeltaTime > 0.06f) { var f = new FrameTiming[3]; uint k = FrameTimingManager.GetLatestTimings(3, f); l.Append($"\n     {Time.realtimeSinceStartup - t0:F2} s: {Time.unscaledDeltaTime * 1000:F0} ms;"); for (int i = 0; i < k; i++) l.Append($" [cpu {f[i].cpuFrameTime:F0} main {f[i].cpuMainThreadFrameTime:F0} wait {f[i].cpuMainThreadPresentWaitTime:F0} render {f[i].cpuRenderThreadFrameTime:F0} gpu {f[i].gpuFrameTime:F0}]"); } }
            log.AppendLine($"{n}: {c / 5} a second, collections {System.GC.CollectionCount(0) - gc}{l}");
        }
        root.SetActive(true);
    });

    /// On foot, with the television on: from Room 380 through the hall to the bridge and back, twice. Every long frame.
    public static Task<string> OnFoot() => Play(async () =>
    {
        p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); await Until(() => tv.Showing && tv.Lit > 0.99f, 15f); foreach (var d in StationRoot.Instance.doors) if (d.accessible && !d.IsOpen) d.Interact(); await Secs(3f);
        var ir = Object.FindAnyObjectByType<PlayerInputReader>(); var move = typeof(PlayerInputReader).GetField("<Move>k__BackingField", F); ir.enabled = false; int waits = 0, runs = 0; bool was = true;
        try
        {
            for (int n = 0; n < 4; n++)
            {
                bool away = n % 2 == 0; float from = away ? 78.5f : 40f, to = away ? 40f : 78.5f; pm.Teleport(new Vector3(from, 0.03f, 287.5f), Quaternion.LookRotation(new Vector3(to - from, 0, 0))); await Secs(1.5f); var l = new StringBuilder(); int c = 0; float t0 = Time.realtimeSinceStartup, worst = 0; move.SetValue(ir, Vector2.up);
                while (Time.realtimeSinceStartup < t0 + 9f && (away ? pm.SimulatedPosition.x > to : pm.SimulatedPosition.x < to)) { await Frame(); c++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (tv.Showing != was) { was = tv.Showing; if (was) runs++; else waits++; l.Append($" film {(was ? "runs" : "waits")} at x {pm.SimulatedPosition.x:F0} (frame {Time.unscaledDeltaTime * 1000:F0} ms);"); } if (Time.unscaledDeltaTime > 0.05f) l.Append($" LONG {Time.unscaledDeltaTime * 1000:F0} ms at x {pm.SimulatedPosition.x:F0};"); }
                float s = Time.realtimeSinceStartup - t0; move.SetValue(ir, Vector2.zero); bool there = Mathf.Abs(pm.SimulatedPosition.x - to) < 1.5f; Say(there && worst < 0.05f, $"{(away ? "away" : "back")}: {(there ? "arrived" : "stuck at " + pm.SimulatedPosition)} after {s:F1} s, {c / s:F0} pictures a second, longest {worst * 1000:F0} ms;{l}");
            }
            Say(waits > 0 && runs > 0, $"the film waited {waits} and went on {runs} times");
        }
        finally { move.SetValue(ir, Vector2.zero); ir.enabled = true; }
    });

    /// For looking: switches everything on and jumps to a moment of the film.
    public static Task<string> Show(float at) => Play(async () => { p.Restore(StationPower.Step.PowerOn); await Stand(79.4f, 294.6f); await Until(() => tv.Showing && tv.Lit > 0.99f, 15f); tv.Player.time = at; await Secs(1.2f); log.Append(tv.Player.time); });
}
