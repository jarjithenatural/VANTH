using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;

namespace Vanth.Threshold
{
    /// <summary>
    /// The thing that walks the Threshold. It hunts by sound on the noise bus, measured along the maze (a noise behind
    /// a wall reaches it the long way round, or not at all), by touch (its long arms, its body brushing past), and by
    /// sight: a cone ahead of its head, blocked by stone, short into the dark of a shelter. It never knows where the
    /// player is: it knows what it heard, what it glimpsed and where (its memory, StalkerMemory), and the stone.
    ///
    /// States (Current): Dormant (folded up where it rests, half asleep: only a sound or someone close wakes it),
    /// Patrol (walks the maze), Stalk (creeps back, slow and quiet, toward something it noticed a while ago, peering
    /// round corners), Listen (a sound or a glimpse: it freezes and turns toward it), Investigate (walks to where it
    /// thinks it came from, only roughly), Search (works through the places a body could be: the guess, the way you
    /// were going, hiding places and machines near it, objects that fell, the cells around), Pursue (strong evidence:
    /// it screams and runs), Lost (it has lost you: it stops dead, listens, then follows the way you were going, not
    /// always the right way), Return, Rest. Mode is the finer, readable label (Detecting, Checking a hiding place...).
    /// </summary>
    public class Stalker : MonoBehaviour
    {
        public enum State { Patrol, Listen, Investigate, Search, Pursue, Return, Rest, Dormant, Stalk, Lost, Ambush }

        /// <summary>What it is doing, in the words of the design (for the voice, the debug view and tests).</summary>
        public enum Mode { Dormant, Wandering, Stalking, Suspicious, Investigating, Searching, CheckingHide, Detecting, Chasing, Losing, Returning, Resting }

        [Header("World")]
        public MazeGraph graph;
        public PlayerMovement player;
        public StalkerBody body;

        [Header("Speeds (m/s)")]
        public float patrolSpeed = 1.7f;
        public float investigateSpeed = 2.8f;
        public float searchSpeed = 2.1f;
        [Tooltip("Creeping toward an old clue: slow, and its steps are soft.")]
        public float stalkSpeed = 1.25f;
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
        [Tooltip("Running into a turn sharper than this (degrees) it has to brake and plant itself: corners are where you gain ground.")]
        public float brakeAngle = 40f;
        [Tooltip("The speed it can take a right-angle turn at (m/s).")]
        public float cornerSpeed = 5f;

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
        [Tooltip("How far it sees a standing player (a crouching one at 60% of this). Short: its eyes are poor; it hunts mostly by ear.")]
        public float sightRange = 12f;
        [Tooltip("Half the width of what it sees ahead (degrees).")]
        public float sightHalfAngle = 60f;
        [Tooltip("Within this distance its view is much wider (peripheral): half-angle closeHalfAngle.")]
        public float closeSight = 7f;
        [Tooltip("Half the width of what it sees within closeSight (degrees).")]
        [Range(60f, 180f)] public float closeHalfAngle = 105f;
        [Tooltip("Closer than this it notices you whichever way it faces.")]
        public float nearSense = 4.5f;
        [Tooltip("Seconds of clear view it needs, at middle distance, to be sure (quicker close, slower far).")]
        public float spotTime = 0.45f;
        [Tooltip("How long it rears and screams when it sees you, before it runs.")]
        public float roarTime = 1.1f;
        [Tooltip("Into a sheltered (dark, roofed, closed-in) place it sees only this far: standing / crouching (metres).")]
        public float shelterSight = 5.5f, shelterSightCrouched = 2.2f;
        [Tooltip("Seeing into a sheltered place takes this much longer.")]
        public float shelterSpotScale = 1.6f;
        [Tooltip("Sight checks per second (rays are cast this often, not every frame).")]
        public float sightRate = 20f;

        [Header("Search")]
        [Tooltip("How long it searches one place at most (s): a random time in this range, so it is never the same twice.")]
        public Vector2 searchTime = new Vector2(20f, 35f);
        [Tooltip("Even with nowhere left to look, a search lasts at least this long (seconds): it stands, turns and listens.")]
        public float minSearch = 8f;
        [Tooltip("More evidence, longer search: seconds added per unit of evidence (up to 1.5 units).")]
        public float searchEvidenceBonus = 6f;
        [Tooltip("Evidence it needs before it reaches into a hiding place (a closer sound right at a mouth also justifies it).")]
        public float reachEvidence = 0.55f;
        [Tooltip("Evidence it needs before it tears open a cabinet or a machine it has listened at (more than reaching in: opening is loud).")]
        public float openEvidence = 0.8f;
        [Tooltip("Having given up on a place, it keeps its patrol away from it for this long (s), unless it hears something there again.")]
        public float avoidAfterSearch = 45f;
        [Tooltip("Chance, on giving up, that it comes back later, creeping, when you think it has gone.")]
        [Range(0, 1)] public float doubleBackChance = 0.35f;
        public Vector2 doubleBackDelay = new Vector2(15f, 35f);
        [Tooltip("Chance a search also takes in an older clue somewhere else: a false lead, now and then.")]
        [Range(0, 1)] public float falseLeadChance = 0.2f;
        [Tooltip("Losing you, chance it follows the wrong branch of the corridor.")]
        [Range(0, 1)] public float wrongTurnChance = 0.25f;

        [Header("Dormant")]
        [Tooltip("Woken by a sound at least this loud where it rests (intensity 0..1).")]
        public float wakeIntensity = 0.2f;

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

        [Header("Memory")]
        public StalkerMemory memory = new StalkerMemory();

        [Header("Body language and surfaces")]
        [Tooltip("Walking about, chance (each new walk) it goes on all fours instead of upright (more as the hunt grows).")]
        [Range(0, 1)] public float patrolCrawlChance = 0.25f;
        [Tooltip("Creeping toward something: chance it crawls on all fours / scuttles in the bridge (else upright, crouched).")]
        [Range(0, 1)] public float stalkCrawlChance = 0.5f, stalkBridgeChance = 0.25f;
        [Tooltip("Investigating and searching: chance (per place) it goes on all fours.")]
        [Range(0, 1)] public float searchCrawlChance = 0.35f;
        [Tooltip("Chasing out of reach, chance per second it rolls over into the bridge and comes on head first for a while.")]
        [Range(0, 1)] public float chaseBridgeChance = 0.18f;
        public Vector2 bridgeBurst = new Vector2(2.5f, 4.5f);
        [Tooltip("At the start of each long straight corridor, chance it takes to the wall: walking / hunting.")]
        [Range(0, 1)] public float wallRunChance = 0.3f, wallRunChanceHunt = 0.35f;

        [Header("Ambush")]
        [Tooltip("Losing you, chance it goes ahead to a doorway on your way and hangs from the lintel above it, waiting.")]
        [Range(0, 1)] public float ambushChance = 0.4f;
        [Tooltip("Walking about, chance (each walk) it picks a doorway to lurk over instead.")]
        [Range(0, 1)] public float lurkChance = 0.08f;
        [Tooltip("How long it waits up there (s).")]
        public Vector2 ambushTime = new Vector2(14f, 26f);
        [Tooltip("From a perch, it throws itself at someone it sees within this distance (across, m); further, it climbs down and runs.")]
        public float dropReach = 8f;

        [Header("Habits")]
        [Tooltip("How much it favours places where it has found you (or watched you hide) before, when it searches.")]
        [Range(0, 1)] public float habitWeight = 0.35f;
        /// <summary>Places it has found you in or watched you hide in (by object), over every life in this session.</summary>
        public static readonly Dictionary<EntityId, int> Habits = new Dictionary<EntityId, int>();

        public int Ambushes { get; private set; }
        public int DropAttacks { get; private set; }

