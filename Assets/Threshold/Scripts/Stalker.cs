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
        [Tooltip("Chasing a player it can see (or saw this instant): faster than the player's run (16.1 m/s down here).")]
        public float chaseSpeed = 18.5f;
        [Tooltip("Chasing after it has lost sight: faster than a walk (10 m/s), slower than a run, so breaking sight and running gets you away.")]
        public float trailSpeed = 12f;
        [Tooltip("How long after losing sight it still runs flat out (s).")]
        public float chaseGrace = 0.6f;
        [Tooltip("How fast it gets up to chase speed (m/s per s); the scream before it runs is the warning.")]
        public float chaseAccel = 9f;
        [Tooltip("Multiplies patrol, investigate, search, return and rest speeds: a more restless hunter.")]
        public float huntPace = 1.4f;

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
        [Tooltip("Into a sheltered (dark, roofed, closed-in) place it sees only this far: standing / crouching (metres).")]
        public float shelterSight = 5.5f, shelterSightCrouched = 2.2f;   // crouched at the back of a deep recess (3.5 m in) stays unseen from its opening; in a shallow one (1.9 m) it does not
        [Tooltip("Seeing into a sheltered place takes this much longer.")]
        public float shelterSpotScale = 1.6f;

        [Header("Search")]
        [Tooltip("How long it searches one place at most (s): a random time in this range, so it is never the same twice.")]
        public Vector2 searchTime = new Vector2(20f, 35f);
        [Tooltip("Even with nowhere left to look, a search lasts at least this long (seconds): it stands, turns and listens.")]
        public float minSearch = 8f;
        [Tooltip("More evidence, longer search: seconds added per unit of evidence (up to 1.5 units).")]
        public float searchEvidenceBonus = 6f;
        [Tooltip("Evidence it needs before it reaches into a hiding place (a closer sound right at a mouth also justifies it).")]
        public float reachEvidence = 0.55f;
        [Tooltip("Having given up on a place, it keeps its patrol away from it for this long (s), unless it hears something there again.")]
        public float avoidAfterSearch = 45f;

        [Header("Rest")]
        [Tooltip("How long it rests (s), a random time in this range (the stage shortens it as the hunt grows).")]
        public Vector2 restTime = new Vector2(40f, 80f);
        [Tooltip("It rests at least this many cells (along the maze) away from where the player is.")]
        public int restMinSteps = 5;
        [Tooltip("At least this long between the end of one rest and the next (s).")]
        public float restCooldown = 60f;

        [Header("Pressure (set by the stage as the hunt grows)")]
        [Tooltip("Scales the pauses at the end of each patrol walk (lower = more restless).")]
        public float pauseScale = 1f;
        [Tooltip("Scales how long it searches.")]
        public float searchScale = 1f;
        [Tooltip("0..1: how often a patrol walk heads toward the last place it heard something (it remembers, it does not know).")]
        [Range(0, 1)] public float memoryPull = 0f;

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
        /// <summary>How much of the player its last sight check saw (0..1: head, chest, hips; partial = slower).</summary>
        public float Exposure { get; private set; }
        /// <summary>Looking into a hiding place from its mouth (before deciding whether to reach in).</summary>
        public bool Peeking { get; private set; }
        /// <summary>When the current search gives up (Time.time), and how many searches gave up / spots it looked into.</summary>
        public float SearchUntil { get; private set; }
        public int SearchesAbandoned { get; private set; }
        public int SpotsPeeked { get; private set; }
        public int SpotsReached { get; private set; }
        /// <summary>After a catch: until this time it walks and listens but does not go looking (sight still works).</summary>
        public float CalmUntil { get; private set; } = -99f;
        public bool Calm => Time.time < CalmUntil;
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
        float reachUntil, peekUntil;
        bool caughtThisLife, widened, glimpsed, extended;
        HidingSpot seenIn, forcedSpot, unreachable;   // where it last saw you hide; a spot it must reach into; one it could not reach
        float searchStartedAt = -999f, rangAt = -999f, rangErr;   // when it last heard a sound ring from a closed-in place
        Vector3 searchCentre, lastDisturbance;
        float lastDisturbanceTime = -999f, avoidUntil = -999f, restEndedAt = -999f;
        int avoidCell = -1;
        readonly List<(float d, HidingSpot s)> spotScratch = new List<(float, HidingSpot)>();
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
            // A sound from a closed-in, roofed place rings around the stone: harder to tell where it came from.
            // But that ringing is itself a clue: the sound came from somewhere closed in (searched below).
            bool rang = e.kind != NoiseKind.Ambient && HidingSpot.CoverAt(e.position, false).sheltered;
            if (rang) { r *= 1.6f; rangAt = Time.time; rangErr = err * 1.6f; }   // how far off it knows its guess may be
            Vector3 guess = graph.StandNear(e.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            Estimate = guess;
            LastHeardTime = Time.time;
            listenDir = e.position - transform.position; listenDir.y = 0f;
            bool loud = intensity * weight >= pursueIntensity;
            // Calm after a catch: it notes what it hears, but only a sound right beside it sets it off.
            if (Calm && e.kind != NoiseKind.Ambient && loud) CalmUntil = -99f;
            Evidence += intensity * weight * (Calm ? 0.5f : 1f);
            if (e.kind != NoiseKind.Ambient) { lastDisturbance = guess; lastDisturbanceTime = Time.time; }   // the stone settling is not news
            // A new sound where it gave up searching: that place is worth a look again.
            if (avoidCell >= 0 && e.kind != NoiseKind.Ambient && graph.NearestCell(guess) == avoidCell) avoidUntil = -999f;

            if (e.kind == NoiseKind.Ambient && intensity < 0.5f && Current != State.Patrol) return; // the stone settling: ignored while busy
            if ((loud || Evidence >= pursueEvidence) && e.kind != NoiseKind.Ambient)
            {
                CalmUntil = -99f;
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
        /// <summary>
        /// Whether it can see the player right now: the cone ahead of its head, its range (shorter for a crouching
        /// body, much shorter into a dark sheltered place), and rays from its eye to the head, chest and hips that
        /// only real stone can block. Exposure is the share of those three it can see. No place is hidden by being a
        /// "hiding spot": only by what is actually in the way.
        /// </summary>
        public bool InSight(out float distance) => InSight(out distance, out _);

        public bool InSight(out float distance, out bool sheltered)
        {
            distance = 0f; sheltered = false; Exposure = 0f;
            if (!canSee || player == null) return false;
            Vector3 feet = player.SimulatedPosition;
            bool crouch = player.IsCrouching;
            Vector3 eye = body && body.head ? body.head.position : transform.position + Vector3.up * 3f;
            Vector3 chest = feet + Vector3.up * (crouch ? 0.7f : 1.2f);
            Vector3 flat = chest - eye; flat.y = 0f;
            distance = flat.magnitude;
            float range = sightRange * (crouch ? 0.6f : 1f);
            if (distance > range) return false;
            var cover = HidingSpot.CoverAt(feet, crouch);
            sheltered = cover.sheltered;
            if (sheltered) { range = Mathf.Min(range, crouch ? shelterSightCrouched : shelterSight); if (distance > range) return false; }
            // Close by it notices you whichever way it faces, but not in the dark of a shelter: there it must look.
            if ((distance > nearSense || sheltered) && Vector3.Angle(transform.forward, flat) > sightHalfAngle) return false;
            int seen = 0;
            if (Clear(eye, feet + Vector3.up * (crouch ? 1.0f : 1.6f))) seen++;
            if (Clear(eye, chest)) seen++;
            if (Clear(eye, feet + Vector3.up * (crouch ? 0.35f : 0.6f))) seen++;
            Exposure = seen / 3f;
            return seen > 0;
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
            SeesPlayer = InSight(out float dist, out bool dark);
            if (!SeesPlayer) { Awareness = Mathf.Max(0f, Awareness - 0.35f * dt); return; }
            Vector3 feet = player.SimulatedPosition, here = transform.position;
            LastSeenTime = Time.time;
            seenIn = HidingSpot.At(feet);
            // It already reached into this place and could not get you: it knows you are there and that it cannot
            // reach. It watches (no new scream, no new chase) until its search runs out, then it leaves.
            if (unreachable != null && seenIn == unreachable) { Awareness = Mathf.Min(Awareness + dt, 0.9f); return; }
            // quicker close, slower far; quicker still when it is already hunting; running catches the eye;
            // slower into the dark of a shelter, and slower when it sees only part of you
            float need = dist < nearSense ? 0.35f : Mathf.Lerp(0.2f, spotTime * 2.2f, Mathf.Clamp01(dist / sightRange));
            if (Current == State.Pursue || Current == State.Search || Current == State.Investigate) need *= 0.5f;
            if (player.IsRunning) need *= 0.7f;
            if (dark) need *= shelterSpotScale;
            Awareness = Mathf.Min(1.5f, Awareness + dt / need * Exposure);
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
                glimpsed = true;
                waitUntil = Time.time + 1.6f;
            }
            else if (Current == State.Listen) { listenDir = dir; Estimate = graph.StandNear(feet); glimpsed = true; waitUntil = Mathf.Max(waitUntil, Time.time + 0.5f); }
        }

        // ------------------------------------------------------------------ states
        void Enter(State s)
        {
            if (Current == State.Search || s != State.Search) { Reaching = false; reachSpot = null; Peeking = false; }
            if (Current == State.Rest && s != State.Rest) restEndedAt = Time.time;
            if (s != State.Listen) glimpsed = false;
            if (s != State.Search) forcedSpot = null;
            Current = s; stateTime = Time.time; waitUntil = 0f;
            History.Add(s); if (History.Count > 64) History.RemoveAt(0);
            switch (s)
            {
                case State.Patrol: targetSpeed = patrolSpeed; PickPatrolTarget(); break;
                case State.Listen: targetSpeed = 0f; path.Clear(); if (body) body.Listen(listenDir); break;
                case State.Investigate: targetSpeed = investigateSpeed; break;
                case State.Search:
                {
                    targetSpeed = searchSpeed; widened = false;
                    // How long this search may last: varied, longer with more to go on and as the hunt grows. Only a
                    // new sound (or a new place, or a long while since) earns a new budget; seeing a player it cannot
                    // reach again, or losing the trail again in the same place, gives at most one short extension.
                    // So a search always ends.
                    bool samePlace = graph.StepsFrom(graph.NearestCell(searchCentre))[graph.NearestCell(Estimate)] <= 1;
                    bool fresh = lastDisturbanceTime > searchStartedAt || !samePlace || Time.time > SearchUntil + 20f;
                    if (fresh)
                    {
                        SearchUntil = Time.time + Mathf.Lerp(searchTime.x, searchTime.y, R()) * searchScale + Mathf.Min(Evidence, 1.5f) * searchEvidenceBonus;
                        extended = false; unreachable = null;
                    }
                    else if (!extended) { SearchUntil = Mathf.Max(SearchUntil, Time.time + 8f); extended = true; }
                    searchCentre = Estimate; searchStartedAt = Time.time;
                    BuildSearch();
                    if (forcedSpot != null && forcedSpot.mouth != null) searchPoints.Insert(0, (forcedSpot.mouth.position, forcedSpot));
                    NextSearchPoint(); break;
                }
                case State.Pursue: targetSpeed = pursueSpeed; break;
                case State.Return: targetSpeed = patrolSpeed; Repath(NearestAllowedCentre()); break;
                case State.Rest: targetSpeed = patrolSpeed; Repath(graph.Centre(PickRestCell())); waitUntil = float.MaxValue; break;
            }
        }

        public void ResetTo(Vector3 pos)
        {
            transform.position = pos; path.Clear(); Evidence = 0f; caughtThisLife = false; Reaching = false; Peeking = false;
            Awareness = 0f; SeesPlayer = false; roarUntil = -99f; avoidCell = -1; avoidUntil = -999f;
            seenIn = forcedSpot = unreachable = null; SearchUntil = -999f; searchStartedAt = -999f; rangAt = -999f; extended = false;
            Enter(State.Patrol);
        }

        /// <summary>
        /// After a catch (called by the stage, once it has put the stalker far away): for this long it patrols and
        /// listens but does not go looking. It still sees: if it sees you, it comes. A sound right beside it, or a
        /// pile of sounds, ends the calm at once, so it is never a safe period to exploit.
        /// </summary>
        public void BeginCalm(float seconds) { CalmUntil = Time.time + Mathf.Max(0f, seconds); Evidence = 0f; }

        /// <summary>
        /// Gives up on a search: nothing more to go on. It walks off, and its patrol keeps away from that place for a
        /// while, unless it hears something there again.
        /// </summary>
        void GiveUp()
        {
            SearchesAbandoned++;
            unreachable = null; forcedSpot = null;
            avoidCell = graph.NearestCell(searchCentre);
            avoidUntil = Time.time + avoidAfterSearch;
            Evidence *= 0.3f;
            Enter(State.Return);
        }

        /// <summary>
        /// Where it rests: its lair for this stage of the hunt if that is out of the way, otherwise another reachable
        /// cell in its range at least restMinSteps along the maze from the player (the hunt's pacing, not a sense:
        /// it never rests on top of you).
        /// </summary>
        int PickRestCell()
        {
            int here = graph.NearestCell(transform.position);
            if (player == null) return lairCell >= 0 ? lairCell : here;
            var fromPlayer = Steps(graph.NearestCell(player.SimulatedPosition), ref stepsPlayer);
            bool Ok(int c) => c >= 0 && Allowed(c) && fromPlayer[c] != int.MaxValue && fromPlayer[c] >= restMinSteps;
            if (Ok(lairCell)) return lairCell;
            // Otherwise a nearby place far enough from the player (among the nearest few, one at random), not a long trek;
            // failing that, the allowed place farthest from the player. Runs once when it decides to rest.
            var fromHere = Steps(here, ref stepsHere);
            int nearest = int.MaxValue, best = -1, bestSteps = -1;
            for (int c = 0; c < graph.Count; c++) if (Ok(c) && fromHere[c] < nearest) nearest = fromHere[c];
            if (nearest != int.MaxValue)
            {
                int seen = 0, pick = -1;
                for (int c = 0; c < graph.Count; c++)
                    if (Ok(c) && fromHere[c] <= nearest + 2 && rng.Next(++seen) == 0) pick = c;   // uniform among them
                return pick;
            }
            for (int c = 0; c < graph.Count; c++)
                if (Allowed(c) && fromPlayer[c] != int.MaxValue && fromPlayer[c] > bestSteps) { bestSteps = fromPlayer[c]; best = c; }
            return best >= 0 ? best : (lairCell >= 0 ? lairCell : here);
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
            bool restReady = Time.time - restEndedAt > restCooldown;
            if (restChance > 0f && lairCell >= 0 && restReady && R() < restChance) { Enter(State.Rest); return; }
            int here = graph.NearestCell(transform.position);
            var d = Steps(here, ref stepsHere);   // the graph reuses one buffer: keep a copy of each
            bool avoiding = avoidCell >= 0 && Time.time < avoidUntil;
            var fromAvoid = avoiding ? Steps(avoidCell, ref stepsAvoid) : null;
            // Late in the hunt it is drawn back, now and then, toward the last place it heard something.
            bool pulled = memoryPull > 0f && Time.time - lastDisturbanceTime < 120f && R() < memoryPull;
            int pullCell = pulled ? graph.NearestCell(lastDisturbance) : -1;
            var fromPull = pulled ? Steps(pullCell, ref stepsPull) : null;
            // A few candidates; walk to the farthest of them (long walks through the corridors, not dithering),
            // or (pulled) to the one nearest the remembered sound. Never back into a place it just gave up on.
            int best = -1; float bestScore = float.MinValue;
            for (int k = 0, valid = 0; k < 40 && valid < 6; k++)   // draw until six usable candidates (most cells are off-limits early on)
            {
                int c = rng.Next(graph.Count);
                if (!Allowed(c) || d[c] == int.MaxValue) continue;
                if (avoiding && fromAvoid[c] <= 2) continue;
                valid++;
                float score = pulled ? -fromPull[c] : d[c];
                if (score > bestScore) { bestScore = score; best = c; }
            }
            if (best < 0 && avoiding)   // nothing drawn: the allowed cell farthest from where it gave up
                for (int c = 0; c < graph.Count; c++)
                    if (Allowed(c) && d[c] != int.MaxValue && fromAvoid[c] != int.MaxValue && fromAvoid[c] > bestScore) { bestScore = fromAvoid[c]; best = c; }
            if (best < 0) best = graph.NearestCell(NearestAllowedCentre());
            Repath(graph.Centre(best));
        }

        /// <summary>
        /// Where to look, nearest first: the place it thinks the sound came from; the hiding places whose mouths are
        /// near it (how many depends on how much it has to go on: none for a faint, single sound, up to two when the
        /// evidence is strong, and always one whose mouth the sound came from); then the cells around. It does not
        /// know where you are: it knows the stone, and goes where a hiding body could be.
        /// </summary>
        void BuildSearch()
        {
            searchPoints.Clear();
            int c = graph.NearestCell(Estimate);
            spotScratch.Clear();
            foreach (var s in HidingSpot.Spots)
            {
                if (s == null || s.mouth == null) continue;
                float d = graph.WalkDistance(s.mouth.position, Estimate);
                if (d < 15f) spotScratch.Add((d, s));
            }
            spotScratch.Sort((x, y) => x.d.CompareTo(y.d));
            int spotsToCheck = Evidence >= 0.8f ? 2 : Evidence >= 0.35f ? 1 : (R() < 0.5f ? 1 : 0);
            if (spotScratch.Count > 0 && spotScratch[0].d < 4f) spotsToCheck = Mathf.Max(spotsToCheck, 1);   // the sound came from right there
            // The last sound it heard rang, closed in: it came from a hollow. It knows how far off its guess may be, so it
            // checks every hollow within that, nearest first (at most three). The clue holds while that sound is the latest
            // it heard (it used to lapse 5 s after the sound, before a stalker walking over to look could start searching,
            // and only the one hollow nearest a guess up to 6 m off was checked: usually the wrong one).
            if (rangAt >= LastHeardTime && Time.time - rangAt < 30f)
            {
                float reach = Mathf.Max(7f, rangErr + 1.5f); int inRange = 0;
                foreach (var e in spotScratch) if (e.d < reach) inRange++;
                spotsToCheck = Mathf.Max(spotsToCheck, Mathf.Min(inRange, 3));
            }
            searchPoints.Add((Estimate, null));
            for (int i = 0; i < spotScratch.Count && i < spotsToCheck; i++) searchPoints.Add((spotScratch[i].s.mouth.position, spotScratch[i].s));
            foreach (int n in graph.Around(c, 1))
                if (n != c && searchPoints.Count < 6 && R() < 0.7f)
                    searchPoints.Add((graph.StandNear(graph.Centre(n) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 6f), null));
        }

        /// <summary>The first ring is done and there is still time and something to go on: look one ring further out.</summary>
        void WidenSearch()
        {
            widened = true;
            int c = graph.NearestCell(searchCentre);
            var d = Steps(c, ref stepsHere);
            for (int n = 0; n < d.Length; n++)
                if (d[n] == 2 && searchPoints.Count < 4 && R() < 0.6f)
                    searchPoints.Add((graph.StandNear(graph.Centre(n) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 6f), null));
        }

        int[] stepsHere, stepsAvoid, stepsPull, stepsPlayer;
        /// <summary>A private copy of the graph's step counts from a cell (its own buffer is shared and reused).</summary>
        int[] Steps(int from, ref int[] into)
        {
            var src = graph.StepsFrom(from);
            if (into == null || into.Length != src.Length) into = new int[src.Length];
            System.Array.Copy(src, into, src.Length);
            return into;
        }

        void NextSearchPoint()
        {
            bool early = Time.time - searchStartedAt < minSearch;   // it does not leave the moment it runs out of places
            if (searchPoints.Count == 0 && !widened && (Evidence > 0.2f || early) && Time.time < SearchUntil - 6f) WidenSearch();
            if (searchPoints.Count == 0 && early && Time.time < SearchUntil)
            { reachSpot = null; Peeking = false; waitUntil = Time.time + 1.5f + R() * 1.5f; if (body) body.Listen(Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward); return; }   // stands, turns, listens
            if (searchPoints.Count == 0 || Time.time > SearchUntil) { GiveUp(); return; }
            var (at, spot) = searchPoints[0];
            searchPoints.RemoveAt(0);
            reachSpot = spot;
            Peeking = false;
            Repath(at);
            waitUntil = 0f;
        }

        /// <summary>Reach into this spot? Only with enough to go on, or when the sound came from right at its mouth.</summary>
        bool ReachJustified(HidingSpot s) =>
            (s == seenIn && Time.time - LastSeenTime < 10f) ||   // it saw you in there
            Evidence >= reachEvidence || (s.mouth != null && Time.time - LastHeardTime < 20f && graph.WalkDistance(s.mouth.position, Estimate) < 3f);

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
                    if (arrived) { if (waitUntil == 0f) { waitUntil = Time.time + (2f + R() * 4f) * pauseScale; if (body) body.Listen(transform.forward); } else if (Time.time > waitUntil) { waitUntil = 0f; PickPatrolTarget(); } }
                    break;
                case State.Rest:
                    if (arrived && waitUntil == float.MaxValue) waitUntil = Time.time + Mathf.Lerp(restTime.x, restTime.y, R());
                    else if (arrived && Time.time > waitUntil) { waitUntil = 0f; Enter(State.Patrol); }
                    break;
                case State.Listen:
                    if (Time.time > waitUntil)
                    {
                        // Calm after a catch: a sound makes it stop and turn, nothing more (unless it glimpsed you).
                        if (Calm && !glimpsed) Enter(State.Patrol);
                        else { Enter(State.Investigate); Repath(Estimate); }
                    }
                    break;
                case State.Investigate:
                    if (arrived) Enter(State.Search);
                    break;
                case State.Search:
                    if (!Reaching && !Peeking && Time.time > SearchUntil) { GiveUp(); break; }   // out of time and nothing new: it leaves
                    if (!arrived) break;
                    if (reachSpot != null && !Peeking && !Reaching && reachSpot == forcedSpot)
                    {
                        // It saw you go in here: no looking, it reaches straight in.
                        forcedSpot = null;
                        Reaching = true; SpotsReached++; reachUntil = Time.time + 2.6f;
                        if (body) body.Reach(reachSpot.Direction);
                    }
                    else if (reachSpot != null && !Peeking && !Reaching)
                    {
                        // At a hiding place: first it looks in (its sight decides what it sees), then decides.
                        Peeking = true; SpotsPeeked++; peekUntil = Time.time + 1.4f + R() * 1.0f;
                        if (body) body.Listen(reachSpot.Direction);
                    }
                    else if (Peeking)
                    {
                        if (Time.time < peekUntil) break;
                        Peeking = false;
                        if (ReachJustified(reachSpot))
                        {
                            Reaching = true; SpotsReached++; reachUntil = Time.time + 2.6f;
                            if (body) body.Reach(reachSpot.Direction);
                        }
                        else { reachSpot = null; NextSearchPoint(); }
                    }
                    else if (Reaching)
                    {
                        if (player != null && reachSpot != null && reachSpot.InReach(player.SimulatedPosition)) Touch();
                        if (Time.time > reachUntil)
                        {
                            // It felt nothing. If it had seen you go in here, it now knows it cannot reach you there.
                            if (reachSpot != null && seenIn == reachSpot) unreachable = reachSpot;   // last seen in here, not since outside
                            Reaching = false; reachSpot = null; if (body) body.EndReach(); NextSearchPoint();
                        }
                    }
                    else if (waitUntil == 0f) { waitUntil = Time.time + 1.2f + R() * 1.6f; if (body) body.Listen(transform.forward); }
                    else if (Time.time > waitUntil) NextSearchPoint();
                    break;
                case State.Pursue:
                    // It ran to where it saw you, and you are in a hiding place it can get its arm into: it reaches in.
                    if (arrived && seenIn != null && seenIn != unreachable && Time.time - LastSeenTime < 2.5f && !Roaring)
                    { forcedSpot = seenIn; Awareness = Mathf.Min(Awareness, 0.5f); Enter(State.Search); break; }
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
            bool chasing = Current == State.Pursue;
            float pace = chasing ? (SeesPlayer || Time.time - LastSeenTime < chaseGrace ? chaseSpeed : trailSpeed) : targetSpeed * huntPace;
            float want = path.Count > 0 ? pace : 0f;
            if (Current == State.Listen || Reaching || Peeking || Roaring) want = 0f;
            Speed = Mathf.MoveTowards(Speed, want, (want > Speed ? (chasing ? chaseAccel : 3.5f) : 7f) * dt);
            Vector3 pos = transform.position;
            Vector3 face = (Reaching || Peeking) && reachSpot != null ? reachSpot.Direction : (Current == State.Listen || Roaring) && listenDir.sqrMagnitude > 0.01f ? listenDir : Vector3.zero;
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
