using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Facility;

/// The grey version of the facility: can every room be reached, do sections overlap, pictures, and the whole way on foot. Places are plan metres of the section (x, y, height).
public static class GreyTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static SectionStage Stage => Object.FindAnyObjectByType<SectionStage>(); static Vector3 W(float x, float y, float z = 0f) => Stage.transform.TransformPoint(new Vector3(x, z, y));

    // ------------------------------------------------------------------ edit mode
    /// Flood from the first lock, with the body of the player. Doors of the locks count as open.
    public static string Reach(string mapFile)
    {
        var st = Stage; var root = st.transform; Physics.SyncTransforms(); var leaves = new List<Collider>(); foreach (var l in Object.FindObjectsByType<SectionLock>()) { leaves.AddRange(l.nearLeaf.GetComponentsInChildren<Collider>()); if (l.passage) leaves.AddRange(l.farLeaf.GetComponentsInChildren<Collider>()); } foreach (var c in leaves) c.enabled = false; Physics.SyncTransforms(); const float g = 0.25f, r = 0.38f;
        bool Stand(Vector3 floor) => !Physics.CheckCapsule(floor + Vector3.up * 0.47f, floor + Vector3.up * 1.4f, r, ~0, QueryTriggerInteraction.Ignore); bool Floor(Vector3 p, float up, float down, out Vector3 at) { at = p; if (!Physics.Raycast(p + Vector3.up * up, Vector3.down, out var h, up + down, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < 0.7f) return false; at = h.point; return true; }
        var start = root.InverseTransformPoint(Object.FindObjectsByType<SectionLock>().OrderBy(l => l.letter).First().transform.position); var seen = new HashSet<(int, int, int)>(); var q = new Queue<(int x, int y, float z)>(); int I(float v) => Mathf.RoundToInt(v / g); (int, int, int) Key(int x, int y, float z) => (x, y, Mathf.RoundToInt(z / 0.9f)); q.Enqueue((I(start.x), I(start.z), start.y)); seen.Add(Key(I(start.x), I(start.z), start.y)); var hit = new Dictionary<string, int>();
        while (q.Count > 0) { var (x, y, z) = q.Dequeue(); var here = st.At(root.TransformPoint(new Vector3(x * g, z, y * g))); if (here != null) hit[here.name] = hit.TryGetValue(here.name, out var n) ? n + 1 : 1; foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { if (!Floor(root.TransformPoint(new Vector3((x + dx) * g, z, (y + dy) * g)), 0.6f, 0.5f, out var at) || !Stand(at)) continue; float zz = root.InverseTransformPoint(at).y; var k = Key(x + dx, y + dy, zz); if (seen.Add(k)) q.Enqueue((x + dx, y + dy, zz)); } }
        var s = new StringBuilder(); float sum = 0f; foreach (var z in st.zones.GroupBy(z => z.name)) { hit.TryGetValue(z.Key, out var n); sum += n * g * g; float area = z.Sum(q2 => q2.box.size.x * q2.box.size.z); s.Append($"{(n == 0 ? "NOT REACHED " : "")}{z.Key} {n * g * g:0} of {area:0} m2; "); } foreach (var c in leaves) c.enabled = true;
        File.WriteAllLines(mapFile, st.zones.Select(z => { var a = root.TransformPoint(z.box.min); var b = root.TransformPoint(z.box.max); return FormattableStr($"{st.title}|{z.name}|{Mathf.Min(a.x, b.x):0.000}|{Mathf.Min(a.z, b.z):0.000}|{Mathf.Max(a.x, b.x):0.000}|{Mathf.Max(a.z, b.z):0.000}|{Mathf.Min(a.y, b.y) + 2.4f:0.00}|{Mathf.Max(a.y, b.y):0.00}"); })); return $"{st.title}: {sum:0} m2 to walk on. {s}";
    }
    static string FormattableStr(System.FormattableString f) => f.ToString(System.Globalization.CultureInfo.InvariantCulture);
    static float Bright(Texture2D t) { var p = t.GetPixels32(); double s = 0; for (int i = 0; i < p.Length; i += 7) s += (p[i].r * 0.299 + p[i].g * 0.587 + p[i].b * 0.114) / 255.0; return (float)(s / (p.Length / 7 + 1)); }
    /// "name x y z  tx ty tz|..." pictures at the player's lens; says how bright each is.
    public static string Take(string dir, string list, int w, int h)
    {
        Directory.CreateDirectory(dir); bool was = FacilityStage.Shading(4, false); var s = new StringBuilder(); var c = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>(); c.enabled = false; c.nearClipPlane = 0.05f; c.farClipPlane = 60f; c.fieldOfView = 74f; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; var a = c.GetUniversalAdditionalCameraData(); a.SetRenderer(4); a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; UnityEngine.Rendering.Volume v = null; if (!Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>()) { v = new GameObject("ShotPost") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.sharedProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Facility/Fac_Post.asset"); }
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var t = new Texture2D(w, h, TextureFormat.RGB24, false); try { foreach (var line in list.Split('|')) { var q = line.Split(' '); float N(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture); c.transform.position = W(N(1), N(2), N(3)); c.transform.LookAt(W(N(4), N(5), N(6))); c.targetTexture = rt; c.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes($"{dir}/{q[0]}.jpg", t.EncodeToJPG(90)); s.Append($"{q[0]} {Bright(t):0.00}  "); } }
        finally { RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(c.gameObject); if (v) Object.DestroyImmediate(v.gameObject); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); if (was) FacilityStage.Shading(4, true); } return s.ToString();
    }

    // ------------------------------------------------------------------ on foot
    static PlayerMovement pm; static PlayerInputReader ir; static Vector2 P { get { var p = Stage.transform.InverseTransformPoint(pm.SimulatedPosition); return new Vector2(p.x, p.z); } } static float Level => Stage.transform.InverseTransformPoint(pm.SimulatedPosition).y;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static void Press(Vector2 move) => typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
    static async Task<bool> To(float x, float y, float secs = 14f, float near = 0.35f) { float t0 = Time.time; while (Time.time - t0 < secs) { var d = new Vector2(x, y) - P; if (d.magnitude < near) { Press(Vector2.zero); return true; } var w = Stage.transform.TransformDirection(new Vector3(d.x, 0f, d.y)); pm.transform.rotation = Quaternion.LookRotation(w); Press(new Vector2(0f, d.magnitude < 0.8f ? 0.4f : 1f)); await Frame(); } Press(Vector2.zero); return false; }
    static async Task Look(Vector3 world) { var d = world - pm.transform.position; d.y = 0f; pm.transform.rotation = Quaternion.LookRotation(d); typeof(PlayerCameraController).GetField("pitch", F).SetValue(pm.GetComponent<PlayerCameraController>(), 8f); await Frame(); await Frame(); }
    static async Task<bool> Until(System.Func<bool> ok, float most) { float t = Time.realtimeSinceStartup + most; while (Time.realtimeSinceStartup < t) { if (ok()) return true; await Frame(); } return ok(); }
    static SectionLock Lock(string l) => Object.FindObjectsByType<SectionLock>().FirstOrDefault(k => k.letter == l && k.gameObject.scene == Stage.gameObject.scene);
    static readonly Dictionary<string, string> Way = new Dictionary<string, string> {
        ["Administration>c"] = "2 9.5|3.5 8|3.5 5.8|6 5|3.5 6|3.5 8|13.6 8|13.6 5.6|9 5|13.6 5.8|13.6 8|18.5 8|18.5 6|17 4|18.5 6|18.5 8|20 11|20 13|20.4 15.2|21.2 17|20.4 20.9|14.8 20.9|13 20.9|12.6 12.8|4 13|4 11|10.5 8.4|18 8.4|28 9.5", ["Administration back>c"] = "28.9 1.95|24.6 1.95|23.6 2|23.6 5.6|23.6 8.2|13 8.4|2 9.5|3.5 8|3.5 5.8|6 5|3.5 6|3.5 8|13.6 8|13.6 5.6|9 5|13.6 5.8|13.6 8|18.5 8|18.5 6|17 4|18.5 6|18.5 8|20 11|20 13|20.4 15.2|21.2 17|20.4 20.9|14.8 20.9|13 20.9|12.6 12.8|4 13|4 11|10.5 8.4|18 8.4|28 9.5", ["Administration>b"] = "20 8.4|23.6 8.2|23.6 5.6|23.6 2|24.4 1.9|28.9 1.95",
        ["Plant>b"] = "2 4|5 4|12.9 4|14.5 6|10.5 6.05|9 6.05|6.6 6.6|9 6.05|13 6.05|14.5 9|16 11|19.5 9.4|22 8|22 5.2|19 4.8|19 3|22 1.7|19.2 2.2|19.2 4.8|22 5.2|22 8.4|24.2 12|24 14.8|22 15|22 17.6|13 18|1.1 18|1.1 14.8|2.4 15.1|8.4 15.1|17 15.1|17 10|17 15.1|8.4 15.1|1.2 15.1|1.0 6.4|1.4 4",
        ["Laboratories>d"] = "1.6 9.8|2.4 11|2.4 19.3|5.8 19.3|5.8 11|9.4 11|9.4 19.3|13 19.3|13 11.2|16.6 11.2|16.6 19.3|18.5 12|17.6 8|17.6 5.6|8 5.1|5.6 5.1|2 4.6|2 2|5.8 2.6|5.8 5.1|8 5.1|24 5.6|26.2 5.8|26.2 8.2|21.6 9.4|21.6 12.6|26.2 12.6|26.6 15.6|24.8 15.8|24.6 19.6",
        ["Examination>e"] = "2 4|8 4.4|8.6 6.2|11 6.4|13 6.2|13 3.6|14.4 1.6|13 3.6|13 6.2|19 6.4|19 3.6|19 6.4|25 6.4|25 3.6|25 6.4|26 7.4|26 9.6|24 11.4|20 11.4|15.6 10|12.4 13|12.2 17|18 16|19.8 11.4|12 11|11 12.6|8.6 12.6|7 13.4|2 13|8.6 13.6",
        ["Containment back>e"] = "24 13|26 12", ["Containment>f"] = "26 12|24 13|21.6 13|21.6 9.6|18.9 9.6|18.6 11.4|9 11.4|7.4 14|7.4 16.6|4.8 16.2|4.6 7|6.6 6.4|6.6 3.4|6.6 6.4|16.6 6.4|16.6 3.4|16.6 6.4|21.6 6.4|21.6 3.4|21.6 6.6|21.6 19.4|19.7 19.5|19.7 22.4|19.7 19.5|13 19.5|13 22.6|13 19.5|6.3 19.5|6.3 22.6|6.3 19.5|4.6 18|4.6 13",
        ["Distribution>g"] = "31 4.5|29.4 7.6|29.4 10.2|28.6 13.4|25.4 13.2|22.4 13.4|21.6 15|14 15.1|14 17.4|14 21.8|9.6 21.4|14 21.8|14 17.4|14 15.1|1.6 15|1.6 9.2|11 9.2|20.6 9.2|22 6|12 4|3 4|16.35 1.8" };
    static string Shots => Directory.Exists("Temp") ? "Temp" : null;
    /// What the player's camera sees now, small, without film grain.
    static byte[] Grab() { var c = Object.FindAnyObjectByType<Interactor>().cam; var rt = RenderTexture.GetTemporary(320, 180, 24); var had = c.targetTexture; var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; c.targetTexture = rt; c.Render(); c.targetTexture = had; d.renderPostProcessing = true; RenderTexture.active = rt; var t = new Texture2D(320, 180, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 320, 180), 0, 0); t.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); var b = t.GetRawTextureData(); var copy = (byte[])b.Clone(); Object.DestroyImmediate(t); return copy; }
    /// Through one lock, as a player does it: look at the door, use it, walk in, look at the other door, use it.
    static async Task<string> Through(string letter, string to)
    {
        var l = Lock(letter); if (!l) return "FAIL no lock " + letter; var s = Stage.transform; Vector3 At(float z) => l.transform.TransformPoint(new Vector3(0f, 0f, z)); async Task<bool> Walk(float z) { var q = s.InverseTransformPoint(At(z)); return await To(q.x, q.z, 8f, 0.25f); }
        if (!await Walk(-3f)) return $"FAIL lock {letter}: did not get in front of it, stands at {P:F1}"; await Look(At(-1.6f)); Interactor.SimulatePress = true; if (!await Until(() => l.Near >= 1f, 6f)) return $"FAIL lock {letter}: the near door does not open"; if (!await Walk(0.4f)) return $"FAIL lock {letter}: did not get in, stands at {P:F1}"; await Look(At(1.6f)); { var q9 = pm.transform.position; float still = Time.realtimeSinceStartup; await Until(() => { if ((pm.transform.position - q9).magnitude > 0.0005f) { q9 = pm.transform.position; still = Time.realtimeSinceStartup; } return Time.realtimeSinceStartup - still > 0.25f; }, 4f); } var before = pm.transform.position; byte[] pa = null, pb = null; var eye = pm.transform.rotation; Interactor.SimulatePress = true;
        if (to == null) { if (!await Until(() => l.Far >= 1f && l.Near <= 0f, 8f)) return $"FAIL lock {letter}: the far door does not open"; await Walk(3.2f); return $"PASS lock {letter}: through, one door was always shut"; }
        bool both = false; if (!await Until(() => { if (pa == null && SectionRide.Riding) pa = Grab(); if (pa != null && pb == null && !SectionRide.Riding) pb = Grab(); both |= l && l.Near > 0f && l.Far > 0f; return !SectionRide.Riding && Stage && Stage.title.StartsWith(to); }, 25f)) return $"FAIL lock {letter}: {to} does not come"; if (pb == null) pb = Grab(); double diff = 0; if (pa != null) for (int i = 0; i < pa.Length; i++) diff += Mathf.Abs(pa[i] - pb[i]); diff /= pa == null ? 1 : pa.Length * 255.0; if (pa != null && Shots != null) foreach (var (n, raw) in new[] { ("before", pa), ("after", pb) }) { var t = new Texture2D(320, 180, TextureFormat.RGB24, false); t.LoadRawTextureData(raw); File.WriteAllBytes($"{Shots}/lock_{letter}_{n}.jpg", t.EncodeToJPG(92)); Object.DestroyImmediate(t); } float moved = Vector3.Distance(before, pm.transform.position); var there = Lock(letter); if (!await Until(() => there.Near >= 1f, 8f)) return $"FAIL lock {letter}: the door into {to} does not open"; await Frame(); var q3 = s ? Vector3.zero : Vector3.zero; var o = Stage.transform.InverseTransformPoint(there.transform.TransformPoint(new Vector3(0f, 0f, -3f))); bool in2 = await To(o.x, o.z, 8f); int players = Object.FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include).Length, scenes = UnityEngine.SceneManagement.SceneManager.sceneCount;
        return $"{(in2 && moved < 0.05f && players == 1 && !both ? "PASS" : "FAIL")} lock {letter} to {to}: change took {SectionRide.Took:0.0} s, longest picture {SectionRide.Longest * 1000f:0} ms, picture before and after differs by {diff * 100:0.00} percent, player moved {moved * 100f:0.0} cm by it, {players} player, {scenes} scene(s) loaded{(in2 ? "" : ", did NOT get out")}";
    }
    /// Walks one section: every point of its way, then the lock. way = "Administration>c", to = title of the next section or "".
    public static async Task<string> Walk(string way, string to, float faster)
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = Object.FindAnyObjectByType<PlayerInputReader>(); ir.enabled = false; Time.captureDeltaTime = 0f; var log = new StringBuilder(); float t0 = Time.time, len = 0f; int bad = 0, n = 0; Time.timeScale = faster; var rooms = new HashSet<string>(); float low = 99f, high = -99f;
        try
        {
            if (Stage.At(pm.transform.position)?.name.StartsWith("Lock") == true) { var l = Object.FindObjectsByType<SectionLock>().OrderBy(k => Vector3.Distance(k.transform.position, pm.transform.position)).First(); if (l.Near < 1f && !l.Busy) { await Look(l.transform.TransformPoint(new Vector3(0f, 0f, -1.6f))); Interactor.SimulatePress = true; await Until(() => l.Near >= 1f, 5f); } }
            foreach (var w in Way[way].Split('|')) { var q = w.Split(' ').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var from = P; n++; if (!await To(q[0], q[1])) { bad++; log.AppendLine($"FAIL cannot walk from ({from.x:0.0}, {from.y:0.0}) to ({q[0]}, {q[1]}): stands at ({P.x:0.0}, {P.y:0.0})"); break; } len += (P - from).magnitude; var z = Stage.At(pm.transform.position); if (z != null) rooms.Add(z.name); low = Mathf.Min(low, Level); high = Mathf.Max(high, Level); }
            if (bad == 0) { log.AppendLine($"PASS {way}: {n} places, {len:0} m, {Time.time - t0:0} s at a walk, {rooms.Count} rooms, level {low:0.0} to {high:0.0}"); var r = await Through(way.Split('>')[1], to == "" ? null : to); if (!r.StartsWith("PASS")) bad++; log.AppendLine(r); }
        }
        catch (System.Exception e) { bad++; log.AppendLine("FAIL " + e.Message + e.StackTrace?.Split('\n').FirstOrDefault()); }
        finally { Time.timeScale = 1f; Press(Vector2.zero); if (ir) ir.enabled = true; }
        return (bad == 0 ? "ALL PASS\n" : bad + " FAILED\n") + log;
    }
}
