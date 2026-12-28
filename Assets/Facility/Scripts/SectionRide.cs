using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;

namespace Vanth.Facility
{
    /// <summary>
    /// The change from one section to the next while the player stands in the lock. The next scene is loaded beside the old one; its lock stands at exactly the same place.
    /// The player is handed over without being moved, the old scene goes, and the door on the other side opens.
    /// </summary>
    public class SectionRide : MonoBehaviour
    {
        public static bool Riding { get; private set; } /// <summary>For tests: the longest picture of the last change, in seconds, and how long it took.</summary>
        public static float Longest { get; private set; } public static float Took { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Riding = false; Longest = Took = 0f; }
        public static void Begin(SectionLock from) { if (Riding) return; Riding = true; Longest = 0f; var r = new GameObject("SectionRide").AddComponent<SectionRide>(); DontDestroyOnLoad(r.gameObject); r.StartCoroutine(r.Ride(from)); }
        void Update() { if (Riding) Longest = Mathf.Max(Longest, Time.unscaledDeltaTime); }
        static AsyncOperation Load(string path)
        {
            var p = new LoadSceneParameters(LoadSceneMode.Additive);
#if UNITY_EDITOR
            return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, p);      // the sections are not in the build list yet
#else
            return SceneManager.LoadSceneAsync(path, p);
#endif
        }
        IEnumerator Ride(SectionLock from)
        {
            float t0 = Time.realtimeSinceStartup; string letter = from.letter, path = from.next; var old = SectionStage.Instance; var was = from.gameObject.scene; var load = Load(path); if (load == null) { Debug.LogError("[facility] cannot load " + path); Riding = false; Destroy(gameObject); yield break; }
            load.allowSceneActivation = false; while (load.progress < 0.9f || Time.realtimeSinceStartup - t0 < 0.8f) yield return null; load.allowSceneActivation = true; while (!load.isDone) yield return null;
            var scene = SceneManager.GetSceneByPath(path); var there = SectionStage.In(scene); var player = FindAnyObjectByType<PlayerMovement>(); old.gameObject.SetActive(false); var play = player.transform.root.gameObject; SceneManager.MoveGameObjectToScene(play, scene); SceneManager.SetActiveScene(scene);
            SectionLock to = null; foreach (var l in there.GetComponentsInChildren<SectionLock>()) if (l.letter == letter) to = l; var c = play.GetComponentInChildren<Checkpoint>(true); if (c && to) c.transform.SetPositionAndRotation(to.transform.position + Vector3.up * 0.02f, Quaternion.LookRotation(-to.transform.forward));
            Physics.SyncTransforms(); LightProbes.TetrahedralizeAsync(); yield return null; var gone = SceneManager.UnloadSceneAsync(was); while (gone != null && !gone.isDone) yield return null; Took = Time.realtimeSinceStartup - t0; Riding = false; if (to) yield return to.Open(false); Destroy(gameObject);
        }
    }
}
