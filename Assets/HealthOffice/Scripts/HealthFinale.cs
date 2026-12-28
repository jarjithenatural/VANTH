using System.Collections;
using UnityEngine;
using Vanth.Carry;
using Vanth.Citadel;
using Vanth.District;
using Vanth.Flow;
using Vanth.Messaging;
using Vanth.PostArtifact;
using Vanth.Threshold;

namespace Vanth.Health
{
    /// <summary>
    /// The end of the chapter, begun by taking the vaccine. The blower, which had to cool that shelf to the last, gives up: every door goes free, no wing holds air any
    /// more. Lamps go out behind the player, battery lamps show the way to the lift. Nothing can hurt them. As the lift shuts, the last lamp of the hall
    /// goes out. The car rises, the friend writes, and the picture goes black.
    /// </summary>
    public class HealthFinale : Interactable
    {
        public ItemDefinition item; public GameObject shown; public ArrivalLift lift; public HauntDirector director; public HealthSound sound; public HealthTalk talk; public string lastTalk = "";
        [Tooltip("Battery lamps, in the order in which they are passed.")] public SignalLamp[] exits = new SignalLamp[0]; [Tooltip("The queue of suitcases in the hall, from the desk to the lift, and where the last one stands afterwards.")] public Transform[] queue = new Transform[0]; public Vector3 inTheLift;
        public AudioClip take, die, hit, relay, close; [Tooltip("Inside the car (world).")] public Bounds car; public int checkpoint = 115;
        public enum Part { Before, Taken, Dark, Hall, Closing, Rising, Over }
        public Part Now { get; private set; }
        /// <summary>0 open to 1 shut.</summary>
        public float Doors { get; private set; }
        float still; bool counted;

        public override string Verb => "act.take";
        public override bool CanInteract(Vector3 eye) => Now == Part.Before;
        public override void Interact() { if (Now == Part.Before) StartCoroutine(Taken()); }
        /// <summary>A journey that was left after the case was taken goes on from the cold store.</summary>
        public void Resume() { if (Now != Part.Before) return; Has(); AirSystem.Instance.Die(); Now = Part.Dark; StartCoroutine(Dark(1.5f)); }
        void Has() { if (shown) shown.SetActive(false); var i = Inventory.Instance; if (i && item && !i.Has(item.id)) i.Add(item); }

        IEnumerator Taken()
        {
            Now = Part.Taken; Has(); HealthSave.Add(HealthSave.Flag.Case); HealthSave.Checkpoint = checkpoint; if (director) director.Off = true; ThresholdSfx.At(take, FocusPoint, 0.8f, 1.5f, 25f, 1f);
            yield return new WaitForSeconds(2.4f); var ear = HealthStage.Instance.Look.playerCamera.transform; var s = ThresholdSfx.At(die, sound.blower.position, 1f, 30f, 200f, 1f); if (s) s.spatialBlend = 0.55f;      // heard through the whole building
            yield return new WaitForSeconds(0.5f); foreach (var l in HealthLamps.Instance.lamps) HealthLamps.Instance.Dip(l, Random.Range(0.02f, 0.25f), Random.Range(1.5f, 4f)); AirSystem.Instance.Die(); yield return new WaitForSeconds(4.5f); Now = Part.Dark; yield return Dark(0.6f);
        }

        IEnumerator Dark(float wait)
        {
            if (director) director.Off = true; if (talk) talk.SkipTo(lastTalk); Queue(); yield return new WaitForSeconds(wait); for (int i = 0; i < exits.Length; i++) { if (exits[i]) exits[i].Set(true); if (i < 4) yield return new WaitForSeconds(0.35f); }
            var st = HealthStage.Instance; var h = HealthLamps.Instance; float next = Time.time + 2f; int hall = st.Index("Hall"); sound.Dread = 0.35f;
            while (st.Room != hall)
            {
                still = st.Player.HorizontalSpeed < 0.4f ? still + Time.deltaTime : 0f;
                if (Time.time > next && !st.Quiet)
                {
                    next = Time.time + Random.Range(1.0f, 2.4f); foreach (var l in h.lamps) if (l && l.wing > 1 && l.room != st.Room && l.wing != st.Wing && (l.transform.position - st.Player.transform.position).sqrMagnitude > 200f && l.wing > st.Wing) h.Kill(l, false);
                    var b = h.Behind(st.Look.playerCamera.transform, st.Room, 4.5f, 60f); if (b) h.Kill(b, true, 0.32f); else if (still > 9f) { still = 5f; var n = h.Nearest(st.Player.transform.position, st.Room); if (n && h.Burning(st.Room) > 1) h.Kill(n, true, 0.32f); }
                }
                yield return null;
            }
            Now = Part.Hall; StartCoroutine(HallDark()); while (!Inside()) yield return null; yield return Leave();
        }
        void Queue() { if (counted || queue.Length == 0) return; counted = true; var at = new Vector3[queue.Length]; var turn = new Quaternion[queue.Length]; for (int i = 0; i < at.Length; i++) { at[i] = queue[i].position; turn[i] = queue[i].rotation; } for (int i = 0; i < at.Length; i++) { bool last = i == at.Length - 1; var p = last ? inTheLift : at[i + 1]; p.y = at[i].y; queue[i].SetPositionAndRotation(p, last ? turn[i] : turn[i + 1]); } }
        IEnumerator HallDark()
        {
            var h = HealthLamps.Instance; var st = HealthStage.Instance; int hall = st.Index("Hall"); yield return new WaitForSeconds(1.2f); var l = new System.Collections.Generic.List<HealthLamp>(); foreach (var q in h.lamps) if (q && q.room == hall && !q.dead && q.name != "Hall_Last") l.Add(q); l.Sort((a, b) => HealthStage.Plan(b.transform.position).x.CompareTo(HealthStage.Plan(a.transform.position).x));
            foreach (var q in l) { while (st.Quiet) yield return null; h.Kill(q, true, 0.4f); yield return new WaitForSeconds(Random.Range(0.55f, 1.0f)); }
        }
        bool Inside() { var p = HealthStage.Instance.Player.transform.position + Vector3.up * 0.9f; return car.Contains(p); }

