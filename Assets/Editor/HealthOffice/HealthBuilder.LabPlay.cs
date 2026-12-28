using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Facility;
using Vanth.Health;
using Vanth.TheDouble;

namespace Vanth.EditorTools
{
    /// <summary>The task of the laboratory, laid into the finished scene without touching its baked light, and the way from the lift through all sections.</summary>
    public static partial class HealthBuilder
    {
        static GameObject LabSign(Transform on, Vector3 at, float w, float h, Rect px, Material m)
        {
            const float W = 2048f, H = 1024f; float u0 = px.x / W, u1 = px.xMax / W, v1 = 1f - px.y / H, v0 = 1f - px.yMax / H; var q = new Mesh { name = "Sign", vertices = new[] { new Vector3(-w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2), new Vector3(w / 2, -h / 2) }, uv = new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; q.RecalculateNormals(); q.RecalculateTangents(); q.RecalculateBounds();
            var g = new GameObject("Sign"); g.transform.SetParent(on, false); g.transform.localPosition = at; g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return g;
        }
        public static string LabPlay()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty) return "[lab] refused: '" + EditorSceneManager.GetSceneAt(i).name + "' has unsaved changes";
            parts.Clear(); named.Clear(); swaps.Clear(); void From(string dir, string end) { foreach (var p in Directory.GetFiles(dir, "*.fbx")) foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/')).GetComponentsInChildren<MeshFilter>(true)) parts[f.name + end] = f.gameObject; } From(PlaModels, ""); From(FacModels, "@Fac");
            var scene = EditorSceneManager.OpenScene(FacScene); world = GameObject.Find("World").transform; var old = GameObject.Find("LabTask"); if (old) Object.DestroyImmediate(old); var g = new GameObject("LabTask"); var st = g.AddComponent<LabStage>(); st.glow = g.AddComponent<PlantGlow>(); plaWorks = new GameObject("Works").transform; plaWorks.SetParent(g.transform, false); group = plaWorks;
            var movement = Object.FindAnyObjectByType<PlayerMovement>(); var area = new Bounds(); area.SetMinMax(F(0f, 0f, -0.5f), F(20f, 14f, 1f)); var (tool, hud, body, map, home) = DoubleBuilder.Bring(g, movement, movement.GetComponentInChildren<Camera>(), area, true); hud.quiet = false; st.tool = tool; st.hud = hud;

            // three cupboards were left open
            var pulls = new List<SashPull>(); foreach (var t in world.Find("Fume cupboards").GetComponentsInChildren<Transform>()) if (t.name == "Fume_Sash" && t.localPosition.y > 0.95f) { var o = Obj("Sash_" + (pulls.Count + 1), t.position, Vector3.back); var s = o.gameObject.AddComponent<SashPull>(); s.sash = t; s.slide = Ks("Damper"); s.seat = K("Valve_Seat"); s.reach = 2.2f; s.focus = Pivot("Focus_Sash", t, new Vector3(0f, 0.16f, -0.05f)); SetVerb(s, "lab.sash"); pulls.Add(s); foreach (var q in t.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(q.gameObject, 0); } st.sashes = pulls.ToArray();

            // the signs
            Kit(false); string tex = FacTex + "Fac_LabTask_Color.png"; var im = (TextureImporter)AssetImporter.GetAtPath(tex); if (im.maxTextureSize != 2048 || im.anisoLevel != 8) { im.maxTextureSize = 2048; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SaveAndReimport(); } var sign = FLit("labtask", Color.white, 0f, 0.32f); sign.SetTexture("_BaseMap", A<Texture2D>(tex)); EditorUtility.SetDirty(sign); Kit(true);
            var la = new List<Renderer>(); var lb = new List<Renderer>(); Renderer Lamp(Transform on, float x, float y) { var r = Lens(on, 'R', new Vector3(x, y, -0.002f), 1.15f); return r; }
            void Board(Vector3 at, Vector3 toPlayer) { var t = Obj("Board", at, -toPlayer); LabSign(t, Vector3.zero, 0.62f, 0.42f, new Rect(0, 0, 1240, 840), sign); la.Add(Lamp(t, -0.262f, 0.055f)); lb.Add(Lamp(t, -0.262f, -0.075f)); }
            // handle A in the middle of the long wall, handle B beside the door it releases
            HoldLever Handle(string n, float x, float y, float yaw, Vector3 to, Rect plate) { group = plaWorks; Put("Lever_Base", x, y, 1.06f, yaw, "none", "Base_" + n); var at = F(x, y, 1.06f); var l = PLever("Handle_" + n, at + to * 0.085f, to); var p = Obj("Plate_" + n, F(x, y, 1.62f) + to * 0.014f, -to); LabSign(p, Vector3.zero, 0.26f, 0.08f, plate, sign); return l; }
            st.a = Handle("A", 8.6f, 0f, 180f, Vector3.forward, new Rect(1300, 0, 640, 197)); st.b = Handle("B", 20f, 1.2f, -90f, Vector3.left, new Rect(1300, 220, 640, 197)); Board(F(9.25f, 0.014f, 1.50f), Vector3.forward); Board(F(19.986f, 0.55f, 1.50f), Vector3.left); st.sashLamps = la.ToArray(); st.pullLamps = lb.ToArray();
            // a caged lamp over each handle, so that they are found; small live lights, no shadows
            void Over(string n, float x, float y, float yaw, Vector3 to) { group = plaWorks; var c = Put("P_Sconce@Fac", x + to.x * 0.103f, y + to.z * 0.103f, 2.36f, yaw, "none", "Lamp_" + n); foreach (var q in c.GetComponentsInChildren<MeshRenderer>()) { q.sharedMaterial = A<Material>(FacMats + "Fac_P_sconce_on.mat"); q.shadowCastingMode = ShadowCastingMode.Off; } var l = new GameObject("Light_" + n).AddComponent<Light>(); l.transform.SetParent(plaWorks, false); l.transform.position = F(x, y, 2.42f) + to * 0.42f; l.type = LightType.Point; l.range = 5f; l.intensity = 0.8f; l.color = Cool; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; }
            Over("A", 8.9f, 0f, 180f, Vector3.forward); Over("B", 20f, 0.88f, -90f, Vector3.left);

            var e = Obj("Exit", F(19.93f, 2.8f, 1.1f), Vector3.left); st.door = e.gameObject.AddComponent<PlantButton>(); st.door.verb = "pla.door"; st.door.reach = 2.2f; st.door.again = 1f; st.relay = K("Relay"); st.bolt = K("Door_Bar"); st.rattle = K("Door_Rattle"); st.refuse = K("Refuse");
            var x0 = new GameObject("Sound_Extract_On").AddComponent<AudioSource>(); x0.transform.SetParent(g.transform, false); x0.transform.position = F(6f, 13.4f, 2.8f); x0.clip = K("Riser_Loop"); x0.loop = true; x0.playOnAwake = false; x0.volume = 0f; x0.spatialBlend = 1f; x0.minDistance = 2.5f; x0.maxDistance = 30f; x0.dopplerLevel = 0f; x0.spread = 100f; st.extract = x0; Kit(false);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); return $"[lab] {pulls.Count} sashes, {la.Count} boards; " + InList();
        }
        /// <summary>The Plant and the laboratory belong to the game now: they can be loaded by name.</summary>
        static string InList() { var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); int n = 0; foreach (var p in new[] { "Assets/Scenes/Facility/Facility_Plant.unity", "Assets/Scenes/Facility/Facility_Laboratories.unity" }) if (!list.Exists(s => s.path == p)) { list.Add(new EditorBuildSettingsScene(p, true)); n++; } if (n > 0) EditorBuildSettings.scenes = list.ToArray(); return n + " scenes added to the build list"; }
        [MenuItem("VANTH/Facility/Play from the lift")] public static void PlayFromLift() { if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(HealthStage.ScenePath); EditorApplication.EnterPlaymode(); }
    }
}
