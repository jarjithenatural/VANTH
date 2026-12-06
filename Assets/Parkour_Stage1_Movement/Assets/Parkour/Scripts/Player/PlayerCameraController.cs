using UnityEngine;

namespace Parkour.Player
{
    /// <summary>
    /// Mouse look plus subtle feedback: smooth crouch height, a small landing dip,
    /// a slight strafe roll and a gentle speed FOV boost. No head bob, no shake.
    /// Yaw rotates the player body; pitch and roll rotate the camera pivot.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerCameraController : MonoBehaviour
    {
        [Header("References")]
        public PlayerMovement movement;
        public PlayerInputReader input;
        [Tooltip("Child of the player at eye height. Pitch/roll are applied here.")]
        public Transform cameraPivot;
        public Camera playerCamera;

        [Header("Look")]
        [Tooltip("Same scale as CS/Source sensitivity (0.022° per mouse count). Copy your CS value here.")]
        [Range(0.1f, 10f)] public float sensitivity = 3f;
        public bool invertY = false;
        [Range(60f, 90f)] public float maxPitch = 89f;

        [Header("Field of View")]
        [Tooltip("Vertical FOV. 74 ≈ 106° horizontal at 16:9 (CS default).")]
        public float baseFov = 74f;
        [Tooltip("Extra FOV at high speed. 0 = off.")]
        public float maxSpeedFovBoost = 14f;
        public float fovBoostStartSpeed = 13f;
        public float fovBoostFullSpeed = 40f;
        public float fovSmoothing = 4f;

        [Header("Feedback")]
        public float eyeHeightSmoothing = 14f;
        [Tooltip("Camera roll when strafing (degrees). 0 = off.")]
        public float strafeRollDegrees = 0.6f;
        [Tooltip("Camera roll while sliding (degrees). 0 = off.")]
        public float slideRollDegrees = 2.5f;
        public float rollSmoothing = 8f;
        [Tooltip("Landing dip depth per m/s of impact.")]
        public float landingDipPerSpeed = 0.01f;
        public float maxLandingDip = 0.15f;
        [Tooltip("Landings slower than this cause no dip.")]
        public float minDipImpact = 3f;
        public float landingSpringStiffness = 140f;

        float pitch, currentEye, currentRoll, currentFov;
        float dipOffset, dipVelocity;
        int landedFrame = -1;

        void OnEnable()
        {
            if (movement == null) return;
            movement.Landed += OnLanded;
            movement.Jumped += OnJumped;
            movement.Teleported += OnTeleported;
            movement.FeetShiftedVertically += OnFeetShifted;
        }

        void OnDisable()
        {
            if (movement == null) return;
            movement.Landed -= OnLanded;
            movement.Jumped -= OnJumped;
            movement.Teleported -= OnTeleported;
            movement.FeetShiftedVertically -= OnFeetShifted;
        }

        void Start()
        {
            currentEye = movement.EyeHeight;
            currentFov = baseFov;
            LockCursor(true);
        }

        void Update()
        {
            if (input.EscapePressed) LockCursor(false);
            else if (input.ClickPressed && Cursor.lockState != CursorLockMode.Locked) LockCursor(true);
            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 d = input.LookDelta * (sensitivity * 0.022f);
            float yaw = movement.transform.eulerAngles.y + d.x;
            pitch = Mathf.Clamp(pitch + (invertY ? d.y : -d.y), -maxPitch, maxPitch);
            movement.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;

            // Eye height (crouch / slide)
            currentEye = Mathf.Lerp(currentEye, movement.EyeHeight, 1f - Mathf.Exp(-eyeHeightSmoothing * dt));

            // Landing dip: critically damped spring
            float k = landingSpringStiffness;
            dipVelocity += (-k * dipOffset - 2f * Mathf.Sqrt(k) * dipVelocity) * dt;
            dipOffset += dipVelocity * dt;

            cameraPivot.localPosition = new Vector3(0f, currentEye + dipOffset, 0f);

            // Strafe roll
            float targetRoll = -input.Move.x * strafeRollDegrees + (movement.IsSliding ? slideRollDegrees : 0f);
            currentRoll = Mathf.Lerp(currentRoll, targetRoll, 1f - Mathf.Exp(-rollSmoothing * dt));
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, currentRoll);

            // Speed FOV
            if (playerCamera != null)
            {
                float t = Mathf.InverseLerp(fovBoostStartSpeed, fovBoostFullSpeed, movement.HorizontalSpeed);
                float targetFov = baseFov + maxSpeedFovBoost * t;
                currentFov = Mathf.Lerp(currentFov, targetFov, 1f - Mathf.Exp(-fovSmoothing * dt));
                playerCamera.fieldOfView = currentFov;
            }
        }

        void OnLanded(float impact)
        {
            landedFrame = Time.frameCount;
            if (impact < minDipImpact) return;
            float dip = Mathf.Min(impact * landingDipPerSpeed, maxLandingDip);
            // Initial velocity that makes a critically damped spring peak at 'dip'.
            dipVelocity = -dip * Mathf.Sqrt(landingSpringStiffness) * 2.718f;
        }

        void OnJumped()
        {
            // Perfect bunny hop: landed and jumped in the same frame. Skip the dip so hops stay smooth.
            if (landedFrame == Time.frameCount) { dipVelocity = 0f; dipOffset = 0f; }
        }

        void OnTeleported()
        {
            pitch = 0f;
            dipOffset = dipVelocity = 0f;
            currentEye = movement.EyeHeight;
        }

        void OnFeetShifted(float dy)
        {
            // Feet moved, eyes shouldn't: compensate immediately.
            currentEye -= dy;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
