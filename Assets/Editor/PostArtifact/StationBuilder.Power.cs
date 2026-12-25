using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The second half of the station's builder: the power chain and what stands along it.
    ///   the drive between the two tanks (x 31.15, z 294.55) with its stand -> transfer switch (pump hall, east wall) -> lamps on the switchgear ->
    ///   Room 380: board, generator set, control desk, office, workshop, stores -> service lift (east wall, z 287.5); the fenced stairs beside it.
    /// Models: station_hero.py (sets twin, panel, gen, lift, work), station_extra.py, station_props.py. Positions inside a model are Blender's
    /// (x across, y into the wall, z up), as in those scripts: On() turns them into Unity's.
    /// </summary>
    public static partial class StationBuilder
    {
        static readonly Color Red = new Color(1f, 0.085f, 0.035f), Amber = new Color(1f, 0.47f, 0.05f), Green = new Color(0.10f, 1f, 0.26f);
        static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(Mats + n + ".mat");
        static AudioClip[] Snd(string start) => StationSound.Clips(start, "/Power");
        static AudioClip Snd1(string start) => Snd(start).FirstOrDefault();

        static void PowerMaterials()
        {
            foreach (var n in new[] { "Sta_Twin", "Sta_Stand", "Sta_Gen", "Sta_Lift", "Sta_Work" })
            {
                MapImport(Tex + n + "_Color.png", 0); MapImport(Tex + n + "_Normal.png", 1); MapImport(Tex + n + "_Mask.png", 2);
                Maps(Surf(n, 4, Color.white, 1f, ("_Grime", 0.22f), ("_Dust", 0.25f), ("_Tone", 0.05f)), n, ".png", ".png");
            }
            MapImport(Tex + "Sta_Paper.png", 0); var p = Surf("Sta_paper", 4, C(0.80f, 0.78f, 0.72f), 0.5f, ("_Grime", 0.4f), ("_Dust", 0.2f), ("_Tone", 0.1f)); p.SetTexture("_BaseMap", T("Sta_Paper.png")); p.SetTexture("_NormalMap", null); p.SetTexture("_MaskMap", T("Sta_Flat_Mask.png"));
            Sheet("Sta_Chain", 3.5355f);
            Lit("Sta_signal", C(0.05f, 0.05f, 0.05f), 0f, 0.88f, Color.black); Lit("Sta_warm", C(0.45f, 0.43f, 0.38f), 0f, 0.85f, Color.black);
            Transparent(Lit("Sta_glass", new Color(0.72f, 0.80f, 0.77f, 0.11f), 0f, 0.94f));
            // Room 380's own floor: the green way goes on to the lift, red where nothing may stand
            var f = Surf("Sta_floor380", 1, C(0.62f, 0.62f, 0.61f), 1.15f, ("_TileMeters", 3f), ("_Tone", 0.24f), ("_Grime", 0.6f), ("_FloorDirt", 0f)); Maps(f, "Sta_Floor"); f.SetColor("_ColA", C(0.080f, 0.158f, 0.140f)); f.SetColor("_ColB", C(0.225f, 0.044f, 0.030f)); f.SetColor("_ColC", C(0.42f, 0.42f, 0.37f));
            f.SetVector("_A0", new Vector4(77.4f, 100.7f, 286.55f, 288.45f)); f.SetVector("_C0", new Vector4(77.4f, 100.7f, 286.45f, 286.55f)); f.SetVector("_C1", new Vector4(77.4f, 100.7f, 288.45f, 288.55f)); f.SetVector("_B0", new Vector4(86.75f, 91.25f, 278.4f, 279.45f)); f.SetVector("_B1", new Vector4(100.8f, 102.05f, 285.9f, 289.1f)); f.SetVector("_B2", new Vector4(101f, 102.38f, 291.6f, 295f));
            f.SetVector("_W0", new Vector4(96.2f, 97.3f, 289.9f, 290.7f)); f.SetVector("_D0", new Vector4(92.2f, 95.4f, 289.4f, 291.2f)); f.SetVector("_D1", new Vector4(83f, 86f, 279.6f, 281.2f));
            // the terminal: dark, "waiting for supply", "lift ready". The picture is a cell of the lettering sheet
            void Term(string name, string cell, float k)
            {
                var m = Lit(name, C(0.010f, 0.012f, 0.011f), 0f, 0.86f, cell == null ? (Color?)null : new Color(0.55f, 1f, 0.66f) * k); if (cell == null) return; var r = PaperCell(cell);
                m.SetTexture("_EmissionMap", T("Sta_Paper.png")); m.SetTextureScale("_BaseMap", r.size); m.SetTextureOffset("_BaseMap", r.position);
            }
            Term("Sta_term", null, 0f); Term("Sta_term_a", "term_a", 1.5f); Term("Sta_term_b", "term_b", 1.7f);
            foreach (var n in new[] { "Sta_P_Meter2", "Sta_P_WallLamp2" }) if (Mat(n)) Transparent(Lit(n, new Color(0.8f, 0.82f, 0.82f, 0.12f), 0f, 0.92f));
        }

        static Rect PaperCell(string name)
        {
            var m = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText("ArtSource/Blender/PostArtifact/station_paper.json"), "\"" + name + "\":\\s*\\[(\\d+),\\s*(\\d+),\\s*(\\d+),\\s*(\\d+)");
            float F(int i) => float.Parse(m.Groups[i].Value); return new Rect(F(1) / 4096f, 1f - (F(2) + F(4)) / 4096f, F(3) / 4096f, F(4) / 4096f);
        }

        // ------------------------------------------------------------------ placing
        static Transform lightFrom;      // where the parts placed now take their light (one thing should not be lit in patches)
        static Transform Knot(string n, float x, float y, float z, float yaw)
        { var t = new GameObject(n).transform; t.SetParent(group, false); t.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); return t; }
        static Transform Joint(Transform p, string n, float x, float y, float z, float tilt = 0f)
        { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = new Vector3(x, z, y); t.localRotation = Quaternion.Euler(tilt, 0f, 0f); return t; }
        static Transform LightAt(float x, float y, float z) { var t = new GameObject("LightHere").transform; t.SetParent(group, false); t.position = new Vector3(x, y, z); return t; }
        /// A part on a thing: Blender's coordinates, Unity's angles. Gi.None: it moves.
        static Transform On(Transform p, string part, float x, float y, float z, Gi gi = Gi.None, float ax = 0f, float ay = 0f, float az = 0f, float scale = 1f, float far = 0.05f)
        {
            var g = Put(part, 0, 0, 0, 0, gi, scale, far); g.transform.SetParent(p, false); g.transform.localPosition = new Vector3(x, z, y); g.transform.localRotation = Quaternion.Euler(ax, ay, az);
            if (gi == Gi.None) foreach (var t in g.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            if (gi != Gi.Map && lightFrom) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.probeAnchor = lightFrom; return g.transform;
        }
        static SignalLamp Lens(Transform p, float x, float y, float z, Color c, float ay = 0f, float size = 1f, float spill = 0f)
        {
            var t = On(p, "Lens", x, y, z, Gi.None, 0, ay); t.localScale = Vector3.one * size; var s = t.gameObject.AddComponent<SignalLamp>(); s.lens = t.GetComponent<Renderer>(); s.lens.shadowCastingMode = ShadowCastingMode.Off; s.color = c;
            if (spill > 0f) { s.spill = Glow(t, new Vector3(0, 0, -0.10f), LightType.Point, 1.6f, spill, c); s.spillPower = spill; s.spill.enabled = false; } return s;
        }
        static Light Glow(Transform p, Vector3 at, LightType type, float range, float power, Color c)
        { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(p, false); l.transform.localPosition = at; l.type = type; l.range = range; l.intensity = power; l.color = c; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; l.enabled = false; return l; }      // off in the saved scene: its script switches it on, and the mirrors are baked without it
        static ThrowLever Throw(Transform p, string n, float x, float y, float z, float reach, float seconds, string verb, string back, params ThrowLever.Mover[] movers)
        {
            var g = Joint(p, n, x, y, z).gameObject; var t = g.AddComponent<ThrowLever>(); t.reach = reach; t.seconds = seconds; t.verb = verb; t.verbBack = back; t.movers = movers; t.output = StationSound.Group("Doors");
            t.throwClip = Snd1("Lever_Throw"); t.backClip = Snd1("Lever_Back"); t.refuseClip = Snd1("Lever_Refuse"); return t;
        }
        static ThrowLever.Mover Mv(Transform t, Vector3 off, Vector3 on, Vector3 slide = default) => new ThrowLever.Mover { what = t, off = off, on = on, slide = slide };
        static LoopSound Loop(Transform p, string n, Vector3 at, string clip, Bounds room, float near = 2.5f, float far = 40f)
        { var l = new GameObject(n).AddComponent<LoopSound>(); l.transform.SetParent(p, false); l.transform.position = at; l.clip = Snd1(clip); l.room = room; l.near = near; l.far = far; l.output = StationSound.Group("Doors"); return l; }
        /// A piece of furniture, with a box around it that stops the player.
        static GameObject Furn(string part, float x, float y, float z, float yaw, bool solid = true, Gi gi = Gi.Probe, float scale = 0.9f)
        {
            var g = Put(part, x, y, z, yaw, gi, scale); if (solid) { var m = g.GetComponentInChildren<MeshFilter>().sharedMesh.bounds; var b = g.AddComponent<BoxCollider>(); b.center = m.center; b.size = m.size; }
            else if (!g.GetComponent<LODGroup>()) { var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(0.006f, g.GetComponentsInChildren<Renderer>()) }); l.RecalculateBounds(); }      // small things are not drawn from across the hall
            return g;
        }
        /// a tool that stands upright in its file, laid down flat
        static void Lay(string part, float x, float y, float z, float yaw)
        {
            var g = Furn(part, x, y, z, yaw, false); g.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90f, 0, 0); var r = g.GetComponentsInChildren<Renderer>(); float low = float.MaxValue; foreach (var q in r) low = Mathf.Min(low, q.bounds.min.y); g.transform.position += Vector3.up * (y - low);
        }
        /// Shelving. Letters from the top board down: A-D files, x boxes, y one box, - empty.
        static void Shelf(float x, float z, float yaw, string load)
        {
            var k = Knot("Shelf", x, 0, z, yaw); On(k, "Work_Shelf", 0, 0, 0, Gi.Map, scale: 0.8f); var b = k.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, 1.0f, 0); b.size = new Vector3(1.04f, 2.0f, 0.5f); var h = new[] { 1.98f, 1.50f, 1.04f, 0.58f, 0.12f };
            for (int i = 0; i < load.Length; i++)
            {
                char c = load[i]; if (c >= 'A' && c <= 'D') On(k, "Work_Row_" + c, 0, -0.23f, h[i], Gi.Probe); int s = Mathf.Abs((int)(x * 13f + z * 7f)) + i;
                if (c == 'x' || c == 'y') On(k, "Work_Box_" + "ABC"[s % 3], c == 'x' ? -0.23f : 0.12f, 0.01f * (s % 3 - 1), h[i], Gi.Probe, 0, (s % 5 - 2) * 1.6f); if (c == 'x') On(k, "Work_Box_" + "ABC"[(s + 1) % 3], 0.22f, 0.01f, h[i], Gi.Probe, 0, (s % 7 - 3) * 1.3f);
            }
        }

        // ------------------------------------------------------------------ what the wiring needs from the placing
        static StationPower power; static readonly List<TubeRelight> relit = new List<TubeRelight>(); static readonly List<Light> battery = new List<Light>(); static readonly List<Renderer> batteryLens = new List<Renderer>(); static Renderer liftLamp;
        static Bounds PumpHall => Box(22f, 44.2f, -2f, 7f, 279f, 297f); static Bounds Hall380 => Box(75.3f, 106f, -1f, 6.2f, 277.4f, 297.6f);
        static void Relit(GameObject g)
        {
            var r = g.GetComponent<MeshRenderer>(); GameObjectUtility.SetStaticEditorFlags(g, 0); var t = g.AddComponent<TubeRelight>(); t.tube = r; t.slot = System.Array.FindIndex(r.sharedMaterials, q => q && q.name == "Sta_tube"); t.glow = Tube * 95f; t.power = 3.2f;
            t.lamp = Glow(g.transform, new Vector3(0, -0.12f, 0), LightType.Point, 7.5f, 3.2f, Tube); relit.Add(t);
        }

        static void Power()
        {
            relit.Clear(); battery.Clear(); batteryLens.Clear(); Group("Power"); power = group.gameObject.AddComponent<StationPower>(); power.output = StationSound.Group("Doors");
            power.clutch = Snd1("Clutch_Engage"); power.grind = Snd1("Clutch_Grind"); power.contactor = Snd1("Contactor"); power.relay = Snd1("Relay_01"); power.starter = Snd1("Generator_Start");
            Drive(); Transfer(); Generator(); Lift(); Stairs(); lightFrom = null; Workplace();
        }

        // ================================================================== the two machines
        static void Drive()
        {
            var twin = Knot("TwinDrive", 31.15f, 0, 294.55f, 0); lightFrom = LightAt(31.15f, 1.6f, 292.5f); On(twin, "Twin_Frame", 0, 0, 0, Gi.Map, far: 0.08f);
            var sealOne = On(twin, "Twin_Seal", -1.55f, 0, 1.72f); var sealTwo = On(twin, "Twin_Seal", 1.55f, 0, 1.72f, ay: 180f); var w1 = On(twin, "Twin_Wheel_1", -0.73f, 0, 1.72f); var w2 = On(twin, "Twin_Wheel_2", 0.73f, 0, 1.72f);
            power.dog = On(twin, "Twin_Dog", 0.115f, 0, 1.72f); power.fork = On(twin, "Twin_Fork", 0.13f, 0, 0.33f);
            Solid("Drive", 29.55f, 32.75f, 0, RailStop, 293.02f, 295.67f); Solid("DriveFeed", 31.5f, 31.9f, 0, 0.10f, 295.6f, 297f);

            var st = Knot("Stand", 31.15f, 0, 293.02f, 0); On(st, "Stand", 0, 0, 0, Gi.Map, scale: 1.3f); var board = Joint(st, "Board", 0, 0.27f, 0.96f, 9f);
            power.pointer = On(board, "Stand_Pointer", 0, 0, 0.30f); On(st, "Pilot", 0, 0.352f, 1.507f); power.together = Lens(st, 0, 0.322f, 1.507f, Green, spill: 0.25f);
            TwinMachine Machine(int i, string tank, Transform wheel, Transform seal)
            {
                float s = i == 0 ? -1f : 1f; var m = Joint(twin, "Machine_" + (i + 1), s * 0.95f, 0, 1.55f).gameObject.AddComponent<TwinMachine>(); m.wheel = wheel; m.marker = On(board, "Stand_Marker", s * 0.69f, 0, 0.30f); m.needle = On(board, "Stand_Needle", s * 0.36f, 0, 0.30f);
                m.shakes = new[] { world.Find("Rooms/" + tank), seal }; m.red = Lens(board, s * 0.935f, 0, 0.39f, Red); m.amber = Lens(board, s * 0.935f, 0, 0.305f, Amber); m.green = Lens(board, s * 0.935f, 0, 0.22f, Green);
                m.goodAt = i == 0 ? 0.62f : 0.37f; m.gain = i == 0 ? 1.6f : 1.3f; m.voice = i == 0 ? 1f : 0.94f; m.beats = Snd("Machine_Beat_").Skip(i).Concat(Snd("Machine_Beat_").Take(i)).ToArray(); m.knocks = Snd("Machine_Knock_"); m.output = power.output;
                var at = new Vector3(i == 0 ? 27.9f : 34.6f, 1.5f, 294.3f); m.hum = Loop(m.transform, "Hum", at, "Machine_Hum", PumpHall); m.rattle = Loop(m.transform, "Rattle", at, "Machine_Rattle", PumpHall, 2f, 32f); return m;
            }
            power.one = Machine(0, "Tank_1", w1, sealOne); power.two = Machine(1, "Tank_2", w2, sealTwo);
            Regulator Reg(int i)
            {
                float s = i == 0 ? -1f : 1f; var root = Joint(st, "Regulator_" + (i + 1), s * 0.47f, 0.098f, 0.776f); var r = root.gameObject.AddComponent<Regulator>(); r.handle = On(root, "Stand_Regulator", 0, 0, 0); r.focus = Joint(root, "Focus", 0, -0.02f, 0.30f); r.reach = 2.1f; r.swing = 32f; r.length = 0.34f;
                r.value = i == 0 ? 0.18f : 0.85f; r.clicks = Snd("Detent_"); r.output = power.output; r.handle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(32f, -32f, r.value)); return r;
            }
            power.regulatorOne = Reg(0); power.regulatorTwo = Reg(1);
            ThrowLever Start(int i)
            {
                float s = i == 0 ? -1f : 1f; var h = On(st, "Stand_Start", s * 0.88f, 0.119f, 0.941f, ax: i == 0 ? -20f : 20f); var t = Throw(st, "Start_" + (i + 1), s * 0.88f, 0.09f, 1.08f, 2.1f, 0.22f, "act.start", "act.stop", Mv(h, new Vector3(-20f, 0, 0), new Vector3(20f, 0, 0))); t.bothWays = true; return t;
            }
            power.startOne = Start(0); power.startTwo = Start(1);
            var c = On(st, "Stand_Couple", 0, 0.085f, 0.10f, ax: 13f); power.couple = Throw(st, "Coupling", 0, 0.0f, 0.99f, 2.1f, 0.45f, "act.pull", "act.pull", Mv(c, new Vector3(13f, 0, 0), new Vector3(-24f, 0, 0))); power.couple.refusal = 0.55f;
            power.dogTravel = 0.159f; power.forkAngle = 3.3f; power.DogRest = -0.615f;
            Put("Hall_Feed_A", 0, 0, 0); foreach (var n in new[] { "Hall_Feed_N", "Hall_Feed_E" }) Follow(Put(n, 0, 0, 0), 2.86f);
        }

        // ================================================================== switch and switchgear
        static void Transfer()
        {
            lightFrom = LightAt(43.1f, 1.6f, 291.3f); var tr = Knot("TransferSwitch", 44f, 0, 291.3f, 90f); On(tr, "Transfer_Box", 0, 0, 0, Gi.Map, scale: 1.2f); var h = On(tr, "Transfer_Handle", 0.43f, -0.36f, 1.27f, az: -131.8f); var b = On(tr, "Transfer_Blades", 0, -0.14f, 1.12f, ax: -51.6f);
            power.transferNeedle = On(tr, "Transfer_Needle", 0.43f, -0.36f, 1.90f, az: 120f); power.incoming = new[] { -0.42f, -0.18f, 0.06f }.Select(x => Lens(tr, x, -0.36f, 1.86f, Amber, spill: 0.12f)).ToArray();
            power.transfer = Throw(tr, "Switch", 0.40f, -0.46f, 1.20f, 2.5f, 0.34f, "act.switch", "act.switch", Mv(h, new Vector3(0, 0, -131.8f), Vector3.zero), Mv(b, new Vector3(-51.6f, 0, 0), Vector3.zero)); power.transfer.throwClip = Snd1("Transfer_Throw"); power.transfer.refusal = 0.10f;
            power.arc = Glow(tr, new Vector3(-0.18f, 1.40f, -0.24f), LightType.Point, 6f, 14f, new Color(0.62f, 0.78f, 1f)); power.arc.enabled = false; Solid("Transfer", 43.62f, 44f, 0, 2.26f, 290.64f, 291.96f);
            // the lamps that show how far the supply has come: along the switchgear, then on the piers of the door hall
            lightFrom = null; var lamps = new List<SignalLamp>(); void Lamp(float x, float y, float z) { var k = Knot("Pilot", x, y, z, 0); On(k, "Pilot", 0, 0, 0, Gi.Probe); lamps.Add(Lens(k, 0, -0.03f, 0, Green, spill: 0.30f)); }
            foreach (int i in new[] { 1, 4, 7, 10, 13 }) Lamp(45.4f + 0.602f * i + 0.301f, 2.27f, 289.73f); foreach (var x in new[] { 61.9f, 67.7f, 73.4f }) Lamp(x, 2.30f, 291.08f); power.feeders = lamps.ToArray();
        }

        // ================================================================== Room 380: the set and its desk
        static void Generator()
        {
            Put("Gen_Plinth", 0, 0, 0, 0, Gi.Map, 0.8f); Solid("Plinth", 87.75f, 93.35f, 0, 0.22f, 280.72f, 282.88f); Solid("Generator", 87.95f, 93.2f, 0.22f, 2.5f, 281.05f, 282.62f);
            lightFrom = LightAt(90.5f, 2.6f, 283.4f); var gs = Knot("GeneratorSet", 90.5f, 0.22f, 281.8f, 180f); On(gs, "Gen_Base", 0, 0, 0, Gi.Map, scale: 0.9f, far: 0.08f); var body = On(gs, "Gen_Body", 0, 0, 0, Gi.Probe, far: 0.08f); var rotor = On(gs, "Gen_Rotor", 0, 0, 1.06f);
            var g = gs.gameObject.AddComponent<GeneratorSet>(); g.turning = new[] { rotor }; g.shakes = new[] { body }; g.hum = Loop(gs, "Hum", new Vector3(90.5f, 1.4f, 281.8f), "Generator_Hum", Hall380, 3f, 45f); g.whine = Loop(gs, "Whine", new Vector3(91.6f, 1.4f, 281.8f), "Generator_Whine", Hall380, 2f, 26f); power.generator = g;
            // the board on the south wall: the same units as in the gallery
            const float W = 0.602f, Z = 278.4f; string row = "BADCABC"; for (int i = 0; i < row.Length; i++) { float x = 91.11f - W * i; Put("MCC_" + row[i], x, 0, Z, 180f, Gi.Map, 0.9f, 0.10f); Put("MCC_Duct", x, 0, Z, 180f, Gi.Map, 0.5f, 0.05f); }
            Put("MCC_End", 91.11f, 0, Z, 180f, Gi.Map); Put("MCC_End_R", 91.11f - W * row.Length, 0, Z, 180f, Gi.Map); Solid("Board380", 91.11f - W * row.Length - 0.02f, 91.13f, 0, 2.42f, 277.6f, Z + 0.02f);
            Follow(Put("R380_Feed_W", 0, 0, 0), 4.4f); Follow(Put("R380_Feed_S", 0, 0, 0), 4.4f); Follow(Put("R380_Feed_L", 0, 0, 0), 3.45f); Put("R380_Feed_E", 0, 0, 0); Put("R380_FloorDuct", 0, 0, 0); Put("R380_Hoist", 0, 0, 0, 0, Gi.Probe, 1f, 0.12f);

            lightFrom = LightAt(89.5f, 1.7f, 285.6f); var ds = Knot("ControlDesk", 89.5f, 0, 284.9f, 180f); On(ds, "Desk", 0, 0, 0, Gi.Map, scale: 1.3f); var board = Joint(ds, "Board", 0, 0.30f, 1.0f, 14f); var slope = Joint(ds, "Slope", 0, 0, 0.935f, -12.2f); Solid("Desk", 88.52f, 90.48f, 0, 1.47f, 284.30f, 284.90f);
            Transform Needle(float x) { var t = On(board, "Stand_Needle", x, 0, 0.27f); t.localScale = Vector3.one * 0.92f; return t; } g.needleSupply = Needle(-0.66f); g.needleSpeed = Needle(-0.22f); g.needleVolts = Needle(0.22f); g.needleAmps = Needle(0.66f);
            g.supply = Lens(board, -0.775f, 0, 0.075f, Amber); g.running = Lens(board, -0.335f, 0, 0.075f, Green); g.excited = Lens(board, 0.105f, 0, 0.075f, Green); g.liftOut = Lens(board, 0.545f, 0, 0.075f, Green);
            var key = On(slope, "Desk_Start", -0.44f, 0.16f, 0.021f, ay: -51.6f); var fl = On(slope, "Desk_Feeder", 0.48f, 0.155f, -0.03f, ax: -25.8f);
            g.start = Throw(ds, "Start", -0.44f, 0.12f, 1.02f, 2.2f, 0.26f, "act.start", "act.start", Mv(key, new Vector3(0, -51.6f, 0), new Vector3(0, 20f, 0))); g.feeder = Throw(ds, "Feeder", 0.48f, 0.08f, 1.10f, 2.2f, 0.36f, "act.switch", "act.switch", Mv(fl, new Vector3(-25.8f, 0, 0), new Vector3(25.8f, 0, 0)));
        }

        // ================================================================== the lift
        static void Lift()
        {
            lightFrom = LightAt(101.6f, 1.6f, 287.5f); var lf = Knot("ServiceLift", 102.4f, 0, 287.5f, 90f); On(lf, "Lift_Front", 0, 0, 0, Gi.Map, scale: 0.9f, far: 0.08f); On(lf, "Lift_Car", 0, 0, 0, Gi.Map, scale: 0.7f);
            Transform Leaf(string n, float mid, float high) { var t = On(lf, n, 0, 0, 0); foreach (var q in t.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(q.gameObject, StaticEditorFlags.ContributeGI); foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes; var b = t.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, mid, 0.4025f); b.size = new Vector3(2.7f, high, 0.12f); return t; }      // shut while the light is baked: the car keeps its own
            var l = lf.gameObject.AddComponent<ServiceLift>(); power.lift = l; l.upper = Leaf("Lift_Upper", 1.99f, 1.33f); l.lower = Leaf("Lift_Lower", 0.657f, 1.31f); l.needle = On(lf, "Lift_Needle", 0, -0.153f, 3.0136f, az: 14f);
            l.dead = new[] { Lens(lf, 1.825f, -0.079f, 1.09f, Red, spill: 0.12f), Lens(lf, -0.375f, -0.16f, 3.15f, Red, size: 1.41f, spill: 0.35f) }; l.ready = new[] { Lens(lf, 1.915f, -0.079f, 1.09f, Green, spill: 0.12f), Lens(lf, 0.375f, -0.16f, 3.15f, Green, size: 1.41f, spill: 0.35f), Lens(lf, -1.223f, 1.0f, 1.56f, Green, -90f) }; l.moving = new[] { Lens(lf, -1.223f, 1.10f, 1.56f, Amber, -90f) };
            var b1 = On(lf, "Lift_Button", 1.87f, -0.080f, 1.23f); var b2 = On(lf, "Lift_Button", -1.222f, 1.05f, 1.40f, ay: -90f);
            ThrowLever Button(string n, float x, float y, float z, Transform b, Vector3 turn, Vector3 slide, string verb) { var t = Throw(lf, n, x, y, z, 2.3f, 0.09f, verb, verb, Mv(b, turn, turn, slide)); t.button = true; t.throwClip = Snd1("Button"); return t; }
            l.call = Button("Call", 1.87f, -0.11f, 1.23f, b1, Vector3.zero, new Vector3(0, 0, 0.008f), "act.call"); l.panel = Button("Panel", -1.19f, 1.05f, 1.40f, b2, new Vector3(0, -90f, 0), new Vector3(-0.008f, 0, 0), "act.push");
            liftLamp = On(lf, "Lift_Lamp", 0, 0, 0).GetComponent<Renderer>(); liftLamp.shadowCastingMode = ShadowCastingMode.Off; l.lampFaces = new[] { liftLamp }; var down = Glow(lf, new Vector3(0, 2.33f, 1.75f), LightType.Spot, 6f, 9f, Tube); down.transform.localRotation = Quaternion.Euler(90f, 0, 0); down.spotAngle = 165f; down.innerSpotAngle = 90f; down.shadows = LightShadows.Soft; down.shadowBias = 0.02f; down.shadowNormalBias = 0.2f;
            var fill = Glow(lf, new Vector3(0, 1.3f, 1.80f), LightType.Point, 1.75f, 0.55f, Tube); l.lamps = new[] { down, fill };
            l.doorway = Box(102.2f, 103.25f, 0f, 2.6f, 286f, 289f); l.car = Box(102.95f, 105.45f, -0.1f, 2.5f, 286.1f, 288.9f); l.travel = 1.32f; l.seconds = 4.2f; l.motor = Loop(lf, "Motor", new Vector3(102.2f, 3.8f, 287.7f), "Lift_Motor", Hall380, 2.2f, 35f); l.output = power.output;
            l.relay = Snd1("Relay_02"); l.openClip = Snd1("Lift_Doors_Open"); l.closeClip = Snd1("Lift_Doors_Close"); l.brake = Snd1("Lift_Brake"); l.noPower = Snd1("Relay_03");
            Solid("LiftFloor", 102.3f, 105.8f, -0.5f, 0, 285.8f, 289.2f); var a = group.Find("Solid_LiftFloor").gameObject.AddComponent<SurfaceAcoustics>(); a.hollow = true; a.loudness = 1.1f;
            Solid("Car_S", 103f, 105.8f, 0, 2.9f, 285.7f, 286.2f); Solid("Car_N", 103f, 105.8f, 0, 2.9f, 288.8f, 289.3f); Solid("Car_E", 105.38f, 105.8f, 0, 2.9f, 286f, 289f); Solid("Car_Top", 102.9f, 105.8f, 2.42f, 2.9f, 286f, 289f);
        }

        // ================================================================== the stairs nobody may use any more
        static void Stairs()
        {
            lightFrom = null; Put("Stair_Walls", 0, 0, 0, 0, Gi.Map, 0.6f); Put("Stair_Steps", 0, 0, 0, 0, Gi.Map, 0.6f); Put("Stair_Rails", 0, 0, 0); Put("Fence", 102.4f, 0, 293.3f, 90f, Gi.Probe, 1f, 0.16f);
            Solid("Fence", 102.5f, 103f, 0, 3.1f, 291.6f, 295f); Solid("E380", 102.4f, 103f, 3.1f, 6f, 291.6f, 295f);
        }

        // ================================================================== office, workshop, stores
        static void Workplace()
        {
            world.Find("Rooms/Floor_380").GetComponent<Renderer>().sharedMaterial = Mat("Sta_floor380"); Group("Workplace");
            // the office: steel and glass, open above, in the north-west corner
            for (int i = 0; i < 6; i++) { float x = 76.2f + 1.2f * i; bool door = i == 4; Furn(door ? "Work_WallDoor" : "Work_Wall", x, 0, 292.6f, 0, false, Gi.Map, 0.8f); if (!door) { Pane(x, 292.6f, 0); Solid("Office", x - 0.6f, x + 0.6f, 0, 2.5f, 292.55f, 292.65f); } else { Solid("Office", x - 0.6f, x - 0.55f, 0, 2.5f, 292.55f, 292.65f); Solid("Office", x + 0.55f, x + 0.6f, 0, 2.5f, 292.55f, 292.65f); } }
            for (int i = 0; i < 4; i++) { float z = 293.2f + 1.2f * i; Furn("Work_Wall", 82.8f, 0, z, 90f, false, Gi.Map, 0.8f); Pane(82.8f, z, 90f); } Solid("Office", 82.75f, 82.85f, 0, 2.5f, 292.55f, 297.4f);
            void Pane(float x, float z, float yaw) { var p = Put("Work_Glass", x, 0, z, yaw, Gi.None); foreach (var r in p.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }
            const float Top = 0.79f; Furn("Prop_Desk", 78.0f, 0, 293.22f, 0); var term = Knot("Terminal", 77.45f, Top, 293.10f, 172f); On(term, "Work_Terminal", 0, 0, 0, Gi.Probe); var scr = On(term, "Work_Screen", 0, 0, 0); power.terminal = scr.GetComponent<Renderer>(); power.terminalOff = Mat("Sta_term"); power.terminalWaiting = Mat("Sta_term_a"); power.terminalReady = Mat("Sta_term_b"); power.terminalGlow = Glow(term, new Vector3(0, 0.25f, -0.32f), LightType.Point, 1.3f, 0.09f, new Color(0.55f, 1f, 0.66f));
            Furn("Prop_DeskLamp", 78.80f, Top, 293.05f, 180f, false); Furn("Work_Papers_B", 78.35f, Top, 293.38f, 176f, false); Furn("Work_Clip", 78.78f, Top, 293.45f, 160f, false); Furn("Prop_Thermos", 77.12f, Top, 293.42f, 40f, false); Furn("Prop_Pens", 78.12f, Top, 292.98f, 20f, false); Furn("Prop_Stapler", 78.62f, Top, 293.30f, 60f, false); Furn("Work_Chair", 77.75f, 0, 294.25f, 14f);
            Shelf(76.35f, 297.12f, 0, "yABCD"); Shelf(77.42f, 297.12f, 0, "xBCAx"); Furn("Work_File", 78.42f, 0, 297.06f, 0, true, Gi.Map); Furn("Work_FileOpen", 78.94f, 0, 297.06f, 0, true, Gi.Map); Furn("Work_File", 79.46f, 0, 297.06f, 0, true, Gi.Map); Furn("Work_Box_C", 78.44f, 1.32f, 297.10f, 4f, false); Furn("Work_Log", 79.47f, 1.32f, 297.02f, 96f, false);
            Furn("Work_Cabinet", 82.0f, 0, 297.12f, 0, true, Gi.Map); Furn("Work_Board", 75.6f, 1.72f, 295.5f, -90f, false, Gi.Map); Furn("Work_Notice_B", 75.6f, 1.70f, 294.25f, -90f, false); Furn("Prop_Bin", 79.55f, 0, 293.10f, 180f);

            // the workshop along the south wall
            Furn("Work_Bench", 78.05f, 0, 278.0f, 180f, true, Gi.Map); Furn("Prop_Vice", 78.85f, 0.90f, 278.18f, 180f, false); Furn("Work_Log", 77.75f, 0.90f, 278.12f, 176f, false); Furn("Prop_Meter", 77.28f, 0.90f, 278.05f, 150f, false); Lay("Prop_Hammer", 78.32f, 0.90f, 278.20f, 70f); Furn("Prop_OilCan", 77.10f, 0.90f, 277.85f, 30f, false); Lay("Prop_Hacksaw", 78.30f, 0.90f, 277.92f, 100f);
            Furn("Prop_ToolChest", 76.45f, 0, 278.0f, 180f); Furn("Work_Plan", 75.6f, 1.75f, 281.2f, -90f, false); Furn("Work_Notice_A", 75.6f, 1.70f, 283.0f, -90f, false);
            Furn("Work_Locker", 81.85f, 0, 277.88f, 180f, true, Gi.Map); Furn("Work_Locker", 82.80f, 0, 277.88f, 180f, true, Gi.Map); Furn("Work_Bench", 84.75f, 0, 278.0f, 180f, true, Gi.Map); Furn("Prop_DrillPress", 85.35f, 0.90f, 278.02f, 180f, false); Furn("Prop_OilTin", 84.45f, 0.90f, 277.90f, 200f, false); Lay("Prop_Wrench2", 84.15f, 0.90f, 278.15f, 60f); Furn("Prop_Stool", 79.6f, 0, 279.0f, 40f);
            // stores: south-east and along the north wall
            Shelf(92.75f, 277.88f, 180f, "xyx-x"); Shelf(93.82f, 277.88f, 180f, "yxxx-"); Shelf(94.89f, 277.88f, 180f, "x-xyx"); Furn("Prop_HandTruck", 96.15f, 0, 278.1f, 180f); Furn("Prop_Crate", 99.2f, 0, 278.5f, 6f); Furn("Prop_Crate", 99.1f, 0.30f, 278.48f, -3f); Furn("Prop_UtilityBox1", 101.2f, 0, 278.2f, 180f); Furn("Prop_Rack", 101.8f, 0, 280.6f, 90f);
            Furn("Work_Cabinet", 83.95f, 0, 297.12f, 0, true, Gi.Map); Furn("Work_Cabinet", 85.0f, 0, 297.12f, 0, true, Gi.Map); Shelf(87.3f, 297.12f, 0, "xBAxx"); Shelf(88.37f, 297.12f, 0, "yxCx-"); Shelf(89.44f, 297.12f, 0, "xDxxy"); Shelf(90.51f, 297.12f, 0, "-xyxx");
            Furn("Prop_Crate", 93.6f, 0, 296.7f, -4f); Furn("Prop_Crate", 95.5f, 0, 296.75f, 2f); Furn("Prop_Crate", 93.75f, 0.30f, 296.72f, 1f); Furn("Prop_Cart", 98.6f, 0, 296.6f, 0f); Furn("Prop_CardBox", 100.2f, 0, 296.85f, 20f); Furn("Prop_CardBox", 100.95f, 0, 296.9f, -8f);
            Furn("Work_Notice_A", 102.4f, 1.70f, 290.6f, 90f, false); Furn("Work_Notice_B", 91.68f, 1.75f, 278f, 180f, false); Furn("Work_Clip", 75.62f, 1.45f, 285.6f, 0f, false).transform.rotation = Quaternion.Euler(0, -90f, 0) * Quaternion.Euler(-90f, 0, 0); Furn("Prop_Bin", 76.2f, 0, 282.5f, 40f);

            // in the middle: a table for job sheets, tools on wheels, the compressor, drums and more shelving
            Furn("Prop_Desk", 80.9f, 0, 283.4f, 90f); Furn("Work_Plan", 80.95f, Top + 0.006f, 283.05f, 90f, false).transform.rotation = Quaternion.Euler(90f, 96f, 0f); Furn("Work_Clip", 80.75f, Top, 283.95f, 100f, false); Furn("Prop_Wrench3", 80.65f, Top, 283.6f, 20f, false); Lay("Prop_Screwdriver", 81.15f, Top, 283.75f, 130f); Furn("Prop_Meter", 81.1f, Top, 284.1f, 70f, false); Furn("Prop_Stool", 79.9f, 0, 283.6f, 10f);
            Furn("Prop_ToolCart", 84.3f, 0, 281.7f, 24f); Furn("Prop_Compressor", 76.35f, 0, 280.4f, 0f); Furn("Prop_Ladder", 75.72f, 0, 284.3f, -90f); Furn("Prop_FireAlarm", 75.6f, 1.40f, 288.75f, -90f, false); Furn("Prop_Crate", 84.4f, 0, 283.9f, 88f); Furn("Prop_Crate", 84.42f, 0.30f, 283.95f, 92f);
            Furn("Prop_Barrel", 101.7f, 0, 296.7f, 10f); Furn("Prop_Barrel", 101.0f, 0, 296.85f, 75f); Furn("Prop_Barrel", 101.75f, 0, 295.95f, 140f); Furn("Prop_Jerrycan", 100.45f, 0, 296.95f, 30f); Furn("Prop_PowerBox", 96.05f, 1.35f, 297.2f, 0f, false);
            for (int i = 0; i < 3; i++) { Shelf(92.9f + 1.07f * i, 293.75f, 0, new[] { "xx-yx", "yABx-", "x-xyx" }[i]); Shelf(92.9f + 1.07f * i, 294.27f, 180f, new[] { "-xyxx", "xyx-x", "yx-xx" }[i]); }

            // three battery lamps: what is left when there is no power
            void Battery(float x, float y, float z, float yaw, Vector3 to)
            {
                var k = Knot("BatteryLamp", x, y, z, yaw); On(k, "Emer_Lamp", 0, 0, 0, Gi.Probe); var le = On(k, "Emer_Lens", 0, 0, 0).GetComponent<Renderer>(); le.shadowCastingMode = ShadowCastingMode.Off; batteryLens.Add(le);
                var l = Glow(k, new Vector3(0, 0.185f, -0.16f), LightType.Spot, 17f, 26f, new Color(1f, 0.80f, 0.56f)); l.transform.rotation = Quaternion.LookRotation(to - l.transform.position); l.spotAngle = 118f; l.innerSpotAngle = 40f; l.shadows = LightShadows.Soft; battery.Add(l);
            }
            Battery(75.6f, 2.75f, 285.6f, -90f, new Vector3(82.5f, 0f, 287.6f)); Battery(86.32f, 3.1f, 278.0f, 180f, new Vector3(89.3f, 0.6f, 284.2f)); Battery(102.4f, 3.0f, 290.35f, 90f, new Vector3(98.5f, 0f, 286.9f));
        }

        // ================================================================== lamps that belong to all this
        static void PowerLamps()
        {
            var keep = group; Group("PowerLamps");
            void Tubes(float x, float z, float p) { const float y = 4.32f; Put("Batten_On", x, y, z, 0, Gi.None); float k = LampPower * HallPower * p; Area("Lamp_Down", new Vector3(x, y - 0.005f, z), Vector3.down, Vector3.forward, 1.42f, 0.17f, Tube, k); foreach (var s in new[] { -1f, 1f }) Area("Lamp_Side", new Vector3(x, y + 0.015f, z + s * 0.13f), Vector3.forward * s, Vector3.up, 1.42f, 0.085f, Tube, k); }
            Tubes(79.2f, 295.2f, 1.2f); Tubes(93.6f, 285.6f, 2.4f); Tubes(99.4f, 286.6f, 2.2f); Tubes(88.6f, 294.8f, 2.0f); Tubes(97.6f, 279.6f, 1.6f);
            void Guard(float x, float y, float z, float yaw, float power)
            {
                Put("Corr_Lamp_On", x, y, z, yaw, Gi.None); var c = new Color(1f, 0.95f, 0.84f); float k = LampPower * power; Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.back, at = new Vector3(x, y, z) + f * 0.215f;
                Area("Guard_Front", at + f * 0.075f, f, Vector3.up, 0.58f, 0.10f, c, k); Area("Guard_Up", at + Vector3.up * 0.075f, Vector3.up, f, 0.5f, 0.07f, c, k * 0.5f); Area("Guard_Down", at + Vector3.down * 0.075f, Vector3.down, f, 0.5f, 0.07f, c, k * 0.5f);
            }
            Guard(78.05f, 2.45f, 277.6f, 180f, CorrPower * 1.1f); Guard(84.75f, 2.45f, 277.6f, 180f, CorrPower * 1.1f); Guard(102.4f, 3.45f, 284.9f, 90f, CorrPower * 1.3f); Guard(102.4f, 3.45f, 291.1f, 90f, CorrPower * 1.1f);
            Guard(103.4f, 2.52f, 295.2f, 0f, CorrPower * 0.7f); Guard(108.5f, 4.02f, 292.2f, 90f, CorrPower * 0.8f); Guard(108.5f, 0.62f, 294f, 90f, CorrPower * 0.55f);
            var d = new GameObject("Desk_Lamp").AddComponent<Light>(); d.transform.SetParent(group, false); d.transform.SetPositionAndRotation(new Vector3(78.80f, 1.52f, 293.28f), Quaternion.LookRotation(Vector3.down, Vector3.forward)); d.type = LightType.Spot; d.spotAngle = 110f; d.innerSpotAngle = 60f; d.range = 6f; d.intensity = 5f; d.color = new Color(1f, 0.80f, 0.52f); d.lightmapBakeType = LightmapBakeType.Baked; d.shadows = LightShadows.Soft; group = keep;
        }

        static void PowerProbes(List<Vector3> at)
        {
            Physics.SyncTransforms(); void Grid(float x0, float x1, float z0, float z1, float step, params float[] ys)
            {
                int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / step)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / step));
                for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) foreach (var y in ys) { var p = new Vector3(Mathf.Lerp(x0, x1, i / (float)nx), y, Mathf.Lerp(z0, z1, j / (float)nz)); if (!Physics.CheckSphere(p, 0.10f, ~0, QueryTriggerInteraction.Ignore)) at.Add(p); }
            }
            Grid(76f, 102f, 278.1f, 296.9f, 2f, 0.25f, 1.1f, 2f, 3.1f, 4.2f, 5.7f); Grid(76f, 82.4f, 292.95f, 296.6f, 1.25f, 0.25f, 0.95f, 1.6f, 2.35f); Grid(103.2f, 105.1f, 286.55f, 288.45f, 0.95f, 0.25f, 1.2f, 2.1f); Grid(101.5f, 102.1f, 286f, 295f, 1.5f, 0.3f, 1.3f, 2.3f);
            foreach (var x in new[] { 104.5f, 105.6f, 106.7f }) foreach (var y in new[] { -2.4f, -0.9f, 0.4f, 1.6f, 3f, 4.6f }) at.Add(new Vector3(x, y, 293.3f)); foreach (var z in new[] { 291.7f, 293.3f, 294.9f }) foreach (var y in new[] { 0.4f, 1.6f, 2.7f }) at.Add(new Vector3(103.05f, y, z));
        }

        // ================================================================== who drives what
        static void Wire()
        {
            relit[0].after = 4; relit[1].after = 6; power.tubes = relit.ToArray();
            var room = new GameObject("Room380Light").AddComponent<Room380Light>(); room.transform.SetParent(world, false); room.transform.position = new Vector3(89f, 3.5f, 287.5f); power.room = room; room.battery = battery.ToArray(); room.batteryLens = batteryLens.ToArray(); room.mirrors = Object.FindObjectsByType<ReflectionProbe>().Where(p => p.transform.position.x > 75.7f).ToArray();
            var mine = new HashSet<Renderer>(batteryLens) { liftLamp, power.terminal }; foreach (var s in Object.FindObjectsByType<SignalLamp>()) mine.Add(s.lens);
            var all = Object.FindObjectsByType<MeshRenderer>().Where(r => r.bounds.center.x > 75.7f && !mine.Contains(r)).ToArray(); bool Glows(Material m) => m && (m.name == "Sta_tube" || m.name == "Sta_bulb");
            room.tubes = all.Where(r => r.sharedMaterials.Any(Glows)).OrderBy(r => r.transform.position.x).Cast<Renderer>().ToArray(); room.plain = all.Where(r => r.sharedMaterials.Any(m => m && m.shader.name == "Universal Render Pipeline/Lit" && !Glows(m))).Cast<Renderer>().ToArray();
        }
    }
}
