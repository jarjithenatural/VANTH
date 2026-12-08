using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Parkour.Player;

/// Tries hard to push the player through solid geometry and counts how often it succeeds.
public static class Stress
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
    static void SetVelocity(Vector3 v) => typeof(PlayerMovement).GetField("velocity", F).SetValue(pm, v);
    static async Task Frame() { int f = Time.frameCount; while (Time.frameCount == f) await Task.Yield(); }

    // Walkable sample points along the route.
    static List<RaycastHit> Samples(int seed, int count)
    {
        var rnd = new System.Random(seed); var list = new List<RaycastHit>();
        int guard = 0;
        while (list.Count < count && guard++ < count * 40)
        {
            float z = (float)(rnd.NextDouble() * 1300 - 30), x = (float)(rnd.NextDouble() * 140 - 70);
            if (Physics.Raycast(new Vector3(x, 420, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore) && h.normal.y > 0.75f && h.collider.GetComponentInParent<PlayerMovement>() == null)
                list.Add(h);
        }
        return list;
    }

    static bool FellThrough(Vector3 surfaceTop, Vector3 p)
    {
        // Below the surface we started over, and that surface still exists above us at our x/z = tunneled.
        if (p.y > surfaceTop.y - 1.0f) return false;
        return Physics.Raycast(new Vector3(p.x, surfaceTop.y + 0.5f, p.z), Vector3.down, out var h, 0.6f + 0.5f) || Physics.Raycast(p + Vector3.up * 1f, Vector3.up, 60f);
    }

    public static async Task<string> Run(int count = 120, string modes = "drop,run,crouch,diag")
    {
        pm = Object.FindAnyObjectByType<PlayerMovement>(); ir = pm.GetComponent<PlayerInputReader>(); ir.enabled = false;
        var cm = Object.FindAnyObjectByType<Vanth.Checkpoints.CheckpointManager>(); if (cm) cm.enabled = false; var relay = Object.FindAnyObjectByType<Vanth.Relay.RelayRun>(); if (relay) relay.enabled = false; // the ember running out would teleport the player home
        var sb = new StringBuilder(); var fails = new List<string>();
        int tests = 0;
        try
        {
            var pts = Samples(7, count);
            float[] dropSpeeds = { 20, 45, 80, 120 };
            float[] runSpeeds = { 13, 30, 60, 100 };
            foreach (var h in pts)
            {
                foreach (var mode in modes.Split(','))
                {
                    float[] speeds = mode == "drop" ? dropSpeeds : runSpeeds;
                    foreach (var sp in speeds)
                    {
                        tests++;
                        Vector3 start; Vector3 vel; bool crouch = mode == "crouch";
                        float yaw = (h.point.x * 37 + h.point.z * 11 + sp) % 360;
                        Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                        if (mode == "drop") { start = h.point + Vector3.up * 4f; vel = Vector3.down * sp + dir * 3f; }
                        else if (mode == "diag") { start = h.point + Vector3.up * 3f; vel = (dir * sp + Vector3.down * sp * 0.6f); }
                        else { start = h.point + Vector3.up * 0.05f; vel = dir * sp; }
                        pm.Teleport(start, Quaternion.Euler(0, yaw, 0)); SetVelocity(vel);
                        SetInput(new Vector2(0, mode == "run" || mode == "crouch" ? 1 : 0), crouch, false);
                        Vector3 last = start; float t0 = Time.time; var self = pm.GetComponent<Collider>();
                        while (Time.time - t0 < 0.4f)
                        {
                            await Frame();
                            var p = pm.SimulatedPosition;
                            // Proof of tunnelling: the capsule centre crossed a solid surface between two frames.
                            Vector3 a = last + Vector3.up * 0.45f, b = p + Vector3.up * 0.45f;
                            float len = (b - a).magnitude; bool tunneled = false; string what = "";
                            if (len > 1e-3f) foreach (var hh in Physics.RaycastAll(a, (b - a) / len, len, ~0, QueryTriggerInteraction.Ignore)) if (hh.collider != self) { tunneled = true; what = hh.collider.name; break; }
                            if (tunneled) { fails.Add($"{mode}@{sp} through {what}: ({a.x:0.0},{a.y:0.0},{a.z:0.0}) -> ({b.x:0.0},{b.y:0.0},{b.z:0.0})"); break; }
                            last = p;
                        }
                        SetInput(Vector2.zero, false, false);
                    }
                }
            }
        }
        finally { SetInput(Vector2.zero, false, false); ir.enabled = true; if (cm) cm.enabled = true; if (relay) relay.enabled = true; }
        sb.Append($"tests {tests}, TUNNEL EVENTS {fails.Count}, motor guard trips {pm.TunnelGuardTrips}\n");
        foreach (var f in fails) sb.AppendLine(f);
        return sb.ToString();
    }
}
