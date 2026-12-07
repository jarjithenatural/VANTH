using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Parkour.Player;
using Vanth.Checkpoints;

namespace Vanth.Relay
{
    /// <summary>
    /// THE RELAY: the core loop of VANTH.
    /// You carry an ember from one vessel (beacon) to the next. The ember burns down while you move;
    /// reach the next vessel before it goes out and the vessel is lit, the next one wakes, and you get a
    /// fresh ember. If it goes out (or you fall) you return to the last lit vessel and try that leg again.
    /// Each leg is graded by time (Radiant / Bright / Dim) and personal bests are saved.
    /// Hidden Echoes lengthen the ember and tell the story. Lighting the last vessel ends the run.
    /// </summary>
    [DefaultExecutionOrder(-30)] // after CheckpointManager (-40)
    public class RelayRun : MonoBehaviour
    {
        [Serializable]
        public struct Hint
        {
            public Vector3 centre;
            public Vector3 size;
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

        [Header("Ember")]
        [Tooltip("Ember life (s) for leg i: from vessel i to vessel i+1.")]
        public float[] legLife = { 50f, 26f, 52f, 56f };
        [Tooltip("Radiant (best grade) time for leg i.")]
        public float[] legRadiant = { 26f, 10f, 23f, 20f };
        [Tooltip("Each echo found adds this fraction to every ember's life.")]
        public float echoLifeBonus = 0.05f;
        [Tooltip("Below this fraction the world starts losing its colour.")]
        public float lowEmber = 0.35f;

        [Header("Hints (shown once per run when entered)")]
        public Hint[] hints;

        // ---- state (read by RelayHUD) ----
        public int Leg { get; private set; }            // index of the last lit vessel
        public float Ember { get; private set; }
        public float EmberMax { get; private set; }
        public float EmberFraction => EmberMax > 0f ? Mathf.Clamp01(Ember / EmberMax) : 0f;
        public bool Burning { get; private set; }
        public bool Finished { get; private set; }
        public bool ShowResults { get; private set; }
        Vector3 resultsAnchor;
        public float LegTime { get; private set; }
        public float RunTime { get; private set; }
        public int EchoesFound { get { int n = 0; foreach (var e in echoes) if (e != null && e.Collected) n++; return n; } }
        public int EchoCount => echoes != null ? echoes.Length : 0;
        public float[] LegTimes { get; private set; }
        public string[] LegGrades { get; private set; }
        public float[] LegBests { get; private set; }
        public float BestRun { get; private set; }
        public bool NewBestRun { get; private set; }

        public string Message { get; private set; } = "";
        public string SubMessage { get; private set; } = "";
        public float MessageAlpha => Mathf.Clamp01(Mathf.Min((Time.time - messageStart) / 0.4f, (messageEnd - Time.time) / 0.8f));
        public float TitleAlpha { get; private set; }

        float messageStart, messageEnd = -1f;
        Vector3 lastCentre;
        readonly HashSet<int> shownHints = new HashSet<int>();
        ColorAdjustments colorAdj;
        Vignette vignette;
        float baseSaturation, baseVignette, baseEmberRange;

        public static readonly string[] Grades = { "RADIANT", "BRIGHT", "DIM" };

