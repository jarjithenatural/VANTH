using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;

/// Frame-rate consistency of the movement itself (no bot steering): the same input timeline, written in seconds,
/// is replayed at several frame rates (Time.captureDeltaTime gives each frame exactly 1/fps), and the results are
/// compared. Inputs can only change on a frame, so a frame's worth of timing (1/fps) is the expected noise floor.
/// Runs in the Citadel Stage I scene, at the gallery climb (open floor to the west, a wall to the east, the first
/// climbing stone to the south).
public static class FrameRateTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir;
    static readonly Vector3 Start = new Vector3(57.5f, -40f, 344f);

    static void Set(Vector2 move, bool jump, bool run = false, bool crouch = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, crouch);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, run);
        typeof(PlayerInputReader).GetField("<JumpHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static string P(Vector3 v) => $"({v.x:0.000},{v.y:0.000},{v.z:0.000})";

    struct Result { public Vector3 jumpAt, land, end; public float apex, landT, speed; public int kicks; public bool landed; }

    /// One scenario: face `face`, then follow the timeline. jumpAt: seconds of the jump press (-1 none);
    /// kickAt: second jump press in the air (wall jump), -1 none; forwardUntil: forward held until then.
    static async Task<Result> Play(Vector3 face, float jumpAt, float kickAt, float forwardUntil, float total, bool run)
    {
        pm.Teleport(Start + Vector3.up * 0.05f, Quaternion.LookRotation(face));
        for (float t0w = Time.time; Time.time - t0w < 0.5f;) { Set(Vector2.zero, false); await Frame(); }
        var r = new Result { apex = float.MinValue };
        int kicks0 = pm.WallJumpCount;
        float t0 = Time.time; bool jumped = false, kicked = false, left = false;
        while (true)
        {
            float t = Time.time - t0;
            if (t > total) break;
            bool j = false;
            if (!jumped && jumpAt >= 0f && t >= jumpAt) { j = true; jumped = true; r.jumpAt = pm.SimulatedPosition; }
            if (!kicked && kickAt >= 0f && t >= kickAt) { j = true; kicked = true; }
            Set(t < forwardUntil ? new Vector2(0f, 1f) : Vector2.zero, j, run);
            await Frame();
            Vector3 p = pm.SimulatedPosition;
            if (!pm.IsGrounded) left = true;
            if (left) r.apex = Mathf.Max(r.apex, p.y);
            if (left && pm.IsGrounded && !r.landed) { r.landed = true; r.land = p; r.landT = Time.time - t0; }
            r.speed = Mathf.Max(r.speed, pm.HorizontalSpeed);
        }
        r.end = pm.SimulatedPosition; r.kicks = pm.WallJumpCount - kicks0;
        Set(Vector2.zero, false);
        return r;
    }

    public static async Task<string> Run(string fpsList = "40,60,100,144,185,240")
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        ir.enabled = false;
        var sb = new StringBuilder();
        var scen = new (string name, Vector3 face, float jump, float kick, float fwd, float total, bool run)[]
        {
            ("walk 1.2 s then stop", Vector3.left, -1f, -1f, 1.2f, 2.2f, false),
            ("run (sprint) 1.6 s", Vector3.left, -1f, -1f, 1.6f, 2.4f, true),
            ("run-up 0.7 s + jump", Vector3.left, 0.7f, -1f, 2.0f, 2.6f, false),
            ("hop onto climb stone", Vector3.back, 0.15f, -1f, 1.0f, 1.8f, false),
            ("jump + wall jump off east wall", Vector3.right, 0.2f, 0.45f, 0.45f, 2.2f, false),
        };
        try
        {
            var all = new Dictionary<string, List<(int fps, Result r)>>();
            foreach (var s in fpsList.Split(','))
            {
                int fps = int.Parse(s.Trim());
                Time.captureDeltaTime = 1f / fps;
                foreach (var sc in scen)
                {
                    var r = await Play(sc.face, sc.jump, sc.kick, sc.fwd, sc.total, sc.run);
                    if (!all.ContainsKey(sc.name)) all[sc.name] = new List<(int, Result)>();
                    all[sc.name].Add((fps, r));
                }
            }
            Time.captureDeltaTime = 0f;
            foreach (var kv in all)
            {
                sb.AppendLine($"== {kv.Key}");
                var refR = kv.Value[kv.Value.Count - 1].r;   // the highest rate as reference
                float worstEnd = 0f, worstApex = 0f, worstLand = 0f;
                foreach (var (fps, r) in kv.Value)
                {
                    float dEnd = Vector3.Distance(r.end, refR.end), dApex = r.landed || refR.landed ? Mathf.Abs(r.apex - refR.apex) : 0f, dLand = r.landed && refR.landed ? Vector3.Distance(r.land, refR.land) : 0f;
                    worstEnd = Mathf.Max(worstEnd, dEnd); worstApex = Mathf.Max(worstApex, dApex); worstLand = Mathf.Max(worstLand, dLand);
                    sb.AppendLine($"  {fps,3} fps: end {P(r.end)} apex {(r.apex > -1e8f ? r.apex.ToString("0.000") : "-")} land {(r.landed ? P(r.land) + $" at {r.landT:0.000}s" : "none")} top speed {r.speed:0.00} kicks {r.kicks}");
                }
                sb.AppendLine($"  spread vs top rate: end {worstEnd:0.000} m, apex {worstApex:0.000} m, landing {worstLand:0.000} m");
            }
        }
        finally { Time.captureDeltaTime = 0f; Set(Vector2.zero, false); ir.enabled = true; }
        return sb.ToString();
    }
}
