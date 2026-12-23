using System.Collections.Generic;
using UnityEngine;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// A loose piece of iron (a bolt, a pipe stub, a bracket) lying on the stone. Pick it up, and throw it (ThrowHand)
    /// to make a sound somewhere else: it clanks where it lands, louder the harder it hits and louder on iron, and the
    /// sound goes on the noise bus like any other. The stalker hears where it fell (not who threw it), goes there, and
    /// gets down over it. At rest it is a trigger, so it never trips the player's feet.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Throwable : Interactable
    {
        public static new readonly List<Throwable> All = new List<Throwable>();

        [Tooltip("Metres the clank carries per m/s of impact, between min and max.")]
        public float radiusPerSpeed = 2.6f, minRadius = 10f, maxRadius = 38f;
        [Tooltip("The sound it makes (one is picked per hit); synthesized iron when empty.")]
        public AudioClip[] hitClips = new AudioClip[0];

        public bool Held { get; private set; }
        public bool Flying { get; private set; }
        public float LastHitTime { get; private set; } = -99f;
        public int Hits { get; private set; }

        Rigidbody rb; Collider col; float restTimer, hitReady;

        void Awake() { rb = GetComponent<Rigidbody>(); col = GetComponentInChildren<Collider>(); Settle(); }
        protected override void OnEnable() { base.OnEnable(); if (!All.Contains(this)) All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); }

        public static Throwable Near(Vector3 p, float radius)
        {
            Throwable best = null; float bd = radius * radius;
            foreach (var t in All) { if (t == null || t.Held) continue; float d = (t.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = t; } }
            return best;
        }

        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => !Held && !Flying && ThrowHand.Instance != null && ThrowHand.Instance.Held == null && HideProp.Occupied == null;
        public override void Interact() { if (CanInteract(Vector3.zero)) ThrowHand.Instance.Hold(this); }

        public void PickedUp(Transform hand)
        {
            Held = true; Flying = false;
            rb.isKinematic = true; if (col) col.enabled = false;
            transform.SetParent(hand, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.Euler(20f, -30f, 70f);
            ThresholdSfx.At(ThresholdSfx.MetalStep(1), transform.position, 0.08f, 1f, 8f, 1.6f);
        }

        public void Thrown(Vector3 velocity, Vector3 spin)
        {
            transform.SetParent(null, true);
            Held = false; Flying = true; restTimer = 0f; hitReady = Time.time + 0.08f;
            if (col) { col.enabled = true; col.isTrigger = false; }
            rb.isKinematic = false;
            rb.linearVelocity = velocity; rb.angularVelocity = spin;
        }

        /// <summary>Something heavy ran past: it jumps a little and rattles on the stone (no noise for the AI: it is the creature's own).</summary>
        public void Jolt(float strength)
        {
            if (Held || Flying || joltT > 0f) return;
            ThresholdSfx.At(ThresholdSfx.Rattle(), transform.position, 0.15f + 0.3f * strength, 2f, 30f, Random.Range(0.85f, 1.2f));
            transform.rotation = Quaternion.AngleAxis(Random.Range(-12f, 12f) * strength, Random.onUnitSphere) * transform.rotation;
            joltT = 0.18f; joltH = 0.04f + 0.06f * strength; joltBase = transform.position;
        }
        float joltT, joltH; Vector3 joltBase;

        void Update()
        {
            if (joltT <= 0f) return;
            joltT -= Time.deltaTime;
            float u = Mathf.Clamp01(1f - joltT / 0.18f);
            transform.position = joltBase + Vector3.up * joltH * Mathf.Sin(u * Mathf.PI);
            if (joltT <= 0f) transform.position = joltBase;
        }

        void FixedUpdate()
        {
            if (!Flying) return;
            if (rb.linearVelocity.sqrMagnitude < 0.04f && rb.angularVelocity.sqrMagnitude < 0.25f) { restTimer += Time.fixedDeltaTime; if (restTimer > 0.4f) Settle(); }
            else restTimer = 0f;
            if (transform.position.y < -50f) Settle();
        }

        void Settle()
        {
            Flying = false;
            if (rb) { if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.isKinematic = true; }
            if (col) { col.enabled = true; col.isTrigger = true; }
        }

        void OnCollisionEnter(Collision c)
        {
            if (!Flying || Time.time < hitReady) return;
            float v = c.relativeVelocity.magnitude;
            if (v < 1.2f) return;
            hitReady = Time.time + 0.12f; Hits++; LastHitTime = Time.time;
            var ac = c.collider.GetComponentInParent<SurfaceAcoustics>();
            float loud = ac ? ac.loudness : 1f;
            float radius = Mathf.Clamp(v * radiusPerSpeed, minRadius, maxRadius) * loud * (Hits > 1 ? 0.6f : 1f);
            AudioClip clip = hitClips != null && hitClips.Length > 0 ? hitClips[Random.Range(0, hitClips.Length)] : ThresholdSfx.MetalStep(Random.Range(0, 4));
            ThresholdSfx.At(clip, transform.position, Mathf.Clamp01(0.25f + v * 0.06f), 3f, 70f, Random.Range(0.9f, 1.25f));
            Noise.Emit(transform.position, radius, NoiseKind.Object, false);
        }
    }
}
