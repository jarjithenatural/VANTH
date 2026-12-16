using UnityEngine;

namespace Vanth.Audio
{
    /// <summary>
    /// The few values the dread director shares with the existing ambience scripts (CitadelAmbience, CitadelSoundscape),
    /// so it can hush the building without owning its sounds. All default to "no effect": with no director in the
    /// scene, nothing changes.
    /// </summary>
    public static class VanthDread
    {
        /// <summary>Multiplier on the ambient bed: drone, rumble and the air at the openings (1 = as designed).</summary>
        public static float BedGain = 1f;
        /// <summary>Multiplier on the air at the hall openings only (S2: the air stops).</summary>
        public static float AirGain = 1f;
        /// <summary>While true, the distant creaks, settles, resonances and far booms wait (a hush stays a hush).</summary>
        public static bool HoldAmbient;
        /// <summary>Time of the last distant ambient event (so the director keeps its distance from them).</summary>
        public static float LastAmbientEvent = -99f;

        static float airReturnStart = -1f;
        const float AirStagger = 2.5f, AirFade = 4f;

        public static void NoteAmbientEvent() => LastAmbientEvent = Time.time;

        /// <summary>The air gain for opening i: while the air returns, the openings come back one at a time.</summary>
        public static float AirFor(int i)
        {
            if (airReturnStart < 0f) return AirGain;
            float k = Mathf.Clamp01((Time.time - airReturnStart - i * AirStagger) / AirFade);
            return Mathf.Max(AirGain, k);
        }

        public static void BeginAirReturn() { airReturnStart = Time.time; }
        public static void EndAirReturn() { airReturnStart = -1f; AirGain = 1f; }

        public static void Reset()
        {
            BedGain = 1f; AirGain = 1f; HoldAmbient = false; airReturnStart = -1f;
        }
    }
}
