using UnityEngine;
using Vanth.Audio;
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// The sound of going inside. The outdoor wind (VanthAudio) fades out across the entrance; a low beating
    /// drone and the reverberation of enormous stone rooms take over. Now and then something very far away in
    /// the structure settles. Nothing here is a scare: it is the building being alive.
    /// </summary>
    public class CitadelAmbience : MonoBehaviour
    {
        public Transform listener;
        [Tooltip("Z where the wind starts to fade (outside) and where it is gone (inside).")]
        public float outsideZ = -8f, insideZ = 70f;
        public float droneVolume = 0.34f;
        [Tooltip("Seconds between far booms (random in range).")]
        public Vector2 boomEvery = new Vector2(28f, 70f);
        public Bounds boomArea = new Bounds(new Vector3(0f, 40f, 320f), new Vector3(400f, 200f, 500f));
        [Tooltip("Below this height (the descent) the drone deepens and the world closes in.")]
        public float descentTop = -16f, descentBottom = -136f;
        [Tooltip("E2: recorded far sounds of the structure (CC0, Assets/Audio/Dread/CREDITS.md), mixed in with the synthesized boom. Empty: the boom only.")]
        public AudioClip[] farClips = new AudioClip[0];
        [Range(0, 1)] public float farClipShare = 0.6f;

        AudioSource drone;
        float nextBoom, droneLevel;
        int lastFar = -1;

        public float Inside { get; private set; }

        void Start()
        {
            drone = gameObject.AddComponent<AudioSource>();
            drone.clip = CitadelSfx.Drone();
            drone.loop = true; drone.spatialBlend = 0f; drone.volume = 0f; drone.playOnAwake = false;
            drone.Play();
            nextBoom = Time.time + Random.Range(10f, 20f);
        }

        void Update()
        {
            if (listener == null) { var c = Camera.main; if (c) listener = c.transform; }
            if (listener == null) return;
            Vector3 p = listener.position;
            Inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outsideZ, insideZ, p.z));
            float descent = Mathf.Clamp01(Mathf.InverseLerp(descentTop, descentBottom, p.y)) * (p.z > 470f ? 1f : 0f);

            var sound = VanthAudio.Instance;
            if (sound)
            {
                sound.windScale = Mathf.Lerp(1f, 0f, Inside);
                sound.droneScale = Mathf.Lerp(1f, 0.35f, Inside) * VanthDread.BedGain;
            }
            var flow = GameFlow.Instance;
            float pause = flow != null && flow.Current == GameFlow.State.Paused ? 0.35f : 1f;
            droneLevel = Mathf.MoveTowards(droneLevel, droneVolume * Inside * pause * (1f + 0.6f * descent), Time.unscaledDeltaTime * 0.15f);
            drone.volume = droneLevel * VanthDread.BedGain;     // the dread director may hush the building (1 = as designed)
            drone.pitch = Mathf.Lerp(1f, 0.82f, descent);

            if (Time.time > nextBoom && Inside > 0.5f && !VanthDread.HoldAmbient)
            {
                nextBoom = Time.time + Random.Range(boomEvery.x, boomEvery.y);
                Vector3 at = boomArea.center + Vector3.Scale(boomArea.extents, new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
                FarSound(at, p);
            }
        }

        /// <summary>E2: something far off in the structure: the synthesized boom or one of the recorded far sounds,
        /// darker the farther it is (the stone between eats the top).</summary>
        void FarSound(Vector3 at, Vector3 listener)
        {
            AudioClip clip = CitadelSfx.Boom();
            float vol = Random.Range(0.35f, 0.6f), pitch = Random.Range(0.7f, 1f);
            if (farClips != null && farClips.Length > 0 && Random.value < farClipShare)
            {
                int i = Random.Range(0, farClips.Length);
                if (farClips.Length > 1 && i == lastFar) i = (i + 1) % farClips.Length;
                lastFar = i;
                if (farClips[i] != null) { clip = farClips[i]; pitch = Random.Range(0.6f, 0.85f); }
            }
            var s = CitadelSfx.At(clip, at, vol, 60f, 700f, pitch);
            if (s != null)
                s.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency =
                    Mathf.Lerp(2500f, 500f, Mathf.InverseLerp(60f, 400f, Vector3.Distance(at, listener)));
            VanthDread.NoteAmbientEvent();
        }
    }
}
