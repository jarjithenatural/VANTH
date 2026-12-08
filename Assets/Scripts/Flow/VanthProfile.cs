using System.Text;
using UnityEngine;

namespace Vanth.Flow
{
    /// <summary>
    /// The player's answers to the opening questionnaire and the three hidden measures they produce.
    /// Saved locally in PlayerPrefs, so they survive between sessions. Nothing here is ever shown to the
    /// player; other systems may read it (e.g. to colour a line of dialogue, an echo, an ending).
    ///
    /// Curiosity, Regret and Fear are normalized to 0..1: the sum of the chosen answers' weights divided by
    /// the largest sum the question set allows. The raw sums are kept too.
    /// </summary>
    public static class VanthProfile
    {
        const string P = "VANTH.Profile.";
        public const string DoneKey = P + "Done";

        public static bool Completed => PlayerPrefs.GetInt(DoneKey, 0) == 1;
        public static float Curiosity => PlayerPrefs.GetFloat(P + "Curiosity", 0f);
        public static float Regret => PlayerPrefs.GetFloat(P + "Regret", 0f);
        public static float Fear => PlayerPrefs.GetFloat(P + "Fear", 0f);
        public static float CuriosityRaw => PlayerPrefs.GetFloat(P + "CuriosityRaw", 0f);
        public static float RegretRaw => PlayerPrefs.GetFloat(P + "RegretRaw", 0f);
        public static float FearRaw => PlayerPrefs.GetFloat(P + "FearRaw", 0f);
        /// <summary>"id=answerIndex;id=answerIndex;..." in question order.</summary>
        public static string Answers => PlayerPrefs.GetString(P + "Answers", "");

        /// <summary>The answer index chosen for a question id, or -1.</summary>
        public static int AnswerFor(string id)
        {
            foreach (var pair in Answers.Split(';'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0 && pair.Substring(0, eq) == id && int.TryParse(pair.Substring(eq + 1), out int v)) return v;
            }
            return -1;
        }

        /// <summary>Sums the weights of the chosen answers (picks[i] indexes questions[i].answers).</summary>
        public static void Score(QuestionSet set, int[] picks, out Vector3 raw, out Vector3 normalized)
        {
            raw = Vector3.zero; Vector3 max = Vector3.zero;
            for (int i = 0; i < set.questions.Length; i++)
            {
                var q = set.questions[i];
                Vector3 best = Vector3.zero;
                foreach (var a in q.answers)
                    if (a != null) best = Vector3.Max(best, new Vector3(a.curiosity, a.regret, a.fear));
                max += best;
                int k = picks != null && i < picks.Length ? picks[i] : -1;
                if (k >= 0 && k < q.answers.Length && q.answers[k] != null)
                    raw += new Vector3(q.answers[k].curiosity, q.answers[k].regret, q.answers[k].fear);
            }
            normalized = new Vector3(max.x > 0 ? raw.x / max.x : 0f, max.y > 0 ? raw.y / max.y : 0f, max.z > 0 ? raw.z / max.z : 0f);
        }

        public static void Save(QuestionSet set, int[] picks)
        {
            Score(set, picks, out var raw, out var n);
            var sb = new StringBuilder();
            for (int i = 0; i < set.questions.Length; i++)
            {
                if (i > 0) sb.Append(';');
                string id = string.IsNullOrEmpty(set.questions[i].id) ? "q" + i : set.questions[i].id;
                sb.Append(id).Append('=').Append(picks != null && i < picks.Length ? picks[i] : -1);
            }
            PlayerPrefs.SetString(P + "Answers", sb.ToString());
            PlayerPrefs.SetFloat(P + "Curiosity", n.x);
            PlayerPrefs.SetFloat(P + "Regret", n.y);
            PlayerPrefs.SetFloat(P + "Fear", n.z);
            PlayerPrefs.SetFloat(P + "CuriosityRaw", raw.x);
            PlayerPrefs.SetFloat(P + "RegretRaw", raw.y);
            PlayerPrefs.SetFloat(P + "FearRaw", raw.z);
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            foreach (var k in new[] { "Answers", "Curiosity", "Regret", "Fear", "CuriosityRaw", "RegretRaw", "FearRaw", "Done" })
                PlayerPrefs.DeleteKey(P + k);
            PlayerPrefs.Save();
        }
    }
}