        public State Current { get; private set; } = State.Patrol;
        public Mode CurrentMode { get; private set; } = Mode.Wandering;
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
        public Vector3 LastSeenPosition { get; private set; }
        public int Sightings { get; private set; }
        /// <summary>How much of the player its last sight check saw (0..1: head, chest, hips; partial = slower).</summary>
        public float Exposure { get; private set; }
        /// <summary>Looking into a hiding place from its mouth (before deciding whether to reach in).</summary>
        public bool Peeking { get; private set; }
        /// <summary>Tearing open a cabinet or a machine.</summary>
        public bool Opening { get; private set; }
        /// <summary>Crouched over something on the floor (an object that fell).</summary>
        public bool Inspecting { get; private set; }
        /// <summary>When the current search gives up (Time.time), and how many searches gave up / spots it looked into.</summary>
        public float SearchUntil { get; private set; }
        public int SearchesAbandoned { get; private set; }
        public int SpotsPeeked { get; private set; }
        public int SpotsReached { get; private set; }
        public int PropsInspected { get; private set; }
        public int PropsOpened { get; private set; }
        public int ObjectsInspected { get; private set; }
        public int Losses { get; private set; }
        public int WrongTurns { get; private set; }
        public int DoubleBacks { get; private set; }
        public int FalseLeads { get; private set; }
        /// <summary>After a catch: until this time it walks and listens but does not go looking (sight still works).</summary>
        public float CalmUntil { get; private set; } = -99f;
        public bool Calm => Time.time < CalmUntil;
        public bool Roaring => Time.time < roarUntil;
        public bool Waking => Time.time < wakeUntil;
        /// <summary>Where it thinks you went when it lost you (for the debug view).</summary>
        public Vector3 Prediction { get; private set; }
        /// <summary>Raised when it sees you clearly and starts the chase.</summary>
        public event System.Action Spotted;
        /// <summary>Raised when it touches the player (the stage decides what happens).</summary>
        public event System.Action Caught;
        /// <summary>Raised when the mode changes (the voice listens).</summary>
        public event System.Action<Mode> ModeChanged;
        /// <summary>Raised when it finds someone in a hiding place (the moment before the catch).</summary>
        public event System.Action FoundHidden;
        /// <summary>Raised when it wakes from dormancy.</summary>
        public event System.Action Woke;
        public readonly List<State> History = new List<State>();

        // a place to look, and what is there
        struct Point { public Vector3 at; public HidingSpot spot; public HideProp prop; public Throwable obj; public bool trail; }
        readonly List<Vector3> path = new List<Vector3>();
        readonly List<Point> searchPoints = new List<Point>();
        float stateTime, waitUntil, targetSpeed, roarUntil = -99f, repathAt, wakeUntil = -99f, dormantUntil = -99f;
        Vector3 listenDir;
        HidingSpot reachSpot;
        HideProp checkProp;
        Throwable checkObj;
        float reachUntil, peekUntil, openUntil;
        bool caughtThisLife, widened, glimpsed, extended, foundSomeone;
        HidingSpot seenIn, forcedSpot, unreachable;   // where it last saw you hide; a spot it must reach into; one it could not reach
        HideProp forcedProp;                          // a cabinet or machine it watched you get into
        float searchStartedAt = -999f, rangAt = -999f, rangErr;
        Vector3 searchCentre, lastDisturbance;
        float lastDisturbanceTime = -999f, avoidUntil = -999f, restEndedAt = -999f;
        int avoidCell = -1;
        float doubleBackAt = -1f; Vector3 doubleBackTo;
        Vector3 lastSeenVel, travelDir; float travelTime = -99f;
        Vector3 lastStepPos; float lastStepTime = -99f;
        float sightAcc, lastSightDt;
        readonly List<(float d, HidingSpot s, HideProp p)> spotScratch = new List<(float, HidingSpot, HideProp)>();
        System.Random rng;

        void Awake() { rng = new System.Random(911); }
        void OnEnable() { Noise.Emitted += OnNoise; HideProp.PlayerEntered += OnPlayerHid; if (body) body.Landed += OnLanded; }
        void OnDisable() { Noise.Emitted -= OnNoise; HideProp.PlayerEntered -= OnPlayerHid; if (body) body.Landed -= OnLanded; }

        // ------------------------------------------------------------------ the body's surfaces: ambush and landing
        enum AfterDrop { None, Pursue, Search, Investigate, Patrol }
        AfterDrop afterDrop;
        Vector3 ambushDoor, ambushDir, ambushWatch; float ambushUntil; bool ambushTried; int ambushNoises;
        StalkerBody.Posture postureRoll = StalkerBody.Posture.Upright, lastPosture = StalkerBody.Posture.Upright;
        float bridgeUntil = -1f, nextBridgeRoll, wallTryUntil; Vector3 lastSegKey;

        static int Habit(Object o) => o != null && Habits.TryGetValue(o.GetEntityId(), out int c) ? c : 0;
        static void Learn(Object o) { if (o == null) return; var id = o.GetEntityId(); Habits.TryGetValue(id, out int c); Habits[id] = c + 1; }

        /// <summary>The body came down from a wall or a lintel here: the anchor goes where the body is.</summary>
        void OnLanded(Vector3 at)
        {
            at.y = graph ? graph.origin.y : at.y;
            Vector3 f = at - transform.position; f.y = 0f;
            transform.position = at;
            if (f.sqrMagnitude > 0.04f) transform.rotation = Quaternion.LookRotation(f.normalized);
            var next = afterDrop; afterDrop = AfterDrop.None;
            switch (next)
            {
                case AfterDrop.Pursue: if (Current != State.Pursue) Enter(State.Pursue); Repath(Estimate); break;
                case AfterDrop.Search: Estimate = graph.StandNear(at); Enter(State.Search); break;
                case AfterDrop.Investigate: Enter(State.Investigate); Repath(Estimate); break;
                case AfterDrop.Patrol: Enter(State.Patrol); break;
                default: if (path.Count > 0 && graph) Repath(path[path.Count - 1]); break;
            }
        }

