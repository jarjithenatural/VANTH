using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Relay;

/// Plays the original relay from the spawn to the Sanctum (stopLeg 4; the approach to the citadel is RouteBot's) with real inputs only (no teleports):
/// run, slide, jump, climb, surf, surf. Reports every vessel lit, times, grades and failures.
public static class RelayBot
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir;
    static void SetInput(Vector2 move, bool crouch, bool jump)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }

    static float TargetX(Vector3 p)
    {
        if (p.z < 400f) return 0f;
        if (p.z < 512f) return p.z < 432 ? 0 : p.z < 452 ? 2 : p.z < 472 ? -1.5f : p.z < 494 ? 1 : 0;
        if (p.z < 600f) return 3f;
        if (p.y < 200f && p.y > 190f && p.z < 930f) return -47f; // island: line up for fin 2
        return p.x;
    }

    public static async Task<string> Play(float timeout = 200f, bool resetEchoes = false, int stopLeg = 4)
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        var run = Object.FindAnyObjectByType<RelayRun>();
        if (resetEchoes) Echo.ResetAllSaved(8);
        ir.enabled = false;
        var sb = new StringBuilder();
        int respawns = 0; string lastMsg = "";
        var cm = Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>();
        int startRespawns = cm.RespawnCount;
        try
        {
            // Start fresh at the spawn.
            var sp = cm.checkpoints[0].SpawnTransform;
            pm.Teleport(sp.position, sp.rotation);
            float t0 = Time.time;
            while (Time.time - t0 < timeout && !run.Finished && run.Leg < stopLeg)
            {
                await Frame();
                var p = pm.SimulatedPosition; var v = pm.Velocity; var hv = new Vector3(v.x, 0, v.z);
                bool onFinZone = (p.z > 596f && p.z < 880f && p.y < 271f) || (p.z > 930f && p.z < 1205f && p.y < 194f);
                Vector2 mv = new Vector2(0, 1); bool jump = false;
                bool crouch = p.z > 232f && p.z < 373f; // slide the compression hall

                if (pm.CurrentState == PlayerMovement.State.Surfing || (onFinZone && !pm.IsGrounded))
                {
                    if (hv.sqrMagnitude > 1f) pm.transform.rotation = Quaternion.LookRotation(hv);
                    mv = Vector2.zero;
                    if (pm.CurrentState == PlayerMovement.State.Surfing)
                    {
                        Vector3 n = pm.SurfNormal; Vector3 into = -new Vector3(n.x, 0, n.z).normalized;
                        Vector3 upSlope = Vector3.ProjectOnPlane(Vector3.up, n).normalized;
                        float k = Mathf.Clamp01(0.3f - Vector3.Dot(v, upSlope) * 0.4f);
                        mv = new Vector2(Vector3.Dot(into, pm.transform.right), Vector3.Dot(into, pm.transform.forward)) * k;
                    }
                }
                else
                {
                    Vector3 to = new Vector3(TargetX(p) - p.x, 0, 12f);
                    pm.transform.rotation = Quaternion.LookRotation(to);
                    if (pm.IsGrounded)
                    {
                        Vector3 dir = hv.sqrMagnitude > 1f ? hv.normalized : pm.transform.forward;
                        bool gapAhead = !Physics.Raycast(p + dir * 1.6f + Vector3.up * 0.5f, Vector3.down, 3f);
                        bool stepAhead = Physics.Raycast(p + Vector3.up * 0.6f, dir, 1.4f);
                        bool inHall = p.z > 232f && p.z < 375f;
                        if ((gapAhead || stepAhead) && !inHall) jump = true;
                    }
                }
                SetInput(mv, crouch && pm.CurrentState != PlayerMovement.State.Surfing, jump);

                if (run.Message != lastMsg && !string.IsNullOrEmpty(run.Message)) { lastMsg = run.Message; sb.Append($"[{Time.time - t0:0.0}s] {run.Message} {run.SubMessage}\n"); }
                if (cm.RespawnCount != startRespawns + respawns) { respawns++; sb.Append($"[{Time.time - t0:0.0}s] RESPAWN #{respawns} near ({p.x:0},{p.y:0},{p.z:0}) ember {run.EmberFraction:0.00}\n"); }
            }
            sb.Append(run.Finished || run.Leg >= stopLeg ? $"FINISHED run {RelayRun.FormatTime(run.RunTime)} in {Time.time - t0:0.0}s, respawns {respawns}, guard trips {pm.TunnelGuardTrips}\n" : $"NOT FINISHED (leg {run.Leg}) at {pm.SimulatedPosition}\n");
            for (int i = 0; i < run.LegTimes.Length; i++) sb.Append($"leg {i}: {RelayRun.FormatTime(run.LegTimes[i])} {run.LegGrades[i]}  (life {run.legLife[i]}s, radiant {run.legRadiant[i]}s)\n");
        }
        finally { SetInput(Vector2.zero, false, false); ir.enabled = true; }
        return sb.ToString();
    }
}
