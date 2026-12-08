using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY, the chamber at the foot of the descent. One white light, three lenses, three turning
    /// panels, two old fixed mirrors in the far corners, two monoliths in floor tracks, and the seal in the north
    /// wall. The light is traced every frame as a real ray: it reflects off a panel's polished face at the true
    /// angle (angle in = angle out), stops on stone, on a panel's back and on a lens ring met off its axis, and
    /// threads a lens met on its axis. A lens only wakes when the light passes through it the right way. When all
    /// three burn together the seal opens. Every part can be moved back (and the reset lever moves them all), so
    /// no wrong move is ever final. Progress is saved as it happens.
    /// </summary>
    public class LightRelay : MonoBehaviour
    {
        public RelaySource source;
        public RelayMirror[] mirrors = new RelayMirror[0];
        public RelayReceiver[] receivers = new RelayReceiver[0];
        public RelayObstruction[] obstructions = new RelayObstruction[0];
        public RelaySeal seal;
        public RelayReset resetLever;
        public LineRenderer beam;
        [Tooltip("The chamber itself (for the objective line and nothing else).")]
        public Bounds chamber;
        public float maxLength = 220f;
        public int maxBounces = 12;
        [Tooltip("All three lenses must burn together this long before the seal answers.")]
        public float holdToSolve = 0.6f;
        [ColorUsage(false, true)] public Color hitLightColor = new Color(0.9f, 0.94f, 1f, 1f);

        public bool Solved { get; private set; }
        public bool LightOn => source != null && source.On;
        public int LitCount { get; private set; }
        public IReadOnlyList<Vector3> BeamPoints => pts;
        public bool InChamber(Vector3 p) => chamber.Contains(p);

        readonly List<Vector3> pts = new List<Vector3>();
        readonly List<Light> hitLights = new List<Light>();
        RelayReceiver.State[] states;
        float allLitSince = -1f;
        int mask;

        void Awake()
        {
            states = new RelayReceiver.State[receivers.Length];
            mask = ~(1 << 2); // receivers' stone rings are handled exactly (Meet), their colliders sit on Ignore Raycast
        }

        void Start()
        {
            if (source) source.Restored += () => CitadelSave.Add(CitadelSave.Flag.LightRestored);
            foreach (var m in mirrors) if (m) m.Turned += Save;
            foreach (var o in obstructions) if (o) o.Shifted += Save;
            if (resetLever) resetLever.Pulled += ResetChamber;
            Restore();
        }

        // ------------------------------------------------------------------ saving
        void Save()
        {
            if (Solved) return;
            var s = new System.Text.StringBuilder();
            for (int i = 0; i < mirrors.Length; i++) { if (i > 0) s.Append(','); s.Append(mirrors[i] ? mirrors[i].Index : 0); }
            s.Append(';');
            for (int i = 0; i < obstructions.Length; i++) { if (i > 0) s.Append(','); s.Append(obstructions[i] && obstructions[i].Moved ? 1 : 0); }
            CitadelSave.RelayState = s.ToString();
        }

        void Restore()
        {
            var f = CitadelSave.Flags;
            string state = CitadelSave.RelayState;
            if (!string.IsNullOrEmpty(state))
            {
                var parts = state.Split(';');
                var m = parts[0].Split(',');
                for (int i = 0; i < mirrors.Length && i < m.Length; i++) if (mirrors[i] && int.TryParse(m[i], out int v)) mirrors[i].SetIndexInstant(v);
                if (parts.Length > 1)
                {
                    var o = parts[1].Split(',');
                    for (int i = 0; i < obstructions.Length && i < o.Length; i++) if (obstructions[i]) obstructions[i].SetMovedInstant(o[i] == "1");
                }
            }
            if ((f & (CitadelSave.Flag.LightRestored | CitadelSave.Flag.RelayDone)) != 0 && source) source.SetOnInstant();
            if ((f & CitadelSave.Flag.RelayDone) != 0)
            {
                Solved = true;
                Lock();
                if (seal) seal.SetOpenInstant();
                Trace();
                for (int i = 0; i < receivers.Length; i++) if (receivers[i]) receivers[i].ForceState(states[i]);
            }
        }

        /// <summary>The lever: every panel and monolith goes back to where it first stood.</summary>
        public void ResetChamber()
        {
            if (Solved) return;
            foreach (var m in mirrors) if (m) m.TurnTo(m.startIndex);
            foreach (var o in obstructions) if (o) o.SlideTo(false);
            CitadelSave.RelayState = "";
            var stage = CitadelStage.Instance;
            if (stage) stage.Say(Vanth.Flow.Loc.T("cit.relay.reset"), 4f);
        }

        void Lock()
        {
            foreach (var m in mirrors) if (m) m.Locked = true;
            foreach (var o in obstructions) if (o) o.Locked = true;
            if (resetLever) resetLever.Locked = true;
        }

        // ------------------------------------------------------------------ the light
        void LateUpdate()
        {
            Trace();
            for (int i = 0; i < receivers.Length; i++) if (receivers[i]) receivers[i].Report(states[i]);
            if (Solved) return;

            bool all = receivers.Length > 0;
            LitCount = 0;
            for (int i = 0; i < receivers.Length; i++) { if (receivers[i] && receivers[i].Current == RelayReceiver.State.Lit) LitCount++; else all = false; }
            bool still = true;
            foreach (var m in mirrors) if (m && m.Moving) still = false;
            foreach (var o in obstructions) if (o && o.Moving) still = false;
            if (all && still)
            {
                if (allLitSince < 0f) allLitSince = Time.time;
                if (Time.time - allLitSince >= holdToSolve) StartCoroutine(Solve());
            }
            else allLitSince = -1f;
        }

        IEnumerator Solve()
        {
            if (Solved) yield break;
            Solved = true;
            Lock();
            Save();
            CitadelSave.Add(CitadelSave.Flag.RelayDone);
            var stage = CitadelStage.Instance;
            yield return new WaitForSeconds(0.8f);
            if (stage) stage.Say(Vanth.Flow.Loc.T("cit.relay.open"), 5f);
            if (seal) yield return seal.Open();
        }

        /// <summary>Follow the light from the lens: reflect, pass through lenses, stop on stone.</summary>
        public void Trace()
        {
            pts.Clear();
            for (int i = 0; i < states.Length; i++) states[i] = RelayReceiver.State.Dark;
            int lights = 0;
            float level = source != null ? source.Level : 0f;
            if (source == null || source.emitter == null || !source.On || level <= 0.001f)
            {
                if (beam) beam.enabled = false;
                SetHitLights(0, 0f);
                return;
            }

            Vector3 p = source.emitter.position, d = source.emitter.forward;
            d.y = 0f; d.Normalize();
            pts.Add(p);
            for (int bounce = 0; bounce <= maxBounces; bounce++)
            {
                bool hasHit = Cast(p, d, out var hit);
                Vector3 end = hasHit ? hit.point : p + d * maxLength;

                // Lenses along this stretch, nearest first: threaded ones light (or not), a ring met off-axis stops it.
                bool stopped = false;
                float stopAlong = float.MaxValue; Vector3 stopAt = end;
                for (int i = 0; i < receivers.Length; i++)
                {
                    var r = receivers[i];
                    if (r == null || !r.Meet(p, end, out bool through, out Vector3 at, out var st, out float along)) continue;
                    if (!through && along < stopAlong) { stopAlong = along; stopAt = at; stopped = true; }
                }
                if (stopped) end = stopAt;
                for (int i = 0; i < receivers.Length; i++)
                {
                    var r = receivers[i];
                    if (r == null || !r.Meet(p, end + d * 0.01f, out bool through, out _, out var st, out float along)) continue;
                    if (through && (!stopped || along < stopAlong) && st > states[i]) states[i] = st;
                }
                pts.Add(end);
                if (stopped || !hasHit) { if (lights < 6) PlaceHitLight(lights++, end - d * 0.15f, level * 0.6f); break; }

                var mirror = hit.collider.GetComponentInParent<RelayMirror>();
                if (mirror != null && hit.collider == mirror.plate)
                {
                    Vector3 n = mirror.Normal; n.y = 0f; n.Normalize();
                    if (Vector3.Dot(d, n) < -0.02f)
                    {
                        if (lights < 6) PlaceHitLight(lights++, hit.point + n * 0.3f, level);
                        d = Vector3.Reflect(d, n); d.y = 0f; d.Normalize();
                        p = hit.point + d * 0.02f;
                        continue;
                    }
                }
                if (lights < 6) PlaceHitLight(lights++, end - d * 0.15f, level * 0.6f);
                break;
            }
            SetHitLights(lights, level);

            if (beam)
            {
                beam.enabled = true;
                beam.positionCount = pts.Count;
                for (int i = 0; i < pts.Count; i++) beam.SetPosition(i, pts[i]);
                var c = new Color(1f, 1f, 1f, level);
                beam.startColor = c; beam.endColor = c;
            }
        }

        bool Cast(Vector3 p, Vector3 d, out RaycastHit hit)
        {
            for (int k = 0; k < 4; k++)
            {
                if (!Physics.Raycast(p, d, out hit, maxLength, mask, QueryTriggerInteraction.Ignore)) return false;
                if (hit.collider.GetComponentInParent<PlayerMotor>() == null) return true;
                p = hit.point + d * 0.05f; // the light passes over the soul
            }
            hit = default; return false;
        }

        void PlaceHitLight(int i, Vector3 at, float k)
        {
            while (hitLights.Count <= i)
            {
                var go = new GameObject($"BeamGlow_{hitLights.Count}");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.range = 5.5f; l.color = hitLightColor; l.shadows = LightShadows.None;
                hitLights.Add(l);
            }
            hitLights[i].transform.position = at;
            hitLights[i].intensity = 2.2f * k;
            hitLights[i].enabled = k > 0.01f;
        }

        void SetHitLights(int used, float level)
        {
            for (int i = used; i < hitLights.Count; i++) hitLights[i].enabled = false;
        }
    }
}
