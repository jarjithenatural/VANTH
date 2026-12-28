using System.Collections;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>
    /// One frightening moment. It waits until the player stands close to it and has it before their eyes, happens once, and never again: not after dying, not after
    /// coming back to a checkpoint. What happens is written in the classes that follow from it. HauntDirector asks each of them.
    /// </summary>
    public abstract class Haunt : MonoBehaviour
    {
        [Tooltip("Its name in the save. Must be unique.")] public string id;
        [Header("When")] [Tooltip("What the player has to see (this object if empty).")] public Transform target; [Tooltip("The player is in this room (empty: any).")] public string room = "";
        [Tooltip("Metres between the player and it, seen from above.")] public float near = 2.5f; [Tooltip("Degrees from the middle of the view.")] public float view = 38f; [Tooltip("Seconds it must have been before the player's eyes.")] public float linger = 0.08f; [Tooltip("Nothing stands between the eye and it.")] public bool clear = true;
        [Tooltip("Whoever stands in here is close enough, wherever they look (world metres; empty: not used).")] public Bounds always;
        /// <summary>It has happened, now or in an earlier sitting.</summary>
        public bool Played { get; private set; }
        public bool Playing { get; private set; }
        /// <summary>How far away the player stood when it began (for tests).</summary>
        public float Distance { get; private set; }
        float seen;
        public Vector3 Target => target ? target.position : transform.position;
        void Start() { if (HealthSave.Did(id)) { Played = true; Restore(); } }

        public bool Fits(HealthStage s, float dt)
        {
            if (Played || Playing || !s.Look || !s.Look.playerCamera) return false; if (room != "" && s.RoomName != room) { seen = 0f; return false; }
            var eye = s.Look.playerCamera.transform; var d = Target - eye.position; float flat = new Vector2(d.x, d.z).magnitude; bool sees = flat <= near && Vector3.Angle(eye.forward, d) <= view;
            if (sees && clear && d.magnitude > 0.7f && Physics.Raycast(eye.position, d.normalized, out var hit, d.magnitude - 0.55f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !(target && hit.transform.IsChildOf(target)) && !hit.collider.GetComponentInParent<Parkour.Player.PlayerMovement>()) sees = false;
            if (always.size.sqrMagnitude > 0.01f && always.Contains(s.Player.transform.position + Vector3.up * 0.9f)) sees = true; seen = sees ? seen + dt : 0f; Distance = flat; return seen > linger;
        }
        public void Begin() { Playing = Played = true; HealthSave.Do(id); StartCoroutine(Run()); }
        IEnumerator Run() { yield return Play(); Playing = false; }
        protected abstract IEnumerator Play();
        /// <summary>A journey begins again after it has happened: things stand as they were left.</summary>
        protected virtual void Restore() { }
        /// <summary>The lamp nearest to it burns low for a moment.</summary>
        protected void Dim(float to, float seconds) { var h = HealthLamps.Instance; var s = HealthStage.Instance; if (h && s) h.Dip(h.Nearest(Target, s.RoomAt(HealthStage.Plan(Target))), to, seconds); }
    }
}
