using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.District
{
    /// <summary>
    /// The same freight lift car, one floor of the world higher. Its place in the scene is exactly that of the car in the Memory Station, and
    /// it keeps the light that was baked there, so the player can be handed from one car to the other without seeing it.
    /// </summary>
    public class ArrivalLift : MonoBehaviour
    {
        public Transform upper, lower; public float travel = 1.32f, seconds = 4.2f;
        public Light[] lamps = new Light[0]; public Renderer[] lampFaces = new Renderer[0]; public Transform[] shakes = new Transform[0];
        [Tooltip("The green lamp on the panel inside.")] public SignalLamp[] ready = new SignalLamp[0], dark = new SignalLamp[0];
        [Tooltip("Not a child of the world: it starts while the world is still hidden.")] public LoopSound motor;
        public AudioClip relay, brake, openClip; public AudioMixerGroup output; [Tooltip("Where the doors are heard from.")] public Vector3 doorway;
        [Header("Light baked in the station")] public Renderer[] mapped = new Renderer[0]; public Vector4[] mapPlace = new Vector4[0]; public Texture2D map, mapDirection;
        public Renderer[] probed = new Renderer[0]; [Tooltip("27 numbers for each of them: the light of the station where it hangs.")] public float[] probe = new float[0];

        /// <summary>How hard the car works: 0 rests, 1 runs, more when it starts.</summary>
        [System.NonSerialized] public float effort;
        public bool Opened { get; private set; }
        Vector3 up0, low0; Vector3[] rest; bool known;

        void Awake() { Remember(); }
        void Remember() { if (known) return; known = true; up0 = upper.localPosition; low0 = lower.localPosition; rest = new Vector3[shakes.Length]; for (int i = 0; i < rest.Length; i++) rest[i] = shakes[i].localPosition; }

        /// <summary>Puts the baked light of the station's car on this one. Again after the station has gone, because its light goes with it.</summary>
        public void Light()
        {
            if (map) { LightmapSettings.lightmapsMode = LightmapsMode.CombinedDirectional; LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = map, lightmapDir = mapDirection } }; for (int i = 0; i < mapped.Length; i++) { mapped[i].lightmapIndex = 0; mapped[i].lightmapScaleOffset = mapPlace[i]; } }
            if (probe.Length == 27 * probed.Length)
            {
                var b = new MaterialPropertyBlock(); for (int i = 0; i < probed.Length; i++) { var r = probed[i]; var sh = new SphericalHarmonicsL2(); for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) sh[c, k] = probe[i * 27 + c * 9 + k]; r.GetPropertyBlock(b); b.CopySHCoefficientArraysFrom(new[] { sh }); r.lightProbeUsage = LightProbeUsage.CustomProvided; r.SetPropertyBlock(b); }
            }
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return; Remember(); foreach (var l in ready) l.Set(true); foreach (var l in dark) l.Set(false); float amp = 0.0009f * effort;
            for (int i = 0; i < shakes.Length; i++) shakes[i].localPosition = rest[i] + new Vector3(Mathf.PerlinNoise(Time.time * 21f, i) - 0.5f, Mathf.PerlinNoise(i, Time.time * 24f) - 0.5f, 0f) * (2f * amp);
        }

        /// <summary>The last metres: it slows down, stops, settles, and the doors open.</summary>
        public IEnumerator Arrive(float slowing)
        {
            Remember(); var feel = RideFeel.On(FindAnyObjectByType<Parkour.Player.PlayerCameraController>()); float v0 = Mathf.Max(motor.volume, 0.55f), p0 = motor.volume > 0f ? motor.pitch : 1f; motor.volume = v0; motor.pitch = p0;
            for (float t = 0f; t < 1f; t += Time.deltaTime / slowing) { float k = t * t; effort = Mathf.Lerp(1f, 0.6f, t); motor.pitch = Mathf.Lerp(p0, 0.45f, k); motor.volume = v0 * (1f - 0.6f * k); if (feel) { feel.shake = 1f - 0.5f * t; feel.lift = 0.022f * Mathf.Sin(t * Mathf.PI * 0.5f); feel.speed = 1f - t; } yield return null; }
            Sound(brake, 0.9f, 0.92f); if (feel) { feel.speed = 0f; feel.shake = 0f; feel.Knock(-0.03f); }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { effort = 0.6f * (1f - t); motor.volume = v0 * 0.4f * (1f - t); yield return null; }
            effort = 0f; motor.volume = 0f; yield return new WaitForSeconds(0.9f);
            Sound(relay, 0.8f, 1f); yield return new WaitForSeconds(0.35f); Sound(openClip, 1f, 1f); var stage = DistrictStage.Instance; if (stage) stage.OpenAir(5f);
            for (float t = 0f; t < 1f;) { t += Time.deltaTime / seconds; float k = Mathf.Clamp01(t); Leaves(k * k * (3f - 2f * k)); effort = 0.4f * (1f - k); yield return null; }
            effort = 0f; Opened = true; if (feel) Destroy(feel, 1f);
        }

        void Leaves(float k) { upper.localPosition = up0 + Vector3.up * (travel * k); lower.localPosition = low0 + Vector3.down * (travel * k); }
        void Sound(AudioClip c, float v, float p) { if (!c) return; var s = ThresholdSfx.At(c, doorway, v, 2.6f, 60f, p); if (s) s.outputAudioMixerGroup = output; }
    }
}
