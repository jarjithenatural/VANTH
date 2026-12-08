using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: the sealed mechanism in the north wall. A slab carrying two great rings and a core stone.
    /// When all three lenses burn at once: the channels in the floor fill with light toward it, the rings turn
    /// against each other until their notches meet, the core sinks into the slab, and the whole seal goes down
    /// into the floor. The chamber lights come up as it falls.
    /// </summary>
    public class RelaySeal : MonoBehaviour
    {
        public Transform slab;
        public Transform ringOuter, ringInner, core;
        [Tooltip("Turns (degrees about the slab's forward) the rings make before they lock.")]
        public float outerTurn = 135f, innerTurn = -225f;
        public float coreDepth = 0.7f;
        public float sinkDepth = 21f, sinkDuration = 9f;
        [Tooltip("Floor channels from the lenses to the seal, and the seal's own seams: they fill with light in order.")]
        public Renderer[] channels = new Renderer[0];
        public Renderer coreGlow;
        public Light[] chamberLights = new Light[0];
        public float[] chamberLightTargets = new float[0];
        [Tooltip("Intensity of each chamber light before the seal opens (0 = dark until then).")]
        public float[] chamberLightBase = new float[0];
        [ColorUsage(false, true)] public Color channelOff = new Color(0.02f, 0.021f, 0.025f, 1f);
        [ColorUsage(false, true)] public Color channelOn = new Color(1.3f, 1.36f, 1.5f, 1f);

        public bool IsOpen { get; private set; }
        public bool Opening { get; private set; }
        Vector3 slabRest; Quaternion outerRest, innerRest; Vector3 coreRest;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (slab) slabRest = slab.localPosition;
            if (ringOuter) outerRest = ringOuter.localRotation;
            if (ringInner) innerRest = ringInner.localRotation;
            if (core) coreRest = core.localPosition;
            PaintChannels(0f, 0f); Lights(0f);
        }

        public void SetOpenInstant()
        {
            StopAllCoroutines();
            IsOpen = true; Opening = false;
            Pose(1f, 1f, 1f);
            PaintChannels(1f, 1f); Lights(1f);
        }

        void Pose(float rings, float coreK, float sink)
        {
            if (ringOuter) ringOuter.localRotation = outerRest * Quaternion.AngleAxis(outerTurn * rings, Vector3.forward);
            if (ringInner) ringInner.localRotation = innerRest * Quaternion.AngleAxis(innerTurn * rings, Vector3.forward);
            if (core) core.localPosition = coreRest + Vector3.forward * (coreDepth * coreK);
            if (slab) slab.localPosition = slabRest + Vector3.down * (sinkDepth * sink);
            Physics.SyncTransforms();
        }

        public IEnumerator Open()
        {
            if (IsOpen || Opening) yield break;
            Opening = true;
            Vector3 at = slab ? slab.position + Vector3.up * 9f : transform.position;

            // 1. Light runs along the channels toward the seal.
            CitadelSfx.At(CitadelSfx.Set(), at, 0.9f, 12f, 400f, 0.75f);
            CitadelSfx.At(CitadelSfx.Set(), at, 0.6f, 12f, 400f, 0.95f);
            CitadelSfx.At(CitadelSfx.Set(), at, 0.5f, 12f, 400f, 1.12f);
            for (float t = 0f; t < 2.6f; t += Time.deltaTime) { PaintChannels(t / 2.6f, t / 2.6f); yield return null; }
            PaintChannels(1f, 1f);

            // 2. The rings turn against each other and lock.
            CitadelSfx.At(CitadelSfx.Clank(), at, 0.9f, 12f, 300f, 0.45f);
            CitadelSfx.At(CitadelSfx.Grind(4.2f), at, 0.8f, 12f, 300f, 0.7f);
            int ticks = 0;
            for (float t = 0f; t < 4.2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 4.2f);
                Pose(k, 0f, 0f);
                if (ticks < 9 && t > ticks * 0.45f) { ticks++; CitadelSfx.At(CitadelSfx.Ratchet(), at, 0.7f, 10f, 200f, 0.55f); }
                yield return null;
            }
            Pose(1f, 0f, 0f);
            CitadelSfx.At(CitadelSfx.Thud(), at, 1f, 12f, 400f, 0.8f);
            yield return new WaitForSeconds(0.7f);

            // 3. The core sinks into the slab.
            for (float t = 0f; t < 1.1f; t += Time.deltaTime) { Pose(1f, Mathf.SmoothStep(0f, 1f, t / 1.1f), 0f); yield return null; }
            Pose(1f, 1f, 0f);
            CitadelSfx.At(CitadelSfx.Boom(), at, 1f, 20f, 800f);
            yield return new WaitForSeconds(0.9f);

            // 4. The seal goes down into the floor; the chamber lights come up.
            CitadelSfx.At(CitadelSfx.Grind(sinkDuration), at, 1f, 14f, 400f, 0.6f);
            for (float t = 0f; t < sinkDuration; t += Time.deltaTime)
            {
                float k = t / sinkDuration;
                float s = Mathf.SmoothStep(0f, 1f, k) + 0.002f * Mathf.Sin(t * 17f) * Mathf.Sin(k * Mathf.PI);
                Pose(1f, 1f, s);
                Lights(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.4f)));
                yield return null;
            }
            Pose(1f, 1f, 1f); Lights(1f);
            CitadelSfx.At(CitadelSfx.Thud(), at, 1f, 14f, 400f, 0.6f);
            IsOpen = true; Opening = false;
        }

        /// <summary>'run' 0..1: how far along the channels the light has come (each renderer in turn); 'core' 0..1.</summary>
        void PaintChannels(float run, float coreK)
        {
            if (mpb == null) return;
            int n = channels.Length;
            for (int i = 0; i < n; i++)
            {
                if (channels[i] == null) continue;
                float k = Mathf.Clamp01(run * (n + 2) - i * 1f) / 1f;
                channels[i].GetPropertyBlock(mpb);
                Color c = Color.Lerp(channelOff, channelOn, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k)));
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_EmissionColor", c);
                channels[i].SetPropertyBlock(mpb);
            }
            if (coreGlow != null)
            {
                coreGlow.GetPropertyBlock(mpb);
                Color c = Color.Lerp(channelOff, channelOn * 1.6f, coreK);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_EmissionColor", c);
                coreGlow.SetPropertyBlock(mpb);
            }
        }

        void Lights(float k)
        {
            for (int i = 0; i < chamberLights.Length; i++)
            {
                var l = chamberLights[i]; if (l == null) continue;
                float target = i < chamberLightTargets.Length ? chamberLightTargets[i] : 1f;
                float base0 = i < chamberLightBase.Length ? chamberLightBase[i] : 0f;
                l.intensity = Mathf.Lerp(base0, target, k); l.enabled = l.intensity > 0.005f;
            }
        }
    }
}
