using UnityEngine;

namespace Vanth.Carry
{
    /// <summary>
    /// Something in the player's hands. The base brings it up and down, lets it lag behind the view and sway with the steps, and draws it
    /// in when a wall is close. It hangs on the player's camera and does not touch the player controller. What the item can do is written in
    /// a class of its own (see MessengerHeld).
    /// </summary>
    [DefaultExecutionOrder(60)]      // after the camera has its place for this frame
    public abstract class HeldItem : MonoBehaviour
    {
        [Header("Carried (metres and degrees, seen from the eye)")]
        public Vector3 carryAt = new Vector3(0.14f, -0.15f, 0.30f);
        public Vector3 carryTurn = new Vector3(20f, 8f, -3f);
        [Tooltip("How far below it starts.")] public Vector3 away = new Vector3(0.05f, -0.30f, -0.06f);
        public float raiseTime = 0.42f, lowerTime = 0.24f;

        public ItemDefinition Item { get; private set; }
        protected Inventory Owner { get; private set; }
        /// <summary>Set by the inventory: up, or on its way down.</summary>
        public bool Up { get; set; }
        /// <summary>0: out of sight. 1: in place.</summary>
        public float Height { get; private set; }
        /// <summary>It has taken the controls for a moment itself (writing): not a reason to put it away.</summary>
        public virtual bool Busy => false;

        Vector2 lag; float phase, stride, close; Quaternion last; bool seen;

        internal void Give(ItemDefinition item, Inventory owner) { Item = item; Owner = owner; Height = 0f; transform.localPosition = carryAt + away; transform.localRotation = Quaternion.Euler(carryTurn); }
        protected virtual void OnEnable() { seen = false; Height = 0f; }

        /// <summary>Where it wants to be. calm: 1 = it follows the steps and the view, 0 = it does not move at all.</summary>
        protected virtual void Pose(out Vector3 at, out Quaternion turn, out float calm) { at = carryAt; turn = Quaternion.Euler(carryTurn); calm = 1f; }

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime; var eye = Owner.Eye.transform; if (dt <= 0f) return;
            Height = Mathf.MoveTowards(Height, Up ? 1f : 0f, dt / (Up ? raiseTime : lowerTime)); float k = Up ? 1f - Mathf.Pow(1f - Height, 3f) : Height * Height * (3f - 2f * Height);
            Pose(out var at, out var turn, out float calm);

            // the hand comes after the eye
            if (!seen) { last = eye.rotation; seen = true; }
            var d = Quaternion.Inverse(last) * eye.rotation; last = eye.rotation; var e = d.eulerAngles; var move = new Vector2(Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.x)) / dt;
            lag = Vector2.Lerp(lag, Vector2.ClampMagnitude(move * 0.012f, 5f), 1f - Mathf.Exp(-9f * dt));
            float speed = Owner.Player.IsGrounded && !Owner.Player.IsSliding ? Owner.Player.HorizontalSpeed : 0f; stride = Mathf.Lerp(stride, Mathf.Clamp01(speed / 9f), 1f - Mathf.Exp(-7f * dt)); phase += dt * Mathf.Lerp(4.5f, 10.5f, stride);
            float breath = Time.time * 1.3f; var bob = new Vector3(Mathf.Sin(phase * 0.5f) * 0.006f, -Mathf.Abs(Mathf.Cos(phase * 0.5f)) * 0.008f, 0f) * stride + new Vector3(Mathf.Sin(breath * 0.6f) * 0.0006f, Mathf.Sin(breath) * 0.0011f, 0f);

            // close to a wall it is drawn towards the body, so nothing sticks into the stone
            float free = Physics.SphereCast(eye.position, 0.10f, eye.forward, out var hit, 0.8f, ~(1 << 2), QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(Owner.Player.transform) ? hit.distance + 0.10f : 0.9f;
            close = Mathf.Lerp(close, Mathf.InverseLerp(0.52f, 0.34f, free), 1f - Mathf.Exp(-10f * dt));

            transform.localPosition = at + away * (1f - k) + bob * calm + new Vector3(-lag.x * 0.0022f, lag.y * 0.0018f, 0f) * calm + new Vector3(0f, -0.030f, -0.055f) * (close * calm);
            transform.localRotation = Quaternion.Euler(lag.y * 0.9f * calm + stride * Mathf.Sin(phase) * 0.7f * calm + 14f * (1f - k), -lag.x * 0.9f * calm, -lag.x * 0.6f * calm + stride * Mathf.Sin(phase * 0.5f) * 0.9f * calm) * turn;
        }
    }
}
