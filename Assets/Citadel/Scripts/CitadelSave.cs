using UnityEngine;

namespace Vanth.Citadel
{
    /// <summary>
    /// Progress inside the Citadel, kept in PlayerPrefs beside the rest of VANTH's progress (VANTH.*).
    /// No new save system: the same store the relay, the settings and the questionnaire already use.
    /// Set when the player walks through the opened gate; cleared when a new passage begins.
    /// </summary>
    public static class CitadelSave
    {
        public const string SceneName = "Citadel_Stage_01_TheThreshold";
        public const string ScenePath = "Assets/Scenes/Citadel/" + SceneName + ".unity";
        const string P = "VANTH.Citadel.";

        [System.Flags]
        public enum Flag
        {
            None = 0,
            Took0 = 1 << 0, Took1 = 1 << 1, Took2 = 1 << 2,   // fragments picked up
            Set0 = 1 << 3, Set1 = 1 << 4, Set2 = 1 << 5,      // fragments set in the door
            StoneMoved = 1 << 6, LeverPulled = 1 << 7, PanelOpen = 1 << 8,
            DoorOpen = 1 << 9, StageDone = 1 << 10,
            LightRestored = 1 << 11, RelayDone = 1 << 12,              // the Light Relay below the descent
            WellDone = 1 << 13,                                         // the Lantern Well behind it: its door is open
        }

        /// <summary>True once the player has entered the Citadel (the menu's Continue then leads here).</summary>
        public static bool HasProgress => PlayerPrefs.GetInt(P + "Entered", 0) == 1;
        public static int Checkpoint => PlayerPrefs.GetInt(P + "Checkpoint", 0);
        public static Flag Flags => (Flag)PlayerPrefs.GetInt(P + "Flags", 0);
        public static bool Has(Flag f) => (Flags & f) == f;

        public static void Enter()
        {
            if (HasProgress) return;
            PlayerPrefs.SetInt(P + "Entered", 1);
            PlayerPrefs.SetInt(P + "Checkpoint", 0);
            PlayerPrefs.SetInt(P + "Flags", 0);
            PlayerPrefs.Save();
        }

        public static void SetCheckpoint(int index)
        {
            if (index <= Checkpoint && HasProgress) return;
            PlayerPrefs.SetInt(P + "Entered", 1);
            PlayerPrefs.SetInt(P + "Checkpoint", index);
            PlayerPrefs.Save();
        }

        public static void Add(Flag f)
        {
            PlayerPrefs.SetInt(P + "Entered", 1);
            PlayerPrefs.SetInt(P + "Flags", (int)(Flags | f));
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(P + "Entered");
            PlayerPrefs.DeleteKey(P + "Checkpoint");
            PlayerPrefs.DeleteKey(P + "Flags");
            PlayerPrefs.DeleteKey(P + "Well");
            PlayerPrefs.DeleteKey(P + "Relay");
            Vanth.Threshold.ThresholdSave.Clear(); Vanth.Health.HealthSave.Clear(); // the maze below goes with it, and the building above
            Vanth.Carry.Inventory.Forget(); Vanth.Messaging.Messenger.Forget(); // and what was carried and written
            PlayerPrefs.Save();
        }

        /// <summary>The Light Relay's movable parts ("mirror steps;obstruction states"), so a return finds them as left.</summary>
        /// <summary>The Lantern Well: notches, carriages and the structures already set for good.</summary>
        public static string WellState
        {
            get => PlayerPrefs.GetString(P + "Well", "");
            set { PlayerPrefs.SetInt(P + "Entered", 1); PlayerPrefs.SetString(P + "Well", value); PlayerPrefs.Save(); }
        }

        public static string RelayState
        {
            get => PlayerPrefs.GetString(P + "Relay", "");
            set { PlayerPrefs.SetInt(P + "Entered", 1); PlayerPrefs.SetString(P + "Relay", value); PlayerPrefs.Save(); }
        }

        public static Flag Took(int kind) => (Flag)(1 << kind);
        public static Flag Set(int kind) => (Flag)(1 << (3 + kind));
    }
}
