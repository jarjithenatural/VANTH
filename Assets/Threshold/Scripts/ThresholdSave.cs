using UnityEngine;
using Vanth.Citadel;

namespace Vanth.Threshold
{
    /// <summary>
    /// Progress in the Threshold (the maze below the Citadel), kept in the same PlayerPrefs store as the rest of
    /// VANTH (VANTH.Threshold.*), beside VANTH.Citadel.*. Cleared with the Citadel's progress when a new journey
    /// begins (CitadelSave.Clear). No separate save system.
    /// </summary>
    public static class ThresholdSave
    {
        public const string SceneName = "Citadel_Stage_02";
        public const string ScenePath = "Assets/Scenes/Citadel/" + SceneName + ".unity";
        public const int FragmentCount = 7;
        const string P = "VANTH.Threshold.";

        [System.Flags]
        public enum Flag
        {
            None = 0,
            Entered = 1 << 0,        // the player has arrived in the Threshold
            MessageShown = 1 << 1,   // the warning at the entrance has been read (shown once)
            EscapeOpen = 1 << 2,     // all seven taken: the way out has opened
            DoorCrossed = 1 << 3,    // through the last door: it is shut for good
            InRoom380 = 1 << 4,      // reached the room
        }

        public static bool HasProgress => Has(Flag.Entered);
        public static Flag Flags => (Flag)PlayerPrefs.GetInt(P + "Flags", 0);
        public static bool Has(Flag f) => (Flags & f) == f;
        public static int Checkpoint => PlayerPrefs.GetInt(P + "Checkpoint", 0);
        public static int Fragments => PlayerPrefs.GetInt(P + "Fragments", 0);
        public static bool Took(int i) => (Fragments & (1 << i)) != 0;
        public static int TakenCount { get { int n = 0, f = Fragments; for (int i = 0; i < FragmentCount; i++) if ((f & (1 << i)) != 0) n++; return n; } }
        /// <summary>How far the hunt has gone (0 = only heard far away ... 3 = everywhere).</summary>
        public static int Phase => PlayerPrefs.GetInt(P + "Phase", 0);
        /// <summary>Loose slabs already pushed over (bit per slab).</summary>
        public static int Fallen => PlayerPrefs.GetInt(P + "Fallen", 0);

        public static void Add(Flag f) { PlayerPrefs.SetInt(P + "Flags", (int)(Flags | f | Flag.Entered)); PlayerPrefs.Save(); }
        public static void Take(int i) { PlayerPrefs.SetInt(P + "Fragments", Fragments | (1 << i)); Add(Flag.Entered); }
        public static void SetPhase(int p) { if (p <= Phase) return; PlayerPrefs.SetInt(P + "Phase", p); PlayerPrefs.Save(); }
        public static void SetFallen(int i) { PlayerPrefs.SetInt(P + "Fallen", Fallen | (1 << i)); PlayerPrefs.Save(); }

        /// <summary>The maze has no order to it: the checkpoint is the last one touched, not the highest.</summary>
        public static void SetCheckpoint(int index)
        {
            if (Has(Flag.InRoom380) && index != Checkpoint) return; // the room is the end: nothing sends you back
            PlayerPrefs.SetInt(P + "Checkpoint", index);
            Add(Flag.Entered);
        }

        public static void Clear()
        {
            foreach (var k in new[] { "Flags", "Checkpoint", "Fragments", "Phase", "Fallen" }) PlayerPrefs.DeleteKey(P + k);
            PlayerPrefs.Save();
        }

        /// <summary>Where "Continue" leads once the Citadel has been entered: here once its first stage is done.</summary>
        public static string ContinueScene => Vanth.Health.HealthSave.HasProgress ? Vanth.Health.HealthStage.SceneName :
            (HasProgress || CitadelSave.Has(CitadelSave.Flag.StageDone)) && Application.CanStreamedLevelBeLoaded(SceneName)
                ? SceneName : CitadelSave.SceneName;
    }
}
