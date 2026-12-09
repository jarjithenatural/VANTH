using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// The last door: an ordinary steel door, standing open at the end of the way out. Once you are through, it
    /// slams shut behind you, hard, and never opens again. Trying it only rattles the handle.
    /// </summary>
    public class EscapeDoor : Interactable
    {
        public Transform leaf;
        public float openAngle = -88f;
        [Tooltip("World box beyond the door: entering it slams the door.")]
        public Bounds beyond;
        public Transform shakeTarget;
        public ParticleSystem dust;
        public Light[] flicker = new Light[0];
        public bool Shut { get; private set; }
        public event System.Action Slammed;

        Quaternion closedRot;
        void Awake() { if (leaf) { closedRot = leaf.localRotation; leaf.localRotation = closedRot * Quaternion.Euler(0f, openAngle, 0f); } }

        public void SetShutInstant() { Shut = true; if (leaf) leaf.localRotation = closedRot; }
        public override string Verb => "act.open";
        public override bool CanInteract(Vector3 eye) => Shut;
        public override void Interact() { ThresholdSfx.At(ThresholdSfx.Rattle(), FocusPoint, 0.7f, 1.5f, 30f, Random.Range(0.95f, 1.05f)); }

        public IEnumerator Slam()
        {
            if (Shut) yield break;
            Shut = true;
            Quaternion from = leaf.localRotation;
            // A breath of stillness, then it swings: accelerating, as if pulled.
            yield return new WaitForSeconds(0.35f);
            float t = 0f, v = 0f;
            while (t < 1f)
            {
                v += Time.deltaTime * 14f;
                t = Mathf.Min(1f, t + v * Time.deltaTime);
                leaf.localRotation = Quaternion.Slerp(from, closedRot, t * t);
                yield return null;
            }
            leaf.localRotation = closedRot;
            ThresholdSfx.At(ThresholdSfx.Slam(), leaf.position, 1f, 4f, 120f);
            if (dust) dust.Play();
            Slammed?.Invoke();
            // The frame shudders, the camera with it; the lights stutter.
            Vector3 basePos = shakeTarget ? shakeTarget.localPosition : Vector3.zero;
            float[] li = new float[flicker.Length];
            for (int i = 0; i < flicker.Length; i++) li[i] = flicker[i] ? flicker[i].intensity : 0f;
            for (float s = 0f; s < 0.9f; s += Time.deltaTime)
            {
                float k = Mathf.Exp(-s * 5f);
                if (shakeTarget) shakeTarget.localPosition = basePos + new Vector3(Mathf.PerlinNoise(s * 40f, 1f) - 0.5f, Mathf.PerlinNoise(s * 40f, 7f) - 0.5f, 0f) * 0.09f * k;
                for (int i = 0; i < flicker.Length; i++) if (flicker[i]) flicker[i].intensity = li[i] * (s < 0.5f && Mathf.PerlinNoise(s * 25f, i) > 0.55f ? 0.15f : 1f);
                yield return null;
            }
            if (shakeTarget) shakeTarget.localPosition = basePos;
            for (int i = 0; i < flicker.Length; i++) if (flicker[i]) flicker[i].intensity = li[i];
        }
    }
}
