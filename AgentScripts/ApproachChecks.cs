using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Checkpoints;

/// Focused checks of the approach mechanics: the seal (forecourt open, keep and podium closed),
/// wall-jump rules (kick, no second kick off the same wall, chaining walls, reset on landing),
/// slide versus run speed, and moving platforms carrying the player.
public static class ApproachChecks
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
    static async Task Frames(int n) { for (int i = 0; i < n; i++) { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); } }
    static async Task Seconds(float s) { float t = Time.time + s; while (Time.time < t) await Frames(1); }
    static string Ok(bool b) => b ? "PASS" : "FAIL";
    static void SetVel(Vector3 v) => typeof(PlayerMovement).GetField("velocity", F).SetValue(pm, v);

    public static async Task<string> Run()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        var cm = Object.FindAnyObjectByType<CheckpointManager>();
        var seal = Object.FindAnyObjectByType<SealedVolume>();
        var run = Object.FindAnyObjectByType<Vanth.Relay.RelayRun>();
        if (run != null) run.enabled = false;
        ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            // ---- wall jump: the chimney of the High Blades (walls at z 1220.2 and 1223.8) ----
            cm.ResumeFrom(5);
            await Frames(5);
            pm.Teleport(new Vector3(-100, 129f, 1220.75f), Quaternion.LookRotation(Vector3.forward));
            SetVel(Vector3.zero);
            await Seconds(0.12f); // past coyote time: this is a mid-air press
            int k0 = pm.WallJumpCount;
            bool can0 = pm.CanWallJump;
            SetInput(Vector2.zero, false, true);
            await Frames(3);
            SetInput(Vector2.zero, false, false);
            var v1 = pm.Velocity;
            sb.AppendLine($"{Ok(can0 && pm.WallJumpCount == k0 + 1 && v1.z > 5f && v1.y > 6f)} kick off a wall: away {v1.z:0.0} m/s, up {v1.y:0.0} m/s");
            // Turn back to the same wall before reaching the other one: no second kick.
            await Frames(4);
            SetVel(new Vector3(0, 2f, -4f));
            float tEnd = Time.time + 0.6f; bool sameAllowed = false;
            while (Time.time < tEnd)
            {
                await Frames(1);
                if (pm.SimulatedPosition.z < 1220.9f && pm.CanWallJump) sameAllowed = true;
                if (pm.SimulatedPosition.z < 1220.8f) break;
            }
            sb.AppendLine($"{Ok(!sameAllowed)} no second kick off the same wall");
            // Chain: to the other wall, kick again.
            SetVel(new Vector3(0, 6f, 6.5f));
            tEnd = Time.time + 1f; bool chained = false;
            while (Time.time < tEnd)
            {
                await Frames(1);
                if (pm.CanWallJump) { SetInput(Vector2.zero, false, true); await Seconds(0.06f); SetInput(Vector2.zero, false, false); chained = pm.WallJumpCount == k0 + 2; break; }
            }
            sb.AppendLine($"{Ok(chained)} chain to the opposite wall (kicks {pm.WallJumpCount - k0}) at ({pm.SimulatedPosition.x:0.0},{pm.SimulatedPosition.y:0.0},{pm.SimulatedPosition.z:0.00}) grounded {pm.IsGrounded}");
            // Landing resets: after standing on the floor, the first wall is allowed again.
            tEnd = Time.time + 3f;
            while (Time.time < tEnd && !pm.IsGrounded) await Frames(1);
            pm.Teleport(new Vector3(-100, 129f, 1220.75f), Quaternion.LookRotation(Vector3.forward));
            await Frames(2);
            sb.AppendLine($"{Ok(pm.CanWallJump)} after landing the same wall can be used again");
            // Not from the ground.
            pm.Teleport(new Vector3(-100, 126.02f, 1221.2f), Quaternion.LookRotation(Vector3.forward));
            await Seconds(0.3f);
            sb.AppendLine($"{Ok(pm.IsGrounded && !pm.CanWallJump)} no wall jump while standing");

            // ---- slide vs run on the Narrows ----
            cm.ResumeFrom(4);
            pm.Teleport(new Vector3(72, 126.05f, 1232), Quaternion.LookRotation(Vector3.left)); // the open Sanctum floor
            await Frames(5);
            SetInput(new Vector2(0, 1), false, false);
            await Seconds(1.2f);
            float runSpeed = new Vector3(pm.Velocity.x, 0, pm.Velocity.z).magnitude;
            float t0 = Time.time, peak = 0f, at005 = 0f;
            SetInput(new Vector2(0, 1), true, false);
            while (Time.time - t0 < 0.8f)
            {
                await Frames(1);
                float hs = new Vector3(pm.Velocity.x, 0, pm.Velocity.z).magnitude;
                if (at005 == 0f && Time.time - t0 >= 0.05f) at005 = hs;
                peak = Mathf.Max(peak, hs);
            }
            SetInput(Vector2.zero, false, false);
            sb.AppendLine($"{Ok(peak > runSpeed + 4f && at005 < peak - 1f)} slide from a run: run {runSpeed:0.0} -> 0.05 s {at005:0.0} -> peak {peak:0.0} m/s (builds up, not a snap)");

            // ---- moving platforms carry the player ----
            var lift = GameObject.Find("A_Lift").GetComponent<MovingPlatform>();
            cm.ResumeFrom(5);
            while (lift.PathProgress > 0.001f) await Frames(1);
            pm.Teleport(lift.transform.position + Vector3.up * 1.25f, Quaternion.identity);
            await Frames(3);
            float y0 = pm.SimulatedPosition.y;
            while (lift.PathProgress < 0.999f) await Frames(1);
            await Frames(5);
            Vector3 off = pm.SimulatedPosition - lift.transform.position;
            sb.AppendLine($"{Ok(pm.IsGrounded && pm.SimulatedPosition.y - y0 > 18f && new Vector2(off.x, off.z).magnitude < 0.3f)} the lift carries the player up {pm.SimulatedPosition.y - y0:0.0} m, still standing on it");
            var ferry = GameObject.Find("D_Ferry").GetComponent<MovingPlatform>();
            cm.ResumeFrom(6);
            while (ferry.PathProgress > 0.001f) await Frames(1);
            pm.Teleport(ferry.transform.position + Vector3.up * 1.25f + Vector3.right * 1.2f, Quaternion.identity);
            await Frames(3);
            Vector3 rel0 = pm.SimulatedPosition - ferry.transform.position;
            while (ferry.PathProgress < 0.999f) await Frames(1);
            await Frames(5);
            Vector3 rel1 = pm.SimulatedPosition - ferry.transform.position;
            sb.AppendLine($"{Ok(pm.IsGrounded && (rel1 - rel0).magnitude < 0.3f)} the ferry carries the player sideways (drift {(rel1 - rel0).magnitude:0.00} m)");
            var stone = GameObject.Find("D_Stone_0").GetComponent<MovingPlatform>();
            pm.Teleport(new Vector3(stone.RestPosition.x + 1.5f, stone.GetComponent<Collider>().bounds.max.y + 0.05f, stone.RestPosition.z), Quaternion.identity);
            await Seconds(1.2f);
            float sunk = stone.RestPosition.y - stone.transform.position.y;
            float tilt = Quaternion.Angle(stone.transform.rotation, Quaternion.identity);
            sb.AppendLine($"{Ok(stone.Loaded && sunk > 0.2f && tilt > 1f && pm.IsGrounded)} an unstable stone sinks {sunk:0.00} m and tilts {tilt:0.0} deg under the player, who stays on it");
            pm.Teleport(new Vector3(-172, 140.05f, 1128), Quaternion.identity);
            await Seconds(2f);
            sunk = stone.RestPosition.y - stone.transform.position.y;
            sb.AppendLine($"{Ok(!stone.Loaded && Mathf.Abs(sunk) < 0.05f)} it settles back when left ({sunk:0.000} m)");
            // ---- the seal ----
            var c = seal.transform;
            Vector3 L(float x, float y, float z) => c.TransformPoint(new Vector3(x, y, z));
            sb.AppendLine($"{Ok(!seal.Contains(L(0, 186, 92)))} forecourt before the doors is open");
            sb.AppendLine($"{Ok(!seal.Contains(L(-18, 186, 112)))} the gate vessel is open");
            sb.AppendLine($"{Ok(!seal.Contains(L(0, 186, 150)) && !seal.Contains(L(0, 184, 188)))} the causeway is open");
            sb.AppendLine($"{Ok(seal.Contains(L(0, 190, 60)))} behind the doors (the keep) is sealed");
            sb.AppendLine($"{Ok(seal.Contains(L(150, 300, -100)))} the keep and its roofs are sealed");
            sb.AppendLine($"{Ok(seal.Contains(L(0, 150, 150)))} the podium below the terrace is sealed");
            cm.ResumeFrom(7); // (8 would end the passage: a respawn after the ending restarts the scene)
            await Frames(5);
            int r0 = cm.RespawnCount;
            pm.Teleport(L(0, 186, 92.5f), Quaternion.identity);
            await Frames(10);
            sb.AppendLine($"{Ok(cm.RespawnCount == r0)} standing at the doors: no turn-back");
            pm.Teleport(L(0, 186, 70f), Quaternion.identity);
            await Frames(5);
            sb.AppendLine($"     (relay leg {run.Leg}, finished {run.Finished}, current checkpoint {cm.Current.index})");
            sb.AppendLine($"{Ok(cm.RespawnCount == r0 + 1)} inside the keep: returned to the gate (turnbacks {seal.Turnbacks})");
            await Seconds(2f); // the respawn fades out and in before it moves the player

        }
        catch (System.Exception e) { sb.AppendLine("ABORTED: " + e.GetType().Name + " " + e.Message.Split((char)10)[0]); }
        finally { if (ir != null) { SetInput(Vector2.zero, false, false); ir.enabled = true; } if (run != null) run.enabled = true; }
        return sb.ToString();
    }
}
