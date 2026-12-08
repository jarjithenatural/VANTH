using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Relay;

/// Verifies that echoes are reachable: geometry clearance for all, and bot pickups for the movement challenges.
public static class EchoTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static RelayRun run;
    static void SetInput(Vector2 move, bool crouch, bool jump)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static void Face(Vector3 target) { var d = target - pm.SimulatedPosition; d.y = 0; if (d.sqrMagnitude > 0.01f) pm.transform.rotation = Quaternion.LookRotation(d); }
    static Echo E(int id) { foreach (var e in run.echoes) if (e.id == id) return e; return null; }

    public static string Clearance()
    {
        run = Object.FindAnyObjectByType<RelayRun>();
        var sb = new StringBuilder();
        foreach (var e in run.echoes)
        {
            var p = e.transform.position;
            bool inside = Physics.CheckSphere(p, 0.4f, ~0, QueryTriggerInteraction.Ignore);
            bool floor = Physics.Raycast(p, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore);
            // nearest surface in any of 6 directions (fin echoes sit 1 m off the face)
            float near = 99f; string nearName = "";
            foreach (var d in new[] { Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back, (Vector3.down + Vector3.left).normalized, (Vector3.down + Vector3.right).normalized })
                if (Physics.Raycast(p, d, out var hh, 6f, ~0, QueryTriggerInteraction.Ignore) && hh.distance < near) { near = hh.distance; nearName = hh.collider.name; }
            sb.AppendLine($"echo {e.id} at ({p.x:0.0},{p.y:0.0},{p.z:0.0}) insideGeometry {inside} floorBelow {(floor ? $"{h.collider.name} {h.distance:0.0}m" : "none")} nearest {nearName} {near:0.0}m");
        }
        return sb.ToString();
    }

    static async Task<string> Attempt(int id, Vector3 start, float yaw, System.Func<Vector3, (Vector2 move, bool crouch, bool jump, Vector3 face)> brain, float seconds)
    {
        var cm = Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>();
        float savedDepth = cm.fallDepthBelowCheckpoint; cm.fallDepthBelowCheckpoint = 0f;
        pm.Teleport(start, Quaternion.Euler(0, yaw, 0));
        await Frame(); await Frame();
        float t0 = Time.time; bool got = false; Vector3 p = start;
        while (Time.time - t0 < seconds)
        {
            await Frame();
            p = pm.SimulatedPosition;
            var (move, crouch, jump, face) = brain(p);
            Face(face);
            SetInput(move, crouch, jump);
            if (E(id).Collected) { got = true; break; }
        }
        SetInput(Vector2.zero, false, false);
        cm.fallDepthBelowCheckpoint = savedDepth;
        Debug.Log($"[EchoTest] echo {id} got {got} end {p}"); return $"echo {id}: {(got ? "COLLECTED" : "missed")} after {Time.time - t0:0.0}s, ended ({p.x:0.0},{p.y:0.0},{p.z:0.0}) state {pm.CurrentState}";
    }

    static bool GapAhead(Vector3 p) { var v = pm.Velocity; v.y = 0; var d = v.sqrMagnitude > 1f ? v.normalized : pm.transform.forward; return !Physics.Raycast(p + d * 1.6f + Vector3.up * 0.5f, Vector3.down, 3f); }

    public static async Task<string> Pickups()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); run = Object.FindAnyObjectByType<RelayRun>();
        Echo.ResetAllSaved(8);
        foreach (var e in run.echoes) typeof(Echo).GetProperty("Collected").SetValue(e, false);
        ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            // E1: gallery ledge. Walk (not sprint) off the deck where the curb is missing.
            sb.AppendLine(await Attempt(1, new Vector3(6.5f, 300f, 128f), 0f, p => (new Vector2(0, 0.38f), false, false, new Vector3(11f, p.y, 139f)), 6f));

            // E2: slide out of the compression tunnel, keep sliding across the launch deck, jump at the kicker lip.
            sb.AppendLine(await Attempt(2, new Vector3(0f, 300f, 238f), 0f, p =>
            {
                bool crouch = p.z > 240f && p.z < 400f;
                bool jump = p.z > 404f && pm.IsGrounded && GapAhead(p);
                return (new Vector2(0, 1), crouch, jump, new Vector3(0, p.y, p.z + 20f));
            }, 14f));

            // E3: running jump left from causeway fragment 1 onto the lone fragment.
            sb.AppendLine(await Attempt(3, new Vector3(4f, 282f, 447f), -70f, p =>
                (new Vector2(0, 1), false, pm.IsGrounded && GapAhead(p) && p.x > -9f, new Vector3(-14f, p.y, 452f)), 5f));
            // ...and the jump back to fragment 2 (proves it is not a dead end)
            {
                float t0 = Time.time; bool back = false;
                pm.transform.rotation = Quaternion.LookRotation(new Vector3(10f, 0, 16f));
                while (Time.time - t0 < 5f)
                {
                    await Frame();
                    var p = pm.SimulatedPosition;
                    Face(new Vector3(-2f, p.y, 471f));
                    SetInput(new Vector2(0, 1), false, pm.IsGrounded && GapAhead(p));
                    if (pm.IsGrounded && p.z > 464f && Mathf.Abs(p.y - 279f) < 0.5f) { back = true; break; }
                    if (p.y < 260f) break;
                }
                sb.AppendLine($"echo 3 return to causeway: {(back ? "OK" : "FAILED")} at {pm.SimulatedPosition}");
                SetInput(Vector2.zero, false, false);
            }

            Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>().enabled = false; // keep the Sanctum checkpoint from finishing the run
            // E7: slide-jump off the far edge of the Sanctum onto the far fragment.
            sb.AppendLine(await Attempt(7, new Vector3(25f, 126f, 1255f), 0f, p =>
            {
                bool crouch = false;
                bool jump = p.z > 1268f && pm.IsGrounded && GapAhead(p);
                return (new Vector2(0, 1), crouch, jump, new Vector3(25f, p.y, p.z + 20f));
            }, 8f));
        }
        finally { var cmx = Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>(); if (cmx != null) cmx.enabled = true; if (ir != null) { SetInput(Vector2.zero, false, false); ir.enabled = true; } }
        sb.AppendLine($"echoes collected now: {run.EchoesFound}/{run.EchoCount}");
        return sb.ToString();
    }
}
