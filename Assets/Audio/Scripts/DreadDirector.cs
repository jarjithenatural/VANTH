using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Flow;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Vanth.Audio
{
    /// <summary>
    /// The Citadel's dread: rare, sudden sounds of the building itself (no creature, no consequence), and the silences
    /// around them. One place decides when anything may happen, so the scares stay rare and unpredictable:
    ///  * a tension charge builds while the player is inside and free (4-6 min), then either a hush (S1) or an event;
    ///  * micro-events (M1 seal breath, M2 load crack, M4 slab shift, M5 falling stone, M12 grit spill, M6 drop-out),
    ///    each with its own cooldown and session cap, never two within <see cref="minGap"/> seconds;
    ///  * M9 the late step and S2 the air stopping run on their own, inside the same limits.
    /// Nothing fires while paused, outside, near an unsolved puzzle, or for a few seconds after the player looked at
    /// something they can use. Sounds are placed out of view (behind, overhead, in a wall seam), dulled when behind the
    /// head (SP1) or when stone stands between (SP2). Nothing here touches gameplay, saves or the player.
    /// </summary>
    public class DreadDirector : MonoBehaviour
    {
        [System.Serializable]
        public class Ev
        {
            public string id;
            public AudioClip[] clips = new AudioClip[0];
            [Range(0, 1.5f)] public float volume = 0.8f;
            public Vector2 pitch = new Vector2(0.92f, 1.06f);
            [Tooltip("Seconds before this event may happen again.")]
            public float cooldown = 600f;
            public int maxPerSession = 3;
            public float minDistance = 1.5f, maxDistance = 40f;

            [System.NonSerialized] public float last = -9999f;
            [System.NonSerialized] public int count;
            [System.NonSerialized] public int lastClip = -1;
            public bool HasClips => clips != null && clips.Length > 0;
        }

        [Header("Links (found if empty)")]
        public PlayerMovement player;
        public CitadelAmbience ambience;
        public CitadelFootsteps footsteps;
        public CitadelSoundscape soundscape;

        [Header("Events")]
        public Ev seal = new Ev { id = "M1", volume = 0.85f, cooldown = 720f, maxPerSession = 3, minDistance = 1.2f, maxDistance = 22f };
        public Ev crack = new Ev { id = "M2", volume = 0.9f, pitch = new Vector2(0.7f, 0.9f), cooldown = 600f, maxPerSession = 3, minDistance = 3f, maxDistance = 70f };
        [Tooltip("The grit that trickles down 1.5-3 s after a load crack (M2), and the soft sound that ends a drop-out (M6).")]
        public Ev grit = new Ev { id = "M2grit", volume = 0.35f, cooldown = 0f, maxPerSession = 999, minDistance = 2f, maxDistance = 40f };
        public Ev shift = new Ev { id = "M4", volume = 0.8f, pitch = new Vector2(0.8f, 1f), cooldown = 900f, maxPerSession = 2, minDistance = 3f, maxDistance = 45f };
        public Ev stone = new Ev { id = "M5", volume = 0.85f, cooldown = 600f, maxPerSession = 3, minDistance = 2f, maxDistance = 40f };
        public Ev spill = new Ev { id = "M12", volume = 0.75f, cooldown = 720f, maxPerSession = 3, minDistance = 2.5f, maxDistance = 40f };
        public Ev dropOut = new Ev { id = "M6", volume = 0.3f, cooldown = 1200f, maxPerSession = 1, minDistance = 1.5f, maxDistance = 25f };
        [Tooltip("M9: one more step after you stop. Clips come from the Citadel footsteps.")]
        public Ev lateStep = new Ev { id = "M9", volume = 0.7f, pitch = new Vector2(0.9f, 0.97f), cooldown = 1200f, maxPerSession = 2, minDistance = 1f, maxDistance = 25f };

        [Header("Budget")]
        [Tooltip("Minutes of free time inside before the next hush or event (random in range).")]
        public Vector2 chargeMinutes = new Vector2(4f, 6f);
        [Tooltip("No two micro-events closer than this (s).")]
        public float minGap = 90f;
        [Tooltip("Nothing in the first seconds of the scene.")]
        public float warmup = 90f;
        [Tooltip("No event within this many seconds of a distant ambient event (creak, settle, boom).")]
        public float ambientGap = 6f;
        [Tooltip("No event for this long after the player looked at something usable.")]
        public float afterInteraction = 8f;
        [Range(0, 1)] public float hushChance = 0.6f;
        [Tooltip("How a hush ends: x = a micro-event, y = a distant sound, the rest = nothing.")]
        public Vector2 hushResolve = new Vector2(0.4f, 0.3f);
        [Tooltip("The drop-out (M6) needs this long in the scene and this long since the last event (s).")]
        public float dropOutAfterScene = 300f, dropOutAfterEvent = 180f;

        [Header("S2: the air stops")]
        public Vector2 airStopEveryMinutes = new Vector2(15f, 25f);
        public Vector2 airStopSeconds = new Vector2(20f, 40f);
        [Tooltip("The great hall (world box): the air openings are here.")]
        public Bounds hall = new Bounds(new Vector3(0f, 40f, 318f), new Vector3(240f, 160f, 350f));

        [Header("M9: the late step")]
        public float lateStepWalk = 6f;
        [Range(0, 1)] public float lateStepChance = 0.4f;

        [Header("Puzzles: no events near one that is not solved yet")]
        public float doorRadius = 14f;
        public Vector3 relayCentre = new Vector3(0f, -120f, 816f);
        public float relayRadius = 70f;
        public Vector3 wellCentre = new Vector3(0f, -110f, 895f);
        public float wellRadius = 65f;

        [Header("Debug")]
        [Tooltip("Show what the director is doing (F8 toggles, editor and development builds only).")]
        public bool showOverlay;

        public static DreadDirector Instance { get; private set; }
        public readonly List<string> History = new List<string>();
        public float Charge { get; private set; }
        public string State { get; private set; } = "idle";
        public string Blocked { get; private set; } = "";
        public float LastMicro { get; private set; } = -9999f;

        AudioSource[] voices;
        AudioLowPassFilter[] filters;
        int nextVoice;
        float chargeTime, lastInteraction = -99f, walkTime, nextAirStop;
        bool busy;                  // a hush, drop-out or air stop is running
        Ev lastPicked;
        Transform door;
        Interactor interactor;
        Camera cam;
        Coroutine bedFade;
        bool stepPending;

        // ------------------------------------------------------------------ setup
        void OnEnable() { Instance = this; }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            VanthDread.Reset();
        }

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerMovement>();
            if (ambience == null) ambience = FindAnyObjectByType<CitadelAmbience>();
            if (footsteps == null) footsteps = FindAnyObjectByType<CitadelFootsteps>();
            if (soundscape == null) soundscape = FindAnyObjectByType<CitadelSoundscape>();
            var d = FindAnyObjectByType<FragmentDoor>();
            if (d) door = d.transform;
            interactor = FindAnyObjectByType<Interactor>();

            voices = new AudioSource[4];
            filters = new AudioLowPassFilter[voices.Length];
            for (int i = 0; i < voices.Length; i++)
            {
                var go = new GameObject("Dread" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.dopplerLevel = 0f; s.spread = 0f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                voices[i] = s;
                filters[i] = go.AddComponent<AudioLowPassFilter>();
            }
            NewCharge();
            nextAirStop = Time.time + Random.Range(6f, 15f) * 60f;
            VanthDread.Reset();
        }

        void NewCharge() { Charge = 0f; chargeTime = Random.Range(chargeMinutes.x, chargeMinutes.y) * 60f; }

        Camera Cam
        {
            get { if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; return cam; }
        }

        // ------------------------------------------------------------------ the loop
        void Update()
        {
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) showOverlay = !showOverlay;
#endif
            if (player == null || Cam == null) return;
            var flow = GameFlow.Instance;
            if (flow != null && flow.Current == GameFlow.State.Paused) return;   // time stands still with the game

            if (interactor != null && interactor.Focus != null) lastInteraction = Time.time;
            WatchLateStep();

            bool free = Allowed(out string why);
            Blocked = why;
            if (!free || busy) return;

            Charge = Mathf.Min(1f, Charge + Time.deltaTime / chargeTime);

            if (Time.time >= nextAirStop && InHall()) { StartCoroutine(AirStop()); return; }

            if (Charge >= 1f && Time.time - LastMicro >= minGap)
            {
                if (Random.value < hushChance) StartCoroutine(Hush());
                else if (!FireMicro(false)) Charge = 0.9f;   // nothing could be placed here: try again a little later
            }
        }

        /// <summary>May anything happen now? (Pause, outside, puzzles, interaction, the first minute.)</summary>
        public bool Allowed(out string why)
        {
            var flow = GameFlow.Instance;
            if (flow != null && flow.Current != GameFlow.State.Playing) { why = "not playing"; return false; }
            if (Time.timeSinceLevelLoad < warmup) { why = "warmup"; return false; }
            if (ambience != null && ambience.Inside < 0.9f) { why = "outside"; return false; }
            if (CitadelSave.Has(CitadelSave.Flag.StageDone)) { why = "stage done"; return false; }
            if (Time.time - lastInteraction < afterInteraction) { why = "interaction"; return false; }
            if (Time.time - VanthDread.LastAmbientEvent < ambientGap) { why = "ambient event"; return false; }
            Vector3 p = player.SimulatedPosition;
            if (door && !CitadelSave.Has(CitadelSave.Flag.DoorOpen) && (p - door.position).sqrMagnitude < doorRadius * doorRadius) { why = "door puzzle"; return false; }
            if (!CitadelSave.Has(CitadelSave.Flag.RelayDone) && (p - relayCentre).sqrMagnitude < relayRadius * relayRadius) { why = "relay puzzle"; return false; }
            if (!CitadelSave.Has(CitadelSave.Flag.WellDone) && (p - wellCentre).sqrMagnitude < wellRadius * wellRadius) { why = "well puzzle"; return false; }
            why = "";
            return true;
        }

        bool InHall() => hall.Contains(player.SimulatedPosition);

        // ------------------------------------------------------------------ micro-events
        /// <summary>Pick and play one micro-event that can happen here and now. Returns false if none could.</summary>
        bool FireMicro(bool fromHush)
        {
            var options = new List<Ev>();
            foreach (var e in new[] { seal, crack, shift, stone, spill, dropOut })
            {
                if (!Ready(e) || e == lastPicked) continue;
                if (e == dropOut && (fromHush || Time.timeSinceLevelLoad < dropOutAfterScene || Time.time - LastMicro < dropOutAfterEvent)) continue;
                options.Add(e);
            }
            // never the same kind twice in a row, unless it is the only one left
            if (options.Count == 0 && lastPicked != null && lastPicked != dropOut && Ready(lastPicked)) options.Add(lastPicked);
            // shuffle, then take the first that finds a place to happen
            for (int i = options.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (options[i], options[j]) = (options[j], options[i]); }
            foreach (var e in options) if (Fire(e, false)) return true;
            return false;
        }

        bool Ready(Ev e) => e != null && (e.HasClips || e == dropOut) && e.count < e.maxPerSession && Time.time - e.last >= e.cooldown;

        /// <summary>Play an event by id (M1, M2, M4, M5, M6, M9, M12, S1, S2). force: ignore cooldowns and caps (tests).</summary>
        public bool Fire(string id, bool force = true)
        {
            switch (id)
            {
                case "S1": if (busy) return false; StartCoroutine(Hush(force)); return true;
                case "S2": if (busy) return false; StartCoroutine(AirStop()); return true;
                case "M9": if (!lateStep.HasClips && FootClips() == null) return false; StartCoroutine(LateStep(force ? 0f : 0.45f)); return true;
            }
            foreach (var e in new[] { seal, crack, shift, stone, spill, dropOut })
                if (e.id == id) return Fire(e, force);
            return false;
        }

        bool Fire(Ev e, bool force)
        {
            if (!force && !Ready(e)) return false;
            Vector3 eye = Cam.transform.position;
            bool ok;
            Vector3 at;
            if (e == seal) ok = SealPoint(eye, out at) && Play(e, at, "M1 seal at wall " + Dist(eye, at));
            else if (e == crack) { ok = CeilingPoint(eye, out at) && Play(e, at, "M2 crack overhead " + Dist(eye, at), 22000f, 0.3f); if (ok) StartCoroutine(GritAfter(at)); }
            else if (e == shift) ok = BehindWall(eye, 3f, 18f, out at) && Play(e, at, "M4 slab behind " + Dist(eye, at));
            else if (e == stone) ok = FloorOutOfView(eye, 3f, 6f, out at) && Play(e, at, "M5 stone falls " + Dist(eye, at));
            else if (e == spill) ok = LedgePoint(eye, out at) && Play(e, at, "M12 grit spills " + Dist(eye, at));
            else if (e == dropOut) { if (busy) return false; StartCoroutine(DropOut()); ok = true; Note(e, "drop-out"); }
            else ok = false;
            if (ok && e != dropOut) Note(e, null);
            return ok;
        }

        static string Dist(Vector3 a, Vector3 b) => Vector3.Distance(a, b).ToString("0.0") + " m";

        void Note(Ev e, string what)
        {
            e.last = Time.time; e.count++;
            lastPicked = e;
            LastMicro = Time.time;
            NewCharge();
            if (what != null) Log(e.id + " " + what);
        }

        void Log(string s)
        {
            History.Add($"{Time.time:0.0}s {s}");
            if (History.Count > 40) History.RemoveAt(0);
        }

        IEnumerator GritAfter(Vector3 at)
        {
            if (!grit.HasClips) yield break;
            yield return new WaitForSeconds(Random.Range(1.5f, 3f));
            Play(grit, at + Vector3.down * 1.5f, null, 22000f, 0.3f);
        }

        // ------------------------------------------------------------------ S1 hush, M6 drop-out, S2 air stops
        IEnumerator Hush(bool forced = false)
        {
            busy = true; State = "hush";
            VanthDread.HoldAmbient = true;
            float db = -Random.Range(6f, 10f);
            Log($"S1 hush {db:0} dB");
            yield return Bed(Db(db), Random.Range(8f, 15f));
            yield return new WaitForSeconds(Random.Range(2f, 5f));
            float r = Random.value;
            if (r < hushResolve.x && FireMicro(true))
            {
                yield return new WaitForSeconds(1.5f);
                yield return Release(5f);
            }
            else if (r < hushResolve.x + hushResolve.y && DistantSound())
            {
                yield return Release(6f);
            }
            else
            {
                Log("S1 resolves to nothing");
                NewCharge();
                yield return Release(10f);
            }
        }

        IEnumerator Release(float seconds)
        {
            VanthDread.HoldAmbient = false;
            yield return Bed(1f, seconds);
            busy = false; State = "idle";
        }

        /// <summary>One sound from the building's own distant set (creak or resonance), far and dark.</summary>
        bool DistantSound()
        {
            AudioClip[] set = null;
            if (soundscape != null) set = Random.value < 0.5f ? soundscape.creaks : soundscape.resonances;
            if (set == null || set.Length == 0) return false;
            Vector3 eye = Cam.transform.position;
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 at = eye + new Vector3(dir.x, 0f, dir.y) * Random.Range(40f, 90f) + Vector3.up * Random.Range(0f, 20f);
            var tmp = new Ev { id = "S1far", clips = set, volume = 0.3f, pitch = new Vector2(0.35f, 0.5f), minDistance = 20f, maxDistance = 200f };
            Play(tmp, at, "S1 resolves far " + Dist(eye, at), 1200f);
            NewCharge();
            return true;
        }

        IEnumerator DropOut()
        {
            busy = true; State = "drop-out";
            VanthDread.HoldAmbient = true;
            yield return Bed(Db(-18f), 0.1f);
            yield return new WaitForSeconds(Random.Range(3f, 6f));
            var src = dropOut.HasClips ? dropOut : grit.HasClips ? grit : null;
            if (src != null)
            {
                Vector3 eye = Cam.transform.position;
                Vector3 side = Quaternion.Euler(0f, Random.value < 0.5f ? -100f : 100f, 0f) * Flat(Cam.transform.forward);
                Play(src, eye + side * Random.Range(2f, 4f) + Vector3.up * Random.Range(-0.5f, 2f), "M6 tail");
            }
            yield return new WaitForSeconds(1f);
            yield return Release(4f);
        }

        IEnumerator AirStop()
        {
            busy = true; State = "air stops";
            nextAirStop = Time.time + Random.Range(airStopEveryMinutes.x, airStopEveryMinutes.y) * 60f;
            Log("S2 the air stops");
            for (float t = 0f; t < 6f; t += Time.deltaTime) { VanthDread.AirGain = 1f - t / 6f; yield return null; }
            VanthDread.AirGain = 0f;
            float hold = Random.Range(airStopSeconds.x, airStopSeconds.y);
            for (float t = 0f; t < hold; t += Time.deltaTime) yield return null;
            VanthDread.BeginAirReturn();
            yield return new WaitForSeconds(7 * 2.5f + 4f);
            VanthDread.EndAirReturn();
            Log("S2 the air is back");
            busy = false; State = "idle";
        }

        IEnumerator Bed(float target, float seconds)
        {
            float from = VanthDread.BedGain;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                VanthDread.BedGain = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            VanthDread.BedGain = target;
        }

        static float Db(float db) => Mathf.Pow(10f, db / 20f);

        // ------------------------------------------------------------------ M9 the late step
        void WatchLateStep()
        {
            if (stepPending) return;
            bool walking = player.IsGrounded && player.HorizontalSpeed > 1.5f;
            if (walking) { walkTime += Time.deltaTime; return; }
            float walked = walkTime;
            walkTime = 0f;
            if (walked < lateStepWalk || player.HorizontalSpeed > 0.3f) return;
            if (!Allowed(out _) || busy || !ReadyStep(lateStep)) return;
            if (Time.time - LastMicro < minGap || !InCorridor()) return;
            if (Random.value > lateStepChance) return;
            StartCoroutine(LateStep(Random.Range(0.35f, 0.6f)));
        }

        bool ReadyStep(Ev e) => e.count < e.maxPerSession && Time.time - e.last >= e.cooldown && (e.HasClips || FootClips() != null);

        AudioClip[] FootClips()
        {
            if (footsteps == null) return null;
            var set = footsteps.SurfaceUnderFeet() == CitadelFootsteps.Surface.Stone ? footsteps.stone : footsteps.concrete;
            return set != null && set.Length > 0 ? set : null;
        }

        /// <summary>Walls close on both sides: a corridor, where a step would echo.</summary>
        bool InCorridor()
        {
            Vector3 eye = Cam.transform.position;
            Vector3 right = Flat(Cam.transform.right);
            return Physics.Raycast(eye, right, 6f, ~0, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(eye, -right, 6f, ~0, QueryTriggerInteraction.Ignore);
        }

        IEnumerator LateStep(float delay)
        {
            stepPending = true;
            yield return new WaitForSeconds(delay);
            stepPending = false;
            if (delay > 0f && player.HorizontalSpeed > 0.5f) yield break;    // moving again: it would just be your own step
            var clips = lateStep.HasClips ? lateStep.clips : FootClips();
            if (clips == null) yield break;
            Vector3 feet = player.transform.position;
            Vector3 back = -Flat(Cam.transform.forward);
            back = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * back;
            Vector3 at = feet + back * Random.Range(1.5f, 3f) + Vector3.up * 0.1f;
            var e = new Ev { id = "M9", clips = clips, volume = lateStep.volume * (footsteps ? footsteps.volume : 0.38f) / 0.38f, pitch = lateStep.pitch, minDistance = 1f, maxDistance = 25f };
            Play(e, at, "M9 late step " + Dist(feet, at), 3500f);
            lateStep.last = Time.time; lateStep.count++;
            LastMicro = Time.time;
        }

        // ------------------------------------------------------------------ placing sounds out of view
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }

        static bool Ray(Vector3 from, Vector3 dir, float max, out RaycastHit hit) =>
            Physics.Raycast(from, dir, out hit, max, ~0, QueryTriggerInteraction.Ignore);

        /// <summary>M1: a joint in a wall beside or behind the player, 1.2-6 m away.</summary>
        bool SealPoint(Vector3 eye, out Vector3 at)
        {
            Vector3 fwd = Flat(Cam.transform.forward);
            float start = Random.Range(0f, 360f);
            for (int k = 0; k < 12; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, start + k * 30f, 0f) * fwd;
                if (Vector3.Dot(dir, fwd) > 0.5f) continue;                 // not in front: you would look for it and find nothing
                Vector3 from = eye + Vector3.up * Random.Range(-0.4f, 1.2f);
                if (!Ray(from, dir, 6f, out var hit) || hit.distance < 1.2f || Mathf.Abs(hit.normal.y) > 0.4f) continue;
                at = hit.point + hit.normal * 0.15f;
                return true;
            }
            at = default; return false;
        }

        /// <summary>M2: the ceiling or mass overhead, 4-90 m up (the great hall is very tall).</summary>
        bool CeilingPoint(Vector3 eye, out Vector3 at)
        {
            for (int k = 0; k < 6; k++)
            {
                Vector2 o = Random.insideUnitCircle * (k == 0 ? 0f : 15f);   // not straight up: there may be an opening
                Vector3 from = eye + new Vector3(o.x, 0f, o.y);
                if (Ray(from, Vector3.up, 90f, out var hit) && hit.distance >= 4f) { at = hit.point - Vector3.up * 0.3f; return true; }
            }
            at = default; return false;
        }

        /// <summary>M4: a wall or block behind the player, between min and max metres (3-18).</summary>
        bool BehindWall(Vector3 eye, float min, float max, out Vector3 at)
        {
            Vector3 back = -Flat(Cam.transform.forward);
            for (int k = 0; k < 8; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * back;
                if (Ray(eye + Vector3.down * 0.8f, dir, max, out var hit) && hit.distance >= min) { at = hit.point + hit.normal * 0.3f; return true; }
            }
            at = default; return false;
        }

        /// <summary>M5: a spot of open floor 3-6 m away, outside the view, with nothing between.</summary>
        bool FloorOutOfView(Vector3 eye, float min, float max, out Vector3 at)
        {
            Vector3 fwd = Flat(Cam.transform.forward);
            for (int k = 0; k < 10; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, Random.Range(70f, 290f), 0f) * fwd;
                Vector3 p = eye + dir * Random.Range(min, max);
                if (Physics.Linecast(eye, p, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!Ray(p, Vector3.down, 8f, out var floor)) continue;
                at = floor.point + Vector3.up * 0.1f;
                return true;
            }
            at = default; return false;
        }

        /// <summary>M12: up a wall to the side or behind, 4-8 m above the floor, where grit could pour from a ledge.</summary>
        bool LedgePoint(Vector3 eye, out Vector3 at)
        {
            Vector3 fwd = Flat(Cam.transform.forward);
            for (int k = 0; k < 10; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, Random.Range(60f, 300f), 0f) * fwd;
                if (!Ray(eye, dir, 14f, out var wall) || wall.distance < 2.5f || Mathf.Abs(wall.normal.y) > 0.4f) continue;
                float up = Random.Range(4f, 8f);
                if (Ray(eye, Vector3.up, up + 0.5f, out var ceil)) up = Mathf.Max(2f, ceil.distance - 0.5f);
                at = wall.point + wall.normal * 0.4f + Vector3.up * up;
                return true;
            }
            at = default; return false;
        }

        // ------------------------------------------------------------------ playing
        /// <summary>Play one clip of an event at a point: behind the head it is duller (SP1), through stone darker and
        /// quieter (SP2). cutoff: the event's own brightness limit.</summary>
        bool Play(Ev e, Vector3 at, string log, float cutoff = 22000f, float nearShare = 0f)
        {
            if (e == null || e.clips == null || e.clips.Length == 0) return false;
            int i = Random.Range(0, e.clips.Length);
            if (e.clips.Length > 1 && i == e.lastClip) i = (i + 1) % e.clips.Length;
            e.lastClip = i;
            var clip = e.clips[i];
            if (clip == null) return false;

            Vector3 eye = Cam.transform.position;
            Vector3 to = at - eye;
            float vol = e.volume;
            if (Vector3.Dot(Cam.transform.forward, to.normalized) < -0.2f) { cutoff = Mathf.Min(cutoff, 5000f); vol *= 0.8f; }     // SP1
            Vector3 probe = at - to.normalized * 0.4f;
            if (Physics.Linecast(eye, probe, ~0, QueryTriggerInteraction.Ignore)) { cutoff = Mathf.Min(cutoff, 900f); vol *= 0.5f; } // SP2

            var s = voices[nextVoice];
            var f = filters[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            s.Stop();
            s.transform.position = at;
            s.clip = clip;
            s.pitch = Random.Range(e.pitch.x, e.pitch.y);
            s.volume = Mathf.Clamp01(vol);
            // something big (a crack in a ceiling 60 m up) stays big: its near-field grows with the distance
            float dist = to.magnitude;
            s.minDistance = Mathf.Max(e.minDistance, dist * nearShare);
            s.maxDistance = Mathf.Max(e.maxDistance, dist * 2f);
            f.cutoffFrequency = cutoff;
            s.Play();
            if (log != null) Log(log + (cutoff < 22000f ? $" (lp {cutoff:0})" : ""));
            return true;
        }

        // ------------------------------------------------------------------ overlay
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void OnGUI()
        {
            if (!showOverlay) return;
            var r = new Rect(12, 12, 460, 22);
            GUI.Label(r, $"DREAD  state {State}  charge {Charge:0.00}  {(Blocked != "" ? "blocked: " + Blocked : "free")}  bed {VanthDread.BedGain:0.00} air {VanthDread.AirGain:0.00}");
            for (int i = Mathf.Max(0, History.Count - 8); i < History.Count; i++) { r.y += 18; GUI.Label(r, History[i]); }
        }
#endif
    }
}
