using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// Something to get inside and shut: a steel locker left standing against the stone, or the gutted housing of a
    /// machine with a hatch. Getting in is a short first-person movement (step in and turn, or crawl in under the
    /// hatch), then the door is pulled shut. Inside you cannot move, only look a little, through the slats or the
    /// grille, which are real gaps in the steel: you see what is outside, and you see it come.
    ///
    /// Noise: shutting yourself in quickly clangs (crouch while you press to do it slowly and almost silently, which
    /// takes longer); turning your head hard inside knocks against the steel. The stalker hears both on the bus like
    /// any other sound, and remembers which cabinet it came from.
    ///
    /// The stalker checks these like any hiding place: it comes, puts its face to the slats and listens. It tears the
    /// door open only with reason: it watched you get in, it has a lot to go on, or it heard this one lately. Quiet
    /// and unseen, you are safe in here; seen going in, you are not.
    /// </summary>
    public class HideProp : Interactable
    {
        public enum Kind { Locker, Machine }
        public static new readonly List<HideProp> All = new List<HideProp>();
        /// <summary>The one the player is in, or null.</summary>
        public static HideProp Occupied { get; private set; }
        /// <summary>Raised the moment the player is shut inside (the stalker, if watching, notes which).</summary>
        public static event System.Action<HideProp> PlayerEntered;

        public Kind kind = Kind.Locker;
        [Header("Parts (made by the installer)")]
        [Tooltip("The door or hatch pivot; it swings about doorAxis (local).")]
        public Transform door;
        public Vector3 doorAxis = Vector3.up;
        public float doorOpenAngle = 105f;
        [Tooltip("Feet inside, facing out.")] public Transform seat;
        [Tooltip("The eye inside, looking out through the gaps.")] public Transform eye;
        [Tooltip("An eye pose just outside, looking in (where the movement in starts).")] public Transform approach;
        [Tooltip("Optional middle pose (turning round inside the locker).")] public Transform turn;
        [Tooltip("Feet outside when you leave, facing out.")] public Transform exitPoint;
        [Tooltip("Where the stalker stands to check it, on its floor.")] public Transform inspect;
        [Tooltip("The slats or grille the stalker puts its face to.")] public Transform vent;
        [Tooltip("The door's edge the stalker grabs.")] public Transform handle;

        [Header("Sound (metres the sound carries)")]
        public float quickNoise = 15f;
        public float carefulNoise = 3.5f;
        public float knockNoise = 5f;
        [Tooltip("Turning your head faster than this inside knocks against the steel (degrees per second).")]
        public float knockTurnRate = 260f;

        [Header("Feel")]
        public float quickTime = 1.0f, carefulTime = 2.6f;
        public Vector2 lookYaw = new Vector2(-40f, 40f), lookPitch = new Vector2(-25f, 18f);
        [Tooltip("How long the stalker takes to tear it open (s).")]
        public float openTime = 1.1f;

        /// <summary>The player is in this one.</summary>
        public bool Occupant => Occupied == this && inside;
        /// <summary>Shut in: nothing of you can be seen from outside.</summary>
        public bool ConcealsFully => inside && doorShut;
        /// <summary>The stalker has its face to it right now.</summary>
        public bool BeingListenedTo { get; private set; }
        public bool Busy => busy;
        public int Entries { get; private set; }
        public int Knocks { get; private set; }
        public Vector3 InspectPoint => inspect ? inspect.position : transform.position + transform.forward * 1.4f;
        public Vector3 InspectFocus => vent ? vent.position : transform.position + Vector3.up * 1.6f;
        public Vector3 HandlePoint => handle ? handle.position : InspectFocus;

        Interactor inter; PlayerMovement pm; PlayerCameraController cc; PlayerInputReader ir; PlayerNoise pn; Camera cam; Transform pivot;
        bool busy, inside, doorShut = true, selfTeleport, careful;
        float doorAngle, yaw, pitch, savedPitch, savedNear, enteredAt, knockReady;
        Quaternion doorRest; AudioSource doorAudio;
        Coroutine doorAnim;

        protected override void OnEnable() { base.OnEnable(); if (!All.Contains(this)) All.Add(this); }
        protected override void OnDisable() { base.OnDisable(); All.Remove(this); if (Occupied == this) Release(); }

        void Awake()
        {
            if (door) doorRest = door.localRotation;
            var ag = new GameObject("DoorSound"); ag.transform.SetParent(transform, false);   // its own object: the sound is moved to the handle, never the cabinet
            doorAudio = ag.AddComponent<AudioSource>();
            doorAudio.spatialBlend = 1f; doorAudio.rolloffMode = AudioRolloffMode.Logarithmic; doorAudio.minDistance = 2f; doorAudio.maxDistance = 60f; doorAudio.dopplerLevel = 0f; doorAudio.playOnAwake = false;
        }

        bool Bind()
        {
            if (pm == null) pm = FindAnyObjectByType<PlayerMovement>();
            if (pm == null) return false;
            cc = pm.GetComponent<PlayerCameraController>(); ir = pm.GetComponent<PlayerInputReader>(); pn = pm.GetComponent<PlayerNoise>();
            pivot = cc ? cc.cameraPivot : null; cam = cc ? cc.playerCamera : pm.GetComponentInChildren<Camera>();
            inter = cam ? cam.GetComponent<Interactor>() : null;
            return pivot != null;
        }

        public static HideProp Near(Vector3 p, float radius)
        {
            HideProp best = null; float bd = radius * radius;
            foreach (var h in All) { if (h == null) continue; float d = (h.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; best = h; } }
            return best;
        }

        // ------------------------------------------------------------------ interaction
        public override string Verb => kind == Kind.Machine ? "act.crawl" : "act.hide";
        public override bool CanInteract(Vector3 eyePos) => !busy && Occupied == null && Bind() && pm.IsGrounded && pm.enabled;
        public override void Interact() { if (CanInteract(Vector3.zero)) StartCoroutine(Enter(pm.IsCrouching)); }

        // ------------------------------------------------------------------ getting in
        IEnumerator Enter(bool slow)
        {
            busy = true; careful = slow; Occupied = this; Entries++;
            if (pn) pn.enabled = false;
            if (cc) cc.enabled = false;
            if (inter) inter.enabled = false;
            pm.enabled = false;
            savedPitch = NormalizedPitch(pivot.localEulerAngles.x);
            if (cam) { savedNear = cam.nearClipPlane; cam.nearClipPlane = 0.03f; }

            Vector3 p0 = pivot.position; Quaternion r0 = pivot.rotation;
            float dur = slow ? carefulTime : quickTime;
            // 1) to the opening, the door coming open as you reach it
            float t1 = dur * 0.4f;
            SwingDoor(doorOpenAngle, t1 * 0.9f, slow ? 0.15f : 0.5f, false);
            for (float t = 0f; t < t1; t += Time.deltaTime)
            {
                float e = Ease(t / t1);
                pivot.SetPositionAndRotation(Vector3.Lerp(p0, approach.position, e), Quaternion.Slerp(r0, approach.rotation, e));
                yield return null;
            }
            // 2) in (and round, for the locker; down and under, for the machine)
            float t2 = dur * 0.45f;
            for (float t = 0f; t < t2; t += Time.deltaTime)
            {
                float e = Ease(t / t2);
                Vector3 pos; Quaternion rot;
                if (turn != null)
                {
                    if (e < 0.5f) { float k = e * 2f; pos = Vector3.Lerp(approach.position, turn.position, k); rot = Quaternion.Slerp(approach.rotation, turn.rotation, k); }
                    else { float k = e * 2f - 1f; pos = Vector3.Lerp(turn.position, eye.position, k); rot = Quaternion.Slerp(turn.rotation, eye.rotation, k); }
                }
                else { pos = Vector3.Lerp(approach.position, eye.position, e); rot = Quaternion.Slerp(approach.rotation, eye.rotation, e); }
                // a small dip and sway as the body folds in
                pos += Vector3.down * Mathf.Sin(e * Mathf.PI) * (kind == Kind.Machine ? 0.15f : 0.06f);
                pivot.SetPositionAndRotation(pos, rot * Quaternion.Euler(0f, 0f, Mathf.Sin(e * Mathf.PI) * 4f));
                yield return null;
            }
            // 3) the body is in: pull the door shut
            selfTeleport = true;
            pm.Teleport(seat.position, Quaternion.LookRotation(Flat(seat.forward)));
            selfTeleport = false;
            float t3 = dur * 0.15f + (slow ? 0.5f : 0f);
            SwingDoor(0f, t3, slow ? 0.12f : 1f, true);
            for (float t = 0f; t < t3; t += Time.deltaTime) { pivot.SetPositionAndRotation(eye.position, eye.rotation); yield return null; }
            yaw = 0f; pitch = 0f; inside = true; enteredAt = Time.time; knockReady = Time.time + 0.6f;
            busy = false;
            PlayerEntered?.Invoke(this);
        }

        // ------------------------------------------------------------------ inside
        void LateUpdate()
        {
            if (Occupied != this || pivot == null) return;
            if (!inside) return;
            if (!pm || pm.enabled) { Release(); return; }        // something else took over (respawn, a scene change)
            float sens = cc ? cc.sensitivity * 0.022f : 0.066f;
            Vector2 d = ir ? ir.LookDelta * sens : Vector2.zero;
            if (Cursor.lockState != CursorLockMode.Locked) d = Vector2.zero;
            float prevYaw = yaw, prevPitch = pitch;
            yaw = Mathf.Clamp(yaw + d.x, lookYaw.x, lookYaw.y);
            pitch = Mathf.Clamp(pitch - d.y, lookPitch.x, lookPitch.y);
            // a slow drift back to the gap, as if leaning to it
            if (d.sqrMagnitude < 1e-4f) { yaw = Mathf.Lerp(yaw, 0f, Time.deltaTime * 0.4f); pitch = Mathf.Lerp(pitch, 0f, Time.deltaTime * 0.4f); }
            float breathe = Mathf.Sin(Time.time * (BeingListenedTo ? 2.6f : 1.4f)) * (BeingListenedTo ? 0.004f : 0.008f);
            pivot.SetPositionAndRotation(eye.position + Vector3.up * breathe, eye.rotation * Quaternion.Euler(pitch, yaw, 0f));

            // turning your head hard knocks against the steel
            float rate = Mathf.Sqrt((yaw - prevYaw) * (yaw - prevYaw) + (pitch - prevPitch) * (pitch - prevPitch)) / Mathf.Max(1e-4f, Time.deltaTime);
            if (rate > knockTurnRate && Time.time > knockReady)
            {
                knockReady = Time.time + 1.2f; Knocks++;
                PlayDoor(ThresholdSfx.MetalStep(Random.Range(0, 4)), 0.35f, Random.Range(1.1f, 1.3f));
                Noise.Emit(InspectFocus, knockNoise, NoiseKind.Interact, true);
            }

            if (Time.time - enteredAt > 0.5f && !busy && LeavePressed()) StartCoroutine(Leave());
        }

        static bool LeavePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current; var m = UnityEngine.InputSystem.Mouse.current;
            return (kb != null && kb.eKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame) || SimulateLeave;
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0) || SimulateLeave;
#endif
        }
        /// <summary>For tests: leave on the next frame.</summary>
        public static bool SimulateLeave;

        // ------------------------------------------------------------------ getting out
        IEnumerator Leave()
        {
            SimulateLeave = false;
            busy = true; inside = false;
            bool slow = ir && ir.CrouchHeld;
            float dur = slow ? carefulTime * 0.8f : quickTime * 0.8f;
            SwingDoor(doorOpenAngle, dur * 0.35f, slow ? 0.12f : 0.6f, false);
            Vector3 p0 = pivot.position; Quaternion r0 = pivot.rotation;
            Vector3 outEye = exitPoint.position + Vector3.up * (pm.EyeHeight);
            Quaternion outRot = Quaternion.LookRotation(Flat(exitPoint.forward)) * Quaternion.Euler(savedPitch, 0f, 0f);
            yield return new WaitForSeconds(dur * 0.25f);
            for (float t = 0f; t < dur * 0.75f; t += Time.deltaTime)
            {
                float e = Ease(t / (dur * 0.75f));
                pivot.SetPositionAndRotation(Vector3.Lerp(p0, outEye, e) + Vector3.down * Mathf.Sin(e * Mathf.PI) * (kind == Kind.Machine ? 0.35f : 0.05f), Quaternion.Slerp(r0, outRot, e));
                yield return null;
            }
            Restore(exitPoint.position, Flat(exitPoint.forward));
            SwingDoor(0f, 1.2f, 0.1f, false);   // it swings to behind you, gently
            busy = false;
        }

        void Restore(Vector3 feet, Vector3 facing)
        {
            inside = false;
            if (Occupied == this) Occupied = null;
            BeingListenedTo = false;
            if (pm == null) return;
            pm.enabled = true;
            selfTeleport = true;
            pm.Teleport(feet, Quaternion.LookRotation(facing));
            selfTeleport = false;
            if (pivot) pivot.localRotation = Quaternion.Euler(savedPitch, 0f, 0f);
            if (cc) cc.enabled = true;
            if (inter) inter.enabled = true;
            if (pn) pn.enabled = true;
            if (cam && savedNear > 0f) cam.nearClipPlane = savedNear;
        }

        /// <summary>Instantly out (a catch sent the player back to a checkpoint, or the prop was disabled).</summary>
        public void Release()
        {
            StopAllCoroutines(); busy = false;
            if (Occupied != this) return;
            inside = false; Occupied = null; BeingListenedTo = false;
            if (pm == null) return;
            pm.enabled = true;
            if (pivot) pivot.localRotation = Quaternion.Euler(savedPitch, 0f, 0f);
            if (cc) cc.enabled = true;
            if (inter) inter.enabled = true;
            if (pn) pn.enabled = true;
            if (cam && savedNear > 0f) cam.nearClipPlane = savedNear;
            SetDoor(0f); doorShut = true;
        }

        void OnTeleported() { if (!selfTeleport && Occupied == this) Release(); }
        void Start() { if (Bind()) pm.Teleported += OnTeleported; }
        void OnDestroy() { if (pm) pm.Teleported -= OnTeleported; }

        // ------------------------------------------------------------------ the stalker's side
        public void StalkerListening(bool on) => BeingListenedTo = on && inside;

        /// <summary>The stalker tears it open. Returns how long that takes.</summary>
        public float StalkerOpen(Stalker s)
        {
            BeingListenedTo = false;
            SwingDoor(doorOpenAngle * 1.05f, openTime * 0.55f, 1f, false, openTime * 0.4f, false);
            return openTime;
        }

        /// <summary>It let go before opening (something else called it away).</summary>
        public void StalkerLetGo() { BeingListenedTo = false; }

        // ------------------------------------------------------------------ the door
        void SwingDoor(float to, float seconds, float loudness, bool shutting, float delay = 0f, bool emit = true)
        {
            if (doorAnim != null) StopCoroutine(doorAnim);
            doorAnim = StartCoroutine(Swing(to, seconds, loudness, shutting, delay, emit));
        }

        IEnumerator Swing(float to, float seconds, float loudness, bool shutting, float delay, bool emit)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float from = doorAngle;
            doorShut = false;
            // the sound: a creak for a slow movement, a clang for a fast one, louder for the stalker
            if (loudness > 0.05f)
            {
                var clip = loudness > 0.4f ? (shutting ? ThresholdSfx.Rattle() : ThresholdSfx.MetalStep(Random.Range(0, 4))) : ThresholdSfx.Creak();
                PlayDoor(clip, Mathf.Lerp(0.15f, 0.9f, loudness), loudness > 0.4f ? Random.Range(0.85f, 1f) : Random.Range(1.5f, 1.8f));
                float radius = Mathf.Lerp(carefulNoise, quickNoise, Mathf.InverseLerp(0.1f, 0.6f, loudness)) * (loudness >= 1f ? 1.6f : 1f);
                if (emit) Noise.Emit(InspectFocus, radius, NoiseKind.Interact, true);
            }
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float e = Mathf.SmoothStep(0f, 1f, t / seconds);
                SetDoor(Mathf.Lerp(from, to, e));
                yield return null;
            }
            SetDoor(to);
            doorShut = Mathf.Abs(to) < 1f;
            if (shutting && loudness > 0.4f) PlayDoor(ThresholdSfx.Rattle(), 0.6f, 0.8f);
            doorAnim = null;
        }

        void SetDoor(float a) { doorAngle = a; if (door) door.localRotation = doorRest * Quaternion.AngleAxis(a, doorAxis); }
        void PlayDoor(AudioClip c, float v, float pitch) { if (!doorAudio || c == null || doorAudio.gameObject == gameObject) return; doorAudio.transform.position = HandlePoint; doorAudio.pitch = pitch; doorAudio.PlayOneShot(c, v); }

        static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }
        static float NormalizedPitch(float x) => x > 180f ? x - 360f : x;

        void OnGUI()
        {
            if (!Occupant || busy) return;
            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height / 52f) };
            var c = GUI.color; GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.55f);
            GUI.Label(new Rect(0, Screen.height * 0.86f, Screen.width, 40), "E   " + Vanth.Flow.Loc.T("act.leave"), st);
            GUI.color = c;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan; if (seat) Gizmos.DrawWireSphere(seat.position, 0.2f);
            Gizmos.color = Color.yellow; if (eye) Gizmos.DrawLine(eye.position, eye.position + eye.forward * 0.6f);
            Gizmos.color = Color.red; if (inspect) Gizmos.DrawWireSphere(inspect.position, 0.3f);
            Gizmos.color = Color.green; if (exitPoint) Gizmos.DrawWireSphere(exitPoint.position, 0.25f);
        }
    }
}
