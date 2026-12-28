using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>The front pane of a fume cupboard that stands open: it is pulled down by hand and stays where it is let go.</summary>
    public class SashPull : HandWork
    {
        public Transform sash; [Tooltip("Its height when shut (metres).")] public float shut = 0.935f; public AudioClip[] slide = new AudioClip[0]; public AudioClip seat; float next; int n;
        public bool Down => sash.localPosition.y <= shut + 0.002f; protected override bool Usable => !Down;
        protected override void Work(float dt, bool on)
        {
            if (!on) return; var p = sash.localPosition; p.y = Mathf.MoveTowards(p.y, shut, dt * 0.20f); sash.localPosition = p;
            if ((next -= dt) <= 0f && slide.Length > 0) { next = 0.34f; ThresholdSfx.At(slide[n++ % slide.Length], FocusPoint, 0.22f, 1.2f, 18f, 1.25f); } if (Down && seat) ThresholdSfx.At(seat, FocusPoint, 0.4f, 1.4f, 24f, 1.2f);
        }
    }
}
