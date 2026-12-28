using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Vanth.Facility;
using Vanth.TheDouble;

namespace Vanth.EditorTools
{
    /// <summary>The Plant: doors and lift, lamps, probes, air, sound, and the light bake for the building without and with current.</summary>
    public static partial class HealthBuilder
    {
        static void PlaArm(DoubleBody body)
        {
            // it lies folded on the bench under the one lamp that runs from a battery; its card hangs behind it, the last night's page beside it
            var t = Obj("Arm_On_Bench", F(20.42f, 6.70f, 0.905f), Vector3.forward); t.rotation = Quaternion.Euler(0f, 78f, 0f); var a = t.gameObject.AddComponent<ArmOnBench>(); a.body = body; a.taken = K("Arm_Take"); a.take = PButton("Take", t, new Vector3(0f, 0.12f, 0.12f), "pla.take", null, 2.3f); plaEvents.stage = plaStage;
            group = plaWorks; Plate("job", 20.70f, 6.318f, 1.60f, 180f, 0.245f, -1f); Plate("log", 21.05f, 6.80f, 0.9075f, 180f, 0.205f); group.GetChild(group.childCount - 1).localRotation = Quaternion.Euler(90f, 192f, 0f);
            var lamp = Put("Lamp_Arm@Fac", 21.18f, 6.52f, 0.905f, -102f, "probe", "Bench_Lamp").transform; var head = new Vector3(0f, 0.40f, -0.36f); var up = (new Vector3(0f, 0.50f, -0.27f) - head).normalized; var bulb = Glow("Arm_Bulb@Fac", lamp, head + up * 0.030f, "lens_work"); bulb.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up); var at = lamp.TransformPoint(head + up * 0.012f); PLive("Live_Bench", bothLamps, at, at - lamp.TransformDirection(up), 122f, Work, BenchPower, 6f, 0.03f, false);
        }
        static void PlaDoors()
        {
            // the fire door, barred from the gallery
            var o = Obj("Fire_Door", F(13f, 16.15f, 1.05f), Vector3.forward); var d = o.gameObject.AddComponent<PlantDoor>(); d.left = Pivot("Left", plaWorks, F(12.2f, 16.045f, 0f)); d.right = Pivot("Right", plaWorks, F(13.8f, 16.045f, 0f)); In(d.left, "Fire_L", 0f, 0f, 0f, 0f); In(d.right, "Fire_R", 0f, 0f, 0f, 0f); foreach (var (h, s) in new[] { (d.left, 1f), (d.right, -1f) }) { var c = h.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0.40f * s, 1.15f, 0f); c.size = new Vector3(0.79f, 2.3f, 0.07f); }
            d.bar = K("Door_Bar"); d.swing = K("Door_Swing"); d.hit = K("Door_Hit"); d.rattle = K("Door_Rattle"); d.reach = 2.2f; plaStage.fire = d;
            // the way back up is shut
            group = plaWorks; Put("Entrance", -0.09f, 3.0f, 0f, 90f, "map"); var e = Obj("Entrance_Door", F(-0.03f, 4.1f, 1.1f), Vector3.right).gameObject.AddComponent<PlantDoor>(); e.dead = true; e.rattle = K("Door_Rattle"); e.reach = 2.0f;
            // the lift
            var l = plaStage.gameObject.AddComponent<PlantLift>(); l.glow = plaGlow; l.doorA = Put("Lift_Door", -0.14f, 17.76f, 0f, 90f, "none", "Lift_Door_A").transform; l.doorB = Put("Lift_Door", -0.14f, 18.54f, 0f, 90f, "none", "Lift_Door_B").transform; FSolid("Lift_Shut", -0.20f, -0.05f, 17.35f, 18.95f, 0f, 2.25f); l.shut = group.GetChild(group.childCount - 1).GetComponent<BoxCollider>();
            var dial = Put("Lift_Dial", 0.001f, 18.63f, 2.63f, 90f, "probe").transform; l.pointer = Pivot("Pointer", dial, new Vector3(0f, 0f, -0.0125f)); In(l.pointer, "Lift_Hand", 0f, 0f, 0f, 0f);
            var call = Put("Call_Plate", 0.0f, 16.98f, 1.16f, 90f, "probe").transform; l.pilot = Lens(call, 'A', new Vector3(0f, 0.045f, -0.008f), 0.62f); l.call = PButton("Call", call, new Vector3(0f, -0.02f, -0.012f), "pla.call", Sta("Power/Button"), 2.0f); var ride = Put("Call_Plate", -0.85f, 19.107f, 1.18f, 0f, "probe", "Ride_Plate").transform; l.ride = PButton("Ride", ride, new Vector3(0f, -0.02f, -0.012f), "pla.ride", Sta("Power/Button"), 2.0f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Cabin_Lamp"; q.transform.SetParent(plaWorks, false); q.transform.localPosition = F(-1.25f, 18.15f, 2.292f); q.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); q.transform.localScale = new Vector3(0.9f, 0.32f, 1f); var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = PM("car"); r.shadowCastingMode = ShadowCastingMode.Off; l.cabinLamp = r;
            l.cabin = PLive("Cabin", plaWorks, F(-1.25f, 18.15f, 2.27f), F(-1.25f, 18.15f, 0f), 150f, Tube40, 5.5f, 6f, 0.2f); l.cabin.lightmapBakeType = LightmapBakeType.Realtime; l.cabin.enabled = false; l.hum = Src("Sound_Lift", Sta("Power/Lift_Motor"), F(-1.2f, 18.15f, 3.4f), 0f, 1.8f, 30f, false); l.doors = Sta("Power/Lift_Doors_Open"); l.arrive = K("Lift_Thud"); l.thud = K("Lift_Thud"); l.refuse = K("Refuse"); l.car = new Bounds(); l.car.SetMinMax(F(-2.15f, 17.1f, 0f), F(-0.30f, 19.2f, 2.4f)); plaEvents.lift = l; plaSources.Add(l.hum);
        }
        static Renderer[] conLamps;
        static void PlaControls()
        {
            // the starter on the edge of the pit
            group = plaWorks; var fw = Put("Flywheel", 12.95f, 8.6f, 0.62f, 0f, "none"); var st = Obj("Starter", F(12.95f, 8.6f, 0.62f), Vector3.right); var w = st.gameObject.AddComponent<SurgeWheel>(); w.wheel = fw.transform; w.axis = Vector3.right; w.loop = A<AudioClip>("Assets/Double/Audio/Dbl_Wheel.wav"); w.crank = PCrank("Crank_Starter", F(13.80f, 8.6f, 0.88f), Vector3.right);
            // the desk on the platform, looking west over the pit
            group = plaWorks; var co = Put("Console", 16.2f, 9.0f, 3.6f, 90f, "map").transform; FSolid("Console", 15.56f, 16.2f, 8.24f, 9.76f, 3.6f, 4.88f); var dc = Put("Damper_Column", 16.05f, 7.95f, 3.6f, 90f, "map").transform; FSolid("Column", 15.92f, 16.18f, 7.82f, 8.08f, 3.6f, 4.62f);
            var dw = Pivot("Damper", dc, new Vector3(0f, 1.03f, 0f)).gameObject.AddComponent<DamperWheel>(); dw.wheel = Pivot("Wheel", dc, new Vector3(0f, 1.0f, 0f)); In(dw.wheel, "Damper_Wheel", 0f, 0f, 0f, 0f); var pin = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(pin.GetComponent<Collider>()); pin.name = "Slide"; pin.transform.SetParent(dc, false); pin.transform.localScale = new Vector3(0.034f, 0.014f, 0.012f); pin.GetComponent<MeshRenderer>().sharedMaterial = PM("pred"); dw.slide = pin.transform; dw.slideOpen = new Vector3(0f, 0.66f, -0.058f); dw.slideShut = new Vector3(0f, 0.34f, -0.058f); pin.transform.localPosition = dw.slideOpen; dw.turn = new[] { K("Damper_1"), K("Damper_2"), K("Damper_3") }; dw.end = K("Damper_End"); dw.reach = 2.0f; plaStage.damper = dw;
            var blade = new GameObject("Damper_Box").transform; blade.SetParent(plaWorks, false); blade.position = F(7.7f, 9.69f, 2.2f); dw.blade = blade;
            var panel = Pivot("Panel", co, new Vector3(0f, 1.105f, 0.36f)); panel.localRotation = Quaternion.AngleAxis(18.92f, Vector3.right); var b = plaStage.gameObject.AddComponent<BlowerStart>(); Transform N(string n, string part, string glass, float x, float z) { var p = Pivot("Needle_" + n, panel, new Vector3(x, z, -0.0195f)); In(p, part, 0f, 0f, 0f, 0f); On(glass, panel, new Vector3(x, z, -0.0225f), "none").GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; return p; }
            b.needleStart = N("Starter", "Needle_L", "Glass_L", -0.46f, 0.020f); b.needleBlow = N("Blower", "Needle_L", "Glass_L", -0.18f, 0.020f); b.needleAir = N("Air", "Needle_S", "Glass_S", 0.055f, 0.028f); conLamps = Enumerable.Range(0, 4).Select(i => Lens(panel, 'R', new Vector3(0.225f, 0.105f - i * 0.068f, -0.009f), 0.95f)).ToArray();
            b.clutch = Pivot("Clutch", co, new Vector3(0.54f, 0.88f, 0.15f)); In(b.clutch, "Clutch_Arm", 0f, 0f, 0f, 0f); b.clutchLever = PButton("Clutch_Lever", co, new Vector3(0.54f, 1.18f, 0.10f), "pla.clutch", null, 2.0f); b.flywheel = w; b.damper = dw; b.fan = Named("Fan_Wheel").transform; b.shaft = Named("Shaft").transform; plaStage.blower = b; plaEvents.blower = b;
            b.motor = Src("Sound_Motor", K("Motor_Loop"), F(10.3f, 8.6f, 0f), 0f, 3.4f, 60f, false, 90f); b.air = Src("Sound_Air", K("Air_Loop"), F(7.7f, 9.6f, 2.4f), 0f, 4.2f, 70f, false, 120f); b.bearing = Src("Sound_Bearing", K("Bearing_Loop"), F(8.8f, 8.6f, -0.1f), 0f, 1.8f, 30f, false); plaSources.Add(b.motor); plaSources.Add(b.air); plaSources.Add(b.bearing); b.engage = K("Clutch"); b.growl = K("Growl"); b.screech = K("Screech"); b.drop = K("Blower_Drop"); b.catches = K("Catch");
        }
        static void PlaBoards()
        {
            group = plaWorks; var s = Put("Board_Stand", 2.75f, 4.95f, 0f, -60f, "map").transform; var o = In(s, "Board", 0f, 0.083f, 1.35f, 0f, "map").transform; var a = s.gameObject.AddComponent<BoxCollider>(); a.center = new Vector3(0f, 1.05f, 0.08f); a.size = new Vector3(0.86f, 2.1f, 0.12f); var lamps = Enumerable.Range(0, 4).Select(i => Lens(o, 'R', new Vector3(-0.34f, 0.135f - i * 0.120f, -0.082f), 1.3f)); var l = plaStage.gameObject.AddComponent<PlantLamps>(); l.glow = plaGlow; l.lamps = lamps.Concat(conLamps).ToArray(); l.click = K("Relay");
        }