        void Start()
        {
            int legs = Mathf.Max(0, vessels.Length - 1);
            LegTimes = new float[legs];
            LegGrades = new string[legs];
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

            Leg = 0;
            for (int i = 0; i < vessels.Length; i++)
                vessels[i].SetState(i == 0 ? Vessel.State.Lit : i == 1 ? Vessel.State.Target : Vessel.State.Dormant);
            ResetEmber();
            lastCentre = Centre();
            StartCoroutine(TitleCard());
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
                // The clock starts the moment you move: standing at a vessel to look around is free.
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
                        Say("THE LIGHT IS GONE", "returning to the last vessel");
                        checkpoints.Respawn();
                    }
                }
            }
            // The results fold away once you walk off: the city stays open to explore after the relay.
            if (ShowResults && (player.SimulatedPosition - resultsAnchor).sqrMagnitude > 10f * 10f) ShowResults = false;
            UpdateAtmosphere();
        }

        // ---- ember feedback: the world drains of colour as the ember dies ----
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
        }

        // ---- vessels ----
        void OnCheckpoint(Checkpoint c)
        {
            if (Finished) return;
            int k = c.index;
            if (k <= Leg || k >= vessels.Length) return;

            int leg = k - 1;
            float time = LegTime;
            float frac = EmberFraction;
            string grade = time <= legRadiant[Mathf.Clamp(leg, 0, legRadiant.Length - 1)] ? Grades[0] : frac >= 0.3f ? Grades[1] : Grades[2];
            LegTimes[leg] = time;
            LegGrades[leg] = grade;
            bool best = LegBests[leg] <= 0f || time < LegBests[leg];
            if (best)
            {
                LegBests[leg] = time;
                PlayerPrefs.SetFloat($"VANTH.BestLeg.{leg}", time);
                PlayerPrefs.Save();
            }

            for (int i = Leg + 1; i <= k; i++) vessels[i].SetState(Vessel.State.Lit);
            Leg = k;

            string sub = $"{FormatTime(time)}   ·   {grade}" + (best ? "   ·   NEW BEST" : $"   ·   best {FormatTime(LegBests[leg])}");
            if (k == vessels.Length - 1)
            {
                Finish();
                Say($"{vessels[k].displayName} IS LIT", sub);
                return;
            }
            vessels[k + 1].SetState(Vessel.State.Target);
            bool wasBurning = Burning;
            ResetEmber();
            Burning = wasBurning; // keep momentum: the next leg's clock runs straight on
            Say($"{vessels[k].displayName} IS LIT", sub);
        }

        void OnRespawned()
        {
            if (Finished)
            {
                // After the ending, R begins a new run.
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
                Say($"“{e.inscription}”", $"ECHO {EchoesFound} / {EchoCount}   ·   the ember now burns {bonus:0}% longer", 7f);
                // A found echo also strengthens the ember you are carrying right now.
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
                if (Time.time > messageEnd - 1.5f) Say("", hints[i].text, 4.5f);
            }
        }

        // ---- ending ----
        void Finish()
        {
            Finished = true;
            Burning = false;
            BestRun = PlayerPrefs.GetFloat("VANTH.BestRun", 0f);
            // A run only counts as a record if every leg was carried (a skipped vessel leaves its leg untimed).
            bool wholeRun = true;
            foreach (var lt in LegTimes) if (lt <= 0f) wholeRun = false;
            NewBestRun = wholeRun && (BestRun <= 0f || RunTime < BestRun);
            if (NewBestRun)
            {
                BestRun = RunTime;
                PlayerPrefs.SetFloat("VANTH.BestRun", RunTime);
            }
            PlayerPrefs.SetInt("VANTH.Runs", PlayerPrefs.GetInt("VANTH.Runs", 0) + 1);
            PlayerPrefs.Save();
            foreach (var v in vessels) v.SetState(Vessel.State.Lit);
            StartCoroutine(Ending());
        }

        IEnumerator Ending()
        {
            yield return new WaitForSeconds(4f);
            // The monolith comes down to receive the light.
            if (finaleMonolith != null)
            {
                foreach (var b in finaleMonolith.GetComponentsInChildren<Behaviour>())
                    if (b.GetType().Name == "SlowFloat") b.enabled = false;
                StartCoroutine(LowerMonolith(finaleMonolith, 46f, 16f));
            }
            bool all = EchoesFound >= EchoCount && EchoCount > 0;
            string[] lines = all
                ? new[]
                {
                    "The monolith takes the light.",
                    "Below the clouds, a city remembers itself for one more day.",
                    "The stone opens. Inside: a pedestal, and the print of two hands.",
                    "Your hands.",
                    "You were never carrying the light. It was carrying you."
                }
                : new[]
                {
                    "The monolith takes the light.",
                    "Below the clouds, a city remembers itself for one more day.",
                    "The ember will gutter again. Someone will have to carry it.",
                    $"{EchoCount - EchoesFound} echoes still wait in the stone."
                };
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
            var block = new MaterialPropertyBlock();
            int baseColor = Shader.PropertyToID("_BaseColor"); // unlit HDR material
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                m.position = Vector3.Lerp(a, b, k);
                if (finaleSeams != null)
                    foreach (var seam in finaleSeams)
                    {
                        if (seam == null) continue;
                        seam.GetPropertyBlock(block);
                        block.SetColor(baseColor, Color.Lerp(new Color(0.04f, 0.035f, 0.03f), new Color(4.2f, 1.9f, 0.6f) * 1.5f, k));
                        seam.SetPropertyBlock(block);
                    }
                yield return null;
            }
        }

        IEnumerator TitleCard()
        {
            for (float t = 0f; t < 6.5f; t += Time.deltaTime)
            {
                TitleAlpha = Mathf.Clamp01(Mathf.Min(t / 1.2f, (6.5f - t) / 1.5f));
                if (player.HorizontalSpeed > 4f && t < 5f) t = 5f; // get out of the way once moving
                yield return null;
            }
            TitleAlpha = 0f;
            Say("", "Carry the ember to the next column of light before it fades.", 5f);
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
