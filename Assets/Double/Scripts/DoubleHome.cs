using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanth.TheDouble
{
    /// <summary>
    /// The way home. The hand reaches out, its fingers come down one after the other, it pulls the box after it, again and again, until it is behind the player and
    /// climbs onto their back. It uses every way that is open to something 22 cm wide. If there is none, it goes on from a place the player cannot see.
    /// </summary>
    [RequireComponent(typeof(DoubleBody))]
    public class DoubleHome : MonoBehaviour
    {
        public CrawlMap map; public DoubleVoice voice; public DoubleHeat heat; [Tooltip("Metres per second: close to the player, further away, and while nobody sees it and the way is long.")] public float close = 0.95f, away = 1.5f, unseen = 2.5f; [Tooltip("Seconds without a way before it looks for a place out of sight.")] public float patience = 1.2f;
        [Tooltip("Feet of stairs. While the player is on another floor it goes to the nearest one and waits there. Empty: there is only one floor.")] public Transform[] stairs = new Transform[0]; bool OtherFloor => stairs.Length > 0 && Mathf.Abs(player.position.y - map.floor) > 0.7f;
        public bool Going { get; private set; } public bool Climbing => climb >= 0f;
        /// <summary>No way is open at this moment.</summary>
        public bool Stuck { get; private set; }
        /// <summary>It is there, but still too hot to climb onto a back. It lies and waits.</summary>
        public bool Resting { get; private set; }
        /// <summary>The player is on another floor: it waits for them at the foot of the stairs.</summary>
        public bool AtStairs => Going && player && OtherFloor;
        /// <summary>How often it had to go on from a place out of sight (for tests), and where that was.</summary>
        public int Jumps { get; private set; } public Vector3 JumpedTo { get; private set; }
        public float Crawled { get; private set; }
        public event Action Home;
        DoubleBody body; Transform player, eye; Vector3 handFrom, handTo, rootFrom, rootTo, headingNow = Vector3.forward, headingTo, wristAt; Quaternion turnFrom, turnTo, lookFrom; readonly Vector3[] plant = new Vector3[4]; readonly bool[] down = new bool[4]; readonly DoubleBody.Finger[] f = new DoubleBody.Finger[4], first = new DoubleBody.Finger[4]; float t, T = 0.5f, fold, startFold, climb = -1f, waited, near; bool low, begun, pulled; Vector3 climbFrom, climbSide; Quaternion climbTurn; List<Vector3> way;
        const float WristUp = 0.104f, Behind = 0.175f; static readonly float[] Lands = { 0.44f, 0.40f, 0.36f, 0.47f }; static readonly Vector3[] Spread = { new Vector3(-0.092f, 0f, 0.224f), new Vector3(0.002f, 0f, 0.250f), new Vector3(0.094f, 0f, 0.218f), new Vector3(-0.152f, 0f, 0.112f) };
        void Awake() => body = GetComponent<DoubleBody>();

        /// <summary>Called. It starts from the pose the arm has at this moment.</summary>
        public void Call(DoubleArm arm, Transform who, Transform eyes)
        {
            player = who; eye = eyes; arm.Pack(); wristAt = arm.HandAt; lookFrom = arm.HandLook; arm.Fingers(first); startFold = arm.Fold; fold = startFold; Going = true; begun = false; climb = -1f; waited = 0f; near = 0f; Stuck = false; Jumps = 0; Crawled = 0f; headingNow = Flat(transform.forward); handFrom = wristAt; rootFrom = rootTo = transform.position; turnFrom = turnTo = transform.rotation; Lunge();
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
        float Floor => map.floor;
        Vector3 OnFloor(Vector3 v) { v.y = Floor; return v; }
        /// <summary>Just behind the player, if it can get there, else beside them.</summary>
        Vector3 Goal() { if (OtherFloor) { var w = stairs[0]; foreach (var s in stairs) if ((s.position - player.position).sqrMagnitude < (w.position - player.position).sqrMagnitude) w = s; return OnFloor(w.position); } var p = OnFloor(player.position); var b = p - Flat(player.forward) * 0.50f; return map.Free(b) && !Physics.Linecast(p + Vector3.up * 0.3f, b + Vector3.up * 0.3f, See, QueryTriggerInteraction.Ignore) ? b : p; }
        /// <summary>Everything that hides something. A fence does not (layer TransparentFX), and neither do the player and the Double.</summary>
        const int See = ~(1 << 1 | 1 << 2);
        public bool Visible(Vector3 p, float margin = 0.35f)
        {
            if (!eye) return false; var c = eye.GetComponent<Camera>(); if (c) { var planes = GeometryUtility.CalculateFrustumPlanes(c); if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(p + Vector3.up * 0.15f, Vector3.one * margin * 2f))) return false; }
            foreach (var up in new[] { 0.08f, 0.35f }) { var to = p + Vector3.up * up; var d = to - eye.position; bool hidden = false; foreach (var h in Physics.RaycastAll(eye.position, d.normalized, d.magnitude - 0.05f, See, QueryTriggerInteraction.Ignore)) if (!h.collider.transform.IsChildOf(player) && !h.collider.GetComponentInParent<DoubleBody>()) { hidden = true; break; } if (!hidden) return true; } return false;
        }

        // ------------------------------------------------------------------ one reach and one pull
        void Lunge()
        {
            Resting = false; t = 0f; Array.Clear(down, 0, 4); pulled = false; rootFrom = transform.position; turnFrom = transform.rotation; handFrom = wristAt; var at = OnFloor(begun ? handTo : transform.position + headingNow * Behind); var goal = Goal(); way = map.Way(at, goal, away); Stuck = way == null; if (Stuck) { handTo = at + Vector3.up * WristUp; headingTo = headingNow; T = 0.4f; return; }
            float left = 0f; for (int i = 1; i < way.Count; i++) left += Vector3.Distance(way[i - 1], way[i]); low = map.Low(at) || map.Low(transform.position) || map.Low(at + headingNow * 0.25f); bool seen = Visible(at); float v = !seen && left > 5f ? unseen : Mathf.Lerp(close, away, Mathf.InverseLerp(1.5f, 5f, left)), s = low ? 0.24f : Mathf.Lerp(0.32f, 0.50f, Mathf.InverseLerp(1f, 4f, left)); if (low) v = Mathf.Min(v, 1.1f); s *= UnityEngine.Random.Range(0.92f, 1.06f);
            // along the way by one stride
            Vector3 to = at; float rest = Mathf.Min(s, left); for (int i = 1; i < way.Count && rest > 0f; i++) { float l = Vector3.Distance(to, way[i]); if (l <= rest) { rest -= l; to = way[i]; } else { to = Vector3.MoveTowards(to, way[i], rest); rest = 0f; } }
            foreach (var d in SinkDoor.All) if (d.Covers(to) && d.GapIn(s / v) < map.tall + 0.06f) { to = at; break; }     // too late for this door: another way will be looked for with the next reach
            var step = to - at; step.y = 0f; headingTo = step.magnitude > 0.04f ? Flat(step) : headingNow; float turn = Vector3.SignedAngle(headingNow, headingTo, Vector3.up); if (Mathf.Abs(turn) > 70f) { headingTo = Quaternion.Euler(0f, Mathf.Sign(turn) * 70f, 0f) * headingNow; to = at + step * 0.35f; }
            handTo = OnFloor(to) + Vector3.up * WristUp; T = Mathf.Clamp(Mathf.Max(step.magnitude, 0.18f) / v, 0.20f, 0.62f); if (!begun) T = 0.62f; Crawled += step.magnitude; var q = Quaternion.LookRotation(headingTo); for (int i = 0; i < 4; i++) plant[i] = OnFloor(handTo + q * (Spread[i] * (low ? 0.86f : 1f)) + new Vector3(UnityEngine.Random.Range(-0.008f, 0.008f), 0f, UnityEngine.Random.Range(-0.008f, 0.008f)));
            // the box follows on its skids, as if on a rope
            var flat = OnFloor(handTo); var dir = Flat(flat - OnFloor(rootFrom)); rootTo = flat - dir * Behind; rootTo.y = Floor; turnTo = Quaternion.LookRotation(dir);
        }
        void LateUpdate()
        {
            float dt = Time.deltaTime; if (!Going || dt <= 0f) return; if (climb >= 0f) { Climb(dt); return; }
            t += dt / T; if (t >= 1f)
            {
                transform.SetPositionAndRotation(rootTo, turnTo); wristAt = handTo; headingNow = headingTo; begun = !Stuck || begun;
                if (Stuck) { waited += T; if (waited > patience) Elsewhere(); } else waited = 0f; float d = Vector3.Distance(OnFloor(player.position), OnFloor(wristAt)), g = Vector3.Distance(OnFloor(Goal()), OnFloor(wristAt)); bool other = OtherFloor; near = d < 1.05f && !other ? near + T : 0f;
                if (!Stuck && (g < 0.30f || d < 0.55f && !other || near > 1.6f)) { if (other || heat && heat.TooHotToCarry) { Resting = true; t = 0f; T = 0.35f; rootFrom = rootTo = transform.position; turnFrom = turnTo = transform.rotation; handFrom = handTo = wristAt; Lying(); return; } StartClimb(); return; } Lunge();
            }
            fold = Mathf.MoveTowards(fold, low || Stuck || Resting ? 1f : 0.18f, dt * 3.5f); body.Leg = Mathf.MoveTowards(body.Leg, 1f, dt * 5f); if ((Stuck || Resting) && begun) { Lying(); return; }
            float u = Mathf.Clamp01(t / 0.46f), e = u * u * (3f - 2f * u), pull = Mathf.InverseLerp(0.48f, 0.97f, t), w = pull * pull * pull * (pull * (pull * 6f - 15f) + 10f); float lift = begun ? (low ? 0.035f : 0.095f) : 0.14f; var hand = Vector3.Lerp(handFrom, handTo, e) + Vector3.up * (lift * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)) * (Mathf.Abs(handFrom.y - handTo.y) > 0.3f ? 0.3f : 1f)); hand.y -= 0.020f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.40f) / 0.6f)); hand -= headingTo * (0.022f * w);
            var flatLook = Quaternion.Slerp(Quaternion.LookRotation(headingNow), Quaternion.LookRotation(headingTo), e); float nose = Mathf.Lerp(8f, low ? 4f : 30f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.35f))) - (low ? 0f : 9f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 2.2f - 1.2f))) + 10f * Mathf.Sin(Mathf.PI * pull), roll = 5f * Mathf.Sin(Mathf.PI * pull) * (plant[0].x > plant[2].x ? 1f : -1f); var look = flatLook * Quaternion.Euler(nose, 0f, roll); if (!begun) look = Quaternion.Slerp(lookFrom, look, e);
            if (t > 0.48f && !pulled) { pulled = true; if (voice) voice.Drag(transform.position, Vector3.Distance(rootFrom, rootTo) / T); }
            transform.SetPositionAndRotation(Vector3.Lerp(rootFrom, rootTo, w), Quaternion.Slerp(turnFrom, turnTo, w));
            for (int i = 0; i < 4; i++)
            {
                var air = DoubleBody.Finger.Mix(low ? DoubleBody.Open[i] : DoubleBody.Hanging[i], DoubleBody.Open[i], Mathf.InverseLerp(0.45f, 0.85f, u)); if (!begun) air = DoubleBody.Finger.Mix(first[i], air, e); float l = Mathf.InverseLerp(Lands[i] - 0.16f, Lands[i], t), off = begun ? Mathf.InverseLerp(0.10f, 0.02f + 0.02f * i, t) : 0f; var g = body.Reach(i, hand, look, plant[i]); f[i] = DoubleBody.Finger.Mix(air, g, l * l * (3f - 2f * l)); if (off > 0f) f[i] = DoubleBody.Finger.Mix(f[i], body.Reach(i, hand, look, OnFloor(handFrom + Quaternion.LookRotation(headingNow) * Spread[i])), off);
                if (l >= 1f && !down[i]) { down[i] = true; if (voice && (begun || t < 1f)) voice.Tap(plant[i], i, T); }
            }
            body.Pose(hand, look, Mathf.SmoothStep(0f, 1f, fold), f);
        }
        /// <summary>No way: it lies flat and waits, the hand on the floor.</summary>
        void Lying() { var q = Quaternion.LookRotation(headingNow); wristAt = handTo; for (int i = 0; i < 4; i++) f[i] = body.Reach(i, wristAt, q, OnFloor(wristAt + q * Spread[i])); body.Pose(wristAt, q, Mathf.SmoothStep(0f, 1f, fold), f); }
        /// <summary>
        /// Every way is shut. Once the player does not see it here, it goes on from a place in their part of the building that they do not see either,
        /// the one nearest to where it lies. If there is no such place now, it waits and looks again.
        /// </summary>
        void Elsewhere()
        {
            if (Visible(transform.position)) return; float least = waited > 6f ? 1.6f : 3f; Vector3 best = Vector3.zero; float d = float.MaxValue; foreach (var p in map.Around(OnFloor(player.position), least, 14f, away)) { float q = Vector3.Distance(p, transform.position); if (q >= d || Visible(p, 0.5f)) continue; d = q; best = p; } if (d == float.MaxValue) return;
            headingNow = headingTo = Flat(OnFloor(player.position) - best); handTo = best + headingNow * Behind; if (!map.Free(handTo)) handTo = best; handTo.y = Floor + WristUp; wristAt = handTo; transform.SetPositionAndRotation(OnFloor(handTo) - headingNow * Behind, Quaternion.LookRotation(headingNow)); rootTo = transform.position; turnTo = transform.rotation; Jumps++; JumpedTo = best; waited = 0f; begun = true;
        }

        // ------------------------------------------------------------------ up onto the player's back
        void StartClimb() { climb = 0f; climbFrom = transform.position; climbTurn = transform.rotation; var l = player.InverseTransformPoint(transform.position); climbSide = new Vector3((l.x >= 0f ? 1f : -1f) * (l.z > 0f ? 0.62f : 0.30f), 0.35f, l.z > 0f ? -0.10f : -0.45f); Array.Copy(f, first, 4); if (voice) voice.Climb(climbFrom); }
        void Climb(float dt)
        {
            climb += dt / 0.55f; float u = Mathf.Clamp01(climb), e = u * u * (3f - 2f * u); Vector3 b = player.TransformPoint(climbSide), c = player.TransformPoint(0f, 1.05f, -0.42f); var p = Vector3.Lerp(Vector3.Lerp(climbFrom, b, e), Vector3.Lerp(b, c, e), e); var q = Quaternion.Slerp(climbTurn, Quaternion.LookRotation(Vector3.up, -player.forward), Mathf.Clamp01(e * 1.3f)); transform.SetPositionAndRotation(p, q); body.Leg = Mathf.MoveTowards(body.Leg, 0f, dt * 5f);
            for (int i = 0; i < 4; i++) f[i] = DoubleBody.Finger.Mix(first[i], u < 0.6f ? DoubleBody.Open[i] : DoubleBody.Fist[i], Mathf.Clamp01(u * 2f)); body.Pose(p + q * new Vector3(0f, 0.15f, Mathf.Lerp(Behind, 0.10f, e)), q, 1f, f); if (climb < 1f) return; climb = -1f; Going = false; body.Show(false); if (voice) voice.Latch(c); Home?.Invoke();
        }
    }
}
