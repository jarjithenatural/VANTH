using System.Collections;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Citadel;
using Vanth.Flow;

namespace Vanth.Threshold
{
    /// <summary>
    /// CITADEL, STAGE II: THE THRESHOLD. Holds the maze together: the seven fragments, the hunt growing as they are
    /// taken, being caught (back to the last checkpoint, nothing lost), the way out opening, the last door slamming
    /// shut, and room 380. Saves everything (ThresholdSave) and restores it on load. Draws the same sparse HUD as the
    /// Citadel: the verb of what you look at, the objective line, the warning at the entrance (once), the marks of
    /// the fragments (only for a moment after one is taken), and a faint darkening while hidden.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ThresholdStage : MonoBehaviour
    {
        [Header("Player and systems")]
        public PlayerMovement player;
        public PlayerInputReader input;
        public CheckpointManager checkpoints;
        public Interactor interactor;
        public MazeGraph graph;
        public Stalker stalker;
        [Tooltip("First visit only: the stalker sleeps (folded on the floor) for up to this many seconds, or until something wakes it. 0 = never.")]
        public float firstVisitDormant = 90f;
        /// <summary>Tests set this so a fresh save does not start with the creature asleep.</summary>
        public static bool SkipFirstSleep;

        [Header("Pieces")]
        public ThresholdFragment[] fragments = new ThresholdFragment[ThresholdSave.FragmentCount];
        public LooseSlab[] slabs = new LooseSlab[0];
        public EscapeGate gate;
        public EscapeDoor door;
        [Tooltip("Room 380 (world box). Entering it is the end of the way.")]
        public Bounds room;
        [Tooltip("Where the stalker may rest out of the way, per phase (cell indices).")]
        public int[] lairs = new int[4];
        [Tooltip("After a catch the stalker is calm (does not go looking) for a random time in this range (s).")]
        public Vector2 calmAfterCatch = new Vector2(10f, 20f);

        [Header("Movement (as in the Citadel: the Firmament is untouched)")]
        [Range(0.5f, 1f)] public float walkScale = 0.77f;
        [Range(0.7f, 1f)] public float speedScale = 0.92f;
        [Range(0.7f, 1f)] public float jumpScale = 0.92f;

        [Header("Look")]
        public Color amberColor = new Color(1f, 0.6f, 0.26f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);
        public float objectiveHold = 7f;

        public static ThresholdStage Instance { get; private set; }
        public int Taken => ThresholdSave.TakenCount;
        public int Phase { get; private set; } = -1;
        public int Catches { get; private set; }
        public bool WarningShowing { get; private set; }
        public bool InRoom { get; private set; }
        public bool Hidden { get; private set; }
        public HidingSpot HiddenIn { get; private set; }
        /// <summary>What the stone around the player gives them right now (see HidingSpot.CoverAt).</summary>
        public HidingSpot.Cover Cover { get; private set; }

        string message = ""; float messageUntil, messageAlpha;
        string objectiveKey; float objectiveUntil, objectiveAlpha;
        float marksUntil, marksAlpha, flash; int flashIndex = -1;
        float hiddenAlpha, caughtAlpha;
        bool caughtBusy;
        AudioSource air;

        void Awake()
        {
            Instance = this;
            foreach (var f in fragments) if (f) f.stage = this;
            Tame();
            Noise.Reset();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The Citadel's movement, carried down here unchanged (its own copy of the settings).</summary>
        void Tame()
        {
            if (player == null || player.settings == null) return;
            var s = Instantiate(player.settings);
            s.name = player.settings.name + " (Threshold)";
            s.runSpeed *= walkScale; s.sprintSpeed *= speedScale; s.slideBoostMaxSpeed *= speedScale;
            s.jumpHeight *= jumpScale; s.wallJumpUpSpeed *= Mathf.Sqrt(jumpScale);
            player.settings = s;
        }

        IEnumerator Start()
        {
            ThresholdSave.Add(ThresholdSave.Flag.Entered);
            if (checkpoints) checkpoints.CheckpointActivated += c =>
            {
                ThresholdSave.SetCheckpoint(c.index);
                if (VanthAudio.Instance) VanthAudio.Instance.Chime();
            };
            if (stalker) stalker.Caught += OnCaught;
            if (door) door.Slammed += OnDoorSlammed;
            Restore();
            yield return null; // CheckpointManager.Start has placed the player at the first checkpoint
            int cp = ThresholdSave.Checkpoint;
            if (cp > 0 && checkpoints) checkpoints.ResumeFrom(cp);
            yield return null;
            ApplyPhase(true);
            Ambience();
            if (!ThresholdSave.Has(ThresholdSave.Flag.MessageShown))
            {
                StartCoroutine(Warning());
                // the first time in, it is asleep somewhere ahead: it wakes to a noise, a glimpse, or after a while
                if (stalker && stalker.isActiveAndEnabled && firstVisitDormant > 0f && !SkipFirstSleep) stalker.BeginDormant(firstVisitDormant);
            }
        }

        void Restore()
        {
            for (int i = 0; i < fragments.Length; i++) if (fragments[i] && ThresholdSave.Took(i)) fragments[i].gameObject.SetActive(false);
            for (int i = 0; i < slabs.Length; i++) if (slabs[i] && (ThresholdSave.Fallen & (1 << i)) != 0) slabs[i].SetFallenInstant();
            if (gate && ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen)) gate.SetOpenInstant();
            if (door && ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)) { door.SetShutInstant(); if (stalker) stalker.gameObject.SetActive(false); }
        }