        IEnumerator Leave()
        {
            var st = HealthStage.Instance; Now = Part.Closing; Vector3 up = lift.upper.localPosition, low = lift.lower.localPosition; void Snd(AudioClip c, float v, float p) { var a = ThresholdSfx.At(c, lift.doorway, v, 2.6f, 60f, p); if (a) a.outputAudioMixerGroup = lift.output; }
            yield return new WaitForSeconds(0.7f); Snd(relay, 0.8f, 1f); yield return new WaitForSeconds(0.35f); Snd(close, 1f, 1f); bool last = false; float t = 0f;
            while (t < 1f)
            {
                bool ok = Inside(); t = Mathf.Clamp01(t + Time.deltaTime / lift.seconds * (ok ? 1f : -1.4f)); if (t <= 0f && !ok) { while (!Inside()) yield return null; Snd(close, 1f, 1f); } float k = t * t * (3f - 2f * t); Doors = k; lift.upper.localPosition = up + Vector3.down * (lift.travel * k); lift.lower.localPosition = low + Vector3.up * (lift.travel * k);
                if (!last && t > 0.16f) { last = true; StartCoroutine(LastLamp()); } yield return null;
            }
            Now = Part.Rising; yield return new WaitForSeconds(1.6f); var feel = RideFeel.On(st.Look); Snd(hit, 0.8f, 0.8f); if (feel) feel.Knock(-0.012f); sound.Dread = 0f; yield return new WaitForSeconds(2.2f);
            Snd(lift.brake, 0.9f, 1f); if (feel) feel.Knock(-0.02f); lift.motor.pitch = 0.7f; for (float q = 0f; q < 1f; q += Time.deltaTime / 2.4f) { lift.motor.volume = 0.55f * q; lift.motor.pitch = 0.7f + 0.3f * q; lift.effort = q; if (feel) { feel.speed = q; feel.shake = 1.4f * q; feel.lift = -0.03f * Mathf.Sin(q * Mathf.PI); } yield return null; }
            var m = Messenger.Instance; bool writes = m && m.Lit && lastTalk != "" && (m.Finished || m.Began(lastTalk)); if (writes) { HealthSave.Do("talk." + lastTalk); m.Begin(lastTalk); }
            float begun = Time.time; while (Time.time - begun < (writes ? 10f : 7f) || writes && Time.time - begun < 75f && !(m.Finished && !m.Reading)) yield return null; yield return new WaitForSeconds(2f);
            // it goes on rising, and the lamps give up
            var lamps = new LampSet(lift.lamps, lift.lampFaces); yield return lamps.Dip(0.08f, 0.2f); yield return lamps.Dip(0.25f, 0.8f); yield return new WaitForSeconds(0.9f); yield return lamps.Dip(0.06f, 0f); for (float q = 0f; q < 1f; q += Time.deltaTime / 2.5f) { lift.motor.volume = 0.55f * (1f - q); lift.motor.pitch = 1f - 0.5f * q; if (feel) feel.speed = 1f - q; yield return null; }
            Now = Part.Over; HealthSave.Add(HealthSave.Flag.Done); yield return new WaitForSeconds(1.5f); var flow = GameFlow.Instance; if (flow) flow.TravelTo(string.IsNullOrEmpty(flow.titleScene) ? "VANTH_Suspended" : flow.titleScene);
        }
        /// <summary>The one lamp that still burns in the hall sinks and goes out while the doors meet.</summary>
        IEnumerator LastLamp()
        {
            var h = HealthLamps.Instance; foreach (var l in h.lamps) if (l && l.name == "Hall_Last") h.Dip(l, 0.55f, 2f); yield return new WaitForSeconds(1.6f); foreach (var l in h.lamps) if (l && l.name == "Hall_Last") h.Kill(l);
        }
    }
}
