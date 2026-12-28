using System.Collections.Generic;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// What heat looks like: the bare metal of the joints glows like iron in a forge, lights the room and throws the shadow of the hand; what moves fast draws its own way
    /// into the dark; sparks fly off the hand, smoke rises from the elbow. The ring at the wrist is the gauge. Cold, it does nothing at all.
    /// While the hand races, its shadow is paler: a black one would make the walls flash five times a second.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class DoubleGlow : MonoBehaviour
    {
        public DoubleBody body; public DoubleArm arm; public DoubleHeat heat; public Light fire; public ParticleSystem sparks, smoke; public LineRenderer[] trails = new LineRenderer[0]; [Tooltip("Of the metal, and of the light, white hot.")] public float metal = 5.5f, light_ = 3.4f; [Tooltip("What the hand leaves behind while it is faster than the eye.")] public Material blur; [Tooltip("Seconds that a point which moves fast stays visible.")] public float stays = 0.14f;
        struct Part { public Renderer r; public int i; public float w; } readonly List<Part> parts = new List<Part>(); MaterialPropertyBlock block; static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Base = Shader.PropertyToID("_BaseColor");
        const int Keep = 24, Fine = 5; Vector3[][] way; float[] when; int count, head; readonly Vector3[] line = new Vector3[Keep * Fine + 1]; bool lit, burning; Vector3 fireAt, fireV; float owedSparks, owedSmoke; Vector3 lastHand, lastElbow;
        /// <summary>For pictures and tests: how bright the fire is now, and how long the longest streak is (metres).</summary>
        public float Fire => fire && fire.enabled ? fire.intensity : 0f; public float Streak { get; private set; }

        /// <summary>The colour of hot iron: nothing, dull red, orange, almost white. Not normalised.</summary>
        public static Color Hot(float h)
        {
            float t = Mathf.InverseLerp(0.10f, 1f, h); if (t <= 0f) return Color.black; var c = t < 0.45f ? Color.Lerp(new Color(1f, 0.045f, 0.004f), new Color(1f, 0.13f, 0.014f), t / 0.45f) : t < 0.8f ? Color.Lerp(new Color(1f, 0.13f, 0.014f), new Color(1f, 0.30f, 0.055f), (t - 0.45f) / 0.35f) : Color.Lerp(new Color(1f, 0.30f, 0.055f), new Color(1f, 0.52f, 0.19f), (t - 0.8f) / 0.2f); return c * Mathf.Pow(t, 1.9f);
        }
        void Start()
        {
            block = new MaterialPropertyBlock(); foreach (var r in body.GetComponentsInChildren<Renderer>(true)) { if (r is LineRenderer || r is ParticleSystemRenderer || System.Array.IndexOf(body.ring, r) >= 0) continue; float w = Share(r.transform); var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) { bool bare = m[i] && m[i].name.EndsWith("worn"), shell = m[i] && m[i].name.EndsWith("shell"); if (bare || shell) parts.Add(new Part { r = r, i = i, w = bare ? w : -w }); } }
            way = new Vector3[trails.Length][]; for (int i = 0; i < way.Length; i++) way[i] = new Vector3[Keep]; when = new float[Keep]; Dark();
        }
        float Share(Transform t) => System.Array.IndexOf(body.fingers, t) >= 0 || t == body.palm || t == body.elbow || t == body.wrist ? 1f : t == body.lowerB ? 0.80f : t == body.upperB ? 0.70f : t == body.turn ? 0.78f : t == body.lowerA ? 0.62f : t == body.upperA ? 0.52f : 0.2f;
        void Dark() { foreach (var p in parts) p.r.SetPropertyBlock(null, p.i); if (fire) fire.enabled = false; foreach (var l in trails) l.enabled = false; body.Ring(0f, 0f); body.Shiver = 0f; count = pastCount = 0; Streak = 0f; lit = burning = false; }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; float h = heat.Heat; if (h <= 0.004f && heat.Drive <= 0f || !body.Out) { if (lit) Dark(); lastHand = body.Wrist; lastElbow = body.Elbow; return; }
            lit = true; float n = Mathf.PerlinNoise(Time.time * 9f, 0.3f), beat = 1f + (n - 0.5f) * 0.16f * heat.Drive;
            foreach (var p in parts) { float w = Mathf.Abs(p.w); var c = Hot(h * w) * (metal * beat * (p.w < 0f ? 0.05f : 1f)); p.r.GetPropertyBlock(block, p.i); block.SetColor(Emission, c); p.r.SetPropertyBlock(block, p.i); }
            body.Shiver = heat.Drive * (0.004f + 0.010f * h); var hot = Hot(h); float strong = Mathf.Max(hot.r, 0f);
            if (fire) { fire.enabled = strong > 0.004f; var arm_ = (body.Wrist - body.Elbow).normalized; var there = body.Wrist - arm_ * 0.10f + Vector3.up * 0.09f; if (!burning) { burning = true; fireAt = there; fireV = Vector3.zero; } fireAt = Vector3.SmoothDamp(fireAt, there, ref fireV, Mathf.Lerp(0.05f, 0.45f, heat.Drive)); fire.transform.position = fireAt; fire.shadowStrength = Mathf.Lerp(1f, 0.42f, heat.Drive); fire.color = strong > 0f ? new Color(1f, Mathf.Lerp(0.10f, 0.42f, h), Mathf.Lerp(0.01f, 0.12f, h)) : Color.black; fire.intensity = light_ * Mathf.Pow(strong, 0.72f) * beat; }
            if (arm.Now != DoubleArm.State.Watching) { float blink = heat.Seized ? 0.55f + 0.45f * Mathf.Sin(Time.time * 7f) : heat.Warning ? (Mathf.Repeat(Time.time * 2.5f, 1f) < 0.6f ? 1f : 0.3f) : 1f; body.Ring(h * 8f, 3f * blink, Color.Lerp(new Color(1f, 0.55f, 0.20f), new Color(1f, 0.07f, 0.02f), Mathf.InverseLerp(0.3f, 0.8f, h))); }
            Trails(h); Smear(h); Sparks(dt, h); Smoke(dt, h); lastHand = body.Wrist; lastElbow = body.Elbow;
        }

        // ------------------------------------------------------------------ the streaks
        Vector3 Point(int i) => i == 0 ? body.TipOf(1) : i == 1 ? body.fingers[4].position : i == 2 ? body.palm.TransformPoint(0f, 0.02f, 0.03f) : body.TipOf(3);
        /// <summary>One picture lasts long enough for the hand to go round by thirty degrees, so the way between the pictures is laid as a curve, not as a corner.</summary>
        void Trails(float h)
        {
            if (trails.Length == 0) return; head = (head + 1) % Keep; count = Mathf.Min(Keep, count + 1); when[head] = Time.time; for (int i = 0; i < trails.Length; i++) way[i][head] = Point(i); int use = 0; while (use < count && Time.time - when[(head - use + Keep) % Keep] <= stays) use++;
            float most = 0f; for (int k = 0; k < trails.Length; k++)
            {
                var l = trails[k]; if (use < 3) { l.enabled = false; continue; } int m = 0; Vector3 A(int j) => way[k][(head - Mathf.Clamp(j, 0, use - 1) + Keep) % Keep]; float len = 0f; for (int j = 0; j < use - 1; j++) for (int f = 0; f < Fine; f++) { float u = f / (float)Fine; Vector3 a = A(j - 1), b = A(j), c = A(j + 1), d = A(j + 2); line[m] = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u)); if (m > 0) len += Vector3.Distance(line[m], line[m - 1]); m++; } line[m++] = A(use - 1);
                float fast = len / Mathf.Max(0.02f, Time.time - when[(head - use + 1 + Keep) % Keep]), v = Mathf.InverseLerp(0.8f, 3.2f, fast) * Mathf.Pow(Mathf.InverseLerp(0.04f, 0.55f, h), 0.8f); most = Mathf.Max(most, len); l.enabled = v > 0.01f; if (!l.enabled) continue; l.positionCount = m; l.SetPositions(line); l.GetPropertyBlock(block); var c0 = Hot(Mathf.Max(0.42f, h)); float top = Mathf.Max(0.001f, c0.r); block.SetColor(Base, c0 / top * (v * 1.5f)); l.SetPropertyBlock(block);
            }
            Streak = most;
        }

        // ------------------------------------------------------------------ the blur
        const int Past = 64, Ghosts = 7; readonly Vector3[] wasAt = new Vector3[Past]; readonly Quaternion[] wasTurned = new Quaternion[Past]; readonly float[] wasWhen = new float[Past]; int pastHead, pastCount; Transform[] hand; Mesh[] shape;
        bool Back(float t, out Vector3 at, out Quaternion q)
        {
            at = body.Wrist; q = body.Turned; if (pastCount < 3) return false; for (int i = 0; i < pastCount - 1; i++) { int a = (pastHead - i + Past) % Past, b = (a - 1 + Past) % Past; if (wasWhen[b] > t) continue; float u = Mathf.InverseLerp(wasWhen[a], wasWhen[b], t); int z = (a + 1) % Past, c = (b - 1 + Past) % Past; Vector3 p0 = i > 0 ? wasAt[z] : wasAt[a], p1 = wasAt[a], p2 = wasAt[b], p3 = i < pastCount - 2 ? wasAt[c] : wasAt[b]; at = 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u) + (3f * p1 - p0 - 3f * p2 + p3) * (u * u * u)); q = Quaternion.Slerp(wasTurned[a], wasTurned[b], u); return true; } return false;
        }
        /// <summary>An eye keeps what it saw for a twentieth of a second. A screen does not, so the hand is drawn again, thinner and thinner, where it was in between.</summary>
        void Smear(float h)
        {
            pastHead = (pastHead + 1) % Past; pastCount = Mathf.Min(Past, pastCount + 1); wasAt[pastHead] = body.Wrist; wasTurned[pastHead] = body.Turned; wasWhen[pastHead] = Time.time; if (!blur || pastCount < 4) return; if (hand == null) { var l = new List<Transform> { body.palm, body.wrist }; l.AddRange(body.fingers); hand = l.ToArray(); shape = new Mesh[hand.Length]; for (int i = 0; i < hand.Length; i++) shape[i] = hand[i].GetComponent<MeshFilter>().sharedMesh; }
            if (!Back(Time.time - 0.02f, out var near, out _)) return; float fast = (body.Wrist - near).magnitude / 0.02f, v = Mathf.InverseLerp(1.2f, 3.6f, fast); if (v <= 0f) return; var hot = Hot(Mathf.Max(0.34f, h)); hot /= Mathf.Max(0.001f, hot.r); var turn = Quaternion.Inverse(body.Turned); var par = new RenderParams(blur) { matProps = block, layer = gameObject.layer, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false };
            for (int g = 1; g <= Ghosts; g++) { if (!Back(Time.time - g * 0.0065f, out var at, out var q)) break; float a = v * Mathf.Lerp(0.55f, 0.05f, (g - 1f) / (Ghosts - 1f)) * Mathf.Lerp(0.5f, 1f, h); block.Clear(); block.SetColor(Base, new Color(hot.r * a, hot.g * a, hot.b * a, 1f)); var to = Matrix4x4.TRS(at, q * turn, Vector3.one) * Matrix4x4.Translate(-body.Wrist); for (int i = 0; i < hand.Length; i++) for (int s = 0; s < shape[i].subMeshCount; s++) Graphics.RenderMesh(par, shape[i], s, to * hand[i].localToWorldMatrix); }
        }

        // ------------------------------------------------------------------ sparks and smoke
        void Sparks(float dt, float h)
        {
            if (!sparks) return; float v = Mathf.InverseLerp(0.35f, 1f, heat.Drive) * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.15f, 0.8f, h)); if (arm.Held == null) v *= 0.15f; owedSparks += v * (heat.Warning ? 190f : 95f) * dt; var fling = Vector3.ClampMagnitude((body.Wrist - lastHand) / dt, 6f); int k = Mathf.Min(14, (int)owedSparks); owedSparks -= k; for (int i = 0; i < k; i++) Spark(Vector3.Lerp(lastHand, body.Wrist, Random.value) + body.Turned * new Vector3(0f, -0.04f, 0.13f), fling * Random.Range(0.25f, 0.75f) + Random.insideUnitSphere * 0.9f + Vector3.up * 0.4f);
        }
        void Spark(Vector3 at, Vector3 speed) { var e = new ParticleSystem.EmitParams { position = at, velocity = speed, startLifetime = Random.Range(0.25f, 0.85f), startSize = Random.Range(0.0022f, 0.0050f) }; sparks.Emit(e, 1); }
        void Smoke(float dt, float h)
        {
            if (!smoke) return; float v = Mathf.InverseLerp(0.30f, 0.95f, h); owedSmoke += v * (heat.Seized ? 30f : 17f) * dt; int k = Mathf.Min(4, (int)owedSmoke); owedSmoke -= k; for (int i = 0; i < k; i++) Puff(i % 2 == 0 ? body.Elbow : body.Wrist, Vector3.up * Random.Range(0.25f, 0.6f) + Random.insideUnitSphere * 0.12f, Random.Range(0.05f, 0.10f), h);
        }
        void Puff(Vector3 at, Vector3 speed, float size, float h) { float g = 0.045f; var c = new Color(g + 0.30f * h * h, g + 0.10f * h * h, g + 0.035f * h, Mathf.Lerp(0.20f, 0.50f, h)); var e = new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.03f, velocity = speed, startLifetime = Random.Range(1.6f, 3.2f), startSize = size * 1.5f, startColor = c, rotation = Random.Range(0f, 360f) }; smoke.Emit(e, 1); }
        void OnEnable() { if (heat) heat.Seizes += Bang; }
        void OnDisable() { if (heat) heat.Seizes -= Bang; }
        void Bang() { if (sparks) for (int i = 0; i < 90; i++) Spark(body.Wrist, Random.onUnitSphere * Random.Range(1f, 4.2f) + Vector3.up); if (smoke) for (int i = 0; i < 26; i++) Puff(i % 3 == 0 ? body.Elbow : body.Wrist, Random.onUnitSphere * Random.Range(0.3f, 1.3f) + Vector3.up * 0.5f, Random.Range(0.10f, 0.20f), 0.55f); }
    }
}
