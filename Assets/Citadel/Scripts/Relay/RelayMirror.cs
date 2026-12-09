using System;
using System.Collections;
using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// THE LIGHT RELAY: a polished stone-and-silver panel on a turntable. Each use turns it one notch (22.5°, so the
    /// reflected light swings 45°) within the range cut into its plinth; past the last notch it grinds back to the
    /// first. Only the polished face reflects: light striking the stone back stops there.
    ///
    /// The face may be tilted (pitched up or down), so light can be sent up a shaft or brought level again. And
    /// some panels in the Lantern Well are damaged, always in the same, readable way:
    ///  - CRACKED: a crack runs across the face. The light splits: most goes where the face sends it, a weaker
    ///    share leaves off the cracked facet ('crackYaw' further round). Weak light wakes lumen stone, never a lens.
    ///  - MISALIGNED: the plate has slipped in its mount. It sits twisted ('misYaw') and tipped ('misPitch'), so
    ///    every notch sends the light a little askew and climbing (or falling).
    ///  - UNSTABLE: the pivot is worn. A moment after each turn the panel creaks and slowly sags 'sag' degrees,
    ///    then holds. It always sags the same way and the same amount: turn it one notch past where you want it.
    ///  - PARTIAL: a piece of the face is gone. Only the part of the plate between intactMin and intactMax (local x,
    ///    metres) reflects; light that meets the empty part passes straight through the frame.
    /// </summary>
    public class RelayMirror : Interactable
    {
        public enum Damage { Intact, Cracked, Misaligned, Unstable, Partial }

        [Tooltip("Turns about world Y.")]
        public Transform turntable;
        [Tooltip("The polished plate (its transform's forward is the face's outward normal). A beam hitting this collider from the front is reflected.")]
        public Collider plate;
        [Tooltip("Visible plate mesh (shakes a little while an unstable panel sags; the collider does not).")]
        public Transform plateVisual;
        [Tooltip("World yaw of the face normal at each notch, in turning order.")]
        public float[] yaws = { 0f };
        public int startIndex;
        public float stepSeconds = 0.85f, returnSeconds = 1.9f;
        [Tooltip("The old corner mirrors: they reflect, but nothing turns them.")]
        public bool fixedInPlace;
        [Tooltip("Pitch of the face normal (degrees, + = facing up). 45 sends level light straight up; -45 brings rising light level.")]
        public float tilt;

        [Header("Damage")]
        public Damage damage = Damage.Intact;
        [Tooltip("Cracked: the facet's normal is this much further round (degrees about the plate's up).")]
        public float crackYaw = 15f;
        [Tooltip("Cracked: share of the light leaving by the true face, and by the cracked facet.")]
        public float crackMain = 0.62f, crackSplit = 0.34f;
        [Tooltip("Misaligned: the plate's twist and tip in its mount (degrees).")]
        public float misYaw = 11.25f, misPitch = 7f;
        [Tooltip("Unstable: degrees it sags after each turn, the wait before it starts, and how long it takes.")]
        public float sag = -22.5f, sagDelay = 1.2f, sagSeconds = 7f;
        [Tooltip("Partial: the reflecting part of the plate, along its local x (metres from its centre).")]
        public float intactMin = -0.95f, intactMax = 0.95f;

        public int Index { get; private set; }
        public bool Moving { get; private set; }
        /// <summary>An unstable panel still sagging after a turn.</summary>
        public bool Settling { get; private set; }
        public bool Locked { get; set; }
        public Vector3 Normal => plate != null ? plate.transform.forward : (turntable != null ? turntable.forward : transform.forward);
        /// <summary>The cracked facet's outward normal.</summary>
        public Vector3 CrackNormal => Quaternion.AngleAxis(crackYaw, plate != null ? plate.transform.up : Vector3.up) * Normal;
        public float SagProgress { get; private set; }
        public event Action Turned;
        float yaw;
        AudioSource creak;

        void Awake()
        {
            if (plate != null) plate.transform.localRotation = PlateLocal();
            SetIndexInstant(startIndex);
        }

        /// <summary>The plate's pitch and twist inside its turntable.</summary>
        Quaternion PlateLocal()
        {
            float p = tilt + (damage == Damage.Misaligned ? misPitch : 0f);
            float y = damage == Damage.Misaligned ? misYaw : 0f;
            return Quaternion.Euler(-p, y, 0f);
        }

        public override string Verb => "act.turn";
        public override bool CanInteract(Vector3 eye) => !Locked && !Moving && !fixedInPlace;
        public override void Interact() { if (!Locked && !Moving && !fixedInPlace) { StopAllCoroutines(); Settling = false; StartCoroutine(Turn((Index + 1) % yaws.Length)); } }

        /// <summary>Does the plate reflect at this world point? (Only the partial panel ever says no.)</summary>
        public bool Reflects(Vector3 world)
        {
            if (damage != Damage.Partial || plate == null) return true;
            float x = plate.transform.InverseTransformPoint(world).x;
            return x >= intactMin && x <= intactMax;
        }

        public void SetIndexInstant(int i)
        {
            StopAllCoroutines(); Moving = false; Settling = false;
            Index = Mathf.Clamp(i, 0, yaws.Length - 1);
            SagProgress = damage == Damage.Unstable ? 1f : 0f;
            yaw = yaws[Index] + (damage == Damage.Unstable ? sag : 0f);
            Apply();
        }

        /// <summary>Turn (animated) to a notch, e.g. when the chamber is reset.</summary>
        public void TurnTo(int i)
        {
            i = Mathf.Clamp(i, 0, yaws.Length - 1);
            if (i == Index && !Moving && !Settling && damage != Damage.Unstable) return;
            StopAllCoroutines(); Settling = false;
            StartCoroutine(Turn(i));
        }

        void Apply()
        {
            if (turntable != null) turntable.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
        }

        IEnumerator Turn(int next)
        {
            Moving = true;
            float from = yaw, delta = Mathf.DeltaAngle(from, yaws[next]);
            bool back = Mathf.Abs(Mathf.DeltaAngle(yaws[Index], yaws[next])) > 30f;
            float dur = back ? returnSeconds : stepSeconds;
            Vector3 at = FocusPoint;
            CitadelSfx.At(CitadelSfx.Clank(), at, 0.35f, 5f, 90f, back ? 0.62f : 0.85f);
            if (back) CitadelSfx.At(CitadelSfx.Grind(1.9f), at, 0.55f, 6f, 120f, 1.25f);
            int ticks = back ? 0 : 3, ticked = 0;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                float e = back ? Mathf.SmoothStep(0f, 1f, k) : 1f - Mathf.Pow(1f - Mathf.SmoothStep(0f, 1f, k), 1.6f);
                yaw = from + delta * e;
                Apply();
                // The ratchet clicks as each tooth passes.
                if (ticked < ticks && k > (ticked + 0.5f) / (ticks + 0.5f)) { ticked++; CitadelSfx.At(CitadelSfx.Ratchet(), at, 0.5f, 4f, 60f, 0.9f + 0.08f * ticked); }
                yield return null;
            }
            Index = next;
            yaw = yaws[next];
            SagProgress = 0f;
            Apply();
            CitadelSfx.At(CitadelSfx.Thud(), at, 0.28f, 5f, 80f, 2.6f);
            Moving = false;
            Turned?.Invoke();
            if (damage == Damage.Unstable) StartCoroutine(Sag());
        }

        /// <summary>The worn pivot gives: a creak, then a slow slide of 'sag' degrees, a faint shiver, a dull stop.</summary>
        IEnumerator Sag()
        {
            Settling = true;
            yield return new WaitForSeconds(sagDelay);
            Vector3 at = FocusPoint;
            CitadelSfx.At(CitadelSfx.Ratchet(), at, 0.35f, 4f, 50f, 0.45f);
            StartCreak();
            float baseYaw = yaws[Index];
            for (float t = 0f; t < sagSeconds; t += Time.deltaTime)
            {
                SagProgress = Mathf.SmoothStep(0f, 1f, t / sagSeconds);
                yaw = baseYaw + sag * SagProgress;
                Apply();
                Shiver(0.5f);
                if (creak) creak.volume = 0.16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / sagSeconds)) + 0.03f;
                yield return null;
            }
            SagProgress = 1f; yaw = baseYaw + sag; Apply(); Shiver(0f);
            if (creak) creak.Stop();
            CitadelSfx.At(CitadelSfx.Thud(), at, 0.22f, 4f, 60f, 1.9f);
            Settling = false;
            Turned?.Invoke();
        }

        void StartCreak()
        {
            if (creak == null)
            {
                creak = gameObject.AddComponent<AudioSource>();
                creak.clip = CitadelSfx.Grind(3.2f); creak.loop = true; creak.pitch = 1.9f;
                creak.spatialBlend = 1f; creak.rolloffMode = AudioRolloffMode.Linear; creak.minDistance = 3f; creak.maxDistance = 40f; creak.dopplerLevel = 0f;
            }
            creak.volume = 0.03f; creak.Play();
        }

        /// <summary>A visible tremor in the plate only (the collider and the light keep the true angle).</summary>
        void Shiver(float k)
        {
            if (plateVisual == null) return;
            if (k <= 0f) { plateVisual.localRotation = Quaternion.identity; return; }
            float a = (Mathf.PerlinNoise(Time.time * 11f, 3.1f) - 0.5f) * 0.9f * k;
            float b = (Mathf.PerlinNoise(Time.time * 13f, 7.7f) - 0.5f) * 0.6f * k;
            plateVisual.localRotation = Quaternion.Euler(a, 0f, b);
        }

        void Update()
        {
            // An unstable panel never quite rests: the faintest tremor, even when settled.
            if (damage == Damage.Unstable && !Settling && !Moving) Shiver(0.12f);
        }
    }
}
