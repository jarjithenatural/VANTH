using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Parkour.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Carry;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.District;
using Vanth.Flow;
using Vanth.Health;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    public static partial class HealthBuilder
    {
        static readonly Color Amber = new Color(1f, 0.56f, 0.16f), Battery = new Color(0.62f, 1f, 0.70f);
        static HauntDirector director; static HealthFootsteps feet; static HealthFinale finale; static HealthSound sound; static HealthTalk talk;

        static ThrowLever Lever(Transform on, Vector3 axis, string part, Vector3 mesh, float down, bool bothWays, float hand, string verb)
        {
            var g = new GameObject("Lever").transform; g.SetParent(on, false); g.localPosition = axis; var arm = Pivot("Arm", g, Vector3.zero); On(part, arm, mesh, "none"); var f = Pivot("Focus", g, new Vector3(0f, hand, -0.05f)); var l = g.gameObject.AddComponent<ThrowLever>(); l.focus = f; l.reach = 2.3f; l.movers = new[] { new ThrowLever.Mover { what = arm, off = Vector3.zero, on = new Vector3(down, 0f, 0f) } }; l.seconds = 0.45f; l.bothWays = bothWays; l.refusal = 0.22f; l.verb = l.verbBack = verb; l.throwClip = Sta("Power/Lever_Throw"); l.backClip = Sta("Power/Lever_Back"); l.refuseClip = Sta("Power/Lever_Refuse"); return l;
        }
        static Transform Side(string n, Transform on, Vector3 at, float yaw) { var t = new GameObject(n).transform; t.SetParent(on, false); t.position = world.TransformPoint(at); t.rotation = world.rotation * Turn(yaw); return t; }

        // Six doors between the wings, and each opens in its own way. Local -z is the front, x runs along the wall, the origin is the middle of the opening.
        static Transform Gate(string n, string frame, float yaw)
        {
            var w = plan.ways.First(q => q.name == n); bool x = w.axis == "x"; float mid = (w.u0 + w.u1) / 2; var d = new GameObject((n == "EF" ? "AirDoor_" : "Door_") + n).transform; d.SetParent(group, false); d.localPosition = x ? L(mid, w.c, 0f) : L(w.c, mid, 0f); d.localRotation = Turn(yaw); On(frame, d, Vector3.zero, "map"); return d;
        }
        static Transform AirLeaf(Transform d) { var leaf = On("Air_Leaf", d, Vector3.zero, "probe", "Leaf"); GameObjectUtility.SetStaticEditorFlags(leaf.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic); Box(leaf, new Vector3(0f, 1.15f, 0f), new Vector3(1.47f, 2.30f, 0.14f)); return leaf; }
        static void Box(Transform t, Vector3 at, Vector3 size) { var c = t.gameObject.AddComponent<BoxCollider>(); c.center = at; c.size = size; }
        static AudioClip Creak(int i) => A<AudioClip>("Assets/Audio/Citadel/Ambience/Creak_Kenney_creak" + i + ".ogg");
        /// A pair of leaves on hinges in the opening; the right one is the same part turned round, or its own mirror.
        static PushDoor Pair(Transform d, string left, string right, float z)
        {
            var p = d.gameObject.AddComponent<PushDoor>(); p.leaves = new PushDoor.Leaf[2]; for (int i = 0; i < 2; i++) { float side = i == 0 ? 1f : -1f; var h = Pivot("Hinge_" + i, d, new Vector3(-0.722f * side, 0f, z)); var g = On(i == 0 ? left : right, h, Vector3.zero, "probe"); if (left == right && i == 1) g.localRotation = Quaternion.Euler(0f, 180f, 0f); GameObjectUtility.SetStaticEditorFlags(g.gameObject, StaticEditorFlags.ContributeGI); Box(h, new Vector3(0.356f * side, 1.12f, 0f), new Vector3(0.70f, 2.2f, 0.055f)); var r = h.gameObject.AddComponent<Rigidbody>(); r.isKinematic = true; p.leaves[i] = new PushDoor.Leaf { hinge = h, side = side }; }
            p.shut = S("Door_Thud"); p.hit = S("Door_Thud"); p.latch = Sta("Power/Lever_Throw"); return p;
        }
        static void AirDoors()
        {
            Group("AirDoors"); var creaks = new[] { Creak(1), Creak(2), Creak(3) };
            // Hall to Records: heavy red fire doors. Walk against them; they fall shut again behind you
            var ac = Pair(Gate("AC", "Swing_Frame", 90f), "Door_Fire", "Door_Fire", 0f); ac.back = 17f; ac.creaks = creaks; ac.creakPitch = 0.62f; ac.creakVolume = 0.42f;
            // Records to Plant: a fire door that is wound up by hand, from either side
            {
                var d = Gate("CD", "Air_Frame", 90f); var c = d.gameObject.AddComponent<CrankDoor>(); c.leaf = AirLeaf(d); c.teeth = Files("Assets/Audio/MemoryStation/Power", "Detent_"); c.caught = Sta("Power/Lever_Throw"); c.down = S("Door_Slam"); c.handles = new CrankHandle[2];
                for (int i = 0; i < 2; i++) { var b = Pivot("Crank_" + i, d, i == 0 ? new Vector3(1.27f, 1.12f, -0.2f) : new Vector3(-1.27f, 1.12f, 0.2f)); if (i == 1) b.localRotation = Quaternion.Euler(0f, 180f, 0f); On("Crank_Box", b, Vector3.zero, "map"); var arm = Pivot("Arm", b, Vector3.zero); On("Crank_Handle", arm, Vector3.zero, "none"); var h = b.gameObject.AddComponent<CrankHandle>(); h.door = c; h.arm = arm; h.turns = i == 0 ? 1f : -1f; h.reach = 2.2f; h.focus = Pivot("Focus", b, new Vector3(0f, 0f, -0.24f)); c.handles[i] = h; Box(Pivot("Solid", b, Vector3.zero), new Vector3(0f, 0f, -0.07f), new Vector3(0.34f, 0.42f, 0.14f)); }
            }
            // Plant to Administration: barred from this side with a beam
            {
                var d = Gate("DB", "Swing_Frame", 0f); On("Bar_Hooks", d, Vector3.zero, "map"); var p = Pair(d, "Door_Bar_L", "Door_Bar_R", -0.195f); p.low = 0f; p.high = 86f; p.start = 0f; p.openFrom = 112; p.give = 70f; p.creaks = creaks; p.creakPitch = 0.5f; p.creakVolume = 0.5f;
                var bar = new GameObject("Bar").AddComponent<DoorBar>(); bar.transform.SetParent(d, false); bar.door = p; bar.beam = On("Bar_Beam", bar.transform, new Vector3(0f, 1.07f, -0.32f), "none"); bar.lies = new Vector3(-1.30f, 0.045f, -1.55f); bar.turned = new Vector3(90f, 93f, 0f); bar.lift = Sta("Power/Lever_Back"); bar.fall = Sta("Power/Transfer_Throw"); bar.reach = 2.3f; bar.focus = Pivot("Focus", bar.transform, new Vector3(0f, 1.10f, -0.42f));
            }
            // Administration to Hall: a way out with a bar across it; from the hall there is nothing to hold
            {
                var d = Gate("AB", "Swing_Frame", 90f); var p = Pair(d, "Door_Out_L", "Door_Out_R", 0f); p.low = 0f; p.high = 87f; p.thrown = true; p.id = "AB"; p.creaks = creaks; p.creakPitch = 0.8f; p.creakVolume = 0.45f; p.bars = new[] { On("Out_Bar_L", p.leaves[0].hinge, Vector3.zero, "probe"), On("Out_Bar_R", p.leaves[1].hinge, Vector3.zero, "probe") };
            }
            // Administration to Laboratories: a motor without current. There is one fuse, and the corridor's lamps hang on it
            {
                var d = Gate("BE", "Air_Frame", 90f); var box = Named("Fuse_Box"); var f = box.AddComponent<FuseDoor>(); f.leaf = AirLeaf(d); f.fuse = On("Fuse", box.transform, new Vector3(-0.115f, 1.39f, 0f), "probe"); f.other = new Vector3(0.115f, 1.39f, 0f); f.motor = Pivot("Motor", d, new Vector3(0f, 2.5f, 0.35f)); f.reach = 2.2f; f.focus = Pivot("Focus", box.transform, new Vector3(0f, 1.39f, -0.10f)); f.pull = Sta("Power/Lever_Back"); f.plug = Sta("Power/Contactor"); f.start = Sta("Power/Relay_02"); f.run = Sta("Power/Lift_Motor"); f.stop = Sta("Power/Lever_Throw");
            }
            // Laboratories to Isolation: the only door that air holds shut
            {
                var w = plan.ways.First(q => q.name == "EF"); var d = Gate("EF", "Air_Frame", 90f); var a = d.gameObject.AddComponent<AirDoor>(); a.a = Wing("E"); a.b = Wing("F"); a.leaf = AirLeaf(d); a.lift = S("Door_Lift"); a.slam = S("Door_Slam"); a.refuse = S("Door_Refuse");
                for (int s = 0; s < 2; s++)
                {
                    var h = Side("Side_" + w.name[s], d, L(s == 0 ? w.u0 : w.u1, w.c + (s == 0 ? -1.2f : 1.2f), 0f), s == 0 ? 270f : 90f); var dial = Pivot("Dial", h, new Vector3(0f, 1.52f, 0f)); On("Air_Gauge", dial, Vector3.zero, "probe"); On("Air_GaugeGlass", dial, Vector3.zero, "none");
                    a.needles[s * 2] = On("Air_NeedleA", dial, Vector3.zero, "none"); a.needles[s * 2 + 1] = On("Air_NeedleB", dial, Vector3.zero, "none"); On("Air_LeverBase", h, new Vector3(0f, 1.08f, 0f), "probe"); a.levers[s] = Lever(h, new Vector3(0f, 1.08f, -0.075f), "Air_Lever", new Vector3(0f, 0f, 0.075f), -150f, false, 0.22f, "act.pull"); a.levers[s].bothWays = true;
                }
            }
        }
        /// After the lamps are there: which of them hang on the fuse.
        static void FuseLamps() { int b = plan.rooms.ToList().FindIndex(r => r.name == "CorrB"); Object.FindAnyObjectByType<FuseDoor>().lamps = lamps.Where(l => l.room == b && !l.dead && HealthStage.Plan(l.transform.position).x > 46.5f).ToArray(); }
        static void Cabinets()
        {
            foreach (var w in "EF")
            {
                var g = Named("Cabinet_" + w); var c = g.AddComponent<AirCabinet>(); c.wing = w - 'A'; c.fill = S("Air_Fill"); c.release = S("Air_Release"); for (int i = 0; i < 6; i++) { var j = On("Air_Jewel", g.transform, new Vector3(-0.265f + i * 0.106f, 1.472f, -0.215f), "none", "Jewel_" + (char)('A' + i)); var l = j.gameObject.AddComponent<SignalLamp>(); l.lens = j.GetComponent<Renderer>(); l.color = Amber; l.glow = 7f; c.lamps[i] = l; }
                c.needle = On("Air_CabNeedle", g.transform, new Vector3(0.225f, 1.30f, -0.220f), "none"); c.lever = Lever(g.transform, new Vector3(0f, 1.12f, -0.257f), "Air_CabLever", new Vector3(0f, 0f, 0.035f), -140f, true, 0.12f, "act.pull");
            }
        }
        /// Wheels that are only there to be seen are grey. Red ones can be turned.
        static void Grey(Transform wheel) { foreach (var r in wheel.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "Hea_wheel" ? A<Material>(Mats + "Hea_grey.mat") : m).ToArray(); }
        static void Wheels()
        {
            // the wheels in the machine room are only looked at; the low one in the niche can be turned
            foreach (var n in new[] { "Riser_A", "Riser_B", "Riser_C", "Riser_D", "Riser_E", "Riser_F" }) { var r = named[n].First(q => n != "Riser_D" || HealthStage.Plan(q.transform.position).y < -5f); Grey(On("Wheel", r.transform, new Vector3(0f, 1.195f, -0.335f), "probe")); if (n == "Riser_E") On("Chain", r.transform, new Vector3(0f, 1.195f, -0.335f), "probe"); }
            var low = Named("Riser_B_low"); var a = low.AddComponent<AirWheel>(); a.wing = 1; a.wheel = On("Wheel", low.transform, new Vector3(0f, 1.195f, -0.335f), "none"); a.turn = S("Wheel_Turn"); a.loose = S("Wheel_Loose"); a.reach = 2.2f; a.focus = Pivot("Focus", low.transform, new Vector3(0f, 1.195f, -0.36f));
        }
        static void Doors()
        {
            Group("Doors"); void Leaf(string part, Transform frame, Vector3 hinge, float angle, string clip, bool wood, Vector3 hand, Vector3 box, Vector3 size)
            {
                var d = new GameObject("Door"); d.transform.SetParent(frame, false); var p = Pivot("Leaf", d.transform, hinge); On(part, p, Vector3.zero, "probe"); GameObjectUtility.SetStaticEditorFlags(p.GetChild(0).gameObject, StaticEditorFlags.ContributeGI); var c = p.gameObject.AddComponent<BoxCollider>(); c.center = box; c.size = size; var s = d.AddComponent<SwingDoor>(); s.leaves = new[] { p }; s.angles = new[] { angle }; s.seconds = wood ? 1.5f : 1.9f; s.reach = 2.2f; s.focus = Pivot("Focus", d.transform, hand); s.openClip = clip.StartsWith("Assets/") ? A<AudioClip>(clip) : clip == "380" ? Sta("Door_380_Open") : S(clip);
            }
            // three rooms whose doors stand ajar: they give way to the body and stay where they are left
            foreach (var n in new[] { "D_Registry", "D_Director", "D_Lab1" })
            {
                bool steel = n == "D_Lab1"; var d = new GameObject("Door").transform; d.SetParent(Named("Frame_" + n).transform, false); var h = Pivot("Leaf", d, new Vector3(-0.502f, 0f, 0.16f)); var g = On(steel ? "Door_Steel" : "Door_Wood", h, Vector3.zero, "probe"); GameObjectUtility.SetStaticEditorFlags(g.gameObject, StaticEditorFlags.ContributeGI); Box(h, new Vector3(0.5f, 1.05f, 0f), new Vector3(1f, 2.08f, 0.06f)); h.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                var p = d.gameObject.AddComponent<PushDoor>(); p.leaves = new[] { new PushDoor.Leaf { hinge = h, side = 1f } }; p.width = 1f; p.start = n == "D_Director" ? 21f : 14f; p.low = 10f; p.high = 104f; p.keep = 58f; p.give = steel ? 78f : 105f; p.quick = steel ? 180f : 320f; p.creaks = new[] { Creak(n == "D_Registry" ? 1 : n == "D_Lab1" ? 2 : 3) }; p.creakPitch = steel ? 0.72f : 1f; p.creakVolume = 0.45f;
            }
            var cold = plan.ways.First(w => w.name == "D_Cold"); var frame = Put("Door_ColdFrame", cold.c, cold.u1, 0f, 180f, "map", "Frame_D_Cold"); Leaf("Door_Cold", frame.transform, new Vector3(-0.75f, 0f, 0f), 112f, "Cold_Door", false, new Vector3(0.55f, 1.2f, -0.2f), new Vector3(0.75f, 1.1f, -0.07f), new Vector3(1.48f, 2.16f, 0.15f));
            // the shutter: nobody has greased it for years
            var guide = Named("Shutter_Guide").transform; var sh = new GameObject("Shutter").AddComponent<HandShutter>(); sh.transform.SetParent(group, false); sh.transform.SetPositionAndRotation(guide.position, guide.rotation); sh.curtain = On("Shutter", sh.transform, Vector3.zero, "none", "Curtain"); Box(sh.curtain, new Vector3(0f, 1.32f, 0f), new Vector3(2.96f, 2.64f, 0.12f)); sh.heave = S("Shutter_Heave"); sh.stuck = S("Shutter_Stuck"); sh.reach = 2.4f; sh.focus = Pivot("Focus", sh.transform, new Vector3(0f, 0.95f, 0f));
        }

        // ------------------------------------------------------------------ what can be read and taken
        static Mesh Saved(string name, System.Action<Mesh> fill) { string p = Models + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); bool made = !m; if (made) m = new Mesh { name = name }; m.Clear(); fill(m); m.RecalculateBounds(); m.RecalculateTangents(); if (made) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m); return m; }
        static void Quad(List<Vector3> v, List<Vector2> u, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv) { int i = v.Count; v.AddRange(new[] { a, b, c, d }); u.AddRange(new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) }); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
        static PaperSheet Paper(GameObject g, string sheet, string cell, Vector3 focus, string id, bool standing, float reach = 2.2f)
        { var c = Cell(sheet, cell); var p = g.AddComponent<PaperSheet>(); p.picture = T(sheet == "papers" ? "Hea_Papers.png" : "Hea_Signs.png"); p.cell = Uv(c); p.widthToHeight = c.width / c.height; p.id = id; p.standing = standing; p.reach = reach; p.focus = Pivot("Focus", g.transform, focus); return p; }
        static ItemDefinition Item(string file, string id, string en, string ka, string icon, HeldItem held)
        { AssetDatabase.StartAssetEditing(); AssetDatabase.StopAssetEditing(); if (!AssetDatabase.IsValidFolder(Root + "Items")) AssetDatabase.CreateFolder("Assets/HealthOffice", "Items"); string p = Root + "Items/" + file + ".asset"; var i = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p); if (!i) { i = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(i, p); } i.id = id; i.nameEnglish = en; i.nameGeorgian = ka; i.icon = T(icon); i.held = held; EditorUtility.SetDirty(i); return i; }

        static ItemDefinition planItem, caseItem;
        static void Items()
        {
            var stroke = Saved("Hea_PencilTick", m => { var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); void Line(Vector2 a, Vector2 b, float w) { var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * w; Quad(v, u, t, a - n, a + n, b + n * 0.6f, b - n * 0.6f, new Rect(0, 0, 1, 1)); } Line(new Vector2(-0.5f, 0.05f), new Vector2(-0.12f, -0.42f), 0.055f); Line(new Vector2(-0.14f, -0.42f), new Vector2(0.55f, 0.55f), 0.06f); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.SetNormals(v.Select(_ => Vector3.back).ToList()); });
            var cross = Saved("Hea_PencilCross", m => { var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); void Line(Vector2 a, Vector2 b, float w) { var d = (b - a).normalized; var n = new Vector2(-d.y, d.x) * w; Quad(v, u, t, a - n, a + n, b + n * 0.6f, b - n * 0.6f, new Rect(0, 0, 1, 1)); } Line(new Vector2(-0.5f, 0.48f), new Vector2(0.52f, -0.5f), 0.06f); Line(new Vector2(0.46f, 0.5f), new Vector2(-0.5f, -0.46f), 0.06f); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.SetNormals(v.Select(_ => Vector3.back).ToList()); });
            if (!AssetDatabase.IsValidFolder(Root + "Prefabs")) AssetDatabase.CreateFolder("Assets/HealthOffice", "Prefabs");
            {
                var g = new GameObject("Hea_PlanHeld"); var h = g.AddComponent<PlanHeld>(); h.carryAt = new Vector3(0.17f, -0.155f, 0.36f); h.carryTurn = new Vector3(24f, 12f, -7f); var s = new GameObject("Sheet"); s.transform.SetParent(g.transform, false); h.sheet = s.AddComponent<MeshFilter>(); var r = s.AddComponent<MeshRenderer>(); r.sharedMaterial = A<Material>(Mats + "Hea_plan.mat"); r.shadowCastingMode = ShadowCastingMode.Off; h.unfold = S("Paper_1"); h.fold = S("Paper_2");
                Vector3 On2(float x, float y) { float X = 66f + 20.6f * x, Y = 140f + 20.6f * (18.6f - y); return new Vector3((X / 1900f - 0.5f) * h.size.x, (0.5f - Y / 1000f) * h.size.y, -0.0006f); }
                Renderer Mark(string n, Mesh mesh, string mat, Vector3 at, float size, float turn) { var q = new GameObject(n); q.transform.SetParent(s.transform, false); q.transform.localPosition = at; q.transform.localScale = Vector3.one * size; q.transform.localRotation = Quaternion.Euler(0f, 0f, turn); q.AddComponent<MeshFilter>().sharedMesh = mesh; var e = q.AddComponent<MeshRenderer>(); e.sharedMaterial = A<Material>(Mats + mat + ".mat"); e.shadowCastingMode = ShadowCastingMode.Off; return e; }
                var rnd = new System.Random(7); h.ticks = plan.rooms.Select(q => { bool longRoom = q.x1 - q.x0 > 12f; float x = q.name == "Hall" ? 16.6f : q.name == "Niche" ? 69f : longRoom ? q.x0 + (q.x1 - q.x0) * 0.72f : q.x1 - 1.4f, y = q.name == "Hall" ? 3f : q.name.StartsWith("Corr") ? (q.y0 + q.y1) / 2 : q.y0 + 1.5f; return Mark("Tick_" + q.name, stroke, "Hea_pencil", On2(x, y), 0.0072f, (float)rnd.NextDouble() * 16f - 8f); }).ToArray();
                h.crosses = new[] { Mark("Cross_Blocked", cross, "Hea_pencilr", On2(44.5f, 10.5f), 0.010f, 5f), Mark("Cross_Stair", cross, "Hea_pencilr", On2(12f, -0.2f), 0.010f, -8f) }; h.seen = new[] { "x.blocked", "x.stair" };
                var pre = PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/Hea_PlanHeld.prefab"); Object.DestroyImmediate(g); planItem = Item("Item_Plan", "b1plan", "plan of B1", "B1-ის გეგმა", "Hea_IconPlan.png", pre.GetComponent<HeldItem>());
            }
            {
                var g = new GameObject("Hea_CaseHeld"); var h = g.AddComponent<HeldProp>(); h.carryAt = new Vector3(0.15f, -0.50f, 0.52f); h.carryTurn = new Vector3(6f, -14f, 2f); h.away = new Vector3(0.05f, -0.35f, -0.05f); var keep = group; group = g.transform; var c = Single("Vaccine_Case", g.transform, "none"); group = keep; foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                var pre = PrefabUtility.SaveAsPrefabAsset(g, Root + "Prefabs/Hea_CaseHeld.prefab"); Object.DestroyImmediate(g); caseItem = Item("Item_Vaccine", "vaccine", "vaccine", "ვაქცინა", "Hea_IconCase.png", pre.GetComponent<HeldItem>());
            }
        }
        static void Readable()
        {
            // two things to read, and both help: the engineer's night book beside the machines, and the board where the way to the cold store is written
            Paper(Named("Read_Log"), "papers", "log", new Vector3(0f, 0.03f, 0f), "log", false, 2.8f); Paper(Named("Lab_Board"), "signs", "board", new Vector3(0f, 1.55f, -0.05f), "board", true, 2.4f);
            // the folded plan on the reception desk: its cover, as it lies there
            var flat = Saved("Hea_PlanFolded", m => { var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); float w = 0.05f, d = 0.105f, h = 0.006f; Quad(v, u, t, new Vector3(-w, h, -d), new Vector3(-w, h + 0.002f, d), new Vector3(w, h, d), new Vector3(w, h, -d), new Rect(0f, 0f, 0.25f, 1f)); var edge = new Rect(0.01f, 0.02f, 0.004f, 0.02f); Quad(v, u, t, new Vector3(-w, 0, -d), new Vector3(-w, h, -d), new Vector3(w, h, -d), new Vector3(w, 0, -d), edge); Quad(v, u, t, new Vector3(-w, 0, d), new Vector3(-w, h, d), new Vector3(-w, h, -d), new Vector3(-w, 0, -d), edge); Quad(v, u, t, new Vector3(w, 0, -d), new Vector3(w, h, -d), new Vector3(w, h, d), new Vector3(w, 0, d), edge); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); });
            var g = new GameObject("Folded_Plan"); g.transform.SetParent(world.Find("Things"), false); g.transform.localPosition = L(12.40f, 10.98f, 1.10f); g.transform.localRotation = Turn(11f); g.AddComponent<MeshFilter>().sharedMesh = flat; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = A<Material>(Mats + "Hea_plan.mat"); r.lightProbeUsage = LightProbeUsage.BlendProbes; var take = new GameObject("Take_Plan"); take.transform.SetParent(g.transform.parent, false); take.transform.localPosition = g.transform.localPosition + Vector3.up * 0.02f; var p = take.AddComponent<ItemPickup>(); p.item = planItem; p.flag = HealthSave.Flag.Plan; p.shown = g; p.sound = S("Paper_1"); p.reach = 2.2f;
            var board = Named("Plan_Board"); var wp = board.AddComponent<WallPlan>(); var spots = new[] { (12f, 8.2f), (29.5f, 9.65f), (23.4f, 3.4f), (49f, -1.35f), (64.5f, 9.65f), (77.9f, 5.2f) }; for (int i = 0; i < 6; i++) { float X = 34f + 11.9f * spots[i].Item1 + (i == 5 ? 0f : 26f), Y = 118f + 11.9f * (18.6f - spots[i].Item2) + (i == 5 ? 26f : 0f); var at = new Vector3((X / 1100f - 0.5f) * 2.2f, 1.62f + (0.5f - Y / 700f) * 1.4f, -0.0385f); var ring = On("Plan_Flag", board.transform, at, "none"); ring.localScale = Vector3.one * 0.62f; var j = On("Air_Jewel", ring, new Vector3(0, 0, 0.004f), "none"); var l = j.gameObject.AddComponent<SignalLamp>(); l.lens = j.GetComponent<Renderer>(); l.color = Amber; l.glow = 7f; wp.lamps[i] = l; }
            var clock = Named("Clock_Director").AddComponent<TickClock>(); clock.second = On("Clock_Second", clock.transform, Vector3.zero, "probe"); clock.loop = S("Clock_Loop"); clock.room = "Director";
            foreach (var (n, room, turn) in new[] { ("Fan_Registry", "Registry", 0f), ("Fan_Reading", "Reading", 34f) })
            {
                var t = Named(n).transform; var fan = t.gameObject.AddComponent<DeskFan>(); fan.head = Pivot("Head", t, new Vector3(0f, 0.25f, 0f)); On("Fan_Head", fan.head, Vector3.zero, "probe"); fan.blades = Pivot("Blades", fan.head, new Vector3(0f, 0.075f, 0f)); fan.still = On("Fan_Blades", fan.blades, new Vector3(0f, -0.075f, 0f), "probe").gameObject; fan.blur = On("Fan_Blur", fan.head, Vector3.zero, "probe").gameObject; fan.loop = S("Fan_Desk_Loop"); fan.stop = S("Fan_Desk_Stop"); fan.room = room; fan.sweep = turn;
                foreach (var q in fan.head.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(q.gameObject, 0);
            }
            // strips on every grille
            var strips = stage.gameObject.AddComponent<AirStrips>(); var list = named.Where(q => q.Key.StartsWith("Strips_")).SelectMany(q => q.Value.Select(o => (o, Wing(q.Key.Substring(7))))).ToList(); strips.strips = list.Select(q => q.o.transform).ToArray(); strips.wings = list.Select(q => q.Item2).ToArray(); foreach (var q in list) GameObjectUtility.SetStaticEditorFlags(q.o, 0);
        }

        // ------------------------------------------------------------------ frightening moments
        static ParticleSystem Puff(string n, Transform on, bool steam)
        {
            var p = new GameObject(n).AddComponent<ParticleSystem>(); p.transform.SetParent(on, false); p.Stop(); var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 260; var e = p.emission; var s = p.shape; var c = p.colorOverLifetime; var z = p.sizeOverLifetime; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = A<Material>(Mats + "Hea_puff.mat"); r.shadowCastingMode = ShadowCastingMode.Off; c.enabled = true; z.enabled = true; var v = p.limitVelocityOverLifetime; v.enabled = true;
            if (steam) { m.duration = 2.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(5f, 10f); m.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.gravityModifier = -0.03f; e.rateOverTime = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 110f), new Keyframe(0.25f, 70f), new Keyframe(1, 6f))); s.shapeType = ParticleSystemShapeType.Cone; s.angle = 9f; s.radius = 0.015f; v.dampen = 0.16f; v.limit = 0.6f; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 5.5f)); var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.06f), new GradientAlphaKey(0.18f, 0.5f), new GradientAlphaKey(0f, 1f) }); c.color = g; }
            else { m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 4.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.13f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.gravityModifier = 0.10f; e.enabled = false; e.enabled = true; e.rateOverTime = 0f; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(1.1f, 0.05f, 0.4f); v.dampen = 0.08f; v.limit = 0.7f; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.8f)); var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 0.86f, 0.78f), 0f), new GradientColorKey(new Color(0.9f, 0.86f, 0.78f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.12f), new GradientAlphaKey(0.22f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = g; }
            return p;
        }
        static Vector3 JetWay => WDir(-1f, -0.06f, -0.10f);
        /// The jet and the cloud of the burst pipe. Can be called again on a scene that is lit already.
        public static void Jets(SteamWall wall)
        {
            foreach (var old in new[] { wall.jet, wall.cloud }) if (old) Object.DestroyImmediate(old.gameObject);
            wall.jet = Jet("Jet", wall.transform, W(43.49f, 2.6f, 1.50f), JetWay, true); wall.cloud = Jet("Cloud", wall.transform, W(42f, 2.7f, 0.9f), Vector3.up, false); EditorUtility.SetDirty(wall);
        }
        /// Steam that stands across a passage: the jet out of the broken joint, and the cloud it makes.
        static ParticleSystem Jet(string n, Transform on, Vector3 at, Vector3 dir, bool jet)
        {
            var p = Puff(n, on, true); p.GetComponent<ParticleSystemRenderer>().sharedMaterial = Steam(); p.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir)); var m = p.main; m.loop = true; m.duration = 5f; m.maxParticles = jet ? 220 : 90; var e = p.emission; e.rateOverTime = 0f; var s = p.shape; var v = p.limitVelocityOverLifetime; var z = p.sizeOverLifetime; var c = p.colorOverLifetime; float a = jet ? 0.95f : 0.42f; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(a, jet ? 0.05f : 0.3f), new GradientAlphaKey(a * 0.45f, 0.6f), new GradientAlphaKey(0f, 1f) }); c.color = g;
            if (jet) { m.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f); m.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 8.5f); m.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.20f); s.angle = 7f; v.dampen = 0.07f; v.limit = 0.9f; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 6f)); }
            else { m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f); m.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.5f); m.gravityModifier = -0.015f; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(2.8f, 0.6f, 1.6f); p.transform.rotation = Quaternion.identity; s.rotation = Vector3.zero; s.scale = new Vector3(2.8f, 1.6f, 0.6f); z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.7f)); }
            return p;
        }
        static void Haunts()
        {
            var root = new GameObject("Haunts").transform; root.SetParent(stage.transform, false); director = root.gameObject.AddComponent<HauntDirector>(); var dust = Puff("Dust", root, false);
            var all = new List<Haunt>();
            Q Make<Q>(string id, string room, Transform target, float near, float view) where Q : Haunt { var h = new GameObject("Haunt_" + id).AddComponent<Q>(); h.transform.SetParent(root, false); h.transform.position = target.position; h.id = id; h.room = room; h.target = target; h.near = near; h.view = view; all.Add(h); return h; }
            Transform Spot(string n, Vector3 at) { var t = new GameObject("Spot_" + n).transform; t.SetParent(root, false); t.position = at; return t; }
            void Free(Transform t) { foreach (var q in t.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(q.gameObject, 0); }

            // Administration
            var fan = Make<HauntFan>("fan", "Registry", Object.FindObjectsByType<DeskFan>().First(f => f.room == "Registry").head, 1.6f, 45f); fan.fan = Object.FindObjectsByType<DeskFan>().First(f => f.room == "Registry");
            var hang = Named("Sag").transform; Free(hang); var sag = Make<HauntDrop>("sag", "Conf", Spot("sag", hang.TransformPoint(MeshBox(hang.gameObject).center)), 2.5f, 48f); sag.what = hang; sag.by = Vector3.down * 0.24f; sag.turn = new Vector3(3f, 0f, 5f); sag.crack = S("Duct_Buckle_2"); sag.after = S("Dust_Fall"); sag.dust = dust;
            // the passage out of the plant: the pipe gives way before the player, and the steam stands across the passage until its wheel is shut
            {
                var at = W(43.49f, 2.6f, 1.50f); var wall = new GameObject("SteamWall").AddComponent<SteamWall>(); wall.transform.SetParent(stage.transform, false); wall.transform.position = at; var out_ = JetWay; Jets(wall); wall.loop = S("Steam_Loop"); var b = new GameObject("Block").AddComponent<BoxCollider>(); b.transform.SetParent(wall.transform, false); b.transform.position = W(42f, 2.72f, 1.5f); b.size = new Vector3(3.2f, 3f, 0.5f); wall.block = b;
                var pipe = Make<HauntPipe>("pipe", "PassD", Spot("pipe", at + out_ * 0.15f), 2.8f, 58f); pipe.always = Zone(40.4f, 43.6f, 1.15f, 2.1f, -0.5f, 3f); pipe.steam = wall; pipe.burst = S("Pipe_Burst");
                var v = new GameObject("Steam_Valve").AddComponent<SteamValve>(); v.transform.SetParent(world.Find("Things"), false); v.transform.localPosition = L(47.55f, -9.56f, 1.36f); v.transform.localRotation = Turn(180f); v.wheel = On("Wheel", v.transform, Vector3.zero, "probe"); v.steam = wall; v.turn = S("Wheel_Turn"); v.reach = 2.4f; v.focus = Pivot("Focus", v.transform, new Vector3(0f, 0f, -0.06f));
            }
            // Laboratories
            var wheels = Named("Wheelchair_E").transform; var chair = Make<HauntRoll>("chair", "CorrE", wheels, 2.6f, 42f); chair.clear = false; chair.what = wheels; chair.by = WDir(1.15f, -0.10f, 0f); chair.turn = new Vector3(0f, 16f, 0f); chair.wheels = S("Wheel_Loose");
            // Isolation
            var cell = Named("Iso_4").transform; Free(cell); var hitAt = Spot("blow", cell.TransformPoint(new Vector3(0f, 1.35f, -0.12f))); var blow = Make<HauntBlow>("blow", "CorrF", hitAt, 1.9f, 62f); blow.leaf = cell; blow.blow = S("Blow"); blow.towards = cell.TransformDirection(Vector3.back); blow.dust = dust; blow.dustAt = cell.TransformPoint(new Vector3(0f, 2.15f, -0.10f));
            director.all = all.ToArray();

            finale = new GameObject("Finale").AddComponent<HealthFinale>(); finale.transform.SetParent(stage.transform, false); var box = Named("Vaccine_Case"); GameObjectUtility.SetStaticEditorFlags(box, 0); finale.focus = Pivot("CaseFocus", world.Find("Things"), box.transform.localPosition + new Vector3(0f, 0.2f, 0f)); finale.reach = 2.3f; finale.item = caseItem; finale.shown = box; finale.lift = stage.lift; finale.director = director; finale.sound = sound; finale.talk = talk; finale.lastTalk = "Message_Dialogue_4";
            finale.take = S("Case_Take"); finale.die = S("Blower_Die"); finale.hit = S("Duct_Buckle_2"); finale.relay = Sta("Power/Relay_01"); if (!finale.relay) finale.relay = Files("Assets/Audio/MemoryStation/Power", "Relay_").First(); finale.close = Sta("Power/Lift_Doors_Close"); finale.car = Zone(0.9f, 3.15f, 5.9f, 8.1f, -1f, 3f);
            finale.queue = Enumerable.Range(0, 8).Select(i => Named("Queue_" + i).transform).ToArray(); finale.inTheLift = W(2.45f, 6.25f, 0f);
            var ex = named["Exit"].OrderByDescending(q => { var p = HealthStage.Plan(q.transform.position); return p.x - p.y * (p.x > 76f ? 1f : 0f); }).Concat(new[] { Named("Exit_Conf"), Named("Exit_Director"), Named("Exit_West") }); finale.exits = ex.Select(q => { var p = HealthStage.Plan(q.transform.position); bool right = p.x > 76f || q.name == "Exit_Director"; var f = On(right ? "Lamp_Exit_liftr" : "Lamp_Exit_lift", q.transform, Vector3.zero, "none"); var s = f.gameObject.AddComponent<SignalLamp>(); s.lens = f.GetComponent<Renderer>(); s.color = Battery; s.glow = 3.2f; var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(q.transform, false); l.transform.localPosition = new Vector3(0f, -0.05f, -0.30f); l.type = LightType.Point; l.range = 6.5f; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; l.enabled = false; s.spill = l; s.spillPower = 1.5f; return s; }).ToArray();
        }

        // ------------------------------------------------------------------ the stage and its systems
        static void Stage()
        {
            var g = new GameObject("HealthStage"); stage = g.AddComponent<HealthStage>(); stage.rooms = plan.rooms.Select(r => new HealthRoom { name = r.name, wing = Wing(r.wing), x0 = r.x0, x1 = r.x1, y0 = r.y0, y1 = r.y1, h = r.h }).ToArray(); g.AddComponent<HealthPlayer>(); talk = g.AddComponent<HealthTalk>(); stage.talk = talk;
            talk.talks = new[] { new HealthTalk.Talk { name = "Message_Dialogue_2", rooms = new[] { "Hall" }, wait = 9f }, new HealthTalk.Talk { name = "Message_Dialogue_3", after = HealthSave.Flag.Bolt, rooms = new[] { "CorrB", "Registry", "Conf", "Director", "Tube", "CorrE", "Lab1" }, wait = 7f } };
            var air = new GameObject("Air").AddComponent<AirSystem>(); air.transform.SetParent(g.transform, false); air.fill = S("Air_Fill"); air.release = S("Air_Release"); var hud = new GameObject("Hud").AddComponent<HealthHud>(); hud.transform.SetParent(g.transform, false); hud.take = S("Paper_1"); hud.put = S("Paper_2"); g.AddComponent<RoomMarks>().sights = new[] { new RoomMarks.Sight { name = "x.blocked", at = W(44.5f, 10.5f, 1.2f), within = 6f }, new RoomMarks.Sight { name = "x.stair", at = W(12f, 0f, 1.5f), within = 7f } };
            feet = new GameObject("Feet").AddComponent<HealthFootsteps>(); feet.transform.SetParent(g.transform, false); const string M = "Assets/Audio/MemoryStation"; feet.walk = Files(M, "Step_Concrete_Walk_"); feet.run = Files(M, "Step_Concrete_Run_"); feet.metal = Files(M, "Step_Metal_"); feet.shoe = Files(M, "Shoe_On_Metal_0"); feet.damp = Files(M, "Wet_Damp_"); feet.stones = Files("Assets/Audio/Footsteps/Gravel", "Gravel_"); feet.rubble = places.items.Where(i => i.part.StartsWith("Rubble_") && i.z < 0.1f).Select(i => Zone(i.x - 0.75f, i.x + 0.75f, i.y - 0.75f, i.y + 0.75f, -0.1f, 0.5f)).ToArray();
        }
        static void Hearing()
        {
            sound = new GameObject("Sound").AddComponent<HealthSound>(); sound.transform.SetParent(stage.transform, false); sound.hum = S("Blower_Hum"); sound.vent = S("Air_Vent"); sound.bed = S("Vent_Bed"); sound.empty = S("Room_Tone"); sound.buzz = S("Tube_Buzz"); sound.dread = S("Dread_Low"); sound.blower = Pivot("BlowerSound", stage.transform, W(49.35f, -6f, 1.2f));
            var gr = new GameObject("Grilles").transform; gr.SetParent(stage.transform, false); sound.grilles = places.grilles.Select(q => { var t = new GameObject(q.name).transform; t.SetParent(gr, false); t.position = W(q.x, q.y, q.z); return t; }).ToArray(); sound.wings = places.grilles.Select(q => Wing(q.wing)).ToArray();
            HealthSound.Echo E(string n, float d, int l, int h, float r) => new HealthSound.Echo { room = n, decay = d, level = l, high = h, ratio = r };
            sound.echoes = new[] { E("Hall", 2.9f, -500, -350, 0.62f), E("Stair", 2.9f, -400, -350, 0.62f), E("CorrB", 1.35f, -900, -500, 0.6f), E("Registry", 0.6f, -1500, -900, 0.5f), E("Director", 0.4f, -2100, -1800, 0.35f), E("Conf", 0.6f, -1500, -900, 0.5f), E("Tube", 0.9f, -1100, -500, 0.7f), E("Archive", 0.55f, -1800, -1500, 0.35f), E("Reading", 0.6f, -1600, -1100, 0.45f), E("CorrD", 1.7f, -700, -450, 0.6f), E("PassD", 1.6f, -700, -450, 0.6f), E("Plant", 2.0f, -650, -500, 0.6f), E("CorrE", 1.6f, -700, -250, 0.75f), E("Lab1", 1.0f, -1000, -350, 0.75f), E("Lab2", 1.0f, -1000, -400, 0.7f), E("Niche", 1.1f, -900, -400, 0.65f), E("CorrF", 1.9f, -550, -250, 0.72f), E("Room6", 0.9f, -1000, -500, 0.65f), E("Cold", 1.4f, -900, -400, 0.8f) };
            var hl = new GameObject("LampSystem").AddComponent<HealthLamps>(); hl.transform.SetParent(stage.transform, false); hl.lamps = lamps.ToArray(); hl.die = S("Tube_Die"); hl.strike = null;
            // the air is loud where a duct ends in the room, far away where none does, and three rooms have nothing at all
            HealthSound.Bed B(string n, float vent, float dull, bool air, float tone) => new HealthSound.Bed { room = n, vent = vent, dull = dull, needsAir = air, tone = tone };
            sound.beds = new[] { B("Hall", 0.55f, 1500f, false, 0.3f), B("Stair", 0.40f, 900f, false, 0.4f), B("CorrB", 1f, 5200f, true, 0.35f), B("Registry", 0.22f, 800f, true, 0.4f), B("Director", 0.14f, 500f, true, 0.4f), B("Conf", 0f, 500f, true, 0.22f), B("Tube", 0.2f, 700f, true, 0.4f), B("Archive", 0f, 400f, false, 0.25f), B("Reading", 0.12f, 450f, false, 0.4f), B("CorrD", 0.45f, 1300f, false, 0.3f), B("PassD", 0.40f, 1100f, false, 0.3f), B("Plant", 0.35f, 5000f, false, 0f), B("CorrE", 1f, 5200f, true, 0.4f), B("Lab1", 0.40f, 1600f, true, 0.4f), B("Lab2", 0f, 500f, true, 0.25f), B("Niche", 0.45f, 1800f, true, 0.5f), B("CorrF", 0.9f, 4600f, true, 0.45f), B("Room6", 0f, 500f, true, 0.22f), B("Cold", 0.10f, 800f, false, 0f) };
            HealthSound.Spot P(string n, string room, string clip, Vector3 at, float loud, float near, float far, bool power) => new HealthSound.Spot { name = n, room = room, clip = S(clip), at = at, loud = loud, near = near, far = far, power = power };
            sound.spots = new[] { P("Fridge", "Lab1", "Fridge_Hum", W(63.4f, 13.3f, 0.5f), 0.45f, 1.1f, 18f, true), P("ColdUnit", "Cold", "Cold_Hum", W(77.8f, -20f, 2.6f), 0.60f, 2.4f, 30f, true) };
        }

        static string Car()
        {
            var here = stage.gameObject.scene; var there = EditorSceneManager.OpenScene(StationPath, OpenSceneMode.Additive); var src = there.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ServiceLift>(true)).First(); LightProbes.Tetrahedralize(); var maps = LightmapSettings.lightmaps; var lift = Object.Instantiate(src.gameObject);
            var solids = src.transform.parent.GetComponentsInChildren<Collider>(true).Where(c => Regex.IsMatch(c.name, "^Solid_(LiftFloor|Car_)")).Select(c => { var k = Object.Instantiate(c.gameObject); k.name = c.name; k.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); k.transform.localScale = c.transform.lossyScale; return k; }).ToList();
            lift.name = "ArrivalLift"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lift, here); lift.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation); var old = lift.GetComponent<ServiceLift>(); var a = lift.AddComponent<ArrivalLift>();
            a.upper = old.upper; a.lower = old.lower; a.travel = old.travel; a.seconds = old.seconds; a.lamps = old.lamps; a.lampFaces = old.lampFaces; a.shakes = old.shakes; a.relay = old.relay; a.brake = old.brake; a.openClip = old.openClip; a.output = old.output; a.doorway = old.doorway.center;
            var from = src.GetComponentsInChildren<Renderer>(true); var to = lift.GetComponentsInChildren<Renderer>(true); var mapped = new List<Renderer>(); var probed = new List<Renderer>(); LightmapData used = null;
            for (int i = 0; i < from.Length; i++) { if (from[i].lightmapIndex >= 0 && from[i].lightmapIndex < maps.Length) { mapped.Add(to[i]); if (!from[i].name.StartsWith("Lift_Front")) used = maps[from[i].lightmapIndex]; } else probed.Add(to[i]); }
            var lights = new Dictionary<Renderer, float[]>(); for (int i = 0; i < from.Length; i++) { LightProbes.GetInterpolatedProbe(from[i].probeAnchor ? from[i].probeAnchor.position : from[i].bounds.center, from[i].lightProbeUsage == LightProbeUsage.Off ? null : from[i], out var sh); var f = new float[27]; for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) f[c * 9 + k] = sh[c, k]; lights[to[i]] = f; }
            var refl = there.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ReflectionProbe>(true)).First(r => r.name == "Reflection_Lift"); var probe = Object.Instantiate(refl.gameObject); probe.name = "Reflection_Lift"; UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(probe, here); probe.transform.SetPositionAndRotation(refl.transform.position, refl.transform.rotation); var rp = probe.GetComponent<ReflectionProbe>(); rp.mode = ReflectionProbeMode.Custom; rp.customBakedTexture = refl.bakedTexture;
            var inside = new Bounds(new Vector3(104.3f, 1.3f, 287.5f), new Vector3(3.4f, 3.2f, 3f)); var motor = lift.GetComponentInChildren<LoopSound>(true).gameObject;
            foreach (Transform t in lift.transform.Cast<Transform>().ToList()) if (t.gameObject != motor && (t.name == "Lift_Front" || t.name == "Lift_Needle" || t.name == "Call" || t.name == "Panel" || !t.name.StartsWith("Lift_") && !inside.Contains(t.position) || t.name == "Lift_Button" && !inside.Contains(t.position))) { mapped.RemoveAll(r => r && r.transform.IsChildOf(t)); probed.RemoveAll(r => r && r.transform.IsChildOf(t)); Object.DestroyImmediate(t.gameObject); }
            a.mapped = mapped.Where(r => r).ToArray(); a.mapPlace = a.mapped.Select(r => from[System.Array.IndexOf(to, r)].lightmapScaleOffset).ToArray(); a.probed = probed.Where(r => r && !r.GetComponent<Light>()).ToArray(); a.probe = a.probed.SelectMany(r => lights[r]).ToArray(); if (used != null) { a.map = used.lightmapColor; a.mapDirection = used.lightmapDir; }
            a.ready = old.ready.Where(l => l).ToArray(); a.dark = old.moving.Concat(old.dead).Where(l => l).ToArray(); foreach (var l in a.lamps) l.enabled = true; Object.DestroyImmediate(old); foreach (var t in lift.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            motor.transform.SetParent(stage.transform, true); a.motor = motor.GetComponent<LoopSound>(); a.motor.room = new Bounds(); var holder = new GameObject("LiftCar").transform; holder.SetParent(world, false); holder.SetPositionAndRotation(Vector3.zero, Quaternion.identity); lift.transform.SetParent(holder, true); probe.transform.SetParent(lift.transform, true); foreach (var s in solids) { UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(s, here); s.transform.SetParent(lift.transform, true); }
            EditorSceneManager.CloseScene(there, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(here); stage.lift = a; return $"car: {a.mapped.Length} mapped, {a.probed.Length} probed, {solids.Count} solids";
        }

        static Material Find(string name) => AssetDatabase.FindAssets(name + " t:Material").Select(id => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id))).FirstOrDefault(m => m && m.name == name);
        static void Systems()
        {
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(stage.transform, false); v.isGlobal = true; v.sharedProfile = Post(); var marks = new GameObject("Checkpoints").transform; marks.SetParent(stage.transform, false);
            Checkpoint Mark(string n, int i, Vector3 at, float yaw, Vector3 size) { var c = new GameObject(n).AddComponent<Checkpoint>(); c.transform.SetParent(marks, false); c.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); c.index = i; c.volumeSize = size; c.glowRenderers = new Renderer[0]; return c; }
            // world yaw: -90 looks along the plan's x, 0 towards smaller y, 180 towards larger y
            stage.checkpoints = new[] { Mark("HCP110_Lift", 110, new Vector3(104.15f, 0f, 287.5f), -90, new Vector3(2.6f, 3, 2.6f)), Mark("HCP111_Plant", 111, W(43f, -0.5f, 0.02f), -90, new Vector3(3f, 3, 3f)), Mark("HCP112_Administration", 112, W(42f, 10.6f, 0.02f), 90, new Vector3(3f, 3, 3f)), Mark("HCP113_Laboratories", 113, W(57.8f, 10.5f, 0.02f), -90, new Vector3(3f, 3, 3f)), Mark("HCP114_Isolation", 114, W(77.9f, 9.6f, 0.02f), 0, new Vector3(3f, 3, 3f)), Mark("HCP115_ColdStore", 115, W(77.8f, -16.2f, 0.02f), 0, new Vector3(6f, 3, 3f)) };
            var preview = new GameObject("Preview"); preview.transform.SetParent(stage.transform, false); preview.SetActive(false); stage.preview = preview; var cp = stage.checkpoints[0]; var player = (GameObject)PrefabUtility.InstantiatePrefab(A<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(preview.transform, false); player.transform.SetPositionAndRotation(cp.transform.position, cp.transform.rotation);
            var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(); var pivot = player.transform.Find("CameraPivot"); cam.farClipPlane = 140f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(stage.cameraRenderer); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(preview.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = stage.checkpoints; mgr.fallHeight = stage.fallHeight; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>();
            var audio = new GameObject("Audio"); audio.transform.SetParent(systems.transform, false); var snd = audio.AddComponent<VanthAudio>(); snd.windScale = 0f; snd.droneScale = 0f; snd.menuMusic = A<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var held = new GameObject("AmberHeld"); held.transform.SetParent(pivot, false); held.transform.localPosition = new Vector3(0.2f, -0.19f, 0.46f); var amber = held.AddComponent<AmberHeld>(); amber.coreMaterial = A<Material>(StaMats + "Sta_amber.mat"); amber.haloMaterial = Find("V_LightColumn"); StationRoot.Dim(amber, pivot); stage.heldAmber = amber.coreMaterial;
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = snd; flow.amber = amber; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = W(7f, 7f, 1.7f); flow.menuLookAt = W(18f, 9f, 2f); cam.gameObject.AddComponent<Interactor>().cam = cam;
        }

        // ------------------------------------------------------------------
        [MenuItem("VANTH/Health Office/Build the scene")] public static void Menu() => Debug.Log(Build());
        public static string Build()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty && EditorSceneManager.GetSceneAt(i).path != HealthStage.ScenePath) return $"[health] refused: '{EditorSceneManager.GetSceneAt(i).name}' has unsaved changes. Nothing was touched.";
            Load(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Stage(); world = new GameObject("World").transform; world.SetParent(stage.transform, false); world.SetPositionAndRotation(new Vector3(HealthStage.OriginX, 0f, HealthStage.OriginZ), Quaternion.Euler(0f, 180f, 0f)); stage.world = world.gameObject;
            RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 1f; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.012f; RenderSettings.fogColor = new Color(0.020f, 0.024f, 0.022f).gamma;
            Items(); Shell(); Things(); AirDoors(); Cabinets(); Wheels(); Doors(); Lamps(); FuseLamps(); Marks(); Hearing(); string car = Car(); Readable(); Haunts(); Probes(); Systems();
            EditorSceneManager.SaveScene(scene, HealthStage.ScenePath); AssetDatabase.SaveAssets(); return $"[health] built: {Object.FindObjectsByType<MeshRenderer>().Length} renderers, {car}, {director.all.Length} moments, {finale.exits.Length} exit lamps";
        }
        /// The few places in the rest of the game that have to know this building: the list of scenes, the messenger's talks, the catalogue of items.
        public static string Wire()
        {
            var list = EditorBuildSettings.scenes.ToList(); if (!list.Exists(q => q.path == HealthStage.ScenePath)) { int at = list.FindIndex(q => q.path == StationPath); list.Insert(at < 0 ? list.Count : at + 1, new EditorBuildSettingsScene(HealthStage.ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            var set = A<Vanth.Messaging.MessengerSettings>("Assets/Messenger/Resources/VanthMessenger.asset"); var talks = set.talks.ToList(); foreach (var n in new[] { 2, 3, 4 }) { var t = A<TextAsset>($"Assets/Messenger/Dialogue/Message_Dialogue_{n}.txt"); if (!talks.Contains(t)) talks.Add(t); } if (talks.Count != set.talks.Length) { set.talks = talks.ToArray(); EditorUtility.SetDirty(set); }
            var cat = A<ItemCatalog>("Assets/Inventory/Resources/VanthItems.asset"); var items = cat.items.ToList(); foreach (var n in new[] { "Item_Plan", "Item_Vaccine" }) { var i = A<ItemDefinition>(Root + "Items/" + n + ".asset"); if (!items.Contains(i)) items.Add(i); } if (items.Count != cat.items.Length) { cat.items = items.ToArray(); EditorUtility.SetDirty(cat); } AssetDatabase.SaveAssets(); return "[health] wired: " + string.Join(", ", EditorBuildSettings.scenes.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path) + (s.enabled ? "" : " (off)")));
        }
    }
}
