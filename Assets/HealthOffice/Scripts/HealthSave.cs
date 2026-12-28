using System.Collections.Generic;
using UnityEngine;

namespace Vanth.Health
{
    /// <summary>
    /// What the game remembers of the Office of Public Health (keys "VANTH.Health.*"): how far the player is, which wings hold air, what has
    /// already happened there. Played alone in the Editor nothing is written, it is only kept until Play ends.
    /// </summary>
    public static class HealthSave
    {
        const string P = "VANTH.Health.";
        [System.Flags]
        public enum Flag { None = 0, Entered = 1, Bolt = 2, Plan = 4, Capsule = 8, Case = 16, Done = 32, Pipe = 64, ColdStore = 128 }

        static readonly Dictionary<string, string> memory = new Dictionary<string, string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => memory.Clear();
        static bool Keep => !HealthStage.Preview;
        static string Get(string k, string or) => Keep ? PlayerPrefs.GetString(P + k, or) : memory.TryGetValue(k, out var v) ? v : or;
        static void Set(string k, string v) { if (Keep) { PlayerPrefs.SetString(P + k, v); PlayerPrefs.Save(); } else memory[k] = v; }
        static int Int(string k, int or) => int.TryParse(Get(k, ""), out var i) ? i : or;

        public static Flag Flags => (Flag)Int("Flags", 0);
        public static bool Has(Flag f) => (Flags & f) == f;
        public static void Add(Flag f) { if (!Has(f)) Set("Flags", ((int)(Flags | f)).ToString()); }
        /// <summary>True while a journey stands in this building (read by "Continue" on the title).</summary>
        public static bool HasProgress => (PlayerPrefs.GetString(P + "Flags", "0") != "0") && Application.CanStreamedLevelBeLoaded(HealthStage.SceneName);

        public static int Checkpoint { get => Int("Checkpoint", 0); set { if (value > Checkpoint) Set("Checkpoint", value.ToString()); } }
        /// <summary>One bit for each wing that holds air. -1: never changed.</summary>
        public static int Air { get => Int("Air", -1); set => Set("Air", value.ToString()); }

        // ---- things that happen only once, by name
        static HashSet<string> done; static string from;
        static HashSet<string> Read() { var s = Get("Done", ""); if (done == null || from != s) { from = s; done = new HashSet<string>(s.Split(',')); } return done; }
        public static bool Did(string what) => Read().Contains(what);
        public static void Do(string what) { if (Did(what)) return; Set("Done", Get("Done", "") + (Get("Done", "") == "" ? "" : ",") + what); }

        public static void Clear() { foreach (var k in new[] { "Flags", "Checkpoint", "Air", "Done" }) PlayerPrefs.DeleteKey(P + k); memory.Clear(); PlayerPrefs.Save(); }
    }
}
