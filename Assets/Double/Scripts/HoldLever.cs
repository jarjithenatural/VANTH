using UnityEngine;
using Vanth.Threshold;

namespace Vanth.TheDouble
{
    /// <summary>A lever with a spring. It is down only as long as a hand holds it there.</summary>
    public class HoldLever : Workable
    {
        public Transform arm; [Tooltip("Degrees.")] public float throwAngle = 58f; [Tooltip("Seconds to pull it down, and for the spring to bring it back.")] public float pull = 0.26f, back = 0.20f; public AudioClip down, up;
        float a, quiet; bool wasDown;
        public override string Verb => "dbl.lever";
        /// <summary>Pulled all the way: it makes contact.</summary>
        public bool Down => a > 0.85f;
        protected override void Work(float dt)
        {
            a = Mathf.MoveTowards(a, Worked ? 1f : 0f, dt * Pace / (Worked ? pull : back)); quiet -= dt; arm.localRotation = Quaternion.Euler(Mathf.SmoothStep(0f, throwAngle, a), 0f, 0f);
            if (Down != wasDown) { wasDown = Down; var c = wasDown ? down : up; if (c && quiet <= 0f) { quiet = Pace > 1.5f ? 0.12f : 0f; ThresholdSfx.At(c, FocusPoint, wasDown ? 0.55f : 0.40f, 1.4f, 26f, Random.Range(0.96f, 1.04f)); } }
        }
    }
}
