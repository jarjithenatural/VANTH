using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;

// Play Mode checks for the movement overhaul: walking stop, double-tap-W run, Shift crouch, C slide, jump, and
// crouching on the Citadel's monumental stairs (camera never inside the stone).
public static class MoveTest
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static PlayerMovement pm; static PlayerInputReader ir; static Camera cam;

    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }
    static Vector3 H(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string Ok(bool b) => b ? "PASS" : "FAIL";

    static void Bind()
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>();
        cam = pm.GetComponentInChildren<Camera>(); ir.enabled = false;
    }

    static void Set(Vector2 move, bool crouch = false, bool slide = false, bool run = false, bool jump = false)
    {
        typeof(PlayerInputReader).GetField("<Move>k__BackingField", F).SetValue(ir, move);
        typeof(PlayerInputReader).GetField("<CrouchHeld>k__BackingField", F).SetValue(ir, crouch || slide);
        typeof(PlayerInputReader).GetField("<SlideHeld>k__BackingField", F).SetValue(ir, slide);
        typeof(PlayerInputReader).GetField("<RunHeld>k__BackingField", F).SetValue(ir, run);
        typeof(PlayerInputReader).GetField("<LookDelta>k__BackingField", F).SetValue(ir, Vector2.zero);
        if (jump) typeof(PlayerInputReader).GetField("jumpLatch", F).SetValue(ir, true);
    }

    static async Task Hold(float secs, Vector2 move, bool crouch = false, bool slide = false, bool run = false)
    {
        float t = Time.time + secs;
        while (Time.time < t) { Set(move, crouch, slide, run); await Frame(); }
    }

    static async Task Place(Vector3 feet, Vector3 forward)
    {
        pm.Teleport(feet + Vector3.up * 0.05f, Quaternion.LookRotation(H(forward).normalized));
        await Hold(0.4f, Vector2.zero);
    }

    static float Speed => H(pm.Velocity).magnitude;

    /// Flat-ground mechanics, run on a long flat floor starting at (x,y,z) heading along +dir.
    public static async Task<string> Mechanics(float x, float y, float z, float dx, float dz)
    {
        Bind();
        var sb = new StringBuilder();
        Vector3 start = new Vector3(x, y, z), dir = new Vector3(dx, 0f, dz).normalized;

        // 1. Walk then release: stop time and distance.
        await Place(start, dir);
        await Hold(1.2f, new Vector2(0, 1));
        float walk = Speed;
        Vector3 p0 = pm.SimulatedPosition; float t0 = Time.time, tStop = -1f;
        for (int i = 0; i < 120; i++) { Set(Vector2.zero); await Frame(); if (Speed < 0.05f) { tStop = Time.time - t0; break; } }
        float dist = H(pm.SimulatedPosition - p0).magnitude;
        sb.AppendLine($"walk {walk:0.0} m/s -> release: stopped in {tStop:0.00}s over {dist:0.00} m  {Ok(walk > 12.5f && tStop > 0f && tStop < 0.35f && dist < 1.5f)}");

        // 2. Run (double-tap W): reaches sprint speed smoothly; ends on release of W.
        await Place(start, dir);
        await Hold(0.6f, new Vector2(0, 1));
        float before = Speed; float[] ramp = new float[4];
        for (int k = 0; k < 4; k++) { await Hold(0.1f, new Vector2(0, 1), run: true); ramp[k] = Speed; }
        await Hold(0.6f, new Vector2(0, 1), run: true);
        float runV = Speed;
        await Hold(0.6f, new Vector2(0, 1));
        float after = Speed;
        sb.AppendLine($"run: {before:0.0} -> {ramp[0]:0.0},{ramp[1]:0.0},{ramp[2]:0.0},{ramp[3]:0.0} -> {runV:0.0} m/s; W only again -> {after:0.0}  {Ok(runV > 17f && ramp[0] < runV - 1f && after < 13.6f)}");

        // 3. Jump while running.
        await Place(start, dir);
        await Hold(1.0f, new Vector2(0, 1), run: true);
        Set(new Vector2(0, 1), run: true, jump: true); await Frame();
        float peak = pm.SimulatedPosition.y, y0 = peak; bool left = false;
        for (float tj = Time.time + 2.5f; Time.time < tj;) { Set(new Vector2(0, 1), run: true); await Frame(); peak = Mathf.Max(peak, pm.SimulatedPosition.y); if (!pm.IsGrounded) left = true; if (left && pm.IsGrounded) break; }
        sb.AppendLine($"run jump: left ground {left}, rose {peak - y0:0.00} m, landed {pm.IsGrounded}, speed {Speed:0.0}  {Ok(left && peak - y0 > 1.2f && pm.IsGrounded)}");

        // 4. Shift crouch at walking speed: no slide, slows to crouch speed.
        await Place(start, dir);
        await Hold(1.0f, new Vector2(0, 1));
        bool slid = false; float maxV = 0f;
        for (float t = Time.time + 1.2f; Time.time < t;) { Set(new Vector2(0, 1), crouch: true); await Frame(); slid |= pm.IsSliding; maxV = Mathf.Max(maxV, Speed); }
        sb.AppendLine($"Shift crouch from walk: slid={slid}, max {maxV:0.0}, now {Speed:0.0} m/s, crouched={pm.IsCrouching}  {Ok(!slid && maxV <= 13.2f && Speed < 5.3f && pm.IsCrouching)}");

        // 5. Shift crouch while running: still no slide, no speed gain.
        await Place(start, dir);
        await Hold(1.2f, new Vector2(0, 1), run: true);
        float rv = Speed; slid = false; maxV = 0f;
        for (float t = Time.time + 1.0f; Time.time < t;) { Set(new Vector2(0, 1), crouch: true, run: true); await Frame(); slid |= pm.IsSliding; maxV = Mathf.Max(maxV, Speed); }
        sb.AppendLine($"Shift crouch from run {rv:0.0}: slid={slid}, max {maxV:0.0}, now {Speed:0.0}  {Ok(!slid && maxV <= rv + 0.1f && Speed < 5.3f)}");

        // 6. C slide from walk: slide starts with the boost.
        await Place(start, dir);
        await Hold(1.0f, new Vector2(0, 1));
        float wv = Speed; slid = false; maxV = 0f;
        for (float t = Time.time + 0.5f; Time.time < t;) { Set(new Vector2(0, 1), slide: true); await Frame(); slid |= pm.IsSliding; maxV = Mathf.Max(maxV, Speed); }
        sb.AppendLine($"C slide from walk {wv:0.0}: slid={slid}, peak {maxV:0.0} m/s  {Ok(slid && maxV > wv + 3.5f)}");

        // 7. C slide from run.
        await Place(start, dir);
        await Hold(1.2f, new Vector2(0, 1), run: true);
        rv = Speed; slid = false; maxV = 0f;
        for (float t = Time.time + 0.5f; Time.time < t;) { Set(new Vector2(0, 1), slide: true, run: true); await Frame(); slid |= pm.IsSliding; maxV = Mathf.Max(maxV, Speed); }
        sb.AppendLine($"C slide from run {rv:0.0}: slid={slid}, peak {maxV:0.0}  {Ok(slid && maxV > rv + 3f)}");

        // 8. C at low speed: crouch-walk, no slide.
        await Place(start, dir);
        slid = false;
        for (float t = Time.time + 1.0f; Time.time < t;) { Set(new Vector2(0, 1), slide: true); await Frame(); slid |= pm.IsSliding; }
        sb.AppendLine($"C from standstill: slid={slid}, speed {Speed:0.0}, crouched={pm.IsCrouching}  {Ok(!slid && Speed < 5.3f && pm.IsCrouching)}");

        // 9. Strafe (A/D) release also stops.
        await Place(start, dir);
        await Hold(1.0f, new Vector2(1, 0));
        float sv = Speed; t0 = Time.time; tStop = -1f;
        for (int i = 0; i < 120; i++) { Set(Vector2.zero); await Frame(); if (Speed < 0.05f) { tStop = Time.time - t0; break; } }
        sb.AppendLine($"strafe {sv:0.0} -> release: stopped in {tStop:0.00}s  {Ok(tStop > 0f && tStop < 0.35f)}");

        Set(Vector2.zero);
        return sb.ToString();
    }

    static Renderer[] steps;
    static float worst, minClear; static string worstWhere;

    static void CheckEye(string label)
    {
        Vector3 e = cam.transform.position;
        float near = cam.nearClipPlane + 0.03f;
        foreach (var r in steps)
        {
            var b0 = r.bounds;
            // Clearance of the eye above the stone directly under it, or ahead of it within the capsule radius.
            if (Mathf.Abs(e.x - b0.center.x) < b0.extents.x && Mathf.Abs(e.z - b0.center.z) < b0.extents.z + 0.4f)
                minClear = Mathf.Min(minClear, e.y - b0.max.y);
            var b = b0; b.Expand(near * 2f);
            if (!b.Contains(e)) continue;
            // Depth of the eye inside the (expanded) stone box, measured to its top face.
            float depth = b.max.y - e.y;
            if (depth > worst) { worst = depth; worstWhere = $"{label} eye {e} in {r.name}"; }
        }
    }

    /// Walk / crouch-walk / slide up and down one Citadel stair; reports whether the camera ever entered the stone.
    public static async Task<string> Stairs(string stairName, float x, float zTop, float yTop, int dirSign, float zFoot, float yFoot)
    {
        Bind();
        var root = GameObject.Find(stairName);
        if (root == null) return "no stair " + stairName;
        steps = System.Array.FindAll(root.GetComponentsInChildren<Renderer>(), r => r.name.StartsWith("Step_"));
        var sb = new StringBuilder();
        Vector3 down = new Vector3(0, 0, dirSign), up = -down;
        (string name, bool crouch, bool slide, bool run, bool goingDown)[] passes =
        {
            ("stand down", false, false, false, true), ("crouch down", true, false, false, true),
            ("crouch up", true, false, false, false), ("stand up", false, false, false, false),
            ("run down", false, false, true, true), ("slide down", false, true, false, true),
        };
        foreach (var p in passes)
        {
            worst = 0f; worstWhere = ""; minClear = 99f;
            Vector3 from = p.goingDown ? new Vector3(x, yTop, zTop - dirSign * 3f) : new Vector3(x, yFoot, zFoot + dirSign * 4f);
            Vector3 dir = p.goingDown ? down : up;
            await Place(from, dir);
            if (p.slide) await Hold(0.8f, new Vector2(0, 1)); // reach slide speed first
            float t0 = Time.time; int air = 0, ticks = 0;
            float targetZ = p.goingDown ? zFoot + dirSign * 2f : zTop - dirSign * 2f;
            bool reached = false;
            float limit = 25f + Mathf.Abs(zFoot - zTop) / 4f; // crouch-walk is 5 m/s: the long descent needs a minute
            while (Time.time - t0 < limit)
            {
                Set(new Vector2(0, 1), p.crouch, p.slide, p.run);
                await Frame();
                ticks++; if (!pm.IsGrounded) air++;
                CheckEye(p.name);
                float z = pm.SimulatedPosition.z;
                if ((dirSign > 0) == p.goingDown ? z >= targetZ : z <= targetZ) { reached = true; break; }
            }
            Set(Vector2.zero);
            bool okEye = worst <= 0f;
            sb.AppendLine($"{stairName} {p.name}: reached={reached} in {Time.time - t0:0.0}s, airborne {100f * air / Mathf.Max(1, ticks):0}% of frames, min eye clearance over stone {minClear:0.00} m, eye in stone: {(okEye ? "never" : worst.ToString("0.00") + " m  " + worstWhere)}  {Ok(reached && okEye)}");
        }
        // Standing still crouched on the stair: eye position and that the player cannot stand into a low ceiling is covered elsewhere.
        return sb.ToString();
    }
}
