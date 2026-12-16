using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;
using Vanth.Citadel;
using Vanth.Checkpoints;

// Play Mode checks for three Citadel fixes:
//  - Movement: the Citadel's player runs a little slower and jumps a little lower; the shared settings asset is unchanged.
//  - StairBase: the underside of the Lantern Well's stair is solid (it can't be walked or jumped through).
//  - Cage: a player standing under the ring fragment's cage as it comes down goes back to the last checkpoint,
//    keeping every fragment, and the cage still lands.
public static class CitadelFixTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static CitadelStage stage; static CheckpointManager cm;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static async Task Secs(float s) { float t = Time.time + s; while (Time.time < t) await Frame(); }
    static string P(Vector3 v) => $"({v.x:0.0},{v.y:0.00},{v.z:0.0})";
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        stage = Object.FindAnyObjectByType<CitadelStage>(); cm = Object.FindAnyObjectByType<CheckpointManager>();
    }

    static void SetInput(Vector2 move, bool jump = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, false);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }

    static async Task Go(Vector3 feet, Vector3 dir)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(dir));
        for (float _tEnd = Time.time + 12f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero); await Frame(); }
    }

    public static async Task<string> Movement()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/Parkour/Settings/MovementSettings_Default.asset");
#else
            MovementSettings asset = null;
