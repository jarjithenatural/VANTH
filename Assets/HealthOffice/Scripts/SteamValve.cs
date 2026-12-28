using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>The red wheel that shuts the steam off. It can be turned only while there is something to shut off.</summary>
    public class SteamValve : Interactable
    {
        public SteamWall steam; public Transform wheel; public AudioClip turn;
        bool busy;
        public override string Verb => "act.steam";
        public override bool CanInteract(Vector3 eye) => !busy && steam.Blowing;
        public override void Interact() { if (!busy) StartCoroutine(Go()); }
        IEnumerator Go() { busy = true; ThresholdSfx.At(turn, FocusPoint, 0.8f, 1.8f, 35f, 0.95f); var a = wheel.localRotation; bool shut = false; for (float t = 0f; t < 1f; t += Time.deltaTime / 1.9f) { wheel.localRotation = a * Quaternion.Euler(0f, 0f, -430f * t * t * (3f - 2f * t)); if (!shut && t > 0.6f) { shut = true; steam.Close(); } yield return null; } busy = false; }
    }
}
