using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// ONCE: dark stone moved by an old mechanism. When it wakes, each part grinds from where it waited to where it
    /// belongs, one after another (a span sliding out of the wall, steps drawn from a face, a door going up), the
    /// keystone fills, and it never goes back. Parts you can stand on carry you while they move.
    /// </summary>
    public class MechanismStructure : LightStructure
    {
        public Transform[] parts = new Transform[0];
        [Tooltip("Where each part waits, relative to where it ends (world offset).")]
        public Vector3[] waitOffsets = new Vector3[0];
        [Tooltip("How each part waits turned (world euler, applied about its pivot): a raised leaf, a closed shutter.")]
        public Vector3[] waitEulers = new Vector3[0];
        public float partSeconds = 2.6f, stagger = 1.1f;
        public float soundPitch = 0.8f;

        public bool Finished { get; private set; }
        Vector3[] goal; Quaternion[] goalRot; float since = -1f; bool[] arrived; MovingPlatform[] plat;

        protected override void Awake()
        {
            base.Awake();
            goal = new Vector3[parts.Length]; goalRot = new Quaternion[parts.Length]; arrived = new bool[parts.Length]; plat = new MovingPlatform[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                goal[i] = parts[i].position; goalRot[i] = parts[i].rotation;
                plat[i] = parts[i].GetComponent<MovingPlatform>();
                Place(i, 0f);
            }
        }

        protected override void Snap(bool active)
        {
            for (int i = 0; i < parts.Length; i++) { arrived[i] = active; Place(i, active ? 1f : 0f); }
            Finished = active; since = active ? 999f : -1f;
        }

        protected override void OnWake()
        {
            since = 0f;
            CitadelSfx.At(CitadelSfx.Clank(), transform.position, 0.8f, 10f, 300f, soundPitch * 0.6f);
        }

        protected override void Tick(bool active, float dt)
        {
            if (since < 0f || Finished) return; // resting: placed already (Awake / Snap / last step)
            since += dt;
            bool all = true;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                float t0 = 0.6f + i * stagger;
                float k = Mathf.Clamp01((since - t0) / partSeconds);
                if (k > 0f && k < 1f && since - dt < t0) CitadelSfx.At(CitadelSfx.Grind(partSeconds), parts[i].position, 0.6f, 8f, 200f, soundPitch + 0.05f * i);
                Place(i, Mathf.SmoothStep(0f, 1f, k));
                if (k >= 1f && !arrived[i]) { arrived[i] = true; CitadelSfx.At(CitadelSfx.Thud(), parts[i].position, 0.7f, 8f, 240f, soundPitch * 1.4f); }
                if (k < 1f) all = false;
            }
            if (all) Finished = true;
        }

        void Place(int i, float k)
        {
            if (parts[i] == null) return;
            Vector3 off = i < waitOffsets.Length ? waitOffsets[i] : Vector3.zero;
            Vector3 p = goal[i] + off * (1f - k);
            Quaternion r = goalRot[i];
            if (i < waitEulers.Length && waitEulers[i] != Vector3.zero) r = Quaternion.Slerp(Quaternion.Euler(waitEulers[i]) * goalRot[i], goalRot[i], k);
            if (plat[i] != null) plat[i].Drive(p, r);
            else parts[i].SetPositionAndRotation(p, r);
        }
    }
}
