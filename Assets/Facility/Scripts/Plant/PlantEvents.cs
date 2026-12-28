using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;
using Vanth.Threshold;
using Random = UnityEngine.Random;

namespace Vanth.Facility
{
    /// <summary>
    /// What happens around the player in the Plant. Each thing once, a step or two before the player gets there, in front of them, with a cause that can be found; at least a quarter of a minute
    /// between two, never while something is being worked. Nothing of it can hurt or shut in. In between the building is only a building.
    /// </summary>
    public class PlantEvents : MonoBehaviour
    {
        [Serializable] public class Spot { public string name; public Vector3 at; public float radius = 2.3f; [Tooltip("How far off the middle of the view it may lie, in degrees. 180: need not be seen.")] public float view = 60f; [Tooltip("Seconds without work before it.")] public float calm = 2f; [Tooltip("The height of the floor the player has to be on.")] public float floor; [Tooltip("Its own quiet time after the last one, in seconds. 0: the general one.")] public float gap; [NonSerialized] public bool done; [NonSerialized] public float when; }
        public Spot[] spots = new Spot[0]; public float gap = 14f; public PlantStage stage; public PlantLift lift; public ChainShutter shutter; public BlowerStart blower;
        public AudioClip blow, scrape, hiss, buzz, snap, groan, tick, upstairs, die, flapFall, dust; public AudioClip[] chatter = new AudioClip[0], drip = new AudioClip[0]; public ParticleSystem steam, grit, sparks; public Transform pipe, hook, flap; public Renderer relayLamp, relayFuse; public PlantGlow glow; public Light relayLight, tubeLight; public Renderer tube; public AudioSource tubeBuzz;
        /// <summary>What has happened, in order, with the time and the player's distance (for tests).</summary>
        public readonly List<(string name, float time, float distance)> Log = new List<(string, float, float)>();
        PlayerMovement body; Transform eye; float last = -99f; bool dripping; float nextDrip; Vector3 pipeRest; Quaternion hookRest; bool gallery, returned; Dictionary<string, Func<bool>> may; Dictionary<string, Func<IEnumerator>> run;
        void Start()
        {
            pipeRest = pipe ? pipe.localPosition : Vector3.zero; hookRest = hook ? hook.localRotation : Quaternion.identity;
            may = new Dictionary<string, Func<bool>> { ["shutter"] = () => shutter.Open < 0.02f, ["air"] = () => !stage.Water, ["relay"] = () => !stage.main.Live, ["fan"] = () => blower.Now == BlowerStart.State.Rest && stage.ShaftFree, ["hook"] = () => returned, ["upstairs"] = () => stage.main.Live, ["lamp"] = () => stage.Light && blower.Now == BlowerStart.State.Rest, ["flap"] = () => stage.Air, ["lift"] = () => !stage.main.Live };
            run = new Dictionary<string, Func<IEnumerator>> { ["shutter"] = Shutter, ["air"] = Trapped, ["relay"] = Relay, ["fan"] = Fan, ["hook"] = Hook, ["upstairs"] = Upstairs, ["lamp"] = Lamp, ["flap"] = Flap, ["lift"] = Pointer };
        }
        public bool Done(string n) { foreach (var s in spots) if (s.name == n) return s.done; return false; }
        void Update()
        {
            if (!body) { body = FindAnyObjectByType<PlayerMovement>(); if (body) eye = body.GetComponentInChildren<Camera>().transform; return; } float dt = Time.deltaTime; if (dt <= 0f) return; var p = body.transform.position; if (p.z > 16.2f) gallery = true; else if (gallery && p.z < 15.4f) returned = true;
            if (dripping && drip.Length > 0 && (nextDrip -= dt) < 0f) { nextDrip = Random.Range(1.6f, 4.2f); ThresholdSfx.At(drip[Random.Range(0, drip.Length)], new Vector3(pipe.position.x, 0.05f, pipe.position.z), Random.Range(0.12f, 0.2f), 1f, 12f, Random.Range(0.9f, 1.15f)); }
            foreach (var s in spots)
            {
                if (Time.time - last < (s.gap > 0f ? s.gap : gap) || s.done || !may[s.name]() || !PlantStage.Quiet(s.calm)) { s.when = 0f; continue; } var d = s.at - p; d.y = 0f; float up = Mathf.Abs(p.y - s.floor); if (d.magnitude > s.radius || s.view < 170f && Vector3.Angle(eye.forward, s.at - eye.position) > s.view || up > 0.9f) { s.when = 0f; continue; }
                s.done = true; last = Time.time; Log.Add((s.name, Time.time, d.magnitude)); StartCoroutine(run[s.name]()); break;
            }
        }
        static AudioSource At(AudioClip c, Vector3 p, float v, float near, float far, float pitch = 1f) => c ? ThresholdSfx.At(c, p, v, near, far, pitch) : null;
        /// <summary>One heavy blow from inside, the slats shake; then something of iron slides down and lies.</summary>
        IEnumerator Shutter() { var p = shutter.leaf.position + Vector3.up * 0.9f; At(blow, p, 1f, 3.2f, 60f); shutter.Shake(); if (grit) grit.Play(); yield return new WaitForSeconds(0.85f); At(scrape, p - Vector3.up * 0.7f, 0.42f, 1.8f, 30f); }
        /// <summary>Air that was shut up in the line finds the loose flange.</summary>
        IEnumerator Trapped() { At(hiss, pipe.position, 0.85f, 2.2f, 40f); if (steam) steam.Play(); for (float t = 0f; t < 1.5f; t += Time.deltaTime) { float a = Mathf.Exp(-t * 2.6f); pipe.localPosition = pipeRest + new Vector3(Mathf.Sin(t * 71f), Mathf.Sin(t * 93f), 0f) * (0.007f * a); yield return null; } pipe.localPosition = pipeRest; dripping = true; nextDrip = 2.5f; }
        /// <summary>A relay cannot make up its mind; its lamp burns up and dies.</summary>
        IEnumerator Relay()
        {
            var p = relayLamp.transform.position; float wait = 0.05f; var h = At(buzz, p, 0.34f, 1.2f, 18f); for (int i = 0; i < 13; i++) { if (chatter.Length > 0) At(chatter[i % chatter.Length], p, Random.Range(0.26f, 0.4f), 1.3f, 20f, Random.Range(0.95f, 1.08f)); bool on = i % 2 == 0; glow.Set(relayLamp, on ? PlantGlow.Amber : PlantGlow.Dark); if (relayLight) { relayLight.enabled = on; relayLight.intensity = 0.22f; } yield return new WaitForSeconds(wait); wait = Mathf.Clamp(wait + Random.Range(-0.03f, 0.05f), 0.04f, 0.16f); }
            glow.Set(relayLamp, PlantGlow.Amber * 5f); if (relayLight) { relayLight.enabled = true; relayLight.intensity = 1.5f; } yield return new WaitForSeconds(0.10f); At(snap, p, 0.75f, 2f, 40f); if (sparks) sparks.Play(); if (h) h.Stop(); glow.Set(relayLamp, PlantGlow.Dark); if (relayLight) relayLight.enabled = false; glow.Set(relayFuse, new Color(0.7f, 0.10f, 0.02f)); yield return new WaitForSeconds(1.2f); glow.Set(relayFuse, PlantGlow.Dark);
        }
        /// <summary>Only the clamp held it: the draught in the riser takes the big wheel round by half a turn, and the shaft with it.</summary>
        IEnumerator Fan() { blower.Nudge(); At(groan, blower.fan.position, 0.7f, 2.4f, 40f); yield break; }
        IEnumerator Hook() { var ax = new Vector3(0.45f, 0f, 1f).normalized; float beat = 0f; for (float t = 0f; t < 26f; t += Time.deltaTime) { float a = 3.4f * Mathf.Min(1f, t * 0.7f) * Mathf.Exp(-t * 0.09f), w = t * 1.75f; hook.localRotation = hookRest * Quaternion.AngleAxis(a * Mathf.Sin(w), ax); if (w / Mathf.PI > beat + 0.5f) { beat++; if (a > 0.7f) At(tick, hook.position, 0.10f + 0.05f * a, 2.5f, 36f, Random.Range(0.92f, 1.05f)); } yield return null; } hook.localRotation = hookRest; }
        IEnumerator Upstairs() { At(upstairs, new Vector3(1.5f, 11f, 3.7f), 0.55f, 12f, 90f, 0.82f); yield break; }
        IEnumerator Lamp()
        {
            float full = tubeLight ? tubeLight.intensity : 0f; var house = GetComponent<PlantLight>(); void Set(bool b, float k = 1f) { house.Dress(tube, b); if (tubeLight) { tubeLight.enabled = b; tubeLight.intensity = full * k; } }
            foreach (var (b, s) in new[] { (false, 0.07f), (true, 0.30f), (false, 0.05f), (true, 0.09f), (false, 0.12f), (true, 0.55f), (false, 0.06f), (true, 0.07f) }) { Set(b, b ? 0.8f : 0f); if (b) At(tick, tube.transform.position, 0.14f, 1.4f, 20f, 1.5f); yield return new WaitForSeconds(s); } Set(false); At(die, tube.transform.position, 0.6f, 1.8f, 30f); if (tubeBuzz) tubeBuzz.Stop(); var l = house; l.tubes = Array.FindAll(l.tubes, x => x != tube); for (int i = 0; i < l.power.Length; i++) if (l.power[i] == tubeLight) l.power[i] = null;
        }
        IEnumerator Flap()
        {
            At(flapFall, flap.position, 0.85f, 2.2f, 45f); if (grit) { grit.transform.position = flap.position + Vector3.forward * 0.2f; grit.Play(); } At(dust, flap.position + Vector3.down, 0.35f, 1.6f, 20f); float a = 0f, v = 0f; for (float t = 0f; t < 6f; t += Time.deltaTime) { float dt = Mathf.Min(0.033f, Time.deltaTime); v += (Mathf.Cos(a * Mathf.Deg2Rad) * 640f - v * 0.9f) * dt; a += v * dt; if (a > 118f) { a = 118f; v *= -0.35f; } flap.localRotation = Quaternion.Euler(a, 0f, 0f); if (t > 2f && Mathf.Abs(v) < 2f && Mathf.Abs(a - 90f) < 1f) break; yield return null; }
        }
        IEnumerator Pointer() { lift.Wander(); yield break; }
    }
}
