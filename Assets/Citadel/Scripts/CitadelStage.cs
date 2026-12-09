using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Flow;

namespace Vanth.Citadel
{
    /// <summary>
    /// CITADEL, STAGE I: THE THRESHOLD. Holds the stage together: the three fragments and the door, saving and
    /// restoring progress (checkpoint and every puzzle), the voids that return you to your checkpoint, the
    /// first revelation (built from the opening questionnaire through VanthProfile), the descent and the exit.
    /// Also draws the stage's sparse HUD: the burning light, the shapes carried, the verb of what you look at,
    /// and short lines of text. Nothing points the way.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CitadelStage : MonoBehaviour
    {
        [Header("Player and systems")]
        public PlayerMovement player;
        public PlayerInputReader input;
        public CheckpointManager checkpoints;
        public CitadelLight lightRun;
        public Interactor interactor;

        [Header("Puzzles")]
        public SlidingStone stone;
        public Lever lever;
        public CounterweightLift lift;
        public HiddenPanel panel;
        public Fragment[] fragments = new Fragment[3];
        public FragmentDoor door;
        [Tooltip("The Light Relay below the descent (optional).")]
        public LightRelay relay;
        public LightWell well;

        [Header("Objectives")]
        [Tooltip("The objective line only appears inside the Citadel proper (past the balcony), never outside it.")]
        public float objectiveFromZ = 170f;
        public float objectiveHold = 7f;

        [Header("Movement in the Citadel (the Firmament is untouched)")]
        [Tooltip("Walking speed (W held, no double-tap) is scaled by this inside the Citadel only: calmer footwork for parkour.")]
        [Range(0.5f, 1f)] public float walkScale = 0.77f;
        [Tooltip("Running (double-tap W) and slide-boost speeds are scaled by this inside the Citadel only.")]
        [Range(0.7f, 1f)] public float speedScale = 0.92f;
        [Tooltip("Jump height (and the wall jump's lift with it) is scaled by this inside the Citadel only.")]
        [Range(0.7f, 1f)] public float jumpScale = 0.92f;

        [Header("World")]
        public Light sun;
        public Bounds[] killZones = new Bounds[0];
        public Bounds exitZone;
        [Tooltip("Past this Z (through the inner door) the descent begins: the fog closes in as you go down.")]
        public float descentZ = 470f;
        public float descentTop = -16f, descentBottom = -136f;
        public float descentFogMultiplier = 3.2f;
        public Color descentFogColor = new Color(0.05f, 0.055f, 0.065f);
        [Tooltip("Outside the gate the air is thinner (fog density scale), thickening to 1 by insideZ.")]
        public float outsideFog = 0.4f;
        public float outsideZ = -8f, insideZ = 70f;

        [Header("Scenes")]
        public string nextScene = "Citadel_Stage_02";
        public string titleScene = "VANTH_Suspended";

        [Header("Look")]
        public Color amberColor = new Color(1f, 0.6f, 0.26f, 1f);
        public Color pale = new Color(0.86f, 0.88f, 0.9f, 1f);
        [ColorUsage(false, true)] public Color socketSetColor = new Color(2.6f, 2.8f, 3.1f, 1f);
        [ColorUsage(false, true)] public Color socketAwakeColor = new Color(5f, 2.2f, 0.7f, 1f);

        public static CitadelStage Instance { get; private set; }
        public bool[] Held { get; } = new bool[3];
        public bool[] IsSet { get; } = new bool[3];
        public bool AllSet => IsSet[0] && IsSet[1] && IsSet[2];
        public bool Revealing { get; private set; }
        public bool Ended { get; private set; }
        public IReadOnlyList<string> RevelationShown => revelationShown;

        readonly List<string> revelationShown = new List<string>();
        float baseFog; Color baseFogColor; float baseSun = 1f;
        Color baseSky, baseEq, baseGround;
        float lightScale = 1f;      // dimming during the revelation
        string message = ""; float messageUntil, messageAlpha;
        float endAlpha; int endLines;
        float glyphFlash;
        string objectiveKey; float objectiveUntil, objectiveAlpha;
        MaterialPropertyBlock mpb;

        void Awake()
        {
            Instance = this;
            mpb = new MaterialPropertyBlock();
            baseFog = RenderSettings.fogDensity; baseFogColor = RenderSettings.fogColor;
            baseSky = RenderSettings.ambientSkyColor; baseEq = RenderSettings.ambientEquatorColor; baseGround = RenderSettings.ambientGroundColor;
            if (sun) baseSun = sun.intensity;
            foreach (var f in fragments) if (f) f.stage = this;
            if (door) door.stage = this;
            TameMovement();
        }

        /// <summary>
        /// The Citadel is walked more than raced: the player moves a little slower and jumps a little lower here.
        /// The shared MovementSettings asset is never changed: this scene's player gets its own copy.
        /// </summary>
        void TameMovement()
        {
            if (player == null || player.settings == null) return;
            var s = Instantiate(player.settings);
            s.name = player.settings.name + " (Citadel)";
            s.runSpeed *= walkScale;   // walking (13 -> 10 m/s by default)
            s.sprintSpeed *= speedScale; // running, double-tap W
            s.slideBoostMaxSpeed *= speedScale;
            s.jumpHeight *= jumpScale;
            s.wallJumpUpSpeed *= Mathf.Sqrt(jumpScale); // the same loss of lift as the plain jump
            player.settings = s;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            // Leave the render settings as the scene saved them (play mode in the editor).
            RenderSettings.fogDensity = baseFog; RenderSettings.fogColor = baseFogColor;
            RenderSettings.ambientSkyColor = baseSky; RenderSettings.ambientEquatorColor = baseEq; RenderSettings.ambientGroundColor = baseGround;
        }

        IEnumerator Start()
        {
            CitadelSave.Enter();
            if (checkpoints) checkpoints.CheckpointActivated += c =>
            {
                CitadelSave.SetCheckpoint(c.index);
                if (VanthAudio.Instance) VanthAudio.Instance.Chime();
            };
            if (stone) stone.Finished += () => CitadelSave.Add(CitadelSave.Flag.StoneMoved);
            if (lever) lever.Thrown += () => CitadelSave.Add(CitadelSave.Flag.LeverPulled);
            if (panel) panel.Opened += () => CitadelSave.Add(CitadelSave.Flag.PanelOpen);

            Restore();
            yield return null; // CheckpointManager.Start has placed the player at the first checkpoint
            int cp = CitadelSave.Checkpoint;
            if (cp > 0 && checkpoints) checkpoints.ResumeFrom(cp);
            if (AllSet && door && !door.IsOpen) StartCoroutine(Revelation());
        }

        void Restore()
        {
            var f = CitadelSave.Flags;
            if (stone && (f & CitadelSave.Flag.StoneMoved) != 0) stone.SetMovedInstant();
            if (lever && (f & CitadelSave.Flag.LeverPulled) != 0) lever.SetPulledInstant();
            if (panel && (f & CitadelSave.Flag.PanelOpen) != 0) panel.SetOpenInstant();
            for (int k = 0; k < 3; k++)
            {
                bool took = (f & CitadelSave.Took(k)) != 0, set = (f & CitadelSave.Set(k)) != 0;
                if ((took || set) && fragments[k]) fragments[k].gameObject.SetActive(false);
                IsSet[k] = set;
                Held[k] = took && !set;
                if (set) ShowSet(k, door != null && (f & CitadelSave.Flag.DoorOpen) != 0 ? socketAwakeColor : socketSetColor);
            }
            if (door && (f & CitadelSave.Flag.DoorOpen) != 0) door.SetOpenInstant();
        }

        // ------------------------------------------------------------------ fragments and the door
        public void Take(Fragment f)
        {
            if (f == null || !f.gameObject.activeSelf) return;
            int k = Mathf.Clamp(f.kind, 0, 2);
            Held[k] = true;
            CitadelSave.Add(CitadelSave.Took(k));
            CitadelSfx.At(CitadelSfx.Set(), f.FocusPoint, 0.55f, 4f, 60f, 1.5f);
            if (VanthAudio.Instance) VanthAudio.Instance.Shimmer();
            f.gameObject.SetActive(false);
            glyphFlash = 1f;
        }

        public void UseDoor()
        {
            if (Revealing || AllSet) return;
            int placed = 0;
            for (int k = 0; k < 3; k++)
                if (Held[k] && !IsSet[k]) { StartCoroutine(SetFragment(k, placed * 0.7f)); placed++; }
            if (placed == 0)
            {
                bool any = IsSet[0] || IsSet[1] || IsSet[2];
                Say(Loc.T(any ? "cit.door.still" : "cit.door.missing"), 4.5f);
            }
        }

        IEnumerator SetFragment(int k, float delay)
        {
            Held[k] = false; IsSet[k] = true;
            CitadelSave.Add(CitadelSave.Set(k));
            bool completes = AllSet;
            yield return new WaitForSeconds(delay);
            var vis = door != null && k < door.setVisuals.Length ? door.setVisuals[k] : null;
            var socket = door != null && k < door.sockets.Length ? door.sockets[k] : null;
            if (vis && socket)
            {
                vis.SetActive(true);
                var cam = Camera.main;
                Vector3 from = cam ? cam.transform.position + cam.transform.forward * 0.6f - cam.transform.up * 0.25f : socket.position;
                Quaternion r0 = Quaternion.Euler(0f, 90f, 0f) * socket.rotation;
                for (float t = 0f; t < 1.3f; t += Time.deltaTime)
                {
                    float e = Mathf.SmoothStep(0f, 1f, t / 1.3f);
                    vis.transform.SetPositionAndRotation(Vector3.Lerp(from, socket.position, e), Quaternion.Slerp(r0, socket.rotation, e));
                    yield return null;
                }
                vis.transform.SetPositionAndRotation(socket.position, socket.rotation);
            }
            CitadelSfx.At(CitadelSfx.Set(), socket ? socket.position : transform.position, 0.9f, 6f, 300f, 1f - 0.08f * k);
            CitadelSfx.At(CitadelSfx.Thud(), socket ? socket.position : transform.position, 0.4f, 6f, 200f, 2.2f);
            ShowSet(k, socketSetColor);
            if (completes) { yield return new WaitForSeconds(1.6f); StartCoroutine(Revelation()); }
        }

        void ShowSet(int k, Color glow)
        {
            if (door == null) return;
            if (k < door.setVisuals.Length && door.setVisuals[k])
            {
                door.setVisuals[k].SetActive(true);
                if (k < door.sockets.Length && door.sockets[k]) door.setVisuals[k].transform.SetPositionAndRotation(door.sockets[k].position, door.sockets[k].rotation);
            }
            if (k < door.socketGlows.Length && door.socketGlows[k])
            {
                door.socketGlows[k].GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", glow);
                door.socketGlows[k].SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------------ the first revelation
        /// <summary>The three lines, chosen from the opening answers (neutral lines where there is no answer).</summary>
        public static string[] RevelationLines()
        {
            var ids = new[] { "afraid", "name", "end" };
            var lines = new string[3];
            for (int i = 0; i < 3; i++)
            {
                int a = VanthProfile.Completed ? VanthProfile.AnswerFor(ids[i]) : -1;
                lines[i] = a >= 0 && a <= 2 ? Loc.T($"cit.rev.{ids[i]}.{a}") : Loc.T($"cit.rev.none.{i}");
            }
            return lines;
        }

        IEnumerator Revelation()
        {
            Revealing = true;
            revelationShown.Clear();
            // The hall goes dim, and the shapes in the door wake amber, one after another.
            for (float t = 0f; t < 5f; t += Time.deltaTime) { lightScale = Mathf.Lerp(1f, 0.28f, Mathf.SmoothStep(0f, 1f, t / 5f)); yield return null; }
            for (int k = 0; k < 3; k++) { ShowSet(k, socketAwakeColor); CitadelSfx.At(CitadelSfx.Set(), door ? door.sockets[k].position : transform.position, 0.6f, 6f, 300f, 0.75f); yield return new WaitForSeconds(0.9f); }
            yield return new WaitForSeconds(1.2f);
            foreach (var line in RevelationLines())
            {
                revelationShown.Add(line);
                Say(line, 5.6f);
                yield return new WaitForSeconds(6.6f);
            }
            if (door) yield return door.Open();
            CitadelSave.Add(CitadelSave.Flag.DoorOpen);
            for (float t = 0f; t < 4f; t += Time.deltaTime) { lightScale = Mathf.Lerp(0.28f, 0.7f, t / 4f); yield return null; }
            Revealing = false;
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            if (player == null) return;
            Vector3 p = player.SimulatedPosition + Vector3.up * 0.9f;
            if (!Ended)
            {
                foreach (var k in killZones) if (k.Contains(p)) { checkpoints.Respawn(); break; }
                if (exitZone.size.sqrMagnitude > 0f && exitZone.Contains(p)) StartCoroutine(EndStage());
            }

            // Light: dimmed by the revelation; fog closing in on the descent.
            float descent = p.z > descentZ ? Mathf.Clamp01(Mathf.InverseLerp(descentTop, descentBottom, p.y)) : 0f;
            if (sun) sun.intensity = baseSun * lightScale * (1f - descent);
            float amb = Mathf.Lerp(1f, 0.45f, 1f - lightScale) * (1f - 0.6f * descent);
            RenderSettings.ambientSkyColor = baseSky * amb; RenderSettings.ambientEquatorColor = baseEq * amb; RenderSettings.ambientGroundColor = baseGround * amb;
            float inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outsideZ, insideZ, p.z));
            RenderSettings.fogDensity = baseFog * Mathf.Lerp(outsideFog, 1f, inside) * Mathf.Lerp(1f, descentFogMultiplier, descent);
            RenderSettings.fogColor = Color.Lerp(baseFogColor * Mathf.Lerp(1f, 0.6f, 1f - lightScale), descentFogColor, descent);

            float dt = Time.unscaledDeltaTime;
            messageAlpha = Mathf.MoveTowards(messageAlpha, Time.time < messageUntil ? 1f : 0f, dt / 0.9f);
            UpdateObjective(p, dt);
            glyphFlash = Mathf.MoveTowards(glyphFlash, 0f, dt / 3f);
        }

        // ------------------------------------------------------------------ objectives
        /// <summary>The current objective (a localization key) for a player at p, or null where none is shown.</summary>
        public string CurrentObjective(Vector3 p)
        {
            if (Ended || Revealing) return null;
            bool doorOpen = (door != null && door.IsOpen) || CitadelSave.Has(CitadelSave.Flag.DoorOpen);
            if (!doorOpen)
            {
                if (p.z < objectiveFromZ) return null;
                bool allFound = true;
                for (int k = 0; k < 3; k++) allFound &= Held[k] || IsSet[k];
                return allFound ? "cit.obj.gate" : "cit.obj.fragments";
            }
            if (relay != null && !relay.Solved && relay.InChamber(p)) return relay.LightOn ? "cit.obj.relay" : "cit.obj.light";
            if (well != null && !well.Done && well.InHall(p)) return "cit.obj.ascend";
            return null;
        }

        /// <summary>When the objective changes (or the player comes back into its room) the line fades in, holds,
        /// and fades away: a reminder, not a fixture.</summary>
        void UpdateObjective(Vector3 p, float dt)
        {
            string key = CurrentObjective(p);
            if (key != objectiveKey)
            {
                objectiveKey = key;
                if (!string.IsNullOrEmpty(key)) objectiveUntil = Time.time + objectiveHold;
            }
            bool show = !string.IsNullOrEmpty(objectiveKey) && Time.time < objectiveUntil;
            objectiveAlpha = Mathf.MoveTowards(objectiveAlpha, show ? 1f : 0f, dt / (show ? 1.4f : 2.6f));
        }

        /// <summary>Shown objective (key and opacity), for tests.</summary>
        public (string key, float alpha) ObjectiveShown => (objectiveKey, objectiveAlpha);

        static string Spaced(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length * 3);
            // Letters a space apart, words three apart (plain spaces: every VANTH font has them).
            foreach (char ch in s)
            {
                if (ch == ' ') { sb.Append("  "); continue; }
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(ch);
            }
            return sb.ToString();
        }

