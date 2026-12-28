using System.Collections;
using System.Collections.Generic;
using Parkour.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vanth.Checkpoints;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.District
{
    /// <summary>
    /// The ride from Room 380 up to the district. It listens to ServiceLift.Dispatched, which is raised when the doors have closed on the
    /// player. While the car climbs, the district loads beside the station. When the car's lamps dip for the second time the player, who has
    /// not moved, is standing in the district's car, which has the same place and the same light; then the station is unloaded. There is no
    /// loading screen, no black and no teleport. Neither the station nor the chase knows about this script.
    /// </summary>
    public class DistrictRide : MonoBehaviour
    {
        /// <summary>Tests of the station switch this on: the lift then behaves as if there were nothing above it.</summary>
        public static bool Disabled;
        public static bool Riding { get; private set; }
        /// <summary>The ride began in the station's own scene, played alone: nothing may be saved.</summary>
        public static bool FromPreview { get; private set; }
        /// <summary>Shortest time from the first jolt to the braking (seconds). It takes longer only if the loading does.</summary>
        public static float Climb = 19f;
        /// <summary>For tests and the log: what happened when.</summary>
        public static readonly List<string> Log = new List<string>();
        static DistrictRide runner;

        ServiceLift from; AsyncOperation load; float began;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { Riding = false; FromPreview = false; runner = null; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; FindFiles(); }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && runner) { Destroy(runner.gameObject); runner = null; Riding = false; FromPreview = false; }     // back to the title in the middle of a ride
            if (Disabled || scene.name != StationRoot.SceneName || !Application.CanStreamedLevelBeLoaded(DistrictStage.SceneName)) return;
            var g = new GameObject("DistrictRide"); DontDestroyOnLoad(g); runner = g.AddComponent<DistrictRide>();
        }

        IEnumerator Start()
        {
            while (!from) { from = FindAnyObjectByType<ServiceLift>(); if (!from) yield return null; }
            from.Dispatched += Go;
        }
        // A finished game reads a scene beside the picture. The Editor reads all of its files in one picture, which is a stall of a second in the
        // middle of the ride. So in the Editor the files are read before the scene, a few in each picture.
#if UNITY_EDITOR
        static string[] files; readonly List<Object[]> held = new List<Object[]>();
        static void FindFiles()
        {
            var skip = new HashSet<string> { ".cs", ".unity", ".shader", ".hlsl", ".asmdef" }; var l = new List<string>();
            foreach (var scene in UnityEditor.EditorBuildSettings.scenes) if (scene.path.EndsWith("/" + DistrictStage.SceneName + ".unity"))
                    foreach (var f in UnityEditor.AssetDatabase.GetDependencies(scene.path, true)) if (!skip.Contains(System.IO.Path.GetExtension(f))) l.Add(f);
            files = l.ToArray();
        }
        IEnumerator ReadFiles(LoopSound motor, float loud)
        {
            var w = new System.Diagnostics.Stopwatch(); w.Start(); foreach (var f in files) { if (Leaving) yield break; held.Add(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(f)); if (w.ElapsedMilliseconds > 7) { Run(motor, ref loud, 1f); yield return null; w.Restart(); } }
            Note(files.Length + " files are read");
        }
#else
        static void FindFiles() { }
        IEnumerator ReadFiles(LoopSound motor, float loud) { yield break; }
