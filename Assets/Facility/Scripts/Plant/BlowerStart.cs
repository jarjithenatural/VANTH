using System;
using UnityEngine;
using Vanth.TheDouble;
using Vanth.Threshold;

namespace Vanth.Facility
{
    /// <summary>
    /// The start of the main blower. The flywheel is wound up by hand; a hand alone never gets it into the green, overdrive does. The clutch gives its strength to the shaft. Only if the four
    /// conditions are met and the wheel is fast enough does the motor catch; then it needs the damper shut until it runs at full speed. Every failure ends at rest, and it can be tried again.
    /// </summary>
    public class BlowerStart : MonoBehaviour
    {
        public enum State { Rest, Coasting, RunningUp, Running }
        public SurgeWheel flywheel; public DamperWheel damper; public PlantButton clutchLever; public Transform clutch, fan, shaft, starterShaft, needleStart, needleBlow, needleAir; [Tooltip("Strength of the wheel it needs.")] public float enough = 0.66f; [Tooltip("Degrees per second at full speed, and seconds to get there.")] public float full = 1500f, runUp = 9f;
        public AudioSource motor, air, bearing; public AudioClip engage, growl, screech, drop, catches; public State Now { get; private set; } public bool Air { get; private set; } /// <summary>0 at rest, 1 full speed.</summary>
        public float Speed { get; private set; } public float Flow { get; private set; } public int Tries { get; private set; } public string Last { get; private set; } = ""; public event Action Runs, Blows; float lever, nS, nB, nA, nudge; bool pulled;
        /// <summary>A draught moves the wheel a little (0 to 1, sinks by itself).</summary>
        public void Nudge() => nudge = 1f;
        void Start() { clutchLever.Can = () => Now == State.Rest && Speed < 0.05f; clutchLever.pressed.AddListener(Pull); }
        void Fail(string why, string say) { Last = why; DoubleHud.Say(say, 3f); }
        public void Pull()
        {
            var s = PlantStage.Now; if (Now != State.Rest) return; Tries++; float spin = flywheel.Spin; pulled = true; if (engage) ThresholdSfx.At(engage, flywheel.transform.position, 0.75f, 3f, 60f);
            if (!s.ShaftFree) { if (spin > 0.05f && screech) ThresholdSfx.At(screech, shaft.position, 0.7f, 3f, 60f); flywheel.Set(0f); pulled = false; Fail("locked", "pla.locked"); return; }
            float given = Mathf.Max(spin, flywheel.Current * 0.5f); flywheel.Set(spin * 0.18f); Speed = Mathf.Max(Speed, given * 0.42f); if (!s.Ready) { Now = State.Coasting; Fail("lamps", "pla.lamps"); return; }
            if (spin < enough) { Now = State.Coasting; if (growl) ThresholdSfx.At(growl, shaft.position, 0.8f, 4f, 70f); Fail("weak", "pla.weak"); return; } Now = State.RunningUp; Last = "caught"; if (catches) ThresholdSfx.At(catches, shaft.position, 0.9f, 4f, 80f); if (motor) motor.Play(); if (bearing) bearing.Play();
        }
        void Trip(string why, string say) { Now = State.Coasting; Air = false; if (drop) ThresholdSfx.At(drop, shaft.position, 0.9f, 4f, 80f); Fail(why, say); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; var s = PlantStage.Now; if (!s) return;
            switch (Now)
            {
                case State.Coasting: Speed = Mathf.MoveTowards(Speed, 0f, dt / 5.5f); if (Speed <= 0f) { Now = State.Rest; pulled = false; } break;
                case State.RunningUp: Speed = Mathf.MoveTowards(Speed, 1f, dt / runUp); if (!s.Current || !s.Water) Trip("lamps", "pla.lamps"); else if (damper.Gap > 0.12f && Speed < 0.93f) Trip("load", "pla.load"); else if (Speed >= 1f) { Now = State.Running; Last = "runs"; pulled = false; Runs?.Invoke(); } break;
                case State.Running: if (!s.Current || !s.Water) Trip("lamps", "pla.lamps"); else if (!Air && damper.Gap > 0.9f) { Air = true; Last = "air"; Blows?.Invoke(); } break;
            }
            Flow = Mathf.MoveTowards(Flow, Speed * damper.Gap, dt * 0.45f); nudge = Mathf.MoveTowards(nudge, 0f, dt / 2.6f); float turn = full * Mathf.Pow(Speed, 0.85f) + 74f * Mathf.Sin(Mathf.PI * nudge); if (turn > 0.01f) { fan.Rotate(Vector3.right, turn * dt, Space.Self); shaft.Rotate(Vector3.right, turn * dt, Space.Self); }
            if (starterShaft && flywheel) starterShaft.localRotation = flywheel.wheel.localRotation; if (motor) { float v = Now is State.RunningUp or State.Running ? Mathf.Lerp(0.35f, 0.62f, Speed) : Speed * 0.35f; motor.volume = Mathf.MoveTowards(motor.volume, v, dt); motor.pitch = Mathf.Lerp(0.42f, 1f, Speed); if (motor.isPlaying && Speed <= 0.01f && Now == State.Rest) motor.Stop(); } if (bearing) { bearing.volume = 0.25f * Speed; if (bearing.isPlaying && Speed <= 0f) bearing.Stop(); }
            if (air) { air.volume = 0.60f * Flow + 0.10f * Speed; air.pitch = Mathf.Lerp(0.6f, 1f, Speed); if (air.volume > 0.002f && !air.isPlaying) air.Play(); else if (air.volume <= 0.002f && air.isPlaying) air.Stop(); }
            lever = Mathf.MoveTowards(lever, pulled ? 1f : 0f, dt * 5f); clutch.localRotation = Quaternion.Euler(Mathf.Lerp(16f, -26f, Mathf.SmoothStep(0f, 1f, lever)), 0f, 0f); float Go(ref float n, float to) { n = Mathf.Lerp(n, to, 1f - Mathf.Exp(-6f * dt)); return n; } needleStart.localRotation = Dial.Turn(Go(ref nS, flywheel.Current * 0.96f)); needleBlow.localRotation = Dial.Turn(Go(ref nB, Speed * 0.965f + (Speed > 0.9f ? Mathf.Sin(Time.time * 5.3f) * 0.003f : 0f))); needleAir.localRotation = Dial.Turn(Go(ref nA, Flow * 0.93f));
        }
    }
}
