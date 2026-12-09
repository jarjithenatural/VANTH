using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Threshold
{
    /// <summary>
    /// The thing that walks the Threshold. It hunts mostly by sound on the noise bus,
    /// measured along the maze (a noise behind a wall reaches it the long way round, or not at all), and from
    /// touch (its long arms, its body brushing past), and by sight: a cone ahead of its head, blocked by stone, that
    /// cannot see into a hiding place. A glimpse makes it stop and turn its head; a clear look makes it rear up,
    /// scream and run straight at you, tracking you while it can see you.
    ///
    /// States: Patrol (walks the maze, stopping now and then), Listen (a sound: it freezes and turns toward it),
    /// Investigate (walks to where it thinks the sound came from, only roughly: the fainter, the less sure),
    /// Search (looks around that place: nearby cells, hiding spots whose mouths are close, reaching into them),
    /// Pursue (strong evidence: it runs to the latest estimate, updated with each new sound), Return (back to its
    /// patrol). It loses you if you stop making sound and are out of its reach.
    /// </summary>
    public class Stalker : MonoBehaviour
    {
        public enum State { Patrol, Listen, Investigate, Search, Pursue, Return, Rest }

        [Header("World")]
        public MazeGraph graph;
        public PlayerMovement player;
        public StalkerBody body;

        [Header("Speeds (m/s)")]
        public float patrolSpeed = 1.7f;
        public float investigateSpeed = 2.8f;
        public float searchSpeed = 2.1f;
        public float pursueSpeed = 7.2f;
        public float turnRate = 160f;

        [Header("Hearing")]
        [Tooltip("At or above this intensity (1 = right beside it, 0 = at the edge of the sound's reach) it gives chase.")]
        public float pursueIntensity = 0.55f;
        [Tooltip("Evidence piles up from repeated sounds and fades over time; past this it gives chase.")]
        public float pursueEvidence = 1.25f;
        public float evidenceFade = 0.18f;
        [Tooltip("How far off its guess of the source can be, for the faintest sound it can hear (metres).")]
        public float maxError = 8f;
        [Tooltip("Pursuing, it gives up on the trail after this long without a new sound (s).")]
        public float loseAfter = 3.5f;

        [Header("Sight")]
        public bool canSee = true;
        [Tooltip("How far it sees a standing player (a crouching one at 60% of this).")]
        public float sightRange = 24f;
        [Tooltip("Half the width of what it sees ahead (degrees).")]
        public float sightHalfAngle = 55f;
        [Tooltip("Closer than this it notices you whichever way it faces.")]
        public float nearSense = 3.5f;
        [Tooltip("Seconds of clear view it needs, at middle distance, to be sure (quicker close, slower far).")]
        public float spotTime = 0.6f;
        [Tooltip("How long it rears and screams when it sees you, before it runs.")]
        public float roarTime = 1.1f;

        [Header("Touch")]
        public float touchRadius = 1.3f;
        public float touchHeight = 2.6f;

        [Header("Where it walks (set by the stage as the hunt grows)")]
        public int minRow = 0, maxRow = 99;
        [Range(0, 1)] public float restChance = 0f;
        public int lairCell = -1;

        public State Current { get; private set; } = State.Patrol;
        public Vector3 Estimate { get; private set; }
        public float Evidence { get; private set; }
        public float LastHeardTime { get; private set; } = -99f;
        public float LastIntensity { get; private set; }
        public int Heard { get; private set; }
        public bool Reaching { get; private set; }
        public float Speed { get; private set; }
        /// <summary>0 = nothing seen, 1 = sure it saw you (and gives chase).</summary>
        public float Awareness { get; private set; }
        public bool SeesPlayer { get; private set; }
        public float LastSeenTime { get; private set; } = -99f;
        public int Sightings { get; private set; }
        public bool Roaring => Time.time < roarUntil;
        /// <summary>Raised when it sees you clearly and starts the chase.</summary>
        public event System.Action Spotted;
        /// <summary>Raised when it touches the player (the stage decides what happens).</summary>
        public event System.Action Caught;
        public readonly List<State> History = new List<State>();

        readonly List<Vector3> path = new List<Vector3>();
        readonly List<(Vector3 at, HidingSpot spot)> searchPoints = new List<(Vector3, HidingSpot)>();
        float stateTime, waitUntil, targetSpeed, roarUntil = -99f, repathAt;
        Vector3 listenDir;
        HidingSpot reachSpot;
        float reachUntil;
        bool caughtThisLife;
        System.Random rng;

        void Awake() { rng = new System.Random(911); }
        void OnEnable() { Noise.Emitted += OnNoise; }
        void OnDisable() { Noise.Emitted -= OnNoise; }

        float R() => (float)rng.NextDouble();

        // ------------------------------------------------------------------ hearing
        void OnNoise(NoiseEvent e)
        {
            if (!isActiveAndEnabled || graph == null) return;
            float d = graph.WalkDistance(e.position, transform.position);
            if (!(d < e.radius)) return;                              // too far along the corridors (or no way through)
            float intensity = 1f - d / e.radius;
            float weight = e.kind == NoiseKind.Ambient ? 0.25f : e.kind == NoiseKind.Object ? 1.3f : 1f;
            Heard++;
            LastIntensity = intensity;
            // Where it thinks the sound came from: the fainter, the further off its guess.
            float err = maxError * (1f - intensity) * (1f - intensity) + 0.6f;
            float a = R() * Mathf.PI * 2f, r = R() * err;
            Vector3 guess = graph.StandNear(e.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            Estimate = guess;
            LastHeardTime = Time.time;
            Evidence += intensity * weight;
            listenDir = e.position - transform.position; listenDir.y = 0f;

            if (e.kind == NoiseKind.Ambient && intensity < 0.5f && Current != State.Patrol) return; // the stone settling: ignored while busy
            if ((intensity * weight >= pursueIntensity || Evidence >= pursueEvidence) && e.kind != NoiseKind.Ambient)
            {
                if (Current != State.Pursue) Enter(State.Pursue);
                Repath(Estimate);
                return;
            }
            switch (Current)
            {
                case State.Patrol: case State.Return: case State.Rest:
                    Enter(State.Listen); waitUntil = Time.time + Mathf.Lerp(2.6f, 1.2f, intensity); break;
                case State.Listen:
                    waitUntil = Mathf.Max(waitUntil, Time.time + 0.6f); break;
                case State.Investigate: case State.Search:
                    Enter(State.Investigate); Repath(Estimate); break;
                case State.Pursue:
                    Repath(Estimate); break;
            }
        }

        // ------------------------------------------------------------------ sight
        /// <summary>Whether it can see the player right now (cone, range, stone in the way, hiding places).</summary>
        public bool InSight(out float distance)
        {
            distance = 0f;
            if (!canSee || player == null) return false;
            Vector3 feet = player.SimulatedPosition;
            foreach (var s in HidingSpot.Spots) if (s != null && s.Contains(feet)) return false;   // hidden is hidden
            Vector3 eye = body && body.head ? body.head.position : transform.position + Vector3.up * 3f;
            Vector3 chest = feet + Vector3.up * (player.IsCrouching ? 0.7f : 1.3f);
            Vector3 flat = chest - eye; flat.y = 0f;
            distance = flat.magnitude;
            if (distance > sightRange * (player.IsCrouching ? 0.6f : 1f)) return false;
            if (distance > nearSense && Vector3.Angle(transform.forward, flat) > sightHalfAngle) return false;
            return Clear(eye, chest) || Clear(eye, feet + Vector3.up * 0.25f);
        }

        bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; float len = d.magnitude;
            if (len < 0.3f) return true;
            if (!Physics.Raycast(from, d / len, out var hit, len, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.transform.IsChildOf(player.transform);   // the first thing in the way is the player
        }

        void See(float dt)
        {
            SeesPlayer = InSight(out float dist);
            if (!SeesPlayer) { Awareness = Mathf.Max(0f, Awareness - 0.35f * dt); return; }
            Vector3 feet = player.SimulatedPosition, here = transform.position;
            LastSeenTime = Time.time;
            // quicker close, slower far; quicker still when it is already hunting; running catches the eye
            float need = dist < nearSense ? 0.35f : Mathf.Lerp(0.2f, spotTime * 2.2f, Mathf.Clamp01(dist / sightRange));
            if (Current == State.Pursue || Current == State.Search || Current == State.Investigate) need *= 0.5f;
            if (player.IsRunning) need *= 0.7f;
            Awareness = Mathf.Min(1.5f, Awareness + dt / need);
            Vector3 dir = feet - here; dir.y = 0f;

            if (Awareness >= 1f)
            {
                Estimate = graph.StandNear(feet);
                if (Current != State.Pursue)
                {
                    Sightings++;
                    listenDir = dir;
                    Enter(State.Pursue);
                    roarUntil = Time.time + roarTime;
                    if (body) body.Roar(dir, roarTime);
                    Spotted?.Invoke();
                    Repath(Estimate); repathAt = Time.time + 0.3f;
                }
                else if (Time.time > repathAt) { Repath(Estimate); repathAt = Time.time + 0.3f; }
                if (Roaring) listenDir = dir;
                return;
            }
            // a glimpse: it stops and turns its head toward it, then goes to look if it sees nothing more
            if (Awareness > 0.3f && !Reaching && (Current == State.Patrol || Current == State.Return || Current == State.Rest || Current == State.Search || Current == State.Investigate))
            {
                listenDir = dir;
                Estimate = graph.StandNear(feet);
                Enter(State.Listen);
                waitUntil = Time.time + 1.6f;
            }
            else if (Current == State.Listen) { listenDir = dir; Estimate = graph.StandNear(feet); waitUntil = Mathf.Max(waitUntil, Time.time + 0.5f); }
        }

        // ------------------------------------------------------------------ states
        void Enter(State s)
        {
            if (Current == State.Search || s != State.Search) { Reaching = false; reachSpot = null; }
            Current = s; stateTime = Time.time; waitUntil = 0f;
            History.Add(s); if (History.Count > 64) History.RemoveAt(0);
            switch (s)
            {
                case State.Patrol: targetSpeed = patrolSpeed; PickPatrolTarget(); break;
                case State.Listen: targetSpeed = 0f; path.Clear(); if (body) body.Listen(listenDir); break;
                case State.Investigate: targetSpeed = investigateSpeed; break;
                case State.Search: targetSpeed = searchSpeed; BuildSearch(); NextSearchPoint(); break;
                case State.Pursue: targetSpeed = pursueSpeed; break;
                case State.Return: targetSpeed = patrolSpeed; Repath(NearestAllowedCentre()); break;
                case State.Rest: targetSpeed = patrolSpeed; Repath(graph.Centre(lairCell >= 0 ? lairCell : graph.NearestCell(transform.position))); waitUntil = float.MaxValue; break;
            }
        }

        public void ResetTo(Vector3 pos)
        {
            transform.position = pos; path.Clear(); Evidence = 0f; caughtThisLife = false; Reaching = false;
            Awareness = 0f; SeesPlayer = false; roarUntil = -99f;
            Enter(State.Patrol);
        }

        bool Allowed(int cell) { int z = graph.Z(cell); return z >= minRow && z <= maxRow; }

        Vector3 NearestAllowedCentre()
        {
            int here = graph.NearestCell(transform.position);
            if (Allowed(here)) return graph.Centre(here);
            var d = graph.StepsFrom(here);
            int best = here, bd = int.MaxValue;
            for (int i = 0; i < graph.Count; i++) if (Allowed(i) && d[i] < bd) { bd = d[i]; best = i; }
            return graph.Centre(best);
        }

        void PickPatrolTarget()
        {
            if (restChance > 0f && lairCell >= 0 && R() < restChance) { Enter(State.Rest); return; }
            int here = graph.NearestCell(transform.position);
            var d = graph.StepsFrom(here);
            // A few candidates; walk to the farthest of them (long walks through the corridors, not dithering).
            int best = -1, bestSteps = -1;
            for (int k = 0; k < 6; k++)
            {
                int c = rng.Next(graph.Count);
                if (!Allowed(c) || d[c] == int.MaxValue) continue;
                if (d[c] > bestSteps) { bestSteps = d[c]; best = c; }
            }
            if (best < 0) best = graph.NearestCell(NearestAllowedCentre());
            Repath(graph.Centre(best));
        }

        void BuildSearch()
        {
            searchPoints.Clear();
            int c = graph.NearestCell(Estimate);
            // Hiding places whose mouths are near where the sound was: it goes and feels inside them.
            var spots = new List<(float d, HidingSpot s)>();
            foreach (var s in HidingSpot.Spots)
            {
                if (s == null || s.mouth == null) continue;
                float d = graph.WalkDistance(s.mouth.position, Estimate);
                if (d < 15f) spots.Add((d, s));
            }
            spots.Sort((x, y) => x.d.CompareTo(y.d));
            searchPoints.Add((Estimate, null));
            for (int i = 0; i < spots.Count && i < 2; i++) searchPoints.Add((spots[i].s.mouth.position, spots[i].s));
            foreach (int n in graph.Around(c, 1))
                if (n != c && searchPoints.Count < 6 && R() < 0.7f)
                    searchPoints.Add((graph.StandNear(graph.Centre(n) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 6f), null));
        }

        void NextSearchPoint()
        {
            if (searchPoints.Count == 0) { Enter(State.Return); return; }
            var (at, spot) = searchPoints[0];
            searchPoints.RemoveAt(0);
            reachSpot = spot;
            Repath(at);
            waitUntil = 0f;
        }

        void Repath(Vector3 to)
        {
            path.Clear();
            path.AddRange(graph.Path(transform.position, to));
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (graph == null) return;
            float dt = Time.deltaTime;
            Evidence = Mathf.Max(0f, Evidence - evidenceFade * dt);
            See(dt);

            bool arrived = Walk(dt);
            switch (Current)
            {
                case State.Patrol:
                    if (arrived) { if (waitUntil == 0f) { waitUntil = Time.time + 2f + R() * 4f; if (body) body.Listen(transform.forward); } else if (Time.time > waitUntil) { waitUntil = 0f; PickPatrolTarget(); } }
                    break;
                case State.Rest:
                    if (arrived && waitUntil == float.MaxValue) waitUntil = Time.time + 40f + R() * 40f;
                    else if (arrived && Time.time > waitUntil) { waitUntil = 0f; Enter(State.Patrol); }
                    break;
                case State.Listen:
                    if (Time.time > waitUntil) { Enter(State.Investigate); Repath(Estimate); }
                    break;
                case State.Investigate:
                    if (arrived) Enter(State.Search);
                    break;
                case State.Search:
                    if (!arrived) break;
                    if (reachSpot != null && !Reaching)
                    {
                        Reaching = true; reachUntil = Time.time + 2.6f;
                        if (body) body.Reach(reachSpot.Direction);
                    }
                    else if (Reaching)
                    {
                        if (player != null && reachSpot != null && reachSpot.InReach(player.SimulatedPosition)) Touch();
                        if (Time.time > reachUntil) { Reaching = false; reachSpot = null; if (body) body.EndReach(); NextSearchPoint(); }
                    }
                    else if (waitUntil == 0f) { waitUntil = Time.time + 1.2f + R() * 1.6f; if (body) body.Listen(transform.forward); }
                    else if (Time.time > waitUntil) NextSearchPoint();
                    break;
                case State.Pursue:
                    if (arrived && !SeesPlayer && Time.time - Mathf.Max(LastHeardTime, LastSeenTime) > loseAfter) { Evidence *= 0.3f; Awareness = Mathf.Min(Awareness, 0.5f); Enter(State.Search); }
                    break;
                case State.Return:
                    if (arrived) Enter(State.Patrol);
                    break;
            }

            // Touch: whatever it is doing, it can bump into you.
            if (player != null)
            {
                Vector3 p = player.SimulatedPosition, me = transform.position;
                float dy = p.y - me.y;
                if (new Vector2(p.x - me.x, p.z - me.z).magnitude < touchRadius && dy > -1f && dy < touchHeight) Touch();
            }
        }

        void Touch()
        {
            if (caughtThisLife) return;
            caughtThisLife = true;
            Caught?.Invoke();
        }

        /// <summary>Walk the path; true once there is nothing left to walk.</summary>
        bool Walk(float dt)
        {
            float want = path.Count > 0 ? targetSpeed : 0f;
            if (Current == State.Listen || Reaching || Roaring) want = 0f;
            Speed = Mathf.MoveTowards(Speed, want, (want > Speed ? 3.5f : 7f) * dt);
            Vector3 pos = transform.position;
            Vector3 face = Reaching && reachSpot != null ? reachSpot.Direction : (Current == State.Listen || Roaring) && listenDir.sqrMagnitude > 0.01f ? listenDir : Vector3.zero;
            if (path.Count > 0)
            {
                Vector3 to = path[0]; to.y = pos.y;
                Vector3 d = to - pos;
                float step = Speed * dt;
                if (d.magnitude <= Mathf.Max(step, 0.15f)) { pos = to; path.RemoveAt(0); }
                else pos += d.normalized * step;
                if (face == Vector3.zero) face = d;
            }
            pos.y = graph.origin.y;
            transform.position = pos;
            face.y = 0f;
            if (face.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), turnRate * (Current == State.Pursue ? 2f : 1f) * dt);
            if (body) body.Drive(Speed, Current == State.Pursue);
            return path.Count == 0;
        }

        /// <summary>For tests and the debug readout.</summary>
        public int PathLength => path.Count;
        public void Debug_ForceState(State s, Vector3 estimate) { Estimate = estimate; Enter(s); if (s == State.Investigate || s == State.Pursue) Repath(estimate); }
    }
}
