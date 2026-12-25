using UnityEngine;
using Vanth.Threshold;

namespace Vanth.PostArtifact
{
    /// <summary>
    /// Progress in what follows the seven fragments (the chase, the Memory Section), in PlayerPrefs under
    /// VANTH.PostArtifact.*. The Threshold's own keys are never written here.
    /// </summary>
    public static class PostArtifactSave
    {
        public const string SceneName = "Citadel_Stage_03";
        public const string ScenePath = "Assets/Scenes/Citadel/" + SceneName + ".unity";
        const string P = "VANTH.PostArtifact.";

        [System.Flags]
        public enum Flag { None = 0, Entered = 1, ChaseOver = 2, InRoom380 = 4, Synchronized = 8, PowerOn = 16, GeneratorOn = 32, LiftOn = 64 }

        public static Flag Flags => (Flag)PlayerPrefs.GetInt(P + "Flags", 0);
        public static bool Has(Flag f) => (Flags & f) == f;
        public static int Checkpoint => PlayerPrefs.GetInt(P + "Checkpoint", 0);
        public static void Add(Flag f) { PlayerPrefs.SetInt(P + "Flags", (int)(Flags | f)); PlayerPrefs.Save(); }
        public static void SetCheckpoint(int i) { if (i <= Checkpoint) return; PlayerPrefs.SetInt(P + "Checkpoint", i); PlayerPrefs.Save(); }
        public static void Clear() { PlayerPrefs.DeleteKey(P + "Flags"); PlayerPrefs.DeleteKey(P + "Checkpoint"); PlayerPrefs.Save(); }

        /// <summary>
        /// Should a load of the maze scene go straight on to the chase? Yes once the chase was entered, or when the steel
        /// door has shut without room 380 having been reached (otherwise that save is stuck outside a shut door).
        /// Saves already in the maze's own room 380 stay there.
        /// </summary>
        public static bool BelongsInChase =>
            ThresholdSave.Has(ThresholdSave.Flag.EscapeOpen) && !ThresholdSave.Has(ThresholdSave.Flag.InRoom380)
            && (Has(Flag.Entered) || ThresholdSave.Has(ThresholdSave.Flag.DoorCrossed));
    }
}
