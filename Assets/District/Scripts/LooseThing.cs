using System.Collections.Generic;
using Parkour.Player;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>
    /// A light thing that gives way when it is walked into: a rubbish bag, a crate, a suitcase, a chair. The player is not a physics body, so
    /// the push is given by hand (as with the chair in the Memory Station), up to a speed that fits its weight. Untouched it sleeps.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class LooseThing : MonoBehaviour
    {
        [Tooltip("Metres per second it is pushed at most.")] public float pushSpeed = 3f;
        [Tooltip("How hard it can be pushed (metres per second squared).")] public float pushForce = 26f;
        [Tooltip("How much of a push goes upwards when somebody runs into it.")] public float hop = 0.12f;
        [Tooltip("Sound: 0 bag, 1 wood, 2 plastic, 3 suitcase, 4 rubber, 5 iron.")] public int sound;
        [Tooltip("How well it holds on the ground: low for what stands on wheels.")] public float grip = 0.6f;
        public Rigidbody Body { get; private set; }
        /// <summary>For tests: how often it was pushed.</summary>
        public int Pushed { get; private set; }

        static PlayerMovement player; static CapsuleCollider person; static PlayerInputReader keys; static float look; static readonly Dictionary<float, PhysicsMaterial> grips = new Dictionary<float, PhysicsMaterial>(); Collider shape; Vector3 home; Quaternion homeTurn; float heard = -9f, begun; bool still;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { player = null; look = 0f; grips.Clear(); }

        void Awake()
        {
            Body = GetComponent<Rigidbody>(); shape = GetComponent<Collider>(); home = transform.position; homeTurn = transform.rotation;
            if (!grips.TryGetValue(grip, out var m) || !m) grips[grip] = m = new PhysicsMaterial("Loose") { dynamicFriction = grip, staticFriction = grip * 1.3f, bounciness = 0.05f, frictionCombine = grip < 0.4f ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum }; shape.sharedMaterial = m;
            Body.maxLinearVelocity = 7f; Body.maxAngularVelocity = 9f; Body.maxDepenetrationVelocity = 0.8f; Body.solverIterations = 10; Body.solverVelocityIterations = 3; Body.angularDamping = 1.1f; Body.linearDamping = 0.15f; Body.isKinematic = true; still = true;
        }

        /// nothing moves by itself: until it is touched for the first time it stands exactly as it was put
        void Free() { if (!still) return; still = false; Body.isKinematic = false; begun = Time.time; foreach (var c in Physics.OverlapBox(shape.bounds.center, shape.bounds.extents + Vector3.one * 0.06f)) { var o = c.GetComponent<LooseThing>(); if (o && o != this) o.Free(); } }

        void FixedUpdate()
        {
            if (!player) { if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.5f; player = FindAnyObjectByType<PlayerMovement>(); if (!player) return; person = player.GetComponent<CapsuleCollider>(); keys = player.GetComponent<PlayerInputReader>(); }
            if (!still && Body.position.y < home.y - 8f) { Body.linearVelocity = Body.angularVelocity = Vector3.zero; Body.position = home; Body.rotation = homeTurn; return; }
            Vector3 at = player.SimulatedPosition; if ((at - Body.position).sqrMagnitude > 6f || !player.enabled) return;
            Vector3 way = player.Velocity; way.y = 0f; float going = way.magnitude, reach = 0.07f + going * Time.fixedDeltaTime;
            if (keys) { var m = keys.Move; way += player.transform.rotation * new Vector3(m.x, 0f, m.y) * 3f; }      // held up by the thing the player has no speed left, only the wish to go on
            float want = way.magnitude; if (want < 0.5f) return; way /= want;
            var box = shape.bounds; float r = person ? person.radius : 0.4f, foot = Mathf.Clamp(box.center.y, at.y + 0.1f, at.y + 1.5f); var p = shape.ClosestPoint(new Vector3(at.x, foot, at.z)); var d = p - at; float up = d.y; d.y = 0f; float gap = d.magnitude - r; if (gap > reach || up < -0.12f || up > 1.7f || box.max.y < at.y + 0.06f) return;
            var into = d.sqrMagnitude > 1e-4f ? d.normalized : way; float straight = Vector3.Dot(way, into); if (straight < 0.15f) return;
            Free(); var push = (into * 0.65f + way * 0.35f).normalized; float top = Mathf.Max(pushSpeed, going * 0.35f) * Mathf.Sqrt(straight), has = Vector3.Dot(Body.GetPointVelocity(p), push), more = Mathf.Min(top - has, (pushForce + 8f) * Time.fixedDeltaTime); if (more <= 0f) return;
            p.y = Mathf.Lerp(box.min.y, box.center.y, 0.8f); Body.WakeUp(); Body.AddForceAtPosition((push + Vector3.up * (hop * Mathf.Clamp01(going / 10f))) * (Body.mass * more), p, ForceMode.Impulse); Pushed++;
            if (gap < 0.05f && more > 0.15f) Hear(Mathf.Clamp01(0.25f + going * 0.05f));
        }
        void OnCollisionEnter(Collision c) { if (!still && Time.time - begun > 0.15f && c.relativeVelocity.magnitude > 0.9f) Hear(Mathf.Clamp01(c.relativeVelocity.magnitude * 0.16f)); }
        void Hear(float how) { if (Time.time - heard < 0.28f) return; heard = Time.time; ThresholdSfx.At(DistrictSfx.Bump(sound, Random.Range(0, 3)), Body.worldCenterOfMass, 0.55f * how, 1.6f, 30f, Random.Range(0.9f, 1.12f)); }
    }
}
