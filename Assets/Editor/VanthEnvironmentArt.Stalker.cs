using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The stalker's Scream redesign (ArtSource/Blender/Threshold/vanth_stalker_scream.py), put into the Threshold
    /// scene as it stands: the stalker object, its AI, voice and footstep sources are kept; only its joints' rest
    /// positions (the neck and head are longer, the shoulders narrower), its skinned mesh (with the face shape keys)
    /// and its material change. Idempotent. The original model, mesh and material stay in the project untouched.
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        public const string StalkerScreamModel = "Assets/Art/Models/Threshold/VT_Stalker_Scream.fbx";
        const string StalkerTex = "Assets/Threshold/Textures/Stalker";
        const string StalkerScreamMat = "Assets/Threshold/Materials/Thr_Stalker_Scream.mat";

        /// <summary>Which redesign is being applied (the Scream pass, or the pale one of 2026-12-20): model, textures, material, mesh.</summary>
        class StalkerLook { public string model, texDir, texPrefix, mat, matName, mesh; }
        static readonly StalkerLook ScreamLook = new StalkerLook { model = StalkerScreamModel, texDir = StalkerTex, texPrefix = "Thr4K_Stalker_", mat = StalkerScreamMat, matName = "Thr_Stalker_Scream", mesh = "Thr_Stalker_Scream_Skinned" };
        static readonly StalkerLook PaleLook = new StalkerLook { model = "Assets/Art/Models/Threshold/VT_Stalker_Pale.fbx", texDir = "Assets/Threshold/Textures/StalkerPale", texPrefix = "Thr4K_StalkerPale_", mat = "Assets/Threshold/Materials/Thr_Stalker_Pale.mat", matName = "Thr_Stalker_Pale", mesh = "Thr_Stalker_Pale_Skinned" };
        static StalkerLook look = ScreamLook;

        [MenuItem("VANTH/Apply Stalker Pale Redesign")]
        static void ApplyStalkerPaleMenu() => Debug.Log(ApplyStalkerPale(true));

        /// <summary>The pale stalker (ArtSource/Blender/Threshold/vanth_stalker_pale.py), applied exactly as the Scream pass is; the Scream model and material stay in the project.</summary>
        public static string ApplyStalkerPale(bool save)
        {
            look = PaleLook;
            try { return ApplyStalkerScream(save); } finally { look = ScreamLook; }
        }

        [MenuItem("VANTH/Apply Stalker Scream Redesign")]
        static void ApplyStalkerScreamMenu() => Debug.Log(ApplyStalkerScream(true));

        public static string ApplyStalkerScream(bool save)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Citadel_Stage_02.unity")) return "open Citadel_Stage_02 first";
            var body = Object.FindAnyObjectByType<Vanth.Threshold.StalkerBody>(FindObjectsInactive.Include);
            if (body == null) return "no stalker in the scene";
            if (!PrepareStalkerModel()) return "model missing: " + look.model;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(look.model);
            var src = model.GetComponentInChildren<SkinnedMeshRenderer>();

            // joints at the new model's joint positions, rest rotation zero (what StalkerBody poses)
            var rest = new Dictionary<string, Vector3>();
            foreach (var b in src.bones) rest[b.name] = model.transform.InverseTransformPoint(b.position);
            var joints = new Dictionary<string, Transform>();
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) if (rest.ContainsKey(t.name) && !joints.ContainsKey(t.name)) joints[t.name] = t;
            foreach (var b in src.bones) if (!joints.ContainsKey(b.name)) return "stalker has no joint " + b.name;
            Undo.RegisterFullObjectHierarchyUndo(body.gameObject, "Stalker Scream");
            foreach (var kv in joints)
            {
                var t = kv.Value;
                t.localRotation = Quaternion.identity;
                Vector3 parentRest = t.parent != null && rest.TryGetValue(t.parent.name, out var pr) ? pr : Vector3.zero;
                t.localPosition = rest[kv.Key] - parentRest;
            }
            body.hipHeight = rest["Hips"].y;

            // the skin: the same object, re-bound
            var smr = body.skin != null ? body.skin : body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null) return "stalker has no skinned mesh";
            var toModel = model.transform.worldToLocalMatrix * src.transform.localToWorldMatrix;
            smr.transform.localPosition = toModel.GetColumn(3); smr.transform.localRotation = toModel.rotation; smr.transform.localScale = toModel.lossyScale;
            var bones = new Transform[src.bones.Length];
            var binds = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = joints[src.bones[i].name];
                binds[i] = bones[i].worldToLocalMatrix * smr.transform.localToWorldMatrix;
            }
            smr.sharedMesh = null;
            var skinMesh = ThresholdMeshes.Rebound(src.sharedMesh, look.mesh, binds);
            // rewritten in place with another vertex count, its old GPU data stays and it is not drawn: load it again
            string skinPath = AssetDatabase.GetAssetPath(skinMesh);
            AssetDatabase.SaveAssetIfDirty(skinMesh);
            Resources.UnloadAsset(skinMesh);
            AssetDatabase.ImportAsset(skinPath, ImportAssetOptions.ForceUpdate);
            smr.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(skinPath);
            smr.bones = bones;
            smr.rootBone = joints["Hips"];
            smr.quality = SkinQuality.Bone4;
            smr.sharedMaterial = StalkerMaterial();
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.skinnedMotionVectors = true;
            smr.localBounds = new Bounds(new Vector3(0f, 0.1f, 0.3f), new Vector3(2.6f, 4.4f, 3.0f));
            for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) smr.SetBlendShapeWeight(i, 0f);
            body.skin = smr;

            // What the game uses stays exactly as it was: `head` (the AI's eye, the voice's position) becomes an
            // invisible anchor on a hidden chain with the ORIGINAL model's joints, posed by the original formulas
            // (StalkerBody.Legacy); the visible head is `headBone`.
            var oldModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Threshold/VT_Stalker.fbx");
            var osrc = oldModel ? oldModel.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (osrc == null) return "original model missing: the legacy anchor can't be made, nothing saved";
            var orest = new Dictionary<string, Vector3>();
            foreach (var b in osrc.bones) orest[b.name] = oldModel.transform.InverseTransformPoint(b.position);
            Transform L(string name, Transform parent, string restName, string parentRest)
            {
                var t = parent.Find(name);
                if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
                t.localPosition = orest[restName] - (parentRest == null ? Vector3.zero : orest[parentRest]);
                t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
                return t;
            }
            var lHips = L("Legacy_Hips", body.transform, "Hips", null);
            var lSpine = L("Legacy_Spine", lHips, "Spine", "Hips");
            var lChest = L("Legacy_Chest", lSpine, "Chest", "Spine");
            var lNeck = L("Legacy_Neck", lChest, "Neck", "Chest");
            var lHead = L("Legacy_Head", lNeck, "Head", "Neck");
            body.legacyHips = lHips; body.legacySpine = lSpine; body.legacyChest = lChest; body.legacyNeck = lNeck;
            body.legacyHipHeight = orest["Hips"].y;
            var headBone = joints["Head"];
            body.headBone = headBone; body.head = lHead;
            var moved = new List<Transform>();
            foreach (Transform ch in headBone) if (ch.GetComponent<AudioSource>()) moved.Add(ch);
            foreach (var ch in moved) ch.SetParent(lHead, false);   // keeps each one's local offset from the head
            EditorUtility.SetDirty(body); EditorUtility.SetDirty(smr);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            return $"stalker: {smr.sharedMesh.vertexCount} verts, {smr.sharedMesh.triangles.Length / 3} tris, {bones.Length} joints, {smr.sharedMesh.blendShapeCount} shapes";
        }

        /// <summary>The model's import: its own normals smoothed whole, shape keys with computed normals, no
        /// animation, no materials (the builder's material is used).</summary>
        static bool PrepareStalkerModel()
        {
            var imp = AssetImporter.GetAtPath(look.model) as ModelImporter;
            if (imp == null) return false;
            if (!imp.importBlendShapes || imp.importNormals != ModelImporterNormals.Calculate || imp.importAnimation || imp.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                imp.importBlendShapes = true;
                imp.importNormals = ModelImporterNormals.Calculate; imp.normalSmoothingAngle = 180f;
                imp.importBlendShapeNormals = ModelImporterNormals.Calculate;
                imp.importTangents = ModelImporterTangents.CalculateMikk;
                imp.importAnimation = false; imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.meshCompression = ModelImporterMeshCompression.Off; imp.optimizeMeshVertices = true; imp.optimizeMeshPolygons = true;
                imp.SaveAndReimport();
            }
            return true;
        }

        static Texture2D StalkerTexture(string file, TextureImporterType type, bool srgb, int size)
        {
            string path = $"{look.texDir}/{look.texPrefix}{file}";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != type || imp.sRGBTexture != srgb || imp.maxTextureSize != size || !imp.streamingMipmaps || imp.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                imp.textureType = type; imp.sRGBTexture = srgb; imp.mipmapEnabled = true; imp.streamingMipmaps = true;
                imp.maxTextureSize = size; imp.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7, BC5 for the normal
                imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 4; imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A new material (Thr_Stalker_Skin, which the old body uses, is left as it is): URP Lit, 4K colour and
        /// normal, a 2K mask (R metal 0, G AO, A smoothness: wet in the mouth and eyes, drier skin).</summary>
        static Material StalkerMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(look.mat);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = look.matName };
                AssetDatabase.CreateAsset(mat, look.mat);
            }
            var col = StalkerTexture("Color.png", TextureImporterType.Default, true, 4096);
            var nrm = StalkerTexture("Normal.png", TextureImporterType.NormalMap, false, 4096);
            var msk = StalkerTexture("Mask.png", TextureImporterType.Default, false, 2048);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", col); mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTexture("_BumpMap", nrm); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", msk); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 0f); mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetTexture("_OcclusionMap", msk); mat.SetFloat("_OcclusionStrength", 1f); mat.EnableKeyword("_OCCLUSIONMAP");
            mat.SetFloat("_SpecularHighlights", 1f); mat.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