#endif
        void Go() { if (!Riding) StartCoroutine(Ride()); }
        static bool Leaving => GameFlow.Instance && GameFlow.Instance.Current == GameFlow.State.Leaving;
        void Note(string s) => Log.Add((Time.realtimeSinceStartup - began).ToString("F2") + " " + s);

        void Update()
        {
            // leaving to the title while the district waits to be switched on: a held scene would hold up every other one
            if (load != null && !load.allowSceneActivation && Leaving) load.allowSceneActivation = true;
        }

        IEnumerator Ride()
        {
            Riding = true; FromPreview = PostArtifactStage.Instance == null; began = Time.realtimeSinceStartup; Log.Clear(); Note("the car starts"); float t0 = Time.time;
            if (from.panel) from.panel.enabled = false; if (from.call) from.call.enabled = false;
            var station = from.gameObject.scene; var lamps = new Lamps(from.lamps, from.lampFaces); var motor = from.motor; from.motor = null; float loud = motor ? motor.volume : 0f;
            var player = FindAnyObjectByType<PlayerMovement>(); var feel = RideFeel.On(player ? player.GetComponent<PlayerCameraController>() : null); if (feel) StartCoroutine(SetOff(feel));
            var before = Application.backgroundLoadingPriority; Application.backgroundLoadingPriority = ThreadPriority.Low;
            yield return ReadFiles(motor, loud); loud = motor ? motor.volume : loud;
            if (Leaving) { Application.backgroundLoadingPriority = before; yield break; }     // to the title: the district is not needed any more
            load = SceneManager.LoadSceneAsync(DistrictStage.SceneName, LoadSceneMode.Additive); load.allowSceneActivation = false;
            while (load.progress < 0.9f || Time.time - t0 < 3.2f) { Run(motor, ref loud, 1f); yield return null; }
            Note("the district is read");
            yield return Dip(lamps, 0.12f, 0.35f); load.allowSceneActivation = true; while (!load.isDone) { Run(motor, ref loud, 1f); yield return null; }
            var there = DistrictStage.Instance; Note("the district stands beside the station"); there.lift.motor.volume = 0f; there.lift.motor.pitch = 1f; yield return Dip(lamps, 0.3f, 1f);

            // two motors, one sound: the upper one comes in while the lower one goes
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2f) { if (motor) motor.volume = loud * Mathf.Sqrt(1f - t); there.lift.motor.volume = 0.55f * Mathf.Sqrt(t); yield return null; }
            while (Time.time - t0 < 7.5f) yield return null;
            yield return Dip(lamps, 0.10f, 0.04f); lamps.Set(0f); Hand(there, player, station); var upper = new Lamps(there.lift.lamps, there.lift.lampFaces); upper.Set(0f); there.lift.effort = 1f; Note("the player stands in the district's car");
            yield return null; yield return null; yield return Dip(upper, 0.35f, 1f);

            // the station and the chase go. Nothing of theirs is in sight any more
            var gone = new List<Scene>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s != there.gameObject.scene) gone.Add(s); }
            foreach (var s in gone) { var o = SceneManager.UnloadSceneAsync(s); while (o != null && !o.isDone) yield return null; there.lift.Light(); Note(s.name + " is unloaded"); yield return null; }
            yield return Resources.UnloadUnusedAssets(); there.lift.Light(); Application.backgroundLoadingPriority = before; Note("their memory is free");
            while (Time.time - t0 < Climb) yield return null;
            Note("braking"); yield return there.lift.Arrive(3f); Note("the doors are open"); Riding = false; load = null; Destroy(gameObject, 0.1f); runner = null;
        }

        static void Run(LoopSound motor, ref float loud, float dt) { if (!motor) return; loud = Mathf.MoveTowards(loud, 0.55f, Time.deltaTime * dt); motor.volume = loud; motor.pitch = Mathf.MoveTowards(motor.pitch, 1f, Time.deltaTime * 0.4f); }

        IEnumerator SetOff(RideFeel feel)
        {
            feel.Knock(-0.02f); for (float t = 0f; t < 1f && feel; t += Time.deltaTime / 2.4f) { feel.lift = -0.03f * Mathf.Sin(t * Mathf.PI); feel.speed = t; feel.shake = Mathf.Lerp(1.6f, 1f, t); yield return null; }
            if (feel) { feel.lift = 0f; feel.speed = 1f; feel.shake = 1f; }
        }

        /// <summary>The voltage sags or comes back: an old line under load.</summary>
        IEnumerator Dip(Lamps l, float seconds, float to) { float a = l.Level; for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { l.Set(Mathf.Lerp(a, to, t)); yield return null; } l.Set(to); }

        void Hand(DistrictStage there, PlayerMovement player, Scene station)
        {
            var manager = FindAnyObjectByType<CheckpointManager>(); var flow = GameFlow.Instance; var home = there.gameObject.scene;
            // the chase and the station's preview script are over
            var chase = PostArtifactStage.Instance; if (chase) { if (chase.Chaser) Destroy(chase.Chaser.gameObject); foreach (var l in FindObjectsByType<ChaseLights>()) Destroy(l); Destroy(chase); }
            foreach (var p in FindObjectsByType<StationPreview>()) Destroy(p);
            void Move(Component c) { if (!c) return; var t = c.transform; while (t.parent && t.GetComponentInParent<PlayerMovement>() == null) { if (t.parent.name == "Preview") break; t = t.parent; } if (c is PlayerMovement) t = c.transform; t.SetParent(null, true); if (t.gameObject.scene != home) SceneManager.MoveGameObjectToScene(t.gameObject, home); }
            Move(player); Move(manager); Move(flow); if (manager && manager.fader) Move(manager.fader);
            foreach (var c in FindObjectsByType<Camera>()) if (c.name == "MenuCamera") Move(c);
            SceneManager.SetActiveScene(home);
            for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s == home) continue; foreach (var g in s.GetRootGameObjects()) g.SetActive(false); }
            there.Receive(player, manager); Physics.SyncTransforms();
        }

        /// <summary>The lamps of a car and their glass, dimmed together.</summary>
        class Lamps
        {
            static readonly int Emission = Shader.PropertyToID("_EmissionColor");
            readonly Light[] lights; readonly Renderer[] faces; readonly float[] power; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            public float Level { get; private set; } = 1f;
            public Lamps(Light[] l, Renderer[] f) { lights = l; faces = f; power = new float[l.Length]; for (int i = 0; i < l.Length; i++) power[i] = l[i].intensity; }
            public void Set(float k)
            {
                Level = k; for (int i = 0; i < lights.Length; i++) if (lights[i]) lights[i].intensity = power[i] * k;
                foreach (var r in faces) { if (!r) continue; var ms = r.sharedMaterials; for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].IsKeywordEnabled("_EMISSION")) { r.GetPropertyBlock(block, s); block.SetColor(Emission, ms[s].GetColor(Emission) * k); r.SetPropertyBlock(block, s); } }
            }
        }
    }
}