        // ------------------------------------------------------------------ lamps
        public static float BayPower = 95f, BatPower = 78f, TubePowerP = 200f, BenchPower = 2.6f, PitPower = 6.5f;
        static Light PLive(string n, Transform under, Vector3 at, Vector3 to, float angle, Color c, float power, float range, float radius, bool sharp = true)
        {
            var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(under, false); l.type = LightType.Spot; var d = to - at; l.transform.SetPositionAndRotation(at, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up)); l.spotAngle = angle; l.innerSpotAngle = angle * 0.5f; l.color = c; l.intensity = power; l.range = range; l.lightmapBakeType = LightmapBakeType.Mixed; l.shadows = LightShadows.Soft; l.shapeRadius = radius; l.shadowNearPlane = 0.05f; var a = l.gameObject.AddComponent<UniversalAdditionalLightData>(); a.usePipelineSettings = false; l.shadowBias = 0.02f; l.shadowNormalBias = 0.25f;
            var so = new SerializedObject(a); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = sharp ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium; so.ApplyModifiedPropertiesWithoutUndo(); return l;
        }
        static void PlaLamps()
        {
            var fix = Group("Lamps");
            // with current: deep lamps under the hall's beams; not all of them burn
            void Bay(float x, float y, bool on, bool live) { group = fix; var g = Put("Bay_Lamp", x, y, 6.88f, 0f, "probe"); var b = Glow("Bay_Bulb", g.transform, Vector3.zero, "lens").GetComponent<Renderer>(); if (!on) return; tb.Add(b); var at = F(x, y, 6.88f - 0.47f); if (live) { pw.Add(PLive("Live_Bay", powerLamps, at, at + Vector3.down, 128f, Sodium, BayPower, 22f, 0.10f)); return; } group = powerLamps; BulbLight("L_Bay", at, Sodium, BayPower, 24f, 0.10f, Vector3.down, 132f); }
            Bay(11.25f, 7.55f, true, true); Bay(2.25f, 5.4f, true, false); Bay(15.75f, 4.2f, true, false); Bay(2.25f, 12.8f, true, false); Bay(11.25f, 13.0f, true, false); Bay(6.75f, 3.2f, false, false); Bay(6.75f, 12.8f, false, false); Bay(15.75f, 12.6f, false, false);
            Renderer TubeAt(float x, float y, float z, float yaw, bool on, bool live, float power, float pitch = 0f)
            {
                group = fix; var g = Put(on ? "P_Tube_A" : "P_Tube_C", x, y, z, yaw, "probe", null, pitch); NoShadow(g); if (!on) return null; var rs = g.GetComponentsInChildren<MeshRenderer>(); tb.AddRange(rs); var down = g.transform.rotation * Vector3.down; var at = g.transform.position + down * 0.075f; var along = g.transform.rotation * Vector3.right;
                if (live) { pw.Add(PLive("Live_Tube", powerLamps, at, at + down, 152f, Tube40, power * 0.05f, 12f, 0.25f, false)); } else { group = powerLamps; AreaLight("L_Tube", at, down, Quaternion.AngleAxis(90f, down) * along, 1.1f, 0.05f, Tube40, power); } plaBuzz.Add(Src("Sound_Tube", S("Tube_Buzz"), at, 0.05f, 0.7f, 12f, false)); return rs[0];
            }
            TubeAt(21.4f, 2.35f, 3.198f, 0f, true, true, TubePowerP * 1.8f); TubeAt(24.4f, 2.35f, 3.198f, 0f, false, false, 0f); TubeAt(20.9f, 9.7f, 3.598f, 0f, true, false, TubePowerP * 1.7f); TubeAt(24.5f, 12.3f, 3.598f, 0f, true, false, TubePowerP * 1.3f); TubeAt(20.9f, 14.8f, 3.598f, 0f, false, false, 0f);
            TubeAt(1.75f, 18.72f, 3.198f, 0f, true, false, TubePowerP * 2.7f); TubeAt(4.75f, 18.72f, 3.198f, 0f, false, false, 0f); TubeAt(8.25f, 18.72f, 3.198f, 0f, true, false, TubePowerP * 2.5f); TubeAt(13.0f, 18.72f, 3.198f, 0f, true, false, TubePowerP * 2.5f); TubeAt(17.75f, 18.72f, 3.198f, 0f, true, false, TubePowerP * 3.0f); TubeAt(21.25f, 18.72f, 3.198f, 0f, false, false, 0f);
            // over the platform: the one that will not last
            plaEvents.tube = TubeAt(17.985f, 9.2f, 5.75f, -90f, true, true, TubePowerP * 0.24f, -90f); plaEvents.tubeLight = pw[pw.Count - 1]; plaEvents.tubeBuzz = plaBuzz[plaBuzz.Count - 1];
            // the lamp in the pit
            group = fix; var cage = Put("P_Sconce@Fac", 7.75f, 5.603f, -0.75f, 180f, "none", "Pit_Lamp"); NoShadow(cage); tb.AddRange(cage.GetComponentsInChildren<MeshRenderer>()); pw.Add(PLive("Live_Pit", powerLamps, F(7.75f, 5.98f, -0.52f), F(9.2f, 9.0f, -1.0f), 145f, Work, PitPower, 9f, 0.05f, false));

            // without current: one battery lamp over every door
            void Bat(float x, float y, float z, float yaw, bool live, float power = 1f, float down = 0.75f, bool always = false)
            {
                group = fix; var g = Put("Bulkhead_On@Sta", x, y, z, yaw, "probe"); NoShadow(g); if (!always) cl.AddRange(g.GetComponentsInChildren<MeshRenderer>()); var front = g.transform.rotation * Vector3.back; var at = g.transform.position + front * 0.15f; var to = (front + Vector3.down * down).normalized; if (live) { bt.Add(PLive("Live_Battery", darkLamps, at, at + to, 140f, Emerg, BatPower * power * 0.07f, 13f, 0.10f, false)); return; } group = always ? bothLamps : darkLamps; AreaLight("L_Battery", at, to, Vector3.Cross(to, g.transform.rotation * Vector3.right), 0.62f, 0.09f, Emerg, BatPower * power);
            }
            Bat(0f, 3.7f, 2.62f, 90f, false, 2.3f); Bat(18f, 11f, 3.06f, -90f, true, 2.4f); Bat(18f, 3f, 2.52f, -90f, false, 1.9f); Bat(13f, 16f, 2.62f, 0f, false, 1.8f); Bat(0f, 14.6f, 2.9f, 90f, false, 1.8f); Bat(18f, 9.0f, 6.15f, -90f, false, 2.2f); Bat(12f, 9.75f, -0.45f, -90f, true, 2.4f, 0.35f);
            Bat(18.3f, 11f, 2.72f, 90f, false, 1.3f); Bat(22f, 16f, 2.90f, 0f, true, 1.9f); Bat(18.3f, 3f, 2.45f, 90f, false, 0.9f); Bat(26f, 3f, 2.45f, -90f, false, 0.8f); Bat(22f, 16.3f, 2.93f, 180f, false, 1.5f); Bat(16.9f, 16.3f, 2.12f, 180f, true, 1.05f, 0.35f); Bat(13f, 16.3f, 2.93f, 180f, false, 1.1f); Bat(0f, 19.55f, 2.55f, 90f, false, 1.5f); Bat(2.3f, 16.3f, 2.12f, 180f, false, 2.0f, 0.35f, true);      // the last one stays lit: the lamp at the way out burns with and without current
            plaHouse.power = pw.ToArray(); plaHouse.battery = bt.ToArray(); plaHouse.tubes = tb.ToArray(); plaHouse.cells = cl.ToArray(); plaHouse.buzz = plaBuzz.ToArray(); plaHouse.glows = new[] { PM("lens_on"), PM("P_tubes_on"), PM("bat_on"), A<Material>(FacMats + "Fac_P_sconce_on.mat") }; plaHouse.dead = new[] { PM("lens"), PM("P_tubes_glass"), PM("bat_off"), A<Material>(FacMats + "Fac_P_industrial_caged_sconce.mat") }; plaHouse.starts = new[] { K("Tube_Start_1"), K("Tube_Start_2"), K("Tube_Start_3") };
        }

        // ------------------------------------------------------------------ less work for the graphics card, nothing less to see
        /// A lamp draws shadows only of what stands in its own room (rendering layers 1 to 4: hall, switch room, workshop, gallery). Walls, doors between two rooms and everything that moves belong to all.
        static void PlaRoomsOfLight()
        {
            uint Room(Vector3 p) => p.x < 18.15f && p.z < 16.15f ? 2u : p.x >= 18.15f && p.z < 6.15f ? 4u : p.x >= 18.15f && p.z < 16.15f ? 8u : 16u; const uint all = 1 | 2 | 4 | 8 | 16;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) { uint m = all; if (r is MeshRenderer && r.transform.IsChildOf(group.root) && r.TryGetComponent<MeshFilter>(out var f) && !AssetDatabase.GetAssetPath(f.sharedMesh).EndsWith("Pla_Room.fbx")) { var b = r.bounds; b.Expand(0.5f); m = 1u; foreach (float x in new[] { b.min.x, b.center.x, b.max.x }) foreach (float z in new[] { b.min.z, b.center.z, b.max.z }) m |= Room(new Vector3(x, 0f, z)); } r.renderingLayerMask = m; EditorUtility.SetDirty(r); }
            foreach (var l in pw.Concat(bt).Append(plaEvents.relayLight)) if (l && l.TryGetComponent<UniversalAdditionalLightData>(out var a)) { a.customShadowLayers = true; a.shadowRenderingLayers = Room(l.transform.position); EditorUtility.SetDirty(a); }
        }
        /// Big props get simpler triangles for the distance (Unity's own simplifier, in copies that belong to the Plant).
        static int PlaSimpler()
        {
            const string dir = Pla + "Models/Lod"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Pla + "Models", "Lod"); int n = 0;
            foreach (var f in Object.FindObjectsByType<MeshFilter>()) { var m = f.sharedMesh; if (!m || f.GetComponentInParent<LODGroup>() || !f.transform.IsChildOf(group.root) || m.bounds.size.magnitude > 4f || AssetDatabase.GetAssetPath(m).StartsWith(dir)) continue; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3; if (t < 1500) continue; string p = dir + "/" + m.name + ".asset"; var c = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (!c) { c = Object.Instantiate(m); c.name = m.name; MeshLodUtility.GenerateMeshLods(c, -1); AssetDatabase.CreateAsset(c, p); } f.sharedMesh = c; n++; } return n;
        }

        // ------------------------------------------------------------------ probes
        static List<ReflectionProbe> plaMirrors;
        static void PlaProbeGroups()
        {
            Group("Probes"); Physics.SyncTransforms(); var at = new List<Vector3>(); void Fill(float x0, float x1, float y0, float y1, float step, params float[] hs) { foreach (var h in hs) for (float x = x0; x <= x1 + 0.01f; x += step) for (float y = y0; y <= y1 + 0.01f; y += step) { var p = F(x, y, h); if (!Physics.CheckSphere(p, 0.06f, ~(1 << 1), QueryTriggerInteraction.Ignore)) at.Add(p); } }
            Fill(0.4f, 17.7f, 0.4f, 15.7f, 1.15f, 0.2f, 1.1f, 1.9f, 3.0f); Fill(0.6f, 17.4f, 0.6f, 15.4f, 1.7f, 4.3f, 5.6f, 6.9f, 7.8f); Fill(15.7f, 17.5f, 7.9f, 15.4f, 0.75f, 3.75f, 4.7f, 5.4f); Fill(7.9f, 15.4f, 14.75f, 15.45f, 0.7f, 3.8f, 5.0f); Fill(6.2f, 11.8f, 5.7f, 10.3f, 0.7f, -1.68f, -1.0f, -0.3f); Fill(7.4f, 8.1f, 7.9f, 9.3f, 0.35f, -0.9f, -0.15f, 0.6f);
            Fill(18.5f, 25.8f, 0.9f, 5.8f, 0.8f, 0.2f, 1.1f, 1.8f, 2.8f); Fill(18.5f, 25.8f, 6.5f, 15.8f, 0.85f, 0.2f, 1.1f, 1.8f, 3.1f); Fill(0.25f, 25.8f, 16.5f, 19.2f, 0.85f, 0.2f, 1.1f, 1.8f, 2.9f); Fill(-1.9f, -0.5f, 17.4f, 18.9f, 0.7f, 0.3f, 1.2f, 2.1f);
            var g = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); g.transform.SetParent(group, false); g.probePositions = at.ToArray(); plaMirrors = new List<ReflectionProbe>();
            void Refl(string n, float x0, float x1, float y0, float y1, float z0, float z1, Vector3 eye, int imp, int size, float blend) { var p = new GameObject("Reflection_" + n).AddComponent<ReflectionProbe>(); p.transform.SetParent(group, false); var b = new Bounds(); b.SetMinMax(F(x0, y0, z0), F(x1, y1, z1)); p.transform.position = eye; p.mode = ReflectionProbeMode.Baked; p.resolution = size; p.hdr = true; p.boxProjection = true; b.Expand(blend * 2f); p.center = b.center - eye; p.size = b.size; p.importance = imp; p.blendDistance = blend; p.nearClipPlane = 0.05f; p.farClipPlane = 45f; p.clearFlags = ReflectionProbeClearFlags.SolidColor; p.backgroundColor = Color.black; p.shadowDistance = 0f; plaMirrors.Add(p); }
            Refl("Hall", 0f, 18f, 0f, 16f, 0f, 8f, F(10.2f, 12.6f, 2.0f), 1, 256, 0.3f); Refl("Hall_South", 0f, 18f, 0f, 5.4f, 0f, 8f, F(8.0f, 3.2f, 1.8f), 2, 256, 0.4f); Refl("Hall_East", 12.2f, 18f, 5.2f, 14.4f, 0f, 3.4f, F(14.9f, 10.0f, 1.7f), 3, 256, 0.3f); Refl("Pit", 6f, 12f, 5.5f, 10.5f, -1.8f, 1.5f, F(9.3f, 7.25f, -0.35f), 4, 256, 0.2f); Refl("Platform", 15.45f, 18f, 7.6f, 15.7f, 3.6f, 8f, F(17.0f, 9.3f, 5.2f), 4, 256, 0.2f);
            Refl("Switch", 18.3f, 26f, 0f, 6f, 0f, 3.2f, F(22.2f, 3.0f, 1.6f), 3, 256, 0.1f); Refl("Shop", 18.3f, 26f, 6.3f, 16f, 0f, 3.6f, F(21.0f, 10.2f, 1.6f), 3, 256, 0.1f); Refl("Store", 22.9f, 26f, 9.2f, 16f, 0f, 3.6f, F(24.2f, 12.6f, 1.6f), 4, 128, 0.1f); Refl("Gallery_E", 17f, 26f, 16.3f, 20f, 0f, 3.2f, F(20.4f, 18.0f, 1.6f), 3, 256, 0.3f); Refl("Gallery_M", 8.6f, 17f, 16.3f, 20f, 0f, 3.2f, F(13.2f, 17.9f, 1.6f), 3, 256, 0.3f); Refl("Gallery_W", 0f, 8.6f, 16.3f, 20f, 0f, 3.2f, F(3.6f, 18.0f, 1.6f), 3, 256, 0.3f); Refl("Car", -2.1f, -0.2f, 17.17f, 19.13f, 0f, 2.3f, F(-1.15f, 18.15f, 1.4f), 5, 128, 0.05f);
            plaHouse.mirrors = plaMirrors.ToArray(); Debug.Log("[plant] " + at.Count + " light probes, " + plaMirrors.Count + " reflections");
        }

        // ------------------------------------------------------------------ dust in the light, sound of the rooms, and the nine moments
        static void PlaAir()
        {
            Group("Dust"); void Specks(string n, Vector3 at, Vector3 size, int count, float big) { var g = new GameObject(n); g.transform.SetParent(group, false); g.transform.position = at; var p = g.AddComponent<ParticleSystem>(); var m = p.main; m.loop = true; m.prewarm = true; m.startLifetime = 16f; m.startSpeed = 0f; m.startSize = new ParticleSystem.MinMaxCurve(0.0013f * big, 0.0030f * big); m.maxParticles = count; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 0.95f, 0.88f, 0.5f); var e = p.emission; e.rateOverTime = count / 16f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = size; var no = p.noise; no.enabled = true; no.strength = 0.035f; no.frequency = 0.3f; no.scrollSpeed = 0.05f; var col = p.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) }); col.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = FacSpeck(); r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.maxParticleSize = 0.01f; }
            Specks("Dust_Bench", F(20.75f, 6.95f, 1.15f), new Vector3(0.6f, 0.4f, 0.5f), 44, 0.8f); Specks("Dust_Platform", F(15.2f, 9.0f, 5.0f), new Vector3(2.4f, 1.8f, 3.4f), 90, 1.2f); Specks("Dust_Hall", F(13.6f, 7.0f, 1.8f), new Vector3(3.2f, 2.4f, 4f), 110, 1.1f);
            var s = plaStage.gameObject.AddComponent<PlantSound>(); PlantSound.Room Rm(string n, float x0, float x1, float y0, float y1, float z0, float z1, float decay, int level, int high, float ratio, string tone, float loud) { var b = new Bounds(); b.SetMinMax(F(x0, y0, z0), F(x1, y1, z1)); return new PlantSound.Room { name = n, box = b, decay = decay, level = level, high = high, ratio = ratio, tone = K(tone), loud = loud }; }
            s.rooms = new[] { Rm("Car", -2.4f, -0.1f, 17f, 19.3f, -0.5f, 3f, 0.45f, -1100, -500, 0.5f, "Side_Tone", 0.05f), Rm("Pit", 6f, 12f, 5.5f, 10.5f, -3f, 0.4f, 1.7f, -500, -350, 0.62f, "Hall_Tone", 0.10f), Rm("Hall", -0.4f, 18.15f, -0.4f, 16.15f, -3f, 9f, 2.7f, -520, -420, 0.55f, "Hall_Tone", 0.15f), Rm("Switch room", 18.15f, 27f, -0.4f, 6.15f, -1f, 4f, 0.75f, -900, -450, 0.6f, "Side_Tone", 0.09f), Rm("Workshop", 18.15f, 27f, 6.15f, 16.15f, -1f, 4f, 0.95f, -950, -500, 0.58f, "Side_Tone", 0.10f), Rm("Gallery", -0.1f, 27f, 16.15f, 21f, -1f, 4f, 1.75f, -480, -300, 0.68f, "Gallery_Tone", 0.14f) };
            PlantSound.Spot Sp(string n, string clip, float x, float y, float z, float loud, float near, float far, PlantSound.When when, float pitch = 1f) => new PlantSound.Spot { name = n, clip = K(clip), at = F(x, y, z), loud = loud, near = near, far = far, pitch = pitch, when = when };
            s.spots = new[] { Sp("Draught_Riser", "Riser_Loop", 7.7f, 9.6f, 5.8f, 0.24f, 2.4f, 40f, PlantSound.When.Always), Sp("Draught_Lift", "Riser_Loop", -0.5f, 18.15f, 0.4f, 0.12f, 1.2f, 16f, PlantSound.When.Always, 1.22f), Sp("Hum_Switch", "Switch_Hum", 21.6f, 0.6f, 1.3f, 0.30f, 1.1f, 26f, PlantSound.When.Current), Sp("Hum_Handler", "Motor_Loop", 14.9f, 1.0f, 1.2f, 0.16f, 1.6f, 30f, PlantSound.When.Current, 1.55f), Sp("Hum_Duct", "Air_Loop", 9.5f, 17.8f, 2.5f, 0.17f, 1.8f, 30f, PlantSound.When.Air, 1.15f) }; s.others = plaSources.ToArray();

            var ev = plaEvents; group = plaWorks; var fl = Put("Loose_Flange", 20.3f, 19.5f, 1.63f, 0f, "none"); ev.pipe = fl.transform; ev.steam = Puff("Steam", plaWorks, true); ev.steam.transform.SetPositionAndRotation(F(20.3f, 19.34f, 1.64f), Quaternion.LookRotation(new Vector3(-0.12f, 0.30f, -1f))); var hk = Put("P_Crane_Hook", 13.5f, 10.8f, 6.30f - 0.751f, 0f, "none"); ev.hook = hk.transform; var flap = Put("Duct_Flap", 2.65f, 17.64f, 2.36f, 0f, "none"); ev.flap = flap.transform; ev.grit = Grit("Grit", plaWorks, F(17.9f, 11f, 2.35f), Vector3.down, false); ev.glow = plaGlow;
            ev.blow = K("Blow"); ev.scrape = K("Bar_Slide"); ev.hiss = K("Air_Burst"); ev.buzz = K("Relay_Buzz"); ev.snap = K("Relay_Snap"); ev.groan = K("Fan_Groan"); ev.tick = K("Hook_Tick"); ev.upstairs = K("Upstairs"); ev.die = S("Tube_Die"); ev.flapFall = K("Flap_Fall"); ev.dust = S("Dust_Fall"); ev.chatter = Ks("Chatter"); ev.drip = Ks("Drip");
            PlantEvents.Spot E(string n, float x, float y, float z, float radius, float view, float calm, float floor = 0f, float gap = 0f) => new PlantEvents.Spot { gap = gap, name = n, at = F(x, y, z), radius = radius, view = view, calm = calm, floor = floor };
            ev.spots = new[] { E("shutter", 17.9f, 11f, 1.3f, 2.5f, 62f, 1.2f), E("air", 20.3f, 19.4f, 1.63f, 2.5f, 62f, 2f), E("relay", 21.4f, 5.55f, 1.85f, 3.35f, 74f, 0.6f), E("fan", 9.0f, 8.6f, -0.15f, 2.6f, 75f, 1.4f, -1.8f, 8f), E("hook", 13.5f, 10.8f, 3.6f, 3.6f, 58f, 2f), E("upstairs", 17.6f, 3.0f, 1.6f, 1.5f, 180f, 3f), E("lamp", 17.9f, 9.2f, 5.75f, 3.7f, 70f, 1.5f, 3.6f), E("flap", 2.65f, 17.85f, 2.3f, 2.9f, 62f, 2f), E("lift", 0.05f, 18.63f, 2.63f, 4.0f, 55f, 1f) };
            foreach (var o in new[] { plaWorks }) foreach (var r in o.GetComponentsInChildren<MeshRenderer>(true)) if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.ContributeGI) == 0) r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        }
        static VolumeProfile PlaPost()
        {
            const string path = Pla + "Pla_Post.asset"; var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); if (!p) { AssetDatabase.CopyAsset(Root + "Hea_Post.asset", path); p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path); }
            if (p.TryGet<ColorAdjustments>(out var a)) { a.postExposure.Override(1.10f); a.contrast.Override(12f); a.saturation.Override(-4f); } if (p.TryGet<WhiteBalance>(out var w)) { w.temperature.Override(-8f); w.tint.Override(-2f); } if (p.TryGet<Bloom>(out var b)) { b.intensity.Override(0.14f); b.threshold.Override(1.5f); } foreach (var c in p.components) EditorUtility.SetDirty(c); EditorUtility.SetDirty(p); return p;
        }

        // ------------------------------------------------------------------ light, twice
        static int plaState = -1; static string plaPlaces; public static string PlaNews = "";
        /// Shows one state in the editor: which lamps are there, which glass glows.
        public static void PlaShow(bool on)
        {
            var h = Object.FindAnyObjectByType<PlantLight>(); var w = GameObject.Find("World").transform; w.Find("Lamps_Dark").gameObject.SetActive(!on); w.Find("Lamps_Power").gameObject.SetActive(on); foreach (var l in h.power) if (l) l.enabled = on; foreach (var l in h.battery) if (l) l.enabled = !on; foreach (var t in h.tubes) h.Dress(t, on); foreach (var c in h.cells) h.Dress(c, !on);
        }
        /// What cannot be seen from a place is not drawn from there.
        public static string PlaCull() { int walls = 0; foreach (var f in Object.FindObjectsByType<MeshFilter>()) { var g = f.gameObject; var fl = GameObjectUtility.GetStaticEditorFlags(g); if (fl == 0) continue; bool solid = (AssetDatabase.GetAssetPath(f.sharedMesh).EndsWith("Pla_Room.fbx") && g.name != "Marks" && g.name != "Frames") || g.name.StartsWith("Handler"); if (solid) walls++; GameObjectUtility.SetStaticEditorFlags(g, solid ? fl | StaticEditorFlags.OccluderStatic : fl & ~StaticEditorFlags.OccluderStatic); }      // only what is solid hides anything: never the wire of the cage
            StaticOcclusionCulling.smallestOccluder = 1.2f; StaticOcclusionCulling.smallestHole = 0.12f; StaticOcclusionCulling.backfaceThreshold = 100f; bool ok = StaticOcclusionCulling.Compute(); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); return $"occlusion {ok}, {walls} walls, {StaticOcclusionCulling.umbraDataSize / 1024} KB"; }
        public static string PlaBake(bool final)
        {
            var scene = EditorSceneManager.GetActiveScene(); if (scene.path != PlaScene) return "[plant] open the plant first"; const string path = Pla + "Pla_Lighting.lighting"; var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path); if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true; s.realtimeGI = false; s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU; s.directionalityMode = LightmapsMode.CombinedDirectional; s.mixedBakeMode = MixedLightingMode.IndirectOnly; s.lightmapResolution = final ? 26f : 9f; s.lightmapMaxSize = 2048; s.lightmapPadding = 4; s.lightmapCompression = LightmapCompression.HighQuality; s.ao = false; s.directSampleCount = final ? 128 : 32; s.indirectSampleCount = final ? 768 : 128; s.environmentSampleCount = 16; s.maxBounces = 6; s.minBounces = 2; s.lightProbeSampleCountMultiplier = 4f; s.prioritizeView = false; s.filteringMode = LightingSettings.FilterMode.Auto; s.albedoBoost = 1f; s.indirectScale = 1f; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); Lightmapping.SetLightingSettingsForScene(scene, s);
            plaState = 0; plaPlaces = null; PlaNews = "dark is baking"; Lightmapping.bakeCompleted -= PlaBaked; Lightmapping.bakeCompleted += PlaBaked; PlaShow(false); Lightmapping.ClearLightingDataAsset(); return Lightmapping.BakeAsync() ? "bake started" : "bake REFUSED";
        }
        static string Places() => string.Join(";", Object.FindObjectsByType<MeshRenderer>().Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < 65534).OrderBy(r => GlobalObjectId.GetGlobalObjectIdSlow(r).ToString()).Select(r => r.lightmapIndex + ":" + r.lightmapScaleOffset.ToString("F5")));
        static void PlaBaked()
        {
            if (EditorSceneManager.GetActiveScene().path != PlaScene) { Lightmapping.bakeCompleted -= PlaBaked; plaState = -1; return; } var h = Object.FindAnyObjectByType<PlantLight>(); string tag = plaState == 0 ? "Dark" : "Lit"; var s = Keep(tag, h); if (plaState == 0) h.dark = s; else h.lit = s; EditorUtility.SetDirty(h);
            if (plaState == 0) { plaPlaces = Places(); plaState = 1; PlaNews = "lit is baking"; PlaShow(true); EditorApplication.delayCall += () => { if (!Lightmapping.BakeAsync()) PlaNews = "second bake REFUSED"; }; return; }
            Lightmapping.bakeCompleted -= PlaBaked; plaState = -1; bool same = Places() == plaPlaces; if (!same) Debug.LogError("[plant] the two light states do not share their places in the light maps"); foreach (var p in h.mirrors) EditorUtility.SetDirty(p); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); PlaNews = $"done: {s.color.Length} light maps a state, places {(same ? "the same" : "DIFFERENT")}, {(s.probes ? s.probes.values.Length / 27 : 0)} probes";
        }
        /// Copies what the bake just made, so that the next one cannot overwrite it.
        static PlantLight.State Keep(string tag, PlantLight h)
        {
            const string dir = Pla + "Light"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Pla.TrimEnd('/'), "Light"); foreach (var f in Directory.GetFiles(dir, tag + "_*").Where(q => !q.EndsWith(".meta"))) AssetDatabase.DeleteAsset(f.Replace('\\', '/')); var s = new PlantLight.State(); var maps = LightmapSettings.lightmaps;
            T2 Copy<T2>(Object from, string name) where T2 : Object { if (!from) return null; string p = AssetDatabase.GetAssetPath(from), to = dir + "/" + tag + "_" + name + Path.GetExtension(p); if (!AssetDatabase.CopyAsset(p, to)) Debug.LogError("[plant] could not keep " + p); return AssetDatabase.LoadAssetAtPath<T2>(to); }
            s.color = maps.Select((m, i) => Copy<Texture2D>(m.lightmapColor, "Color_" + i)).ToArray(); s.dir = maps.Select((m, i) => Copy<Texture2D>(m.lightmapDir, "Dir_" + i)).ToArray(); s.mirrors = h.mirrors.Select((m, i) => Copy<Cubemap>(m.bakedTexture, "Mirror_" + i)).ToArray();
            var pr = LightmapSettings.lightProbes; if (pr) { var a = ScriptableObject.CreateInstance<PlantProbes>(); var b = pr.bakedProbes; a.values = new float[b.Length * 27]; for (int i = 0, k = 0; i < b.Length; i++) for (int c = 0; c < 3; c++) for (int j = 0; j < 9; j++) a.values[k++] = b[i][c, j]; AssetDatabase.CreateAsset(a, dir + "/" + tag + "_Probes.asset"); s.probes = a; } return s;
        }
    }
}
