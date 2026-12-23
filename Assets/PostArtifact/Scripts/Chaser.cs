using UnityEngine;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>From this distance along the route, the pursuer aims to be `gap` metres behind the player.</summary>
    [System.Serializable]
    public struct ChaseSection { public string name; public float fromS, gap; }

    /// <summary>
    /// The Threshold's Stalker on one fixed line. No senses and no searching: it knows how far along the line it is and
    /// how far along the player is, and matches the player's own pace so that each part of the route has its distance.
    /// A sprinter therefore gets the same scenes as a walker. Somebody who stops loses that distance in seconds.
    /// The body is the unmodified StalkerBody (the maze's procedural body) on a copy of the creature without its AI.
    /// </summary>
    public class Chaser : MonoBehaviour
    {
        public const string PrefabPath = "PostArtifact/PA_ChaseStalker";   // under a Resources folder: both scenes load it

        public StalkerBody body;
        public ChaserVoice voice;

        [Header("Pace (player: 10 m/s normal, 16.1 running)")]
        public float maxSpeed = 19f;
        public float minSpeed = 5f;
        [Tooltip("Metres per second of extra speed for each metre it is too far behind.")]
        public float eagerness = 1.4f;
        public float acceleration = 22f, braking = 32f;
        [Tooltip("Slower than this along the route counts as hesitating.")]
        public float slowPlayer = 5.5f;
        [Tooltip("Hesitating this long is forgiven; after it the distance runs out over closeIn seconds.")]
        public float grace = 0.9f, closeIn = 1.8f;
        [Tooltip("Speed it keeps through a right-angled corner.")]
        public float cornerSpeed = 15f;

        public float S { get; private set; }
        public float Speed { get; private set; }
        public bool Running { get; private set; }
        public bool Lunging => lungeT >= 0f;
        public bool WindowUsed { get; private set; }
        public float TargetGap { get; private set; }
        public int WallRuns => body ? body.WallRuns : 0;

        ChaseLine line; ChaseSection[] sections = new ChaseSection[0];
        float releaseAt, lastPlayerS, playerSpeed, slack; bool fresh;
        // the opening it comes through (route distances), and the arc of the lunge
        float windowS = -1f, windowOutS, windowOutMax, wallFrom = -1f, wallTo; Vector3 windowAt; bool windowOff, wallDone;
        float lungeT = -1f, lungeFromS, lungeToS; Vector3 lungeA, lungeB;
        const float LungeTime = 0.62f, Follow = 10f;
        readonly Vector3[] wallPath = new Vector3[1];

        public static Chaser Create(Transform parent, ChaseLine line, ChaseSection[] sections)
        {
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError("[chase] missing Resources/" + PrefabPath); return null; }
            var go = Instantiate(prefab, line.At(0f), Quaternion.identity, parent);
            go.name = "Chaser";
            var c = go.GetComponent<Chaser>();
            c.line = line; c.sections = sections ?? c.sections;
            go.SetActive(false);
            return c;
        }

        /// <summary>The opening it lunges through: from inS (beside it) to between outS and outMax (the next lane).</summary>
        public void SetWindow(float inS, Vector3 through, float outS, float outMax) { windowS = inS; windowAt = through; windowOutS = outS; windowOutMax = outMax; }
        public void SetWallRun(float from, float to) { wallFrom = from; wallTo = to; }

        /// <summary>Put it at a distance along the line; it sets off after `delay` seconds.</summary>
        public void Place(float s, float delay)
        {
            S = Mathf.Max(0f, s); Speed = 0f; Running = true; releaseAt = Time.time + delay; fresh = true; slack = 0f; playerSpeed = 0f;
            lungeT = -1f; wallDone = wallFrom < 0f || S > wallTo - 14f; windowOff = windowS < 0f || S > windowS; WindowUsed = false;
            TargetGap = GapAt(S);
            Vector3 p = line.At(S), ahead = Flat(line.At(S + 2f) - p);
            transform.SetPositionAndRotation(p, ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead) : transform.rotation);
            gameObject.SetActive(true);
        }

        /// <summary>Standing at its full height, facing along the line: how it is first seen.</summary>
        public void Stand() { body.SetPosture(StalkerBody.Posture.Upright); body.Locomote(0f, StalkerBody.Gait.Walk, line.At(S + 2f)); }
        public void Halt() { Running = false; Speed = 0f; body.Locomote(0f, StalkerBody.Gait.Run, line.At(S + 2f)); }

        public float GapAt(float s)
        {
            float g = 14f;
            foreach (var x in sections) if (s >= x.fromS) g = x.gap;
            return g;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Advance toward the player's place on the line, never past `limit`. `charge` &gt; 0: at that speed, whatever the gap.</summary>
        public void Tick(float playerS, Vector3 playerHead, float limit, float charge = 0f)
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);   // a stutter of the computer never brings it closer
            if (!Running || dt <= 0f) return;
            if (fresh) { lastPlayerS = playerS; fresh = false; }
            // The player moves in physics steps, not in frames: a smoothed trail behind them gives the same speed at any frame rate.
            if (Mathf.Abs(playerS - lastPlayerS) > 4f) lastPlayerS = playerS - playerSpeed / Follow;
            playerSpeed = Mathf.Clamp((playerS - lastPlayerS) * (1f - Mathf.Exp(-Follow * dt)) / dt, -6f, 20f);
            lastPlayerS = Mathf.Lerp(lastPlayerS, playerS, 1f - Mathf.Exp(-Follow * dt));
            if (Time.time < releaseAt) { body.Locomote(0f, StalkerBody.Gait.Run, line.At(S + 2f)); return; }

            slack = playerSpeed < slowPlayer ? slack + dt : Mathf.Max(0f, slack - 2f * dt);
            if (Vector3.Distance(playerHead, transform.position) < 30f) body.LockOn(playerHead, 0.3f);
            body.SetPosture(StalkerBody.Posture.Quad);
            if (Lunging) { Lunge(dt); return; }

            float gap = playerS - S;
            TargetGap = Mathf.MoveTowards(TargetGap, GapAt(playerS), 4f * dt);
            float hold = 1f - Mathf.Clamp01((slack - grace) / closeIn);
            float want = charge > 0f ? charge : playerSpeed + eagerness * (gap - TargetGap * hold);
            // a stumble or a missed jump: it holds back for a moment, then it comes
            if (slack > grace) want = Mathf.Max(want, Mathf.Lerp(3f, 11f, (slack - grace) / closeIn));
            if (charge <= 0f) want = Mathf.Clamp(want, playerSpeed < slowPlayer ? 1.5f : minSpeed, maxSpeed);

            if (!windowOff && charge <= 0f && S > wallFrom) want = Rendezvous(playerS, want);

            // corners: it brakes into them and its claws slide
            Vector3 d0 = Flat(line.At(S + 0.5f) - line.At(S - 0.5f)), d1 = Flat(line.At(S + 4.5f) - line.At(S + 3.5f));
            float turn = d0.sqrMagnitude > 1e-4f && d1.sqrMagnitude > 1e-4f ? Vector3.Angle(d0, d1) : 0f;
            if (turn > 25f) want = Mathf.Min(want, Mathf.Lerp(maxSpeed, cornerSpeed, Mathf.InverseLerp(25f, 85f, turn)));
            if (turn > 50f && Speed > 8f) body.Skid();

            // up on the wall, where the hall is long and straight
            if (!wallDone && S > wallFrom)
            {
                wallPath[0] = line.At(wallTo);
                if (body.TryWallRun(wallPath, true) || S > wallTo - 14f) wallDone = true;
            }
            want *= body.PaceScale;

            Speed = Mathf.MoveTowards(Speed, Mathf.Max(0f, want), (want > Speed ? acceleration : braking) * dt);
            float before = S;
            S = Mathf.Min(limit, S + Speed * dt);
            if (S - before <= 1e-5f && S >= limit - 1e-3f) Speed = 0f;
            Pose(line.At(S), Flat(line.At(S + 1.2f) - line.At(S - 0.6f)), dt);
        }

        /// <summary>
        /// Along the last of the long hall it falls back, so that it reaches the opening just as the player comes past the
        /// far side of it. If the player dawdles, the plan is dropped and it simply follows.
        /// </summary>
        float Rendezvous(float playerS, float normal)
        {
            float trigger = windowOutS + 3.4f - Mathf.Max(playerSpeed, 6f) * LungeTime;   // where the player is when it jumps
            if (slack > grace + 1f || playerS > windowOutMax + 6f) { windowOff = true; return normal; }
            if (S >= windowS - 0.3f)
            {
                if (playerS < trigger) return 0f;          // crouched under the opening, waiting
                StartLunge(playerS);
                return Speed;
            }
            if (playerS < windowS - 20f) return normal;
            float left = Mathf.Max(0.15f, (trigger - playerS) / Mathf.Max(6f, playerSpeed));
            return Mathf.Clamp((windowS - S) / left, 2.5f, maxSpeed);
        }

        void StartLunge(float playerS)
        {
            lungeFromS = S;
            lungeToS = Mathf.Clamp(playerS + Mathf.Max(playerSpeed, 6f) * LungeTime - 3.4f, windowOutS, windowOutMax);
            lungeA = transform.position; lungeB = line.At(lungeToS); lungeT = 0f; windowOff = true; WindowUsed = true;
            if (voice) voice.Scream();
        }

        void Lunge(float dt)
        {
            lungeT = Mathf.Min(1f, lungeT + dt / LungeTime);
            // two curves that meet in the middle of the opening
            Vector3 p = lungeT < 0.5f
                ? Bend(lungeA, new Vector3(lungeA.x, windowAt.y, lungeA.z), windowAt, lungeT * 2f)
                : Bend(windowAt, new Vector3(Mathf.Lerp(windowAt.x, lungeB.x, 0.6f), windowAt.y - 0.2f, lungeB.z), lungeB, lungeT * 2f - 1f);
            Vector3 dir = Flat(p - transform.position);
            Speed = Mathf.Clamp(Vector3.Distance(p, transform.position) / dt, 0f, 24f);
            S = Mathf.Lerp(lungeFromS, lungeToS, lungeT);
            Pose(p, lungeT > 0.6f ? Flat(line.At(lungeToS + 1f) - lungeB) : dir, dt, StalkerBody.Gait.Sprint);
            if (lungeT < 1f) return;
            lungeT = -1f; S = lungeToS; Speed = 6f; TargetGap = 3.6f;   // it lands heavily: the player gains again
            body.Skid();
        }

        static Vector3 Bend(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);

        void Pose(Vector3 p, Vector3 dir, float dt, StalkerBody.Gait? gait = null)
        {
            transform.position = p;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-9f * dt));
            body.Locomote(Speed, gait ?? (Speed > 11f ? StalkerBody.Gait.Sprint : StalkerBody.Gait.Run), line.At(S + 3f));
        }
    }
}
