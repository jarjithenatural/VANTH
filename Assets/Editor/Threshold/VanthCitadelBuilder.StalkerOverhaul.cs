using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Parkour.Player;
using Vanth.Threshold;
using Object = UnityEngine.Object;

namespace Vanth.EditorTools
{
    /// <summary>
    /// The stalker overhaul, put into the Threshold scene as it stands (no rebuild of the maze): steel lockers and gutted
    /// machine housings to shut yourself into, plastic sheeting hung across some alcove mouths, loose things to pick up
    /// and throw, the throwing hand on the player's camera, the creature's voice and foley banks, the lights that
    /// stutter near it and its debug view. Everything it makes lives under Threshold/StalkerOverhaul and is made again
    /// on each run (idempotent); nothing that was there before is removed or moved. Places are found against the real
    /// walls with physics checks (flush to a wall, clear of every collider, a clear space in front, the floor flat),
    /// off the routes through each cell and away from the existing hiding places, slabs and each other.
    /// </summary>
    public static partial class VanthCitadelBuilder
    {
        const string OverhaulGroup = "StalkerOverhaul";
        const string StalkerAudio = "Assets/Audio/Stalker";

        [MenuItem("VANTH/Threshold/Install Stalker Overhaul (hiding props, sheets, throwables, voice)")]
        static void InstallStalkerOverhaulMenu() => Debug.Log(InstallStalkerOverhaul(true));

        [MenuItem("VANTH/Threshold/Remove Stalker Overhaul props")]
        static void RemoveStalkerOverhaulMenu()
        {
            var g = GameObject.Find("Threshold/" + OverhaulGroup);
            if (g) { Undo.DestroyObjectImmediate(g); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); Debug.Log("[overhaul] removed"); }
        }

        [MenuItem("VANTH/Threshold/Tune Stalker (short sight, body postures, surfaces)")]
        static void TuneStalkerMenu() => Debug.Log(TuneStalker(true));

