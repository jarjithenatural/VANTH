using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// CITADEL, STAGE III: the scripted pursuit, the mechanical door, the Memory Section with its five numbered doors.
    /// Holds the scene together: the chaser on its line, being caught, checkpoints, the end of the chase, the HUD.
    /// The Memory Station itself is a scene of its own (StationRoot). It is loaded beside this one at the start, so that rebuilding
    /// the chase can never touch its art or its baked light; its doors and rooms are handed over here when it has arrived.
    /// </summary>
    [DefaultExecutionOrder(-30)]   // after the checkpoint manager (-40): a respawn is seen the frame it happens
    public class PostArtifactStage : MonoBehaviour
    {
        [Header("Player and systems")]
        public PlayerMovement player;
        public PlayerInputReader input;
        public CheckpointManager checkpoints;
        public Interactor interactor;

        [Header("Movement (the same as in the Threshold)")]
        public float walkScale = 0.77f, speedScale = 0.92f, jumpScale = 0.92f;

        [Header("The pursuit")]
        public Vector3[] route = new Vector3[0];
        [Tooltip("How close the pursuer tries to be, by distance along the route.")]
        public ChaseSection[] sections = new ChaseSection[0];
        [Tooltip("Where it runs along the wall (route distances).")]
        public Vector2 wallRun = new Vector2(-1f, -1f);
        [Tooltip("The opening it lunges through: route distance beside it, the opening itself, and where it may land in the next lane.")]
        public float windowIn = -1f;
        public Vector3 windowThrough;
        public Vector2 windowOut;
        [Tooltip("The shut steel door it breaks through at the start.")]
        public Transform burstDoor;
        [Tooltip("The door breaks when the player gets this far along, or after burstAfter seconds.")]
        public float burstAtS = 15f;
        public float burstAfter = 5f;
        [Tooltip("After being caught: how far behind the checkpoint it starts, and how long it waits.")]
        public float respawnGap = 18f, respawnDelay = 1.4f;
        public float catchGap = 1.9f;
        [Tooltip("First checkpoint that lies behind the mechanical door.")]
        public int firstSafeCheckpoint = 6;

        [Header("The Memory Station (a scene of its own)")]
        [Tooltip("Where its steel door stands, for the line of the chase.")]
        public Vector3 steelDoorAt = new Vector3(58f, 0f, 270f);
        public Camera view;
        public AmberHeld amber;
        [Tooltip("The grade of the chase; it gives way to the station's when the steel door falls.")]
        public Volume chaseVolume;
        [Tooltip("Everything on the far side of the steel door. Switched off for good once that is shut.")]
        public Transform chaseRoute;
        // from the station, once it is loaded
        [System.NonSerialized] public MechanicalDoor memoryDoor;
        [System.NonSerialized] public Bounds memorySection, room380;
        [System.NonSerialized] public NumberedDoor[] doors = new NumberedDoor[0];
        public StationRoot Station { get; private set; }

        public static PostArtifactStage Instance { get; private set; }
        public ChaseLine Line { get; private set; }
        public Chaser Chaser { get; private set; }
        public float PlayerS { get; private set; }
        public float Gap => PlayerS - Chaser.S;
        public bool Chasing { get; private set; }
        public int Catches { get; private set; }
        public bool Over => PostArtifactSave.Has(PostArtifactSave.Flag.ChaseOver);

        float doorS, sceneStart, caughtAlpha, messageAlpha, messageUntil; string message = "";
        bool caughtBusy, burst;

        void Awake()
        {
            Instance = this;
            var s = Instantiate(player.settings);
            s.name = player.settings.name + " (Stage III)";
            s.runSpeed *= walkScale; s.sprintSpeed *= speedScale; s.slideBoostMaxSpeed *= speedScale;
            s.jumpHeight *= jumpScale; s.wallJumpUpSpeed *= Mathf.Sqrt(jumpScale);
            player.settings = s;
            Line = new ChaseLine(route);
            Chaser = Chaser.Create(transform, Line, sections);
            Chaser.SetWallRun(wallRun.x, wallRun.y);
            Chaser.SetWindow(windowIn, windowThrough, windowOut.x, windowOut.y);
            foreach (var r in Chaser.GetComponentsInChildren<Renderer>(true)) r.lightProbeUsage = LightProbeUsage.Off;   // the only light probes near are the station's
            doorS = Line.Nearest(steelDoorAt);
            SceneManager.LoadScene(StationRoot.SceneName, LoadSceneMode.Additive);   // arrives in the next frame, behind the black of the travel
        }

        void Take(StationRoot station)
        {
            Station = station; memoryDoor = station.steelDoor; memorySection = station.lockRoom; room380 = station.room380; doors = station.doors;
            foreach (var d in doors) if (d) d.stage = this;
        }

        /// <summary>The player is in the station: its air, its grade, its renderer; the chase's side of the door is no longer needed.</summary>
        IEnumerator EnterStation(float seconds)
        {
            var from = StationRoot.Mood.Now();
            for (float t = 0f; t < seconds; t += Time.deltaTime) { Station.Blend(Mathf.SmoothStep(0f, 1f, t / seconds), chaseVolume, from, null); yield return null; }
            Station.Blend(1f, chaseVolume, from, view);
            StationRoot.Dim(amber, player.transform.Find("CameraPivot"));
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        IEnumerator Start()
        {
            PostArtifactSave.Add(PostArtifactSave.Flag.Entered);
            checkpoints.CheckpointActivated += c => PostArtifactSave.SetCheckpoint(c.index);
            checkpoints.Respawned += OnRespawned;
            yield return null;   // the checkpoint manager has placed the player at the first checkpoint
            while (StationRoot.Instance == null) yield return null;
            Take(StationRoot.Instance);
            int cp = Mathf.Min(PostArtifactSave.Checkpoint, checkpoints.checkpoints.Length - 1);
            if (Over) cp = Mathf.Max(cp, firstSafeCheckpoint);   // the door is shut behind them: never on its far side
            else cp = Mathf.Min(cp, firstSafeCheckpoint - 1);
            if (cp > 0) checkpoints.ResumeFrom(cp);
            sceneStart = Time.time;
            PlayerS = Line.Nearest(player.SimulatedPosition);
            if (Over) { memoryDoor.SetShutInstant(); BreakDoor(true); StartCoroutine(EnterStation(0f)); LeaveRoute(); yield break; }
            Chasing = true;
            if (cp > 0) { BreakDoor(true); PlaceBehind(); }
            else { Chaser.Place(0f, 9999f); Say(PostArtifactText.T("run"), 2.5f); }
        }

        void LeaveRoute() { Chaser.gameObject.SetActive(false); if (chaseRoute) chaseRoute.gameObject.SetActive(false); }

        void BreakDoor(bool instant)
        {
            if (burst) return;
            burst = true;
            if (!burstDoor) return;
            foreach (var c in burstDoor.GetComponentsInChildren<Collider>()) c.enabled = false;
            if (instant) { burstDoor.gameObject.SetActive(false); return; }
            ThresholdSfx.At(ThresholdSfx.Slam(), burstDoor.position, 1f, 6f, 120f, 0.8f);
                        StartCoroutine(Fall());
        }

        IEnumerator Fall()
        {
            Quaternion a = burstDoor.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { burstDoor.localRotation = a * Quaternion.Euler(86f * t * t, 0f, 0f); yield return null; }
            burstDoor.localRotation = a * Quaternion.Euler(86f, 0f, 0f);
        }

        void PlaceBehind() { Chaser.Place(Mathf.Max(0f, PlayerS - respawnGap), respawnDelay); Chaser.voice.Hunting = true; }

        void OnRespawned()
        {
            PlayerS = Line.Nearest(player.SimulatedPosition);
            if (!Chasing) return;
            if (burst) PlaceBehind(); else sceneStart = Time.time;
        }

        void Update()
        {
            Vector3 feet = player.SimulatedPosition;
            if (Chasing && !caughtBusy) Pursue(feet);
            if (!PostArtifactSave.Has(PostArtifactSave.Flag.InRoom380) && room380.Contains(feet + Vector3.up)) PostArtifactSave.Add(PostArtifactSave.Flag.InRoom380);
            messageAlpha = Mathf.MoveTowards(messageAlpha, Time.time < messageUntil ? 1f : 0f, Time.unscaledDeltaTime / 0.35f);
        }

        const float DoorStop = 2.4f;   // half its length: the hands reach the steel, the body does not pass it
        Vector3 Head => player.SimulatedPosition + Vector3.up * 1.5f;

        void Pursue(Vector3 feet)
        {
            PlayerS = Line.Nearest(feet, PlayerS - 20f, PlayerS + 12f);
            if (memorySection.Contains(feet + Vector3.up)) { StartCoroutine(EndChase()); return; }
            if (!burst)
            {
                if (PlayerS < burstAtS && Time.time - sceneStart < burstAfter) return;
                BreakDoor(false);
                Chaser.Place(0f, 0.15f);
                Chaser.voice.Hunting = true; Chaser.voice.Scream();
            }
            Chaser.Tick(PlayerS, Head, doorS - DoorStop);
            // Caught only while it is really there: close along the line and close in the world.
            if (PlayerS < doorS && Gap < catchGap && Vector3.Distance(Chaser.transform.position, feet) < 3f) StartCoroutine(Caught());
        }

        IEnumerator Caught()
        {
            caughtBusy = true; Catches++;
            input.enabled = false; Chaser.Halt();
            ThresholdSfx.At(ThresholdSfx.CreatureStep(1), player.SimulatedPosition + Vector3.up, 1f, 2f, 30f, 0.6f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime) { caughtAlpha = t / 0.45f; yield return null; }
            caughtAlpha = 1f;
            checkpoints.Respawn();
            yield return new WaitForSeconds(0.45f);
            input.enabled = true;
            caughtBusy = false;
            PlaceBehind();       // the wait starts when the player can move again
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { caughtAlpha = 1f - t / 0.5f; yield return null; }
            caughtAlpha = 0f;
        }

        IEnumerator EndChase()
        {
            Chasing = false;
            PostArtifactSave.Add(PostArtifactSave.Flag.ChaseOver);
            float s = doorS - DoorStop;
            StartCoroutine(memoryDoor.Close());
            StartCoroutine(EnterStation(memoryDoor.seconds));
            // It comes at full speed and meets the shut door. Two blows, and then nothing.
            for (float t = 0f; t < 5f && Chaser.S < s - 0.05f; t += Time.deltaTime) { Chaser.Tick(PlayerS, Head, s, 17f); yield return null; }
            Chaser.Halt();
            Chaser.voice.Hunting = false;
            for (int i = 0; i < 2; i++)
            {
                ThresholdSfx.At(ThresholdSfx.Slam(), memoryDoor.transform.position, i == 0 ? 0.9f : 0.6f, 4f, 80f, 0.7f);
                yield return new WaitForSeconds(1.3f);
            }
            LeaveRoute();
        }

        public void Say(string text, float seconds) { message = text; messageUntil = Time.time + seconds; }

        // ------------------------------------------------------------------ HUD: the verb of what you look at, a line
        GUIStyle small, line; float styledFor; bool styledKa;

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            bool ka = Loc.IsGeorgian;
            if (small == null || !Mathf.Approximately(styledFor, s) || styledKa != ka)
            {
                styledFor = s; styledKa = ka;
                small = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Display), fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter };
                line = new GUIStyle(GUI.skin.label) { font = VanthType.Get(VanthType.Kind.Text), fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter };
            }
            GUI.depth = -60;
            var old = GUI.color;
            var flow = GameFlow.Instance;
            if (flow == null || !flow.HideHud)
            {
                var focus = interactor ? interactor.Focus : null;
                if (focus != null)
                {
                    GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.8f);
                    string verb = PostArtifactText.Verb(focus.Verb);
                    GUI.Label(new Rect(w * 0.5f - 300f * s, h * 0.5f + 44f * s, 600f * s, 26f * s), (ka ? verb : verb.ToUpperInvariant()) + "   ·   E", small);
                }
                if (messageAlpha > 0.003f)
                {
                    GUI.color = new Color(0.86f, 0.88f, 0.9f, 0.95f * messageAlpha);
                    GUI.Label(new Rect(w * 0.15f, h * 0.72f - 45f * s, w * 0.7f, 90f * s), message, line);
                }
            }
            if (caughtAlpha > 0f) { GUI.color = new Color(0f, 0f, 0f, caughtAlpha); GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture); }
            GUI.color = old;
        }
    }
}
