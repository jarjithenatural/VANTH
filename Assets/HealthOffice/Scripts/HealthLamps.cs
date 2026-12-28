using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// Every lamp of the building at runtime. The light itself is baked with all lamps burning. What is left of it at each place is kept in a small plan of
    /// the building (25 cm a point) that the surfaces read (HealthSurface.shader): each point follows the lamps of its own room, the near ones most.
    /// So a lamp can go out, flicker or dim, and its light goes with it, without a single real light. Lamps burn lower in a wing without air.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class HealthLamps : MonoBehaviour
    {
        const float Step = 0.25f, X0 = 2f, Y0 = -22f; const int W = 336, H = 168;
        public static HealthLamps Instance { get; private set; }
        public HealthLamp[] lamps = new HealthLamp[0];
        [Tooltip("What is left of a lamp in a wing without air.")] public float low = 0.62f; [Tooltip("The same after the blower has died.")] public float last = 0.45f;
        public AudioClip die, strike;
        /// <summary>How many went out by themselves (for tests).</summary>
        public int Deaths { get; private set; }
        /// <summary>0..1 for a whole room (used for the sound of the place).</summary>
        public float RoomLevel(int room) => mean[room];
        class Area { public int[] at; public float[] weight; public List<HealthLamp> lamps = new List<HealthLamp>(); public float sum; public bool dirty = true; }
        Area[] areas; float[] mean; Texture2D map; NativeArray<ushort> px; MaterialPropertyBlock block; bool changed;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Map = Shader.PropertyToID("_HealthLamps"), Box = Shader.PropertyToID("_HealthLampsBox");

        void Awake()
        {
            Instance = this; block = new MaterialPropertyBlock(); var rooms = GetComponentInParent<HealthStage>().rooms; areas = new Area[rooms.Length]; mean = new float[rooms.Length]; for (int i = 0; i < areas.Length; i++) { areas[i] = new Area(); mean[i] = 1f; }
            foreach (var l in lamps) if (l) { areas[l.room].lamps.Add(l); l.Level = l.dead ? 0f : 1f; l.next = Random.Range(6f, 25f); }
            map = new Texture2D(W, H, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "HealthLamps" }; px = map.GetRawTextureData<ushort>();
            var lists = new List<int>[rooms.Length]; for (int i = 0; i < lists.Length; i++) lists[i] = new List<int>();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { var p = new Vector2(X0 + (x + 0.5f) * Step, Y0 + (y + 0.5f) * Step); int best = 0; float d = 1e9f; for (int r = 0; r < rooms.Length; r++) { float a = rooms[r].Away(p); if (a < d) { d = a; best = r; } } lists[best].Add(y * W + x); }
            for (int r = 0; r < areas.Length; r++)
            {
                var a = areas[r]; a.at = lists[r].ToArray(); a.lamps.RemoveAll(l => l.dead); int n = a.lamps.Count; a.weight = new float[a.at.Length * n]; foreach (var l in a.lamps) a.sum += l.power;
                for (int i = 0; i < a.at.Length; i++) { var p = new Vector2(X0 + (a.at[i] % W + 0.5f) * Step, Y0 + (a.at[i] / W + 0.5f) * Step); float sum = 1e-5f; for (int k = 0; k < n; k++) { var l = a.lamps[k]; var q = HealthStage.Plan(l.transform.position); float drop = l.transform.position.y - 0.9f; float w = l.power / ((q - p).sqrMagnitude + drop * drop + 0.6f); a.weight[i * n + k] = w; sum += w; } for (int k = 0; k < n; k++) a.weight[i * n + k] /= sum; }
            }
        }
        void OnEnable() { Shader.SetGlobalTexture(Map, map); Shader.SetGlobalVector(Box, BoxNow); Step0(); }
        // the plan is turned by half a turn: a place in the world has to be read backwards
        static Vector4 BoxNow => new Vector4(HealthStage.OriginX - X0, HealthStage.OriginZ - Y0, -1f / (W * Step), -1f / (H * Step));
        void OnDisable() { Shader.SetGlobalVector(Box, Vector4.zero); }
        void OnDestroy() { if (Instance == this) Instance = null; if (map) Destroy(map); }
        void Step0() { foreach (var a in areas) a.dirty = true; changed = true; }

        /// <summary>A lamp dips and comes back.</summary>
        public void Dip(HealthLamp l, float to, float seconds) { if (!l || l.dead || l.Killed) return; l.dip = Mathf.Min(l.dip, to); l.dipBack = (1f - to) / Mathf.Max(0.05f, seconds); }
        public void DipWing(int wing, float to, float seconds) { foreach (var l in lamps) if (l && l.wing == wing) Dip(l, to * Random.Range(0.8f, 1.2f), seconds * Random.Range(0.7f, 1.4f)); }
        /// <summary>A lamp goes out for good: a last flare, a dull knock in the glass, dark.</summary>
        public void Kill(HealthLamp l, bool heard = true, float loud = 0.75f) { if (!l || l.dead || l.Killed) return; l.Killed = true; Deaths++; if (heard) ThresholdSfx.At(die, l.transform.position, loud, 2f, 45f, Random.Range(0.92f, 1.08f)); }
        /// <summary>How many still burn in a room.</summary>
        public int Burning(int room) { int n = 0; foreach (var l in areas[room].lamps) if (!l.Killed) n++; return n; }
        public HealthLamp Nearest(Vector3 at, int room, float within = 99f) { HealthLamp best = null; foreach (var l in areas[room].lamps) { if (l.Killed) continue; var d = l.transform.position - at; d.y = 0f; if (d.magnitude < within) { within = d.magnitude; best = l; } } return best; }
        /// <summary>The nearest burning lamp the player cannot see, or null.</summary>
        public HealthLamp Behind(Transform eye, int room, float from, float to) { HealthLamp best = null; foreach (var l in areas[room].lamps) { if (l.Killed) continue; var d = l.transform.position - eye.position; d.y = 0f; if (d.magnitude > from && d.magnitude < to && Vector3.Dot(d.normalized, Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized) < -0.35f) { to = d.magnitude; best = l; } } return best; }
        public void Relight() { foreach (var l in lamps) if (l) l.Killed = false; }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time; var air = AirSystem.Instance; if (dt <= 0f) return; bool blower = !air || air.Blower;
            foreach (var l in lamps)
            {
                if (!l || l.dead) continue; float to = l.Killed ? 0f : (blower ? Mathf.Lerp(low, 1f, air ? air.Level(l.wing) : 1f) : last);
                if (l.dip < 1f) l.dip = Mathf.MoveTowards(l.dip, 1f, l.dipBack * dt);
                float blink = 1f; if (l.sick && !l.Killed) { if (l.blinks > 0) { blink = (l.blinks & 1) == 1 ? 0.15f : 0.8f; if (now > l.next) { l.blinks--; l.next = now + (l.blinks == 0 ? Random.Range(5f, 21f) : Random.Range(0.04f, 0.16f)); } } else if (now > l.next) { l.blinks = Random.Range(1, 4) * 2; l.next = now + 0.06f; } }
                float level = l.Killed ? Mathf.MoveTowards(l.Level, 0f, dt / 0.16f) : Mathf.Min(Mathf.MoveTowards(l.Level, to * blink, dt * (blink < 1f || l.blinks > 0 ? 30f : 0.9f)), to * l.dip); l.Level = level;
                if (Mathf.Abs(level - l.shown) < 0.004f && !(level == 0f && l.shown != 0f)) continue; l.shown = level; areas[l.room].dirty = true;
                if (l.face) { l.face.GetPropertyBlock(block, l.slot); block.SetColor(Emission, l.glow * Mathf.Max(level, 0.004f)); l.face.SetPropertyBlock(block, l.slot); }
            }
            for (int r = 0; r < areas.Length; r++) if (areas[r].dirty) Fill(r);
            if (changed) { changed = false; map.Apply(false); }
        }
        void Fill(int r)
        {
            var a = areas[r]; a.dirty = false; int n = a.lamps.Count; float all = 0f; for (int k = 0; k < n; k++) all += a.lamps[k].Level * a.lamps[k].power; all = n == 0 ? 0.5f : all / a.sum; mean[r] = all;
            for (int i = 0; i < a.at.Length; i++) { float v = 0f; for (int k = 0; k < n; k++) v += a.weight[i * n + k] * a.lamps[k].Level; px[a.at[i]] = Mathf.FloatToHalf(n == 0 ? all : v * 0.78f + all * 0.22f); } changed = true;
        }
    }
}
