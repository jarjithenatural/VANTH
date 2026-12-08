using UnityEngine;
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

        AudioSource drone;
        float nextBoom;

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
                sound.droneScale = Mathf.Lerp(1f, 0.35f, Inside);
            }
            var flow = GameFlow.Instance;
            float pause = flow != null && flow.Current == GameFlow.State.Paused ? 0.35f : 1f;
            drone.volume = Mathf.MoveTowards(drone.volume, droneVolume * Inside * pause * (1f + 0.6f * descent), Time.unscaledDeltaTime * 0.15f);
            drone.pitch = Mathf.Lerp(1f, 0.82f, descent);

            if (Time.time > nextBoom && Inside > 0.5f)
            {
                nextBoom = Time.time + Random.Range(boomEvery.x, boomEvery.y);
                Vector3 at = boomArea.center + Vector3.Scale(boomArea.extents, new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
                CitadelSfx.At(CitadelSfx.Boom(), at, Random.Range(0.35f, 0.6f), 60f, 700f, Random.Range(0.7f, 1f));
            }
        }
    }
}
