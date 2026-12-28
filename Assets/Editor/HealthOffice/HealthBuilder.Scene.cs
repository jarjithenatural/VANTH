using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.District;
using Vanth.Health;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    public static partial class HealthBuilder
    {
        // ------------------------------------------------------------------ what Blender wrote
        [System.Serializable] class RoomRec { public string name, wing; public float x0, x1, y0, y1, h; }
        [System.Serializable] class WayRec { public string name, kind, axis; public float u0, u1, c, w, h; }
        [System.Serializable] class BoxRec { public string name; public float x0, x1, y0, y1, z0, z1; }
        [System.Serializable] class PlanRec { public RoomRec[] rooms; public WayRec[] ways; public BoxRec[] solids; }
        [System.Serializable] class ItemRec { public string part, name, gi, group; public float x, y, z, yaw, pitch, roll, scale; public int solid; }
        [System.Serializable] class LampRec { public string kind, name, wing, room; public float x, y, z, yaw, power; public int on, tone; }
        [System.Serializable] class DecalRec { public string mat, cell; public float x, y, z, dx, dy, dz, w, h, rot, fade, depth; }
        [System.Serializable] class GrilleRec { public string name, wing; public float x, y, z, yaw; }
        [System.Serializable] class PlacesRec { public ItemRec[] items; public LampRec[] lamps; public BoxRec[] solids; public DecalRec[] decals; public GrilleRec[] grilles; }

        static PlanRec plan; static PlacesRec places; static Transform world, group; static readonly Dictionary<string, GameObject> parts = new Dictionary<string, GameObject>(); static readonly Dictionary<string, List<GameObject>> named = new Dictionary<string, List<GameObject>>();
        static readonly Dictionary<Material, Material> swaps = new Dictionary<Material, Material>(); static HealthStage stage; static List<HealthLamp> lamps; static HealthLamp planLamp;
        static int Wing(string w) => w[0] - 'A';
        static GameObject Named(string n) => named.TryGetValue(n, out var l) ? l[0] : throw new System.Exception("[health] nothing is called " + n);
        static T A<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) Debug.LogWarning("[health] missing " + path); return a; }
        static AudioClip S(string n) => A<AudioClip>(Snd + n + ".wav");
        static AudioClip[] Many(string n, int count) => Enumerable.Range(1, count).Select(i => S(n + "_" + i)).ToArray();
        static AudioClip Sta(string n) => A<AudioClip>("Assets/Audio/MemoryStation/" + n + ".wav");
        static AudioClip[] Files(string dir, string start) => Directory.GetFiles(dir).Select(p => p.Replace('\\', '/')).Where(p => Path.GetFileName(p).StartsWith(start) && (p.EndsWith(".wav") || p.EndsWith(".ogg"))).OrderBy(p => p, System.StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();

        static void Load()
        {
            plan = JsonUtility.FromJson<PlanRec>(File.ReadAllText(Models + "Hea_Plan.json")); places = JsonUtility.FromJson<PlacesRec>(File.ReadAllText(Models + "Hea_Places.json")); parts.Clear(); named.Clear(); swaps.Clear(); lamps = new List<HealthLamp>();
            void From(string dir, string filter, string suffix) { foreach (var p in Directory.GetFiles(dir, filter)) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshFilter>(true)) parts[f.name + suffix] = f.gameObject; }
            From(Models, "*.fbx", ""); From("Assets/PostArtifact/Station/Models/", "*.fbx", "@Sta"); From("Assets/District/Models/", "District_Props.fbx", "@Dis");
        }
        /// Station and district things keep their look, but are drawn with this building's shader, so that their light can go out with the lamps.
        static Material Swap(Material m)
        {
            if (!m || AssetDatabase.GetAssetPath(m).StartsWith(Root)) return m; if (swaps.TryGetValue(m, out var s)) return s; int cut = m.name.IndexOf("_P_"); if (cut > 0 && m.name.StartsWith("Dis")) { var own = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Hea" + m.name.Substring(cut) + ".mat"); if (own) return swaps[m] = own; }
            if (m.shader.name != "VANTH/Station Surface") return swaps[m] = m; string p = Mats + "HeaS_" + m.name.Substring(4) + ".mat"; s = AssetDatabase.LoadAssetAtPath<Material>(p); bool made = !s; if (made) s = new Material(m); else s.CopyPropertiesFromMaterial(m); s.shader = Shader.Find("VANTH/Health Surface"); s.shaderKeywords = m.shaderKeywords; if (made) AssetDatabase.CreateAsset(s, p); else EditorUtility.SetDirty(s); return swaps[m] = s;
        }

        // ------------------------------------------------------------------ placing (everything in the plan's own metres)
        static Transform Group(string n, Transform under = null) { var g = new GameObject(n).transform; g.SetParent(under ? under : world, false); group = g; return g; }
        static Quaternion Turn(float yaw, float pitch = 0f, float roll = 0f) => Quaternion.Euler(0f, -yaw, 0f) * Quaternion.AngleAxis(-pitch, Vector3.right) * Quaternion.AngleAxis(-roll, Vector3.forward);
        static Vector3 L(float x, float y, float z) => new Vector3(x, z, y);
        static Vector3 W(float x, float y, float z) => HealthStage.World(x, y, z);
        static Vector3 WDir(float x, float y, float z) => new Vector3(-x, z, -y);
        static Bounds Zone(float x0, float x1, float y0, float y1, float z0 = -0.5f, float z1 = 4f) { var b = new Bounds(); b.SetMinMax(Vector3.Min(W(x0, y0, z0), W(x1, y1, z1)), Vector3.Max(W(x0, y0, z0), W(x1, y1, z1))); return b; }

        /// A copy of another level's mesh with room for baked light; the original stays as it is.
        static Mesh WithLightUv(Mesh from)
        {
            string p = Models + "Lit_" + from.name.Replace('@', '_') + ".asset"; var m = Object.Instantiate(from); m.name = Path.GetFileNameWithoutExtension(p); Unwrapping.GenerateSecondaryUVSet(m, new UnwrapParam { angleError = 0.08f, areaError = 0.15f, hardAngle = 60f, packMargin = 0.02f });
            var had = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (had) { EditorUtility.CopySerialized(m, had); return had; } AssetDatabase.CreateAsset(m, p); return m;
        }
        static GameObject Single(string part, Transform parent, string gi)
        {
            if (!parts.TryGetValue(part, out var src)) { Debug.LogError("[health] no part " + part); return new GameObject("MISSING_" + part); }
            var g = new GameObject(part); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = src.GetComponent<MeshFilter>().sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = src.GetComponent<MeshRenderer>().sharedMaterials.Select(Swap).ToArray(); r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; bool map = gi == "map"; if (map && g.GetComponent<MeshFilter>().sharedMesh.uv2.Length == 0) g.GetComponent<MeshFilter>().sharedMesh = WithLightUv(g.GetComponent<MeshFilter>().sharedMesh); r.lightProbeUsage = map ? LightProbeUsage.Off : LightProbeUsage.BlendProbes;
            if (gi == "none") GameObjectUtility.SetStaticEditorFlags(g, 0); else { GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic); r.receiveGI = map ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; r.scaleInLightmap = 1f; r.stitchLightmapSeams = true; } return g;
        }
        static GameObject Put(string part, float x, float y, float z, float yaw, string gi = "probe", string name = null, float pitch = 0f, float roll = 0f, float scale = 1f)
        {
            string s = part.EndsWith("@Sta") || part.EndsWith("@Dis") || part.EndsWith("@Fac") ? part.Substring(part.Length - 4) : "", bare = s == "" ? part : part.Substring(0, part.Length - 4); GameObject g; string near = bare.EndsWith("_LOD0") ? bare.Substring(0, bare.Length - 5) : bare;
            if (parts.ContainsKey(near + "_LOD0" + s) && parts.ContainsKey(near + "_LOD1" + s))
            {
                g = new GameObject(near); g.transform.SetParent(group, false); var a = Single(near + "_LOD0" + s, g.transform, gi); var b = Single(near + "_LOD1" + s, g.transform, gi); var l = g.AddComponent<LODGroup>(); l.fadeMode = LODFadeMode.CrossFade; l.animateCrossFading = true; l.SetLODs(new[] { new LOD(0.085f, new Renderer[] { a.GetComponent<Renderer>() }), new LOD(0.0001f, new Renderer[] { b.GetComponent<Renderer>() }) }); l.RecalculateBounds();
            }
            else g = Single(part, group, gi);
            g.transform.localPosition = L(x, y, z); g.transform.localRotation = Turn(yaw, pitch, roll); g.transform.localScale = Vector3.one * scale; string n = name ?? near; g.name = n; if (!named.TryGetValue(n, out var list)) named[n] = list = new List<GameObject>(); list.Add(g); return g;
        }
        /// A part on another one, in that one's own metres (x right, y up, z into the wall).
        static Transform On(string part, Transform on, Vector3 at, string gi = "probe", string name = null) { var keep = group; var g = Single(part, on, gi); group = keep; g.transform.localPosition = at; g.transform.localRotation = Quaternion.identity; if (name != null) g.name = name; return g.transform; }
        static Transform Pivot(string n, Transform on, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(on, false); t.localPosition = at; return t; }
        static void Solid(BoxRec b) { var g = new GameObject("Solid_" + b.name); g.transform.SetParent(group, false); g.transform.localPosition = L((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2, (b.z0 + b.z1) / 2); g.AddComponent<BoxCollider>().size = new Vector3(b.x1 - b.x0, b.z1 - b.z0, b.y1 - b.y0); }
        static Bounds MeshBox(GameObject g) { bool first = true; var b = new Bounds(); foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { var q = f.sharedMesh.bounds; if (first) { b = q; first = false; } else b.Encapsulate(q); } return b; }

        static void Shell()
        {
            Group("Shell"); foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Hea_Shell.fbx").GetComponentsInChildren<MeshFilter>(true)) { var g = Single(f.name, group, "map"); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic); g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided; }
            Group("Solids"); foreach (var s in plan.solids) Solid(s); foreach (var s in places.solids) Solid(s);
        }
        static readonly Dictionary<string, (int sound, float kilos, float grip)> Light = new Dictionary<string, (int, float, float)> { ["Loose_Suitcase"] = (3, 6f, 0.6f), ["Suitcase"] = (3, 7f, 0.6f), ["Loose_Wheelchair"] = (4, 16f, 0.12f), ["Prop_CardBox"] = (1, 3f, 0.6f), ["Prop_Toolbox"] = (5, 7f, 0.6f) };
        static void Things()
        {
            var things = Group("Things"); var ducts = Group("Ducts"); int physics = 0;
            foreach (var i in places.items)
            {
                group = i.group == "Ducts" ? ducts : things; string gi = i.solid >= 2 ? "none" : i.gi; var g = Put(i.part, i.x, i.y, i.z, i.yaw, gi, i.name, i.pitch, i.roll, i.scale <= 0f ? 1f : i.scale); if (i.solid == 0) continue;
                if (i.solid == 1) { var b = MeshBox(g); var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; continue; }
                foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = StationPlayer.LooseLayer; var mesh = g.GetComponentsInChildren<MeshFilter>().OrderByDescending(f => f.sharedMesh.vertexCount).Last().sharedMesh; var hull = g.AddComponent<MeshCollider>(); hull.convex = true; hull.sharedMesh = mesh; var body = g.AddComponent<Rigidbody>(); body.interpolation = RigidbodyInterpolation.Interpolate; physics++;
                if (i.solid == 2) { body.mass = i.part.Contains("Leather") ? 14f : i.part.Contains("Barrel") ? 22f : 8f; body.linearDamping = 0.4f; body.angularDamping = 1.6f; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; g.AddComponent<LooseChair>(); }
                else { var k = Light.FirstOrDefault(q => i.part.StartsWith(q.Key)).Value; if (k.kilos <= 0f) k = (3, 5f, 0.6f); body.mass = k.kilos; body.isKinematic = true; var t = g.AddComponent<LooseThing>(); t.sound = k.sound; t.grip = k.grip; }
            }
            Debug.Log($"[health] {places.items.Length} things, {physics} can be pushed");
        }

        // ------------------------------------------------------------------ lamps: what is seen, what is baked, what is dimmed
        static void AreaLight(string n, Vector3 at, Vector3 dir, Vector3 up, float w, float h, Color c, float power) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(group, false); l.type = LightType.Rectangle; l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, up)); l.areaSize = new Vector2(w, h); l.color = c; l.intensity = power; l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.range = 25f; l.bounceIntensity = 1f; }
        static void BulbLight(string n, Vector3 at, Color c, float power, float range, float radius, Vector3? dir = null, float angle = 120f) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(group, false); l.type = dir.HasValue ? LightType.Spot : LightType.Point; l.transform.position = at; if (dir.HasValue) { l.transform.rotation = Quaternion.LookRotation(dir.Value); l.spotAngle = angle; l.innerSpotAngle = angle * 0.4f; } l.color = c; l.intensity = power; l.range = range; l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.Soft; l.shapeRadius = radius; }
        public static float TubePower = 60f, OpalPower = 17f, CagePower = 3.4f, DeskPower = 3.2f, PlanPower = 26f;
        static void Lamps()
        {
            Group("Lamps"); var rooms = plan.rooms.Select(r => r.name).ToList(); float nearest = 1e9f; HealthLamp last = null;
            foreach (var l in places.lamps)
            {
                string face = l.kind == "tube" ? "Lamp_Tubes" : l.kind == "opal" ? "Lamp_OpalGlass" : l.kind == "cage" ? "Lamp_CageBulb" : null, body = l.kind == "tube" ? "Lamp_Tube" : l.kind == "opal" ? "Lamp_Opal" : l.kind == "cage" ? "Lamp_Cage" : null, lit = l.kind == "opal" ? "Hea_opal" : l.kind == "tube" || l.kind == "plan" ? "Hea_tube" : l.kind == "desk" ? "Hea_glassg" : "Hea_bulb"; GameObject seen, g; int slot = 0;
                if (body != null) { g = Put(body, l.x, l.y, l.z, l.yaw, "none", l.name); GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic); seen = On(face, g.transform, Vector3.zero, "none").gameObject; GameObjectUtility.SetStaticEditorFlags(seen, StaticEditorFlags.ReflectionProbeStatic); }
                else
                {
                    seen = l.kind == "plan" ? Named("Plan_Tube") : named["Lamp_Desk"].OrderBy(q => (q.transform.localPosition - L(l.x, l.y, l.z)).sqrMagnitude).First(); g = new GameObject(l.name); g.transform.SetParent(group, false); g.transform.localPosition = L(l.x, l.y, l.z); GameObjectUtility.SetStaticEditorFlags(seen, StaticEditorFlags.ReflectionProbeStatic); seen.GetComponent<MeshRenderer>().lightProbeUsage = LightProbeUsage.BlendProbes;
                }
                var r = seen.GetComponent<MeshRenderer>(); var ms = r.sharedMaterials; slot = System.Array.FindIndex(ms, m => m && m.name.StartsWith(lit)); if (slot < 0) { Debug.LogWarning($"[health] lamp {l.name}: no {lit} on {seen.name}: {string.Join(",", ms.Select(m => m ? m.name : "-"))}"); slot = 0; } if (l.on == 1) { ms[slot] = A<Material>(Mats + (l.kind == "desk" ? "Hea_shade" : lit + l.tone) + ".mat"); r.sharedMaterials = ms; }
                var h = g.AddComponent<HealthLamp>(); h.room = rooms.IndexOf(l.room); h.wing = Wing(l.wing); h.power = l.power * (l.kind == "opal" ? 1.2f : l.kind == "desk" || l.kind == "plan" ? 0.35f : l.kind == "cage" ? 0.7f : 1f); h.face = r; h.slot = slot; h.dead = l.on == 0; h.sick = l.name.Contains("Sick"); if (l.on == 1) h.glow = ms[slot].GetColor("_EmissionColor"); lamps.Add(h); if (l.on == 0) continue;
                var c = Tones[l.tone]; var at = W(l.x, l.y, l.z); var front = g.transform.TransformDirection(Vector3.back); var side = g.transform.TransformDirection(Vector3.right);
                switch (l.kind)
                {
                    case "tube": AreaLight("L_" + l.name, at + Vector3.down * 0.095f, Vector3.down, Vector3.Cross(Vector3.down, side), 1.22f, 0.16f, c, TubePower * l.power); break;
                    case "opal": AreaLight("L_" + l.name, at + Vector3.down * 0.11f, Vector3.down, front, 1.30f, 1.30f, c, OpalPower * l.power); if (Vector2.Distance(new Vector2(l.x, l.y), new Vector2(7f, 7f)) < nearest) { nearest = Vector2.Distance(new Vector2(l.x, l.y), new Vector2(7f, 7f)); last = h; } break;
                    case "cage": BulbLight("L_" + l.name, at + front * 0.16f, c, CagePower * l.power, 11f, 0.06f); break;
                    case "desk": BulbLight("L_" + l.name, at + Vector3.down * 0.03f, c, DeskPower * l.power * 2f, 6f, 0.05f, Vector3.down, 126f); break;
                    case "plan": AreaLight("L_" + l.name, at + front * 0.02f + Vector3.down * 0.02f, (Vector3.down * 0.95f - front * 0.55f).normalized, side, 0.03f, 1.55f, c, PlanPower * l.power * 2f); planLamp = h; break;
                }
            }
            if (last) last.name = "Hall_Last"; Debug.Log("[health] " + lamps.Count(q => !q.dead) + " of " + lamps.Count + " lamps burn, the last in the hall at " + (last ? HealthStage.Plan(last.transform.position).ToString() : "-"));
        }

        static void Marks()
        {
            Group("Marks"); foreach (var d in places.decals)
            {
                var dir = WDir(d.dx, d.dy, d.dz).normalized; var up = Mathf.Abs(dir.y) > 0.5f ? Quaternion.AngleAxis(d.rot, Vector3.up) * Vector3.forward : Quaternion.AngleAxis(d.rot, dir) * Vector3.up; var p = new GameObject("Decal_" + d.mat).AddComponent<DecalProjector>(); p.transform.SetParent(group, false); p.transform.SetPositionAndRotation(W(d.x, d.y, d.z) - dir * d.depth * 0.5f, Quaternion.LookRotation(dir, up));
                Rect uv = new Rect(0, 0, 1, 1); if (d.cell != "") { var c = Cell("marks", d.cell); uv = new Rect(c.x / 2048f, 1f - (c.y + c.height) / 1548f, c.width / 2048f, c.height / 1548f); } p.material = A<Material>(d.mat.StartsWith("Sta_") ? StaMats + d.mat + ".mat" : Mats + "Hea_D_Marks.mat"); p.size = new Vector3(d.w, d.h, d.depth * 1.6f); p.pivot = new Vector3(0, 0, d.depth * 0.5f); p.uvScale = uv.size; p.uvBias = uv.position; p.fadeFactor = d.fade; p.drawDistance = 40f;
            }
        }
        static Dictionary<string, Rect> cells;
        /// A cell of the sheets, in points of 2048, as the drawing script wrote it.
        static Rect Cell(string sheet, string name)
        {
            if (cells == null) { cells = new Dictionary<string, Rect>(); string at = ""; var text = File.ReadAllText("ArtSource/Blender/HealthOffice/hcells.json"); foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "\"([^\"]+)\"\\s*:\\s*(\\{|\\[\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)\\s*,\\s*([-\\d.]+)\\s*\\])")) { if (m.Groups[2].Value == "{") { at = m.Groups[1].Value; continue; } float F(int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture); cells[at + "/" + m.Groups[1].Value] = new Rect(F(3), F(4), F(5), F(6)); } }
            return cells.TryGetValue(sheet + "/" + name, out var r) ? r : throw new System.Exception("[health] no cell " + sheet + "/" + name);
        }
        static Rect Uv(Rect c) => new Rect(c.x / 2048f, 1f - (c.y + c.height) / 2048f, c.width / 2048f, c.height / 2048f);

        // ------------------------------------------------------------------ light probes and reflections
        static void Probes()
        {
            Group("Probes"); Physics.SyncTransforms(); var at = new List<Vector3>();
            foreach (var r in plan.rooms)
            {
                float step = r.name == "Hall" ? 1.9f : 1.25f; int nx = Mathf.Max(1, Mathf.RoundToInt((r.x1 - r.x0 - 0.5f) / step)), ny = Mathf.Max(1, Mathf.RoundToInt((r.y1 - r.y0 - 0.5f) / step)); var hs = new List<float> { 0.2f, 1.05f, 1.9f, r.h - 0.42f }; if (r.h > 4f) hs.Insert(3, 2.9f);
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= ny; j++) foreach (var h in hs) { var p = W(Mathf.Lerp(r.x0 + 0.25f, r.x1 - 0.25f, i / (float)nx), Mathf.Lerp(r.y0 + 0.25f, r.y1 - 0.25f, j / (float)ny), h); if (!Physics.CheckSphere(p, 0.08f, ~0, QueryTriggerInteraction.Ignore)) at.Add(p); }
            }
            foreach (var w in plan.ways) if (w.kind != "lift") foreach (var h in new[] { 0.3f, 1.2f, 1.95f }) foreach (var u in new[] { w.u0 - 0.12f, (w.u0 + w.u1) / 2, w.u1 + 0.12f }) at.Add(w.axis == "x" ? W(u, w.c, h) : W(w.c, u, h));
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); g.transform.SetParent(stage.transform, false); g.probePositions = at.ToArray();
            void Refl(string n, float x0, float x1, float y0, float y1, float h, int importance = 1, int size = 256, float cx = -999f, float cy = -999f, float blend = 0.4f)
            {
                var p = new GameObject("Reflection_" + n).AddComponent<ReflectionProbe>(); p.transform.SetParent(group, false); var b = Zone(x0, x1, y0, y1, -0.02f, h); p.transform.position = W(cx > -900f ? cx : (x0 + x1) / 2, cy > -900f ? cy : (y0 + y1) / 2, 1.55f); p.mode = ReflectionProbeMode.Baked; p.resolution = size; p.hdr = true; p.boxProjection = true; b.Expand(blend * 2f); p.center = b.center - p.transform.position; p.transform.rotation = Quaternion.identity; p.size = b.size; p.importance = importance; p.blendDistance = blend; p.nearClipPlane = 0.05f; p.farClipPlane = 45f; p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = Color.black; p.shadowDistance = 0;
            }
            Refl("Hall", 4, 20, 0, 14, 5.2f, 1, 512, 11.2f, 6.2f); Refl("Stair", 8, 16, -4.2f, -0.4f, 5.2f); Refl("CorrB1", 20.4f, 32, 9, 12, 2.85f, 1, 512); Refl("CorrB2", 32, 43.4f, 9, 12, 2.85f, 1, 512, 38f, 10.6f); Refl("CorrB3", 45.7f, 55.8f, 9, 12, 2.85f, 1, 512, 50.6f, 10.6f); Refl("Registry", 20.4f, 27, 12.3f, 18, 2.85f, 2, 256, 23.7f, 14.2f, 0.2f); Refl("Director", 34, 41, 12.3f, 18, 2.85f, 2, 256, 39.4f, 14.6f, 0.2f); Refl("Conf", 41.3f, 48, 12.3f, 18, 2.85f, 2, 256, 47.0f, 13.6f, 0.2f); Refl("Tube", 48.3f, 55.8f, 12.3f, 18, 2.85f, 2, 256, 51.6f, 15f, 0.2f);
            Refl("Archive1", 20.4f, 27.6f, -6, 6, 3.4f, 1, 256, 24f, 2.8f); Refl("Archive2", 27.6f, 34, -6, 6, 3.4f, 1, 256, 31f, 2.8f); Refl("Reading", 34.3f, 40, -6, 6, 3f, 2, 256, 37.2f, 0.4f, 0.2f); Refl("CorrD1", 40.4f, 48, -2, 1, 3.1f); Refl("CorrD2", 48, 56, -2, 1, 3.1f); Refl("PassD", 40.4f, 43.6f, 1, 8.6f, 3.1f); Refl("Plant", 40.4f, 51, -10, -2.3f, 4.4f, 2, 256, 45.2f, -6f, 0.2f);
            Refl("CorrE1", 56.2f, 66, 9, 12, 2.85f, 1, 512); Refl("CorrE2", 66, 76, 9, 12, 2.85f, 1, 512); Refl("Lab1", 56.2f, 64, 12.3f, 18, 2.85f, 2, 256, 60.4f, 16.0f, 0.2f); Refl("Lab2", 64.3f, 72, 12.3f, 18, 2.85f, 2, 256, 69.4f, 14.2f, 0.2f); Refl("Niche", 67, 71, 4, 8.7f, 2.85f, 2, 128, 69f, 6.6f, 0.2f); Refl("CorrF1", 76.4f, 79.4f, 3, 12, 2.6f, 1, 512); Refl("CorrF2", 76.4f, 79.4f, -4.6f, 3, 2.6f, 1, 256); Refl("CorrF3", 76.4f, 79.4f, -13, -4.6f, 2.6f, 1, 256); Refl("Room6", 71, 76.1f, -12, -7.2f, 2.6f, 2, 128, 74.2f, -10.2f, 0.2f); Refl("Cold", 72.6f, 83, -20.4f, -13.4f, 3f, 2, 512, 77.8f, -16.6f, 0.2f);
            Debug.Log("[health] " + at.Count + " light probes");
        }

        // ------------------------------------------------------------------ light
        const string LightPath = Root + "Hea_Lighting.lighting";
        public static string StartBake(bool final)
        {
            var scene = EditorSceneManager.GetActiveScene(); if (scene.path != HealthStage.ScenePath) return "[health] open the building's scene first"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightPath); if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, LightPath); }
            s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.directionalityMode = LightmapsMode.CombinedDirectional; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapResolution = final ? 30f : 10f; s.lightmapMaxSize = 2048; s.lightmapPadding = 4; s.lightmapCompression = LightmapCompression.HighQuality; s.ao = false; s.directSampleCount = final ? 128 : 32; s.indirectSampleCount = final ? 768 : 128; s.environmentSampleCount = 16; s.maxBounces = 5; s.minBounces = 2; s.lightProbeSampleCountMultiplier = 4f; s.prioritizeView = false; s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1f; s.indirectScale = 1f; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
            Lightmapping.SetLightingSettingsForScene(scene, s); Lightmapping.ClearLightingDataAsset(); Lightmapping.bakeCompleted -= AfterBake; Lightmapping.bakeCompleted += AfterBake; return Lightmapping.BakeAsync() ? "bake started" : "bake REFUSED";
        }
        static void AfterBake() { Lightmapping.bakeCompleted -= AfterBake; if (EditorSceneManager.GetActiveScene().path == HealthStage.ScenePath) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); }
        public static string BakeState() { if (Lightmapping.isRunning) return $"running {Lightmapping.buildProgress:0.00}"; var maps = LightmapSettings.lightmaps; return $"idle, {maps.Length} maps, probes {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}"; }
    }
}
