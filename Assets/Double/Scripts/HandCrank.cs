using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>A crank that turns as long as a hand is on it, and runs out within a second when nobody is.</summary>
    public class HandCrank : Workable
    {
        public Transform arm; [Tooltip("Degrees per second at full speed.")] public float full = 330f; [Tooltip("Seconds to full speed, and to a standstill.")] public float start = 0.55f, stop = 0.95f; public AudioClip[] teeth = new AudioClip[0]; [Tooltip("At several times the speed the single teeth melt into one sound.")] public AudioClip run;
        /// <summary>0 stands still, 1 turns as fast as a person can. In overdrive several times that.</summary>
        public float Speed { get; private set; }
        /// <summary>Degrees turned since the beginning.</summary>
        public float Turned { get; private set; }
        float tooth; AudioSource whirl;
        public override string Verb => "dbl.crank";
        void Whirl()
        {
            float v = run ? Mathf.InverseLerp(1.3f, 2.4f, Speed) : 0f; if (v <= 0f) { if (whirl && whirl.isPlaying) whirl.Stop(); return; }
            if (!whirl) { whirl = new GameObject("Whirl").AddComponent<AudioSource>(); whirl.transform.SetParent(transform, false); whirl.clip = run; whirl.loop = true; whirl.playOnAwake = false; whirl.spatialBlend = 1f; whirl.minDistance = 1.6f; whirl.maxDistance = 34f; whirl.dopplerLevel = 0f; } whirl.volume = 0.42f * v; whirl.pitch = Mathf.Clamp(Speed / 5f, 0.3f, 1.2f); if (!whirl.isPlaying) whirl.Play();
        }
        protected override void Work(float dt)
        {
            float to = Worked ? Pace : 0f; Speed = Mathf.MoveTowards(Speed, to, dt * Mathf.Max(1f, Speed) / (to > Speed ? start : stop)); Whirl(); if (Speed <= 0f) return; float d = Speed * full * dt; Turned += d; arm.localRotation = Quaternion.Euler(0f, 0f, -Turned); tooth += d;
            if (tooth < 45f || teeth.Length == 0) return; tooth = Mathf.Repeat(tooth, 45f); if (Speed > 1.7f && run) return; ThresholdSfx.At(teeth[Random.Range(0, teeth.Length)], FocusPoint, Mathf.Lerp(0.16f, 0.34f, Speed) * Random.Range(0.85f, 1f), 1.4f, 24f, Mathf.Lerp(0.82f, 1f, Speed) * Random.Range(0.96f, 1.04f), false);
        }
    }
}
