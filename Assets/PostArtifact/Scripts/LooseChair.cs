using Parkour.Player;
using UnityEngine;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// A chair that can be walked into: it slides a little and turns, held by its weight and the floor. The player is not a physics body, so
    /// the push is given by hand, low down, in the direction they walk, up to a speed that fits a chair. The player is held up only as long
    /// as the chair stands in the way, as by any chair; nothing of the player's own movement is changed. Untouched it sleeps and costs nothing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class LooseChair : MonoBehaviour
    {
        [Tooltip("Metres per second it is pushed at most.")] public float pushSpeed = 1.9f;
        [Tooltip("How hard it can be pushed (metres per second squared).")] public float pushForce = 16f;
        [Tooltip("How strongly it comes back onto its feet when it is tipped: it may rock, but never lies in the way.")] public float upright = 90f;
        [Tooltip("Height of the centre of its weight: low, so it stands again when it is tipped.")] public float weightAt = 0.16f;

        public Rigidbody Body { get; private set; }
        PlayerMovement player; Collider shape; CapsuleCollider person; Vector3 home; Quaternion homeTurn; float look; static PhysicsMaterial floor;

        void Awake()
        {
            Body = GetComponent<Rigidbody>(); shape = GetComponent<Collider>(); home = transform.position; homeTurn = transform.rotation;
            if (!floor) floor = new PhysicsMaterial("Chair") { dynamicFriction = 0.62f, staticFriction = 0.72f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Maximum, bounceCombine = PhysicsMaterialCombine.Minimum }; shape.sharedMaterial = floor;
            Body.centerOfMass = new Vector3(0f, weightAt, 0f); Body.maxLinearVelocity = 2.6f; Body.maxAngularVelocity = 4f; Body.maxDepenetrationVelocity = 0.8f; Body.solverIterations = 12; Body.solverVelocityIterations = 4; Body.Sleep();
        }

        void FixedUpdate()
        {
            if (!Body.IsSleeping())
            {
                var tip = Vector3.Cross(Body.rotation * Vector3.up, Vector3.up); if (tip.sqrMagnitude > 0.0004f) { var turn = Body.angularVelocity; turn.y = 0f; Body.AddTorque(tip * upright - turn * 9f, ForceMode.Acceleration); }
            }
            if (!player) { if (Time.unscaledTime < look) return; look = Time.unscaledTime + 0.5f; player = FindAnyObjectByType<PlayerMovement>(); if (!player) return; person = player.GetComponent<CapsuleCollider>(); }
            Vector3 at = player.SimulatedPosition; if ((at - Body.position).sqrMagnitude > 3f || !player.enabled) return;
            if (Body.position.y < home.y - 1f) { Body.position = home; Body.rotation = homeTurn; Body.linearVelocity = Body.angularVelocity = Vector3.zero; return; }
            var input = player.GetComponent<PlayerInputReader>(); Vector3 way = player.Velocity; way.y = 0f; float reach = 0.07f + way.magnitude * Time.fixedDeltaTime;      // one step ahead: brushing past lasts only two or three steps
            if (input && input.enabled) { var m = input.Move; way += player.transform.rotation * new Vector3(m.x, 0f, m.y) * 3f; }      // held up by the chair the player has no speed left, only the wish to go on
            float want = way.magnitude; if (want < 0.5f) return; way /= want;
            float r = person ? person.radius : 0.4f; var p = shape.ClosestPoint(at + Vector3.up * 0.30f); var d = p - at; float up = d.y; d.y = 0f; float gap = d.magnitude - r; if (gap > reach || up < -0.1f || up > 1.2f) return;
            var into = d.sqrMagnitude > 1e-4f ? d.normalized : way; float straight = Vector3.Dot(way, into); if (straight < 0.15f) return;
            var push = (into * 0.7f + way * 0.3f).normalized; float has = Vector3.Dot(Body.GetPointVelocity(p), push), more = Mathf.Min(pushSpeed * Mathf.Sqrt(straight) - has, (pushForce + 7f) * Time.fixedDeltaTime); if (more <= 0f) return;
            p.y = Body.position.y + weightAt + 0.05f; Body.WakeUp(); Body.AddForceAtPosition(push * (Body.mass * more), p, ForceMode.Impulse);
        }
    }
}
