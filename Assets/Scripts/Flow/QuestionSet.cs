using System;
using UnityEngine;

namespace Vanth.Flow
{
    /// <summary>
    /// The content of the opening questionnaire: an ordered list of questions, each with its answers in
    /// English and Georgian. Every answer quietly moves three hidden measures (curiosity, regret, fear).
    /// Edit the asset in the Inspector: add, remove or reorder questions and answers, change the text or
    /// the weights. The questionnaire reads whatever is here; no code needs to change.
    /// The default content is written by VANTH ▸ Questionnaire ▸ Reset Content (Editor/QuestionSetSeed.cs).
    /// </summary>
    [CreateAssetMenu(fileName = "VANTH_Questions", menuName = "VANTH/Question Set")]
    public class QuestionSet : ScriptableObject
    {
        [Serializable]
        public class Answer
        {
            [TextArea(1, 3)] public string english;
            [TextArea(1, 3)] public string georgian;
            [Tooltip("Hidden weights. Never shown to the player.")]
            public float curiosity, regret, fear;

            public string Text(bool ka) => ka && !string.IsNullOrEmpty(georgian) ? georgian : english;
        }

        [Serializable]
        public class Question
        {
            [Tooltip("Stable identifier, used when saving which answer was chosen. Keep it when editing the text.")]
            public string id;
            [TextArea(2, 4)] public string english;
            [TextArea(2, 4)] public string georgian;
            public Answer[] answers = new Answer[3];

            public string Text(bool ka) => ka && !string.IsNullOrEmpty(georgian) ? georgian : english;
        }

        [Tooltip("Shown after the last answer, before the introduction.")]
        [TextArea(1, 3)] public string closingEnglish;
        [TextArea(1, 3)] public string closingGeorgian;

        public Question[] questions = new Question[0];

        public string Closing(bool ka) => ka && !string.IsNullOrEmpty(closingGeorgian) ? closingGeorgian : closingEnglish;

        /// <summary>True when there is at least one question with at least one answer.</summary>
        public bool IsUsable
        {
            get
            {
                if (questions == null || questions.Length == 0) return false;
                foreach (var q in questions) if (q == null || q.answers == null || q.answers.Length == 0) return false;
                return true;
            }
        }
    }
}
