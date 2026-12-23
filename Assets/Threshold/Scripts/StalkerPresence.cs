using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Threshold
{
    /// <summary>
    /// The building feels it come: the lights near the stalker stutter (harder while it runs, a full dropout when it
    /// screams), and the loose things it passes at a run (thrown objects lying about) jump and rattle. Checked a few
    /// times a second against a cached list, never a scene search per frame; every light it touched gets its own
    /// intensity back when the creature has gone.
    /// </summary>
    public class StalkerPresence : MonoBehaviour
    {
        public Stalker stalker;
        [Tooltip("Lights closer than this stutter.")]
        public float lightRadius = 11f;
        [Tooltip("How deep the stutter goes at the creature's feet (0..1 of the light's intensity).")]
        [Range(0, 1)] public float depth = 0.85f;
        [Tooltip("Loose objects closer than this rattle when it runs past.")]
        public float rattleRadius = 3.5f;
        public float rattleSpeed = 5f;
        [Tooltip("Re-scan for lights this often (s); 0 = only at start.")]
        public float rescan = 0f;

        class Lit { public Light light; public float baseIntensity; public float seed; public bool touched; }
        readonly List<Lit> lights = new List<Lit>();
        readonly List<Lit> near = new List<Lit>();
        float nextCheck, nextScan, dropoutUntil, nextRattle;

        public int Flickering => near.Count;
        public int Rattles { get; private set; }

        void OnEnable()
        {
            if (stalker == null) stalker = GetComponent<Stalker>();
            if (stalker) stalker.Spotted += Dropout;
            Scan();
        }

        void OnDisable()
        {
            if (stalker) stalker.Spotted -= Dropout;
            foreach (var l in lights) Restore(l);
            near.Clear();
        }

        void Dropout() => dropoutUntil = Time.time + 0.45f;

        void Scan()
        {
            foreach (var l in lights) Restore(l);
            lights.Clear(); near.Clear();
            foreach (var li in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (li.type == LightType.Directional || li.lightmapBakeType == LightmapBakeType.Baked) continue;
                lights.Add(new Lit { light = li, baseIntensity = li.intensity, seed = Random.value * 100f });
            }
            nextScan = rescan > 0f ? Time.time + rescan : float.MaxValue;
        }

        static void Restore(Lit l) { if (l.touched && l.light) l.light.intensity = l.baseIntensity; l.touched = false; }

        void Update()
        {
            if (!stalker) return;
            if (Time.time > nextScan) Scan();
            Vector3 p = stalker.body ? stalker.body.ContactPosition : stalker.transform.position;   // where the body is (up a wall, under a lintel)
            float speed = stalker.Speed;

            if (Time.time > nextCheck)
            {
                nextCheck = Time.time + 0.25f;
                float r2 = lightRadius * lightRadius;
                for (int i = near.Count - 1; i >= 0; i--)
                    if (!near[i].light || (near[i].light.transform.position - p).sqrMagnitude > r2) { Restore(near[i]); near.RemoveAt(i); }
                foreach (var l in lights)
                    if (l.light && !near.Contains(l) && (l.light.transform.position - p).sqrMagnitude <= r2) near.Add(l);

                // the things it runs past jump
                if (speed > rattleSpeed && Time.time > nextRattle)
                    foreach (var t in Throwable.All)
                        if (t && !t.Held && (t.transform.position - p).sqrMagnitude < rattleRadius * rattleRadius) { t.Jolt(Mathf.Clamp01(speed / 14f)); Rattles++; nextRattle = Time.time + 0.4f; break; }
            }

            bool asleep = stalker.CurrentMode == Stalker.Mode.Dormant;
            float agitation = Mathf.Clamp01(0.35f + speed / 10f) * (asleep ? 0.4f : 1f);
            bool drop = Time.time < dropoutUntil;
            float t0 = Time.time;
            foreach (var l in near)
            {
                if (!l.light) continue;
                float d = Vector3.Distance(l.light.transform.position, p);
                float close = 1f - Mathf.Clamp01(d / lightRadius);
                // a stutter: mostly steady with sharp dips, faster when it is agitated
                float n = Mathf.PerlinNoise(l.seed, t0 * Mathf.Lerp(3f, 16f, agitation));
                float dip = Mathf.Clamp01((0.62f - n) * 4f);
                float k = drop && close > 0.2f ? 0.03f : 1f - depth * close * close * agitation * dip;
                l.light.intensity = l.baseIntensity * k;
                l.touched = true;
            }
        }
    }
}
