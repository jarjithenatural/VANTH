using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using Vanth.Flow;
using Vanth.Citadel;

namespace Vanth.TheDouble
{
    /// <summary>
    /// The player's side of the Double, all on one key. On the back: F sets it down. While it stands: hold F and use things, and it learns; let go of F and it
    /// repeats; tap F and it comes home. From further away than three metres every press calls it. Hold Q, from anywhere, and it works several times as fast (DoubleHeat).
    /// </summary>
    public class DoubleTool : MonoBehaviour
    {
        public Parkour.Player.PlayerMovement player; public Camera eye; public DoubleArm arm; public DoubleHome home; public DoubleBody body; public CrawlMap map; public DoubleVoice voice; public DoubleHeat heat;
        [Tooltip("Longer than this and it is a showing, not a tap.")] public float tap = 0.22f; [Tooltip("Further away than this nothing can be shown to it (metres).")] public float near = 3f;
        public enum Where { Back, Out, Coming }
        public Where Is => home.Going ? Where.Coming : arm.Now == DoubleArm.State.Away ? Where.Back : Where.Out;
        public bool Showing { get; private set; }
        /// <summary>Seconds of the present showing.</summary>
        public float Shown => Showing ? Time.time - since : 0f;
        public bool Near => Flat(player.transform.position - body.transform.position).magnitude <= near;
        /// <summary>For tests: as if F were held.</summary>
        public static bool SimulateF, SimulateQ;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => SimulateF = SimulateQ = false;
        Interactor hands; DoubleRecording fresh; float since; bool was, wasQ, pending, justSet, spent, queued; int ticked;
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static bool F { get { if (SimulateF) return true;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current; return kb != null && kb.fKey.isPressed;
#else
                return Input.GetKey(KeyCode.F);
#endif
            } }
        static bool Q { get { if (SimulateQ) return true;
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current; return kb != null && kb.qKey.isPressed;
#else
                return Input.GetKey(KeyCode.Q);
#endif
            } }
        void OnEnable() { Workable.Shown += Seen; }
        void OnDisable() { Workable.Shown -= Seen; }
        void Start() { hands = eye ? eye.GetComponent<Interactor>() : null; }

        void Update()
        {
            if (Time.deltaTime <= 0f) return; bool playing = !GameFlow.Instance || GameFlow.Instance.Current == GameFlow.State.Playing, f = playing && F, press = f && !was, let = !f && was; was = f;
            bool q = playing && Q; heat.Wanted = q && Is == Where.Out && !Showing; if (q && !wasQ && Is == Where.Out) { if (heat.Seized) DoubleHud.Say("dbl.hot"); else if (arm.tape.Empty) DoubleHud.Say("dbl.knowsnothing"); } wasQ = q; if (queued && !heat.Seized) { queued = false; Call(); }
            if (press) Press(); if (pending && f && !Showing && Time.time - since > tap && !spent) { if (heat.Seized) { spent = true; DoubleHud.Say("dbl.hot"); } else Begin(); } if (Showing) { float s = Shown; if (Mathf.FloorToInt(s) > ticked && s < DoubleRecording.Longest) { ticked = Mathf.FloorToInt(s); voice.Tick(body.Wrist); } body.Ring(Mathf.Min(8f, s + 1f), 2.4f); if (s >= DoubleRecording.Longest) Finish(); }
            if (let) { if (Showing) Finish(); else if (pending && !spent && !justSet) Call(); pending = false; }
        }
        void Press()
        {
            pending = false; spent = false; justSet = false; since = Time.time; ticked = 0;
            switch (Is)
            {
                case Where.Coming: return;
                case Where.Back: if (!Spot(out var p, out var q)) { voice.Refuse(eye.transform.position); DoubleHud.Say("dbl.noroom"); return; } var c = eye.transform; arm.SetDown(p, q, c.position + c.right * 0.34f - c.up * 0.52f + c.forward * 0.28f, Quaternion.LookRotation(c.right + c.up * 0.6f, -c.forward), c); body.Ring(0f, 0f); justSet = true; break;
                default: if (!Near) { Call(); return; } break;
            }
            pending = true; fresh = new DoubleRecording(); foreach (var w in Workable.Each) if (w.ByPlayer) Seen(w, true);
        }
        /// <summary>The player has taken or let go of something while F is held. It counts from the moment F went down, before the key is known to be a showing.</summary>
        void Seen(Workable w, bool taken)
        {
            if (!pending || spent) return; float at = Time.time - since; if (!taken) { fresh.Leave(at); return; } if (!arm.Reaches(w.Rest)) { DoubleHud.Say("dbl.far"); return; } fresh.Take(at, w, body.transform);
        }
        void Begin() { Showing = true; arm.Watch(); voice.Tick(body.Wrist); }
        void Finish()
        {
            float s = Mathf.Min(Shown, DoubleRecording.Longest); Showing = false; spent = true; fresh.End(s); body.Ring(0f, 0f); if (fresh.Empty) { DoubleHud.Say("dbl.nothing"); arm.Work(null); } else arm.Work(fresh);
        }
        public void Call() { if (Is != Where.Out) return; if (heat.Seized) { queued = true; pending = false; DoubleHud.Say("dbl.hotcall"); return; } Showing = false; pending = false; body.Ring(0f, 0f); home.Call(arm, player.transform, eye.transform); }

