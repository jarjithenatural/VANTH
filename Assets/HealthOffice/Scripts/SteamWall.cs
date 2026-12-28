using System.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>A burst steam pipe: the jet stands across the passage and nobody can go through it, until its wheel is turned in the machine room, where the pipe leads.</summary>
    public class SteamWall : MonoBehaviour
    {
        public ParticleSystem jet, cloud; public Collider block; public AudioClip loop; public string id = "steam.off"; [Tooltip("Already shut off when a journey begins again at this checkpoint or later.")] public int offFrom = 112; [Range(0f, 1f)] public float loud = 0.7f;
        public bool Blowing { get; private set; }
        AudioSource voice; AudioLowPassFilter dull; float told = -99f;
        void Awake()
        {
            block.enabled = false; voice = gameObject.AddComponent<AudioSource>(); voice.clip = loop; voice.loop = true; voice.playOnAwake = false; voice.spatialBlend = 1f; voice.dopplerLevel = 0f; voice.minDistance = 1.8f; voice.maxDistance = 45f; voice.rolloffMode = AudioRolloffMode.Logarithmic; dull = gameObject.AddComponent<AudioLowPassFilter>(); dull.cutoffFrequency = 16000f;
        }
        void Start() { if (HealthSave.Has(HealthSave.Flag.Pipe) && !HealthSave.Did(id) && HealthSave.Checkpoint < offFrom) Blow(); if (AirSystem.Instance) AirSystem.Instance.Died += Off; }
        void OnDestroy() { if (AirSystem.Instance) AirSystem.Instance.Died -= Off; }
        void Rate(ParticleSystem p, float r) { var e = p.emission; e.rateOverTime = r; }
        public void Blow() { if (Blowing) return; Blowing = true; block.enabled = true; Rate(jet, 130f); Rate(cloud, 22f); jet.Play(); cloud.Play(); voice.volume = loud; voice.pitch = 1f; voice.time = Random.value * loop.length * 0.9f; voice.Play(); }
        void Off() => Close();
        public void Close() { if (!Blowing) return; Blowing = false; HealthSave.Do(id); StartCoroutine(Die()); }
        IEnumerator Die()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 3.2f) { float k = (1f - t) * (1f - t); Rate(jet, 130f * k); Rate(cloud, 22f * k); voice.volume = loud * k; voice.pitch = 0.62f + 0.38f * k; if (t > 0.55f) block.enabled = false; yield return null; }
            jet.Stop(); cloud.Stop(); voice.Stop(); block.enabled = false;
        }
        void Update()
        {
            var s = HealthStage.Instance; if (!Blowing || !s || !s.Player) return; bool here = s.RoomName == "PassD" || s.RoomName == "CorrD"; dull.cutoffFrequency = Mathf.Lerp(dull.cutoffFrequency, here ? 16000f : 1400f, 1f - Mathf.Exp(-Time.deltaTime * 5f));
            if (Time.time - told > 7f && s.Player.HorizontalSpeed < 1.5f && block.bounds.SqrDistance(s.Player.transform.position + Vector3.up) < 0.30f) { told = Time.time; HealthHud.Tell(HealthText.T("hot"), 3.4f); }
        }
    }
}
