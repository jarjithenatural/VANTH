using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;
using Vanth.Flow;

namespace Vanth.Relay
{
    /// <summary>
    /// THE RELAY: the core loop of VANTH.
    /// The soul carries an amber light from one beacon (vessel) to the next. The light burns down while you
    /// move; reach the next beacon before it goes out and the beacon is lit, the next one wakes, and the
    /// light is renewed. If it goes out (or you fall) you return to the last lit beacon and try that leg
    /// again. Each leg is graded by time (Radiant / Bright / Dim) and personal bests are saved.
    /// Hidden Echoes lengthen the light and tell the story. Lighting the last beacon ends the passage.
    /// This component stays disabled until GameFlow starts play (menu and intro come first).
    /// </summary>
    [DefaultExecutionOrder(-30)] // after CheckpointManager (-40)
    public class RelayRun : MonoBehaviour
    {
        [Serializable]
        public struct Hint
        {
            public Vector3 centre;
            public Vector3 size;
            [Tooltip("Localization key (Loc), e.g. hint.0")]
            [TextArea] public string text;
        }

        [Header("References")]
        public PlayerMovement player;
        public PlayerInputReader input;
        public CheckpointManager checkpoints;
        public Vessel[] vessels;
        public Echo[] echoes;
        public Light emberLight;
        public Volume postVolume;
        public Transform finaleMonolith;
        public Renderer[] finaleSeams;
        [Tooltip("The sealed gate seams of the distant citadel: they answer at the end of the passage.")]
        public Renderer[] citadelSeams;

        [Header("Amber light")]
        [Tooltip("Light life (s) for leg i: from beacon i to beacon i+1.")]
        public float[] legLife = { 50f, 26f, 52f, 56f, 30f, 90f, 120f, 75f };
        [Tooltip("Radiant (best grade) time for leg i.")]
        public float[] legRadiant = { 26f, 10f, 23f, 20f, 5.5f, 13f, 33f, 19f };
        [Tooltip("Each echo found adds this fraction to every leg's light.")]
        public float echoLifeBonus = 0.05f;
        [Tooltip("Below this fraction the world starts losing its colour.")]
        public float lowEmber = 0.35f;

        [Header("Hints (shown once per run when entered)")]
        public Hint[] hints;

        [Tooltip("The beacon beside the monolith: lighting it lowers the monolith and wakes the citadel's seam (the passage goes on).")]
        public int sanctumVessel = 4;

        [Tooltip("Beacon the passage starts from (set by GameFlow for Continue).")]
        public int startLeg;

        public const string ProgressKey = "VANTH.Progress.Leg";
        /// <summary>The last lit beacon of an unfinished passage, or 0 if there is nothing to continue.</summary>
        public static int SavedLeg => PlayerPrefs.GetInt(ProgressKey, 0);

        // ---- state (read by RelayHUD) ----
        public int Leg { get; private set; }            // index of the last lit beacon
        public float Ember { get; private set; }
        public float EmberMax { get; private set; }
        public float EmberFraction => EmberMax > 0f ? Mathf.Clamp01(Ember / EmberMax) : 1f;
        public bool Burning { get; private set; }
        public bool Finished { get; private set; }
        public bool ShowResults { get; private set; }
        Vector3 resultsAnchor;
        public float LegTime { get; private set; }
        public float RunTime { get; private set; }
        public int EchoesFound { get { int n = 0; if (echoes != null) foreach (var e in echoes) if (e != null && e.Collected) n++; return n; } }
        public int EchoCount => echoes != null ? echoes.Length : 0;
        public float[] LegTimes { get; private set; }
        /// <summary>Grade per leg: 0 radiant, 1 bright, 2 dim, -1 not carried.</summary>
        public int[] LegGradeIndex { get; private set; }
        public string[] LegGrades { get { var s = new string[LegGradeIndex.Length]; for (int i = 0; i < s.Length; i++) s[i] = GradeName(LegGradeIndex[i]); return s; } }
        public float[] LegBests { get; private set; }
        public float BestRun { get; private set; }
        public bool NewBestRun { get; private set; }

        public string Message { get; private set; } = "";
        public string SubMessage { get; private set; } = "";
        public float MessageAlpha => Mathf.Clamp01(Mathf.Min((Time.time - messageStart) / 0.4f, (messageEnd - Time.time) / 0.8f));

        float messageStart, messageEnd = -1f;
        Vector3 lastCentre;
        readonly HashSet<int> shownHints = new HashSet<int>();
        ColorAdjustments colorAdj;
        Vignette vignette;
        float baseSaturation, baseVignette, baseEmberRange;

