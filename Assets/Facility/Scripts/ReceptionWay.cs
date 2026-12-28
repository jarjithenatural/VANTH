using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vanth.Health;

namespace Vanth.Facility
{
    /// <summary>
    /// The way from the reception into the facility: whoever pushes open a door of the hall comes out in the Plant. It is added while the game runs, so the scene of the
    /// reception stays as it is. A journey that was already saved further inside the old building goes on there. Set On to false and the old building follows the hall again.
    /// </summary>
    public class ReceptionWay : MonoBehaviour
    {
        public const string Next = "Facility_Plant"; public static bool On = true; const int LiftPlace = 110;
        PushDoor[] ways; bool gone;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { SceneManager.sceneLoaded -= Seen; SceneManager.sceneLoaded += Seen; }
        static void Seen(Scene s, LoadSceneMode m) { if (!On || s.name != HealthStage.SceneName) return; var g = new GameObject("ReceptionWay"); SceneManager.MoveGameObjectToScene(g, s); g.AddComponent<ReceptionWay>(); }
        void Update()
        {
            var st = HealthStage.Instance; if (gone || !st || !st.Player || HealthRide.Riding || HealthSave.Checkpoint > LiftPlace) return; var p = st.Player.transform.position;
            if (ways == null) ways = System.Array.FindAll(FindObjectsByType<PushDoor>(FindObjectsInactive.Include), d => d.name == "Door_AB" || d.name == "Door_AC");
            foreach (var d in ways)
            {
                if (!d) continue; float open = 0f; foreach (var l in d.leaves) open = Mathf.Max(open, Mathf.Abs(l.angle)); var at = d.transform.InverseTransformPoint(p);
                if (open > 14f && Mathf.Abs(at.x) < 1.6f && at.z < 1.0f && at.z > -4f) { gone = true; StartCoroutine(Go()); return; }
            }
        }
        IEnumerator Go() { yield return new GameObject("Dark").AddComponent<PlantDark>().Go(0.8f); SceneManager.LoadSceneAsync(Next, LoadSceneMode.Single); }
    }
}