        public void Say(string text, float seconds)
        {
            message = text; messageUntil = Time.time + seconds;
        }

        IEnumerator EndStage()
        {
            if (Ended) yield break;
            Ended = true;
            CitadelSave.Add(CitadelSave.Flag.StageDone);
            if (input) input.enabled = false;
            for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime) { endAlpha = t / 3f; yield return null; }
            endAlpha = 1f;
            yield return new WaitForSeconds(1.2f);
            endLines = 1; yield return new WaitForSeconds(3.6f);
            endLines = 2; yield return new WaitForSeconds(3.6f);
            endLines = 3; yield return new WaitForSeconds(4.5f);
            string target = Application.CanStreamedLevelBeLoaded(nextScene) ? nextScene : titleScene;
            if (GameFlow.Instance) GameFlow.Instance.TravelTo(target);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(target);
        }

        // ------------------------------------------------------------------ HUD
        GUIStyle sMsg, sSmall, sTitle, sEnd, sObjective; float styledScale; Language styledLang = (Language)(-1);
        static Texture2D[] glyphs; static Texture2D band;

        void Styles(float s)
        {
            if (sMsg != null && Mathf.Approximately(s, styledScale) && styledLang == Loc.Current) return;
            styledScale = s; styledLang = Loc.Current;
            bool ka = Loc.IsGeorgian;
            Font display = VanthType.Get(VanthType.Kind.Display), text = VanthType.Get(VanthType.Kind.Text);
            sMsg = new GUIStyle(GUI.skin.label) { font = text, fontSize = Mathf.RoundToInt((ka ? 26 : 29) * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = ka ? FontStyle.Normal : FontStyle.Italic };
            sSmall = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter };
            sTitle = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt(40 * s), alignment = TextAnchor.MiddleCenter };
            sEnd = new GUIStyle(sMsg) { fontSize = Mathf.RoundToInt((ka ? 24 : 27) * s) };
            sObjective = new GUIStyle(GUI.skin.label) { font = display, fontSize = Mathf.RoundToInt((ka ? 17 : 16) * s), alignment = TextAnchor.MiddleCenter };
        }

        static Texture2D Glyph(int kind)
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, d;
                    if (kind == 0) { float a = Mathf.Max(Mathf.Abs(u) * 0.866f + v * 0.5f, -v); d = a - 0.42f; }   // triangle
                    else if (kind == 1) d = Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.62f) - 0.2f;                       // ring
                    else d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) - 0.62f;                                             // square
                    float a2 = Mathf.Clamp01(0.5f - d * n * 0.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a2));
                }
            t.Apply();
            return t;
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

        void OnGUI()
        {
            float w = Screen.width, h = Screen.height, s = h / 1080f;
            Styles(s);
            GUI.depth = -60;
            var flow = GameFlow.Instance;
            bool hud = flow == null || !flow.HideHud;

            if (hud && !Ended)
            {
                // The light, only while it burns: one thin amber line low in the frame.
                if (lightRun != null && lightRun.Burning)
                {
                    float f = lightRun.Fraction, lw = 360f * s;
                    Rect(new Rect((w - lw) * 0.5f, h - 70f * s, lw, Mathf.Max(1f, s)), new Color(1f, 1f, 1f, 0.12f));
                    float gutter = f < 0.25f ? 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 9f, 0f) : 1f;
                    Rect(new Rect((w - lw * f) * 0.5f, h - 70.5f * s, lw * f, Mathf.Max(1f, 2f * s)), new Color(amberColor.r, amberColor.g, amberColor.b, 0.9f * gutter));
                }

                // The shapes carried (only once one has been found; set shapes stay as faint outlines).
                bool any = false; for (int k = 0; k < 3; k++) any |= Held[k] || IsSet[k];
                if (any && !AllSet)
                {
                    if (glyphs == null) glyphs = new[] { Glyph(0), Glyph(1), Glyph(2) };
                    float g = 18f * s, gap = 16f * s, x0 = w * 0.5f - (3 * g + 2 * gap) * 0.5f, y0 = h - 104f * s;
                    for (int k = 0; k < 3; k++)
                    {
                        Color c = Held[k] ? new Color(amberColor.r, amberColor.g, amberColor.b, 0.55f + 0.4f * glyphFlash)
                                 : IsSet[k] ? new Color(pale.r, pale.g, pale.b, 0.22f) : new Color(pale.r, pale.g, pale.b, 0.07f);
                        var o = GUI.color; GUI.color = c; GUI.DrawTexture(new Rect(x0 + k * (g + gap), y0, g, g), glyphs[k]); GUI.color = o;
                    }
                }

                // What the eye rests on: a small mark under the centre, and its verb.
                var focus = interactor != null ? interactor.Focus : null;
                if (focus != null && !Revealing)
                {
                    float y = h * 0.5f + 34f * s;
                    Rect(new Rect(w * 0.5f - 3f * s, y, 6f * s, 6f * s), new Color(pale.r, pale.g, pale.b, 0.8f));
                    string verb = Loc.T(focus.Verb);
                    Label(new Rect(w * 0.5f - 300f * s, y + 10f * s, 600f * s, 26f * s), (Loc.IsGeorgian ? verb : verb.ToUpperInvariant()) + "   ·   E", sSmall, new Color(pale.r, pale.g, pale.b, 0.7f));
                }
            }

            // The objective: a quiet line of spaced capitals high in the frame, with a short rule under it.
            if (hud && objectiveAlpha > 0.003f && !string.IsNullOrEmpty(objectiveKey))
            {
                float a = Mathf.SmoothStep(0f, 1f, objectiveAlpha);
                string text = Loc.T(objectiveKey);
                text = Loc.IsGeorgian ? text : Spaced(text.ToUpperInvariant());
                float y = h * 0.085f;
                Label(new Rect(w * 0.2f, y, w * 0.6f, 30f * s), text, sObjective, new Color(pale.r, pale.g, pale.b, 0.78f * a));
                float rw = Mathf.Lerp(24f, 64f, a) * s;
                Rect(new Rect(w * 0.5f - rw * 0.5f, y + 34f * s, rw, Mathf.Max(1f, s)), new Color(amberColor.r, amberColor.g, amberColor.b, 0.55f * a));
            }

            // A line of text, low in the frame.
            if (messageAlpha > 0.003f && !string.IsNullOrEmpty(message))
            {
                float bh = 90f * s, by = h * 0.72f;
                if (band == null) band = BandTex();
                var o = GUI.color; GUI.color = new Color(1f, 1f, 1f, messageAlpha * 0.5f);
                GUI.DrawTexture(new Rect(w * 0.12f, by - bh * 0.5f, w * 0.76f, bh), band); GUI.color = o;
                Label(new Rect(w * 0.15f, by - bh * 0.5f, w * 0.7f, bh), message, sMsg, new Color(pale.r, pale.g, pale.b, 0.95f * messageAlpha));
            }

            // The end of the stage.
            if (endAlpha > 0f)
            {
                Rect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, endAlpha));
                if (endLines >= 1) Label(new Rect(0, h * 0.38f, w, 60f * s), Loc.T("cit.end.title"), sTitle, new Color(pale.r, pale.g, pale.b, 0.9f));
                if (endLines >= 1) Rect(new Rect(w * 0.5f - 60f * s, h * 0.38f + 66f * s, 120f * s, Mathf.Max(1f, 1.2f * s)), new Color(amberColor.r, amberColor.g, amberColor.b, 0.8f));
                if (endLines >= 2) Label(new Rect(w * 0.2f, h * 0.52f, w * 0.6f, 50f * s), Loc.T("cit.end.0"), sEnd, new Color(pale.r, pale.g, pale.b, 0.85f));
                if (endLines >= 3) Label(new Rect(w * 0.2f, h * 0.58f, w * 0.6f, 50f * s), Loc.T(Application.CanStreamedLevelBeLoaded(nextScene) ? "cit.end.1.open" : "cit.end.1"), sEnd, new Color(amberColor.r, amberColor.g, amberColor.b, 0.7f));
            }
        }

        static Texture2D BandTex()
        {
            var t = new Texture2D(64, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int j = 0; j < 32; j++)
                for (int i = 0; i < 64; i++)
                {
                    float u = Mathf.Abs(i / 63f * 2f - 1f), v = Mathf.Abs(j / 31f * 2f - 1f);
                    t.SetPixel(i, j, new Color(0f, 0f, 0f, (1f - u * u) * (1f - v * v)));
                }
            t.Apply();
            return t;
        }
    }
}