        public static string GradeName(int g) => g < 0 ? "" : Loc.T($"grade.{Mathf.Clamp(g, 0, 2)}");
        public static string VesselName(int i) => Loc.T($"vessel.{i}");

        void Start()
        {
            int legs = Mathf.Max(0, vessels.Length - 1);
            LegTimes = new float[legs];
            LegGradeIndex = new int[legs];
            for (int i = 0; i < legs; i++) LegGradeIndex[i] = -1;
            LegBests = new float[legs];
            for (int i = 0; i < legs; i++) LegBests[i] = PlayerPrefs.GetFloat($"VANTH.BestLeg.{i}", 0f);
            BestRun = PlayerPrefs.GetFloat("VANTH.BestRun", 0f);

            if (checkpoints != null)
            {
                checkpoints.CheckpointActivated += OnCheckpoint;
                checkpoints.Respawned += OnRespawned;
            }

            if (postVolume != null)
            {
                var profile = postVolume.profile; // runtime instance: never edits the asset
                profile.TryGet(out colorAdj);
                profile.TryGet(out vignette);
                if (colorAdj != null) baseSaturation = colorAdj.saturation.value;
                if (vignette != null) baseVignette = vignette.intensity.value;
            }
            if (emberLight != null) baseEmberRange = emberLight.range;

            Leg = Mathf.Clamp(startLeg, 0, vessels.Length - 2);
            for (int i = 0; i < vessels.Length; i++)
                vessels[i].SetState(i <= Leg ? Vessel.State.Lit : i == Leg + 1 ? Vessel.State.Target : Vessel.State.Dormant);
            if (Leg > 0 && checkpoints != null) checkpoints.ResumeFrom(Leg);
            if (Leg >= sanctumVessel) SanctumMoment(instant: true); // resumed past the Sanctum: the world stays as it was left
            ResetEmber();
            lastCentre = Centre();
            StartCoroutine(FirstPrompt());
        }

        void OnDestroy()
        {
            if (checkpoints != null)
            {
                checkpoints.CheckpointActivated -= OnCheckpoint;
                checkpoints.Respawned -= OnRespawned;
            }
        }

        Vector3 Centre() => player.SimulatedPosition + Vector3.up * 0.9f;

        float LifeFor(int leg) => legLife[Mathf.Clamp(leg, 0, legLife.Length - 1)] * (1f + echoLifeBonus * EchoesFound);

        void ResetEmber()
        {
            EmberMax = LifeFor(Leg);
            Ember = EmberMax;
            Burning = false;
            LegTime = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 centre = Centre();
            DetectEchoes(lastCentre, centre);
            DetectHints(centre);
            lastCentre = centre;

            if (!Finished)
            {
                // The clock starts the moment you move: standing at a beacon to look around is free.
                if (!Burning && player.HorizontalSpeed > 1.5f) Burning = true;
                if (Burning)
                {
                    Ember -= dt;
                    LegTime += dt;
                    RunTime += dt;
                    if (Ember <= 0f)
                    {
                        Ember = 0f;
                        Burning = false;
                        Say(Loc.T("msg.gone"), Loc.T("msg.gone.sub"));
                        if (VanthAudio.Instance) VanthAudio.Instance.Gone();
                        checkpoints.Respawn();
                    }
                }
            }
            // The results fold away once you walk off: the world stays open to explore.
            if (ShowResults && (player.SimulatedPosition - resultsAnchor).sqrMagnitude > 10f * 10f) ShowResults = false;
            UpdateAtmosphere();
        }

        // ---- feedback: the world drains of colour as the amber light dies ----
        void UpdateAtmosphere()
        {
            float f = Finished ? 1f : EmberFraction;
            float low = Mathf.Clamp01(f / lowEmber); // 1 = healthy, 0 = dead
            float t = Time.time;
            if (emberLight != null)
            {
                float flicker = 0.85f + 0.15f * Mathf.PerlinNoise(t * 7f, 0.3f);
                if (f < 0.15f) flicker *= 0.6f + 0.4f * Mathf.PerlinNoise(t * 23f, 1.7f); // guttering
                emberLight.intensity = Mathf.Lerp(0.25f, 2.4f, f) * flicker;
                emberLight.range = baseEmberRange * Mathf.Lerp(0.5f, 1f, f);
            }
            if (colorAdj != null) colorAdj.saturation.value = Mathf.Lerp(-85f, baseSaturation, low);
            if (vignette != null) vignette.intensity.value = Mathf.Lerp(0.48f, baseVignette, low);
            if (VanthAudio.Instance) VanthAudio.Instance.SetDanger(1f - Mathf.Clamp01(f / 0.5f));
        }

