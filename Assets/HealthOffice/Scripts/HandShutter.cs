using System.Collections;
using UnityEngine;
using Vanth.Citadel;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>The steel shutter in the isolation corridor. Nobody has greased it for years: three heaves with both hands, and then it sticks, just high enough to go under.</summary>
    public class HandShutter : Interactable
    {
        public Transform curtain; [Tooltip("Heights after each heave (metres).")] public float[] steps = { 0.36f, 0.78f, 1.18f }; public float seconds = 0.85f; public AudioClip heave, stuck; public string id = "shutter"; [Tooltip("Already up when a journey begins again at this checkpoint or later.")] public int openFrom = 115;
        public float Height { get; private set; }
        public int Heaves { get; private set; }
        public bool Up => Heaves >= steps.Length;
        bool busy; Vector3 rest;
        void Awake() { rest = curtain.localPosition; }
        void Start() { if (HealthSave.Did(id) || HealthSave.Checkpoint >= openFrom) Free(); if (AirSystem.Instance) AirSystem.Instance.Died += Free; }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Free; }
        void Free() { if (Up) return; StopAllCoroutines(); Heaves = steps.Length; Show(steps[steps.Length - 1]); }
        void Show(float h, float tilt = 0f) { Height = h; curtain.localPosition = rest + Vector3.up * h; curtain.localRotation = Quaternion.Euler(0f, 0f, tilt); }
        public override string Verb => "act.lift";
        public override bool CanInteract(Vector3 eye) => !busy && !Up;
        public override void Interact() { if (!busy && !Up) StartCoroutine(Go()); }
        IEnumerator Go()
        {
            busy = true; float a = Height, b = steps[Heaves]; bool last = Heaves == steps.Length - 1; var at = transform.position + Vector3.up * 1.2f; ThresholdSfx.At(heave, at, 0.85f, 2.4f, 60f, 0.94f + 0.05f * Heaves);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { float k = Mathf.Sin(t * Mathf.PI * 0.5f); Show(Mathf.Lerp(a, b + (last ? 0f : 0.05f), k), Mathf.Sin(t * 9f) * 0.35f * (1f - t)); yield return null; }
            if (last) { ThresholdSfx.At(stuck, at, 0.85f, 2.4f, 60f, 0.9f); Heaves++; HealthSave.Do(id); Show(b, 0.5f); HealthHud.Tell(HealthText.T("stuck")); }
            else { for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f) { Show(Mathf.Lerp(b + 0.05f, b, t * t)); yield return null; } Heaves++; Show(b); } busy = false;
        }
    }
}
