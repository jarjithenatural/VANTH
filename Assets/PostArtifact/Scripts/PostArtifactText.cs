using System.Collections.Generic;
using Vanth.Flow;

namespace Vanth.PostArtifact
{
    /// <summary>The few lines of the new sequence, in both languages. Kept apart so Loc.cs stays as it is.</summary>
    public static class PostArtifactText
    {
        static readonly Dictionary<string, (string en, string ka)> table = new Dictionary<string, (string, string)>
        {
            ["run"] = ("Run.", "გაიქეცი."),
            ["locked"] = ("Locked.", "დაკეტილია."),
            ["act.climb"] = ("climb", "აძვერი"),
            ["act.start"] = ("start", "ჩართე"),
            ["act.stop"] = ("stop", "გააჩერე"),
            ["act.adjust"] = ("hold to adjust", "გეჭიროს და არეგულირე"),
            ["act.switch"] = ("switch over", "გადართე"),
            ["act.call"] = ("call", "გამოიძახე"),
            ["act.take"] = ("take", "აიღე"),
            ["msg.read"] = ("read", "წაიკითხე"),
            ["msg.rmb"] = ("right mouse", "მარჯვენა ღილაკი"),
            ["msg.choose"] = ("choose", "აირჩიე"),
            ["msg.send"] = ("send", "გაგზავნე"),
            ["msg.write"] = ("write", "დაწერე"),
            ["msg.back"] = ("back", "უკან"),
            ["msg.lower"] = ("lower", "დაუშვი"),
        };
        /// <summary>The verb of something you can use: ours if we have it, otherwise the game's own.</summary>
        public static string Verb(string key) => table.ContainsKey(key) ? T(key) : Loc.T(key);
        public static string T(string key) => table.TryGetValue(key, out var v) ? (Loc.IsGeorgian ? v.ka : v.en) : key;
    }
}
