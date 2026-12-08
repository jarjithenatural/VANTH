using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Flow
{
    public enum Language { English = 0, Georgian = 1 }

    /// <summary>
    /// VANTH's string tables (English / Georgian) and the saved player settings.
    /// Every piece of text the game shows goes through Loc.T(key). Strings are written already cased:
    /// never call ToUpper on them (Georgian has no case, and .NET would turn Mkhedruli into Mtavruli,
    /// which most fonts do not contain).
    /// </summary>
    public static class Loc
    {
        const string LanguageKey = "VANTH.Settings.Language";
        const string SensitivityKey = "VANTH.Settings.Sensitivity";
        public const float DefaultSensitivity = 3f;
        public const float MinSensitivity = 0.3f, MaxSensitivity = 8f;

        static bool loaded;
        static Language current;
        static float sensitivity;

        /// <summary>Raised after the language changes (UI caches can rebuild).</summary>
        public static event Action LanguageChanged;
        /// <summary>Raised after mouse sensitivity changes.</summary>
        public static event Action<float> SensitivityChanged;

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            current = (Language)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, (int)Language.English), 0, 1);
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
        }

        public static Language Current { get { Load(); return current; } }

        public static void SetLanguage(Language l)
        {
            Load();
            if (l == current) return;
            current = l;
            PlayerPrefs.SetInt(LanguageKey, (int)l);
            PlayerPrefs.Save();
            LanguageChanged?.Invoke();
        }

        public static float Sensitivity { get { Load(); return sensitivity; } }

        public static void SetSensitivity(float v, bool save = true)
        {
            Load();
            sensitivity = Mathf.Clamp(v, MinSensitivity, MaxSensitivity);
            if (save) { PlayerPrefs.SetFloat(SensitivityKey, sensitivity); PlayerPrefs.Save(); }
            SensitivityChanged?.Invoke(sensitivity);
        }

        /// <summary>Re-reads the saved settings (used by tests to simulate a restart).</summary>
        public static void ReloadFromDisk() { loaded = false; Load(); LanguageChanged?.Invoke(); SensitivityChanged?.Invoke(sensitivity); }

        public static bool IsGeorgian => Current == Language.Georgian;

        public static string T(string key)
        {
            var table = Current == Language.Georgian ? Ka : En;
            if (table.TryGetValue(key, out var s)) return s;
            if (En.TryGetValue(key, out s)) return s; // never show a raw key if one translation is missing
            return key;
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);

        /// <summary>All keys, for the completeness test.</summary>
        public static IEnumerable<string> Keys => En.Keys;
        public static bool HasGeorgian(string key) => Ka.ContainsKey(key);

        // =================================================================================
        //  ENGLISH
        // =================================================================================
        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            ["title"] = "VANTH",
            ["tagline"] = "the amber light must not die",

            ["menu.start"] = "Begin",
            ["menu.continue"] = "Continue",
            ["menu.anew"] = "Begin anew",
            ["menu.resume"] = "Return",
            ["menu.settings"] = "Settings",
            ["menu.language"] = "Language",
            ["menu.exit"] = "Exit",
            ["menu.totitle"] = "Leave to the title",
            ["menu.back"] = "Back",
            ["menu.continue.at"] = "the light rests at {0}",
            ["menu.hint"] = "W / S  or  mouse   ·   enter",
            ["menu.credit"] = "music  ·  “Godspeed (ambient mix)” by Soularflair  ·  CC BY 4.0",

            ["settings.title"] = "Settings",
            ["settings.sensitivity"] = "Mouse sensitivity",
            ["settings.language"] = "Language",
            ["language.title"] = "Language",
            ["lang.en"] = "English",
            ["lang.ka"] = "ქართული",

            // Opening questionnaire (its questions live in the QuestionSet asset).
            ["q.hint"] = "Up / Down  to choose        Enter or A  to answer        Esc or B  to go back",

            // Introduction: one line at a time.
            ["intro.0"] = "There was a life. It ended. Rest did not come.",
            ["intro.1"] = "Now you wander the firmament: stone suspended above an endless sea of cloud.",
            ["intro.2"] = "Somewhere within the dark citadel lies the last threshold. Cross it, and you may leave the firmament at last, and rest.",
            ["intro.3"] = "You hold one amber light. It is the last warm thing you have.",
            ["intro.4"] = "If it dies, you fall, and the falling does not end.",
            ["intro.5"] = "Keep it burning.",
            ["intro.skip"] = "hold  SPACE  to pass",

            // HUD
            ["hud.amber"] = "AMBER LIGHT",
            ["hud.echoes"] = "ECHOES  {0} / {1}",
            ["grade.0"] = "RADIANT",
            ["grade.1"] = "BRIGHT",
            ["grade.2"] = "DIM",
            ["vessel.0"] = "THE THRESHOLD",
            ["vessel.1"] = "THE COMPRESSION HALL",
            ["vessel.2"] = "THE PLINTH",
            ["vessel.3"] = "THE FIRST FIN",
            ["vessel.4"] = "THE SANCTUM",
            ["vessel.5"] = "THE COURT",
            ["vessel.6"] = "THE HINGE",
            ["vessel.7"] = "THE LAST LANDING",
            ["vessel.8"] = "THE SEALED GATE",
            ["obj.citadel"] = "Find your way to the Citadel.",
            ["msg.lit"] = "{0} IS LIT",
            ["msg.newbest"] = "NEW BEST",
            ["msg.best"] = "best {0}",
            ["msg.gone"] = "THE LIGHT IS GONE",
            ["msg.gone.sub"] = "returning to the last beacon",
            ["msg.first"] = "Carry the amber light to the next column of light before it fades.",
            ["msg.echo.sub"] = "ECHO {0} / {1}   ·   the amber light now burns {2}% longer",

            ["hint.0"] = "LOW GATES AHEAD  ·  hold  CTRL / C  while running to slide under them",
            ["hint.1"] = "jump at the lip of the ramp",
            ["hint.2"] = "THE FIN  ·  drop onto its face, hold  A  or  D  into it, look along it  ·  SPACE kicks you off",
            ["hint.3"] = "the second fin begins below the edge",
            ["hint.4"] = "jump at a wall in mid-air to kick off it  ·  kick from wall to wall to climb",
            ["hint.5"] = "these stones barely hold  ·  don't stand still",
            ["hint.6"] = "a slide carries more speed than a run",

            // Echoes: what the stone remembers.
            ["echo.0"] = "Others stood here before you. Their lights went out one by one.",
            ["echo.1"] = "The stone remembers every soul that crossed it, and none of their names.",
            ["echo.2"] = "The light is not yours. It was given to you, and it can be taken.",
            ["echo.3"] = "Below the clouds there is no floor. Only falling, and those who are still falling.",
            ["echo.4"] = "No one built the citadel. It was here before the first soul, and it will be here after the last.",
            ["echo.5"] = "Stillness is how souls are lost here. Keep moving.",
            ["echo.6"] = "Beyond the last threshold, the firmament ends. No light has come back to say what lies past it.",
            ["echo.7"] = "You have walked this path before. You will not remember. Perhaps that is mercy.",

            // Ending at the Sanctum.
            ["end.0"] = "The monolith takes the amber light, and gives it back brighter.",
            ["end.1"] = "Far away, the citadel answers: a single seam of light in the dark stone.",
            ["end.2"] = "The way inside is not yet open.",
            ["end.3"] = "Rest is still far. But it is no longer nowhere.",
            ["end.4"] = "The gate is sealed. The stone is warm under your hand, as if it knew the light was coming.",
            ["end.all"] = "You were never carrying the light. It was carrying you.",
            ["end.missing"] = "{0} echoes still wait in the stone.",

            ["results.title"] = "THIS PASSAGE IS COMPLETE",
            ["results.run"] = "PASSAGE",
            ["results.echoes"] = "ECHOES",
            ["results.again"] = "R  —  walk it again",
            ["results.footer"] = "THIS PASSAGE IS COMPLETE   ·   {0}   ·   R  —  walk it again",
        };

        // =================================================================================
        //  GEORGIAN (ქართული). Written for meaning and rhythm, not word for word.
        // =================================================================================
        static readonly Dictionary<string, string> Ka = new Dictionary<string, string>
        {
            ["title"] = "VANTH",
            ["tagline"] = "ქარვისფერი ნათელი არ უნდა ჩაქრეს",

            ["menu.start"] = "დაწყება",
            ["menu.continue"] = "გაგრძელება",
            ["menu.anew"] = "თავიდან დაწყება",
            ["menu.resume"] = "დაბრუნება",
            ["menu.settings"] = "პარამეტრები",
            ["menu.language"] = "ენა",
            ["menu.exit"] = "გასვლა",
            ["menu.totitle"] = "მთავარ მენიუში",
            ["menu.back"] = "უკან",
            ["menu.continue.at"] = "ნათელი ელის: {0}",
            ["menu.hint"] = "W / S  ან  მაუსი   ·   enter",
            ["menu.credit"] = "მუსიკა  ·  „Godspeed (ambient mix)“, Soularflair  ·  CC BY 4.0",

            ["settings.title"] = "პარამეტრები",
            ["settings.sensitivity"] = "მაუსის მგრძნობელობა",
            ["settings.language"] = "ენა",
            ["language.title"] = "ენა",
            ["lang.en"] = "English",
            ["lang.ka"] = "ქართული",

            ["q.hint"] = "ზემოთ / ქვემოთ — არჩევა        Enter ან A — პასუხი        Esc ან B — უკან",

            ["intro.0"] = "სიცოცხლე დასრულდა. განსვენება კი არ დამდგარა.",
            ["intro.1"] = "ახლა ცის მყარზე დაეხეტები — ქვაზე, რომელიც ღრუბელთა უკიდეგანო ზღვის თავზე ჰკიდია.",
            ["intro.2"] = "სადღაც, ბნელ ციტადელში, უკანასკნელი ზღურბლია. გადალახე იგი — და ბოლოს და ბოლოს დატოვებ ცის მყარს და განისვენებ.",
            ["intro.3"] = "ხელთ გიპყრია ერთი ქარვისფერი ნათელი. ეს უკანასკნელი სითბოა, რაც დაგრჩა.",
            ["intro.4"] = "თუ ის ჩაქრება, დაეცემი — და ამ ვარდნას დასასრული არ ექნება.",
            ["intro.5"] = "დაიცავი მისი ალი.",
            ["intro.skip"] = "გასაგრძელებლად დააჭირე  SPACE-ს",

            ["hud.amber"] = "ქარვისფერი ნათელი",
            ["hud.echoes"] = "ექოები  {0} / {1}",
            ["grade.0"] = "ბრწყინვალე",
            ["grade.1"] = "ნათელი",
            ["grade.2"] = "მკრთალი",
            ["vessel.0"] = "ზღურბლი",
            ["vessel.1"] = "შევიწროების დარბაზი",
            ["vessel.2"] = "კვარცხლბეკი",
            ["vessel.3"] = "პირველი ფარფლი",
            ["vessel.4"] = "საკურთხეველი",
            ["vessel.5"] = "ეზო",
            ["vessel.6"] = "სახსარი",
            ["vessel.7"] = "უკანასკნელი ბაქანი",
            ["vessel.8"] = "დალუქული ჭიშკარი",
            ["obj.citadel"] = "იპოვე გზა ციტადელისკენ.",
            ["msg.lit"] = "{0} — აინთო",
            ["msg.newbest"] = "ახალი რეკორდი",
            ["msg.best"] = "საუკეთესო {0}",
            ["msg.gone"] = "ნათელი ჩაქრა",
            ["msg.gone.sub"] = "ბრუნდები უკანასკნელ შუქურასთან",
            ["msg.first"] = "მიიტანე ქარვისფერი ნათელი შემდეგ სინათლის სვეტამდე, სანამ ჩაქრება.",
            ["msg.echo.sub"] = "ექო {0} / {1}   ·   ქარვისფერი ნათელი ახლა {2}%-ით მეტხანს ანათებს",

            ["hint.0"] = "წინ დაბალი ჭიშკრებია  ·  სირბილისას დააჭირე  CTRL / C — და ქვეშ გასრიალდები",
            ["hint.1"] = "ახტი პანდუსის კიდეზე",
            ["hint.2"] = "ფარფლი  ·  დაეშვი მის ფერდზე, დააჭირე  A  ან  D  მისკენ და გაიხედე მის გასწვრივ  ·  SPACE — მოწყვეტა",
            ["hint.3"] = "მეორე ფარფლი კიდის ქვემოთ იწყება",
            ["hint.4"] = "ჰაერში კედელთან ახტი, რომ მას მოსხლტე  ·  კედლიდან კედელზე ხტომით მაღლა ადიხარ",
            ["hint.5"] = "ეს ქვები ძლივს იმაგრებენ  ·  ნუ გაჩერდები",
            ["hint.6"] = "სრიალი სირბილზე მეტ სისწრაფეს ინარჩუნებს",

            ["echo.0"] = "შენამდე სხვებიც იდგნენ აქ. მათი ნათელი სათითაოდ ჩაქრა.",
            ["echo.1"] = "ქვას ახსოვს ყველა სული, ვინც აქ გაიარა — ოღონდ არც ერთის სახელი.",
            ["echo.2"] = "ეს ნათელი შენი არ არის. ის მოგეცა — და შეიძლება წაგერთვას.",
            ["echo.3"] = "ღრუბლების ქვემოთ ძირი არ არის. მხოლოდ ვარდნაა — და ისინი, ვინც ჯერ კიდევ ეცემიან.",
            ["echo.4"] = "ციტადელი არავის აუშენებია. ის პირველ სულამდე იყო და უკანასკნელის შემდეგაც იქნება.",
            ["echo.5"] = "აქ სულები უძრაობით იკარგებიან. ნუ შეჩერდები.",
            ["echo.6"] = "უკანასკნელი ზღურბლის მიღმა ცის მყარი მთავრდება. რა არის მის იქით, ამის სათქმელად არც ერთი ნათელი არ დაბრუნებულა.",
            ["echo.7"] = "ეს გზა უკვე გაგივლია. არ გემახსოვრება. იქნებ ესაა წყალობა.",

            ["end.0"] = "მონოლითი იღებს ქარვისფერ ნათელს — და უფრო კაშკაშას გიბრუნებს.",
            ["end.1"] = "შორს ციტადელი პასუხობს: ნათლის წვრილი ნაპრალი ბნელ ქვაში.",
            ["end.2"] = "შიგნით გზა ჯერ არ გახსნილა.",
            ["end.3"] = "განსვენება ჯერ კიდევ შორსაა. მაგრამ ის უკვე სადღაცაა.",
            ["end.4"] = "ჭიშკარი დალუქულია. ქვა თბილია ხელის ქვეშ, თითქოს იცოდა, რომ ნათელი მოდიოდა.",
            ["end.all"] = "შენ არასდროს ატარებდი ნათელს. ის გატარებდა შენ.",
            ["end.missing"] = "ქვაში ჯერ კიდევ {0} ექო ელის.",

            ["results.title"] = "ეს გზა გავლილია",
            ["results.run"] = "გზა",
            ["results.echoes"] = "ექოები",
            ["results.again"] = "R  —  კვლავ გაიარე",
            ["results.footer"] = "ეს გზა გავლილია   ·   {0}   ·   R  —  კვლავ გაიარე",
        };
    }
}
