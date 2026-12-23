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
        };
        public static string T(string key) => table.TryGetValue(key, out var v) ? (Loc.IsGeorgian ? v.ka : v.en) : key;
    }
}
