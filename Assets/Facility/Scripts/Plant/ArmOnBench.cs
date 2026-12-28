using UnityEngine;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The robot hand lies folded on the bench until somebody takes it.</summary>
    public class ArmOnBench : MonoBehaviour
    {
        public DoubleBody body; public PlantButton take; public Vector3 hand = new Vector3(0.10f, 0.085f, 0.36f); public Vector3 look = new Vector3(6f, 24f, 4f); public AudioClip taken; bool lies;
        void Start() { take.Can = () => lies; take.pressed.AddListener(Take); Lay(); }
        void Lay() { lies = true; body.transform.SetPositionAndRotation(transform.position, transform.rotation); body.Leg = 1f; var f = new DoubleBody.Finger[4]; for (int i = 0; i < 4; i++) f[i] = DoubleBody.Finger.Mix(DoubleBody.Open[i], DoubleBody.Hanging[i], 0.35f); body.Pose(transform.TransformPoint(hand), transform.rotation * Quaternion.Euler(look), 0.85f, f); body.Show(true); body.Ring(0f, 0f); if (body.solid) body.solid.enabled = false; }
        void Take() { lies = false; body.Show(false); body.Leg = 0f; take.enabled = false; if (taken) ThresholdSfx.At(taken, transform.position, 0.6f, 1.4f, 20f); PlantStage.Now.TakeArm(); }
    }
}
