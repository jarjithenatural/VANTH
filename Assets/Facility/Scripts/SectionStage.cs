using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Parkour.Player;

namespace Vanth.Facility
{
    /// <summary>
    /// One section of the research facility, a scene of its own. All sections stand where they belong in one building, so the lock between two of them is at the same place in both.
    /// The scene brings its own player for the case that it is played alone; whoever comes through a lock brings the player along, and this one is not needed.
    /// </summary>
    public class SectionStage : MonoBehaviour
    {
        [Serializable] public class Zone { public string name, note; public Bounds box; }
        public string title; [Tooltip("The player and all that belongs to them. Switched off in the file.")] public GameObject play; public Zone[] zones = new Zone[0];
        public static SectionStage Instance { get; private set; }
        void Awake() { Instance = this; if (!play) return; if (FindAnyObjectByType<PlayerMovement>()) Destroy(play); else play.SetActive(true); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        /// <summary>The room at a place in the world, or null.</summary>
        public Zone At(Vector3 p) { p = transform.InverseTransformPoint(p) + Vector3.up * 0.2f; foreach (var z in zones) if (z.box.Contains(p)) return z; return null; }
        public static SectionStage In(Scene s) { foreach (var g in s.GetRootGameObjects()) { var q = g.GetComponent<SectionStage>(); if (q) return q; } return null; }
    }
}