        static bool LintelAt(MazeGraph g, Vector3 door)
        {
            door.y = g.origin.y;
            if (!Physics.Raycast(door + Vector3.up * 1.2f, Vector3.up, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) return false;
            float hl = h.point.y - g.origin.y;
            return h.normal.y < -0.9f && hl > 3.2f && hl < 7.6f;
        }

        /// <summary>A doorway with a lintel it can hang from, near `near`, that it can walk to within `maxWalk` metres.</summary>
        bool FindLintelDoor(Vector3 near, float maxWalk, out Vector3 door, out Vector3 dir)
        {
            door = dir = Vector3.zero;
            float best = float.MaxValue;
            foreach (int c in graph.Around(graph.NearestCell(near), 2))
            {
                var nb = new List<int>(graph.Neighbours(c));
                foreach (int n in nb)
                {
                    if (n < c) continue;
                    Vector3 d = (graph.Centre(c) + graph.Centre(n)) * 0.5f;
                    if (!LintelAt(graph, d)) continue;
                    float w = graph.WalkDistance(transform.position, d);
                    if (!(w < maxWalk) || w < 4f) continue;
                    float score = Vector3.Distance(d, near) + R() * 4f;
                    if (score < best) { best = score; door = d; dir = graph.Centre(n) - graph.Centre(c); dir.y = 0f; dir.Normalize(); }
                }
            }
            return best < float.MaxValue;
        }

        /// <summary>Goes to a doorway, climbs and hangs from its lintel, watching `watch`.</summary>
        public void BeginAmbush(Vector3 door, Vector3 dir, Vector3 watch)
        {
            ambushDoor = door; ambushDir = dir; ambushWatch = watch;
            Enter(State.Ambush);
            Vector3 ad = dir; if (Vector3.Dot(door - transform.position, ad) < 0f) ad = -ad;
            Repath(graph.StandNear(door - ad * 1.6f));
            Ambushes++;
        }

        /// <summary>From its perch, it throws itself at the player.</summary>
        void DropAttack()
        {
            if (!body || player == null) return;
            Vector3 v = player.Velocity; v.y = 0f;
            Vector3 at = player.SimulatedPosition + v * 0.3f;
            Estimate = graph.StandNear(at);
            body.DropTo(at, true);
            afterDrop = AfterDrop.Pursue;
            DropAttacks++; Sightings++;
            Enter(State.Pursue);
            Spotted?.Invoke();
        }

        /// <summary>Which posture now (the body gets there smoothly; it is forced to all fours on walls and in the air).</summary>
        /// <summary>For tests and the debug view: hold this posture whatever it is doing.</summary>
        public StalkerBody.Posture? Debug_Posture;

        StalkerBody.Posture DecidePosture()
        {
            if (Debug_Posture.HasValue) return Debug_Posture.Value;
            var Q = StalkerBody.Posture.Quad;
            if (Time.time < wallTryUntil || (body && !body.OnFloor)) return Q;
            switch (Current)
            {
                case State.Pursue:
                {
                    if (Time.time < bridgeUntil) return StalkerBody.Posture.Bridge;
                    if (Time.time > nextBridgeRoll)
                    {
                        nextBridgeRoll = Time.time + 1f;
                        float dist = player != null ? Vector3.Distance(Flat(player.SimulatedPosition), Flat(transform.position)) : 99f;
                        if (Speed > 5f && dist > 9f && R() < chaseBridgeChance) bridgeUntil = Time.time + Mathf.Lerp(bridgeBurst.x, bridgeBurst.y, R());
                    }
                    return Q;
                }
                case State.Lost: case State.Ambush: return Q;
                case State.Dormant: return StalkerBody.Posture.Upright;
                case State.Listen: return lastPosture;
                default: return postureRoll;
            }
        }

        void RollPosture(float crawl, float bridge = 0f)
        {
            float r = R();
            postureRoll = r < bridge ? StalkerBody.Posture.Bridge : r < bridge + crawl ? StalkerBody.Posture.Quad : StalkerBody.Posture.Upright;
        }

        /// <summary>At the start of a long straight corridor, now and then it takes to the wall.</summary>
        void MaybeWallRun()
        {
            if (!body || !body.allowSurfaces || body.CurrentRoute != null || path.Count == 0 || Speed < 0.6f) { if (path.Count == 0) wallTryUntil = 0f; return; }
            bool hunt = Current == State.Pursue;
            if ((path[0] - lastSegKey).sqrMagnitude > 0.01f)
            {
                lastSegKey = path[0];
                float chance = 0f;
                if (hunt)
                {
                    float dist = player != null ? Vector3.Distance(Flat(player.SimulatedPosition), Flat(transform.position)) : 99f;
                    if (!Roaring && Time.time > bridgeUntil && (!SeesPlayer || dist > 14f)) chance = wallRunChanceHunt;
                }
                else if (Current == State.Patrol || Current == State.Return || Current == State.Stalk || Current == State.Investigate || Current == State.Rest) chance = wallRunChance;
                else if (Current == State.Search && checkProp == null && reachSpot == null && checkObj == null) chance = wallRunChance * 0.6f;
                wallTryUntil = R() < chance ? Time.time + 1.2f : 0f;
            }
            if (Time.time < wallTryUntil && body.Quadness > 0.95f && body.TryWallRun(path, hunt)) wallTryUntil = 0f;
        }

        float R() => (float)rng.NextDouble();
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------ hearing
        void OnNoise(NoiseEvent e)
        {
            if (!isActiveAndEnabled || graph == null) return;
            float d = graph.WalkDistance(e.position, transform.position);
            if (!(d < e.radius)) return;                              // too far along the corridors (or no way through)
            float intensity = 1f - d / e.radius;
            float weight = e.kind == NoiseKind.Ambient ? 0.25f : e.kind == NoiseKind.Object ? 1.3f : 1f;

            // Folded up and half asleep: only a real sound, loud enough where it rests, wakes it.
            bool wasWaking = Waking;
            if (Current == State.Dormant)
            {
                if (e.kind == NoiseKind.Ambient || intensity * weight < wakeIntensity) return;
                listenDir = e.position - transform.position; listenDir.y = 0f;
                Wake(true);
            }
            if (wasWaking) return;

            Heard++;
            LastIntensity = intensity;
            // Where it thinks the sound came from: the fainter, the further off its guess.
            float err = maxError * (1f - intensity) * (1f - intensity) + 0.6f;
            float a = R() * Mathf.PI * 2f, r = R() * err;
            // A sound from a closed-in, roofed place rings around the stone: harder to tell where it came from.
            // But that ringing is itself a clue: the sound came from somewhere closed in (searched below).
            bool rang = e.kind != NoiseKind.Ambient && HidingSpot.CoverAt(e.position, false).sheltered;
            if (rang) { r *= 1.6f; rangAt = Time.time; rangErr = err * 1.6f; }
            Vector3 guess = graph.StandNear(e.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            Estimate = guess;
            LastHeardTime = Time.time;
            listenDir = e.position - transform.position; listenDir.y = 0f;
            bool loud = intensity * weight >= pursueIntensity;
            if (Calm && e.kind != NoiseKind.Ambient && loud) CalmUntil = -99f;
            Evidence += intensity * weight * (Calm ? 0.5f : 1f);

            // memory: what it was, and where it thinks it was
            int cell = graph.NearestCell(guess);
            if (e.kind == NoiseKind.Ambient) memory.Note(LeadKind.Settling, guess, cell, 0.15f * intensity);
            else
            {
                lastDisturbance = guess; lastDisturbanceTime = Time.time;
                Component src = null;
                if (e.kind == NoiseKind.Object) src = Throwable.Near(e.position, 1.6f);
                if (src == null) src = HideProp.Near(e.position, 2.2f);
                var kind = src is Throwable ? LeadKind.Object : rang ? LeadKind.Ring : LeadKind.Sound;
                memory.Note(kind, src is Throwable ? e.position : guess, cell, Mathf.Clamp01(intensity * weight), src);
                // footsteps one after another: the way the player is going (a corridor run gives itself away)
                if (e.byPlayer && (e.kind == NoiseKind.Step || e.kind == NoiseKind.Land || e.kind == NoiseKind.Slide))
                {
                    Vector3 step = e.position - lastStepPos; step.y = 0f;
                    if (Time.time - lastStepTime < 1.6f && step.magnitude > 1.2f && step.magnitude < 10f) { travelDir = step.normalized; travelTime = Time.time; }
                    lastStepPos = e.position; lastStepTime = Time.time;
                }
            }
            // A new sound where it gave up searching: that place is worth a look again.
            if (avoidCell >= 0 && e.kind != NoiseKind.Ambient && cell == avoidCell) avoidUntil = -999f;

            if (e.kind == NoiseKind.Ambient && intensity < 0.5f && Current != State.Patrol && Current != State.Stalk) return; // the stone settling: ignored while busy
            if ((loud || Evidence >= pursueEvidence) && e.kind != NoiseKind.Ambient)
            {
                CalmUntil = -99f;
                if (Current != State.Pursue) Enter(State.Pursue);
                Repath(Estimate);
                return;
            }
            switch (Current)
            {
                case State.Patrol: case State.Return: case State.Rest: case State.Stalk:
                    Enter(State.Listen); waitUntil = Time.time + Mathf.Lerp(2.6f, 1.2f, intensity); break;
                case State.Listen:
                    waitUntil = Mathf.Max(waitUntil, Time.time + (Waking ? 1.2f : 0.6f)); break;
                case State.Investigate: case State.Search: case State.Lost:
                    if (Opening || foundSomeone) break;                // busy with its hands
                    Enter(State.Investigate); Repath(Estimate); break;
                case State.Pursue:
                    Repath(Estimate); break;
                case State.Ambush:
                    // up there it turns its head to every sound and keeps still; a few of them and it comes down to look
                    if (body && body.Perched)
                    {
                        body.Listen(listenDir);
                        if (++ambushNoises >= 3) { afterDrop = AfterDrop.Investigate; body.DropTo(transform.position, false); }
                    }
                    break;
            }
        }

        /// <summary>The player got into a cabinet or a machine. If it was watching, it knows which one.</summary>
        void OnPlayerHid(HideProp p)
        {
            if (p == null || Current == State.Dormant) return;
            bool watched = SeesPlayer || Time.time - LastSeenTime < 0.9f;
            if (!watched) return;
            forcedProp = p; Learn(p);
            memory.Note(LeadKind.HideEntry, p.InspectPoint, graph ? graph.NearestCell(p.InspectPoint) : -1, 1f, p);
            Estimate = graph ? graph.StandNear(p.InspectPoint) : p.InspectPoint;
            if (Current == State.Pursue) Repath(Estimate);
        }

        // ------------------------------------------------------------------ sight
        /// <summary>
        /// Whether it can see the player right now: the cone ahead of its head, its range (shorter for a crouching
        /// body, much shorter into a dark sheltered place), and rays from its eye to the head, chest and hips that
        /// only real stone (or hanging sheets that are still) can block. Exposure is the share of those three it can
        /// see. No place is hidden by being a "hiding spot": only by what is actually in the way.
        /// </summary>
        /// <summary>Debug: why the last sight check failed (off, inside, range, shelter, cone, blocked) or "seen".</summary>
        public string SightWhy { get; private set; } = "";
        public string SightBlocker { get; private set; } = "";
        public bool InSight(out float distance) => InSight(out distance, out _);

        public bool InSight(out float distance, out bool sheltered)
        {
            distance = 0f; sheltered = false; Exposure = 0f; SightWhy = "off";
            if (!canSee || player == null) return false;
            SightWhy = "inside";
            if (HideProp.Occupied != null && HideProp.Occupied.ConcealsFully) return false;   // shut inside steel or a machine: there is nothing to see
            Vector3 feet = player.SimulatedPosition;
            bool crouch = player.IsCrouching;
            Vector3 eye = body && body.headBone ? body.headBone.position + body.headBone.forward * 0.12f : body && body.head ? body.head.position : transform.position + Vector3.up * 3f;
            if (body && !body.CurrentRoute.HasValue && (eye - transform.position).sqrMagnitude > 25f) eye = transform.position + Vector3.up * 1.6f;   // just moved: the bones catch up next frame
            Vector3 chest = feet + Vector3.up * (crouch ? 0.7f : 1.2f);
            Vector3 flat = chest - eye; flat.y = 0f;
            distance = flat.magnitude;
            float range = sightRange * (crouch ? 0.6f : 1f);
            if (Current == State.Dormant) range = Mathf.Min(range, nearSense);   // half asleep: only what is right on it
            SightWhy = "range";
            if (distance > range) return false;
            var cover = HidingSpot.CoverAt(feet, crouch);
            sheltered = cover.sheltered;
            SightWhy = "shelter";
            if (sheltered) { range = Mathf.Min(range, crouch ? shelterSightCrouched : shelterSight); if (crouch && cover.roofHeight < HidingSpot.LowRoof) range = Mathf.Min(range, 1f); if (distance > range) return false; }   // (crouched under a low roof: even its head low on all fours must be right at the mouth)
            SightWhy = "cone";
            // the cone is the head's, not the body's (it looks where its head points), and wider up close
            Vector3 lookF = body && body.headBone ? body.headBone.forward : transform.forward;
            Vector3 lookFlat = Vector3.ProjectOnPlane(lookF, Vector3.up);
            if (lookFlat.sqrMagnitude < 0.04f) lookFlat = transform.forward;   // looking straight down or up: the body's heading
            float half = distance < closeSight ? Mathf.Lerp(closeHalfAngle, sightHalfAngle, Mathf.InverseLerp(closeSight * 0.5f, closeSight, distance)) : sightHalfAngle;
            // on a wall or a ceiling the head looks down and about: its cone is the head's, in 3D
            float ang = body && !body.OnFloor ? Vector3.Angle(lookF, chest - eye) : Vector3.Angle(lookFlat, flat);
            if ((distance > nearSense || sheltered) && ang > half) return false;
            SightWhy = "blocked";
            int seen = 0;
            if (Clear(eye, feet + Vector3.up * (crouch ? 1.0f : 1.6f))) seen++;
            if (Clear(eye, chest)) seen++;
            if (Clear(eye, feet + Vector3.up * (crouch ? 0.35f : 0.6f))) seen++;
            Exposure = seen / 3f;
            if (seen > 0) SightWhy = "seen";
            return seen > 0;
        }

        bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; float len = d.magnitude;
            if (len < 0.3f) return true;
            if (HangingStrips.Blocks(from, to)) { SightBlocker = "sheet"; return false; }            // still sheets hide; swaying ones show gaps
            if (!Physics.Raycast(from, d / len, out var hit, len, ~0, QueryTriggerInteraction.Ignore)) return true;
            if (hit.collider.transform.IsChildOf(player.transform)) return true;   // the first thing in the way is the player
            SightBlocker = hit.collider.name; return false;
        }

        void See(float dt)
        {
            // rays at sightRate, not every frame; awareness still builds with the time that passed
            sightAcc += dt;
            if (sightAcc < 1f / Mathf.Max(1f, sightRate) && !SeesPlayer) { Awareness = Mathf.Max(0f, Awareness - 0.35f * dt); return; }
            dt = sightAcc; sightAcc = 0f;
            SeesPlayer = InSight(out float dist, out bool dark);
            if (!SeesPlayer) { Awareness = Mathf.Max(0f, Awareness - 0.35f * dt); return; }
            Vector3 feet = player.SimulatedPosition, here = transform.position;
            LastSeenTime = Time.time; LastSeenPosition = feet; lastSeenVel = player.Velocity; lastSeenVel.y = 0f;
            seenIn = HidingSpot.At(feet);
            if (Current == State.Dormant) { listenDir = feet - here; listenDir.y = 0f; Estimate = graph.StandNear(feet); glimpsed = true; Wake(true); glimpsed = true; return; }
            if (Waking) return;
            // It already reached into this place and could not get you: it knows you are there and that it cannot
            // reach. It watches (no new scream, no new chase) until its search runs out, then it leaves.
            if (unreachable != null && seenIn == unreachable) { Awareness = Mathf.Min(Awareness + dt, 0.9f); return; }
            float need = dist < nearSense ? 0.35f : Mathf.Lerp(0.2f, spotTime * 2.2f, Mathf.Clamp01(dist / sightRange));
            if (Current == State.Pursue || Current == State.Search || Current == State.Investigate || Current == State.Lost) need *= 0.5f;
            if (player.IsRunning) need *= 0.7f;
            if (dark) need *= shelterSpotScale;
            Awareness = Mathf.Min(1.5f, Awareness + dt / need * Exposure);
            Vector3 dir = feet - here; dir.y = 0f;

            // hanging over a doorway, waiting: it watches you come; close enough, it drops on you
            if (Current == State.Ambush && body && (body.Perched || body.HoldsAnchor))
            {
                Awareness = Mathf.Min(1.5f, Awareness + dt / need * Exposure * 0.6f);
                body.LockOn(feet + Vector3.up * 1.4f, 0.5f);
                float across = Vector3.Distance(Flat(body.ContactPosition), Flat(feet));
                if (body.Perched && Awareness >= 0.45f && across < dropReach) DropAttack();
                else if (Awareness >= 1f)
                {
                    Sightings++; Estimate = graph.StandNear(feet);
                    afterDrop = AfterDrop.Pursue;
                    body.DropTo(transform.position, false);
                    Enter(State.Pursue);
                    Spotted?.Invoke();
                }
                return;
            }

            if (Awareness >= 1f)
            {
                // it runs for where you will be, not where you were (more lead the further off it is)
                float lead = Mathf.Clamp(dist / Mathf.Max(6f, Speed), 0f, 0.6f);
                Estimate = graph.StandNear(feet + lastSeenVel * lead);
                if (body) body.LockOn(feet + Vector3.up * 1.4f, 0.35f);
                memory.Note(LeadKind.Sight, Estimate, graph.NearestCell(Estimate), 1f);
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
            float glimpseAt = dist < closeSight ? 0.12f : 0.3f;   // close in front of it, the least movement makes it stop
            if (Awareness > glimpseAt && !Reaching && !Opening && (Current == State.Patrol || Current == State.Return || Current == State.Rest || Current == State.Search || Current == State.Investigate || Current == State.Stalk || Current == State.Lost))
            {
                listenDir = dir;
                Estimate = graph.StandNear(feet);
                memory.Note(LeadKind.Sight, Estimate, graph.NearestCell(Estimate), 0.6f);
                Enter(State.Listen);
                glimpsed = true;
                waitUntil = Time.time + 1.6f;
            }
            else if (Current == State.Listen) { listenDir = dir; Estimate = graph.StandNear(feet); glimpsed = true; waitUntil = Mathf.Max(waitUntil, Time.time + 0.5f); }
        }

        // ------------------------------------------------------------------ states
        void Enter(State s)
        {
            if (Current == State.Search || s != State.Search)
            {
                Reaching = false; reachSpot = null; Peeking = false; Inspecting = false; checkObj = null;
                if (Opening && checkProp) checkProp.StalkerLetGo();
                Opening = false; checkProp = null;
                if (body) { body.EndReach(); body.EndPose(); }
            }
            if (Current == State.Rest && s != State.Rest) restEndedAt = Time.time;
            if (Current == State.Dormant && s != State.Dormant && body) body.SetDormant(false);
            if (s != State.Listen) glimpsed = false;
            if (s != State.Search) { forcedSpot = null; }
            Current = s; stateTime = Time.time; waitUntil = 0f;
            History.Add(s); if (History.Count > 64) History.RemoveAt(0);
            switch (s)
            {
                case State.Patrol: case State.Return: case State.Rest: RollPosture(patrolCrawlChance * (1f + memoryPull)); break;
                case State.Stalk: RollPosture(stalkCrawlChance, stalkBridgeChance); break;
                case State.Investigate: case State.Search: RollPosture(searchCrawlChance); break;
            }
            if (s != State.Ambush) { ambushTried = false; ambushUntil = 0f; }
            switch (s)
            {
                case State.Ambush: targetSpeed = investigateSpeed; ambushTried = false; ambushUntil = 0f; ambushNoises = 0; break;
                case State.Patrol: targetSpeed = patrolSpeed; PickPatrolTarget(); break;
                case State.Listen: targetSpeed = 0f; path.Clear(); if (body) body.Listen(listenDir); break;
                case State.Investigate: targetSpeed = investigateSpeed; break;
                case State.Search:
                {
                    targetSpeed = searchSpeed; widened = false;
                    // How long this search may last: varied, longer with more to go on and as the hunt grows. Only a
                    // new sound (or a new place, or a long while since) earns a new budget; seeing a player it cannot
                    // reach again, or losing the trail again in the same place, gives at most one short extension.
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
                    NextSearchPoint(); break;
                }
                case State.Pursue: targetSpeed = pursueSpeed; forcedSpot = null; break;
                case State.Return: targetSpeed = patrolSpeed; Repath(NearestAllowedCentre()); break;
                case State.Rest: targetSpeed = patrolSpeed; Repath(graph.Centre(PickRestCell())); waitUntil = float.MaxValue; break;
                case State.Dormant: targetSpeed = 0f; path.Clear(); if (body) body.SetDormant(true); break;
                case State.Stalk: targetSpeed = stalkSpeed; break;
                case State.Lost:
                    targetSpeed = 0f; path.Clear(); Losses++;
                    waitUntil = Time.time + 1.6f + R() * 1.1f;
                    if (body) { if (Speed > 7f) body.Skid(); body.Listen(lastSeenVel.sqrMagnitude > 1f ? lastSeenVel : transform.forward); }
                    break;
            }
        }

        public void ResetTo(Vector3 pos)
        {
            transform.position = pos; path.Clear(); Evidence = 0f; caughtThisLife = false; Reaching = false; Peeking = false;
            Awareness = 0f; SeesPlayer = false; roarUntil = -99f; avoidCell = -1; avoidUntil = -999f; wakeUntil = -99f;
            seenIn = forcedSpot = unreachable = null; forcedProp = null; SearchUntil = -999f; searchStartedAt = -999f; rangAt = -999f; extended = false;
            doubleBackAt = -1f; travelTime = -99f; foundSomeone = false; memory.Clear();
            afterDrop = AfterDrop.None; bridgeUntil = -1f; wallTryUntil = 0f; if (body) body.ClearRoute();
            Enter(State.Patrol);
            // set down somewhere new it first stands and takes in where it is, before it walks on
            if (Current == State.Patrol) { path.Clear(); waitUntil = Time.time + 1.1f + R() * 0.6f; if (body) body.Listen(transform.forward); }
        }

        /// <summary>
        /// Folded up where it stands, half asleep, until a sound loud enough reaches it, someone comes right up to it,
        /// or `maxSeconds` pass (then it unfolds by itself). The stage puts it to sleep at the first arrival.
        /// </summary>
        public void BeginDormant(float maxSeconds)
        {
            path.Clear(); Speed = 0f;
            dormantUntil = Time.time + Mathf.Max(1f, maxSeconds);
            Enter(State.Dormant);
        }

        void Wake(bool startled)
        {
            if (Current != State.Dormant) return;
            wakeUntil = Time.time + (startled ? 1.6f : 2.6f);
            if (body) body.Wake(startled);
            Woke?.Invoke();
            Enter(startled ? State.Listen : State.Patrol);
            if (startled) waitUntil = wakeUntil + 1.2f;
        }

        /// <summary>
        /// After a catch (called by the stage, once it has put the stalker far away): for this long it patrols and
        /// listens but does not go looking. It still sees: if it sees you, it comes. A sound right beside it, or a
        /// pile of sounds, ends the calm at once, so it is never a safe period to exploit.
        /// </summary>
        public void BeginCalm(float seconds) { CalmUntil = Time.time + Mathf.Max(0f, seconds); Evidence = 0f; memory.Clear(); }

        /// <summary>
        /// Gives up on a search: nothing more to go on. It walks off, and its patrol keeps away from that place for a
        /// while, unless it hears something there again. Sometimes it will come back, quietly, later.
        /// </summary>
        void GiveUp()
        {
            SearchesAbandoned++;
            unreachable = null; forcedSpot = null; forcedProp = null;
            avoidCell = graph.NearestCell(searchCentre);
            avoidUntil = Time.time + avoidAfterSearch;
            Evidence *= 0.3f;
            memory.CheckedNear(searchCentre, graph.cell);
            if (!Calm && R() < doubleBackChance) { doubleBackAt = Time.time + Mathf.Lerp(doubleBackDelay.x, doubleBackDelay.y, R()); doubleBackTo = searchCentre; }
            Enter(State.Return);
        }

        /// <summary>
        /// Lost you: stops dead, listens, then follows the way you were going along the maze (one or two cells), not
        /// always down the right branch. Leaves a trail clue in its memory.
        /// </summary>
        void FollowTrail()
        {
            Vector3 dir = lastSeenVel.sqrMagnitude > 1f && Time.time - LastSeenTime < 6f ? lastSeenVel
                        : Time.time - travelTime < 6f ? travelDir : Vector3.zero;
            Vector3 from = Time.time - LastSeenTime < Time.time - LastHeardTime ? LastSeenPosition : Estimate;
            if (dir.sqrMagnitude < 0.01f) { Estimate = graph.StandNear(from); Enter(State.Search); return; }
            dir.y = 0f; dir.Normalize();
            int c = graph.NearestCell(from), prev = -1;
            int steps = 1 + (R() < 0.5f ? 1 : 0);
            bool wrong = false;
            for (int k = 0; k < steps; k++)
            {
                var nb = graph.Neighbours(c);
                int best = -1; float bd = -2f;
                foreach (int n in nb)
                {
                    if (n == prev) continue;
                    Vector3 v = graph.Centre(n) - graph.Centre(c); v.y = 0f;
                    float dd = Vector3.Dot(v.normalized, dir);
                    if (dd > bd) { bd = dd; best = n; }
                }
                if (best < 0) break;
                if (nb.Count > 2 && R() < wrongTurnChance)   // a fork: sometimes it takes the other way
                {
                    var others = new List<int>(); foreach (int n in nb) if (n != best && n != prev) others.Add(n);
                    if (others.Count > 0) { best = others[rng.Next(others.Count)]; wrong = true; }
                }
                prev = c; c = best;
            }
            if (wrong) WrongTurns++;
            Prediction = graph.StandNear(graph.Centre(c) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 4f);
            memory.Note(LeadKind.Trail, Prediction, c, 0.7f, null, dir);
            // sometimes, instead of running after you, it goes ahead to a doorway on your way and waits above it
            if (!Calm && body && body.allowSurfaces && R() < ambushChance && FindLintelDoor(Prediction, 40f, out Vector3 door, out Vector3 ddir))
            {
                Estimate = Prediction;
                BeginAmbush(door, ddir, Prediction);
                return;
            }
            Estimate = Prediction;
            Enter(State.Investigate);
            targetSpeed = investigateSpeed * 1.5f;   // it hurries after you
            Repath(Estimate);
        }

        int PickRestCell()
        {
            int here = graph.NearestCell(transform.position);
            if (player == null) return lairCell >= 0 ? lairCell : here;
            var fromPlayer = Steps(graph.NearestCell(player.SimulatedPosition), ref stepsPlayer);
            bool Ok(int c) => c >= 0 && Allowed(c) && fromPlayer[c] != int.MaxValue && fromPlayer[c] >= restMinSteps;
            if (Ok(lairCell)) return lairCell;
            var fromHere = Steps(here, ref stepsHere);
            int nearest = int.MaxValue, best = -1, bestSteps = -1;
            for (int c = 0; c < graph.Count; c++) if (Ok(c) && fromHere[c] < nearest) nearest = fromHere[c];
            if (nearest != int.MaxValue)
            {
                int seen = 0, pick = -1;
                for (int c = 0; c < graph.Count; c++)
                    if (Ok(c) && fromHere[c] <= nearest + 2 && rng.Next(++seen) == 0) pick = c;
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
            // It comes back to a place it gave up on, creeping, when you think it has gone.
            if (doubleBackAt > 0f && Time.time > doubleBackAt && !Calm)
            {
                doubleBackAt = -1f; DoubleBacks++;
                StalkToward(doubleBackTo); return;
            }
            // Late in the hunt, now and then, it creeps toward an older clue it never looked into.
            if (!Calm && memoryPull > 0f && R() < memoryPull * 0.5f)
            {
                var cold = memory.Cold(12f, 0.2f);
                if (cold != null) { cold.checkedOut = true; StalkToward(cold.at); return; }
            }
            bool restReady = Time.time - restEndedAt >= restCooldown;
            if (restChance > 0f && lairCell >= 0 && restReady && R() < restChance) { Enter(State.Rest); return; }
            // now and then it picks a doorway and lurks over it
            if (!Calm && body && body.allowSurfaces && R() < lurkChance * (1f + memoryPull))
            {
                Vector3 near = Time.time - lastDisturbanceTime < 120f ? lastDisturbance : transform.position + transform.forward * graph.cell * 2f;
                if (FindLintelDoor(near, 50f, out Vector3 door, out Vector3 ddir)) { BeginAmbush(door, ddir, near); return; }
            }
            int here = graph.NearestCell(transform.position);
            var d = Steps(here, ref stepsHere);
            bool avoiding = avoidCell >= 0 && Time.time < avoidUntil;
            var fromAvoid = avoiding ? Steps(avoidCell, ref stepsAvoid) : null;
            bool pulled = memoryPull > 0f && Time.time - lastDisturbanceTime < 120f && R() < memoryPull;
            int pullCell = pulled ? graph.NearestCell(lastDisturbance) : -1;
            var fromPull = pulled ? Steps(pullCell, ref stepsPull) : null;
            int best = -1; float bestScore = float.MinValue;
            for (int k = 0, valid = 0; k < 40 && valid < 6; k++)
            {
                int c = rng.Next(graph.Count);
                if (!Allowed(c) || d[c] == int.MaxValue) continue;
                if (avoiding && fromAvoid[c] <= 2) continue;
                valid++;
                float score = pulled ? -fromPull[c] : d[c];
                if (score > bestScore) { bestScore = score; best = c; }
            }
            if (best < 0 && avoiding)
                for (int c = 0; c < graph.Count; c++)
                    if (Allowed(c) && d[c] != int.MaxValue && fromAvoid[c] != int.MaxValue && fromAvoid[c] > bestScore) { bestScore = fromAvoid[c]; best = c; }
            if (best < 0) best = graph.NearestCell(NearestAllowedCentre());
            Repath(graph.Centre(best));
        }

        /// <summary>Creeps to a cell beside a place (not into it), slow and soft-footed, then stops to listen.</summary>
        void StalkToward(Vector3 at)
        {
            int target = graph.NearestCell(at), here = graph.NearestCell(transform.position);
            var nb = graph.Neighbours(target);
            int approach = target;
            if (nb.Count > 0)
            {
                // come at it from the side it is not expecting: a neighbour of the place, not the way it came
                var from = Steps(here, ref stepsHere);
                int pick = -1; float bestS = float.MinValue;
                foreach (int n in nb) { if (from[n] == int.MaxValue) continue; float s = R() * 3f - Mathf.Abs(from[n] - from[target]); if (s > bestS) { bestS = s; pick = n; } }
                if (pick >= 0) approach = pick;
            }
            Estimate = graph.StandNear(at);
            Enter(State.Stalk);
            Repath(graph.Centre(approach));
            path.Add(graph.StandNear(Vector3.Lerp(graph.Centre(approach), at, 0.55f)));
        }

        /// <summary>
        /// Where to look, in order: a place it watched you get into; an object that just fell; the place it thinks the
        /// sound came from; the way you were going; hiding places and machines near it (how many depends on how much
        /// it has to go on); now and then an older clue elsewhere (a false lead); then the cells around.
        /// </summary>
        void BuildSearch()
        {
            searchPoints.Clear();
            Vector3 centre = Estimate;
            int c = graph.NearestCell(centre);
            if (forcedProp != null) searchPoints.Add(new Point { at = forcedProp.InspectPoint, prop = forcedProp });
            if (forcedSpot != null && forcedSpot.mouth != null) searchPoints.Add(new Point { at = forcedSpot.mouth.position, spot = forcedSpot });

            // a thrown thing that came down near here, lately: crouch over it
            foreach (var l in memory.leads)
                if (l.kind == LeadKind.Object && !l.checkedOut && l.Age < 40f && l.source is Throwable t && t != null && graph.WalkDistance(t.transform.position, centre) < 16f)
                { searchPoints.Add(new Point { at = graph.StandNear(t.transform.position), obj = t }); l.checkedOut = true; break; }

            searchPoints.Add(new Point { at = centre });
            // the way the player was going, from their footsteps
            if (Time.time - travelTime < 6f && R() < 0.75f)
            {
                Vector3 ahead = graph.StandNear(centre + travelDir * graph.cell * 0.8f);
                if (graph.WalkDistance(ahead, centre) < graph.cell * 1.6f) searchPoints.Add(new Point { at = ahead, trail = true });
            }

            spotScratch.Clear();
            foreach (var s in HidingSpot.Spots)
            {
                if (s == null || s.mouth == null) continue;
                float d = graph.WalkDistance(s.mouth.position, centre);
                if (d < 15f) spotScratch.Add((d * HabitScale(s), s, null));
            }
            foreach (var p in HideProp.All)
            {
                if (p == null || p == forcedProp) continue;
                float d = graph.WalkDistance(p.InspectPoint, centre);
                if (d < 15f) spotScratch.Add((d * 0.9f * HabitScale(p), null, p));   // machines and cabinets draw it a little more
            }
            spotScratch.Sort((x, y) => x.d.CompareTo(y.d));
            int spotsToCheck = Evidence >= 0.8f ? 2 : Evidence >= 0.35f ? 1 : (R() < 0.5f ? 1 : 0);
            // a place it has found you in before, nearby: it looks there too
            foreach (var e in spotScratch) if (Habit(e.s != null ? (Object)e.s : e.p) >= 2 && e.d < 12f) { spotsToCheck = Mathf.Max(spotsToCheck, 1); break; }
            if (spotScratch.Count > 0 && spotScratch[0].d < 4f) spotsToCheck = Mathf.Max(spotsToCheck, 1);
            if (rangAt >= LastHeardTime && Time.time - rangAt < 30f)
            {
                float reach = Mathf.Max(7f, rangErr + 1.5f); int inRange = 0;
                foreach (var e in spotScratch) if (e.d < reach) inRange++;
                spotsToCheck = Mathf.Max(spotsToCheck, Mathf.Min(inRange, 3));
            }
            for (int i = 0; i < spotScratch.Count && i < spotsToCheck; i++)
            {
                var e = spotScratch[i];
                if (e.s != null && e.s == forcedSpot) continue;
                searchPoints.Add(e.s != null ? new Point { at = e.s.mouth.position, spot = e.s } : new Point { at = e.p.InspectPoint, prop = e.p });
            }
            // a false lead now and then: an older clue somewhere else, while it is not sure of this one
            if (Evidence < 0.8f && R() < falseLeadChance)
            {
                Lead other = null;
                foreach (var l in memory.leads) if (!l.checkedOut && (l.at - centre).sqrMagnitude > 400f && graph.WalkDistance(l.at, centre) < 40f && (other == null || l.time > other.time)) other = l;
                if (other != null) { searchPoints.Insert(Mathf.Min(searchPoints.Count, 2), new Point { at = graph.StandNear(other.at) }); other.checkedOut = true; FalseLeads++; }
            }
            foreach (int n in graph.Around(c, 1))
                if (n != c && searchPoints.Count < 7 && R() < 0.7f)
                    searchPoints.Add(new Point { at = graph.StandNear(graph.Centre(n) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 6f) });
        }

        float HabitScale(Object o) => 1f - habitWeight * Mathf.Min(Habit(o), 2) * 0.5f;

        void WidenSearch()
        {
            widened = true;
            int c = graph.NearestCell(searchCentre);
            var d = Steps(c, ref stepsHere);
            for (int n = 0; n < d.Length; n++)
                if (d[n] == 2 && searchPoints.Count < 4 && R() < 0.6f)
                    searchPoints.Add(new Point { at = graph.StandNear(graph.Centre(n) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 6f) });
        }

        int[] stepsHere, stepsAvoid, stepsPull, stepsPlayer;
        int[] Steps(int from, ref int[] into)
        {
            var src = graph.StepsFrom(from);
            if (into == null || into.Length != src.Length) into = new int[src.Length];
            System.Array.Copy(src, into, src.Length);
            return into;
        }

        void NextSearchPoint()
        {
            bool early = Time.time - searchStartedAt < minSearch;
            if (searchPoints.Count == 0 && !widened && (Evidence > 0.2f || early) && Time.time < SearchUntil - 6f) WidenSearch();
            if (searchPoints.Count == 0 && early && Time.time < SearchUntil)
            { reachSpot = null; checkProp = null; checkObj = null; Peeking = false; waitUntil = Time.time + 1.5f + R() * 1.5f; if (body) body.Listen(Quaternion.Euler(0f, R() * 360f, 0f) * Vector3.forward); return; }
            if (searchPoints.Count == 0 || Time.time > SearchUntil) { GiveUp(); return; }
            var p = searchPoints[0];
            searchPoints.RemoveAt(0);
            reachSpot = p.spot; checkProp = p.prop; checkObj = p.obj;
            Peeking = false; Inspecting = false;
            RollPosture(searchCrawlChance);
            Repath(p.at);
            waitUntil = 0f;
        }

        /// <summary>Reach into this spot? Only with enough to go on, or when the sound came from right at its mouth.</summary>
        bool ReachJustified(HidingSpot s) =>
            (s == seenIn && Time.time - LastSeenTime < 10f) ||
            Evidence >= reachEvidence || (s.mouth != null && Time.time - LastHeardTime < 20f && graph.WalkDistance(s.mouth.position, Estimate) < 3f);

        /// <summary>Tear this open? It watched you get in, or it has a lot to go on, or it heard this one lately.</summary>
        bool OpenJustified(HideProp p)
        {
            if (p == forcedProp) return true;
            if (Evidence >= openEvidence) return true;
            foreach (var l in memory.leads) if (l.source == p && l.Age < 20f && memory.Confidence(l) > 0.25f) return true;
            return false;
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
                case State.Dormant:
                    if (Time.time > dormantUntil) Wake(false);
                    break;
                case State.Patrol:
                    if (Waking) break;
                    if (arrived) { if (waitUntil == 0f) { waitUntil = Time.time + (2f + R() * 4f) * pauseScale; if (body) body.Listen(transform.forward); } else if (Time.time > waitUntil) { waitUntil = 0f; PickPatrolTarget(); } }
                    break;
                case State.Stalk:
                    // it stops now and then on the way, as if it heard something; at the end it waits and listens
                    if (!arrived && waitUntil == 0f && R() < dt * 0.25f) { waitUntil = Time.time + 1.2f + R() * 1.6f; if (body) body.Peek(transform.forward, waitUntil - Time.time); }
                    else if (waitUntil > 0f && !arrived && Time.time > waitUntil) waitUntil = 0f;
                    if (arrived) { listenDir = Estimate - transform.position; listenDir.y = 0f; Enter(State.Listen); waitUntil = Time.time + 3f + R() * 2.5f; }
                    break;
                case State.Rest:
                    if (arrived && waitUntil == float.MaxValue) waitUntil = Time.time + Mathf.Lerp(restTime.x, restTime.y, R());
                    else if (arrived && Time.time > waitUntil) { waitUntil = 0f; Enter(State.Patrol); }
                    break;
                case State.Listen:
                    if (Time.time > waitUntil && !Waking)
                    {
                        if (Calm && !glimpsed) Enter(State.Patrol);
                        else if (Time.time - LastHeardTime > 30f && Time.time - LastSeenTime > 30f && !glimpsed) Enter(State.Search);   // a stalk that found nothing: a short look round
                        else { Enter(State.Investigate); Repath(Estimate); }
                    }
                    break;
                case State.Investigate:
                    if (arrived) Enter(State.Search);
                    break;
                case State.Lost:
                    if (Time.time > waitUntil) FollowTrail();
                    break;
                case State.Ambush:
                    UpdateAmbush(arrived);
                    break;
                case State.Search:
                    UpdateSearch(arrived);
                    break;
                case State.Pursue:
                    if (arrived && seenIn != null && seenIn != unreachable && Time.time - LastSeenTime < 2.5f && !Roaring)
                    { forcedSpot = seenIn; Awareness = Mathf.Min(Awareness, 0.5f); Enter(State.Search); break; }
                    if (arrived && forcedProp != null && !Roaring) { Awareness = Mathf.Min(Awareness, 0.5f); Estimate = forcedProp.InspectPoint; Enter(State.Search); break; }
                    if (arrived && !SeesPlayer && Time.time - Mathf.Max(LastHeardTime, LastSeenTime) > loseAfter) { Evidence *= 0.3f; Awareness = Mathf.Min(Awareness, 0.5f); Enter(State.Lost); }
                    break;
                case State.Return:
                    if (arrived) Enter(State.Patrol);
                    break;
            }

            // Touch: whatever it is doing, it can bump into you (not while you are shut inside something).
            // Inside a cabinet it has torn open, it is at the mouth: it has you.
            var occ = HideProp.Occupied;
            if (player != null && occ != null && !occ.ConcealsFully && (body == null || body.OnFloor) && Vector3.Distance(Flat(transform.position), Flat(occ.InspectPoint)) < 1.3f) Touch();
            else if (player != null && occ == null)
            {
                Vector3 p = player.SimulatedPosition, me = body ? body.ContactPosition : transform.position;   // where its body really is (not on a wall above you)
                float dy = p.y - me.y;
                if (new Vector2(p.x - me.x, p.z - me.z).magnitude < touchRadius && dy > -1f && dy < touchHeight) Touch();
            }

            var m = ComputeMode();
            if (m != CurrentMode) { CurrentMode = m; ModeChanged?.Invoke(m); }
        }

        void UpdateAmbush(bool arrived)
        {
            if (body == null) { Estimate = ambushWatch; Enter(State.Search); return; }
            if (!ambushTried)
            {
                if (!arrived) return;
                ambushTried = true;
                bool ok = body.Quadness > 0.9f && (body.TryPerchLintel(ambushDoor, ambushDir, ambushWatch) || body.TryWallPerch(ambushWatch));
                if (!ok)
                {
                    if (body.Quadness <= 0.9f) { ambushTried = false; return; }   // still getting down on all fours
                    Estimate = graph.StandNear(ambushWatch); Enter(State.Search);
                }
                return;
            }
            if (body.Perched && ambushUntil == 0f) ambushUntil = Time.time + Mathf.Lerp(ambushTime.x, ambushTime.y, R());
            if (body.Perched && ambushUntil > 0f && Time.time > ambushUntil)
            {
                // nobody came: it comes down and has a look round
                afterDrop = AfterDrop.Search; Estimate = graph.StandNear(ambushWatch);
                body.DropTo(transform.position, false);
            }
            else if (!body.HoldsAnchor && body.CurrentRoute == null && afterDrop == AfterDrop.None && ambushUntil > 0f) Enter(State.Search);
        }

        void UpdateSearch(bool arrived)
        {
            if (!Reaching && !Peeking && !Opening && !Inspecting && !foundSomeone && Time.time > SearchUntil) { GiveUp(); return; }
            if (!arrived) return;
            if (foundSomeone) { if (Time.time > openUntil) Touch(); return; }

            // ---- a cabinet or a machine
            if (checkProp != null)
            {
                if (!Peeking && !Opening)
                {
                    if (checkProp == forcedProp) { BeginOpen(); return; }   // it watched you get in: no listening
                    Peeking = true; PropsInspected++; peekUntil = Time.time + 2.0f + R() * 1.8f;
                    if (body) body.InspectAt(checkProp.InspectFocus, peekUntil - Time.time);
                    checkProp.StalkerListening(true);
                    return;
                }
                if (Peeking)
                {
                    if (Time.time < peekUntil) return;
                    Peeking = false; checkProp.StalkerListening(false);
                    if (OpenJustified(checkProp)) BeginOpen();
                    else { memory.CheckedNear(checkProp.InspectPoint, 2f); checkProp = null; if (body) body.EndPose(); NextSearchPoint(); }
                    return;
                }
                if (Opening)
                {
                    if (Time.time < openUntil) return;
                    Opening = false;
                    bool someone = checkProp.Occupant;
                    if (someone)
                    {
                        foundSomeone = true; openUntil = Time.time + 0.55f;
                        if (body) body.Found((checkProp.InspectFocus - transform.position));
                        FoundHidden?.Invoke();
                        return;
                    }
                    if (body) { body.EndReach(); body.EndPose(); }
                    memory.CheckedNear(checkProp.InspectPoint, 2f);
                    if (checkProp == forcedProp) forcedProp = null;
                    checkProp = null; NextSearchPoint();
                    return;
                }
                return;
            }

            // ---- an object on the floor: crouch over it, look, sniff
            if (checkObj != null)
            {
                if (!Inspecting) { Inspecting = true; ObjectsInspected++; peekUntil = Time.time + 2.4f + R() * 1.2f; if (body) body.InspectGround(checkObj.transform.position, peekUntil - Time.time); return; }
                if (Time.time < peekUntil) return;
                Inspecting = false; memory.CheckedNear(checkObj.transform.position, 3f); checkObj = null; if (body) body.EndPose(); NextSearchPoint();
                return;
            }

            // ---- a hiding place in the stone
            if (reachSpot != null && !Peeking && !Reaching && reachSpot == forcedSpot)
            {
                forcedSpot = null;
                Reaching = true; SpotsReached++; reachUntil = Time.time + 2.6f;
                if (body) body.Reach(reachSpot.Direction);
                HangingStrips.PushAt(reachSpot.mouth.position, 1f);
            }
            else if (reachSpot != null && !Peeking && !Reaching)
            {
                Peeking = true; SpotsPeeked++; peekUntil = Time.time + 1.4f + R() * 1.0f;
                bool low = reachSpot.inside.size.y < 1.6f;   // a crawl space: it gets down and looks under
                if (body) { if (low) body.InspectGround(reachSpot.deep.position, peekUntil - Time.time); else body.InspectAt(reachSpot.deep.position + Vector3.up * 1.2f, peekUntil - Time.time); }
            }
            else if (Peeking)
            {
                if (Time.time < peekUntil) return;
                Peeking = false;
                if (body) body.EndPose();
                if (ReachJustified(reachSpot))
                {
                    Reaching = true; SpotsReached++; reachUntil = Time.time + 2.6f;
                    if (body) body.Reach(reachSpot.Direction);
                    HangingStrips.PushAt(reachSpot.mouth.position, 1f);
                }
                else { memory.CheckedNear(reachSpot.mouth.position, 2f); reachSpot = null; NextSearchPoint(); }
            }
            else if (Reaching)
            {
                if (player != null && reachSpot != null && reachSpot.InReach(player.SimulatedPosition)) Touch();
                if (Time.time > reachUntil)
                {
                    if (reachSpot != null && seenIn == reachSpot) unreachable = reachSpot;
                    if (reachSpot != null) memory.CheckedNear(reachSpot.mouth.position, 2f);
                    Reaching = false; reachSpot = null; if (body) body.EndReach(); NextSearchPoint();
                }
            }
            else if (waitUntil == 0f)
            {
                // a plain place: it stands and listens, or leans out round the nearest corner
                memory.CheckedNear(transform.position, 4f);
                waitUntil = Time.time + 1.2f + R() * 1.6f;
                if (body)
                {
                    if (R() < 0.45f) body.Peek(OpenestDirection(), waitUntil - Time.time);
                    else body.Listen(transform.forward);
                }
            }
            else if (Time.time > waitUntil) { if (body) body.EndPose(); NextSearchPoint(); }
        }

        void BeginOpen()
        {
            Opening = true; PropsOpened++;
            openUntil = Time.time + checkProp.StalkerOpen(this);
            if (body) body.ReachTo(checkProp.HandlePoint);
        }

        /// <summary>The way out of this cell that is most open (for leaning out round a corner).</summary>
        Vector3 OpenestDirection()
        {
            int c = graph.NearestCell(transform.position);
            var nb = graph.Neighbours(c);
            if (nb.Count == 0) return transform.forward;
            Vector3 v = graph.Gate(c, nb[rng.Next(nb.Count)]) - transform.position; v.y = 0f;
            return v.sqrMagnitude > 0.01f ? v : transform.forward;
        }

        Mode ComputeMode()
        {
            switch (Current)
            {
                case State.Dormant: return Mode.Dormant;
                case State.Patrol: return Mode.Wandering;
                case State.Stalk: return Mode.Stalking;
                case State.Listen: return Mode.Suspicious;
                case State.Investigate: return Mode.Investigating;
                case State.Search: return Peeking || Reaching || Opening || foundSomeone || (checkProp != null) ? Mode.CheckingHide : Mode.Searching;
                case State.Pursue: return Roaring ? Mode.Detecting : Mode.Chasing;
                case State.Lost: return Mode.Losing;
                case State.Return: return Mode.Returning;
                case State.Rest: return Mode.Resting;
                case State.Ambush: return Mode.Stalking;
            }
            return Mode.Wandering;
        }

        void Touch()
        {
            if (caughtThisLife) return;
            caughtThisLife = true;
            // it remembers where it found you
            if (HideProp.Occupied != null) Learn(HideProp.Occupied);
            else if (player != null) { var hs = HidingSpot.At(player.SimulatedPosition); if (hs != null) Learn(hs); }
            foundSomeone = false;
            Caught?.Invoke();
        }

        /// <summary>Walk the path; true once there is nothing left to walk.</summary>
        bool Walk(float dt)
        {
            bool chasing = Current == State.Pursue;
            float pace = chasing ? (SeesPlayer || Time.time - LastSeenTime < chaseGrace ? chaseSpeed : trailSpeed) : targetSpeed * huntPace;
            float want = path.Count > 0 ? pace : 0f;
            if (Current == State.Listen || Current == State.Dormant || Current == State.Lost || Reaching || Peeking || Opening || Inspecting || Roaring || Waking || foundSomeone) want = 0f;
            if (Current == State.Stalk && waitUntil > Time.time) want = 0f;
            if (body)
            {
                // the body is up on the stone or in the air: the anchor waits for it
                if (body.HoldsAnchor) want = 0f;
                want *= body.PaceScale;
                if (Current == State.Pursue && body.Bridgeness > 0.5f) want *= 0.92f;
                // perched but no longer waiting in ambush: it comes down
                if ((body.Perched || body.CurrentRoute == StalkerBody.RouteKind.Perch || body.CurrentRoute == StalkerBody.RouteKind.WallPerch) && Current != State.Ambush && afterDrop == AfterDrop.None)
                {
                    afterDrop = Current == State.Pursue ? AfterDrop.Pursue : AfterDrop.None;
                    body.DropTo(transform.position, false);
                }
                // its hands are needed (a cabinet, a recess, the floor): off the wall first
                if (body.CurrentRoute == StalkerBody.RouteKind.WallRun && (Peeking || Reaching || Opening || Inspecting || foundSomeone))
                    body.DropTo(transform.position, false);
            }
            Vector3 pos = transform.position;
            Vector3 face = (Reaching || Peeking) && reachSpot != null ? reachSpot.Direction
                         : (Peeking || Opening || foundSomeone) && checkProp != null ? checkProp.InspectFocus - pos
                         : Inspecting && checkObj != null ? checkObj.transform.position - pos
                         : (Current == State.Listen || Current == State.Lost || Roaring) && listenDir.sqrMagnitude > 0.01f ? listenDir : Vector3.zero;
            Vector3 d = Vector3.zero;
            if (path.Count > 0) { Vector3 to = path[0]; to.y = pos.y; d = to - pos; }
            // A sharp turn at speed: it has to brake, plant itself and turn (a skid). Corners are where you gain ground.
            if (Speed > cornerSpeed && d.sqrMagnitude > 0.01f)
            {
                float turn = Vector3.Angle(transform.forward, d);
                if (turn > brakeAngle)
                {
                    float cap = Mathf.Lerp(Speed, cornerSpeed, Mathf.InverseLerp(brakeAngle, 100f, turn));
                    want = Mathf.Min(want, cap);
                    if (body && Speed - cap > 5f) body.Skid();
                }
            }
            float accel = want > Speed ? (chasing ? chaseAccel : 3.5f) : (chasing ? 14f : 7f);
            Speed = Mathf.MoveTowards(Speed, want, accel * dt);
            if (path.Count > 0)
            {
                float step = Speed * dt;
                if (d.magnitude <= Mathf.Max(step, 0.15f)) { pos.x = path[0].x; pos.z = path[0].z; path.RemoveAt(0); }
                else pos += d.normalized * step;
                if (face == Vector3.zero) face = d;
            }
            pos.y = graph.origin.y;
            transform.position = pos;
            face.y = 0f;
            float rate = turnRate * (chasing ? 2f : Current == State.Stalk ? 0.7f : 1f);
            if (face.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), rate * dt);
            if (body)
            {
                var gait = chasing ? (Speed > 11f ? StalkerBody.Gait.Sprint : StalkerBody.Gait.Run)
                         : Current == State.Stalk ? StalkerBody.Gait.Stalk
                         : Current == State.Search || Current == State.Investigate || Current == State.Lost ? StalkerBody.Gait.Search
                         : StalkerBody.Gait.Walk;
                body.Locomote(Speed, gait, path.Count > 0 ? path[0] : pos);
                if (Current != State.Listen) lastPosture = DecidePosture();
                body.SetPosture(lastPosture);
                MaybeWallRun();
            }
            return path.Count == 0;
        }

        /// <summary>For tests and the debug readout.</summary>
        public int PathLength => path.Count;
        public IReadOnlyList<Vector3> PathPoints => path;
        public int SearchPointsLeft => searchPoints.Count;
        public void Debug_ForceState(State s, Vector3 estimate) { Estimate = estimate; Enter(s); if (s == State.Investigate || s == State.Pursue) Repath(estimate); }
    }
}
