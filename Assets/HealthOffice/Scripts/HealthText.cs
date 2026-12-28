using System.Collections.Generic;
using Vanth.Flow;
using Vanth.PostArtifact;

namespace Vanth.Health
{
    /// <summary>The few words of the interface in this chapter, in the game's two languages. Signs and papers in the building are English.</summary>
    public static class HealthText
    {
        static readonly Dictionary<string, (string en, string ka)> table = new Dictionary<string, (string, string)>
        {
            ["hot"] = ("Too hot. The pipe leads into the plant room.", "ძალიან ცხელია. მილი სამანქანოში მიდის."),
            ["stuck"] = ("Stuck. There is room underneath.", "გაიჭედა. ქვემოდან გაეტევი."),
            ["act.crank"] = ("hold to turn the handle", "დააჭირე და ატრიალე სახელური"),
            ["act.bar"] = ("lift the bar out", "ამოიღე ურდული"),
            ["act.fuse"] = ("move the fuse to the door", "გადაიტანე მცველი კარზე"),
            ["act.lift"] = ("lift the shutter", "ასწიე ჟალუზი"),
            ["act.steam"] = ("shut the steam off", "გადაკეტე ორთქლი"),
            ["full"] = ("The blower carries two wings. Not three.", "საბერველი ორ ფრთას უძლებს. სამს ვერა."),
            ["act.turn"] = ("turn", "მოატრიალე"),
            ["act.up"] = ("up", "ზევით"),
            ["act.put"] = ("put away", "გადადე"),
        };
        public static string T(string key) => table.TryGetValue(key, out var v) ? (Loc.IsGeorgian ? v.ka : v.en) : key;
        public static string Verb(string key)
        {
            if (key.StartsWith("fill.")) return Loc.IsGeorgian ? "ჰაერი ფრთაში " + key[5] : "let air into " + key[5]; if (key.StartsWith("empty.")) return Loc.IsGeorgian ? "გამოუშვი ჰაერი ფრთიდან " + key[6] : "let the air out of " + key[6];
            return table.ContainsKey(key) ? T(key) : PostArtifactText.Verb(key);
        }
    }
}