        // ------------------------------------------------------------------ a place for it
        /// <summary>
        /// Where it goes. Beside the handle that the player looks at, on the free side, so that it reaches it and does not stand in the way; else where the player
        /// looks on the floor, else in front of the feet.
        /// </summary>
        public bool Spot(out Vector3 at, out Quaternion turn)
        {
            var feet = Flat(player.transform.position) + Vector3.up * map.floor; Vector3 look = Flat(eye.transform.forward).normalized; Workable w = hands ? hands.Focus as Workable : null; foreach (var x in Workable.Each) if (x.ByPlayer) w = x;
            if (!w) { float best = 46f; foreach (var x in Workable.Each) { var d = Flat(x.Rest - eye.transform.position); if (d.magnitude > 2.4f) continue; float a = Vector3.Angle(look, d); if (a < best && !Physics.Linecast(eye.transform.position, x.Rest + x.Out * 0.25f, ~(1 << 2), QueryTriggerInteraction.Ignore)) { best = a; w = x; } } }
            var ways = new List<Vector3>(); if (w)
            {
                var foot = Flat(w.Rest) + Vector3.up * map.floor; Vector3 o = Flat(w.Out).normalized, s = Vector3.Cross(Vector3.up, o); float side = Vector3.Dot(feet - foot, s) > 0f ? -1f : 1f; foreach (var (a, b) in new[] { (0.40f, 0.42f), (0.52f, 0.46f), (0.30f, 0.52f), (0.64f, 0.40f) }) foreach (float k in new[] { side, -side }) ways.Add(foot + s * (a * k) + o * b);
            }
            if (Physics.Raycast(eye.transform.position, eye.transform.forward, out var hit, 2.4f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.normal.y > 0.99f && Mathf.Abs(hit.point.y - map.floor) < 0.03f && Flat(hit.point - feet).magnitude is > 0.45f and < 1.9f) ways.Add(hit.point);
            foreach (float a in new[] { 0f, 24f, -24f, 50f, -50f, 80f, -80f, 120f, -120f, 180f }) foreach (float r in new[] { 0.85f, 0.62f }) ways.Add(feet + Quaternion.Euler(0f, a, 0f) * look * r);
            foreach (var p in ways) { var to = w ? Flat(w.Rest - p) : look; var q = Quaternion.LookRotation(to.sqrMagnitude > 0.001f ? to.normalized : look); if (w && !arm.Reaches(p, w.Rest) || !Room(p, q)) continue; at = p; turn = q; return true; }
            at = feet; turn = Quaternion.identity; return false;
        }
        readonly Collider[] touch = new Collider[12];
        /// <summary>Flat floor under the whole box, nothing in it, and nothing between it and the player.</summary>
        bool Room(Vector3 p, Quaternion q)
        {
            foreach (var c in new[] { new Vector3(0.09f, 0.2f, 0.09f), new Vector3(-0.09f, 0.2f, 0.09f), new Vector3(0.09f, 0.2f, -0.30f), new Vector3(-0.09f, 0.2f, -0.30f) }) if (!Physics.Raycast(p + q * c, Vector3.down, out var h, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - map.floor) > 0.02f) return false;
            int n = Physics.OverlapBoxNonAlloc(p + q * new Vector3(0f, 0.30f, -0.10f), new Vector3(0.10f, 0.26f, 0.20f), touch, q, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (!touch[i].GetComponentInParent<Parkour.Player.PlayerMovement>() && !touch[i].GetComponentInParent<DoubleBody>()) return false;
            foreach (var d in SinkDoor.All) if (d.Covers(p, 0.25f)) return false;
            var a = player.transform.position + Vector3.up * 0.9f; var b = p + Vector3.up * 0.4f; foreach (var h in Physics.RaycastAll(a, (b - a).normalized, (b - a).magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore)) if (!h.collider.GetComponentInParent<Parkour.Player.PlayerMovement>() && !h.collider.GetComponentInParent<DoubleBody>()) return false; return true;
        }
    }
}