        // ---- beacons ----
        void OnCheckpoint(Checkpoint c)
        {
            if (Finished) return;
            int k = c.index;
            if (k <= Leg || k >= vessels.Length) return;

            int leg = k - 1;
            float time = LegTime;
            float frac = EmberFraction;
            int grade = time <= legRadiant[Mathf.Clamp(leg, 0, legRadiant.Length - 1)] ? 0 : frac >= 0.3f ? 1 : 2;
            LegTimes[leg] = time;
            LegGradeIndex[leg] = grade;
            bool best = LegBests[leg] <= 0f || time < LegBests[leg];
            if (best)
            {
                LegBests[leg] = time;
                PlayerPrefs.SetFloat($"VANTH.BestLeg.{leg}", time);
            }

            for (int i = Leg + 1; i <= k; i++) vessels[i].SetState(Vessel.State.Lit);
            bool passedSanctum = Leg < sanctumVessel && k >= sanctumVessel;
            Leg = k;
            if (VanthAudio.Instance) VanthAudio.Instance.Chime();

            string sub = $"{FormatTime(time)}   ·   {GradeName(grade)}" + (best ? $"   ·   {Loc.T("msg.newbest")}" : $"   ·   {Loc.F("msg.best", FormatTime(LegBests[leg]))}");
            string lit = Loc.F("msg.lit", VesselName(k));
            if (k == vessels.Length - 1)
            {
                Finish();
                Say(lit, sub);
                return;
            }
            if (passedSanctum) SanctumMoment(instant: false);
            PlayerPrefs.SetInt(ProgressKey, k); // Continue resumes from here
            PlayerPrefs.Save();
            vessels[k + 1].SetState(Vessel.State.Target);
            bool wasBurning = Burning;
            ResetEmber();
            Burning = wasBurning && !passedSanctum; // keep momentum: the next leg's clock runs straight on (but the Sanctum is a pause: watch it)
            Say(lit, sub);
        }

        void OnRespawned()
        {
            if (Finished)
            {
                // After the ending, R walks the passage again (straight into play, no menu).
                // A fall, or the seal turning you back from the keep, just returns you to the gate.
                if (checkpoints != null && !checkpoints.RespawnRequested) return;
                GameFlow.QuickStartNextLoad = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
                return;
            }
            RunTime -= LegTime; // a failed attempt doesn't count toward the run
            ResetEmber();
        }

        // ---- echoes ----
        void DetectEchoes(Vector3 from, Vector3 to)
        {
            if (echoes == null) return;
            foreach (var e in echoes)
            {
                if (e == null || e.Collected) continue;
                if (DistanceToSegment(e.transform.position, from, to) > e.radius) continue;
                e.Collect();
                float bonus = echoLifeBonus * EchoesFound * 100f;
                string q = Loc.IsGeorgian ? $"„{Loc.T($"echo.{e.id}")}“" : $"“{Loc.T($"echo.{e.id}")}”";
                Say(q, Loc.F("msg.echo.sub", EchoesFound, EchoCount, bonus.ToString("0")), 7f);
                if (VanthAudio.Instance) VanthAudio.Instance.Shimmer();
                // A found echo also strengthens the light you are carrying right now.
                float newMax = LifeFor(Leg);
                Ember += newMax - EmberMax;
                EmberMax = newMax;
            }
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-8f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return Vector3.Distance(p, a + ab * t);
        }

        void DetectHints(Vector3 centre)
        {
            if (hints == null || Finished) return;
            for (int i = 0; i < hints.Length; i++)
            {
                if (shownHints.Contains(i)) continue;
                if (!new Bounds(hints[i].centre, hints[i].size).Contains(centre)) continue;
                shownHints.Add(i);
                if (Time.time > messageEnd - 1.5f) Say("", Loc.T(hints[i].text), 4.5f);
            }
        }

        // ---- ending ----
        void Finish()
        {
            Finished = true;
            Burning = false;
            BestRun = PlayerPrefs.GetFloat("VANTH.BestRun", 0f);
            // A run only counts as a record if every leg was carried (a skipped or resumed leg is untimed).
            bool wholeRun = true;
            foreach (var lt in LegTimes) if (lt <= 0f) wholeRun = false;
            NewBestRun = wholeRun && (BestRun <= 0f || RunTime < BestRun);
            if (NewBestRun)
            {
                BestRun = RunTime;
                PlayerPrefs.SetFloat("VANTH.BestRun", RunTime);
            }
            PlayerPrefs.SetInt("VANTH.Runs", PlayerPrefs.GetInt("VANTH.Runs", 0) + 1);
            PlayerPrefs.DeleteKey(ProgressKey); // nothing left to continue
            PlayerPrefs.Save();
            foreach (var v in vessels) v.SetState(Vessel.State.Lit);
            StartCoroutine(Ending());
        }

