using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// FRAGMENT THREE's way. One wall panel in a long repeating row is out of rhythm: it stands a little
    /// proud and a little low, and air breathes through its seam. Pressed, it sinks and slides into the wall.
    /// </summary>
    public class HiddenPanel : Interactable
    {
        public Vector3 sink = new Vector3(-0.45f, 0f, 0f);
        public Vector3 slide = new Vector3(0f, 0f, 5.6f);
        public ParticleSystem seamDust;
        public AudioSource airLoop;
        public bool Open { get; private set; }
        public event Action Opened;
        bool moving;
        Vector3 rest;

        void Awake()
        {
            rest = transform.position;
            // The breath of air through the seam: the only sound that tells this panel from the others.
            if (airLoop != null && airLoop.clip == null)
            {
                airLoop.clip = CitadelSfx.Air();
                airLoop.loop = true;
                airLoop.Play();
            }
        }

        public override string Verb => "act.press";
        public override bool CanInteract(Vector3 eye) => !Open && !moving;
        public override void Interact() { if (!Open && !moving) StartCoroutine(Run()); }

        public void SetOpenInstant()
        {
            Open = true;
            transform.position = rest + sink + slide;
            if (seamDust) seamDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (airLoop) airLoop.volume *= 0.4f;
            Physics.SyncTransforms();
        }

        IEnumerator Run()
        {
            moving = true;
            CitadelSfx.At(CitadelSfx.Clank(), FocusPoint, 0.6f, 4f, 80f, 0.45f);
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                transform.position = rest + sink * Mathf.SmoothStep(0f, 1f, t / 0.8f);
                Physics.SyncTransforms();
                yield return null;
            }
            CitadelSfx.At(CitadelSfx.Grind(3.2f), transform.position, 0.8f, 6f, 160f, 1.25f);
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                transform.position = rest + sink + slide * Mathf.SmoothStep(0f, 1f, t / 3.2f);
                Physics.SyncTransforms();
                yield return null;
            }
            transform.position = rest + sink + slide;
            Physics.SyncTransforms();
            if (seamDust) seamDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (airLoop) airLoop.volume *= 0.4f;
            Open = true;
            moving = false;
            Opened?.Invoke();
        }
    }

}
