using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// One end of a fixed ladder: use it and you climb to the other end. It moves the player from outside, so the movement
    /// controller itself knows nothing about ladders.
    /// </summary>
    public class Ladder : Interactable
    {
        [Tooltip("Where the feet are along the way: this end, against the rungs, over the edge, the other end.")]
        public Vector3[] path = new Vector3[0];
        [Tooltip("Height of the floor at this end: only somebody standing on it can use this end.")]
        public float floor;
        public float speed = 1.7f;

        public static bool Climbing { get; private set; }

        public override string Verb => "act.climb";
        public override bool CanInteract(Vector3 eye) => !Climbing && path.Length > 1 && eye.y > floor && eye.y < floor + 2.2f;
        public override void Interact()
        {
            var p = FindAnyObjectByType<PlayerMovement>();
            if (!Climbing && p) StartCoroutine(Climb(p));
        }

        protected override void OnDisable() { base.OnDisable(); Climbing = false; }

        IEnumerator Climb(PlayerMovement player)
        {
            Climbing = true;
            player.enabled = false;                       // it keeps its last state; the view stays free
            Vector3 at = player.SimulatedPosition; float rung = 0f;
            foreach (Vector3 to in path)
            {
                while (player && (to - at).sqrMagnitude > 1e-5f)
                {
                    if ((player.transform.position - at).sqrMagnitude > 0.25f) { player.enabled = true; Climbing = false; yield break; }   // put somewhere else meanwhile (a checkpoint): let go
                    Vector3 next = Vector3.MoveTowards(at, to, speed * Time.deltaTime);
                    rung += Mathf.Abs(next.y - at.y); at = next; player.transform.position = at;
                    if (rung > 0.42f) { rung = 0f; CitadelSfx.At(CitadelSfx.Clank(), at + Vector3.up, 0.10f, 1.5f, 18f, Random.Range(1.5f, 1.8f)); }
                    yield return null;
                }
            }
            if (player) { player.enabled = true; player.Teleport(path[path.Length - 1], player.transform.rotation); }
            Climbing = false;
        }
    }
}
