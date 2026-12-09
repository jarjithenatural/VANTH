using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// A tall loose slab leaning in a corner. Pushed, it tips and falls flat with a crash that carries a long way
    /// through the maze: something to draw the stalker somewhere else. Each falls once (remembered).
    /// </summary>
    public class LooseSlab : Interactable
    {
        public int index;
        public Transform slab;
        [Tooltip("Pivot edge (world) and the axis it falls about.")]
        public Vector3 fallAxis = Vector3.right;
        public float fallAngle = 82f;
        public float crashRadius = 55f;
        public bool Fallen { get; private set; }
        Quaternion upright;

        void Awake() { if (slab) upright = slab.localRotation; }
        public override string Verb => "act.push";
        public override bool CanInteract(Vector3 eye) => !Fallen;
        public override void Interact() { if (!Fallen) StartCoroutine(Fall()); }

        public void SetFallenInstant() { Fallen = true; if (slab) slab.localRotation = Quaternion.AngleAxis(fallAngle, fallAxis) * upright; }

        IEnumerator Fall()
        {
            Fallen = true;
            ThresholdSave.SetFallen(index);
            Noise.Emit(slab.position, 4f, NoiseKind.Interact, true); // the push itself: barely a sound
            CitadelSfx.At(CitadelSfx.Grind(1.0f), slab.position, 0.35f, 4f, 60f, 1.4f);
            float t = 0f, w = 0f;
            while (t < 1f)
            {
                w += Time.deltaTime * (0.6f + t * 9f);         // slow to start, then it goes
                t = Mathf.Min(1f, t + w * Time.deltaTime);
                slab.localRotation = Quaternion.AngleAxis(fallAngle * t * t, fallAxis) * upright;
                yield return null;
            }
            Vector3 at = slab.position;
            ThresholdSfx.At(ThresholdSfx.Crash(), at, 1f, 10f, 260f);
            Noise.Emit(at, crashRadius, NoiseKind.Object, false);
            var dust = GetComponentInChildren<ParticleSystem>();
            if (dust) dust.Play();
        }
    }
}
