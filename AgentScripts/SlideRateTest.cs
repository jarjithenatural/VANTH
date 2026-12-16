using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;

// Open-loop slide check across frame rates (VANTH_Suspended, Play Mode): the same timed inputs (run, then hold
// crouch down the Low Gallery slide ramp and along the tunnel), speed sampled at fixed simulated times.
// Run with captureDeltaTime set to the frame rate under test (run.sh's third argument).
public static class SlideRateTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }

    public static async Task<string> Run(float x = -62f, float y = 126f, float z = 1228f, float runFor = 1.2f, float total = 5f, int release = 0)
    {
        var pm = Object.FindAnyObjectByType<PlayerMovement>(); var ir = pm.GetComponent<PlayerInputReader>();
        var run = Object.FindAnyObjectByType<Vanth.Flow.GameFlow>();
        ir.enabled = false;
        void Set(Vector2 mv, bool crouch, bool sprint)
        {
            typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, mv);
            typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
            typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
            typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, sprint);
            typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        }
        var sb = new StringBuilder();
        try
        {
            Set(Vector2.zero, false, false);
            pm.Teleport(new Vector3(x, y + 0.05f, z), Quaternion.LookRotation(Vector3.back));
            for (int i = 0; i < 20; i++) await Frame();
            float t0 = Time.time, next = 0f, maxV = 0f;
            while (Time.time - t0 < total)
            {
                float t = Time.time - t0;
                bool crouch = t >= runFor;
                // optional: one short crouch release (release = milliseconds) half a second into the slide
                if (release > 0 && t >= runFor + 0.5f && t < runFor + 0.5f + release / 1000f) crouch = false;
                Set(new Vector2(0f, 1f), crouch, false);
                await Frame();
                var v = pm.Velocity; float hv = new Vector2(v.x, v.z).magnitude; maxV = Mathf.Max(maxV, hv);
                if (Time.time - t0 >= next) { sb.Append($"t{next:0.0}: z {pm.SimulatedPosition.z:0.0} y {pm.SimulatedPosition.y:0.00} v {hv:0.0} {(pm.IsSliding ? "S" : pm.IsGrounded ? "G" : "A")} | "); next += 0.5f; }
            }
            sb.Append($"max {maxV:0.0}");
        }
        finally { Set(Vector2.zero, false, false); ir.enabled = true; }
        return sb.ToString();
    }
}
