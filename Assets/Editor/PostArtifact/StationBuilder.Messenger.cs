using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Vanth.Carry;
using Vanth.Messaging;
using Vanth.PostArtifact;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The messaging device (its materials, prefabs and settings), its place on the control desk in Room 380, and the two chairs at the desks
    /// that can be pushed. The menu entry adds all of it to the finished scene: nothing else is placed anew, moved or baked again.
    /// Model: ArtSource/Blender/Messenger. Sounds: ArtSource/Audio/Messenger.
    /// </summary>
    public static partial class StationBuilder
    {
        const string Msg = "Assets/Messenger/", Bag = "Assets/Inventory/";
        // millimetres of the model (messenger_device.py): middle and size of the screen, the light over it, the keys
        static readonly Vector3 ScreenAt = new Vector3(-6.5f, 23f, -9.4f), ScreenSize = new Vector3(65f, 58.5f, 1f);

        [MenuItem("VANTH/Citadel/Put the messaging device and the loose chairs into Room 380")]
        public static void MessengerMenu() => Debug.Log(AddMessenger());

        public static string AddMessenger()
        {
            var scene = EditorSceneManager.GetActiveScene(); if (EditorApplication.isPlaying) return "[messenger] refused: the game is running."; if (scene.path != ScenePath) return "[messenger] open " + ScenePath + " first."; if (scene.isDirty) return "[messenger] refused: the scene has unsaved changes.";
            world = scene.GetRootGameObjects().First(g => g.name == "MemoryStation").transform; MessengerAssets(); PlaceMessenger(); LoosenChairs(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); return "[messenger] lies on the control desk; both chairs are loose";
        }

        // ---- assets
        static T Asset<T>(string path) where T : ScriptableObject { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }

        static Material Plain(string name, string shader) { string p = Msg + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), p); m.shader = Shader.Find(shader); return m; }

        static Material Worn(string name)
        {
            Texture2D T(string n, int k) { string p = Msg + "Textures/" + name + n + ".png"; MapImport(p, k); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            var m = Plain(name, "Universal Render Pipeline/Lit"); var mask = T("_Mask", 2); m.SetTexture("_BaseMap", T("_Color", 0)); m.SetTexture("_BumpMap", T("_Normal", 1)); m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_Smoothness", 1f); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); EditorUtility.SetDirty(m); return m;
        }

        static void Model(string file, Material m, bool shapes)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(Msg + "Models/" + file + ".fbx"); i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.importCameras = i.importLights = i.importVisibility = false; i.importBlendShapes = shapes; i.importBlendShapeNormals = ModelImporterNormals.Calculate; i.isReadable = false; i.generateSecondaryUV = false; i.importNormals = ModelImporterNormals.Import;
            i.importTangents = ModelImporterTangents.CalculateMikk; i.meshCompression = ModelImporterMeshCompression.Off; i.addCollider = false; i.useFileScale = true; i.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), file), m); i.SaveAndReimport();
        }

        static void MessengerAssets()
        {
            var body = Worn("Msg_Device"); var glove = Worn("Msg_Hand"); Model("Msg_Device", body, false); Model("Msg_Hand", glove, true); MapImport(Msg + "Textures/Msg_Glass.png", 2);
            var glass = Plain("Msg_Screen", "VANTH/Messenger Screen"); glass.SetTexture("_Glass", AssetDatabase.LoadAssetAtPath<Texture2D>(Msg + "Textures/Msg_Glass.png")); EditorUtility.SetDirty(glass);
            var lens = Plain("Msg_Lens", "Universal Render Pipeline/Lit"); lens.SetColor("_BaseColor", new Color(0.16f, 0.018f, 0.014f)); lens.SetFloat("_Smoothness", 0.9f); lens.EnableKeyword("_EMISSION"); lens.SetColor("_EmissionColor", Color.black); lens.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(lens);
            var ic = (TextureImporter)AssetImporter.GetAtPath(Msg + "Textures/Msg_Icon.png"); ic.textureType = TextureImporterType.GUI; ic.alphaIsTransparency = true; ic.mipmapEnabled = true; ic.textureCompression = TextureImporterCompression.Uncompressed; ic.SaveAndReimport();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Msg + "Audio" })) { var a = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)); a.forceToMono = true; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.PCM; s.preloadAudioData = true; a.defaultSampleSettings = s; a.SaveAndReimport(); }

            Directory.CreateDirectory(Msg + "Prefabs"); var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Msg + "Models/Msg_Device.fbx").GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.sharedMesh.name, f => f.sharedMesh);
            MessengerDevice Device(Transform root, float tremble, bool shadow)
            {
                var d = root.gameObject.AddComponent<MessengerDevice>(); var sh = new GameObject("Shakes").transform; sh.SetParent(root, false); d.shakes = sh; d.tremble = tremble;
                Renderer Piece(string mesh, Vector3 mm, Material m)
                {
                    var g = new GameObject(mesh); g.transform.SetParent(sh, false); g.transform.localPosition = mm * 0.001f; g.AddComponent<MeshFilter>().sharedMesh = parts[mesh]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; return r;
                }
                Piece("Msg_Body", Vector3.zero, body); float low = 23f - 58.5f * 0.5f; d.answerKeys = new[] { 18.8f, 11f, 3.2f }.Select((z, i) => Piece("Msg_Key" + (i + 1), new Vector3(35.4f, low + z, -11f), body).transform).ToArray(); d.sendKey = Piece("Msg_Send", new Vector3(28.2f, -39.2f, -11f), body).transform; d.lamp = Piece("Msg_Lamp", new Vector3(33f, 58f, -12.4f), lens);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Screen"; q.transform.SetParent(sh, false); q.transform.localPosition = ScreenAt * 0.001f; q.transform.localScale = ScreenSize * 0.001f; d.screen = q.GetComponent<Renderer>(); d.screen.sharedMaterial = glass; d.screen.shadowCastingMode = ShadowCastingMode.Off;
                var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = new Vector3(-0.0065f, 0.020f, -0.085f); l.type = LightType.Point; l.color = new Color(0.30f, 1f, 0.36f); l.intensity = 0.0016f; l.range = 0.6f; l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime; d.glow = l; return d;
            }
            GameObject Prefab(GameObject g, string name) { var p = PrefabUtility.SaveAsPrefabAsset(g, Msg + "Prefabs/" + name + ".prefab"); Object.DestroyImmediate(g); return p; }

            // in the hand
            var held = new GameObject("Msg_Held"); var h = held.AddComponent<MessengerHeld>(); var dev = new GameObject("Device").transform; dev.SetParent(held.transform, false); h.device = Device(dev, 0.00022f, false);
            h.hand = new GameObject("Hand").AddComponent<SkinnedMeshRenderer>(); h.hand.transform.SetParent(held.transform, false); h.hand.sharedMesh = AssetDatabase.LoadAllAssetsAtPath(Msg + "Models/Msg_Hand.fbx").OfType<Mesh>().First(); h.hand.sharedMaterial = glove; h.hand.shadowCastingMode = ShadowCastingMode.Off; h.hand.updateWhenOffscreen = true; h.hand.quality = SkinQuality.Bone1; var heldPrefab = Prefab(held, "Msg_Held");
            // where it lies
            var lies = new GameObject("Msg_Pickup"); var p = lies.AddComponent<MessengerPickup>(); p.reach = 2.3f; var dl = new GameObject("Device").transform; dl.SetParent(lies.transform, false); p.device = Device(dl, 0.0006f, true); var fo = new GameObject("Focus").transform; fo.SetParent(lies.transform, false); fo.localPosition = new Vector3(0f, -0.10f, -0.06f); p.focus = fo; Prefab(lies, "Msg_Pickup");

            var item = Asset<ItemDefinition>(Msg + "Item_Messenger.asset"); item.id = "messenger"; item.nameEnglish = "field terminal"; item.nameGeorgian = "საველე ტერმინალი"; item.icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Msg + "Textures/Msg_Icon.png"); item.held = heldPrefab.GetComponent<HeldItem>(); EditorUtility.SetDirty(item);
            var cat = Asset<ItemCatalog>(Bag + "Resources/VanthItems.asset"); if (!cat.items.Contains(item)) cat.items = cat.items.Where(i => i).Append(item).ToArray(); EditorUtility.SetDirty(cat);
            Directory.CreateDirectory(Msg + "Resources"); AssetDatabase.Refresh(); var set = Asset<MessengerSettings>(Msg + "Resources/VanthMessenger.asset"); AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Msg + "Audio/Device_" + n + ".wav"); set.talks = new[] { AssetDatabase.LoadAssetAtPath<TextAsset>(Msg + "Dialogue/Message_Dialogue_1.txt") };
            set.item = item; set.ring = C("Ring"); set.buzz = C("Buzz"); set.message = C("Message"); set.send = C("Send"); set.key = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MemoryStation/Power/Button.wav"); set.take = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/MemoryStation/Power/Detent_03.wav"); set.output = StationSound.Group("Doors"); EditorUtility.SetDirty(set); AssetDatabase.SaveAssets();
        }

        // ---- Room 380
        /// <summary>On the slope of the control desk, at its free end beside the starting lever: whoever starts the generator stands before it.</summary>
        static void PlaceMessenger()
        {
            var old = world.Find("Messenger"); if (old) Object.DestroyImmediate(old.gameObject); var g = new GameObject("Messenger").transform; g.SetParent(world, false);
            var slope = world.GetComponentsInChildren<Transform>(true).First(t => t.name == "Slope" && t.parent.name == "ControlDesk"); var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Msg + "Prefabs/Msg_Pickup.prefab")); o.transform.SetParent(g, false);
            o.transform.SetPositionAndRotation(slope.TransformPoint(-0.752f, 0.0153f, 0.112f), slope.rotation * Quaternion.Euler(0f, 13f, 0f) * Quaternion.Euler(90f, 0f, 0f));
        }

        /// <summary>The chair at the office desk and the stool at the job sheet table. Both stay exactly where they stand.</summary>
        static void LoosenChairs()
        {
            void Loose(string name, Vector3 near, float kilos)
            {
                var t = world.Find("Workplace").GetComponentsInChildren<Transform>(true).Where(c => c.name == name).OrderBy(c => (c.position - near).sqrMagnitude).First(); foreach (var c in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
                var b = t.GetComponent<Rigidbody>() ? t.GetComponent<Rigidbody>() : t.gameObject.AddComponent<Rigidbody>(); b.mass = kilos; b.linearDamping = 0.4f; b.angularDamping = 1.6f; b.useGravity = true; b.interpolation = RigidbodyInterpolation.Interpolate; b.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; if (!t.GetComponent<LooseChair>()) t.gameObject.AddComponent<LooseChair>(); EditorUtility.SetDirty(t.gameObject);
            }
            Loose("Work_Chair", new Vector3(77.75f, 0f, 294.25f), 9f); Loose("Prop_Stool", new Vector3(79.90f, 0f, 283.60f), 6f);
        }
    }
}
