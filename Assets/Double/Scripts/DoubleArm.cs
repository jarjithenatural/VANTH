using System;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// The Double while it stands: it is set down, watches a hand, and then repeats what it was shown, round after round, until it is called.
    /// What it does to a handle follows the recording to the frame; the movement of the arm is laid around that, so it can look late but never be late.
    /// </summary>
    [RequireComponent(typeof(DoubleBody))]
    public class DoubleArm : MonoBehaviour
    {
        public enum State { Away, Idle, Watching, Working, Seized }
        [Tooltip("Metres from where it stands, along the floor and up.")] public float reach = 1.25f, high = 1.6f; [Tooltip("Seconds from the player's hand to the floor, and until the arm is up.")] public float fall = 0.40f, unfold = 0.60f; public DoubleVoice voice; public DoubleHeat heat;
        public DoubleRecording tape = new DoubleRecording();
        public State Now { get; private set; }
        /// <summary>Seconds into the present round, and how many rounds are done.</summary>
        public float Round { get; private set; } public int Rounds { get; private set; }
        /// <summary>The handle it has in its hand, if there is one.</summary>
        public Workable Held { get; private set; }
        public bool Grasping => on >= 0; public bool Landed => flight >= 1f;
        /// <summary>For tests: it has taken (true) or let go of (false) something, at this moment of the round; the handle is null if it grasped at air.</summary>
        public event Action<bool, float, Workable> Did;
        DoubleBody body; Vector3 hand, fromHand, start, foot, lastHand; Quaternion look, fromLook, startTurn, footTurn; readonly DoubleBody.Finger[] f = new DoubleBody.Finger[4], fromF = new DoubleBody.Finger[4], want = new DoubleBody.Finger[4]; Vector3 sink = Vector3.forward; bool sunk; float fold, flight = 1f, since, segment, lasts; int key = int.MinValue, on = -1; Transform eye;

        void Awake() { body = GetComponent<DoubleBody>(); for (int i = 0; i < 4; i++) f[i] = DoubleBody.Fist[i]; }
        public Vector3 HandAt => hand; public Quaternion HandLook => look; public float Fold => fold; public void Fingers(DoubleBody.Finger[] into) => Array.Copy(f, into, 4);

        // ------------------------------------------------------------------ what it is told
        public void SetDown(Vector3 floor, Quaternion turn, Vector3 out_, Quaternion outTurn, Transform eyes) { eye = eyes; foot = floor; footTurn = turn; start = out_; startTurn = outTurn; flight = 0f; since = 0f; fold = 1f; Now = tape.Empty ? State.Idle : State.Working; Round = 0f; Rounds = 0; on = -1; key = int.MinValue; body.Show(true); Place(0f); Folded(); body.Leg = 0f; body.Pose(hand, look, 1f, f); lastHand = hand; if (voice) voice.Swing(floor); }
        /// <summary>It lets go of everything and looks at what the player's hand does.</summary>
        public void Watch() { Release(); Now = State.Watching; key = int.MinValue; }
        /// <summary>It repeats this from now on.</summary>
        public void Work(DoubleRecording r) { Release(); if (r != null) tape = r; Now = tape.Empty ? State.Idle : State.Working; Round = 0f; Rounds = 0; key = int.MinValue; }
        /// <summary>It stops and will be moved by DoubleHome from now on.</summary>
        public void Pack() { Release(); Now = State.Away; if (body.solid) body.solid.enabled = false; if (voice) voice.Motor(Vector3.zero, 0f); }
        /// <summary>Too hot. It drops everything and sinks down where most room is.</summary>
        public void Seize() { Release(); Now = State.Seized; key = int.MinValue; float far = -1f; for (int a = 0; a < 360; a += 30) { var d = Quaternion.Euler(0f, a, 0f) * transform.forward; float m = Physics.Raycast(foot + Vector3.up * 0.16f, d, out var h, 1.2f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.distance : 1.2f; m += 0.15f * Vector3.Dot(d, transform.right * Mathf.Sign(transform.InverseTransformPoint(hand).x + 0.001f)); if (m > far) { far = m; sink = d; } } }
        /// <summary>Cool enough: it goes on with what it knows.</summary>
        public void Wake() { if (Now == State.Seized) Work(null); }
        void Release() { if (on < 0) return; var h = Held; on = -1; Held = null; if (h) h.Leave(Hand.Double); Did?.Invoke(false, Round, h); if (voice && !(heat && heat.Rate > 2.5f)) voice.Let(hand); }

        // ------------------------------------------------------------------ finding and holding
        /// <summary>Can it reach this from where it stands?</summary>
        public bool Reaches(Vector3 p) => Reaches(foot, p);
        public bool Reaches(Vector3 from, Vector3 p) { var d = p - from; float y = d.y; d.y = 0f; return d.magnitude <= reach && y > 0.05f && y <= high; }
        /// <summary>The handle that is meant: of the same kind, within reach, nearest to where it was shown. So it never misses something the player hit.</summary>
        Workable Find(DoubleRecording.Grasp g) { Workable best = null; float d = float.MaxValue; var at = transform.TransformPoint(g.place); foreach (var w in Workable.Each) { if (w.Kind != g.kind || !Reaches(w.Rest)) continue; float q = (w.Rest - at).sqrMagnitude; if (q < d) { d = q; best = w; } } return best; }
        void Grip(DoubleRecording.Grasp g, Workable w, float back, out Vector3 p, out Quaternion q)
        {
            Vector3 at = w ? w.Grip.position : transform.TransformPoint(g.place), away = w ? w.Out : transform.TransformDirection(g.side), to = at - Shoulder; to.y = 0f; away.y = 0f; away.Normalize(); var ahead = -away; if (to.sqrMagnitude > 0.01f) ahead = Vector3.Slerp(ahead, to.normalized, 0.35f); q = Quaternion.LookRotation((ahead * 0.95f + Vector3.down * 0.30f).normalized, Vector3.up); p = at - q * new Vector3(0f, -0.044f, 0.158f) + away * back + Vector3.up * (back * 0.25f);
        }
        Vector3 Shoulder => body.Shoulder;

        // ------------------------------------------------------------------ every frame
        void Folded() { hand = transform.TransformPoint(0f, body.shoulder + 0.012f, 0.10f); look = transform.rotation; for (int i = 0; i < 4; i++) f[i] = DoubleBody.Fist[i]; }
        void Place(float u) { float e = u * u * (3f - 2f * u); var p = Vector3.Lerp(start, foot, e); p.y = Mathf.Lerp(start.y, foot.y, u * u); transform.SetPositionAndRotation(p, Quaternion.Slerp(startTurn, footTurn, Mathf.Clamp01(e * 1.25f))); }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || Now == State.Away) return;
            if (flight < 1f) { flight = Mathf.Min(1f, flight + dt / fall); Place(flight); Folded(); body.Pose(hand, look, 1f, f); lastHand = hand; if (flight >= 1f) { since = 0f; if (body.solid) body.solid.enabled = true; if (voice) voice.Land(foot); } return; }
            since += dt; fold = Mathf.MoveTowards(fold, 0f, dt / unfold); Vector3 p; Quaternion q; float secs = 0.5f; int k; var shape = DoubleBody.Open; float shut = 0f, rate = Now == State.Working && heat ? heat.Rate : 1f;
            if (Now == State.Working && (Rounds > 0 || Round > 0f || since >= unfold * 0.9f || tape.grasps[0].from > unfold))
            {
                Round += dt * rate; int g; if (Round >= tape.length) { Round -= tape.length; Rounds++; if (Round >= tape.length) Round = 0f; g = tape.At(Round); if (on >= 0 && !(tape.Endless && g == 0)) Release(); else if (on >= 0) on = g; } else g = tape.At(Round);
                if (g != on) { Release(); if (g >= 0) { on = g; Held = Find(tape.grasps[g]); if (Held) Held.Take(Hand.Double); Did?.Invoke(true, Round, Held); if (voice && rate < 2.5f) voice.Grip(hand, Held); } } if (Held) Held.Drive(rate);
            }
            switch (Now)
            {
                case State.Working:
                    if (on >= 0) { k = 100 + on; secs = 0.07f; Grip(tape.grasps[on], Held, 0f, out p, out q); shape = Held ? DoubleBody.Closed : DoubleBody.Fist; }
                    else
                    {
                        int n = tape.Next(Round, out float wait); var g = tape.grasps[n]; int last = (n + tape.grasps.Count - 1) % tape.grasps.Count; float gap = g.from - tape.grasps[last].to; if (n == 0) gap += tape.length; float need = Mathf.Clamp(gap * 0.6f, 0.10f, 0.65f); var w = Find(g);
                        if (Rounds == 0 && Round <= 0f) wait += Mathf.Max(0f, unfold * 0.9f - since);
                        if (wait <= need) { k = 200 + n; secs = Mathf.Max(0.05f, wait); Grip(g, w, 0f, out p, out q); if (key == k) shut = Mathf.InverseLerp(0.7f, 1f, segment / lasts) * 0.6f; } else { k = 300 + n; secs = Mathf.Clamp(wait - need, 0.12f, 0.55f); Grip(g, w, 0.13f, out p, out q); }
                    }
                    break;
                case State.Seized: { k = 2; secs = 0.46f; p = foot + sink * 0.30f + Vector3.up * 0.105f; q = Quaternion.LookRotation(sink) * Quaternion.Euler(8f, 0f, 14f); shape = DoubleBody.Hanging; break; }
                case State.Watching: { k = 1; secs = 0.45f; See(out p, out q); break; }
                default: { k = 0; secs = 0.7f; p = transform.TransformPoint(0f, 0.60f, 0.30f); q = transform.rotation * Quaternion.Euler(52f, 0f, 0f); shape = DoubleBody.Hanging; break; }
            }
            if (k != key) { key = k; fromHand = hand; fromLook = look; Array.Copy(f, fromF, 4); segment = 0f; lasts = Mathf.Max(0.04f, since < unfold && Now != State.Working ? Mathf.Max(secs, unfold) : secs); }
            if (k != 2) sunk = false; segment += dt * rate; float u = Mathf.Clamp01(segment / lasts), e = u * u * u * (u * (u * 6f - 15f) + 10f); for (int i = 0; i < 4; i++) { want[i] = shut > 0f ? DoubleBody.Finger.Mix(shape[i], DoubleBody.Closed[i], shut) : shape[i]; f[i] = DoubleBody.Finger.Mix(fromF[i], want[i], Mathf.Clamp01(e * 1.15f)); }
            var goal = Vector3.Lerp(fromHand, p, e); goal += Vector3.up * (0.10f * (p - fromHand).magnitude * Mathf.Sin(Mathf.PI * e)); hand = goal; look = Quaternion.Slerp(fromLook, q, e); if (k == 2 && u > 0.86f && !sunk) { sunk = true; if (voice) voice.Drop(hand); } if (Now == State.Watching && u >= 1f) { fromHand = p; fromLook = q; }
            body.Leg = Mathf.MoveTowards(body.Leg, 0f, dt * 4f); body.Pose(hand, look, Mathf.SmoothStep(0f, 1f, fold), f); if (voice) voice.Motor(hand, (hand - lastHand).magnitude / dt); lastHand = hand;
        }
        Vector3 seeV, seen; bool sees;
        /// <summary>It follows the player's hand from a hand's breadth away. Nothing more: it has no eyes for anything else.</summary>
        void See(out Vector3 p, out Quaternion q)
        {
            Vector3 at, back; Workable w = null; foreach (var x in Workable.Each) if (x.ByPlayer) w = x; if (w) { at = w.Grip.position; back = w.Out; } else if (eye) { at = eye.position + eye.forward * 0.55f + Vector3.down * 0.30f; back = -eye.forward; } else { at = transform.TransformPoint(0f, 0.9f, 0.4f); back = -transform.forward; }
            var s = Shoulder; back.y = 0f; var toward = s - at; toward.y = 0f; var stand = at + (toward.sqrMagnitude > 0.001f ? toward.normalized : back.normalized) * 0.24f + Vector3.up * 0.16f; var d = stand - s; if (d.magnitude > 1.05f) stand = s + d.normalized * 1.05f; stand.y = Mathf.Max(stand.y, foot.y + 0.35f);
            if (!sees || key != 1) { seen = stand; seeV = Vector3.zero; sees = true; } seen = Vector3.SmoothDamp(seen, stand, ref seeV, 0.22f, 2.2f); p = seen; q = DoubleBody.Look(at - p, Vector3.up);
        }
        void OnDisable() => Release();
    }
}
