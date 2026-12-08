using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// STAGES 3–4: the impossible architecture and the detailing, all under one collider-free root.
    ///
    /// Far field (Blender kit, Assets/Art/Models/Megastructures): pillars that pierce both the cloud sea and the
    /// overcast, monoliths rising from and hanging into the clouds, inverted ziggurats with nothing above them,
    /// cantilevers reaching into nothing, bridges that begin and end in mid-air, gates to nowhere.
    /// Near field: soft light shafts, and drifting air motes around the camera.
    ///
    /// Safety rules, checked for every piece: no colliders; far pieces stay clear of every playable collider by a
    /// wide margin; nothing blocks the line of sight from any checkpoint to the citadel gate.
    /// (Every floating slab on the route already has its own structure beneath it from the map builder.)
    /// </summary>
    public static partial class VanthEnvironmentArt
    {
        const string KitDir = "Assets/Art/Models/Megastructures";
        const string GenDir = "Assets/Art/Models/Generated";
        const string ShaftShaderPath = "Assets/Art/Atmosphere/LightShaft.shader";

        static System.Random rng;
        static List<Bounds> solids;                 // playable colliders (world AABBs)
        static List<Bounds> placed;                 // our far pieces, so they don't pile into each other
        static List<(Vector3 a, Vector3 b)> sights; // checkpoint eye -> citadel gate
        static int rejected;

        public static string ApplyStructures()
        {
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            rng = new System.Random(2027);
            rejected = 0;
            Directory.CreateDirectory(GenDir);

            // What must stay untouched.
            solids = new List<Bounds>();
            foreach (var c in Object.FindObjectsByType<Collider>())
                if (!c.isTrigger && c.bounds.size.magnitude < 3000f) solids.Add(c.bounds);
            placed = new List<Bounds>();
            var cloudRoot = GameObject.Find("Clouds")?.transform;
            foreach (var r in Object.FindObjectsByType<Renderer>())
                if (r.transform.root.name == "World" && r.transform.parent != null && r.bounds.size.magnitude > 60f && r.bounds.size.magnitude < 3000f
                    && (cloudRoot == null || !r.transform.IsChildOf(cloudRoot)))
                    placed.Add(r.bounds); // existing big structures: don't stack new ones inside them
            sights = new List<(Vector3, Vector3)>();
            Vector3 gate = new Vector3(-424f, 315f, 1005f);
            foreach (var r in Object.FindObjectsByType<Renderer>()) if (r.name == "GateSeam") gate = r.bounds.center;
            foreach (var cp in Object.FindObjectsByType<Vanth.Checkpoints.Checkpoint>())
                sights.Add((cp.SpawnTransform.position + Vector3.up * 1.7f, gate));

            ImportKit();
            var mDark = Mat("V_Concrete_Dark"); var mWall = Mat("V_Concrete_Wall"); var mWarm = Mat("V_Concrete_Warm");
            var mCit = Mat("V_Concrete_Citadel") ?? mDark;

            int far = 0;
            far += FarField(root, "EndlessPillars", "VM_Pillar", 16, 900f, 3200f, () => Rf(-200f, 500f), () => new Vector3(R(1.6f, 3.2f), R(1.6f, 2.4f), R(1.6f, 3.2f)), mDark, 150f);
            far += FarField(root, "RisingMonoliths", "VM_Monolith", 16, 650f, 2400f, () => Rf(-180f, 40f), () => Vector3.one * R(1.2f, 2.6f), mWall, 120f);
            far += FarField(root, "HangingMonoliths", "VM_Monolith", 7, 700f, 2400f, () => Rf(760f, 1000f), () => Vector3.one * R(1.2f, 2.2f), mDark, 120f, inverted: true);
            far += FarField(root, "InvertedZiggurats", "VM_InvertedZiggurat", 9, 450f, 1800f, () => Rf(380f, 640f), () => Vector3.one * R(0.9f, 2.2f), mWarm, 110f);
            far += FarField(root, "Cantilevers", "VM_Cantilever", 7, 600f, 2000f, () => Rf(-120f, 60f), () => Vector3.one * R(1.1f, 2f), mWall, 120f);
            far += FarField(root, "BridgesToNowhere", "VM_BridgeFragment", 8, 380f, 1400f, () => Rf(160f, 470f), () => new Vector3(R(0.8f, 1.6f), 1f, R(0.9f, 1.3f)), mDark, 90f);
            far += FarField(root, "GatesToNowhere", "VM_Portal", 4, 700f, 1900f, () => Rf(-60f, 40f), () => Vector3.one * R(1.2f, 2f), mCit, 120f, faceRoute: true);
            far += FarField(root, "Steles", "VM_SteleCluster", 7, 550f, 1800f, () => Rf(-100f, 60f), () => Vector3.one * R(0.9f, 1.8f), mDark, 110f);
            int shafts = LightShafts(root);
            AirMotes(root);
            return $"[art] structures: {far} far-field megastructures, {shafts} light shafts, air motes ({rejected} placements rejected by the safety checks)";
        }

        // ---------------------------------------------------------------- helpers
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static float Rf(float a, float b) => R(a, b);
        static Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{n}.mat");

        static readonly Vector3 RouteCentre = new Vector3(-170f, 220f, 640f);
        static readonly Bounds RouteBox = new Bounds(new Vector3(-170f, 220f, 660f), new Vector3(560f, 300f, 1420f));

        static void ImportKit()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { KitDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                bool dirty = imp.materialImportMode != ModelImporterMaterialImportMode.None || !imp.bakeAxisConversion || imp.addCollider
                             || imp.importAnimation || imp.isReadable;
                if (!dirty) continue;
                imp.globalScale = 1f; imp.useFileScale = true; imp.bakeAxisConversion = true;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.addCollider = false; imp.importAnimation = false; imp.isReadable = false;
                imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
                imp.meshCompression = ModelImporterMeshCompression.Off;
                imp.SaveAndReimport();
            }
        }

        static Mesh KitMesh(string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{KitDir}/{name}.fbx"))
                if (o is Mesh m) return m;
            return null;
        }

        static GameObject Piece(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = shadows;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static bool BlocksSight(Bounds b)
        {
            foreach (var (a, g) in sights)
            {
                var d = g - a;
                if (b.IntersectRay(new Ray(a, d.normalized), out float t) && t < d.magnitude) return true;
            }
            return false;
        }

        static bool NearSolid(Bounds b, float margin, Bounds? except = null)
        {
            var e = b; e.Expand(margin * 2f);
            foreach (var s in solids)
            {
                if (except.HasValue && s.center == except.Value.center && s.size == except.Value.size) continue;
                if (e.Intersects(s)) return true;
            }
            return false;
        }

        /// Places `count` copies of a kit piece on a ring around the route, `minR`..`maxR` from its centre.
        static int FarField(Transform root, string group, string meshName, int count, float minR, float maxR, System.Func<float> y,
                            System.Func<Vector3> scale, Material mat, float margin, bool inverted = false, bool faceRoute = false)
        {
            var mesh = KitMesh(meshName);
            if (mesh == null || mat == null) return 0;
            var g = new GameObject(group).transform;
            g.SetParent(root, false);
            int made = 0;
            for (int attempt = 0; attempt < count * 12 && made < count; attempt++)
            {
                float ang = R(0f, Mathf.PI * 2f), rad = R(minR, maxR);
                var pos = new Vector3(RouteCentre.x + Mathf.Cos(ang) * rad, y(), RouteCentre.z + Mathf.Sin(ang) * rad);
                // Keep the ring outside the route's own box by at least minR * 0.6 (no structure looms over a jump).
                var flatPos = new Vector3(pos.x, RouteBox.center.y, pos.z);
                if (RouteBox.SqrDistance(flatPos) < (minR * 0.6f) * (minR * 0.6f)) { rejected++; continue; }
                float yaw = faceRoute ? Quaternion.LookRotation(new Vector3(RouteCentre.x - pos.x, 0, RouteCentre.z - pos.z)).eulerAngles.y : R(0f, 360f);
                var rot = Quaternion.Euler(inverted ? 180f : 0f, yaw, 0f);
                var go = Piece(g, $"{meshName}_{made:00}", mesh, mat, pos, rot, scale(), false);
                var b = go.GetComponent<Renderer>().bounds;
                bool clash = NearSolid(b, margin) || BlocksSight(b);
                if (!clash)
                {
                    var shrunk = b; shrunk.Expand(-Mathf.Min(b.size.x, b.size.z) * 0.2f);
                    foreach (var p in placed) if (shrunk.Intersects(p)) { clash = true; break; }
                }
                if (clash) { Object.DestroyImmediate(go); rejected++; continue; }
                placed.Add(b);
                made++;
            }
            return made;
        }

        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        static Mesh SaveMesh(string key, System.Func<Mesh> make)
        {
            if (meshCache.TryGetValue(key, out var m) && m != null) return m;
            string path = $"{GenDir}/{key}.asset";
            m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null)
            {
                m = make();
                m.name = key;
                AssetDatabase.CreateAsset(m, path);
            }
            meshCache[key] = m;
            return m;
        }

        // ---------------------------------------------------------------- light shafts
        static int LightShafts(Transform root)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaftShaderPath);
            if (shader == null) return 0;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_LightShaft.mat");
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, $"{MatDir}/V_LightShaft.mat"); }
            mat.shader = shader; mat.enableInstancing = true;
            SetC(mat, "_Color", new Color(0.78f, 0.84f, 0.95f)); SetF(mat, "_Intensity", 0.34f); SetF(mat, "_EdgePower", 1.6f); SetF(mat, "_NearFade", 80f);
            EditorUtility.SetDirty(mat);
            var tube = SaveMesh("ShaftTube", () => ShaftMesh(16));
            var g = new GameObject("LightShafts").transform;
            g.SetParent(root, false);
            // Where breaks in the overcast let light down: over the great spaces of the route (high above the
            // walking surface, so you look up into them) and onto distant structures. Columns lean with the wind.
            var spots = new List<(Vector3 top, float radius, float length)>
            {
                (new Vector3(0f, 560f, 120f), 30f, 330f),       // over the threshold causeway
                (new Vector3(0f, 560f, 520f), 38f, 360f),       // the plinth
                (new Vector3(-40f, 560f, 880f), 34f, 420f),     // transfer island
                (new Vector3(20f, 560f, 1220f), 44f, 470f),     // the sanctum
                (new Vector3(-300f, 560f, 820f), 30f, 420f),    // last landing
                (new Vector3(-424f, 560f, 1005f), 26f, 260f),   // onto the citadel gate
            };
            foreach (var p in placed) // and a few onto the new far structures
                if (rng.NextDouble() < 0.12 && spots.Count < 16) spots.Add((new Vector3(p.center.x, 560f, p.center.z), Mathf.Clamp(p.size.x * 0.4f, 25f, 70f), R(450f, 700f)));
            int n = 0;
            foreach (var (top, radius, length) in spots)
            {
                var go = new GameObject($"Shaft_{n:00}");
                go.transform.SetParent(g, false);
                go.transform.position = top;
                go.transform.rotation = Quaternion.Euler(R(-9f, 9f), 0f, R(5f, 12f)); // lean
                go.transform.localScale = new Vector3(radius, length, radius);
                go.AddComponent<MeshFilter>().sharedMesh = tube;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                n++;
            }
            return n;
        }

        /// Open tube hanging down from y=0 to y=-1, radius 1 at the top widening to 1.6 at the bottom.
        static Mesh ShaftMesh(int sides)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var nrm = new List<Vector3>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(dir * 1f); v.Add(dir * 1.6f + Vector3.down);
                nrm.Add(dir); nrm.Add(dir);
                uv.Add(new Vector2(i / (float)sides, 1f)); uv.Add(new Vector2(i / (float)sides, 0f));
            }
            for (int i = 0; i < sides; i++) { int k = i * 2; t.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.bounds = new Bounds(new Vector3(0, -0.5f, 0), new Vector3(3.4f, 1.2f, 3.4f));
            return m;
        }

        // ---------------------------------------------------------------- air motes
        static void AirMotes(Transform root)
        {
            var go = new GameObject("AirMotes");
            go.transform.SetParent(root, false);
            go.AddComponent<Vanth.Environment.FollowActiveCamera>();
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = new Color(0.86f, 0.9f, 0.97f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = -0.002f;
            var em = ps.emission; em.rateOverTime = 30f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 18f, 44f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.12f; noise.scrollSpeed = 0.05f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.maxParticleSize = 0.02f;
            var src = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_SpeedDust.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/V_AirMote.mat");
            if (mat == null && src != null) { mat = new Material(src); AssetDatabase.CreateAsset(mat, $"{MatDir}/V_AirMote.mat"); }
            if (mat != null) { SetC(mat, "_BaseColor", new Color(0.9f, 0.93f, 1f, 0.5f)); EditorUtility.SetDirty(mat); r.sharedMaterial = mat; }
        }
    }
}
