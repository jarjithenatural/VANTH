using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// The power of the Memory Station, from the two machines beside the bridge to the lift in Room 380:
    ///   machines run alike -> coupling -> transfer switch -> switchgear in the gallery -> Room 380 -> generator set -> lift.
    /// Each step is only possible after the one before, whatever is pulled in whatever order, and each is kept in the save (PostArtifactSave).
    /// Loading puts everything that was done back at once and in silence. Played alone, the scene keeps nothing.
    /// </summary>
    [DefaultExecutionOrder(-20)]      // the save is read before anything here starts to run
    public class StationPower : MonoBehaviour
    {
        public enum Step { Apart, Coupled, PowerOn, GeneratorOn, LiftOn }

        [Header("The two machines and their stand")]
        public TwinMachine one, two;
        public ThrowLever startOne, startTwo, couple;
        public Regulator regulatorOne, regulatorTwo;
        [Tooltip("The sliding half of the coupling, the fork that moves it, and the pointer of the synchroscope.")] public Transform dog, fork, pointer;
        public float dogTravel = 0.159f, forkAngle = 3.3f, coupledSpeed = 1.32f;
        [Tooltip("Over the pointer: lit when the coupling may be closed.")] public SignalLamp together;
        [Header("The transfer switch")]
        public ThrowLever transfer;
        public Transform transferNeedle;
        public SignalLamp[] incoming = new SignalLamp[0];
        [Tooltip("Along the switchgear in the gallery, from the pump hall to Room 380.")] public SignalLamp[] feeders = new SignalLamp[0];
        [Tooltip("Dead tubes on the way that come back.")] public TubeRelight[] tubes = new TubeRelight[0];
        [Tooltip("The short blue light when copper meets copper.")] public Light arc;
        [Header("Room 380")]
        public Room380Light room;
        public GeneratorSet generator;
        public ServiceLift lift;
        public Renderer terminal; public Material terminalOff, terminalWaiting, terminalReady; public Light terminalGlow;
        [Header("Sound")]
        public AudioClip clutch; public AudioClip grind, contactor, relay, starter;
        public AudioMixerGroup output;

        public static StationPower Instance { get; private set; }
        public Step Now { get; private set; }
        /// <summary>For tests: how long the player has been getting nowhere.</summary>
        public float Stuck { get; private set; }
        /// <summary>The coupling lever would go in now.</summary>
        public bool InStep => one.Steady && two.Steady;
        float alike, volts; bool closing; const float Touch = 0.72f;      // how far the teeth travel before they meet

        static bool Has(PostArtifactSave.Flag f) => PostArtifactStage.Instance && PostArtifactSave.Has(f);
        static void Keep(PostArtifactSave.Flag f) { if (PostArtifactStage.Instance) PostArtifactSave.Add(f); }

        void Awake()
        {
            Instance = this; if (arc) arc.enabled = false;
            startOne.Thrown += v => { one.on = v; }; startTwo.Thrown += v => { two.on = v; };
            couple.Ready = () => alike > 0.35f; couple.Refused += () => { Sound(grind, dog.position, one.Speed + two.Speed > 0.3f ? 0.8f : 0.35f, 1f); StartCoroutine(Tap()); }; couple.Thrown += _ => StartCoroutine(Couple());
            transfer.Ready = () => Now >= Step.Coupled; transfer.Thrown += _ => StartCoroutine(PowerOn());
            generator.start.Ready = () => Now >= Step.PowerOn; generator.start.Thrown += _ => { Now = Step.GeneratorOn; Keep(PostArtifactSave.Flag.GeneratorOn); generator.StartUp(); Sound(starter, generator.transform.position, 1f, 1f); };
            generator.feeder.Ready = () => Now >= Step.GeneratorOn && generator.Ready; generator.feeder.Thrown += _ => StartCoroutine(LiftOn());
            lift.feed = generator;
        }

        void Start()
        {
            var s = Has(PostArtifactSave.Flag.LiftOn) ? Step.LiftOn : Has(PostArtifactSave.Flag.GeneratorOn) ? Step.GeneratorOn : Has(PostArtifactSave.Flag.PowerOn) ? Step.PowerOn : Has(PostArtifactSave.Flag.Synchronized) ? Step.Coupled : Step.Apart; Restore(s);
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Puts the whole chain into the state it has after a step, without a sound.</summary>
        public void Restore(Step s)
        {
            StopAllCoroutines(); closing = false; Now = s; bool c = s >= Step.Coupled, p = s >= Step.PowerOn;
            one.coupled = two.coupled = c; one.common = two.common = coupledSpeed; one.setting = regulatorOne.value; two.setting = regulatorTwo.value;
            if (c) { regulatorOne.Set(one.goodAt); regulatorTwo.Set(two.goodAt); one.setting = one.goodAt; two.setting = two.goodAt; }
            one.on = c; two.on = true; startOne.SetInstant(c); startTwo.SetInstant(true); couple.SetInstant(c); one.Running(0.0); two.Running(c ? 0.0 : 0.37);
            startOne.locked = startTwo.locked = regulatorOne.locked = regulatorTwo.locked = c; Dog(c ? 1f : 0f);
            transfer.SetInstant(p); volts = c ? 1f : 0f; foreach (var l in incoming) l.SetInstant(c); foreach (var l in feeders) l.SetInstant(p); foreach (var t in tubes) t.SetInstant(p); room.SetInstant(p);
            generator.powered = p; generator.start.SetInstant(s >= Step.GeneratorOn); generator.SetInstant(s >= Step.GeneratorOn); generator.feeder.SetInstant(s >= Step.LiftOn); generator.liftOut.SetInstant(s >= Step.LiftOn); lift.SetInstant(s >= Step.LiftOn); Screen();
        }

        void Dog(float k) { dog.localPosition = new Vector3(two.wheel.localPosition.x + DogRest - dogTravel * k, dog.localPosition.y, dog.localPosition.z); fork.localRotation = Quaternion.Euler(0f, 0f, forkAngle * (2f * k - 1f)); }
        [Tooltip("Where the sliding half stands when open, seen from the second wheel (metres).")] public float DogRest = -0.615f;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (Now == Step.Apart && !closing) { one.setting = regulatorOne.value; two.setting = regulatorTwo.value; }
            alike = InStep || closing ? alike + dt : 0f; if (together) together.Set(Now == Step.Apart && InStep);
            // whoever works at it and does not get there finds the right place a little wider after a while
            bool busy = Now == Step.Apart && one.on && two.on && !InStep; Stuck = busy ? Stuck + dt : Mathf.Max(0f, Stuck - dt * 0.5f); float help = 0.02f * Mathf.Clamp01((Stuck - 45f) / 20f) + 0.03f * Mathf.Clamp01((Stuck - 90f) / 30f); one.help = two.help = help;
            // the sliding half turns with the second machine; the pointer shows how far the two are apart in their turn
            dog.localRotation = two.wheel.localRotation; float apart = (float)((two.Phase - one.Phase) % 1.0); if (pointer) pointer.localRotation = Quaternion.Euler(0f, 0f, one.Speed < 0.1f && two.Speed < 0.1f ? 180f : -360f * apart);
            volts = Mathf.MoveTowards(volts, Now >= Step.Coupled ? 1f : 0f, dt / 1.6f); if (transferNeedle) transferNeedle.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-120f, 120f, 0.88f * volts + 0.003f * Mathf.Sin(Time.time * 6f) * volts));
        }

        /// <summary>Not yet: the teeth touch, and are thrown back.</summary>
        IEnumerator Tap()
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f) { Dog(Touch * t); yield return null; }
            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { Dog(Touch - 0.10f * Mathf.Abs(Mathf.Sin(t * 60f))); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f) { Dog(Touch * (1f - t)); yield return null; } Dog(0f);
        }

        IEnumerator Couple()
        {
            closing = true; startOne.locked = startTwo.locked = regulatorOne.locked = regulatorTwo.locked = true;
            // the friction cone pulls the second machine into the turn of the first
            for (float t = 0f; t < 2.6f; t += Time.deltaTime)
            {
                double d = (one.Phase - two.Phase) % 1.0; if (d > 0.5) d -= 1.0; if (d < -0.5) d += 1.0; if (System.Math.Abs(d) < 0.004) break; two.Nudge(System.Math.Sign(d) * System.Math.Min(System.Math.Abs(d), 0.32 * Time.deltaTime));
                Dog(Touch * 0.96f * Mathf.Clamp01(t / 0.4f)); yield return null;
            }
            two.Nudge(System.Math.Round(two.Phase - one.Phase) - (two.Phase - one.Phase)); one.common = two.common = one.nominal; one.coupled = two.coupled = true;
            Sound(clutch, dog.position, 1f, 1f); for (float t = 0f; t < 1f; t += Time.deltaTime / 0.09f) { Dog(Mathf.Lerp(Touch, 1f, t)); yield return null; } Dog(1f);
            Now = Step.Coupled; closing = false; Keep(PostArtifactSave.Flag.Synchronized);
            yield return new WaitForSeconds(0.75f); Sound(contactor, transfer.transform.position, 1f, 1f); one.common = two.common = coupledSpeed;
            foreach (var l in incoming) { l.Set(true); yield return new WaitForSeconds(0.16f); }
        }

        IEnumerator PowerOn()
        {
            Now = Step.PowerOn; Keep(PostArtifactSave.Flag.PowerOn); Sound(contactor, transfer.transform.position, 1f, 0.92f);
            if (arc) { arc.enabled = true; float p = arc.intensity; for (float t = 0f; t < 0.16f; t += Time.deltaTime) { arc.intensity = p * (1f - t / 0.16f); yield return null; } arc.enabled = false; arc.intensity = p; }
            yield return new WaitForSeconds(0.45f); int tube = 0;
            for (int i = 0; i < feeders.Length; i++)
            {
                feeders[i].Set(true); Sound(relay, feeders[i].transform.position, 0.9f, Random.Range(0.92f, 1.06f)); if (tube < tubes.Length && tubes[tube].after == i) tubes[tube++].Relight(); yield return new WaitForSeconds(0.24f);
            }
            for (; tube < tubes.Length; tube++) { yield return new WaitForSeconds(0.3f); tubes[tube].Relight(); }
            yield return new WaitForSeconds(0.35f); Sound(contactor, room.transform.position, 1f, 1.05f); generator.powered = true; room.PowerUp(); Screen();
        }

        IEnumerator LiftOn()
        {
            Now = Step.LiftOn; Keep(PostArtifactSave.Flag.LiftOn); generator.liftOut.Set(true); generator.load = 0.35f; yield return new WaitForSeconds(0.5f); lift.PowerUp(); Screen(); yield return new WaitForSeconds(0.7f); generator.load = 0f;
        }

        void Screen()
        {
            if (!terminal) return; terminal.sharedMaterial = Now >= Step.LiftOn ? terminalReady : Now >= Step.PowerOn ? terminalWaiting : terminalOff; if (terminalGlow) terminalGlow.enabled = Now >= Step.PowerOn;
        }
        void Sound(AudioClip c, Vector3 at, float v, float p) { if (!c) return; var s = ThresholdSfx.At(c, at, v, 3f, 70f, p); if (s) s.outputAudioMixerGroup = output; }
    }
}
