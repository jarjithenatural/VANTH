using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Relay;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The one change the Citadel makes to the Firmament: after the ending at the sealed gate, the doors part and the
    /// dark between them leads into Citadel_Stage_01_TheThreshold. Adds a CitadelPassage to the citadel root (and a
    /// black plane behind the doors), clears the static flags of the two doors so they can move. Nothing else in the
    /// Firmament is touched. Idempotent: running it again replaces only what it added.
    /// </summary>
    public static class CitadelGateInstaller
    {
        const string FirmamentPath = "Assets/Scenes/VANTH_Suspended.unity";
        const string VoidMatPath = "Assets/Citadel/Materials/V_Cit_Void.mat";

        [MenuItem("VANTH/Citadel/Install Gate Passage In Firmament")]
        public static void InstallMenu() => Debug.Log(InstallInFirmament());

        /// <summary>Patches the Firmament scene file (opening it if needed; refuses over unsaved changes elsewhere).</summary>
        public static string InstallInFirmament()
        {
            var active = EditorSceneManager.GetActiveScene();
            bool wasOpen = active.path == FirmamentPath;
            if (active.isDirty) return $"[citadel] refused: '{active.name}' has unsaved changes. Nothing was touched.";
            string previous = active.path;
            var scene = wasOpen ? active : EditorSceneManager.OpenScene(FirmamentPath, OpenSceneMode.Single);

            var root = GameObject.Find("TheCitadel");
            var relay = Object.FindAnyObjectByType<RelayRun>();
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            string result = root == null || relay == null || player == null
                ? "[citadel] Firmament scene has no TheCitadel / RelayRun / player: nothing installed."
                : Install(root.transform, relay, player);
            if (root != null && relay != null && player != null)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!wasOpen && !string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
            return result;
        }

        /// <summary>Adds the passage to a citadel root (called by the map builder too; does not save).</summary>
        public static string Install(Transform citadelRoot, RelayRun relay, PlayerMovement player)
        {
            foreach (var old in citadelRoot.GetComponents<CitadelPassage>()) Object.DestroyImmediate(old);
            var oldDark = citadelRoot.Find("GateDarkness");
            if (oldDark) Object.DestroyImmediate(oldDark.gameObject);

            var doorL = citadelRoot.Find("GateDoor_L");
            var doorR = citadelRoot.Find("GateDoor_R");
            if (doorL == null || doorR == null) return "[citadel] gate doors not found under TheCitadel: nothing installed.";
            foreach (var d in new[] { doorL, doorR }) GameObjectUtility.SetStaticEditorFlags(d.gameObject, 0);

            var seams = new System.Collections.Generic.List<Renderer>();
            foreach (var n in new[] { "GateSeam", "GateSeam_Lintel" })
            {
                var t = citadelRoot.Find(n);
                if (t && t.TryGetComponent<Renderer>(out var r)) seams.Add(r);
            }

            // The black behind the doors: 37 x 260 m, just behind their back faces. Solid, so nothing walks into
            // the keep while the screen fades.
            var dark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dark.name = "GateDarkness";
            dark.transform.SetParent(citadelRoot, false);
            dark.transform.localPosition = new Vector3(0f, 185f + 130f, 87.05f);
            dark.transform.localRotation = Quaternion.identity;
            dark.transform.localScale = new Vector3(37f, 260f, 0.1f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(VoidMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.SetColor("_BaseColor", new Color(0.004f, 0.005f, 0.006f));
                AssetDatabase.CreateAsset(mat, VoidMatPath);
            }
            var mr = dark.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            dark.SetActive(false);

            var passage = citadelRoot.gameObject.AddComponent<CitadelPassage>();
            passage.relay = relay;
            passage.player = player;
            passage.doorL = doorL; passage.doorR = doorR;
            passage.seams = seams.ToArray();
            passage.darkness = dark;
            passage.scene = CitadelSave.SceneName;
            return $"[citadel] gate passage installed on {citadelRoot.name} ({seams.Count} seams).";
        }
    }
}
