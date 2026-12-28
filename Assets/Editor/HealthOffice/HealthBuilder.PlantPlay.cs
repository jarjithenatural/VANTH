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
using Vanth.TheDouble;

namespace Vanth.EditorTools
{
    /// <summary>The Plant: what can be worked, what happens by itself, its lamps, and its light in two states.</summary>
    public static partial class HealthBuilder
    {
        static PlantStage plaStage; static PlantLight plaHouse; static PlantGlow plaGlow; static PlantEvents plaEvents; static Transform plaWorks, darkLamps, powerLamps, bothLamps; static List<Light> pw, bt; static List<Renderer> tb, cl; static List<AudioSource> plaSources, plaBuzz;

        // ------------------------------------------------------------------ helpers
        /// A place to work at: its z axis points to the player.
        static Transform Obj(string n, Vector3 at, Vector3 toPlayer) { var t = new GameObject(n).transform; t.SetParent(plaWorks, false); t.SetPositionAndRotation(at, Quaternion.LookRotation(toPlayer)); return t; }
        /// A moving part under something, in that one's plan metres. yaw 180 under a place to work at, 0 under another part.
        static GameObject In(Transform t, string part, float x = 0f, float y = 0f, float z = 0f, float yaw = 180f, string gi = "none", string name = null) { var keep = group; group = t; var g = Put(part, x, y, z, yaw, gi, name); group = keep; return g; }
        /// From a part's own metres (x right, y into the wall, z up) to a place under a thing whose z axis points to the player.
        static Vector3 P(float x, float y, float z) => new Vector3(-x, z, -y);
        static void SetVerb(Component c, string verb) { var so = new SerializedObject(c); so.FindProperty("verb").stringValue = verb; so.ApplyModifiedPropertiesWithoutUndo(); }
        static AudioSource Src(string n, AudioClip clip, Vector3 at, float vol, float near, float far, bool now, float spread = 50f) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(plaStage.transform, false); s.transform.position = at; s.clip = clip; s.loop = true; s.playOnAwake = now; s.volume = vol; s.spatialBlend = 1f; s.minDistance = near; s.maxDistance = far; s.spread = spread; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Logarithmic; return s; }
        static Renderer Lens(Transform on, char kind, Vector3 at, float size = 1f) { var g = On("Lens_" + kind, on, at, "none"); g.localScale = Vector3.one * size; var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; return r; }
        static void NoShadow(GameObject g) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }
        static HoldLever PLever(string n, Vector3 at, Vector3 toPlayer) { var t = Obj(n, at, toPlayer); var arm = Pivot("Arm", t, Vector3.zero); In(arm, "Lever_Arm"); var grip = Pivot("Grip", arm, new Vector3(0f, 0.39f, 0.034f)); var l = t.gameObject.AddComponent<HoldLever>(); l.Set("lever", grip); l.arm = arm; l.reach = 2.2f; l.focus = Pivot("Focus", t, new Vector3(0f, 0.25f, 0.10f)); l.down = Sta("Power/Lever_Throw"); l.up = Sta("Power/Lever_Back"); return l; }
        static HandCrank PCrank(string n, Vector3 at, Vector3 toPlayer) { var t = Obj(n, at, toPlayer); var arm = Pivot("Arm", t, Vector3.zero); In(arm, "Crank_Arm"); var grip = Pivot("Grip", arm, new Vector3(0f, 0.155f, 0.075f)); var c = t.gameObject.AddComponent<HandCrank>(); c.Set("crank", grip); c.arm = arm; c.reach = 2.2f; c.focus = Pivot("Focus", t, new Vector3(0f, 0f, 0.05f)); c.teeth = Files("Assets/Audio/MemoryStation/Power", "Detent_"); c.run = A<AudioClip>("Assets/Double/Audio/Dbl_CrankRun.wav"); return c; }
        static PlantButton PButton(string n, Transform on, Vector3 at, string verb, AudioClip click, float reach) { var t = Pivot(n, on, at); var b = t.gameObject.AddComponent<PlantButton>(); b.verb = verb; b.click = click; b.reach = reach; return b; }

        // ------------------------------------------------------------------ the player, the arm and the rules
        static void PlaPlay()
        {
            var g = new GameObject("Plant"); g.AddComponent<FacilityStage>(); g.AddComponent<HealthPlayer>(); plaStage = g.AddComponent<PlantStage>(); plaHouse = g.AddComponent<PlantLight>(); plaGlow = g.AddComponent<PlantGlow>(); plaEvents = g.AddComponent<PlantEvents>(); plaWorks = new GameObject("Works").transform; plaSources = new List<AudioSource>(); plaBuzz = new List<AudioSource>(); pw = new List<Light>(); bt = new List<Light>(); tb = new List<Renderer>(); cl = new List<Renderer>();
            var f = new GameObject("Feet").AddComponent<HealthFootsteps>(); f.transform.SetParent(g.transform, false); const string M = "Assets/Audio/MemoryStation"; f.walk = Files(M, "Step_Concrete_Walk_"); f.run = Files(M, "Step_Concrete_Run_"); f.metal = Files(M, "Step_Metal_"); f.shoe = Files(M, "Shoe_On_Metal_0"); f.damp = Files(M, "Wet_Damp_"); f.stones = Files("Assets/Audio/Footsteps/Gravel", "Gravel_");
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>(); v.transform.SetParent(g.transform, false); v.isGlobal = true; v.sharedProfile = PlaPost(); var c = new GameObject("Start").AddComponent<Checkpoint>(); c.transform.SetParent(g.transform, false); c.transform.SetPositionAndRotation(F(0.95f, 3.7f, 0.02f), Quaternion.Euler(0f, 84f, 0f)); c.index = 900; c.volumeSize = new Vector3(2f, 3f, 2f); c.glowRenderers = new Renderer[0];
            var player = (GameObject)PrefabUtility.InstantiatePrefab(A<GameObject>("Assets/VANTH_Map/Prefabs/VANTH_Player.prefab")); player.transform.SetParent(g.transform, false); player.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation); var movement = player.GetComponent<PlayerMovement>(); var input = player.GetComponent<PlayerInputReader>(); var cam = player.GetComponentInChildren<Camera>(); var ember = player.transform.Find("CameraPivot").Find("EmberLight"); if (ember) ember.gameObject.SetActive(false);
            cam.farClipPlane = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var look = cam.GetUniversalAdditionalCameraData(); look.SetRenderer(4); look.renderPostProcessing = true; look.dithering = true;
            var systems = new GameObject("GameSystems"); systems.transform.SetParent(g.transform, false); var mgr = systems.AddComponent<CheckpointManager>(); mgr.player = movement; mgr.input = input; mgr.fader = systems.AddComponent<RespawnFader>(); mgr.checkpoints = new[] { c }; mgr.fallHeight = -6f; mgr.fallDepthBelowCheckpoint = 0f; systems.AddComponent<VanthType>(); var snd = new GameObject("Audio").AddComponent<VanthAudio>(); snd.transform.SetParent(systems.transform, false); snd.windScale = 0f; snd.droneScale = 0f; snd.menuMusic = A<AudioClip>("Assets/Audio/Music/Soularflair - Godspeed (ambient mix).mp3");
            var flow = systems.AddComponent<GameFlow>(); flow.player = movement; flow.input = input; flow.cameraController = player.GetComponent<PlayerCameraController>(); flow.playerCamera = cam; flow.relay = null; flow.sound = snd; flow.amber = null; flow.startPlaying = true; flow.titleScene = "VANTH_Suspended"; flow.menuPosition = F(2.2f, 2.4f, 1.7f); flow.menuLookAt = F(9f, 9f, 0.6f); cam.gameObject.AddComponent<Interactor>().cam = cam;

            var area = new Bounds(); area.SetMinMax(F(0f, 0f, -0.5f), F(26f, 20f, 1f)); var (tool, hud, body, map, home) = DoubleBuilder.Bring(g, movement, cam, area, true); home.stairs = new[] { Pivot("Foot_Stair", g.transform, F(2.35f, 15.1f, 0f)), Pivot("Foot_Pit", g.transform, F(12.75f, 5.95f, 0f)) };
            plaStage.tool = tool; plaStage.hud = hud; plaStage.map = map; hud.quiet = true;
            PlaShutters(); PlaWater(); PlaSwitch(); PlaBlower(); PlaArm(body); PlaDoors(); PlaBoards();
        }

        static void PlaShutters()
        {
            group = plaWorks; Put("Shutter_Box_A", 18f, 11f, 0f, -90f, "map"); var t = Obj("Shutter_Chain", F(18f, 11f, 0f), Vector3.left); var leaf = Pivot("Leaf", t, new Vector3(0f, 0f, -0.075f)); In(leaf, "Shutter_A"); var b = leaf.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 1.29f, 0f); b.size = new Vector3(1.89f, 2.58f, 0.06f);
            var s = t.gameObject.AddComponent<ChainShutter>(); s.leaf = leaf; s.wheel = Pivot("Wheel", t, P(1.20f, -0.045f, 2.64f)); In(s.wheel, "Chain_Wheel"); s.chainA = Pivot("ChainA", t, P(1.10f, -0.045f, 0.80f)); s.chainB = Pivot("ChainB", t, P(1.30f, -0.045f, 0.74f)); for (int i = 0; i < 5; i++) { NoShadow(In(s.chainA, "Chain", 0f, 0f, 0.4f * i)); NoShadow(In(s.chainB, "Chain", 0f, 0f, 0.4f * i)); } In(t, "Chain_Cup", -1.20f, 0f, 0.66f, 180f, "probe"); s.focus = Pivot("Focus", t, P(1.20f, -0.10f, 1.35f)); s.reach = 2.2f; s.links = Ks("Chain"); s.slats = Ks("Slat"); s.stop = K("Shutter_Stop"); SetVerb(s, "pla.chain"); plaEvents.shutter = s; plaStage.shutter = s;
            // the shutter that stays open only while its lever is held; the lever is in the tool store behind the mesh
            group = plaWorks; Put("Shutter_Box_B", 22f, 16f, 0f, 0f, "map"); var d = Obj("Shutter_Held", F(22f, 16.10f, 0f), Vector3.back); leaf = Pivot("Leaf", d, new Vector3(0f, 0f, 0.025f)); In(leaf, "Shutter_B"); b = leaf.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 1.19f, 0f); b.size = new Vector3(1.29f, 2.38f, 0.06f);
            group = plaWorks; Put("Lever_Base", 23.6f, 16f, 1.06f, 0f, "probe"); var lever = PLever("Lever_Shutter", F(23.6f, 15.915f, 1.06f), Vector3.back); var k = d.gameObject.AddComponent<SinkDoor>(); k.leaf = leaf; k.levers = new[] { lever }; k.half = 0.6f; k.deep = 0.55f; k.height = new WorkValue { rise = 0.80f, fall = 1.1f, hang = 0.15f, most = 2.15f }; k.teeth = Ks("Slat"); k.shut = K("Shutter_Stop"); plaStage.held = k;
        }
        static void PlaWater()
        {
            group = plaWorks; Put("Valve_Body", 18.60f, 19.5f, 1.12f, 0f, "map"); Put("Drain_Body", 15.0f, 19.5f, 1.12f, 0f, "map"); var g = Put("Gauge", 17.1f, 19.5f, 1.27f, 0f, "probe"); NoShadow(Single("Glass_S", g.transform, "none")); g.transform.GetChild(g.transform.childCount - 1).localPosition = new Vector3(0f, 0.24f, -0.0565f); var n = Pivot("Needle", g.transform, new Vector3(0f, 0.24f, -0.0520f)); In(n, "Needle_S", 0f, 0f, 0f, 0f);
            var drain = PLever("Lever_Drain", F(15.0f, 19.265f, 1.12f), Vector3.back); var t = Obj("Wheel_Water", F(18.60f, 18.91f, 1.12f), Vector3.back); var w = t.gameObject.AddComponent<BearingWater>(); w.wheel = Pivot("Wheel", t, Vector3.zero); In(w.wheel, "Valve_Wheel"); w.needle = n; w.drain = drain; w.focus = Pivot("Focus", t, new Vector3(0f, 0f, 0.05f)); w.reach = 2.2f; SetVerb(w, "pla.wheel"); w.strain = K("Valve_Strain"); w.seat = K("Valve_Seat"); w.turn = Ks("Valve_Turn");
            w.drainSound = Src("Sound_Drain", K("Drain_Loop"), F(15.0f, 19.3f, 0.75f), 0f, 1.6f, 34f, false); w.lineSound = Src("Sound_Line", K("Line_Loop"), F(18.6f, 19.5f, 1.1f), 0f, 1.6f, 30f, false); plaSources.Add(w.drainSound); plaSources.Add(w.lineSound); w.jet = Jet15(F(15.0f, 19.5f, 0.815f)); plaStage.water = w;
        }
        /// The water that is seen in the sight glass of the drain.
        static ParticleSystem Jet15(Vector3 at)
        {
            var p = new GameObject("Jet").AddComponent<ParticleSystem>(); p.transform.SetParent(plaWorks, false); p.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.down)); p.Stop(); var m = p.main; m.loop = true; m.playOnAwake = true; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 3.2f); m.startLifetime = new ParticleSystem.MinMaxCurve(0.045f, 0.075f); m.startSize = new ParticleSystem.MinMaxCurve(0.030f, 0.060f); m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); m.maxParticles = 60; m.startColor = new Color(0.85f, 0.92f, 0.94f, 0.75f); var e = p.emission; e.rateOverTime = 1f; e.rateOverTimeMultiplier = 0f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 3f; s.radius = 0.028f; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = A<Material>(Mats + "Hea_steam.mat"); r.shadowCastingMode = ShadowCastingMode.Off; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.03f; r.lengthScale = 1.2f; return p;
        }
        static void PlaSwitch()
        {
            group = plaWorks; var g = Put("Switch_Main", 22.45f, 0.75f, 0f, 180f, "map").transform; var o = Obj("Main_Switch", F(22.45f, 0.75f, 0f), Vector3.forward); var s = o.gameObject.AddComponent<MainSwitch>(); s.glow = plaGlow; FSolid("Cabinets", 19.6f, 22.92f, 0f, 0.752f, 0f, 2.3f);
            s.needle = Pivot("Needle", g, new Vector3(-0.19f, 1.27f, -0.0235f)); In(s.needle, "Needle_L", 0f, 0f, 0f, 0f); var gl = On("Glass_L", g, new Vector3(-0.19f, 1.27f, -0.0265f), "none"); gl.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; s.flagSpring = Pivot("Flag_Spring", g, new Vector3(0.03f, 1.33f, -0.0225f)); In(s.flagSpring, "Flag_Charge", 0f, 0f, 0f, 0f); s.flagMain = Pivot("Flag_Switch", g, new Vector3(0.03f, 1.21f, -0.0225f)); In(s.flagMain, "Flag_Main", 0f, 0f, 0f, 0f);
            var on = PButton("Button_Close", g, new Vector3(-0.24f, 0.905f, -0.018f), "pla.close", Sta("Power/Button"), 1.9f); on.cap = In(on.transform, "Push_Green", 0f, 0f, 0f, 0f).transform; on.travel = new Vector3(0f, 0f, 0.007f); UnityEditor.Events.UnityEventTools.AddPersistentListener(on.pressed, s.Close); var off = PButton("Button_Trip", g, new Vector3(-0.09f, 0.905f, -0.018f), "pla.trip", Sta("Power/Button"), 1.9f); off.cap = In(off.transform, "Push_Red", 0f, 0f, 0f, 0f).transform; off.travel = new Vector3(0f, 0f, 0.007f); UnityEditor.Events.UnityEventTools.AddPersistentListener(off.pressed, s.Trip);
            var ch = Pivot("Lever_Charge", g, new Vector3(0.24f, 1.02f, -0.02f)); var cl2 = ch.gameObject.AddComponent<ChargeLever>(); cl2.main = s; cl2.arm = Pivot("Arm", ch, Vector3.zero); In(cl2.arm, "Charge_Arm", 0f, 0f, 0f, 0f); cl2.focus = Pivot("Focus", ch, new Vector3(0f, 0.22f, -0.07f)); cl2.reach = 1.9f; cl2.tooth = Ks("Tooth"); SetVerb(cl2, "pla.pump");
            s.feeders = new FeederHandle[4]; s.earth = new Renderer[4]; s.run = new Renderer[4]; for (int i = 0; i < 4; i++)
            {
                group = plaWorks; var q = Put("Switch_Feeder", FeedX(i), 0.75f, 0f, 180f, "map", "Switch_Feeder_" + (i + 1)).transform; var h = Pivot("Handle", q, new Vector3(0f, 1.16f, -0.022f)); In(h, "Feeder_Handle", 0f, 0f, 0f, 0f); var c = Pivot("Feeder", q, new Vector3(0f, 1.16f, -0.05f)).gameObject.AddComponent<FeederHandle>(); c.main = s; c.index = i; c.handle = h; c.reach = 1.9f; c.throwOn = K("Throw_On"); c.throwOff = K("Throw_Off"); s.feeders[i] = c; s.earth[i] = Lens(q, 'R', new Vector3(0.17f, 1.62f, -0.003f)); s.run[i] = Lens(q, 'W', new Vector3(-0.17f, 1.62f, -0.003f));
            }
            s.closes = K("Switch_Close"); s.drops = K("Switch_Drop"); s.bang = K("Fault_Bang"); s.spring = K("Spring"); s.relay = K("Relay"); var fl = new GameObject("Flash").AddComponent<Light>(); fl.transform.SetParent(plaWorks, false); fl.transform.position = F(FeedX(2), 1.15f, 1.75f); fl.type = LightType.Point; fl.range = 9f; fl.intensity = 9f; fl.color = new Color(0.72f, 0.84f, 1f); fl.shadows = LightShadows.None; fl.enabled = false; s.flash = fl;
            group = plaWorks; var dy = Put("Dynamo_Body", 24.8f, 6f, 1.15f, 0f, "map").transform; s.dynamo = PCrank("Crank_Dynamo", F(24.8f, 5.75f, 1.15f), Vector3.back); s.dynamoLamp = Lens(dy, 'G', new Vector3(0f, 0.270f, -0.103f)); plaStage.main = s;
            // a relay box beside the way in; one of its relays is worn out
            group = plaWorks; var box = Put("Prop_UtilityBox1@Sta", 21.4f, 5.78f, 1.0f, 0f, "probe", "Relay_Box").transform; plaEvents.relayLamp = Lens(box, 'A', new Vector3(0.10f, 0.86f, -0.222f), 1.2f); plaEvents.relayFuse = Lens(box, 'R', new Vector3(-0.02f, 0.86f, -0.222f), 0.7f); var rl = new GameObject("Relay_Light").AddComponent<Light>(); rl.transform.SetParent(plaWorks, false); rl.transform.position = F(21.4f, 5.30f, 1.9f); rl.type = LightType.Point; rl.range = 5f; rl.color = new Color(1f, 0.62f, 0.25f); rl.shadows = LightShadows.None; rl.enabled = false; plaEvents.relayLight = rl; plaEvents.sparks = Grit("Sparks", plaWorks, F(21.35f, 5.52f, 1.85f), new Vector3(0.1f, -0.2f, -1f), true);
        }
        /// A handful of sparks, or of dust and flakes, once.
        static ParticleSystem Grit(string n, Transform on, Vector3 at, Vector3 way, bool sparks)
        {
            if (!sparks) { var q = Puff(n, on, false); q.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); var e0 = q.emission; e0.SetBursts(new[] { new ParticleSystem.Burst(0f, 46) }); return q; }
            var p = new GameObject(n).AddComponent<ParticleSystem>(); p.transform.SetParent(on, false); p.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); p.Stop(); var m = p.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.6f); m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.8f); m.startSize = new ParticleSystem.MinMaxCurve(0.0025f, 0.006f); m.gravityModifier = 1f; m.maxParticles = 60; var e = p.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) }); var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 38f; s.radius = 0.01f; var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = A<Material>("Assets/Double/Materials/Dbl_spark.mat"); r.shadowCastingMode = ShadowCastingMode.Off; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1.4f; r.minParticleSize = 0.0004f; return p;
        }
        static void PlaBlower()
        {
            // the pit: the shaft with its lock
            group = plaWorks; var fan = Put("Fan_Wheel", 8.05f, 8.6f, -0.15f, 0f, "none"); var shaft = Put("Shaft", 9.62f, 8.6f, -0.15f, 0f, "none"); var clamp = Put("Clamp", 9.30f, 8.6f, -0.15f, 0f, "none"); var screw = Pivot("Screw", clamp.transform, new Vector3(0f, 0.182f, 0f)); In(screw, "Clamp_Screw", 0f, 0f, 0f, 0f); var lk = Obj("Shaft_Lock", F(9.30f, 8.6f, 0.20f), Vector3.back).gameObject.AddComponent<ShaftLock>(); lk.clamp = clamp.transform; lk.screw = screw; lk.reach = 2.2f; lk.aside = new GameObject("Aside").transform; lk.aside.SetParent(plaWorks, false); lk.aside.SetPositionAndRotation(F(10.55f, 7.86f, -1.235f), Quaternion.Euler(12f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f)); lk.squeak = new[] { K("Clamp_1"), K("Clamp_2"), K("Clamp_3"), K("Clamp_4") }; lk.off = K("Clamp_Off"); SetVerb(lk, "pla.lock"); plaStage.clamp = lk; PlaControls();
        }
    }
}
