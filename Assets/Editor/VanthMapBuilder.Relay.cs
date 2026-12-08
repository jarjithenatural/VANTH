using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Relay;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// THE RELAY layer of the map: vessels (beacons with light columns) at every checkpoint,
    /// hidden Echoes with the platforms that lead to them, first-time hints, and the run systems.
    /// </summary>
    public static partial class VanthMapBuilder
    {
        static Material mEmber, mBeam, mEcho;
        static readonly List<Vessel> vessels = new List<Vessel>();
        static readonly List<Echo> echoes = new List<Echo>();
        static GameObject finaleMonolith;
        static Renderer[] finaleSeams;

        // ---- materials ----
        static void CreateRelayMaterials(Shader lit)
        {
            // Glowing parts are UNLIT with HDR colours: they glow (and bloom) without depending on the _EMISSION keyword.
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            mEmber = LoadOrCreateMaterial($"{MatDir}/V_Ember.mat", unlit);
            SetC(mEmber, "_BaseColor", new Color(0.04f, 0.035f, 0.03f));

            mEcho = LoadOrCreateMaterial($"{MatDir}/V_Echo.mat", unlit);
            SetC(mEcho, "_BaseColor", new Color(1.1f, 1.3f, 1.6f));

            // Light column: unlit, transparent, additive. Fog still applies, so far columns fade into the haze.
            mBeam = LoadOrCreateMaterial($"{MatDir}/V_LightColumn.mat", Shader.Find("Universal Render Pipeline/Unlit"));
            SetC(mBeam, "_BaseColor", new Color(1f, 0.62f, 0.32f, 0.2f));
            SetF(mBeam, "_Surface", 1f);
            SetF(mBeam, "_Blend", 2f); // additive
            mBeam.SetOverrideTag("RenderType", "Transparent");
            mBeam.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mBeam.SetInt("_DstBlend", (int)BlendMode.One);
            mBeam.SetInt("_ZWrite", 0);
            mBeam.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mBeam.renderQueue = (int)RenderQueue.Transparent;
        }

        // ---- the relay ----
        static void BuildRelay()
        {
            vessels.Clear();
            echoes.Clear();
            var t = Group("Relay", tRoute.parent);

            // Vessels: one per checkpoint, beside the running line so they never block it.
            Vessel(t, 0, "THE THRESHOLD", new Vector3(-7f, 300f, -16f));
            Vessel(t, 1, "THE COMPRESSION HALL", new Vector3(11f, HallFloorY(400f), 392f));
            Vessel(t, 2, "THE PLINTH", new Vector3(-12f, 267f, 532f));
            Vessel(t, 3, "THE FIRST FIN", new Vector3(-66f, IslandY, 900f));
            Vessel(t, 4, "THE SANCTUM", new Vector3(35f, SanctumY, 1240f));

            // Echo platforms (new route geometry: discoverable side paths).
            var side = Group("EchoPlatforms", tRoute);
            //  Causeway: a lone fragment off the left of the broken causeway (running-jump out, longer jump back).
            Floor(side, "Causeway_Lone", new Vector3(-14f, 281.5f, 452f), 7, 7, 2.5f, mSurf, 0.15f);
            Block(side, "Causeway_Lone_Under", new Vector3(5, 5, 5), new Vector3(-14f, 274f, 452f), mDark, -1f, true, new Vector3(0, 17, 0));
            //  Island: a low ledge off the west edge of the transfer island.
            Floor(side, "Island_Ledge", new Vector3(-89f, 191f, 900f), 9, 9, 3f, mSurf, 0.15f);
            Block(side, "Island_Ledge_Under", new Vector3(6, 9, 6), new Vector3(-89f, 179f, 900f), mDark, -1f, true, new Vector3(0, -11, 0));
            //  Sanctum: a far fragment beyond the colossal frame, level with the floor: an 8 m leap into the fog, at full speed, both ways.
            Floor(side, "Sanctum_Far", new Vector3(25f, 126f, 1284f), 8, 8, 3f, mSurf, 0.15f);
            Block(side, "Sanctum_Far_Under", new Vector3(5, 12, 5), new Vector3(25f, 111f, 1284f), mDark, -1f, true, new Vector3(0, 23, 0));

            // Echoes. Inscriptions are the only story text in the game; one line each.
            Echo(t, 0, new Vector3(24f, 301.3f, -20f), 1.8f, "Others stood here before you. Their lights went out one by one.");
            Echo(t, 1, new Vector3(10.6f, 290.3f, 138.5f), 1.8f, "The stone remembers every soul that crossed it, and none of their names.");
            Echo(t, 2, new Vector3(0f, 291.0f, 417.5f), 1.3f, "The light is not yours. It was given to you, and it can be taken.");
            Echo(t, 3, new Vector3(-14f, 282.8f, 452f), 1.8f, "Below the clouds there is no floor. Only falling, and those who are still falling.");
            Echo(t, 4, FinFacePoint(fin1Path, 0.35f, +1f, 3f), 2.2f, "No one built the citadel. It was here before the first soul, and it will be here after the last.");
            Echo(t, 5, new Vector3(-89f, 192.3f, 900f), 1.8f, "Stillness is how souls are lost here. Keep moving.");
            Echo(t, 6, FinFacePoint(fin2Path, 0.55f, -1f, 3f), 2.2f, "Beyond the last threshold, the firmament ends. No light has come back to say what lies past it.");
            Echo(t, 7, new Vector3(25f, 127.3f, 1284f), 1.8f, "You have walked this path before. You will not remember. Perhaps that is mercy.");

            // The finale monolith gets a dark seam that ignites when the last vessel is lit.
            if (finaleMonolith != null)
            {
                var seam = Block(finaleMonolith.transform, "MonolithSeam", new Vector3(14.3f, 0.45f, 14.3f), new Vector3(0, 9f, 0), mEmber, 0f, false);
                var seam2 = Block(finaleMonolith.transform, "MonolithSeamV", new Vector3(0.45f, 54f, 14.3f), new Vector3(0, 5f, 0), mEmber, 0f, false);
                finaleSeams = new[] { seam.GetComponent<Renderer>(), seam2.GetComponent<Renderer>() };
            }
        }

        static void Vessel(Transform parent, int index, string label, Vector3 pos)
        {
            var g = Group($"Vessel_{index}", parent);
            g.position = pos;
            Block(g, "Base", new Vector3(3.2f, 0.6f, 3.2f), Vector3.zero, mWarm, 0.08f);
            Block(g, "Stem", new Vector3(1.5f, 1.2f, 1.5f), new Vector3(0, 0.6f, 0), mDark, 0.06f);
            Block(g, "Basin", new Vector3(2.6f, 0.35f, 2.6f), new Vector3(0, 1.8f, 0), mWarm, 0.05f);
            var core = Block(g, "Core", new Vector3(0.45f, 1.5f, 0.45f), new Vector3(0, 2.15f, 0), mEmber, 0f, false);
            // Production art (Assets/Art/Models/Relay, see Assets/Art/ASSETS.md): the HD body replaces the look of
            // Base/Stem/Basin, whose colliders stay exactly as they were; the HD crystal replaces Core.
            if (VRPiece(g, "Body", "VR_Vessel_Body", "M_VR_Vessel", Vector3.zero, true) != null)
                foreach (var n in new[] { "Base", "Stem", "Basin" }) Object.DestroyImmediate(g.Find(n).GetComponent<MeshRenderer>());
            var coreHD = VRPiece(g, "CoreHD", "VR_Vessel_Core", "M_VR_VesselCore", new Vector3(0, 2.15f, 0), false);
            if (coreHD != null) { Object.DestroyImmediate(core); core = coreHD; core.name = "Core"; }
            // The column starts above head height, so up close you see the glowing core, not a wall of light.
            var beam = Block(g, "LightColumn", new Vector3(0.7f, 700f, 0.7f), new Vector3(0, 4.2f, 0), mBeam, 0f, false);
            var br = beam.GetComponent<MeshRenderer>();
            br.shadowCastingMode = ShadowCastingMode.Off;
            br.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(beam, 0);
            GameObjectUtility.SetStaticEditorFlags(core, 0);

            var lg = new GameObject("CoreLight");
            lg.transform.SetParent(g, false);
            lg.transform.localPosition = new Vector3(0, 3.2f, 0);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.3f);
            light.range = 16f;
            light.shadows = LightShadows.None;

            var v = g.gameObject.AddComponent<Vessel>();
            v.index = index;
            v.displayName = label;
            v.core = core.GetComponent<Renderer>();
            v.beam = br;
            v.coreLight = light;
            vessels.Add(v);
        }

        const string VRModelDir = "Assets/Art/Models/Relay", VRMatDir = "Assets/Art/Materials/Relay";

        /// Swaps the production Relay kit into the open Firmament scene in place (same result as a rebuild for the
        /// vessels and echoes, without regenerating anything else). Colliders, components and positions are untouched.
        [MenuItem("VANTH/Install Relay Art (in place)")]
        public static string InstallRelayArt()
        {
            int nv = 0, ne = 0;
            foreach (var v in Object.FindObjectsByType<Vessel>(FindObjectsInactive.Include))
            {
                var g = v.transform;
                if (g.Find("Body") == null && VRPiece(g, "Body", "VR_Vessel_Body", "M_VR_Vessel", Vector3.zero, true) != null)
                {
                    GameObjectUtility.SetStaticEditorFlags(g.Find("Body").gameObject, GameObjectUtility.GetStaticEditorFlags(g.Find("Base").gameObject));
                    foreach (var n in new[] { "Base", "Stem", "Basin" })
                    {
                        var r = g.Find(n) ? g.Find(n).GetComponent<MeshRenderer>() : null;
                        if (r != null) Object.DestroyImmediate(r);
                    }
                    nv++;
                }
                var old = g.Find("Core");
                if (old != null && old.GetComponent<MeshFilter>().sharedMesh.name != "VR_Vessel_Core")
                {
                    var hd = VRPiece(g, "Core", "VR_Vessel_Core", "M_VR_VesselCore", new Vector3(0, 2.15f, 0), false);
                    if (hd != null) { hd.transform.SetSiblingIndex(old.GetSiblingIndex()); Object.DestroyImmediate(old.gameObject); v.core = hd.GetComponent<Renderer>(); EditorUtility.SetDirty(v); }
                }
            }
            foreach (var e in Object.FindObjectsByType<Echo>(FindObjectsInactive.Include))
            {
                if (e.visual == null) continue;
                var tab = e.visual.Find("Tablet");
                if (tab != null && tab.GetComponent<MeshFilter>().sharedMesh.name == "VR_Echo_Tablet") continue;
                if (VRPiece(e.visual, "Tablet", "VR_Echo_Tablet", "M_VR_Echo", Vector3.zero, false) == null) continue;
                if (tab != null) Object.DestroyImmediate(tab.gameObject);
                var cap = e.visual.Find("Cap");
                if (cap != null) Object.DestroyImmediate(cap.gameObject);
                ne++;
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (nv + ne > 0) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
            return $"[map] Relay art installed: {nv} vessels, {ne} echoes";
        }

        /// One production Relay-kit mesh (no collider). Null if the export or its material is missing, so the
        /// caller keeps its placeholder.
        static GameObject VRPiece(Transform parent, string name, string model, string material, Vector3 localPos, bool castShadows)
        {
            Mesh mesh = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{VRModelDir}/{model}.fbx")) if (o is Mesh m) { mesh = m; break; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{VRMatDir}/{material}.mat");
            if (mesh == null || mat == null) { Debug.LogWarning($"[map] Relay kit: {model} or {material} missing, keeping the placeholder"); return null; }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!castShadows) GameObjectUtility.SetStaticEditorFlags(go, 0);
            return go;
        }

        static void Echo(Transform parent, int id, Vector3 pos, float radius, string text)
        {
            var g = Group($"Echo_{id}", parent);
            g.position = pos;
            var vis = Group("Visual", g);
            if (VRPiece(vis, "Tablet", "VR_Echo_Tablet", "M_VR_Echo", Vector3.zero, false) == null)
            {
                Block(vis, "Tablet", new Vector3(0.5f, 0.9f, 0.14f), new Vector3(0, -0.45f, 0), mEcho, 0.03f, false);
                Block(vis, "Cap", new Vector3(0.62f, 0.08f, 0.22f), new Vector3(0, 0.45f, 0), mDark, 0f, false);
            }
            foreach (var r in vis.GetComponentsInChildren<MeshRenderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            var lg = new GameObject("Glow");
            lg.transform.SetParent(g, false);
            var light = lg.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.75f, 0.85f, 1f);
            light.intensity = 2.5f;
            light.range = 7f;
            light.shadows = LightShadows.None;
            var e = g.gameObject.AddComponent<Echo>();
            e.id = id;
            e.inscription = text;
            e.radius = radius;
            e.visual = vis;
            e.glow = light;
            echoes.Add(e);
        }

        static Vector3[] fin1Path, fin2Path;

        /// <summary>A point on a fin's face: 'side' +1 = right face, -1 = left; 'depth' metres below the apex; 1 m off the face.</summary>
        static Vector3 FinFacePoint(Vector3[] smooth, float along, float side, float depth)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(along * (smooth.Length - 1)), 1, smooth.Length - 2);
            Vector3 p = smooth[i];
            Vector3 f = (smooth[i + 1] - smooth[i - 1]); f.y = 0f; f.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, f).normalized * side;
            float slope = 60f * Mathf.Deg2Rad;
            Vector3 onFace = p + Vector3.down * depth + right * (depth / Mathf.Tan(slope));
            Vector3 normal = (right * Mathf.Sin(slope) + Vector3.up * Mathf.Cos(slope)).normalized;
            return onFace + normal * 1.0f;
        }

        static void BuildRelaySystems(GameObject systems, GameObject player, CheckpointManager mgr)
        {
            var pm = player.GetComponent<PlayerMovement>();
            var run = systems.AddComponent<RelayRun>();
            run.player = pm;
            run.input = player.GetComponent<PlayerInputReader>();
            run.checkpoints = mgr;
            vessels.Sort((a, b) => a.index.CompareTo(b.index));
            run.vessels = vessels.ToArray();
            run.echoes = echoes.ToArray();
            run.legLife = new[] { 50f, 26f, 52f, 56f, 30f, 90f, 120f, 75f };
            run.legRadiant = new[] { 26f, 10f, 23f, 20f, 5.5f, 13f, 33f, 19f }; // just under a clean bot run: RADIANT needs real skill
            run.echoLifeBonus = 0.05f;
            run.emberLight = player.transform.Find("CameraPivot/EmberLight")?.GetComponent<Light>();
            run.postVolume = Object.FindAnyObjectByType<Volume>();
            run.finaleMonolith = finaleMonolith != null ? finaleMonolith.transform : null;
            run.finaleSeams = finaleSeams;
            run.hints = new[]
            {
                new RelayRun.Hint { centre = new Vector3(0, 301, 228), size = new Vector3(18, 8, 16), text = "hint.0" },
                new RelayRun.Hint { centre = new Vector3(0, 287, 400), size = new Vector3(30, 8, 10), text = "hint.1" },
                new RelayRun.Hint { centre = new Vector3(0, 274, 586), size = new Vector3(18, 8, 14), text = "hint.2" },
                new RelayRun.Hint { centre = new Vector3(-50, 198, 918), size = new Vector3(40, 8, 16), text = "hint.3" },
                new RelayRun.Hint { centre = new Vector3(-94, 127, 1222), size = new Vector3(8, 8, 12), text = "hint.4" },
                new RelayRun.Hint { centre = new Vector3(-172, 141, 1116), size = new Vector3(20, 8, 6), text = "hint.5" },
                new RelayRun.Hint { centre = new Vector3(-62, 127, 1205), size = new Vector3(10, 8, 8), text = "hint.6" },
            };
            var hud = systems.AddComponent<RelayHUD>();
            hud.run = run;
            BuildFlowSystems(systems, player, run);
        }

        /// <summary>The ember you carry: a warm point light held low in front of the camera.</summary>
        static void AddEmberLight(Transform pivot)
        {
            var go = new GameObject("EmberLight");
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = new Vector3(0.28f, -0.45f, 0.45f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.58f, 0.28f);
            l.intensity = 2f;
            l.range = 9f;
            l.shadows = LightShadows.None;
        }
    }
}