        // ------------------------------------------------------------------ the warning at the entrance (once)
        IEnumerator Warning()
        {
            WarningShowing = true;
            yield return new WaitForSeconds(2.5f);
            for (int i = 0; i < 3; i++) { Say(Loc.T($"thr.warn.{i}"), 4.6f); yield return new WaitForSeconds(5.6f); }
            ThresholdSave.Add(ThresholdSave.Flag.MessageShown);
            WarningShowing = false;
        }

        public void Say(string text, float seconds) { message = text; messageUntil = Time.time + seconds; }

        // ------------------------------------------------------------------ fragments and the hunt
        public void Take(ThresholdFragment f)
        {
            if (f == null || !f.gameObject.activeSelf) return;
            ThresholdSave.Take(f.index);
            CitadelSfx.At(CitadelSfx.Set(), f.FocusPoint, 0.45f, 4f, 50f, 1.3f + 0.05f * f.index);
            if (VanthAudio.Instance) VanthAudio.Instance.Shimmer();
            Noise.Emit(f.FocusPoint, 6f, NoiseKind.Interact, true);   // lifting it from the stone is not silent
            f.gameObject.SetActive(false);
            flash = 1f; flashIndex = f.index; marksUntil = Time.time + 6f;
            ApplyPhase(false);
            if (Taken >= ThresholdSave.FragmentCount && !ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen)) StartCoroutine(OpenEscape());
        }

        IEnumerator OpenEscape()
        {
            ThresholdSave.Add(ThresholdSave.Flag.EscapeOpen);
            yield return new WaitForSeconds(2.2f);
            Say(Loc.T("thr.escape.open"), 4.5f);
            if (gate) yield return gate.Open();
        }

        /// <summary>
        /// The hunt grows with the fragments taken. 0: it walks only the far north (heard, seen at a distance).
        /// 1: it comes down into the middle, resting now and then. 2: almost everywhere, resting less. 3: everywhere,
        /// never resting, walking faster.
        /// </summary>
        void ApplyPhase(bool place)
        {
            int n = Taken;
            int p = n == 0 ? 0 : n <= 2 ? 1 : n <= 5 ? 2 : 3;
            p = Mathf.Max(p, ThresholdSave.Phase);
            ThresholdSave.SetPhase(p);
            bool changed = p != Phase;
            Phase = p;
            if (stalker == null || !stalker.gameObject.activeSelf) return;
            int top = graph ? graph.depth - 1 : 13;
            stalker.maxRow = top;
            stalker.minRow = p == 0 ? top - 4 : p == 1 ? top - 8 : p == 2 ? 2 : 0;
            stalker.restChance = p == 0 ? 0.1f : p == 1 ? 0.35f : p == 2 ? 0.18f : 0f;
            stalker.patrolSpeed = p >= 3 ? 2.2f : 1.7f;
            // The hunt tightens: shorter rests, shorter pauses, longer searches, and late on it is drawn back now
            // and then toward the last place it heard something (memory, never the player's real position).
            stalker.restTime = p <= 0 ? new Vector2(40f, 80f) : p == 1 ? new Vector2(30f, 60f) : new Vector2(18f, 35f);
            stalker.pauseScale = p <= 1 ? 1f : p == 2 ? 0.75f : 0.5f;
            stalker.searchScale = p <= 0 ? 0.9f : p == 1 ? 1f : p == 2 ? 1.15f : 1.3f;
            stalker.memoryPull = p <= 1 ? 0f : p == 2 ? 0.25f : 0.4f;
            stalker.lairCell = lairs != null && p < lairs.Length ? lairs[p] : -1;
            if (place) PlaceStalkerAway();
            else if (changed && stalker.Current == Stalker.State.Patrol) stalker.ResetTo(stalker.transform.position);
        }

        /// <summary>Put the stalker somewhere in its range, as far from the player (along the maze) as it can be.</summary>
        void PlaceStalkerAway()
        {
            if (graph == null || stalker == null) return;
            var d = graph.StepsFrom(graph.NearestCell(player.SimulatedPosition));
            int best = -1, bd = -1;
            for (int i = 0; i < graph.Count; i++)
            {
                int z = graph.Z(i);
                if (z < stalker.minRow || z > stalker.maxRow || d[i] == int.MaxValue) continue;
                if (d[i] > bd) { bd = d[i]; best = i; }
            }
            if (best >= 0) stalker.ResetTo(graph.Centre(best));
        }

        void OnCaught()
        {
            if (caughtBusy) return;
            StartCoroutine(Caught());
        }

        /// <summary>Touched: the dark closes in, and you are back at the last checkpoint with everything you had.</summary>
        IEnumerator Caught()
        {
            caughtBusy = true;
            Catches++;
            if (input) input.enabled = false;
            ThresholdSfx.At(ThresholdSfx.CreatureStep(1), player.SimulatedPosition + Vector3.up, 1f, 2f, 30f, 0.6f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { caughtAlpha = t / 0.6f; yield return null; }
            caughtAlpha = 1f;
            if (checkpoints) checkpoints.Respawn();
            yield return new WaitForSeconds(0.4f);
            PlaceStalkerAway();
            // A short calm after being caught (it walks and listens far off, but does not go looking): the third
            // try is not the same chase as the first. Varied, and broken at once by a sound right beside it or by
            // being seen.
            if (stalker && stalker.gameObject.activeSelf) stalker.BeginCalm(Random.Range(calmAfterCatch.x, calmAfterCatch.y));
            yield return new WaitForSeconds(0.6f);
            if (input) input.enabled = true;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { caughtAlpha = 1f - t / 1.4f; yield return null; }
            caughtAlpha = 0f;
            caughtBusy = false;
        }

        void OnDoorSlammed()
        {
            ThresholdSave.Add(ThresholdSave.Flag.DoorCrossed);
            // It does not follow. It is simply no longer there.
            if (stalker) stalker.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ ambience
        void Ambience()
        {
            air = gameObject.AddComponent<AudioSource>();
            air.clip = ThresholdSfx.Air(); air.loop = true; air.volume = 0.35f; air.spatialBlend = 0f; air.Play();
            StartCoroutine(Settling());
        }

        /// <summary>Now and then the stone settles somewhere: a far knock, quiet. It is sound like any other.</summary>
        IEnumerator Settling()
        {
            var rng = new System.Random(7);
            while (true)
            {
                yield return new WaitForSeconds(18f + (float)rng.NextDouble() * 30f);
                if (graph == null || InRoom || ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)) continue;
                int c = rng.Next(graph.Count);
                Vector3 at = graph.Centre(c) + Vector3.up * (4f + (float)rng.NextDouble() * 10f);
                ThresholdSfx.At(CitadelSfx.Thud(), at, 0.35f, 8f, 160f, 0.7f + (float)rng.NextDouble() * 0.4f);
                Noise.Emit(at, 12f, NoiseKind.Ambient, false);
            }
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (player == null) return;
            Vector3 feet = player.SimulatedPosition;
            if (door && !door.Shut && door.beyond.Contains(feet + Vector3.up)) StartCoroutine(door.Slam());
            if (!InRoom && room.size.sqrMagnitude > 0f && room.Contains(feet + Vector3.up))
            {
                InRoom = true;
                if (checkpoints && checkpoints.checkpoints != null && checkpoints.checkpoints.Length > 0)
                    ThresholdSave.SetCheckpoint(checkpoints.checkpoints[checkpoints.checkpoints.Length - 1].index);   // the room is the checkpoint from now on
                ThresholdSave.Add(ThresholdSave.Flag.InRoom380);
                if (air) StartCoroutine(FadeAir());
            }

            // Hidden: still, in a sheltered place (a roof over you and stone close around, or a roof too low to
            // stand under), measured from the stone itself. The vignette tells only what the architecture gives you;
            // whether the stalker can see in is still up to where it stands.
            HiddenIn = HidingSpot.At(feet);
            Cover = HidingSpot.CoverAt(feet, player.IsCrouching);
            Hidden = Cover.sheltered && player.HorizontalSpeed < 0.3f && player.IsGrounded;

            float dt = Time.unscaledDeltaTime;
            messageAlpha = Mathf.MoveTowards(messageAlpha, Time.time < messageUntil ? 1f : 0f, dt / 0.9f);
            hiddenAlpha = Mathf.MoveTowards(hiddenAlpha, Hidden ? 1f : Cover.sheltered ? 0.5f : 0f, dt / 0.8f);
            marksAlpha = Mathf.MoveTowards(marksAlpha, Time.time < marksUntil ? 1f : 0f, dt / (Time.time < marksUntil ? 0.6f : 1.8f));
            flash = Mathf.MoveTowards(flash, 0f, dt / 2.5f);
            UpdateObjective(dt);
        }

        IEnumerator FadeAir() { float v = air.volume; for (float t = 0f; t < 3f; t += Time.deltaTime) { air.volume = v * (1f - t / 3f); yield return null; } air.Stop(); }

        public string CurrentObjective()
        {
            if (WarningShowing || ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed)) return null;
            return ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen) ? "thr.obj.escape" : "thr.obj.fragments";
        }

        void UpdateObjective(float dt)
        {
            string key = CurrentObjective();
            if (key != objectiveKey)
            {
                objectiveKey = key;
                if (!string.IsNullOrEmpty(key)) { objectiveUntil = Time.time + objectiveHold; marksUntil = Mathf.Max(marksUntil, Time.time + objectiveHold); }
            }
            bool show = !string.IsNullOrEmpty(objectiveKey) && Time.time < objectiveUntil;
            objectiveAlpha = Mathf.MoveTowards(objectiveAlpha, show ? 1f : 0f, dt / (show ? 1.4f : 2.6f));
        }

        public (string key, float alpha) ObjectiveShown => (objectiveKey, objectiveAlpha);
        public string MessageShown => messageAlpha > 0.01f ? message : null;

        // ------------------------------------------------------------------ HUD
        GUIStyle sMsg, sSmall, sObjective; float styledScale; Language styledLang = (Language)(-1);
        static Texture2D[] marks; static Texture2D band, edge;

        void Styles(float s)
        {
            if (sMsg != null && Mathf.Approximately(s, styledScale) && styledLang == Loc.Current) return;
            styledScale = s; styledLang = Loc.Current;
            bool ka = Loc.IsGeorgian;
            Font display = VanthType.Get(VanthType.Kind.Display), text = VanthType.Get(VanthType.Kind.Text);
            sMsg = new GUIStyle(GUI.skin.label) { font = text, fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = ka ? FontStyle.Normal : FontStyle.Italic };
            sSmall = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter };
            sObjective = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt((ka ? 17 : 16) * s), alignment = TextAnchor.MiddleCenter };
        }

        static string Spaced(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length * 3);
            foreach (char ch in s) { if (ch == ' ') { sb.Append("  "); continue; } if (sb.Length > 0) sb.Append(' '); sb.Append(ch); }
            return sb.ToString();
        }

        static void Rect(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }
        static void Label(Rect r, string s, GUIStyle st, Color c)
        {
            if (c.a <= 0.003f) return;
            var o = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, c.a * 0.5f); GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, st);
            GUI.color = c; GUI.Label(r, s, st);
            GUI.color = o;
        }

        static Texture2D Soft(bool edgeOnly)
        {
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int j = 0; j < 64; j++)
                for (int i = 0; i < 64; i++)
                {
                    float u = Mathf.Abs(i / 63f * 2f - 1f), v = Mathf.Abs(j / 63f * 2f - 1f);
                    float a = edgeOnly ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Max(u, v * 0.9f) - 0.45f) / 0.55f)) : (1f - u * u) * (1f - v * v);
                    t.SetPixel(i, j, new Color(0f, 0f, 0f, a));
                }
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            Styles(s);
            GUI.depth = -60;
            var flow = GameFlow.Instance;
            bool hud = flow == null || !flow.HideHud;

            // Hidden: the edges of the view close in a little (nothing else tells you).
            if (hiddenAlpha > 0.003f)
            {
                if (edge == null) edge = Soft(true);
                var o = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.55f * hiddenAlpha); GUI.DrawTexture(new Rect(0, 0, w, h), edge); GUI.color = o;
            }

            if (hud)
            {
                // The seven marks: only for a moment after one is taken (and with the objective).
                if (marksAlpha > 0.003f)
                {
                    if (marks == null) { marks = new Texture2D[ThresholdSave.FragmentCount]; for (int k = 0; k < marks.Length; k++) marks[k] = FragmentShapes.Glyph(k); }
                    float g = 20f * s, gap = 14f * s, x0 = w * 0.5f - (marks.Length * g + (marks.Length - 1) * gap) * 0.5f, y0 = h - 104f * s;
                    float a = Mathf.SmoothStep(0f, 1f, marksAlpha);
                    for (int k = 0; k < marks.Length; k++)
                    {
                        bool took = ThresholdSave.Took(k);
                        float f = k == flashIndex ? flash : 0f;
                        Color c = took ? new Color(amberColor.r, amberColor.g, amberColor.b, (0.6f + 0.4f * f) * a) : new Color(pale.r, pale.g, pale.b, 0.1f * a);
                        var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x0 + k * (g + gap), y0 - f * 4f * s, g, g), marks[k]); GUI.color = o;
                    }
                }

                var focus = interactor != null ? interactor.Focus : null;
                if (focus != null)
                {
                    float y = h * 0.5f + 34f * s;
                    Rect(new Rect(w * 0.5f - 3f * s, y, 6f * s, 6f * s), new Color(pale.r, pale.g, pale.b, 0.8f));
                    string verb = Loc.T(focus.Verb);
                    Label(new Rect(w * 0.5f - 300f * s, y + 10f * s, 600f * s, 26f * s), (Loc.IsGeorgian ? verb : verb.ToUpperInvariant()) + "   ·   E", sSmall, new Color(pale.r, pale.g, pale.b, 0.7f));
                }

                if (objectiveAlpha > 0.003f && !string.IsNullOrEmpty(objectiveKey))
                {
                    float a = Mathf.SmoothStep(0f, 1f, objectiveAlpha);
                    string text = Loc.T(objectiveKey);
                    text = Loc.IsGeorgian ? text : Spaced(text.ToUpperInvariant());
                    float y = h * 0.085f;
                    Label(new Rect(w * 0.2f, y, w * 0.6f, 30f * s), text, sObjective, new Color(pale.r, pale.g, pale.b, 0.78f * a));
                    float rw = Mathf.Lerp(24f, 64f, a) * s;
                    Rect(new Rect(w * 0.5f - rw * 0.5f, y + 34f * s, rw, Mathf.Max(1f, s)), new Color(amberColor.r, amberColor.g, amberColor.b, 0.55f * a));
                }
            }

            if (messageAlpha > 0.003f && !string.IsNullOrEmpty(message))
            {
                float bh = 90f * s, by = h * 0.72f;
                if (band == null) band = Soft(false);
                var o = GUI.color; GUI.color = new Color(1f, 1f, 1f, messageAlpha * 0.5f);
                GUI.DrawTexture(new Rect(w * 0.12f, by - bh * 0.5f, w * 0.76f, bh), band); GUI.color = o;
                Label(new Rect(w * 0.15f, by - bh * 0.5f, w * 0.7f, bh), message, sMsg, new Color(pale.r, pale.g, pale.b, 0.95f * messageAlpha));
            }

            if (caughtAlpha > 0f) Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, caughtAlpha));
        }
    }
}