#endif
            var s = pm.settings;
            sb.AppendLine($"Citadel settings '{s.name}': run {s.runSpeed:0.00} sprint {s.sprintSpeed:0.00} slide cap {s.slideBoostMaxSpeed:0.00} jump {s.jumpHeight:0.000} wall lift {s.wallJumpUpSpeed:0.00}");
            if (asset != null)
                sb.AppendLine($"shared asset (Firmament): run {asset.runSpeed:0.00} sprint {asset.sprintSpeed:0.00} slide cap {asset.slideBoostMaxSpeed:0.00} jump {asset.jumpHeight:0.000} wall lift {asset.wallJumpUpSpeed:0.00}; copy is separate {Ok(s != asset && asset.runSpeed > s.runSpeed && asset.jumpHeight > s.jumpHeight)}");
            // Measure: top running speed on the hall floor, and a standing jump's height.
            await Go(new Vector3(0f, -40f, 300f), Vector3.forward);
            float top = 0f;
            for (float _tEnd = Time.time + 120f / 40f; Time.time < _tEnd;) { SetInput(new Vector2(0f, 1f)); await Frame(); top = Mathf.Max(top, new Vector3(pm.Velocity.x, 0f, pm.Velocity.z).magnitude); }
            for (float _tEnd = Time.time + 40f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero); await Frame(); }
            float y0 = pm.SimulatedPosition.y, peak = y0;
            SetInput(Vector2.zero, true);
            for (float _tEnd = Time.time + 80f / 40f; Time.time < _tEnd;) { await Frame(); SetInput(Vector2.zero); peak = Mathf.Max(peak, pm.SimulatedPosition.y); }
            sb.AppendLine($"measured: top speed {top:0.00} m/s, jump {peak - y0:0.00} m");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    public static async Task<string> StairBase()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            // Under the stair's high end, walk north (the underside comes down to meet you).
            await Go(new Vector3(-5f, -136f, 886.5f), Vector3.forward);
            for (float _tEnd = Time.time + 150f / 40f; Time.time < _tEnd;) { SetInput(new Vector2(0f, 1f)); await Frame(); }
            Vector3 a = pm.SimulatedPosition;
            sb.AppendLine($"walking north under the stair: stopped at {P(a)}  {Ok(a.z < 897f && a.y < -135.5f)}");
            // From the west side, walk east into it.
            await Go(new Vector3(-10f, -136f, 895f), Vector3.right);
            for (float _tEnd = Time.time + 120f / 40f; Time.time < _tEnd;) { SetInput(new Vector2(0f, 1f)); await Frame(); }
            Vector3 b = pm.SimulatedPosition;
            sb.AppendLine($"walking east into its side: x {b.x:0.00} (stair side at -7)  {Ok(b.x < -6.5f || b.y > -135.5f)}");
            // Jump up into it from underneath.
            await Go(new Vector3(-5f, -136f, 891f), Vector3.forward);
            float peak = -999f;
            SetInput(Vector2.zero, true);
            for (float _tEnd = Time.time + 60f / 40f; Time.time < _tEnd;) { await Frame(); SetInput(Vector2.zero); peak = Mathf.Max(peak, pm.SimulatedPosition.y + 1.8f); }
            var so = GameObject.Find("Bridge_Stair/Soffit").GetComponent<Collider>();
            bool headInside = so.bounds.Contains(new Vector3(-5f, peak, 891f)) && Physics.OverlapSphere(new Vector3(-5f, peak - 0.4f, 891f), 0.35f).Length > 0;
            sb.AppendLine($"jumping up under it: head reached y {peak:0.00}, back on the floor at {P(pm.SimulatedPosition)}  {Ok(pm.SimulatedPosition.y < -135.5f)}");
            // And the stair itself still climbs to the landing.
            await Go(new Vector3(-5f, -136f, 902f), Vector3.back);
            for (float _tEnd = Time.time + 200f / 40f; Time.time < _tEnd && pm.SimulatedPosition.z > 883.5f;) { SetInput(new Vector2(0f, 0.8f)); await Frame(); }
            Vector3 c = pm.SimulatedPosition;
            sb.AppendLine($"climbing the stair: reached {P(c)}  {Ok(c.y > -127.5f)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    /// Every stair: its stone has collision (sampled inside each step block and the underside), it can't be walked
    /// into from the side, and it still walks up and down as before.
    public static async Task<string> Stairs()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            foreach (var name in new[] { "GrandStair", "DaisStair", "DescentStair", "Bridge_Stair" })
            {
                var g = GameObject.Find(name);
                int n = 0, hollow = 0;
                foreach (Transform c in g.transform)
                {
                    if (!c.name.StartsWith("Step_") && c.name != "Soffit") continue;
                    var b = c.GetComponent<MeshFilter>().sharedMesh.bounds; // the piece's own shape (local), not a world box round it
                    for (int k = 0; k < 5; k++)
                    {
                        var p = c.TransformPoint(new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.05f + 0.9f * k / 4f), b.center.y - b.extents.y * 0.5f, b.center.z));
                        n++; if (!Physics.CheckSphere(p, 0.25f)) hollow++;
                    }
                }
                sb.AppendLine($"{name}: {hollow}/{n} points inside the stone without collision  {Ok(hollow == 0)}");
            }
            async Task<Vector3> WalkFor(Vector3 from, Vector3 dir, int frames, float input = 1f)
            {
                await Go(from, dir);
                for (float _tEnd = Time.time + frames / 40f; Time.time < _tEnd;) { SetInput(new Vector2(0f, input)); await Frame(); }
                for (float _tEnd = Time.time + 10f / 40f; Time.time < _tEnd;) { SetInput(Vector2.zero); await Frame(); }
                return pm.SimulatedPosition;
            }
            var a = await WalkFor(new Vector3(-12f, -40f, 262f), Vector3.right, 120);
            sb.AppendLine($"into the Grand Stair's side from the hall floor: stopped at x {a.x:0.00} (side at -7)  {Ok(a.x < -7.2f)}");
            var d = await WalkFor(new Vector3(-17f, -40f, 396f), Vector3.right, 120);
            sb.AppendLine($"into the Dais Stair's side: stopped at x {d.x:0.00} (side at -12)  {Ok(d.x < -12.2f || d.y > -39.5f)} at {P(d)}");
            var down = await WalkFor(new Vector3(0f, 0f, 183f), Vector3.forward, 400);
            sb.AppendLine($"down the Grand Stair: {P(down)}  {Ok(down.z > 266f && down.y < -39.5f)}");
            var up = await WalkFor(new Vector3(0f, -40f, 366f), Vector3.forward, 400);
            sb.AppendLine($"up the Dais Stair: {P(up)}  {Ok(up.z > 419f && up.y > -16.5f)}");
            var desc = await WalkFor(new Vector3(0f, -16f, 494f), Vector3.forward, 300);
            sb.AppendLine($"down the Descent Stair: {P(desc)}  {Ok(desc.z > 520f && Mathf.Abs(desc.y - (-16f - (desc.z - 496f) * 0.5f)) < 2.5f)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    /// The throat's three voids, walking and running (double-tap W).
    public static async Task<string> Throat()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            foreach (bool run in new[] { false, true })
            {
                int r0 = cm.RespawnCount;
                await Go(new Vector3(0f, 0f, 72f), Vector3.forward);
                typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F)?.SetValue(ir, run);
                float[] edges = { 92f, 112f, 134f };
                int next = 0; float t0 = Time.time; bool fell = false; float top = 0f;
                while (Time.time - t0 < 20f && pm.SimulatedPosition.z < 166f)
                {
                    var p = pm.SimulatedPosition;
                    pm.transform.rotation = Quaternion.LookRotation(Vector3.forward + new Vector3(-p.x * 0.1f, 0f, 0f));
                    bool jump = next < edges.Length && pm.IsGrounded && p.z > edges[next] - 0.6f;
                    if (jump) next++;
                    SetInput(new Vector2(0f, 1f), jump);
                    typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F)?.SetValue(ir, run);
                    await Frame();
                    top = Mathf.Max(top, new Vector3(pm.Velocity.x, 0f, pm.Velocity.z).magnitude);
                    if (cm.RespawnCount != r0 || pm.SimulatedPosition.y < -3f) { fell = true; break; }
                }
                typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F)?.SetValue(ir, false);
                sb.AppendLine($"{(run ? "running" : "walking")} (top {top:0.0} m/s): {(fell ? $"fell in void {next}" : "crossed all three")} at {P(pm.SimulatedPosition)}");
                if (fell) await Secs(3f);
            }
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }

    public static async Task<string> Cage()
    {
        Bind(); ir.enabled = false;
        var sb = new StringBuilder();
        try
        {
            var lift = stage.lift;
            if (lift.Lowered) return "cage already lowered: run on a fresh state";
            if (cm.Current == null) return "no checkpoint";
            stage.Held[0] = true; // as if the triangle had been taken first
            bool[] held = (bool[])stage.Held.Clone(); bool[] set = (bool[])stage.IsSet.Clone();
            int resp = cm.RespawnCount;
            Vector3 plinth = lift.cage.position + lift.cageTravel; // where the cage's floor ends up: the plinth's top
            await Go(new Vector3(plinth.x + 0.6f, plinth.y, plinth.z - 0.5f), Vector3.forward);
            Vector3 stood = pm.SimulatedPosition;
            lift.Lower();
            float t = Time.time;
            while (cm.RespawnCount == resp && Time.time - t < lift.duration + 2f) { SetInput(Vector2.zero); await Frame(); }
            float cageAt = lift.cage.position.y;
            await Secs(1.5f);
            Vector3 after = pm.SimulatedPosition;
            sb.AppendLine($"stood on the plinth at {P(stood)}; cage came down; respawned={cm.RespawnCount > resp} when the cage floor was at y {cageAt:0.00}; now at {P(after)} (checkpoint {cm.Current.name})  {Ok(cm.RespawnCount == resp + 1 && Vector3.Distance(after, stood) > 5f)}");
            t = Time.time; while (!lift.Lowered && Time.time - t < lift.duration + 2f) await Frame();
            bool same = true; for (int i = 0; i < 3; i++) same &= held[i] == stage.Held[i] && set[i] == stage.IsSet[i];
            sb.AppendLine($"cage landed={lift.Lowered} at y {lift.cage.position.y:0.00}; fragments held/set unchanged={same}; respawns {cm.RespawnCount - resp}  {Ok(lift.Lowered && same && cm.RespawnCount == resp + 1)}");
        }
        finally { SetInput(Vector2.zero); ir.enabled = true; }
        return sb.ToString();
    }
}
