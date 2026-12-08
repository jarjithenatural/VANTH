using System.IO;
using UnityEditor;
using UnityEngine;
using Vanth.Flow;

namespace Vanth.EditorTools
{
    /// <summary>
    /// Creates the questionnaire's content asset (Assets/Data/VANTH_Questions.asset) with VANTH's default
    /// questions. After that the asset is the source of truth: edit it in the Inspector. Rebuilding the
    /// map never overwrites it; only "Reset Content" does.
    /// Weights per answer: (curiosity, regret, fear). They are hidden from the player.
    /// </summary>
    public static class QuestionSetSeed
    {
        public const string AssetPath = "Assets/Data/VANTH_Questions.asset";

        /// <summary>The existing asset, or a new one with the default content.</summary>
        public static QuestionSet LoadOrCreate()
        {
            var set = AssetDatabase.LoadAssetAtPath<QuestionSet>(AssetPath);
            if (set != null) return set;
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            set = ScriptableObject.CreateInstance<QuestionSet>();
            Fill(set);
            AssetDatabase.CreateAsset(set, AssetPath);
            AssetDatabase.SaveAssets();
            return set;
        }

        [MenuItem("VANTH/Questionnaire/Select Content")]
        static void Select() { Selection.activeObject = LoadOrCreate(); EditorGUIUtility.PingObject(Selection.activeObject); }

        [MenuItem("VANTH/Questionnaire/Reset Content To Defaults")]
        static void Reset()
        {
            var set = LoadOrCreate();
            if (!EditorUtility.DisplayDialog("Reset questionnaire", "Replace every question and answer in " + AssetPath + " with the defaults?", "Reset", "Cancel")) return;
            Undo.RecordObject(set, "Reset questionnaire");
            Fill(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("VANTH/Questionnaire/Forget Saved Answers")]
        static void Forget() { VanthProfile.Clear(); Debug.Log("[VANTH] Saved questionnaire answers cleared: the questions will be asked on the next new passage."); }

        static QuestionSet.Answer A(string en, string ka, float curiosity, float regret, float fear)
            => new QuestionSet.Answer { english = en, georgian = ka, curiosity = curiosity, regret = regret, fear = fear };

        static QuestionSet.Question Q(string id, string en, string ka, params QuestionSet.Answer[] answers)
            => new QuestionSet.Question { id = id, english = en, georgian = ka, answers = answers };

        public static void Fill(QuestionSet set)
        {
            set.closingEnglish = "That is what remains.";
            set.closingGeorgian = "ეს არის ის, რაც დარჩა.";
            set.questions = new[]
            {
                Q("life", "Was it a good life?",
                          "კარგი ცხოვრება იყო?",
                    A("Good enough. I wanted to see more of it.", "საკმარისად. მეტის ნახვა მინდოდა.", 2, 0, 0),
                    A("No. Not the way it should have been.", "არა. ისე არ იყო, როგორც უნდა ყოფილიყო.", 0, 2, 0),
                    A("I was too careful to find out.", "ზედმეტად ფრთხილი ვიყავი, რომ გამეგო.", 0, 0, 2)),

                Q("death", "Do you remember how you died?",
                           "გახსოვს, როგორ მოკვდი?",
                    A("Yes. I would rather not.", "კი. ჯობს, არ გავიხსენო.", 0, 0, 2),
                    A("No. I want to.", "არა. მინდა, გავიგო.", 2, 0, 0),
                    A("Parts of it. Someone was there.", "ნაწილობრივ. ვიღაც იქ იყო.", 0, 2, 0)),

                Q("survive", "Something wanted you dead. What did you do?",
                             "რაღაცას შენი სიკვდილი სურდა. რა ქენი?",
                    A("Ran.", "გავიქეცი.", 0, 0, 2),
                    A("Turned to see what it was.", "მოვბრუნდი, რომ დამენახა, რა იყო.", 2, 0, 0),
                    A("Left someone behind to get away.", "ვიღაც მივატოვე, რომ გადავრჩენილიყავი.", 0, 2, 0)),

                Q("name", "Who still says your name?",
                          "ვინ წარმოთქვამს ჯერ კიდევ შენს სახელს?",
                    A("Someone. Not for much longer.", "ვიღაც. დიდხანს აღარ.", 0, 0, 2),
                    A("No one. I gave them reasons not to.", "არავინ. მიზეზები მივეცი, რომ აღარ ეთქვათ.", 0, 2, 0),
                    A("It doesn't matter. I want to know where I am.", "არ მაინტერესებს. მინდა ვიცოდე, სად ვარ.", 2, 0, 0)),

                Q("after", "Before this, did you believe anything came after?",
                           "აქამდე გჯეროდა, რომ სიკვდილის შემდეგ რაღაც არის?",
                    A("No. Either I was wrong, or this is something else.", "არა. ან ვცდებოდი, ან ეს სხვა რამეა.", 2, 0, 0),
                    A("Yes. This is not what I was promised.", "კი. ეს ის არ არის, რაც დამპირდნენ.", 0, 1, 1),
                    A("I tried not to think about it.", "ვცდილობდი, ამაზე არ მეფიქრა.", 0, 0, 2)),

                Q("afraid", "What were you most afraid of?",
                            "ყველაზე მეტად რისი გეშინოდა?",
                    A("Pain.", "ტკივილის.", 0, 0, 2),
                    A("Being alone at the end.", "ბოლოს მარტო დარჩენის.", 0, 1, 1),
                    A("Not knowing.", "არცოდნის.", 2, 0, 0)),

                Q("alone", "You are not alone here. Does that help?",
                           "აქ მარტო არ ხარ. ეს გამშვიდებს?",
                    A("No.", "არა.", 0, 0, 2),
                    A("Who else is here?", "ვინ არის კიდევ აქ?", 2, 0, 0),
                    A("That depends on who they were to me.", "იმაზეა დამოკიდებული, ვინ იყვნენ ჩემთვის.", 0, 2, 0)),

                Q("back", "If you could go back for one more day, what would you give?",
                          "უკან რომ დაბრუნება შეგეძლოს კიდევ ერთი დღით, რას გაიღებდი?",
                    A("Anything. I am not finished.", "ყველაფერს. ჯერ არ დამისრულებია.", 0, 2, 0),
                    A("Nothing. I want to see what is here.", "არაფერს. მინდა ვნახო, რა არის აქ.", 2, 0, 0),
                    A("I would not go back. Not to that.", "არ დავბრუნდებოდი. იქ — არა.", 0, 0, 2)),

                Q("end", "Something is waiting at the end of this. Will you go to it?",
                         "ამ გზის ბოლოს რაღაც გელოდება. მიხვალ?",
                    A("Yes.", "კი.", 2, 0, 0),
                    A("I don't have a choice.", "არჩევანი არ მაქვს.", 0, 1, 1),
                    A("Not if I can help it.", "თუ შევძელი, არა.", 0, 0, 2)),
            };
        }
    }
}
