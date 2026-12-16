using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// A place to hide: a deep recess in the stone, the gap between two massive piers, the low space under a
    /// raised platform. It is nothing but architecture: the player walks (or crouches) into it. Being inside does
    /// not make you safe by itself: the stalker hears you if you move or land, it sees you if it can look in (its
    /// sight rays are blocked only by real stone, and a sheltered place is dark, see CoverAt), and it can reach into
    /// the open part of a spot from its mouth (its arms are long). Only the deep part, kept still and silent, is
    /// out of reach. The marked spots are where the stalker knows to look; cover itself comes from the geometry.
    ///
    /// "Hide" (at the mouth) slips you in without a footstep: the player is eased to the deepest point instead
    /// of walking there. "Leave" eases you back out to the mouth. Crawl spaces have no hide action: crouch to go in.
    /// </summary>
    public class HidingSpot : Interactable
    {
        public static readonly List<HidingSpot> Spots = new List<HidingSpot>();

        [Tooltip("The mouth: where the stalker would stand to reach in (on its walkable floor).")]
        public Transform mouth;
        [Tooltip("The deepest standing point (where 'hide' puts you).")]
        public Transform deep;
        [Tooltip("Inside the spot (world box): being in here counts as hidden.")]
        public Bounds inside;
        [Tooltip("Offer 'hide'/'leave' (recesses and gaps). Crawl spaces: off, crouch in instead.")]
        public bool interactive = true;
        [Tooltip("How far a reaching arm gets in from the mouth (metres).")]
        public float reachDepth = 1.7f;
        public float reachRadius = 0.45f;

        PlayerMovement player;
        bool moving;
        public bool Contains(Vector3 feet) => inside.Contains(feet + Vector3.up * 0.4f);

        protected override void OnEnable() { base.OnEnable(); if (!Spots.Contains(this)) Spots.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Spots.Remove(this); }

        PlayerMovement Player => player != null ? player : (player = FindAnyObjectByType<PlayerMovement>());

        public override string Verb => Player != null && Contains(Player.SimulatedPosition) ? "act.leave" : "act.hide";
        public override bool CanInteract(Vector3 eye) => interactive && !moving && Player != null && Player.IsGrounded && !Player.IsCrouching;
        public override void Interact()
        {
            if (moving || Player == null) return;
            bool inNow = Contains(Player.SimulatedPosition);
            StartCoroutine(Ease(inNow ? mouth.position : deep.position, inNow ? Quaternion.LookRotation(-Direction) : Quaternion.LookRotation(Direction * -1f)));
        }

        /// <summary>Inward direction (from the mouth toward the deep point), flat.</summary>
        public Vector3 Direction { get { var d = deep.position - mouth.position; d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : transform.forward; } }

        /// <summary>
        /// Slip in or out without footsteps: short teleports along the way (the controller resolves collisions at
        /// each), then a turn to face out of the spot.
        /// </summary>
        IEnumerator Ease(Vector3 target, Quaternion facing)
        {
            moving = true;
            var pm = Player;
            var noise = pm.GetComponent<PlayerNoise>();
            if (noise) noise.enabled = false;                 // a careful, silent movement
            Vector3 from = pm.SimulatedPosition;
            target.y = from.y;
            Quaternion r0 = pm.transform.rotation;
            float dur = Mathf.Clamp(Vector3.Distance(from, target) / 2.2f, 0.45f, 1.6f);
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / dur);
                pm.Teleport(Vector3.Lerp(from, target, e), Quaternion.Slerp(r0, Quaternion.Euler(0f, facing.eulerAngles.y, 0f), e));
                yield return null;
            }
            pm.Teleport(target, Quaternion.Euler(0f, facing.eulerAngles.y, 0f));
            yield return null;
            if (noise) noise.enabled = true;
            moving = false;
        }

        // ------------------------------------------------------------------ cover from the architecture itself
        /// <summary>
        /// What the stone around a place does for someone standing (or crouching) there, measured from the geometry
        /// alone, so it holds anywhere in the maze and not only inside the marked spots: a roof overhead (how low),
        /// and how many of eight directions are closed by stone within arm's reach. Sheltered = roofed and closed in
        /// (a recess, the gap between piers under their lintel) or under a roof too low to stand (a crawl space).
        /// A sheltered place is dark: the stalker sees into it only from close by, and slowly. It does NOT make
        /// anyone invisible: whether stone is actually in the way is decided by the sight rays.
        /// </summary>
        public struct Cover
        {
            public bool roofed, sheltered;
            public float roofHeight;     // above the feet (metres); +inf without a roof
            public int closedSides;      // of 8, within shelterReach
        }

        public const float RoofProbe = 4.2f, LowRoof = 1.7f, ShelterReach = 2.2f;
        const int ClosedForShelter = 4;
        static readonly Vector3[] Around8 = BuildAround8();
        static Vector3[] BuildAround8() { var d = new Vector3[8]; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; d[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); } return d; }
        static Vector3 cachedAt = new Vector3(float.NaN, 0f, 0f); static bool cachedCrouch; static Cover cached; static int cachedFrame = -1;

        /// <summary>Cover at a place (cached while the asker stays put: re-measured after moving 15 cm or crouching).</summary>
        public static Cover CoverAt(Vector3 feet, bool crouched)
        {
            if (crouched == cachedCrouch && (feet - cachedAt).sqrMagnitude < 0.0225f && cachedFrame >= 0) return cached;
            var c = new Cover { roofHeight = float.PositiveInfinity };
            Vector3 up0 = feet + Vector3.up * 0.3f;
            if (Physics.Raycast(up0, Vector3.up, out var roof, RoofProbe - 0.3f, ~0, QueryTriggerInteraction.Ignore))
            { c.roofed = true; c.roofHeight = roof.point.y - feet.y; }
            Vector3 mid = feet + Vector3.up * (crouched ? 0.6f : 1.1f);
            foreach (var d in Around8) if (Physics.Raycast(mid, d, ShelterReach, ~0, QueryTriggerInteraction.Ignore)) c.closedSides++;
            c.sheltered = c.roofed && (c.closedSides >= ClosedForShelter || c.roofHeight < LowRoof);
            cachedAt = feet; cachedCrouch = crouched; cached = c; cachedFrame = Time.frameCount;
            return c;
        }

        /// <summary>The marked spot (if any) that contains these feet.</summary>
        public static HidingSpot At(Vector3 feet) { foreach (var s in Spots) if (s != null && s.Contains(feet)) return s; return null; }

        /// <summary>Can an arm reaching in from the mouth touch someone standing at `feet`?</summary>
        public bool InReach(Vector3 feet)
        {
            Vector3 a = mouth.position, b = mouth.position + Direction * reachDepth;
            Vector3 p = feet; p.y = a.y;
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t) < reachRadius + 0.4f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f); Gizmos.DrawWireCube(inside.center, inside.size);
            if (mouth && deep) { Gizmos.color = Color.red; Gizmos.DrawLine(mouth.position, mouth.position + Direction * reachDepth); }
        }
    }
}
