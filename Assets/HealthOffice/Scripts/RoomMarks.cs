using UnityEngine;

namespace Vanth.Health
{
    /// <summary>Remembers which rooms the player has been in and which dead ends they have seen: the pencil marks on the carried plan.</summary>
    public class RoomMarks : MonoBehaviour
    {
        [System.Serializable] public struct Sight { public string name; public Vector3 at; public float within; }
        public Sight[] sights = new Sight[0]; float ask;
        void Update()
        {
            if (Time.time < ask) return; ask = Time.time + 0.5f; var s = HealthStage.Instance; if (!s || !s.Player || s.rooms.Length == 0) return; HealthSave.Do("room." + s.RoomName); if (!s.Look || !s.Look.playerCamera) return; var c = s.Look.playerCamera.transform;
            foreach (var q in sights) { var d = q.at - c.position; if (d.magnitude < q.within && Vector3.Angle(c.forward, d) < 40f && !HealthSave.Did(q.name)) HealthSave.Do(q.name); }
        }
    }
}
