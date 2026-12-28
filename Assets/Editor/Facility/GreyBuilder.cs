using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Facility;
using Vanth.Flow;
using Vanth.Health;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The grey, walkable version of the six sections of the research facility: true sizes, heights, doors and routes, grey blocks for furniture, rough light. Writes only into Assets/Facility/Grey and Assets/Scenes/Facility/Grey.
    /// Plan metres: x to the right, y ahead, z up; in the space of a section (x, z, y). All sections stand in one building: from the locks follows where each one stands and how it is turned.
    /// </summary>
    public static partial class GreyBuilder
    {
        const string Dir = "Assets/Facility/Grey/", Scenes = "Assets/Scenes/Facility/Grey/"; public static readonly string[] Names = { "Administration", "Plant", "Laboratories", "Examination", "Containment", "Distribution" };
        public static string Path(string n) => $"{Scenes}Grey_{n}.unity";
        class Room { public string n, note, g; public float x0, y0, x1, y1, h, z; public bool floor, ceil; }
        class Gap { public bool x; public float line, c, w, h, z; }
        /// <summary>A lock between two sections: where its door stands in the wall of either, and which way it leads out.</summary>
        class Pass { public string l, a, b; public Vector3 pa, pb; public Vector2 oa, ob; }
        static readonly Pass[] Passes = {
            new Pass { l = "a", a = "Reception", b = "Administration", pb = new Vector3(0f, 9.5f, 0f), ob = Vector2.left }, new Pass { l = "b", a = "Administration", pa = new Vector3(28.9f, 1f, -3.6f), oa = Vector2.down, b = "Plant", pb = new Vector3(0f, 4f, 0f), ob = Vector2.left },
            new Pass { l = "c", a = "Administration", pa = new Vector3(30f, 9.5f, 0f), oa = Vector2.right, b = "Laboratories", pb = new Vector3(0f, 9.8f, 0f), ob = Vector2.left }, new Pass { l = "d", a = "Laboratories", pa = new Vector3(24f, 21f, 0f), oa = Vector2.up, b = "Examination", pb = new Vector3(0f, 4f, 0f), ob = Vector2.left },
            new Pass { l = "e", a = "Examination", pa = new Vector3(8.9f, 15f, 0f), oa = Vector2.up, b = "Containment", pb = new Vector3(28f, 10.4f, 0f), ob = Vector2.right }, new Pass { l = "f", a = "Containment", pa = new Vector3(3f, 13f, 0f), oa = Vector2.left, b = "Distribution", pb = new Vector3(33f, 4.5f, 0f), ob = Vector2.right },
            new Pass { l = "g", a = "Distribution", pa = new Vector3(16.35f, 0f, 0f), oa = Vector2.down, b = "" },
        };
        static readonly List<Room> rooms = new List<Room>(); static readonly List<Gap> gaps = new List<Gap>(); static Transform root, group; static GameObject stage; static Material wall, floorM, block, steel, dark, glass, black, accent; static readonly List<string> faults = new List<string>();
        static readonly Dictionary<int, Color> Kelvin = new Dictionary<int, Color> { [22] = new Color(1f, 0.68f, 0.38f), [27] = new Color(1f, 0.80f, 0.58f), [30] = new Color(1f, 0.84f, 0.66f), [35] = new Color(1f, 0.89f, 0.76f), [40] = new Color(1f, 0.95f, 0.88f), [45] = new Color(0.97f, 0.98f, 1f), [55] = new Color(0.90f, 0.95f, 1f), [0] = new Color(1f, 0.13f, 0.08f) };
        /// <summary>The grey version is there to judge rooms and ways, so it is lit more evenly than the finished rooms will be.</summary>
        const float Power = 1.5f, Bounce = 2.6f; static float more = 1f;
        static Vector3 F(float x, float y, float z) => new Vector3(x, z, y);
        static T A<T>(string p) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (!a) faults.Add("missing " + p); return a; }
        static AudioClip[] Files(string dir, string start) => Directory.GetFiles(dir, start + "*.wav").OrderBy(p => p).Select(p => A<AudioClip>(p.Replace('\\', '/'))).ToArray();
        static Material M(string n, Color c, float metal, float smooth, Color? glow = null)
        {
            string p = Dir + "Grey_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); } m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (glow.HasValue) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; m.SetColor("_EmissionColor", glow.Value); }
            if (c.a < 1f) { m.SetFloat("_Surface", 1f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; } EditorUtility.SetDirty(m); return m;
        }

        // ------------------------------------------------------------------ where each section stands
        static Vector3 V(Vector2 o) => new Vector3(o.x, 0f, o.y); static Vector3 Mid(Vector3 p, Vector2 o) => F(p.x + o.x * 1.6f, p.y + o.y * 1.6f, p.z);
        public static (Vector3 p, Quaternion r) Place(string n)
        {
            if (n == Names[0]) return (Vector3.zero, Quaternion.identity); var k = Passes.First(q => q.b == n); var (p, r) = Place(k.a); var outward = r * V(k.oa); var turn = Quaternion.AngleAxis(Mathf.Round(Vector3.SignedAngle(V(k.ob), -outward, Vector3.up) / 90f) * 90f, Vector3.up); return (p + r * Mid(k.pa, k.oa) - turn * Mid(k.pb, k.ob), turn);
        }

        // ------------------------------------------------------------------ pieces
        /// <summary>A box in true size. Its light map lies in metres, so long walls do not get stretched light.</summary>
        static Mesh BoxMesh(Vector3 s)
        {
            float a = s.x / 2, b = s.y / 2, c = s.z / 2; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); const float pad = 0.2f; float row = 0f, wide = 0f;
            void Face(Vector3 mid, Vector3 u, Vector3 w, float lu, float lw, Vector2 at) { int i = v.Count; var nn = Vector3.Cross(w, u).normalized; v.Add(mid - u - w); v.Add(mid - u + w); v.Add(mid + u + w); v.Add(mid + u - w); for (int k = 0; k < 4; k++) n.Add(nn); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); uv.Add(at); uv.Add(at + new Vector2(0f, lw)); uv.Add(at + new Vector2(lu, lw)); uv.Add(at + new Vector2(lu, 0f)); }
            var X = Vector3.right * a; var Y = Vector3.up * b; var Z = Vector3.forward * c; bool alongX = s.x >= s.z; float L = alongX ? s.x : s.z, D = alongX ? s.z : s.x; var U = alongX ? X : Z; var O = alongX ? Z : X;
            void Row(params (Vector3 m, Vector3 u, Vector3 w, float lu, float lw)[] f) { float x = 0f, h = 0f; foreach (var q in f) { Face(q.m, q.u, q.w, q.lu, q.lw, new Vector2(x, row)); x += q.lu + pad; h = Mathf.Max(h, q.lw); } wide = Mathf.Max(wide, x); row += h + pad; }
            float side = alongX ? 1f : -1f; Row((Y, U * side, O, L, D)); Row((-Y, -U * side, O, L, D)); Row((-O, U * side, Y, L, s.y)); Row((O, -U * side, Y, L, s.y)); Row((U, O * side, Y, D, s.y), (-U, -O * side, Y, D, s.y));
            float k1 = 1f / Mathf.Max(wide, row); var m = new Mesh { name = "Box" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.SetUVs(0, uv); m.SetUVs(1, uv.Select(q => q * k1).ToList()); m.RecalculateBounds(); return m;
        }
        /// <summary>light: true = light map; false = light probes, for thin and small things.</summary>
        static GameObject B(string n, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool light = true, bool solid = true)
        {
            if (x1 <= x0 || y1 <= y0 || z1 <= z0) { faults.Add($"{n}: no size"); return null; } var g = new GameObject(n); g.transform.SetParent(group, false); g.transform.localPosition = F((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); var s = new Vector3(x1 - x0, z1 - z0, y1 - y0); g.AddComponent<MeshFilter>().sharedMesh = BoxMesh(s); Light(g, m, light); if (solid) g.AddComponent<BoxCollider>().size = s; return g;
        }
        static void Light(GameObject g, Material m, bool light) { var r = g.GetComponent<MeshRenderer>(); if (!r) r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; if (m == glass || m == black) { r.shadowCastingMode = ShadowCastingMode.Off; GameObjectUtility.SetStaticEditorFlags(g, 0); return; } GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); r.receiveGI = light ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; }
        static GameObject C(string n, Vector3 a, Vector3 b, float r, Material m, bool solid = true) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = n; g.transform.SetParent(group, false); g.transform.localPosition = (a + b) / 2; g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); g.transform.localScale = new Vector3(r * 2, (b - a).magnitude / 2, r * 2); Light(g, m, false); return g; }
        static void Rail(float x0, float x1, float y0, float y1, float z) { bool x = x1 - x0 > y1 - y0; foreach (float h in new[] { 0.55f, 1.02f }) C("Rail", F(x0, y0, z + h), F(x1, y1, z + h), 0.022f, steel, false); float l = Mathf.Max(x1 - x0, y1 - y0); int k = Mathf.Max(1, Mathf.RoundToInt(l / 1.4f)); for (int i = 0; i <= k; i++) { float u = i / (float)k; var p = F(Mathf.Lerp(x0, x1, u), Mathf.Lerp(y0, y1, u), z); C("Post", p, p + Vector3.up * 1.04f, 0.022f, steel, false); } var s = new GameObject("Rail_Solid") { layer = 1 }.AddComponent<BoxCollider>(); s.transform.SetParent(group, false); s.transform.localPosition = F((x0 + x1) / 2, (y0 + y1) / 2, z + 0.53f); s.size = new Vector3(x1 - x0 + 0.05f, 1.06f, y1 - y0 + 0.05f); }
        /// <summary>Steps from (x, y) towards (dx, dy), going down if rise is negative; solid to the level "under". A slope carries the player.</summary>
        static void Steps(float x, float y, int dx, int dy, float w, float z, int count, float rise, float run, float under)
        {
            for (int i = 0; i < count; i++) { float a = i * run, b = a + run, top = z + (i + 1) * rise; if (top <= under + 0.001f) continue; float x0 = dx != 0 ? x + dx * a : x, x1 = dx != 0 ? x + dx * b : x + w, y0 = dy != 0 ? y + dy * a : y, y1 = dy != 0 ? y + dy * b : y + w; B("Step_Concrete", Mathf.Min(x0, x1), Mathf.Max(x0, x1), Mathf.Min(y0, y1), Mathf.Max(y0, y1), under, top, block); }
            // the slope: through the noses of the steps
            float len = count * run, h = count * Mathf.Abs(rise); var dir = new Vector3(dx, 0f, dy); var from = F(x + (dy != 0 ? w / 2 : 0f), y + (dx != 0 ? w / 2 : 0f), z); var to = from + dir * len + Vector3.up * Mathf.Sign(rise) * h; if (rise > 0f) { from -= dir * run; to -= dir * run; } var g = new GameObject("Slope_Concrete"); g.transform.SetParent(group, false); var d = to - from; var q = Quaternion.LookRotation(d); g.transform.localRotation = q; g.transform.localPosition = (from + to) / 2 - q * Vector3.up * 0.1f; g.AddComponent<BoxCollider>().size = new Vector3(w, 0.2f, d.magnitude);
        }
        static void Lamp(float x, float y, float z, int k, float lux, float angle = 150f, float floor = 0f, bool longOne = true, bool alongX = true, bool on = true)
        {
            var c = Kelvin[k]; float a = longOne ? 0.62f : 0.13f, b = longOne ? 0.075f : 0.13f; if (!alongX) (a, b) = (b, a); B("Lamp", x - a, x + a, y - b, y + b, z, z + 0.07f, dark, false, false); B("Lamp_Glass", x - a + 0.015f, x + a - 0.015f, y - b + 0.015f, y + b - 0.015f, z - 0.02f, z, on ? M("lamp_" + k, Color.white * 0.4f, 0f, 0.4f, c * (k == 0 ? 3f : 5f)) : dark, false, false); if (!on) return;
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(group, false); l.transform.localPosition = F(x, y, z - 0.05f); l.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); l.type = LightType.Spot; float d = z - 0.05f - floor; l.intensity = lux * d * d * Power * more; l.range = Mathf.Max(8f, d * 3.2f); l.spotAngle = angle; l.innerSpotAngle = angle * 0.4f; l.color = c; l.shadows = LightShadows.Soft; l.lightmapBakeType = LightmapBakeType.Baked; var so = new SerializedObject(l); var rad = so.FindProperty("m_ShapeRadius"); if (rad != null) { rad.floatValue = longOne ? 0.25f : 0.06f; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        // ------------------------------------------------------------------ rooms and walls
        static void R(string n, float x0, float y0, float x1, float y1, float h, string note, float z = 0f, string g = null, bool floor = true, bool ceil = true) => rooms.Add(new Room { n = n, x0 = x0, y0 = y0, x1 = x1, y1 = y1, h = h, z = z, g = g, note = note, floor = floor, ceil = ceil });
        /// <summary>A doorway in the wall that stands on x = line (or on y = line), its middle at c.</summary>
        static void Door(char axis, float line, float c, float w, float h = 2.15f, float z = 0f, bool frame = true)
        {
            bool x = axis == 'X'; gaps.Add(new Gap { x = x, line = line, c = c, w = w, h = h, z = z }); if (!frame) return; void Bar(float a, float b, float z0, float z1) { if (x) B("Frame", line - 0.112f, line + 0.112f, a, b, z0, z1, dark, false, false); else B("Frame", a, b, line - 0.112f, line + 0.112f, z0, z1, dark, false, false); }
            Bar(c - w / 2 - 0.05f, c - w / 2 + 0.02f, z, z + h + 0.05f); Bar(c + w / 2 - 0.02f, c + w / 2 + 0.05f, z, z + h + 0.05f); Bar(c - w / 2 + 0.02f, c + w / 2 - 0.02f, z + h - 0.02f, z + h + 0.05f);
        }
        /// <summary>A window. night: 0 = one looks through into the next room; +1 or -1 = nothing but black behind it, on that side.</summary>
        static void Window(char axis, float line, float c, float w, float sill, float h, int night)
        {
            Door(axis, line, c, w, h, sill); bool x = axis == 'X'; void Slab(string n, float d0, float d1, Material m, bool solid) { if (x) B(n, line + d0, line + d1, c - w / 2, c + w / 2, sill, sill + h, m, false, solid); else B(n, c - w / 2, c + w / 2, line + d0, line + d1, sill, sill + h, m, false, solid); } Slab("Glass", -0.012f, 0.012f, glass, true); if (night != 0) Slab("Black", night > 0 ? 0.06f : -0.09f, night > 0 ? 0.09f : -0.06f, black, true);
            if (x) B("Sill", line - 0.13f, line + 0.13f, c - w / 2, c + w / 2, sill - 0.03f, sill + 0.02f, dark, false, false); else B("Sill", c - w / 2, c + w / 2, line - 0.13f, line + 0.13f, sill - 0.03f, sill + 0.02f, dark, false, false);
        }
        static int Q(float v) => Mathf.RoundToInt(v * 1000f);
        static void Walls()
        {
            var nodes = new HashSet<(int x, int y)>(); foreach (var r in rooms) foreach (var x in new[] { r.x0, r.x1 }) foreach (var y in new[] { r.y0, r.y1 }) nodes.Add((Q(x), Q(y))); var posts = new Dictionary<(int, int), Vector2>(); int used = 0; const float t = 0.1f;
            foreach (bool x in new[] { true, false }) foreach (int line in rooms.SelectMany(r => x ? new[] { Q(r.x0), Q(r.x1) } : new[] { Q(r.y0), Q(r.y1) }).Distinct())
            {
                var cut = nodes.Where(n => (x ? n.x : n.y) == line).Select(n => x ? n.y : n.x).Distinct().OrderBy(v => v).ToList(); float at = line / 1000f;
                for (int i = 0; i + 1 < cut.Count; i++)
                {
                    float a = cut[i] / 1000f, b = cut[i + 1] / 1000f, mid = (a + b) / 2; Room Side(bool low) => rooms.Find(r => Q(x ? (low ? r.x1 : r.x0) : (low ? r.y1 : r.y0)) == line && (x ? r.y0 : r.x0) < mid && (x ? r.y1 : r.x1) > mid); var p = Side(true); var q = Side(false); if (p == null && q == null || p != null && q != null && p.g != null && p.g == q.g) continue;
                    float lo = Mathf.Min(p?.z ?? 99f, q?.z ?? 99f), hi = Mathf.Max(p != null ? p.z + p.h : -99f, q != null ? q.z + q.h : -99f); foreach (int e in new[] { cut[i], cut[i + 1] }) { var k = x ? (line, e) : (e, line); posts[k] = posts.TryGetValue(k, out var had) ? new Vector2(Mathf.Min(had.x, lo), Mathf.Max(had.y, hi)) : new Vector2(lo, hi); }
                    void Piece(float u0, float u1, float z0, float z1) { if (u1 - u0 < 0.002f || z1 - z0 < 0.002f) return; if (x) B("Wall", at - t, at + t, u0, u1, z0, z1, wall); else B("Wall", u0, u1, at - t, at + t, z0, z1, wall); }
                    float pos = a + t, end = b - t; foreach (var g in gaps.Where(g => g.x == x && Q(g.line) == line && g.c > a && g.c < b).OrderBy(g => g.c)) { float g0 = g.c - g.w / 2, g1 = g.c + g.w / 2; if (g0 < pos - 0.001f || g1 > end + 0.001f) faults.Add($"opening at {(x ? "x" : "y")}={at} {g.c} does not fit between {pos:0.00} and {end:0.00}"); Piece(pos, g0, lo, hi); Piece(g0, g1, lo, g.z - 0.012f); Piece(g0, g1, g.z + g.h, hi); pos = g1; used++; } Piece(pos, end, lo, hi);
                }
            }
            foreach (var k in posts) { float px = k.Key.Item1 / 1000f, py = k.Key.Item2 / 1000f; B("Corner", px - t, px + t, py - t, py + t, k.Value.x, k.Value.y, wall); } if (used != gaps.Count) faults.Add($"{gaps.Count - used} openings are in no wall");
            foreach (var r in rooms) { if (r.floor) B("Floor_Concrete", r.x0, r.x1, r.y0, r.y1, r.z - 0.2f, r.z, floorM); if (r.ceil) B("Ceiling", r.x0, r.x1, r.y0, r.y1, r.z + r.h, r.z + r.h + 0.15f, wall); }
        }

        // ------------------------------------------------------------------ locks
        static void Locks(string section)
        {
            foreach (var k in Passes) foreach (bool first in new[] { true, false })
            {
                if ((first ? k.a : k.b) != section) continue; var p = first ? k.pa : k.pb; var o = first ? k.oa : k.ob; string other = first ? k.b : k.a; bool way = k.l == "g"; var side = new Vector2(o.y, -o.x); var far = new Vector2(p.x, p.y) + o * 3.2f; var c0 = new Vector2(p.x, p.y) + side * 1.1f; var c1 = far - side * 1.1f; string to = way ? "the way back to the reception" : other == "Reception" ? "the reception, connected in the last step" : other.ToLowerInvariant();
                R("Lock " + k.l, Mathf.Min(c0.x, c1.x), Mathf.Min(c0.y, c1.y), Mathf.Max(c0.x, c1.x), Mathf.Max(c0.y, c1.y), 2.5f, $"Two doors, one is always shut. Leads to {to}.", p.z); char ax = Mathf.Abs(o.x) > 0.5f ? 'X' : 'Y'; Door(ax, ax == 'X' ? p.x : p.y, ax == 'X' ? p.y : p.x, 1.4f, 2.1f, p.z); Door(ax, ax == 'X' ? far.x : far.y, ax == 'X' ? far.y : far.x, 1.4f, 2.1f, p.z);
                var g = new GameObject("Lock_" + k.l); g.SetActive(false); g.transform.SetParent(root, false); g.transform.localPosition = Mid(p, o); g.transform.localRotation = Quaternion.LookRotation(V(o)); var l = g.AddComponent<SectionLock>(); l.letter = k.l; l.passage = way; l.next = way || other == "Reception" ? "" : Path(other); l.runs = A<AudioClip>("Assets/HealthOffice/Audio/Door_Lift.wav"); l.shuts = A<AudioClip>("Assets/HealthOffice/Audio/Door_Thud.wav");
                Transform Leaf(string n, float z, bool isFar) { var f = new GameObject(n).transform; f.SetParent(g.transform, false); f.localPosition = new Vector3(0f, 0f, z); var keep = group; group = f; B("Leaf", -0.75f, 0.75f, -0.04f, 0.04f, 0.004f, 2.14f, steel, false); float side = k.a == section ? -0.51f : 0.51f; B("Grip", side - 0.09f, side + 0.09f, -0.075f, 0.075f, 0.95f, 1.2f, dark, false, false); B("Stripe", -0.75f, 0.75f, -0.043f, 0.043f, 1.55f, 1.62f, M("lock_stripe", new Color(0.62f, 0.47f, 0.12f), 0f, 0.3f), false, false); group = keep; foreach (var r in f.GetComponentsInChildren<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0); var d = f.gameObject.AddComponent<LockDoor>(); d.of = l; d.far = isFar; d.reach = 2.3f; var e = new GameObject("Focus").transform; e.SetParent(g.transform, false); e.localPosition = new Vector3(0f, 1.25f, z); d.focus = e; return f; }
                l.nearLeaf = Leaf("Near", -1.6f, false); l.farLeaf = Leaf("Far", 1.6f, true); var was = group; group = g.transform; // the same lining and the same lamp in every lock: the scene changes in here, and nothing may look different afterwards
                var skin = M("lock_lining", new Color(0.40f, 0.41f, 0.41f), 0f, 0.35f); B("Lining_Metal", -1f, 1f, -1.5f, 1.5f, 0f, 0.012f, M("lock_floor", new Color(0.20f, 0.20f, 0.205f), 0f, 0.35f), true, false); B("Lining", -1f, 1f, -1.5f, 1.5f, 2.482f, 2.5f, skin, true, false); foreach (float e in new[] { -1f, 1f }) { B("Lining", Mathf.Min(e, e * 0.985f), Mathf.Max(e, e * 0.985f), -1.5f, 1.5f, 0.012f, 2.482f, skin, true, false); float y0 = Mathf.Min(e * 1.5f, e * 1.485f), y1 = Mathf.Max(e * 1.5f, e * 1.485f); B("Lining", -0.985f, -0.735f, y0, y1, 0.012f, 2.482f, skin, true, false); B("Lining", 0.735f, 0.985f, y0, y1, 0.012f, 2.482f, skin, true, false); B("Lining", -0.735f, 0.735f, y0, y1, 2.135f, 2.482f, skin, true, false); }
                l.signal = B("Signal", 0.965f, 0.985f, -0.09f, 0.09f, 1.75f, 1.93f, M("signal", Color.white * 0.1f, 0f, 0.4f, Color.black + new Color(0.01f, 0.01f, 0.01f)), false, false).GetComponent<Renderer>(); group = was; GameObjectUtility.SetStaticEditorFlags(l.signal.gameObject, 0); g.SetActive(true);
                float keepMore = more; more = 1f; var m = Mid(p, o); Lamp(m.x, m.z, p.z + 2.40f, 40, 2.1f, 140f, p.z, false); more = keepMore;
            }
        }

        // ------------------------------------------------------------------ light for things that move, the player, the scene
        static void Probes()
        {
            Physics.SyncTransforms(); var at = new List<Vector3>(); foreach (var r in rooms) { float sx = r.x1 - r.x0, sy = r.y1 - r.y0; int nx = Mathf.Clamp(Mathf.CeilToInt(sx / 1.7f), 2, 14), ny = Mathf.Clamp(Mathf.CeilToInt(sy / 1.7f), 2, 12); for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) for (float z = r.z + 0.25f; z < r.z + r.h - 0.1f; z += z - r.z < 2f ? 0.95f : 1.7f) { var p = F(Mathf.Lerp(r.x0 + 0.25f, r.x1 - 0.25f, i / (nx - 1f)), Mathf.Lerp(r.y0 + 0.25f, r.y1 - 0.25f, j / (ny - 1f)), z); if (!Physics.CheckSphere(root.TransformPoint(p), 0.06f, ~0, QueryTriggerInteraction.Ignore)) at.Add(p); } }
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); g.transform.SetParent(root, false); g.probePositions = at.ToArray();
        }
        static void Player(string section)
        {
            var g = new GameObject("Play"); g.SetActive(false); stage.GetComponent<SectionStage>().play = g; g.AddComponent<FacilityStage>(); g.AddComponent<HealthPlayer>(); g.AddComponent<GreyGuide>(); var feet = new GameObject("Feet").AddComponent<HealthFootsteps>(); feet.transform.SetParent(g.transform, false); const string St = "Assets/Audio/MemoryStation"; feet.walk = Files(St, "Step_Concrete_Walk_"); feet.run = Files(St, "Step_Concrete_Run_"); feet.metal = Files(St, "Step_Metal_"); feet.shoe = Files(St, "Shoe_On_Metal_0"); feet.damp = Files(St, "Wet_Damp_");
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(g.transform, false); v.isGlobal = true; v.sharedProfile = A<VolumeProfile>("Assets/Facility/Fac_Post.asset"); var k = Passes.First(q => q.b == section); var c = new GameObject("Start").AddComponent<Checkpoint>(); c.transform.SetParent(g.transform, false); c.transform.SetPositionAndRotation(root.TransformPoint(Mid(k.pb, k.ob) + Vector3.up * 0.02f), root.rotation * Quaternion.LookRotation(-V(k.ob))); c.index = 900; c.volumeSize = new Vector3(2f, 3f, 2f); c.glowRenderers = new Renderer[0];
            var player = (GameObject)PrefabUtility.InstantiatePrefab(A<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(g.transform, false); player.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(true); var ember = player.transform.Find("CameraPivot/EmberLight"); if (ember) ember.gameObject.SetActive(false);
            cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(4); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(g.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = new[] { c }; mgr.fallHeight = -14f; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>(); var snd = new GameObject("Audio").AddComponent<VanthAudio>(); snd.transform.SetParent(systems.transform, false); snd.windScale = 0f; snd.droneScale = 0f; snd.menuMusic = A<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = snd; flow.amber = null; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = c.transform.position + Vector3.up * 1.6f; flow.menuLookAt = flow.menuPosition + c.transform.forward * 4f; cam.gameObject.AddComponent<Interactor>().cam = cam;
            var tone = new GameObject("Sound_Room").AddComponent<AudioSource>(); tone.transform.SetParent(g.transform, false); tone.clip = A<AudioClip>("Assets/HealthOffice/Audio/Room_Tone.wav"); tone.loop = true; tone.playOnAwake = true; tone.volume = 0.13f; tone.spatialBlend = 0f;
        }
        static void Materials(string s)
        {
            Color w, f, a; switch (s) { case "Administration": w = new Color(0.47f, 0.44f, 0.39f); f = new Color(0.25f, 0.22f, 0.19f); a = new Color(0.62f, 0.42f, 0.20f); break; case "Plant": w = new Color(0.36f, 0.355f, 0.35f); f = new Color(0.24f, 0.235f, 0.23f); a = new Color(0.68f, 0.36f, 0.10f); break; case "Laboratories": w = new Color(0.47f, 0.49f, 0.49f); f = new Color(0.27f, 0.28f, 0.285f); a = new Color(0.16f, 0.46f, 0.55f); break; case "Examination": w = new Color(0.45f, 0.50f, 0.455f); f = new Color(0.26f, 0.29f, 0.265f); a = new Color(0.30f, 0.52f, 0.36f); break; case "Containment": w = new Color(0.40f, 0.405f, 0.415f); f = new Color(0.20f, 0.20f, 0.21f); a = new Color(0.60f, 0.13f, 0.10f); break; default: w = new Color(0.50f, 0.51f, 0.52f); f = new Color(0.29f, 0.295f, 0.31f); a = new Color(0.20f, 0.30f, 0.62f); break; }
            more = s == "Plant" || s == "Containment" ? 1.45f : 1f; wall = M("wall_" + s, w, 0f, 0.15f); floorM = M("floor_" + s, f, 0f, 0.30f); accent = M("accent_" + s, a, 0f, 0.3f); block = M("block", new Color(0.30f, 0.30f, 0.30f), 0f, 0.3f); dark = M("dark", new Color(0.075f, 0.076f, 0.08f), 0f, 0.35f); steel = M("steel", new Color(0.40f, 0.40f, 0.395f), 0.7f, 0.5f); glass = M("glass", new Color(0.55f, 0.62f, 0.62f, 0.10f), 0f, 0.9f); black = M("black", Color.black, 0f, 0f);
        }
        [MenuItem("VANTH/Facility/Build the grey version")] public static void Menu() { foreach (var n in Names) Debug.Log(Build(n)); }
        public static string Build(string section)
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) { var q = EditorSceneManager.GetSceneAt(i); if (q.isDirty && !q.path.StartsWith(Scenes)) return $"[grey] refused: '{q.name}' has unsaved changes. Nothing was touched."; }
            Directory.CreateDirectory(Scenes); rooms.Clear(); gaps.Clear(); faults.Clear(); Materials(section); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.004f, 0.0042f, 0.0046f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0f; RenderSettings.fog = false;
            stage = new GameObject("Section"); root = stage.transform; var (p, r) = Place(section); root.SetPositionAndRotation(p, r); var st = stage.AddComponent<SectionStage>(); st.title = section == "Distribution" ? "Stores and distribution" : section; group = new GameObject("Things").transform; group.SetParent(root, false);
            switch (section) { case "Administration": Administration(); break; case "Plant": Plant(); break; case "Laboratories": Laboratories(); break; case "Examination": Examination(); break; case "Containment": Containment(); break; default: Distribution(); break; }
            Locks(section); var things = group; group = new GameObject("Walls").transform; group.SetParent(root, false); Walls(); group = things; st.zones = rooms.Select(q => { var b = new Bounds(); b.SetMinMax(F(q.x0, q.y0, q.z - 2.4f), F(q.x1, q.y1, q.z + q.h)); return new SectionStage.Zone { name = q.n, note = q.note, box = b }; }).ToArray(); Probes(); Player(section);
            float floor = rooms.Where(q => !q.n.StartsWith("Lock")).Sum(q => (q.x1 - q.x0) * (q.y1 - q.y0)); EditorSceneManager.SaveScene(scene, Path(section)); AssetDatabase.SaveAssets(); return $"[grey] {section}: at ({p.x:0.0}, {p.z:0.0}) level {p.y:0.0}, turned {r.eulerAngles.y:0}, {rooms.Count(q => !q.n.StartsWith("Lock"))} rooms, {floor:0} m2, {Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Length} things, {Object.FindObjectsByType<Light>().Length} lamps on" + (faults.Count > 0 ? "\n  FAULTS: " + string.Join("\n  ", faults) : "");
        }

        // ------------------------------------------------------------------ light bake
        public static string Bake(string section, bool final)
        {
            var scene = EditorSceneManager.GetActiveScene(); if (scene.path != Path(section)) scene = EditorSceneManager.OpenScene(Path(section)); const string path = Dir + "Grey_Lighting.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.directionalityMode = LightmapsMode.NonDirectional; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapResolution = final ? 14f : 8f; s.lightmapMaxSize = 2048; s.lightmapPadding = 3; s.lightmapCompression = LightmapCompression.HighQuality; s.ao = false; s.directSampleCount = 64; s.indirectSampleCount = final ? 384 : 128; s.environmentSampleCount = 8; s.indirectScale = Bounce; s.maxBounces = 5; s.minBounces = 2; s.lightProbeSampleCountMultiplier = 2f; s.filteringMode = LightingSettings.FilterMode.Auto; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            Lightmapping.SetLightingSettingsForScene(scene, s); Lightmapping.bakeCompleted -= Baked; Lightmapping.bakeCompleted += Baked; return Lightmapping.BakeAsync() ? "bake started" : "bake REFUSED";
        }
        static void Baked() { Lightmapping.bakeCompleted -= Baked; var s = EditorSceneManager.GetActiveScene(); if (s.path.StartsWith(Scenes)) EditorSceneManager.SaveScene(s); }
    }
}
