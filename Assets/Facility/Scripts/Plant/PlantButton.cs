using System;
using UnityEngine;
using UnityEngine.Events;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>Something that is pressed once: a button, a latch, a tag that is taken.</summary>
    public class PlantButton : Interactable
    {
        public string verb = "pla.close"; public Transform cap; public Vector3 travel = new Vector3(0f, 0f, -0.006f); public AudioClip click; public UnityEvent pressed = new UnityEvent(); public float again = 0.35f; float t = -9f; Vector3 rest;
        public override string Verb => verb; public Func<bool> Can; public override bool CanInteract(Vector3 eye) => Time.time - t > again && (Can == null || Can());
        void Awake() { if (cap) rest = cap.localPosition; }
        public override void Interact() { t = Time.time; PlantStage.Busy(); if (click) ThresholdSfx.At(click, FocusPoint, 0.42f, 1.2f, 20f); pressed.Invoke(); }
        void Update() { if (cap) { float u = Mathf.Clamp01((Time.time - t) / 0.28f); cap.localPosition = rest + travel * Mathf.Sin(Mathf.PI * u); } }
    }
}
