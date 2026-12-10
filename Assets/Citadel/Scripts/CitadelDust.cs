using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// Dust hanging in the Citadel's air. The emitter follows the camera; its shader (VANTH/CitadelDust) shows a mote
    /// only where the sun through an opening or a lamp actually reaches it, so the dust is seen in shafts and around
    /// lamps and is invisible in the dark. It is off outside the gate (CitadelAmbience.Inside fades it in).
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class CitadelDust : MonoBehaviour
    {
        public float rate = 260f;
        ParticleSystem ps;
        CitadelAmbience ambience;

        void Awake() { ps = GetComponent<ParticleSystem>(); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            transform.position = cam.transform.position;
            if (ambience == null) ambience = FindAnyObjectByType<CitadelAmbience>();
            float inside = ambience != null ? ambience.Inside : 1f;
            var em = ps.emission;
            em.rateOverTime = rate * Mathf.Clamp01((inside - 0.3f) / 0.5f);
        }
    }
}
