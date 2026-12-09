using System;
using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;

namespace Vanth.Citadel
{
    public class CounterweightLift : MonoBehaviour
    {
        public Transform cage;
        public Vector3 cageTravel = new Vector3(0f, -33f, 0f);
        public Transform weight;
        public Vector3 weightTravel = new Vector3(0f, 33f, 0f);
        public Transform wheel;
        public Vector3 wheelAxis = Vector3.right;
        public float wheelRadius = 3f;
        [Tooltip("Chains hang from their top (pivot at the wheel); their length is their local Y scale.")]
        public Transform cageChain, weightChain;
        public float duration = 13f;
        [Tooltip("Half the cage's footprint (local x, z) from its pivot, which is at the bottom of its floor plate.")]
        public Vector2 cageHalfSize = new Vector2(2f, 2f);
        public bool Lowered { get; private set; }
        public event Action Arrived;

        Vector3 cageRest, weightRest; Quaternion wheelRest;
        float cageChainRest, weightChainRest;
        bool running;

        void Awake()
        {
            if (cage) cageRest = cage.position;
            if (weight) weightRest = weight.position;
            if (wheel) wheelRest = wheel.localRotation;
            if (cageChain) cageChainRest = cageChain.localScale.y;
            if (weightChain) weightChainRest = weightChain.localScale.y;
        }

        public void Lower() { if (!Lowered && !running) StartCoroutine(Run()); }

        public void SetLoweredInstant() { Pose(1f); Lowered = true; Physics.SyncTransforms(); }

        void Pose(float k)
        {
            if (cage) cage.position = cageRest + cageTravel * k;
            if (weight) weight.position = weightRest + weightTravel * k;
            float dist = cageTravel.magnitude * k;
            if (wheel) wheel.localRotation = wheelRest * Quaternion.AngleAxis(dist / Mathf.Max(0.1f, wheelRadius) * Mathf.Rad2Deg, wheelAxis);
            if (cageChain) { var s = cageChain.localScale; s.y = cageChainRest + cageTravel.magnitude * k; cageChain.localScale = s; }
            if (weightChain) { var s = weightChain.localScale; s.y = Mathf.Max(0.5f, weightChainRest - weightTravel.magnitude * k); weightChain.localScale = s; }
        }

        PlayerMovement player; PlayerMotor motor; CheckpointManager checkpoints;

        /// <summary>
        /// The cage comes down on whoever stands under it: instead of pinning them under (or inside) its floor, the
        /// player goes back to the last checkpoint. Nothing else is reset: fragments taken or set stay as they are,
        /// and the cage carries on down.
        /// </summary>
        void CrushCheck()
        {
            if (cage == null) return;
            if (player == null) { player = FindAnyObjectByType<PlayerMovement>(); if (player) motor = player.GetComponent<PlayerMotor>(); }
            if (checkpoints == null) checkpoints = FindAnyObjectByType<CheckpointManager>();
            if (player == null || checkpoints == null) return;
            Vector3 feet = player.SimulatedPosition;
            float r = player.settings != null ? player.settings.radius : 0.4f;
            float height = motor != null ? motor.Height : 1.8f;
            Vector3 local = cage.InverseTransformPoint(feet);
            bool under = Mathf.Abs(local.x) < cageHalfSize.x + r && Mathf.Abs(local.z) < cageHalfSize.y + r;
            float floorY = cage.position.y;
            // Below the cage's floor and its head (almost) touching it: the cage has come down on them.
            if (under && feet.y < floorY && feet.y + height > floorY - 0.1f) checkpoints.Respawn();
        }

        IEnumerator Run()
        {
            running = true;
            float tick = 0f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                Pose(Mathf.SmoothStep(0f, 1f, k));
                Physics.SyncTransforms();
                CrushCheck();
                tick -= Time.deltaTime;
                if (tick <= 0f && wheel != null)
                {
                    tick = Mathf.Lerp(0.55f, 0.28f, Mathf.Sin(k * Mathf.PI));
                    CitadelSfx.At(CitadelSfx.Ratchet(), wheel.position, 0.7f, 12f, 260f, 0.8f + 0.1f * UnityEngine.Random.value);
                }
                yield return null;
            }
            Pose(1f);
            Physics.SyncTransforms();
            if (cage) CitadelSfx.At(CitadelSfx.Thud(), cage.position, 1f, 10f, 260f, 1.15f);
            Lowered = true;
            running = false;
            Arrived?.Invoke();
        }
    }

}
