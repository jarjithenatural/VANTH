using System;
using UnityEngine;
using Vanth.TheDouble;

namespace Vanth.Facility
{
    /// <summary>What the Plant knows about itself: the four conditions for starting the main blower, and whether it runs. Everything else asks here.</summary>
    public class PlantStage : MonoBehaviour
    {
        public static PlantStage Now { get; private set; }
        public MainSwitch main; public BearingWater water; public ShaftLock clamp; public DamperWheel damper; public BlowerStart blower; public DoubleTool tool; public DoubleHud hud; [Tooltip("The hand's map of the floor is measured again when a way has opened.")] public CrawlMap map; public ChainShutter shutter; public SinkDoor held; public PlantDoor fire; bool up, out_; float since;
        public bool Current => main && main.Live && main.feeders[1].On; public bool Light => main && main.Live && main.feeders[0].On; public bool Water => water && water.Open >= 1f; public bool ShaftFree => clamp && clamp.Off; public bool DamperShut => damper && damper.Gap < 0.03f; public bool Air => blower && blower.Air;
        public bool Condition(int i) => i switch { 0 => Current, 1 => Water, 2 => ShaftFree, _ => DamperShut };
        public bool Ready => Current && Water && ShaftFree && DamperShut;
        /// <summary>The robot hand is the player's.</summary>
        public bool HasArm { get; private set; }
        public event Action ArmTaken;
        static float busy = -99f; /// <summary>The player has just worked something: nothing may startle them now.</summary>
        public static void Busy() => busy = Time.time;
        public static bool Quiet(float seconds) => Time.time - busy > seconds;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Now = null; busy = -99f; }
        void Awake() { Now = this; if (tool) tool.enabled = false; if (hud) hud.quiet = true; } void OnDestroy() { if (Now == this) Now = null; }
        void Update() { if (!up && shutter && shutter.Open >= 1f) { up = true; since = 0.4f; } if (!out_ && fire && fire.Open) { out_ = true; since = 1.8f; } if (since > 0f && (since -= Time.deltaTime) <= 0f && map) map.Measure(); foreach (var w in Workable.Each) if (w.ByPlayer) Busy(); if (tool && tool.enabled && (tool.Showing || tool.heat.Wanted)) Busy(); }
        public void TakeArm() { if (HasArm) return; HasArm = true; if (map) map.Measure(); if (tool) tool.enabled = true; if (hud) hud.quiet = false; ArmTaken?.Invoke(); }
    }
}
