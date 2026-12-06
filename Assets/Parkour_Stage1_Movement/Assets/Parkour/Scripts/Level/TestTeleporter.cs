using UnityEngine;
using Parkour.Player;

namespace Parkour.Level
{
    /// <summary>
    /// Test-scene helper: number keys jump between test stations, R restarts at the last
    /// station, falling below killHeight respawns. Will be replaced by real checkpoints later.
    /// </summary>
    public class TestTeleporter : MonoBehaviour
    {
        public PlayerMovement player;
        public PlayerInputReader input;
        [Tooltip("Station 0 = key 1, station 1 = key 2, ... Position = feet, Y rotation = facing.")]
        public Transform[] stations;
        public float killHeight = -30f;

        int current;

        void Update()
        {
            if (player == null || input == null || stations == null || stations.Length == 0) return;

            int s = input.ConsumeStation();
            if (s >= 0 && s < stations.Length) GoTo(s);
            if (input.ConsumeRestart()) GoTo(current);
            if (player.SimulatedPosition.y < killHeight) GoTo(current);
        }

        public void GoTo(int index)
        {
            current = index;
            var t = stations[index];
            if (t != null) player.Teleport(t.position, t.rotation);
        }
    }
}