        /// <summary>
        /// The values of the second overhaul on the scene's stalker (the scene keeps its own copies of every field, so
        /// new defaults in code do not reach it): short, wide, quick sight; a stride its legs can follow.
        /// </summary>
        public static string TuneStalker(bool save)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Citadel_Stage_02.unity")) return "open Citadel_Stage_02 first";
            if (EditorApplication.isPlaying) return "stop play mode first";
            var st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include);
            if (!st) return "no stalker";
            Undo.RecordObject(st, "Tune stalker");
            st.sightRange = 12f; st.sightHalfAngle = 60f; st.nearSense = 4.5f; st.spotTime = 0.45f;
            st.closeSight = 7f; st.closeHalfAngle = 105f;
            if (st.body)
            {
                Undo.RecordObject(st.body, "Tune stalker body");
                st.body.strideMax = 4.6f;
                st.body.allowSurfaces = true; st.body.poseGuardSpeed = 1600f; st.body.headMaxSpeed = 820f;
                EditorUtility.SetDirty(st.body);
            }
            EditorUtility.SetDirty(st);
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            return $"tuned: sight {st.sightRange} m / {st.sightHalfAngle} deg (close {st.closeSight} m / {st.closeHalfAngle} deg), near {st.nearSense} m, spot {st.spotTime} s, stride max {(st.body ? st.body.strideMax : 0f)}";
        }

        public static string InstallStalkerOverhaul(bool save, int lockers = 9, int machines = 5, int sheets = 6, int throwables = 18)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Citadel_Stage_02.unity")) return "open Citadel_Stage_02 first";
            if (EditorApplication.isPlaying) return "stop play mode first";
            var graph = Object.FindAnyObjectByType<MazeGraph>();
            var st = Object.FindAnyObjectByType<Stalker>(FindObjectsInactive.Include);
            var root = GameObject.Find("Threshold");
            if (!graph || !st || !root) return "Threshold scene pieces missing (graph/stalker/root)";
            var sb = new StringBuilder();

            var old = root.transform.Find(OverhaulGroup);
            if (old) Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();
            var group = new GameObject(OverhaulGroup).transform; group.SetParent(root.transform, false);

            var mPaint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Teal_Paint.mat");
            var mIron = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Iron_Plate.mat");
            var mHousing = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Housing.mat");
            var mSteel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Stainless.mat");
            var mConcrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/Threshold/Materials/Thr_Concrete_Weathered.mat");
            var mSheet = SheetMaterial();

            // ---------------------------------------------------------------- where things may not go
            var spots = Object.FindObjectsByType<HidingSpot>(FindObjectsInactive.Include);
            var slabs = Object.FindObjectsByType<LooseSlab>(FindObjectsInactive.Include);
            var keep = new List<Vector3>();   // placed props
            bool FarFromAll(Vector3 p)
            {
                foreach (var s in spots) if (s && s.mouth && Flat(s.mouth.position - p).magnitude < 4.5f) return false;
                foreach (var s in slabs) if (s && Flat(s.transform.position - p).magnitude < 7f) return false;
                foreach (var k in keep) if (Flat(k - p).magnitude < 22f) return false;
                if (Flat(st.transform.position - p).magnitude < 10f) return false;
                return true;
            }

            // ---------------------------------------------------------------- the hiding props
            var order = new List<int>();
            for (int i = 0; i < graph.Count; i++) order.Add(i);
            order.Sort((a, b) => ((a * 37 + 11) % 101).CompareTo((b * 37 + 11) % 101));   // a fixed shuffle, spread over the maze
            int madeL = 0, madeM = 0, propIndex = 0;
            var props = new List<HideProp>();
            foreach (int i in order)
            {
                if (madeL >= lockers && madeM >= machines) break;
                if (graph.Z(i) == 0) continue;   // not in the first row, at the entrance
                bool wantMachine = madeM < machines && (madeL >= lockers || propIndex % 3 == 2);
                var size = wantMachine ? new Vector3(2.3f, 1.25f, 1.4f) : new Vector3(0.95f, 2.05f, 0.72f);
                if (!FindWallPlace(graph, i, size, wantMachine ? 1.6f : 1.4f, FarFromAll, out var at, out var face)) continue;
                var hp = wantMachine ? MakeMachine(group, at, face, mHousing, mIron, mSteel, propIndex) : MakeLocker(group, at, face, mPaint, mSteel, propIndex);
                props.Add(hp); keep.Add(at); propIndex++;
                if (wantMachine) madeM++; else madeL++;
                Physics.SyncTransforms();
            }
            sb.AppendLine($"hiding props: {madeL} lockers, {madeM} machines");
            foreach (var p in props) sb.AppendLine($"  {p.name} at {P(p.transform.position)} facing {P(p.transform.forward)}");

            // ---------------------------------------------------------------- sheeting across alcove mouths
            int madeS = 0;
            var alcoves = new List<HidingSpot>();
            foreach (var s in spots) if (s && s.name.StartsWith("Alcove_")) alcoves.Add(s);
            alcoves.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            int shallowWanted = 2;
            for (int k = 0; k < alcoves.Count && madeS < sheets; k++)
            {
                var s = alcoves[(k * 5 + 3) % alcoves.Count];
                bool shallow = s.name.EndsWith("_shallow");
                if (shallow && shallowWanted <= 0) continue;
                if (s.transform.Find("Sheets") || group.Find("Sheets_" + s.name)) continue;
                if (s.GetComponentInChildren<HangingStrips>()) continue;
                MakeSheets(group, s, mSheet, mSteel);
                if (shallow) shallowWanted--;
                madeS++;
                sb.AppendLine($"  sheets across {s.name}");
            }
            sb.AppendLine($"sheeting: {madeS} alcove mouths");

            // ---------------------------------------------------------------- loose things to throw
            int madeT = 0;
            var tKeep = new List<Vector3>();
            // one near each prop (to throw from inside cover), then spread
            var tryAt = new List<Vector3>();
            foreach (var p in props) tryAt.Add(p.transform.position + p.transform.forward * 1.6f + p.transform.right * 1.3f);
            for (int n = 0; n < graph.Count; n++) { int i = (n * 53 + 7) % graph.Count; var c = graph.Centre(i); tryAt.Add(c + new Vector3(((i * 13) % 7 - 3) * 1.1f, 0f, ((i * 29) % 7 - 3) * 1.1f)); }
            foreach (var at0 in tryAt)
            {
                if (madeT >= throwables) break;
                var at = at0;
                bool ok = true; foreach (var q in tKeep) if (Flat(q - at).magnitude < 14f) { ok = false; break; }
                if (!ok) continue;
                if (!Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 2f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.95f || Mathf.Abs(hit.point.y) > 0.25f) continue;
                at = hit.point;
                if (Physics.CheckBox(at + Vector3.up * 0.3f, new Vector3(0.3f, 0.25f, 0.3f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                MakeThrowable(group, at, madeT, mSteel, mIron, mConcrete);
                tKeep.Add(at); madeT++;
            }
            sb.AppendLine($"throwables: {madeT}");

            // ---------------------------------------------------------------- the throwing hand
            var pm = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
            var cc = pm ? pm.GetComponent<PlayerCameraController>() : null;
            var cam = cc && cc.playerCamera ? cc.playerCamera : pm ? pm.GetComponentInChildren<Camera>(true) : null;
            if (cam)
            {
                if (!cam.GetComponent<ThrowHand>()) Undo.AddComponent<ThrowHand>(cam.gameObject);
                sb.AppendLine("throw hand on " + cam.name);
            }
            else sb.AppendLine("WARNING: no player camera for the throwing hand");

            // ---------------------------------------------------------------- voice, foley, presence, debug
            sb.AppendLine(WireStalkerAudio(st));
            var pres = st.GetComponent<StalkerPresence>() ?? Undo.AddComponent<StalkerPresence>(st.gameObject);
            pres.stalker = st;
            var dbg = st.GetComponent<StalkerDebug>() ?? Undo.AddComponent<StalkerDebug>(st.gameObject);
            dbg.stalker = st;
            EditorUtility.SetDirty(st.gameObject);

            sb.AppendLine(TuneStalker(false));
            EditorSceneManager.MarkSceneDirty(scene);
            if (save) EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";

        /// <summary>
        /// A place flush against a closed wall of this cell, off the middle (the routes cross the middle), with the
        /// object's volume and a clear space in front free of every collider and the floor flat under it.
        /// `face` is the way the object faces (out from the wall).
        /// </summary>
        static bool FindWallPlace(MazeGraph graph, int cell, Vector3 size, float frontClear, System.Func<Vector3, bool> allowed, out Vector3 at, out Vector3 face)
        {
            at = default; face = default;
            Vector3 c = graph.Centre(cell) + Vector3.up * 1.0f;
            Vector3[] dirs = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            float[] offs = { 3.6f, -3.6f, 2.6f, -2.6f };
            for (int d = 0; d < 4; d++)
            {
                var dir = dirs[(d + cell) % 4];
                if (!Physics.Raycast(c, dir, out var wall, graph.cell * 0.62f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (wall.distance < graph.cell * 0.36f || Vector3.Dot(wall.normal, -dir) < 0.95f) continue;   // something in the way, not the wall
                var along = Vector3.Cross(Vector3.up, dir);
                foreach (float o in offs)
                {
                    var probe = c + along * o;
                    if (!Physics.Raycast(probe, dir, out var w0, graph.cell * 0.62f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(w0.distance - wall.distance) > 0.05f || Vector3.Dot(w0.normal, -dir) < 0.95f) continue;
                    // flush across the whole width
                    bool flush = true;
                    foreach (float s in new[] { -0.5f, 0.5f })
                    {
                        if (!Physics.Raycast(probe + along * size.x * s, dir, out var ws, graph.cell * 0.62f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(ws.distance - w0.distance) > 0.05f) { flush = false; break; }
                    }
                    if (!flush) continue;
                    var f = -dir;
                    var p = new Vector3(w0.point.x, 0f, w0.point.z) + f * (size.z * 0.5f + 0.03f);
                    if (!Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, out var fl, 1.5f, ~0, QueryTriggerInteraction.Ignore) || fl.normal.y < 0.98f || Mathf.Abs(fl.point.y) > 0.05f) continue;
                    p.y = fl.point.y;
                    var rot = Quaternion.LookRotation(f);
                    if (Physics.CheckBox(p + Vector3.up * (size.y * 0.5f + 0.04f), new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f), rot, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var front = p + f * (size.z * 0.5f + frontClear * 0.5f + 0.05f) + Vector3.up * 1.05f;
                    if (Physics.CheckBox(front, new Vector3(Mathf.Max(size.x, 1.2f) * 0.5f, 1.0f, frontClear * 0.5f), rot, ~0, QueryTriggerInteraction.Ignore)) continue;
                    // not where you'd run through an opening: the wall must stay closed a little either side
                    if (!allowed(p)) continue;
                    at = p; face = f;
                    return true;
                }
            }
            return false;
        }

        static GameObject Part(Transform parent, string name, Vector3 size, Vector3 bottomCentre, Material mat, bool collider, bool moving = false)
            => B(parent, name, size, bottomCentre, mat, collider, Mathf.Min(0.008f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.3f), default, moving);

        static Transform Pose(Transform parent, string name, Vector3 local, Vector3 euler)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; t.localRotation = Quaternion.Euler(euler); return t;
        }

        /// <summary>A tall steel locker, teal paint worn to iron, a door of slats at eye height you can see out through.</summary>
        static HideProp MakeLocker(Transform g, Vector3 at, Vector3 face, Material paint, Material steel, int index)
        {
            const float W = 0.95f, D = 0.72f, H = 2.05f, t = 0.03f;
            var root = new GameObject($"Locker_{index:00}"); root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(face));
            var r = root.transform;
            // no two faces share a plane (they would flicker): the back and sides stop under the top, the sides start in front of the back, the floor sits between them
            Part(r, "Back", new Vector3(W, H - t, t), new Vector3(0f, 0f, -D * 0.5f + t * 0.5f), paint, true);
            Part(r, "SideL", new Vector3(t, H - t, D - t), new Vector3(-W * 0.5f + t * 0.5f, 0f, t * 0.5f), paint, true);
            Part(r, "SideR", new Vector3(t, H - t, D - t), new Vector3(W * 0.5f - t * 0.5f, 0f, t * 0.5f), paint, true);
            Part(r, "Top", new Vector3(W, t, D), new Vector3(0f, H - t, 0f), paint, true);
            Part(r, "Floor", new Vector3(W - 2 * t, 0.06f, D - t), new Vector3(0f, 0.002f, t * 0.5f), paint, true);
            Part(r, "Shelf", new Vector3(W - 2 * t, 0.02f, D * 0.5f), new Vector3(0f, 1.86f, -D * 0.25f), paint, false);
            // a tilt: it has stood here a long time
            root.transform.rotation *= Quaternion.Euler(0f, ((index * 37) % 9 - 4) * 0.6f, 0f);

            // the door: hinge on the left, swings out; solid below, slats at eye height, a vent low down
            float dw = W - 2 * t - 0.01f, dh = H - 0.12f, dt = 0.022f;
            var hinge = Pose(r, "DoorHinge", new Vector3(-W * 0.5f + t, 0.07f, D * 0.5f - dt * 0.5f), Vector3.zero);
            var leaf = new GameObject("Leaf").transform; leaf.SetParent(hinge, false);
            float cx = dw * 0.5f;
            Part(leaf, "StileL", new Vector3(0.07f, dh, dt), new Vector3(0.035f, 0f, 0f), paint, false, true);
            Part(leaf, "StileR", new Vector3(0.07f, dh, dt), new Vector3(dw - 0.035f, 0f, 0f), paint, false, true);
            float slatLo = 1.32f, slatHi = 1.82f;
            Part(leaf, "Lower", new Vector3(dw - 0.14f, slatLo, dt), new Vector3(cx, 0f, 0f), paint, false, true);
            Part(leaf, "Upper", new Vector3(dw - 0.14f, dh - slatHi, dt), new Vector3(cx, slatHi, 0f), paint, false, true);
            for (float y = slatLo + 0.03f; y < slatHi - 0.03f; y += 0.075f)
                Part(leaf, "Slat", new Vector3(dw - 0.14f, 0.032f, dt * 0.6f), new Vector3(cx, y, 0.004f), paint, false, true).transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);
            Part(leaf, "Handle", new Vector3(0.025f, 0.16f, 0.03f), new Vector3(dw - 0.08f, 1.02f, dt * 0.5f + 0.015f), steel, false, true);
            // one collider for the whole leaf (the player and the stalker's hands stop at it)
            var bc = leaf.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(dw, dh, dt); bc.center = new Vector3(cx, dh * 0.5f, 0f);

            var hp = root.AddComponent<HideProp>();
            hp.kind = HideProp.Kind.Locker;
            hp.door = hinge; hp.doorAxis = Vector3.down; hp.doorOpenAngle = 105f;
            hp.seat = Pose(r, "Seat", new Vector3(0f, 0.06f, -0.04f), Vector3.zero);
            hp.eye = Pose(r, "Eye", new Vector3(0f, 1.6f, D * 0.5f - 0.2f), new Vector3(4f, 0f, 0f));
            hp.approach = Pose(r, "Approach", new Vector3(0f, 1.6f, D * 0.5f + 0.75f), new Vector3(8f, 180f, 0f));
            hp.turn = Pose(r, "Turn", new Vector3(0.02f, 1.6f, -0.02f), new Vector3(4f, 90f, 0f));
            hp.exitPoint = Pose(r, "Exit", new Vector3(0f, 0f, D * 0.5f + 0.75f), Vector3.zero);
            hp.inspect = Pose(r, "Inspect", new Vector3(0f, 0f, D * 0.5f + 1.05f), new Vector3(0f, 180f, 0f));
            hp.vent = Pose(r, "Vent", new Vector3(0f, 1.6f, D * 0.5f + 0.02f), Vector3.zero);
            hp.handle = Pose(r, "Handle", new Vector3(W * 0.5f - 0.1f, 1.08f, D * 0.5f + 0.04f), Vector3.zero);
            hp.focus = Pose(r, "Focus", new Vector3(0f, 1.25f, D * 0.5f + 0.05f), Vector3.zero);
            hp.reach = 2.4f;
            return hp;
        }

        /// <summary>The gutted housing of a machine: a long low steel box, a hatch hinged at the top with a grille.</summary>
        static HideProp MakeMachine(Transform g, Vector3 at, Vector3 face, Material housing, Material iron, Material steel, int index)
        {
            const float W = 2.3f, D = 1.4f, H = 1.25f, t = 0.04f, ow = 1.4f, oh = 1.0f, sill = 0.1f;
            var root = new GameObject($"Machine_{index:00}"); root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(at, Quaternion.LookRotation(face));
            var r = root.transform;
            // walls stand on the base and stop under the top; the front panels sit between the sides, 4 mm proud (no shared planes)
            float side = (W - ow) * 0.5f;
            float wallH = H - t * 1.5f - 0.06f, fz = D * 0.5f - t * 0.5f + 0.004f, inW = side - t - 0.002f, inX = W * 0.5f - t - 0.002f - inW * 0.5f;
            Part(r, "Back", new Vector3(W, wallH, t), new Vector3(0f, 0.06f, -D * 0.5f + t * 0.5f), housing, true);
            Part(r, "SideL", new Vector3(t, wallH, D - t), new Vector3(-W * 0.5f + t * 0.5f, 0.06f, t * 0.5f), housing, true);
            Part(r, "SideR", new Vector3(t, wallH, D - t), new Vector3(W * 0.5f - t * 0.5f, 0.06f, t * 0.5f), housing, true);
            Part(r, "Top", new Vector3(W, t * 1.5f, D), new Vector3(0f, H - t * 1.5f, 0f), housing, true);
            Part(r, "Base", new Vector3(W, 0.06f, D), Vector3.zero, iron, true);
            Part(r, "FrontL", new Vector3(inW, wallH, t), new Vector3(-inX, 0.06f, fz), housing, true);
            Part(r, "FrontR", new Vector3(inW, wallH, t), new Vector3(inX, 0.06f, fz), housing, true);
            Part(r, "Lintel", new Vector3(ow, H - t * 1.5f - sill - oh, t), new Vector3(0f, sill + oh, fz), housing, true);
            Part(r, "Sill", new Vector3(ow, sill - 0.06f, t), new Vector3(0f, 0.06f, fz), housing, true);
            // what is left of the works: a gutted motor block at one end, conduit over the top
            Part(r, "MotorStub", new Vector3(0.36f, 0.42f, 0.6f), new Vector3(W * 0.5f - 0.28f, 0.06f, -D * 0.5f + 0.38f), iron, false);
            Part(r, "Conduit", new Vector3(W + 0.2f, 0.08f, 0.08f), new Vector3(0f, H, -D * 0.5f + 0.2f), steel, false);
            Part(r, "JunctionBox", new Vector3(0.3f, 0.22f, 0.14f), new Vector3(-W * 0.5f + 0.35f, H, -D * 0.5f + 0.2f), iron, false);

            // the hatch: hinged at the top of the opening, swings up and out; a grille of slots at the height of a crouched eye
            float ht = 0.025f;
            var hinge = Pose(r, "HatchHinge", new Vector3(0f, sill + oh, D * 0.5f + ht * 0.5f + 0.002f), Vector3.zero);
            var leaf = new GameObject("Leaf").transform; leaf.SetParent(hinge, false);
            float gLo = 0.42f, gHi = 0.72f;   // measured down from the hinge
            Part(leaf, "Upper", new Vector3(ow, gLo, ht), new Vector3(0f, -gLo, 0f), housing, false, true);
            Part(leaf, "LowerPlate", new Vector3(ow, oh - gHi, ht), new Vector3(0f, -oh, 0f), housing, false, true);
            Part(leaf, "GrilleL", new Vector3(0.12f, gHi - gLo, ht), new Vector3(-ow * 0.5f + 0.06f, -gHi, 0f), housing, false, true);
            Part(leaf, "GrilleR", new Vector3(0.12f, gHi - gLo, ht), new Vector3(ow * 0.5f - 0.06f, -gHi, 0f), housing, false, true);
            for (float x = -ow * 0.5f + 0.16f; x < ow * 0.5f - 0.13f; x += 0.07f)
                Part(leaf, "Bar", new Vector3(0.028f, gHi - gLo, ht * 0.8f), new Vector3(x, -gHi, 0f), steel, false, true);
            Part(leaf, "Grip", new Vector3(0.3f, 0.03f, 0.04f), new Vector3(0f, -oh + 0.1f, ht * 0.5f + 0.02f), steel, false, true);
            var bc = leaf.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(ow, oh, ht); bc.center = new Vector3(0f, -oh * 0.5f, 0f);

            var hp = root.AddComponent<HideProp>();
            hp.kind = HideProp.Kind.Machine;
            hp.door = hinge; hp.doorAxis = Vector3.left; hp.doorOpenAngle = 100f;
            hp.seat = Pose(r, "Seat", new Vector3(0f, 0.06f, -0.1f), Vector3.zero);
            hp.eye = Pose(r, "Eye", new Vector3(0f, sill + oh - (gLo + gHi) * 0.5f, D * 0.5f - 0.22f), new Vector3(2f, 0f, 0f));
            hp.approach = Pose(r, "Approach", new Vector3(0f, 0.95f, D * 0.5f + 0.9f), new Vector3(28f, 180f, 0f));
            hp.turn = Pose(r, "Turn", new Vector3(0.25f, 0.62f, 0.05f), new Vector3(10f, 90f, 0f));
            hp.exitPoint = Pose(r, "Exit", new Vector3(0f, 0f, D * 0.5f + 1.15f), Vector3.zero);   // clear of the hatch as it swings down
            hp.inspect = Pose(r, "Inspect", new Vector3(0f, 0f, D * 0.5f + 1.1f), new Vector3(0f, 180f, 0f));
            hp.vent = Pose(r, "Vent", new Vector3(0f, hp.eye.localPosition.y, D * 0.5f + 0.03f), Vector3.zero);
            hp.handle = Pose(r, "Handle", new Vector3(0f, sill + 0.12f, D * 0.5f + 0.05f), Vector3.zero);
            hp.focus = Pose(r, "Focus", new Vector3(0f, 0.6f, D * 0.5f + 0.05f), Vector3.zero);
            hp.reach = 2.4f;
            hp.lookPitch = new Vector2(-18f, 14f);
            return hp;
        }

        /// <summary>Torn plastic sheeting in strips from a steel rail across an alcove's mouth.</summary>
        static void MakeSheets(Transform g, HidingSpot s, Material sheet, Material steel)
        {
            Vector3 outward = Flat(s.mouth.position - s.deep.position).normalized;
            Vector3 along = Vector3.Cross(Vector3.up, outward);
            // the alcove's opening: the edge of its inside volume toward the mouth
            var b = s.inside;
            float depth = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z))));
            float width = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z))));
            float top = b.max.y + 0.08f;   // under the roof
            Vector3 mouthPlane = Flat(b.center) + outward * (depth * 0.5f - 0.12f);
            // the roof bottom, measured (so the rail sits just under it)
            if (Physics.Raycast(mouthPlane + Vector3.up * 1.2f, Vector3.up, out var roof, 3f, ~0, QueryTriggerInteraction.Ignore)) top = roof.point.y - 0.02f;

            var root = new GameObject("Sheets_" + s.name); root.transform.SetParent(g, false);
            root.transform.SetPositionAndRotation(mouthPlane + Vector3.up * top, Quaternion.LookRotation(outward));
            var r = root.transform;
            Part(r, "Rail", new Vector3(width + 0.1f, 0.03f, 0.03f), new Vector3(0f, -0.035f, 0f), steel, false);
            int n = Mathf.Max(5, Mathf.RoundToInt(width / 0.2f));
            float sw = width / n * 1.12f, len = top - 0.12f;
            var strips = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / n;
                var pivot = Pose(r, $"Strip{i}", new Vector3(x, -0.04f, (i % 2) * 0.012f), Vector3.zero);
                float l = len - ((i * 7) % 5) * 0.09f - (i == n / 2 ? 0.5f : 0f);   // ragged hems, one torn short
                var go = B(pivot, "Sheet", new Vector3(sw, l, 0.004f), new Vector3(0f, -l, 0f), sheet, false, 0f, default, true, true);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                strips.Add(pivot);
            }
            var hs = root.AddComponent<HangingStrips>();
            hs.strips = strips.ToArray();
            hs.boxCentre = new Vector3(0f, -top * 0.5f, 0f);
            hs.boxSize = new Vector3(width, top, 0.3f);
        }

        /// <summary>Things lying about that you can pick up and throw: offcuts of pipe, a bolt plate, a lump of concrete.</summary>
        static void MakeThrowable(Transform g, Vector3 at, int index, Material steel, Material iron, Material concrete)
        {
            var go = new GameObject($"Throwable_{index:00}"); go.transform.SetParent(g, false);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (index * 67) % 360, 0f));
            int kind = index % 3;
            Vector3 size = kind == 0 ? new Vector3(0.07f, 0.07f, 0.42f) : kind == 1 ? new Vector3(0.22f, 0.025f, 0.16f) : new Vector3(0.17f, 0.12f, 0.14f);
            var mesh = B(go.transform, "Mesh", size, Vector3.zero, kind == 0 ? steel : kind == 1 ? iron : concrete, false, kind == 2 ? 0.03f : 0.008f, default, true);
            var bc = go.AddComponent<BoxCollider>(); bc.size = size; bc.center = new Vector3(0f, size.y * 0.5f, 0f);
            var rb = go.AddComponent<Rigidbody>(); rb.mass = kind == 2 ? 2.2f : 1.2f; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var t = go.AddComponent<Throwable>();
            t.reach = 2.2f;
            var f = new GameObject("Focus").transform; f.SetParent(go.transform, false); f.localPosition = new Vector3(0f, size.y * 0.5f, 0f); t.focus = f;
        }

        static Material SheetMaterial()
        {
            const string path = "Assets/Threshold/Materials/Thr_Plastic_Sheet.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Thr_Plastic_Sheet" };
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetColor("_BaseColor", new Color(0.74f, 0.77f, 0.78f, 0.72f));   // milky, grimy, you see shapes through it, not detail
            m.SetFloat("_Smoothness", 0.55f); m.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------------------------------------------------------------- audio
        static AudioClip[] Clips(string folder, string prefix)
        {
            var list = new List<AudioClip>();
            for (int i = 0; i < 12; i++)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{StalkerAudio}/{folder}/{prefix}_{i}.wav");
                if (c) list.Add(c); else break;
            }
            return list.ToArray();
        }

        static void ImportAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { StalkerAudio }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter ai)) continue;
                bool loop = path.Contains("Breath_Calm") || path.Contains("Breath_Hunt");
                var s = ai.defaultSampleSettings;
                s.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.7f; s.preloadAudioData = true;
                bool changed = ai.forceToMono != true || ai.defaultSampleSettings.loadType != s.loadType || ai.defaultSampleSettings.compressionFormat != s.compressionFormat;
                ai.forceToMono = true; ai.defaultSampleSettings = s;
                if (changed) ai.SaveAndReimport();
            }
        }

        static string WireStalkerAudio(Stalker st)
        {
            ImportAudio();
            var v = st.GetComponent<StalkerVoice>();
            if (!v) return "WARNING: no StalkerVoice";
            Undo.RecordObject(v, "Stalker voice");
            v.breathCalm = AssetDatabase.LoadAssetAtPath<AudioClip>($"{StalkerAudio}/Voice/STK_Breath_Calm.wav");
            v.breathHunting = AssetDatabase.LoadAssetAtPath<AudioClip>($"{StalkerAudio}/Voice/STK_Breath_Hunt.wav");
            v.breathClose = Clips("Voice", "STK_BreathClose"); v.callFar = Clips("Voice", "STK_CallFar"); v.throat = Clips("Voice", "STK_Throat");
            v.scream = Clips("Voice", "STK_Scream"); v.detect = Clips("Voice", "STK_Detect"); v.investigate = Clips("Voice", "STK_Investigate");
            v.pursuit = Clips("Voice", "STK_Pursuit"); v.lost = Clips("Voice", "STK_Lost"); v.foundHide = Clips("Voice", "STK_FoundHide");
            EditorUtility.SetDirty(v);
            var body = st.body ? st.body : st.GetComponent<StalkerBody>();
            if (body)
            {
                Undo.RecordObject(body, "Stalker foley");
                body.handPlantClips = Clips("Foley", "STK_HandPlant"); body.skidClips = Clips("Foley", "STK_Skid"); body.dragClips = Clips("Foley", "STK_Drag");
                EditorUtility.SetDirty(body);
            }
            int n = v.breathClose.Length + v.callFar.Length + v.throat.Length + v.scream.Length + v.detect.Length + v.investigate.Length + v.pursuit.Length + v.lost.Length + v.foundHide.Length;
            return $"voice: {n} clips + breath loops {(v.breathCalm ? "calm" : "-")}/{(v.breathHunting ? "hunt" : "-")}; foley {(body ? body.handPlantClips.Length + body.skidClips.Length + body.dragClips.Length : 0)}";
        }
    }
}
