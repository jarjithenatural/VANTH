using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// How light behaves in the Citadel, shared by the Light Relay and the Lantern Well. The light is a real ray
    /// in three dimensions:
    ///  - it reflects off a panel's polished face at the true angle (angle in = angle out), up, down or level;
    ///  - a cracked face splits it (a weaker share leaves off the crack), a missing section lets it through;
    ///  - it stops on stone, on a panel's back, on lumen stone (which wakes), and on a lens ring met off its axis;
    ///  - it threads a lens met on its axis (the lens wakes only for full light passing the right way);
    ///  - it wakes lumen veins it passes close to, and carries on;
    ///  - it passes over the player.
    /// Each run of light is returned as a polyline with its strength, for drawing.
    /// </summary>
    public static class RelayOptics
    {
        public class Ray
        {
            public readonly List<Vector3> points = new List<Vector3>();
            public float power;
            public readonly List<(Vector3 at, float k)> glows = new List<(Vector3, float)>();
        }

        public class Scene
        {
            public RelayReceiver[] receivers = new RelayReceiver[0];
            public RelayLumen[] lumens = new RelayLumen[0];
            public RelayReceiver.State[] states;
            public float maxLength = 220f;
            public int maxBounces = 12;
            public int maxRays = 8;
            [Tooltip("A lens wakes only for light at least this strong.")]
            public float wakePower = 0.5f;
            public int mask = ~(1 << 2); // receivers' stone rings are handled exactly (Meet), their colliders sit on Ignore Raycast
            public readonly List<Ray> rays = new List<Ray>();
            readonly Stack<Ray> pool = new Stack<Ray>();

            public void Begin()
            {
                if (states == null || states.Length != receivers.Length) states = new RelayReceiver.State[receivers.Length];
                for (int i = 0; i < states.Length; i++) states[i] = RelayReceiver.State.Dark;
                foreach (var r in rays) { r.points.Clear(); r.glows.Clear(); pool.Push(r); }
                rays.Clear();
            }

            public Ray NewRay(float power)
            {
                var r = pool.Count > 0 ? pool.Pop() : new Ray();
                r.power = power; rays.Add(r);
                return r;
            }
        }

        /// <summary>Follow light from p along d with the given strength. Splits add rays to the scene.</summary>
        public static void Shine(Scene s, Vector3 p, Vector3 d, float power)
        {
            if (s.rays.Count >= s.maxRays || power < 0.02f) return;
            var ray = s.NewRay(power);
            d.Normalize();
            ray.points.Add(p);
            for (int bounce = 0; bounce <= s.maxBounces; bounce++)
            {
                bool hasHit = Cast(s, p, d, out var hit);
                Vector3 end = hasHit ? hit.point : p + d * s.maxLength;

                // Lenses along this stretch, nearest first: threaded ones light (or not), a ring met off-axis stops it.
                bool stopped = false;
                float stopAlong = float.MaxValue; Vector3 stopAt = end;
                for (int i = 0; i < s.receivers.Length; i++)
                {
                    var r = s.receivers[i];
                    if (r == null || !r.isActiveAndEnabled || !r.Meet(p, end, out bool through, out Vector3 at, out _, out float along)) continue;
                    if (!through && along < stopAlong) { stopAlong = along; stopAt = at; stopped = true; }
                }
                if (stopped) end = stopAt;
                for (int i = 0; i < s.receivers.Length; i++)
                {
                    var r = s.receivers[i];
                    if (r == null || !r.isActiveAndEnabled || !r.Meet(p, end + d * 0.01f, out bool through, out _, out var st, out float along)) continue;
                    if (!through || (stopped && along >= stopAlong)) continue;
                    if (st == RelayReceiver.State.Lit && power < s.wakePower) st = RelayReceiver.State.Dark; // weak light only passes
                    if (st > s.states[i]) s.states[i] = st;
                }
                // Lumen veins this stretch passes.
                for (int i = 0; i < s.lumens.Length; i++)
                {
                    var l = s.lumens[i];
                    if (l != null && l.kind == RelayLumen.Kind.Vein && l.Touches(p, end)) l.Receive(power);
                }
                ray.points.Add(end);
                if (stopped || !hasHit) { ray.glows.Add((end - d * 0.15f, 0.6f)); break; }

                var lumen = hit.collider.GetComponentInParent<RelayLumen>();
                if (lumen != null && lumen.kind == RelayLumen.Kind.Surface) { lumen.Receive(power); ray.glows.Add((end - d * 0.15f, 0.8f)); break; }

                var mirror = hit.collider.GetComponentInParent<RelayMirror>();
                if (mirror != null && hit.collider == mirror.plate)
                {
                    Vector3 n = mirror.Normal;
                    if (Vector3.Dot(d, n) < -0.02f)
                    {
                        ray.glows.Add((hit.point + n * 0.3f, 1f));
                        if (mirror.damage == RelayMirror.Damage.Cracked)
                        {
                            // The weaker share leaves off the cracked facet as a ray of its own.
                            Vector3 n2 = mirror.CrackNormal;
                            if (Vector3.Dot(d, n2) < -0.02f)
                            {
                                Vector3 d2 = Vector3.Reflect(d, n2).normalized;
                                Shine(s, hit.point + d2 * 0.02f, d2, power * mirror.crackSplit);
                            }
                            power *= mirror.crackMain;
                        }
                        d = Vector3.Reflect(d, n).normalized;
                        p = hit.point + d * 0.02f;
                        // A new straight run: it is drawn as part of the same ray (same strength from here on is
                        // only true for intact panels, so a crack starts a fresh ray for the dimmer remainder).
                        if (mirror.damage == RelayMirror.Damage.Cracked && s.rays.Count < s.maxRays)
                        {
                            ray = s.NewRay(power);
                            ray.points.Add(p);
                        }
                        continue;
                    }
                }
                ray.glows.Add((end - d * 0.15f, 0.6f));
                break;
            }
        }

        /// <summary>
        /// Draws the rays: one line per ray (the first is the template line itself, branches are copies of it,
        /// thinner and dimmer with their strength), and a few small cold lights where the light strikes.
        /// </summary>
        public class Painter
        {
            readonly Transform parent;
            readonly LineRenderer template;
            readonly List<LineRenderer> lines = new List<LineRenderer>();
            readonly List<Light> glows = new List<Light>();
            readonly Color glowColor;
            readonly float baseWidth;
            public int maxGlows = 8;

            public Painter(Transform parent, LineRenderer template, Color glowColor)
            {
                this.parent = parent; this.template = template; this.glowColor = glowColor;
                baseWidth = template != null ? template.widthMultiplier : 0.4f;
                if (template != null) lines.Add(template);
            }

            public void Hide()
            {
                foreach (var l in lines) if (l) l.enabled = false;
                foreach (var g in glows) if (g) g.enabled = false;
            }

            public void Draw(Scene s, float level)
            {
                int used = 0, lit = 0;
                foreach (var r in s.rays)
                {
                    if (r.points.Count < 2) continue;
                    var lr = Line(used++);
                    if (lr == null) break;
                    lr.enabled = true;
                    lr.positionCount = r.points.Count;
                    for (int i = 0; i < r.points.Count; i++) lr.SetPosition(i, r.points[i]);
                    float k = Mathf.Clamp01(r.power);
                    lr.widthMultiplier = baseWidth * Mathf.Lerp(0.45f, 1f, k);
                    var c = new Color(1f, 1f, 1f, level * Mathf.Lerp(0.35f, 1f, k));
                    lr.startColor = c; lr.endColor = c;
                    foreach (var g in r.glows)
                    {
                        if (lit >= maxGlows) break;
                        var l = Glow(lit++);
                        l.transform.position = g.at;
                        l.intensity = 2.2f * g.k * level * Mathf.Lerp(0.4f, 1f, k);
                        l.enabled = l.intensity > 0.01f;
                    }
                }
                for (int i = used; i < lines.Count; i++) if (lines[i]) lines[i].enabled = false;
                for (int i = lit; i < glows.Count; i++) if (glows[i]) glows[i].enabled = false;
            }

            LineRenderer Line(int i)
            {
                if (template == null) return null;
                while (lines.Count <= i)
                {
                    var copy = Object.Instantiate(template, parent);
                    copy.name = template.name + "_Split" + lines.Count;
                    lines.Add(copy);
                }
                return lines[i];
            }

            Light Glow(int i)
            {
                while (glows.Count <= i)
                {
                    var go = new GameObject($"BeamGlow_{glows.Count}");
                    go.transform.SetParent(parent, false);
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Point; l.range = 5.5f; l.color = glowColor; l.shadows = LightShadows.None;
                    glows.Add(l);
                }
                return glows[i];
            }
        }

        static bool Cast(Scene s, Vector3 p, Vector3 d, out RaycastHit hit)
        {
            for (int k = 0; k < 6; k++)
            {
                if (!Physics.Raycast(p, d, out hit, s.maxLength, s.mask, QueryTriggerInteraction.Ignore)) return false;
                bool passes = hit.collider.GetComponentInParent<PlayerMotor>() != null; // the light passes over the soul
                if (!passes)
                {
                    // A partial panel's missing section: the light goes on through the frame.
                    var m = hit.collider.GetComponentInParent<RelayMirror>();
                    if (m != null && hit.collider == m.plate && !m.Reflects(hit.point)) passes = true;
                }
                if (!passes) return true;
                p = hit.point + d * 0.05f;
            }
            hit = default; return false;
        }
    }
}
