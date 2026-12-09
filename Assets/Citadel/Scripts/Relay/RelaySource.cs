using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: the white light at the centre of the chamber, in a lantern of stone and iron on its
    /// pedestal. Its lens is closed by a heavy iron shutter; opened, the light that has burned inside all along
    /// leaves through the lens in one straight beam.
    /// </summary>
    public class RelaySource : Interactable
    {
        [Tooltip("Where the beam leaves the lens; its forward is the beam's direction.")]
        public Transform emitter;
        [Tooltip("Hinged at its top edge: it swings up and back to open.")]
        public Transform shutter;
        public Vector3 shutterAxis = Vector3.right;
        public float shutterOpenAngle = -112f;
        public Renderer core;
        public Light coreLight;
        [ColorUsage(false, true)] public Color coreOff = new Color(0.35f, 0.36f, 0.4f, 1f);
        [ColorUsage(false, true)] public Color coreOn = new Color(5f, 5.2f, 5.6f, 1f);
        public float coreLightIntensity = 6f;

        public bool On { get; private set; }
        /// <summary>0..1: how far the light has come up (the beam fades in with it).</summary>
        public float Level { get; private set; }
        public event Action Restored;
        bool opening;
        AudioSource hum;
        MaterialPropertyBlock mpb;

        void Awake() { mpb = new MaterialPropertyBlock(); Paint(0f); }

        public override string Verb => "act.open";
        [Tooltip("Off for a light that is never opened by hand (the Lantern Well's conduit wakes when the seal opens).")]
        public bool interactive = true;
        public override bool CanInteract(Vector3 eye) => interactive && !On && !opening;
        /// <summary>Wake the light without a hand on it (same shutter, same slow fill).</summary>
        public void Kindle() { if (!On && !opening) StartCoroutine(Open()); }
        public override void Interact() { if (interactive && !On && !opening) StartCoroutine(Open()); }

        public void SetOnInstant()
        {
            StopAllCoroutines();
            On = true; opening = false; Level = 1f;
            if (shutter != null) shutter.localRotation = Quaternion.AngleAxis(shutterOpenAngle, shutterAxis);
            Paint(1f);
            StartHum(1f);
        }

        IEnumerator Open()
        {
            opening = true;
            Vector3 at = FocusPoint;
            CitadelSfx.At(CitadelSfx.Clank(), at, 0.8f, 6f, 160f, 0.7f);
            yield return new WaitForSeconds(0.35f);
            CitadelSfx.At(CitadelSfx.Grind(2.4f), at, 0.6f, 6f, 140f, 1.4f);
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.4f);
                if (shutter != null) shutter.localRotation = Quaternion.AngleAxis(shutterOpenAngle * k, shutterAxis);
                yield return null;
            }
            if (shutter != null) shutter.localRotation = Quaternion.AngleAxis(shutterOpenAngle, shutterAxis);
            CitadelSfx.At(CitadelSfx.Thud(), at, 0.6f, 6f, 160f, 1.6f);
            On = true; opening = false;
            Restored?.Invoke();
            StartHum(0f);
            CitadelSfx.At(CitadelSfx.Set(), at, 0.6f, 8f, 300f, 0.5f);
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                Level = Mathf.SmoothStep(0f, 1f, t / 1.6f);
                Paint(Level);
                if (hum) hum.volume = 0.22f * Level;
                yield return null;
            }
            Level = 1f; Paint(1f);
            if (hum) hum.volume = 0.22f;
        }

        void StartHum(float volume)
        {
            if (hum != null) { hum.volume = 0.22f * Mathf.Max(volume, 0f); return; }
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = CitadelSfx.Hum(); hum.loop = true; hum.volume = 0.22f * volume;
            hum.spatialBlend = 1f; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 4f; hum.maxDistance = 60f; hum.dopplerLevel = 0f;
            hum.Play();
        }

        void Paint(float k)
        {
            if (core != null)
            {
                core.GetPropertyBlock(mpb);
                Color c = Color.Lerp(coreOff, coreOn, k);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_EmissionColor", c);
                core.SetPropertyBlock(mpb);
            }
            if (coreLight != null) { coreLight.intensity = coreLightIntensity * k; coreLight.enabled = k > 0.01f; }
        }
    }
}
