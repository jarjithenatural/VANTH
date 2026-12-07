using System.Collections.Generic;
using UnityEngine;

namespace Parkour.Player
{
    public struct GroundInfo
    {
        public bool hit;         // something below within the probe distance
        public bool walkable;    // flat enough to stand on
        public Vector3 normal;
        public float distance;   // gap between feet and surface
        public Collider collider;
    }

    public struct MoveResult
    {
        public bool hitSteepSurface;   // touched a surf-able slope (too steep to walk, not a wall)
        public Vector3 steepNormal;
        public Collider steepCollider; // what we surfed on (for SurfSurface lookup)
        public bool hitWall;
        public bool hitCeiling;
        public float floorImpactSpeed; // speed into walkable ground before it was clipped (for landing feedback)
    }

    /// <summary>
    /// Moves a capsule through the world with collide-and-slide (Quake/Source style).
    /// Knows NOTHING about running, jumping or sliding — it only answers
    /// "where can this capsule go, and what did it touch?".
    /// Position convention: "feet" = bottom of the capsule.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public class PlayerMotor : MonoBehaviour
    {
        [Tooltip("Layers the player collides with.")]
        public LayerMask collisionMask = ~0;
        [Tooltip("Gap kept between the capsule and geometry. Too small = snagging; too large = visible floating.")]
        public float skinWidth = 0.015f;
        [Tooltip("Re-sample the exact triangle normal at each contact. Reduces snagging on mesh seams (the classic 'ramp bug').")]
        public bool refineNormals = true;

        const int MaxBumps = 5;
        const int MaxDepenetrationIterations = 4;

        CapsuleCollider capsule;
        readonly RaycastHit[] hits = new RaycastHit[32];
        readonly Collider[] overlaps = new Collider[32];
        readonly List<Vector3> planes = new List<Vector3>(MaxBumps);

        public float Radius => Capsule.radius;
        public float Height => Capsule.height;

        CapsuleCollider Capsule
        {
            get
            {
                if (capsule == null) capsule = GetComponent<CapsuleCollider>();
                return capsule;
            }
        }

        void Awake()
        {
            Capsule.direction = 1; // Y axis
            // Every query this motor makes goes through the 3D physics engine. If the project's physics
            // integration is "None" (Project Settings > Physics > GameObject SDK), every collider is ignored
            // and the player falls through the whole world. Say so loudly instead of failing silently.
            if (Physics.GetCurrentIntegrationInfo().name == "None")
                Debug.LogError("[PlayerMotor] 3D physics is disabled (Project Settings > Physics > GameObject SDK = None). " +
                               "No collider will be detected and the player will fall through everything. Select PhysX and restart the Editor.", this);
        }

        /// <summary>
        /// True if the straight segment a→b passes through solid geometry (anti-tunnelling check).
        /// A capsule can never legally move its centre line through a surface, so any hit means the move tunnelled.
        /// </summary>
        public bool SegmentBlocked(Vector3 a, Vector3 b, out RaycastHit blockHit)
        {
            blockHit = default;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            int count = Physics.RaycastNonAlloc(a, d / len, hits, len, collisionMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider == Capsule) continue;
                if (hits[i].distance < best) { best = hits[i].distance; blockHit = hits[i]; found = true; }
            }
            return found;
        }

        /// <summary>Resizes the collider. Feet stay at the transform origin.</summary>
        public void SetShape(float radius, float height)
        {
            var c = Capsule;
            c.direction = 1;
            c.radius = radius;
            c.height = Mathf.Max(height, radius * 2f);
            c.center = new Vector3(0f, c.height * 0.5f, 0f);
        }

        void CapsulePoints(Vector3 feet, float height, float radius, out Vector3 p1, out Vector3 p2)
        {
            p1 = feet + Vector3.up * radius;
            p2 = feet + Vector3.up * (Mathf.Max(height, 2f * radius) - radius);
        }

