using System;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// Architecture that answers light. What wakes it is a lens (full light, the right way) or a piece of lumen
    /// stone (any light). Two kinds, and they never look alike:
    ///  - WHILE LIT: made of pale lumen stone, or hung from chains. It is only whole, or only still, while the
    ///    light keeps reaching it, and lets go a little after the light leaves (a shiver first).
    ///  - ONCE: dark stone moved by a mechanism. When it wakes it grinds into place, its keystone fills with
    ///    light, and it stays there for good (and is saved).
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public abstract class LightStructure : MonoBehaviour
    {
        public enum Hold { WhileLit, Once }
        public Hold hold = Hold.WhileLit;
        [Tooltip("Woken by this lens (full light passing it the right way)...")]
        public RelayReceiver ring;
        [Tooltip("...or by this lumen stone (any light).")]
        public RelayLumen lumen;
        [Tooltip("Light must reach it this long before it wakes.")]
        public float wakeDelay = 0.6f;
        [Tooltip("While-lit structures hold on this long after the light leaves (they shiver meanwhile).")]
        public float graceTime = 1.6f;
        [Tooltip("Once structures: the keystone that fills with light when it is set for good.")]
        public Renderer keystone;
        [ColorUsage(false, true)] public Color keystoneOff = new Color(0.02f, 0.021f, 0.025f, 1f);
        [ColorUsage(false, true)] public Color keystoneOn = new Color(1.3f, 1.36f, 1.5f, 1f);

        /// <summary>Is it (logically) awake: whole, steady, open.</summary>
        public bool Active { get; private set; }
        /// <summary>Lit now but still within its grace: shiver.</summary>
        public bool Fading { get; private set; }
        public bool Latched { get; private set; }
        public event Action Woke;

        float litFor, darkFor;
        MaterialPropertyBlock kmpb;
        float keyK;

        public bool Triggered => ring != null ? ring.Current == RelayReceiver.State.Lit : lumen != null && lumen.Lit;

        protected virtual void Awake() { kmpb = new MaterialPropertyBlock(); PaintKey(0f); }

        /// <summary>Restoring a save: a once-structure already set.</summary>
        public void SetLatchedInstant()
        {
            Latched = true; Active = true; Fading = false;
            keyK = 1f; PaintKey(1f);
            Snap(true);
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            bool lit = Triggered;
            if (lit) { litFor += dt; darkFor = 0f; } else { darkFor += dt; litFor = 0f; }

            if (hold == Hold.Once)
            {
                if (!Latched && litFor >= wakeDelay) { Latched = true; Active = true; OnWake(); Woke?.Invoke(); }
                Fading = false;
            }
            else
            {
                bool was = Active;
                if (!Active && litFor >= wakeDelay) Active = true;
                else if (Active && darkFor >= graceTime) Active = false;
                Fading = Active && !lit && darkFor > 0.05f;
                if (Active && !was) { OnWake(); Woke?.Invoke(); }
                else if (!Active && was) OnSleep();
            }
            if (keystone != null) { keyK = Mathf.MoveTowards(keyK, Latched ? 1f : 0f, dt / 2.5f); PaintKey(keyK); }
            Tick(Active, dt);
        }

        void PaintKey(float k)
        {
            if (keystone == null || kmpb == null) return;
            keystone.GetPropertyBlock(kmpb);
            var c = Color.Lerp(keystoneOff, keystoneOn, Mathf.SmoothStep(0f, 1f, k));
            kmpb.SetColor("_BaseColor", c); kmpb.SetColor("_EmissionColor", c);
            keystone.SetPropertyBlock(kmpb);
        }

        protected abstract void Tick(bool active, float dt);
        protected virtual void Snap(bool active) { }
        protected virtual void OnWake() { }
        protected virtual void OnSleep() { }
    }
}
