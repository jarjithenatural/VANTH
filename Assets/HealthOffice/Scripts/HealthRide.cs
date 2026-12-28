using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.District;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>
    /// The lift of the Memory Station leaves for the city and stops by itself one floor higher, at the Office of Public Health. The building is read
    /// while the car moves; the car of both scenes stands at the same place, so the player only sees the lamps dip. Same way as the ride
    /// that once led to the district (DistrictRide); the station itself is not touched.
    /// </summary>
    public class HealthRide : MonoBehaviour
    {
        public static bool Disabled;
        public static bool Riding { get; private set; }
        public static bool FromPreview { get; private set; }
        /// <summary>Seconds from the start of the car until it brakes.</summary>
        public static float Climb = 13f;
        public static readonly List<string> Log = new List<string>();
        static HealthRide runner; ServiceLift from; AsyncOperation load; float began;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook() { Riding = false; FromPreview = false; runner = null; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; FindFiles(); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && runner) { Destroy(runner.gameObject); runner = null; Riding = false; FromPreview = false; }
            if (Disabled || scene.name != StationRoot.SceneName || !Application.CanStreamedLevelBeLoaded(HealthStage.SceneName)) return; var g = new GameObject("HealthRide"); DontDestroyOnLoad(g); runner = g.AddComponent<HealthRide>();
        }
        IEnumerator Start() { while (!from) { from = FindAnyObjectByType<ServiceLift>(); if (!from) yield return null; } from.Dispatched += Go; }

        // The Editor reads a scene's files in one picture. So there they are read before, a few in each picture.
#if UNITY_EDITOR
        static string[] files; readonly List<Object[]> held = new List<Object[]>();
        static void FindFiles()
        {
            var skip = new HashSet<string> { ".cs", ".unity", ".shader", ".hlsl", ".asmdef" }; var l = new List<string>();
            foreach (var scene in UnityEditor.EditorBuildSettings.scenes) if (scene.enabled && scene.path.EndsWith("/" + HealthStage.SceneName + ".unity")) foreach (var f in UnityEditor.AssetDatabase.GetDependencies(scene.path, true)) if (!skip.Contains(System.IO.Path.GetExtension(f))) l.Add(f);
            files = l.ToArray();
        }
        IEnumerator ReadFiles(LoopSound motor, float loud)
        {
            var w = new System.Diagnostics.Stopwatch(); w.Start(); foreach (var f in files) { if (Leaving) yield break; held.Add(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(f)); if (w.ElapsedMilliseconds > 7) { Run(motor, ref loud); yield return null; w.Restart(); } }
            Note(files.Length + " files are read");
        }
#else
        static void FindFiles() { }
        IEnumerator ReadFiles(LoopSound motor, float loud) { yield break; }
