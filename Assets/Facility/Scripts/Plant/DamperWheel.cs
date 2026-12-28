using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The damper over the blower. It is turned from one end to the other; the slide on the column shows how far.</summary>
    public class DamperWheel : HandWork
    {
        public Transform wheel, slide, blade; public Vector3 slideOpen, slideShut; public float seconds = 3.4f; public AudioClip[] turn = new AudioClip[0]; public AudioClip end; [SerializeField] float gap = 1f;
        /// <summary>1 open, 0 shut.</summary>
        public float Gap => gap; bool closing = true; float a, step; public override string Verb => closing ? "pla.shut" : "pla.open"; protected override void Begin() { if (gap <= 0f) closing = false; else if (gap >= 1f) closing = true; }
        protected override void End() { if (gap < 0.03f) { gap = 0f; closing = false; } else if (gap > 0.97f) { gap = 1f; closing = true; } }
        void Start() => Show();
        protected override void Work(float dt, bool on)
        {
            if (!on) return; float was = gap; gap = Mathf.MoveTowards(gap, closing ? 0f : 1f, dt / seconds); if (gap == was) return; a += (gap - was) * 900f; step += dt; if (step > 0.42f && turn.Length > 0) { step = 0f; ThresholdSfx.At(turn[Random.Range(0, turn.Length)], FocusPoint, Random.Range(0.18f, 0.27f), 1.4f, 26f, Random.Range(1.0f, 1.12f)); } if ((gap <= 0f || gap >= 1f) && end) ThresholdSfx.At(end, blade ? blade.position : FocusPoint, 0.6f, 4f, 50f); Show();
        }
        void Show() { wheel.localRotation = Quaternion.Euler(0f, a, 0f); slide.localPosition = Vector3.Lerp(slideShut, slideOpen, gap); if (blade) blade.localRotation = Quaternion.Euler(80f * gap, 0f, 0f); }
    }
}