        // ---- the Sanctum: the monolith takes the light, the citadel answers, and the way to it opens ----
        bool sanctumDone;
        static readonly Color SeamDim = new Color(3.6f, 1.45f, 0.4f), SeamAwake = new Color(10f, 4.2f, 1.2f), SeamFlare = new Color(16f, 7f, 2f);

        void SanctumMoment(bool instant)
        {
            if (sanctumDone) return;
            sanctumDone = true;
            if (finaleMonolith != null)
            {
                foreach (var b in finaleMonolith.GetComponentsInChildren<Behaviour>())
                    if (b.GetType().Name == "SlowFloat") b.enabled = false;
            }
            if (instant)
            {
                if (finaleMonolith != null) finaleMonolith.position += Vector3.down * 46f;
                StartCoroutine(Glow(finaleSeams, 0f, 0.01f, new Color(4.2f, 1.9f, 0.6f) * 1.5f, new Color(4.2f, 1.9f, 0.6f) * 1.5f));
                StartCoroutine(Glow(citadelSeams, 0f, 0.01f, SeamAwake, SeamAwake));
                return;
            }
            StartCoroutine(SanctumLines());
        }

        IEnumerator SanctumLines()
        {
            if (finaleMonolith != null) StartCoroutine(LowerMonolith(finaleMonolith, 46f, 16f));
            StartCoroutine(Glow(citadelSeams, 6f, 9f, SeamDim, SeamAwake));
            yield return new WaitForSeconds(4.2f);
            Say(Loc.T("end.0"), "", 5f);
            yield return new WaitForSeconds(5.6f);
            Say(Loc.T("end.1"), Loc.T("obj.citadel"), 5.5f);
        }

        IEnumerator Ending()
        {
            if (!sanctumDone) SanctumMoment(instant: true);
            yield return new WaitForSeconds(4f);
            // At the sealed gate: the seam flares under your hand.
            StartCoroutine(Glow(citadelSeams, 0f, 6f, SeamAwake, SeamFlare));
            bool all = EchoesFound >= EchoCount && EchoCount > 0;
            var lines = new List<string> { Loc.T("end.4"), Loc.T("end.2"), Loc.T("end.3") };
            lines.Add(all ? Loc.T("end.all") : Loc.F("end.missing", EchoCount - EchoesFound));
            foreach (var l in lines)
            {
                Say(l, "", 5.5f);
                yield return new WaitForSeconds(6.2f);
            }
            ShowResults = true;
            resultsAnchor = player.SimulatedPosition;
        }

        IEnumerator LowerMonolith(Transform m, float drop, float duration)
        {
            Vector3 a = m.position, b = a + Vector3.down * drop;
            StartCoroutine(Glow(finaleSeams, 0f, duration, new Color(0.04f, 0.035f, 0.03f), new Color(4.2f, 1.9f, 0.6f) * 1.5f));
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                m.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
        }

        static IEnumerator Glow(Renderer[] rs, float delay, float duration, Color from, Color to)
        {
            if (rs == null || rs.Length == 0) yield break;
            if (delay > 0f) yield return new WaitForSeconds(delay);
            var block = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor"); // unlit HDR material
            for (float t = 0f; t <= duration; t += Time.deltaTime)
            {
                Color c = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration));
                foreach (var r in rs)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(block);
                    block.SetColor(baseColor, c);
                    r.SetPropertyBlock(block);
                }
                yield return null;
            }
        }

        IEnumerator FirstPrompt()
        {
            yield return new WaitForSeconds(1.2f);
            if (Leg == 0) Say("", Loc.T("msg.first"), 6f);
            else Say(VesselName(Leg), Loc.T("msg.first"), 5f);
        }

        public void Say(string message, string sub, float duration = 4f)
        {
            Message = message;
            SubMessage = sub;
            messageStart = Time.time;
            messageEnd = Time.time + duration;
        }

        public static string FormatTime(float s)
        {
            if (s <= 0f) return "--:--.-";
            int m = (int)(s / 60f);
            return $"{m:00}:{s - m * 60f:00.0}";
        }
    }
}
