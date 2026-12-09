using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// ONCE: an old counterweighted lift. Dark, its deck rests at the foot and goes nowhere. When it wakes (its
    /// keystone fills) it starts to work and never stops: up, a pause, down, a pause, carrying whoever rides it.
    /// </summary>
    public class LiftStructure : LightStructure
    {
        public MovingPlatform deck;
        public Vector3 travel = new Vector3(0f, 10f, 0f);
        public float travelTime = 7f, pause = 2.5f;
        Vector3 bottom; Quaternion rot; float t = -1f; bool wasMoving;

        protected override void Awake()
        {
            base.Awake();
            bottom = deck.transform.position; rot = deck.transform.rotation;
            deck.Drive(bottom, rot);
        }

        protected override void Snap(bool active) { t = active ? 0f : -1f; }
        protected override void OnWake() { t = 0f; CitadelSfx.At(CitadelSfx.Clank(), bottom, 0.7f, 8f, 200f, 0.55f); }

        protected override void Tick(bool active, float dt)
        {
            if (t < 0f) { deck.Drive(bottom, rot); return; }
            t += dt;
            float leg = Mathf.Max(0.1f, travelTime), cycle = 2f * (leg + pause), c = Mathf.Repeat(t, cycle), k;
            if (c < pause) k = 0f;
            else if (c < pause + leg) k = Mathf.SmoothStep(0f, 1f, (c - pause) / leg);
            else if (c < 2f * pause + leg) k = 1f;
            else k = 1f - Mathf.SmoothStep(0f, 1f, (c - 2f * pause - leg) / leg);
            bool moving = k > 0f && k < 1f;
            if (moving && !wasMoving) CitadelSfx.At(CitadelSfx.Grind(leg), deck.transform.position, 0.45f, 6f, 120f, 0.7f);
            if (!moving && wasMoving) CitadelSfx.At(CitadelSfx.Thud(), deck.transform.position, 0.5f, 6f, 120f, 1.1f);
            wasMoving = moving;
            deck.Drive(bottom + travel * k, rot);
        }

        /// <summary>0 at the foot, 1 at the head.</summary>
        public float Height => deck == null ? 0f : Vector3.Dot(deck.transform.position - bottom, travel.normalized) / Mathf.Max(0.01f, travel.magnitude);
    }
}