        /// <summary>Casts the current capsule. Ignores our own collider, triggers and already-overlapping colliders.</summary>
        public bool Sweep(Vector3 feet, Vector3 dir, float distance, out RaycastHit closest)
        {
            var c = Capsule;
            CapsulePoints(feet, c.height, c.radius, out var p1, out var p2);
            int count = Physics.CapsuleCastNonAlloc(p1, p2, c.radius, dir, hits, distance, collisionMask, QueryTriggerInteraction.Ignore);

            closest = default;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var h = hits[i];
                if (h.collider == c) continue;
                if (h.distance <= 0f) continue; // initial overlap: depenetration handles these
                if (h.distance < best)
                {
                    best = h.distance;
                    closest = h;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Returns the true face normal at a contact when available.</summary>
        public Vector3 RefinedNormal(in RaycastHit hit) => SurfaceNormal(hit);

        Vector3 SurfaceNormal(in RaycastHit hit)
        {
            Vector3 n = hit.normal;
            if (!refineNormals || hit.collider == null) return n;
            var ray = new Ray(hit.point + n * 0.05f, -n);
            if (hit.collider.Raycast(ray, out var rh, 0.1f) && Vector3.Dot(rh.normal, n) > 0.7f)
                return rh.normal;
            return n;
        }

        static readonly Vector3[] ProbeOffsets =
        {
            Vector3.zero, new Vector3(0.04f, 0f, 0f), new Vector3(-0.04f, 0f, 0f), new Vector3(0f, 0f, 0.04f), new Vector3(0f, 0f, -0.04f)
        };

        /// <summary>True if a walkable face of c lies directly under p (sampled at p and 4 cm around it). Otherwise steepFace = the face right under p.</summary>
        static bool AnyWalkableFaceUnder(Collider c, Vector3 p, float walkableMinNormalY, out Vector3 steepFace)
        {
            bool anyHit = false;
            steepFace = Vector3.up;
            foreach (var o in ProbeOffsets)
            {
                if (!c.Raycast(new Ray(p + o + Vector3.up * 0.05f, Vector3.down), out var rh, 0.15f)) continue;
                if (!anyHit) steepFace = rh.normal;
                anyHit = true;
                if (rh.normal.y >= walkableMinNormalY) return true;
            }
            return !anyHit; // nothing to sample: trust the contact normal
        }

        static Vector3 Clip(Vector3 v, Vector3 n, float overbounce)
        {
            float into = Vector3.Dot(v, n);
            if (into < 0f) v -= n * (into * overbounce);
            return v;
        }

        /// <summary>
        /// Collide-and-slide. Moves the capsule by velocity*dt, sliding along anything it hits,
        /// and removes the velocity that pointed into those surfaces.
        /// </summary>
        public Vector3 Move(Vector3 feet, ref Vector3 velocity, float dt, float walkableMinNormalY, float overbounce, ref MoveResult result)
        {
            planes.Clear();
            Vector3 primal = velocity;
            float timeLeft = dt;

            for (int bump = 0; bump < MaxBumps && timeLeft > 0f; bump++)
            {
                // After sliding along a surface the capsule can end up touching (or a hair inside) a second one.
                // Sweeps ignore shapes they START inside, so resolve any overlap before every sweep —
                // otherwise that second surface is invisible to the sweep and the capsule passes through it.
                if (bump > 0) feet = Depenetrate(feet, ref velocity);

                Vector3 delta = velocity * timeLeft;
                float dist = delta.magnitude;
                if (dist < 1e-5f) break;
                Vector3 dir = delta / dist;

                if (!Sweep(feet, dir, dist + skinWidth, out var hit))
                {
                    feet += delta;
                    break;
                }

                float travel = Mathf.Clamp(hit.distance - skinWidth, 0f, dist);
                feet += dir * travel;
                timeLeft *= 1f - travel / dist;

                Vector3 n = SurfaceNormal(hit);
                Classify(n, velocity, walkableMinNormalY, ref result);
                if (result.hitSteepSurface && result.steepNormal == n) result.steepCollider = hit.collider;

                // Remember this plane (skip near-duplicates so one surface hit twice isn't treated as a corner).
                bool duplicate = false;
                for (int i = 0; i < planes.Count; i++)
                    if (Vector3.Dot(planes[i], n) > 0.999f) { duplicate = true; break; }
                if (!duplicate) planes.Add(n);

                velocity = Clip(velocity, n, overbounce);
                if (Vector3.Dot(velocity, hit.normal) < 0f) velocity = Clip(velocity, hit.normal, 1f);

                // If the new velocity pushes into an earlier plane we're in a crease: slide along it.
                for (int i = 0; i < planes.Count; i++)
                {
                    if (planes[i] == n) continue;
                    if (Vector3.Dot(velocity, planes[i]) >= -1e-4f) continue;

                    Vector3 crease = Vector3.Cross(planes[i], n);
                    if (planes.Count >= 3 || crease.sqrMagnitude < 1e-8f)
                    {
                        velocity = Vector3.zero;
                    }
                    else
                    {
                        crease.Normalize();
                        velocity = crease * Vector3.Dot(crease, velocity);
                    }
                    break;
                }

                // Never let collisions reverse our direction (prevents corner jitter).
                if (Vector3.Dot(velocity, primal) <= 0f)
                {
                    velocity = Vector3.zero;
                    break;
                }
            }
            return feet;
        }

        static void Classify(Vector3 n, Vector3 velocityBeforeClip, float walkableMinNormalY, ref MoveResult r)
        {
            if (n.y >= walkableMinNormalY)
            {
                r.floorImpactSpeed = Mathf.Max(r.floorImpactSpeed, -Vector3.Dot(velocityBeforeClip, n));
            }
            else if (n.y > 0.05f)
            {
                r.hitSteepSurface = true;
                r.steepNormal = n;
            }
            else if (n.y < -0.05f)
            {
                r.hitCeiling = true;
            }
            else
            {
                r.hitWall = true;
            }
        }

        /// <summary>Pushes the capsule out of anything it overlaps (after teleports, crouch changes, float error).</summary>
        public Vector3 Depenetrate(Vector3 feet, ref Vector3 velocity)
        {
            var c = Capsule;
            for (int iter = 0; iter < MaxDepenetrationIterations; iter++)
            {
                CapsulePoints(feet, c.height, c.radius, out var p1, out var p2);
                int count = Physics.OverlapCapsuleNonAlloc(p1, p2, c.radius, overlaps, collisionMask, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    var other = overlaps[i];
                    if (other == c) continue;
                    if (Physics.ComputePenetration(c, feet, Quaternion.identity,
                            other, other.transform.position, other.transform.rotation,
                            out var dir, out var depth))
                    {
                        feet += dir * (depth + 0.001f);
                        float into = Vector3.Dot(velocity, dir);
                        if (into < 0f) velocity -= dir * into;
                        moved = true;
                    }
                }
                if (!moved) break;
            }
            return feet;
        }

        /// <summary>True if a capsule of the given height fits at this position (used for standing up).</summary>
        public bool CanFit(Vector3 feet, float height)
        {
            var c = Capsule;
            float r = c.radius - skinWidth * 0.5f;
            CapsulePoints(feet + Vector3.up * skinWidth, height - skinWidth, r, out var p1, out var p2);
            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, r, overlaps, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != c) return false;
            return true;
        }

        /// <summary>Looks for ground below the feet.</summary>
        public GroundInfo ProbeGround(Vector3 feet, float distance, float walkableMinNormalY)
        {
            const float lift = 0.05f;
            var info = new GroundInfo { normal = Vector3.up };
            if (!Sweep(feet + Vector3.up * lift, Vector3.down, distance + lift, out var hit))
                return info;

            info.hit = true;
            info.distance = hit.distance - lift;
            info.collider = hit.collider;

            Vector3 n = SurfaceNormal(hit);
            // Standing on a ledge edge: the rounded capsule gives a tilted contact normal.
            // Check the face directly under the contact point instead.
            if (n.y < walkableMinNormalY &&
                hit.collider.Raycast(new Ray(hit.point + Vector3.up * 0.05f, Vector3.down), out var rh, 0.1f) &&
                rh.normal.y >= walkableMinNormalY)
            {
                n = rh.normal;
            }
            // Balanced on a sharp convex edge between two steep faces (the apex of a surf ridge):
            // PhysX reports an edge-contact normal pointing up, which looks walkable although every
            // face under it is steep. Only accept it if some real face right under the contact is walkable.
            else if (n.y >= walkableMinNormalY && !AnyWalkableFaceUnder(hit.collider, hit.point, walkableMinNormalY, out var steepFace))
            {
                n = steepFace; // slide off onto the face (keeps surfing)
            }

            info.normal = n;
            info.walkable = n.y >= walkableMinNormalY;
            return info;
        }
    }
}
