using System;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Relay
{
    /// <summary>
    /// The routes of the approach to the citadel, written down by the map builder as waypoints.
    /// The game itself never reads this: it is the test plan. Automated play-tests drive the real player
    /// along every route (including dead ends and their way back) and check that each one can be completed.
    /// </summary>
    public class ApproachCourse : MonoBehaviour
    {
        public enum Kind
        {
            Run,      // run to the point; jump at gaps and steps
            Slide,    // slide (crouch at speed) to the point; slide-jump at gaps
            Climb,    // wall-jump up a chimney to the point (a ledge above)
            Kick,     // cross a gap between walls with a wall kick, landing at the point
            Board,    // wait at the current spot until the platform is at the given progress, then step onto it
            Ride,     // stand on the platform until it reaches the given progress
        }

        [Serializable]
        public struct Step
        {
            public Kind kind;
            public Vector3 point;
            public MovingPlatform platform;
            public float progress;
        }

        [Serializable]
        public class Route
        {
            public string name;
            [Tooltip("Index of the checkpoint the route starts from (the bot is placed at its spawn).")]
            public int fromCheckpoint;
            [Tooltip("A dead end: the route goes out and comes back.")]
            public bool deadEnd;
            public Step[] steps;
        }

        public Route[] routes;
    }
}