#endif
        void Go() { if (!Riding) StartCoroutine(Ride()); }
        static bool Leaving => GameFlow.Instance && GameFlow.Instance.Current == GameFlow.State.Leaving;
        void Note(string s) => Log.Add((Time.realtimeSinceStartup - began).ToString("F2") + " " + s);
        void Update() { if (load != null && !load.allowSceneActivation && Leaving) load.allowSceneActivation = true; }

        IEnumerator Ride()
        {
            Riding = true; FromPreview = PostArtifactStage.Instance == null; began = Time.realtimeSinceStartup; Log.Clear(); Note("the car starts"); float t0 = Time.time;
            if (from.panel) from.panel.enabled = false; if (from.call) from.call.enabled = false;
            var station = from.gameObject.scene; var lamps = new LampSet(from.lamps, from.lampFaces); var motor = from.motor; from.motor = null; float loud = motor ? motor.volume : 0f;
            var player = FindAnyObjectByType<PlayerMovement>(); var feel = RideFeel.On(player ? player.GetComponent<PlayerCameraController>() : null); if (feel) StartCoroutine(SetOff(feel));
            var before = Application.backgroundLoadingPriority; Application.backgroundLoadingPriority = ThreadPriority.Low;
            yield return ReadFiles(motor, loud); loud = motor ? motor.volume : loud; if (Leaving) { Application.backgroundLoadingPriority = before; yield break; }
            load = SceneManager.LoadSceneAsync(HealthStage.SceneName, LoadSceneMode.Additive); load.allowSceneActivation = false; while (load.progress < 0.9f || Time.time - t0 < 3.2f) { Run(motor, ref loud); yield return null; }
            Note("the building is read"); yield return lamps.Dip(0.12f, 0.35f); load.allowSceneActivation = true; while (!load.isDone) { Run(motor, ref loud); yield return null; }
            LightProbes.TetrahedralizeAsync(); var there = HealthStage.Instance; Note("the building stands beside the station"); there.lift.motor.volume = 0f; there.lift.motor.pitch = 1f; yield return lamps.Dip(0.3f, 1f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 2f) { if (motor) motor.volume = loud * Mathf.Sqrt(1f - t); there.lift.motor.volume = 0.55f * Mathf.Sqrt(t); yield return null; }      // two motors, one sound
            while (Time.time - t0 < 7.5f) yield return null;
            yield return lamps.Dip(0.10f, 0.04f); lamps.Set(0f); Hand(there, player); var upper = new LampSet(there.lift.lamps, there.lift.lampFaces); upper.Set(0f); there.lift.effort = 1f; Note("the player stands in the building's car");
            yield return null; yield return null; yield return upper.Dip(0.35f, 1f);
            var gone = new List<Scene>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s != there.gameObject.scene) gone.Add(s); }
            foreach (var s in gone) { var o = SceneManager.UnloadSceneAsync(s); while (o != null && !o.isDone) yield return null; there.CarLight(); Note(s.name + " is unloaded"); yield return null; }
            LightProbes.TetrahedralizeAsync(); yield return Resources.UnloadUnusedAssets(); there.CarLight(); Application.backgroundLoadingPriority = before; Note("their memory is free");
            while (Time.time - t0 < Climb) yield return null;
            // it was meant to go on. The lamps drop, the motor lets go, and it stands
            Note("it stops by itself"); StartCoroutine(Falter(upper)); yield return there.lift.Arrive(2.2f); Note("the doors are open"); Riding = false; load = null; Destroy(gameObject, 6f); runner = null;
        }
        IEnumerator Falter(LampSet l) { yield return l.Dip(0.07f, 0.12f); yield return l.Dip(0.10f, 0.8f); yield return new WaitForSeconds(0.25f); yield return l.Dip(0.05f, 0.02f); yield return new WaitForSeconds(0.7f); yield return l.Dip(0.5f, 0.75f); yield return l.Dip(1.5f, 1f); }
        static void Run(LoopSound motor, ref float loud) { if (!motor) return; loud = Mathf.MoveTowards(loud, 0.55f, Time.deltaTime); motor.volume = loud; motor.pitch = Mathf.MoveTowards(motor.pitch, 1f, Time.deltaTime * 0.4f); }
        IEnumerator SetOff(RideFeel feel)
        {
            feel.Knock(-0.02f); for (float t = 0f; t < 1f && feel; t += Time.deltaTime / 2.4f) { feel.lift = -0.03f * Mathf.Sin(t * Mathf.PI); feel.speed = t; feel.shake = Mathf.Lerp(1.6f, 1f, t); yield return null; } if (feel) { feel.lift = 0f; feel.speed = 1f; feel.shake = 1f; }
        }
        void Hand(HealthStage there, PlayerMovement player)
        {
            var manager = FindAnyObjectByType<CheckpointManager>(); var flow = GameFlow.Instance; var home = there.gameObject.scene;
            var chase = PostArtifactStage.Instance; if (chase) { if (chase.Chaser) Destroy(chase.Chaser.gameObject); foreach (var l in FindObjectsByType<ChaseLights>()) Destroy(l); Destroy(chase); } foreach (var p in FindObjectsByType<StationPreview>()) Destroy(p);
            void Move(Component c) { if (!c) return; var t = c.transform; while (t.parent && t.GetComponentInParent<PlayerMovement>() == null) { if (t.parent.name == "Preview") break; t = t.parent; } if (c is PlayerMovement) t = c.transform; t.SetParent(null, true); if (t.gameObject.scene != home) SceneManager.MoveGameObjectToScene(t.gameObject, home); }
            Move(player); Move(manager); Move(flow); if (manager && manager.fader) Move(manager.fader); foreach (var c in FindObjectsByType<Camera>()) if (c.name == "MenuCamera") Move(c);
            SceneManager.SetActiveScene(home); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s == home) continue; foreach (var g in s.GetRootGameObjects()) g.SetActive(false); }
            there.Receive(player, manager); Physics.SyncTransforms();
        }
    }

    /// <summary>The lamps of a lift car, dimmed together.</summary>
    public class LampSet
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        readonly Light[] lights; readonly Renderer[] faces; readonly float[] power; readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public float Level { get; private set; } = 1f;
        public LampSet(Light[] l, Renderer[] f) { lights = l; faces = f; power = new float[l.Length]; for (int i = 0; i < l.Length; i++) power[i] = l[i].intensity; }
        public void Set(float k)
        {
            Level = k; for (int i = 0; i < lights.Length; i++) if (lights[i]) lights[i].intensity = power[i] * k;
            foreach (var r in faces) { if (!r) continue; var ms = r.sharedMaterials; for (int s = 0; s < ms.Length; s++) if (ms[s] && ms[s].IsKeywordEnabled("_EMISSION")) { r.GetPropertyBlock(block, s); block.SetColor(Emission, ms[s].GetColor(Emission) * k); r.SetPropertyBlock(block, s); } }
        }
        public IEnumerator Dip(float seconds, float to) { float a = Level; for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { Set(Mathf.Lerp(a, to, t)); yield return null; } Set(to); }
    }
}
