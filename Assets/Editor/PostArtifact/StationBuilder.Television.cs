using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The television on the office wall of Room 380. The menu entry hangs it into the finished scene: nothing else is placed anew, moved
    /// or baked again. A rebuild of the whole station (Build) hangs it up as well.
    /// Model: station_hero.py, set tv. Film, small print, shader: Assets/PostArtifact/Broadcast (made by ArtSource/Broadcast).
    /// </summary>
    public static partial class StationBuilder
    {
        const string Cast = "Assets/PostArtifact/Broadcast/";

        [MenuItem("VANTH/Citadel/Hang the television into Room 380")]
        public static void TelevisionMenu() => Debug.Log(AddTelevision());

        public static string AddTelevision()
        {
            var scene = EditorSceneManager.GetActiveScene(); if (EditorApplication.isPlaying) return "[television] refused: the game is running."; if (scene.path != ScenePath) return "[television] open " + ScenePath + " first."; if (scene.isDirty) return "[television] refused: the scene has unsaved changes.";
            // the model gets the station's import settings and its material, as Setup does for every model
            TelevisionMaterial(); var i = (ModelImporter)AssetImporter.GetAtPath(Models + "Sta_TV.fbx"); i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importBlendShapes = i.importVisibility = false; i.isReadable = false; i.generateSecondaryUV = false;
            i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.useFileScale = true; i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Sta_TV"), Mat("Sta_TV")); i.SaveAndReimport();
            parts.Clear(); foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Sta_TV.fbx").GetComponentsInChildren<MeshRenderer>(true)) parts[r.GetComponent<MeshFilter>().sharedMesh.name] = r.gameObject;
            world = scene.GetRootGameObjects().First(g => g.name == "MemoryStation").transform; var old = world.Find("Television"); if (old) Object.DestroyImmediate(old.gameObject);
            HangTelevision(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return "[television] hangs in Room 380";
        }

        static void HangTelevision()
        {
            TelevisionMaterial();
            var small = Enumerable.Range(1, 3).Select(i => SmallPrint(Cast + "Civic9_Ticker_" + i + ".png")).ToArray(); var glass = AssetDatabase.LoadAssetAtPath<Material>(Cast + "Television.mat"); if (!glass) AssetDatabase.CreateAsset(glass = new Material(Shader.Find("VANTH/Television")), Cast + "Television.mat");
            Group("Television"); lightFrom = null; group.position = new Vector3(79.0f, 2.06f, 297.40f); On(group, "Tele_Mount", 0, 0, 0); var body = On(group, "Tele_Body", 0, -0.255f, 0, Gi.None, -7f); body.gameObject.AddComponent<BoxCollider>(); var box = body.GetComponent<BoxCollider>(); box.center = new Vector3(0f, -0.018f, 0.045f); box.size = new Vector3(0.985f, 0.612f, 0.125f);
            GameObject Face(string n, Vector3 at, Vector3 size, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = n; g.transform.SetParent(body, false); g.transform.localPosition = at; g.transform.localScale = size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes; return g;
            }
            var tv = body.gameObject.AddComponent<Television>(); tv.screen = Face("Picture", Vector3.zero, new Vector3(0.930f, 0.523f, 1f), glass).GetComponent<Renderer>(); tv.standby = Face("Standby", new Vector3(0.453f, -0.2935f, -0.0125f), Vector3.one * 0.0055f, Mat("Sta_signal")).GetComponent<Renderer>();
            tv.film = AssetDatabase.LoadAssetAtPath<VideoClip>(Cast + "Civic9_EveningNews.mp4"); tv.small = small; tv.output = StationSound.Group("Doors"); tv.office = Box(75.6f, 82.8f, -0.5f, 6f, 292.6f, 297.4f);
            var l = Glow(body, new Vector3(0f, 0f, -0.10f), LightType.Spot, 4.5f, 1.1f, new Color(0.72f, 0.84f, 1f)); l.transform.localRotation = Quaternion.Euler(12f, 180f, 0f); l.spotAngle = 125f; l.innerSpotAngle = 40f; tv.glow = l; EditorUtility.SetDirty(tv);
        }

        static void TelevisionMaterial()
        {
            foreach (var (n, k) in new[] { ("_Color", 0), ("_Normal", 1), ("_Mask", 2) }) MapImport(Tex + "Sta_TV" + n + ".png", k); Maps(Surf("Sta_TV", 4, Color.white, 1f, ("_Grime", 0.25f), ("_Dust", 0.40f), ("_Tone", 0.05f)), "Sta_TV", ".png", ".png");
        }

        static Texture2D SmallPrint(string path)
        {
            var i = (TextureImporter)AssetImporter.GetAtPath(path); if (i.textureType != TextureImporterType.SingleChannel || i.maxTextureSize != 8192)
            {
                i.textureType = TextureImporterType.SingleChannel; var s = new TextureImporterSettings(); i.ReadTextureSettings(s); s.singleChannelComponent = TextureImporterSingleChannelComponent.Red; i.SetTextureSettings(s); i.sRGBTexture = false; i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = true; i.maxTextureSize = 8192;
                i.wrapModeU = TextureWrapMode.Repeat; i.wrapModeV = TextureWrapMode.Clamp; i.filterMode = FilterMode.Trilinear; i.anisoLevel = 8; i.textureCompression = TextureImporterCompression.Uncompressed; i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
