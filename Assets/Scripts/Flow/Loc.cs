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
            ["settings.runkey"] = "Run key",
            ["settings.runmode"] = "Run",
            ["settings.hold"] = "hold",
            ["settings.toggle"] = "toggle",
            ["settings.doubletap"] = "Double-tap W",
            ["settings.on"] = "on",
            ["settings.off"] = "off",
            ["settings.presskey"] = "press a key",
            ["settings.keytaken"] = "that key is taken",
            ["settings.nokey"] = "none",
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

            // The Citadel (stage scenes). Short, cold, never explained.
            ["menu.continue.citadel"] = "inside the citadel",
            ["cit.gate.open"] = "The doors part. Behind them, no light at all.",
            ["act.push"] = "push",
            ["act.pull"] = "pull",
            ["act.take"] = "take",
            ["act.place"] = "set the shapes",
            ["act.press"] = "press",
            ["act.turn"] = "turn",
            ["act.open"] = "open",
            ["cit.obj.fragments"] = "FIND THE THREE FRAGMENTS",
            ["cit.obj.gate"] = "UNLOCK THE INNER GATE",
            ["cit.obj.light"] = "RESTORE THE LIGHT",
            ["cit.obj.relay"] = "ACTIVATE THE RELAY",
            ["cit.obj.ascend"] = "CARRY THE LIGHT UPWARD",
            ["cit.relay.reset"] = "Everything in the chamber grinds back to where it stood.",
            ["cit.relay.open"] = "The light runs the whole way round.",
            ["cit.door.missing"] = "Three shapes are missing from the stone.",
            ["cit.door.still"] = "The stone waits for the rest.",
            ["cit.rev.afraid.0"] = "You were afraid of pain. Nothing here will hurt you. Not yet.",
            ["cit.rev.afraid.1"] = "You were afraid of being alone at the end. The door opened for one.",
            ["cit.rev.afraid.2"] = "You were afraid of not knowing. You will know. Not all of it.",
            ["cit.rev.name.0"] = "Someone still says your name. Quieter than before.",
            ["cit.rev.name.1"] = "No one says your name. The stone says it for them.",
            ["cit.rev.name.2"] = "You wanted to know where you are. Further in than you were.",
            ["cit.rev.end.0"] = "You said you would go to it. It heard you.",
            ["cit.rev.end.1"] = "You said you had no choice. You were right.",
            ["cit.rev.end.2"] = "You said not if you could help it. You came anyway.",
            ["cit.rev.none.0"] = "The stone has taken the three shapes.",
            ["cit.rev.none.1"] = "Something below has noticed you.",
            ["cit.rev.none.2"] = "The way goes down.",
            ["cit.end.title"] = "THE THRESHOLD",
            ["cit.end.0"] = "You climbed to reach it. The way goes down.",
            ["cit.end.1"] = "The next part of the Citadel is not yet open.",
            ["cit.end.1.open"] = "Below it, the stone goes on without end.",

            // The Threshold (Citadel, Stage II): the maze. Short, cold, never explained.
            ["thr.title"] = "THE THRESHOLD",
            ["thr.warn.0"] = "Seven fragments lie somewhere in this stone.",
            ["thr.warn.1"] = "Something walks here. It sees, and it listens.",
            ["thr.warn.2"] = "When it comes near, hide. Be still. Make no sound.",
            ["thr.obj.fragments"] = "FIND THE SEVEN FRAGMENTS",
            ["thr.obj.escape"] = "FIND THE WAY OUT",
            ["thr.escape.open"] = "Far off, something heavy gives way.",
            ["act.hide"] = "hide",
            ["act.leave"] = "leave",
            ["act.crawl"] = "crawl in",
            ["act.throw"] = "throw",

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
            ["settings.runkey"] = "სირბილის ღილაკი",
            ["settings.runmode"] = "სირბილი",
            ["settings.hold"] = "დაჭერით",
            ["settings.toggle"] = "გადართვით",
            ["settings.doubletap"] = "ორმაგი W",
            ["settings.on"] = "ჩართული",
            ["settings.off"] = "გამორთული",
            ["settings.presskey"] = "დააჭირეთ ღილაკს",
            ["settings.keytaken"] = "ეს ღილაკი დაკავებულია",
            ["settings.nokey"] = "არცერთი",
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

            ["menu.continue.citadel"] = "ციტადელის შიგნით",
            ["cit.gate.open"] = "კარი იღება. მის მიღმა — არანაირი ნათელი.",
            ["act.push"] = "უბიძგე",
            ["act.pull"] = "ჩამოსწიე",
            ["act.take"] = "აიღე",
            ["act.place"] = "ჩადე ფორმები",
            ["act.press"] = "დააწექი",
            ["act.turn"] = "მოაბრუნე",
            ["act.open"] = "გახსენი",
            ["cit.obj.fragments"] = "იპოვე სამი ფრაგმენტი",
            ["cit.obj.gate"] = "გააღე შიდა კარიბჭე",
            ["cit.obj.light"] = "დააბრუნე სინათლე",
            ["cit.obj.relay"] = "აამოქმედე რელე",
            ["cit.obj.ascend"] = "აიტანე სინათლე ზემოთ",
            ["cit.relay.reset"] = "დარბაზში ყველაფერი თავის ადგილს უბრუნდება.",
            ["cit.relay.open"] = "სინათლე მთელ წრეს შემოუვლის.",
            ["cit.door.missing"] = "ქვას სამი ფორმა აკლია.",
            ["cit.door.still"] = "ქვა დანარჩენს ელის.",
            ["cit.rev.afraid.0"] = "ტკივილის გეშინოდა. აქ არაფერი გატკენს. ჯერჯერობით.",
            ["cit.rev.afraid.1"] = "ბოლოს მარტო დარჩენის გეშინოდა. კარი ერთისთვის გაიღო.",
            ["cit.rev.afraid.2"] = "არცოდნის გეშინოდა. გაიგებ. ყველაფერს — არა.",
            ["cit.rev.name.0"] = "ვიღაც ჯერ კიდევ ამბობს შენს სახელს. უფრო ჩუმად, ვიდრე ადრე.",
            ["cit.rev.name.1"] = "შენს სახელს არავინ ამბობს. ქვა ამბობს მათ ნაცვლად.",
            ["cit.rev.name.2"] = "გინდოდა გცოდნოდა, სად ხარ. უფრო ღრმად, ვიდრე იყავი.",
            ["cit.rev.end.0"] = "თქვი, რომ მიხვალ. მან გაიგონა.",
            ["cit.rev.end.1"] = "თქვი, რომ არჩევანი არ გქონდა. მართალი იყავი.",
            ["cit.rev.end.2"] = "თქვი, რომ თუ შეძლებდი, არ მიხვიდოდი. მაინც მოხვედი.",
            ["cit.rev.none.0"] = "ქვამ სამი ფორმა მიიღო.",
            ["cit.rev.none.1"] = "რაღაცამ ქვემოთ შეგამჩნია.",
            ["cit.rev.none.2"] = "გზა ქვემოთ მიდის.",
            ["cit.end.title"] = "ზღურბლი",
            ["cit.end.0"] = "აქამდე ადიოდი. გზა ქვემოთ მიდის.",
            ["cit.end.1"] = "ციტადელის შემდეგი ნაწილი ჯერ არ გახსნილა.",
            ["cit.end.1.open"] = "მის ქვემოთ ქვა დაუსრულებლად გრძელდება.",

            ["thr.title"] = "ზღურბლი",
            ["thr.warn.0"] = "შვიდი ნატეხი სადღაც ამ ქვაშია.",
            ["thr.warn.1"] = "აქ რაღაც დადის. ხედავს და უსმენს.",
            ["thr.warn.2"] = "როცა მოგიახლოვდება, დაიმალე. გაშეშდი. ხმა არ გაიღო.",
            ["thr.obj.fragments"] = "იპოვე შვიდი ნატეხი",
            ["thr.obj.escape"] = "იპოვე გასასვლელი",
            ["thr.escape.open"] = "შორს რაღაც მძიმე დაიძრა.",
            ["act.hide"] = "დაიმალე",
            ["act.leave"] = "გამოდი",
            ["act.crawl"] = "შეძვერი",
            ["act.throw"] = "ისროლე",

            ["results.title"] = "ეს გზა გავლილია",
            ["results.run"] = "გზა",
            ["results.echoes"] = "ექოები",
            ["results.again"] = "R  —  კვლავ გაიარე",
            ["results.footer"] = "ეს გზა გავლილია   ·   {0}   ·   R  —  კვლავ გაიარე",
        };
    }
}
